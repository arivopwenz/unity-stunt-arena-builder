using UnityEngine;

namespace StuntCharacters
{
    /// Motor arcade: menempel ke permukaan lintasan, miring saat belok, roda berputar dan berapi saat kencang.
    [RequireComponent(typeof(Rigidbody))]
    public class StuntBike : MonoBehaviour
    {
        [Header("Rasa berkendara")]
        [Tooltip("Kecepatan maksimum (m/s)")] public float topSpeed = 32f;
        public float acceleration = 14f;
        public float brakePower = 26f;
        [Tooltip("Derajat per detik saat belok penuh")] public float turnRate = 85f;
        [Tooltip("Sudut miring maksimum saat belok")] public float leanAngle = 34f;
        public float gravity = 20f;
        [Tooltip("Di atas kecepatan ini motor menempel ke lintasan, misalnya di loop")] public float stickSpeed = 11f;

        [Header("Roda api")]
        [Tooltip("Api menyala di atas kecepatan ini (m/s)")] public float flameSpeed = 9f;
        public bool alwaysFlames;

        [Header("Bagian motor (diisi otomatis)")]
        public Transform lean;
        public Transform steer;
        public Transform frontWheel;
        public Transform rearWheel;
        public Transform stand;
        public Transform mountPoint;
        public GameObject[] flames;
        public Vector3 steerAxis = Vector3.up;
        public float steerAngle = 10f;
        public float frontRadius = 0.3f;
        public float rearRadius = 0.32f;
        public float size = 1f;

        /// Diisi oleh pengendara: -1..1
        public float Throttle { get; set; }
        public float Turn { get; set; }
        public bool Braking { get; set; }
        public bool Driving { get; set; }
        public bool StandDown { get; set; }
        public float Speed { get; private set; }
        public float SmoothTurn { get; private set; }
        /// Sudut miring motor sekarang (derajat, positif = ke kanan)
        public float Kemiringan { get { return miring; } }
        /// Percepatan maju yang sudah dihaluskan (m/s2)
        public float Percepatan { get; private set; }
        /// Posisi setang -1..1
        public float Setang { get; private set; }

        [Header("Kehalusan")]
        [Tooltip("Detik sampai setang mencapai belokan penuh. Makin besar makin lembut")] public float lembutBelok = 0.13f;
        [Tooltip("Pegas kemiringan motor: makin kecil makin berat")] public float pegasMiring = 11f;
        [Tooltip("Roda depan sedikit terangkat saat tancap gas (derajat)")] public float angkatDepan = 5f;
        float lajuBelok, miring, lajuMiring, angguk, lajuAngguk, gasHalus, lajuLama, benturan, vTegakLama;
        bool tanahLama; Vector3 pusatLean; bool adaPusat;

        /// Kerasnya pendaratan terakhir (m/s), dipakai badan pengendara untuk meredam. Sekali ambil.
        public float AmbilBenturan() { float b = benturan; benturan = 0f; return b; }
        /// Goyangan kecil, misalnya saat pengendara naik atau turun
        public void Goyang(float miringPerDetik, float anggukPerDetik) { lajuMiring += miringPerDetik; lajuAngguk += anggukPerDetik; }

        Rigidbody body;
        Vector3 surface = Vector3.up;
        bool grounded;
        float standAmount = 1f, frontSpin, rearSpin;
        readonly RaycastHit[] hits = new RaycastHit[12];

        Vector3 Velocity
        {
#if UNITY_6000_0_OR_NEWER
            get { return body.linearVelocity; } set { body.linearVelocity = value; }
#else
            get { return body.velocity; } set { body.velocity = value; }
#endif
        }

        /// Dipanggil saat menabrak sesuatu dengan keras: kecepatan sebelum tabrakan dan titiknya.
        public event System.Action<Vector3, Vector3> Menabrak;
        [Header("Tabrakan")]
        [Tooltip("Pengendara terlempar kalau menabrak lebih keras dari ini (m/s)")] public float batasTabrak = 10f;
        public bool Rebahan { get; private set; }
        Vector3 vSebelum;

        /// Motor lepas kendali dan berguling sampai dipindahkan atau dinaiki lagi.
        public void Rebah(Vector3 v)
        {
            Rebahan = true;
            body.freezeRotation = false; body.useGravity = true; body.angularDamping = 0.6f;
            Velocity = new Vector3(v.x * 0.45f, Mathf.Max(v.y, 1.5f), v.z * 0.45f);
            body.angularVelocity = transform.forward * (Random.value < 0.5f ? 4f : -4f) + Random.insideUnitSphere * 1.5f;
        }

        void Tegak()
        {
            if (!Rebahan) return;
            Rebahan = false;
            body.useGravity = false; body.angularVelocity = Vector3.zero; body.freezeRotation = true;
        }

        void OnCollisionEnter(Collision k)
        {
            if (Rebahan || !Driving || k.contactCount == 0 || Menabrak == null) return;
            Rigidbody lain = k.rigidbody;
            if (lain != null && !lain.isKinematic && lain.mass < 60f) return;
            ContactPoint c = k.GetContact(0);
            float keras = Mathf.Abs(Vector3.Dot(k.relativeVelocity, c.normal));
            if (keras < (Vector3.Dot(c.normal, surface) > 0.55f ? 26f : batasTabrak)) return;
            Vector3 v = vSebelum;
            if (lain != null) v = v * 0.5f + c.normal * (keras * 0.7f);
            Menabrak(v, c.point);
        }

        public bool DiTanah { get { return grounded; } }
        public Vector3 Kecepatan { get { return body != null ? Velocity : Vector3.zero; } }

        /// Pindahkan motor seketika, dipakai saat ganti karakter dan kembali ke start.
        public void Pindah(Vector3 posisi, Quaternion arah, Vector3 kecepatan)
        {
            Tegak();
            transform.SetPositionAndRotation(posisi, arah);
            body.position = posisi; body.rotation = arah;
            surface = arah * Vector3.up;
            Velocity = kecepatan;
            Speed = Vector3.Dot(kecepatan, arah * Vector3.forward);
            SmoothTurn = lajuBelok = miring = lajuMiring = angguk = lajuAngguk = Percepatan = Setang = benturan = 0f; lajuLama = Speed; gasHalus = Driving ? Throttle : 0f;
        }

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.useGravity = false;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            StandDown = true;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (Rebahan) { grounded = false; Speed = 0f; return; }
            Vector3 up = transform.up, normal = Vector3.zero;
            grounded = false;
            int n = 0;
            for (int i = -1; i <= 1; i += 2)
            {
                RaycastHit hit;
                if (Ground(transform.position + up * (0.8f * size) + transform.forward * (0.7f * size * i), -up, 1.25f * size, out hit)) { normal += hit.normal; n++; }
            }
            if (n > 0) { grounded = true; normal = (normal / n).normalized; }
            if (grounded && !tanahLama) { float jatuh = Mathf.Max(0f, -vTegakLama); benturan = Mathf.Max(benturan, Mathf.Min(jatuh, 16f)); lajuAngguk -= Mathf.Min(jatuh, 14f) * 2.4f; }
            tanahLama = grounded; vTegakLama = Vector3.Dot(Velocity, grounded ? normal : Vector3.up);

            Vector3 v = Velocity;
            float forward = Vector3.Dot(v, transform.forward);
            gasHalus = Mathf.MoveTowards(gasHalus, Driving ? Throttle : 0f, (Driving && Mathf.Abs(Throttle) > Mathf.Abs(gasHalus) ? 3.2f : 6f) * dt);
            float gas = gasHalus;
            bool brake = Braking || !Driving;

            // arah atas mengikuti lintasan; di udara pelan-pelan tegak lagi
            surface = Vector3.Slerp(surface, grounded ? normal : Vector3.up, 1f - Mathf.Exp(-(grounded ? 14f : 1.5f) * dt)).normalized;
            float grip = Mathf.Clamp01(Mathf.Abs(forward) / 5f);
            Quaternion rot = Quaternion.AngleAxis(SmoothTurn * turnRate * grip * (forward < 0f ? -1f : 1f) * (grounded ? 1f : 0.35f) * dt, surface) * body.rotation;
            rot = Quaternion.FromToRotation(rot * Vector3.up, surface) * rot;
            body.MoveRotation(rot);
            Vector3 fwd = rot * Vector3.forward, right = rot * Vector3.right;

            if (grounded)
            {
                float target = forward;
                if (brake) target = Mathf.MoveTowards(forward, 0f, brakePower * dt);
                else if (gas > 0.01f) target = Mathf.MoveTowards(forward, topSpeed * gas, acceleration * dt);
                else if (gas < -0.01f) target = Mathf.MoveTowards(forward, forward > 0.5f ? 0f : -5f, brakePower * dt);
                else target = Mathf.MoveTowards(forward, 0f, 3f * dt);
                float side = Vector3.Dot(v, right) * Mathf.Exp(-9f * dt);
                v = fwd * target + right * side + surface * Vector3.Dot(v, surface);
                bool stick = Mathf.Abs(forward) > stickSpeed;
                v += (stick ? -surface * 1.6f : Vector3.down) * (gravity * dt);
            }
            else v += Vector3.down * (gravity * dt);
            Velocity = v;
            vSebelum = v;
            Speed = forward;
            Percepatan = Mathf.Lerp(Percepatan, grounded ? Mathf.Clamp((forward - lajuLama) / dt, -30f, 20f) : 0f, 1f - Mathf.Exp(-9f * dt)); lajuLama = forward;
            if (Driving && v.sqrMagnitude > 9f) Ragdoll.Sibak(transform.position + up * (0.6f * size), v, 1.35f * size, dt);
        }

        /// Miring sesuai gaya belok yang sebenarnya, lewat pegas supaya terasa berat. Roda depan terangkat sedikit saat tancap gas, roda belakang saat rem keras.
        void Gaya(float dt)
        {
            float v = Mathf.Abs(Speed), belok = SmoothTurn * turnRate * Mathf.Clamp01(v / 5f) * Mathf.Deg2Rad * v;
            float mauMiring = grounded ? Mathf.Clamp(Mathf.Atan(belok / 30f) * Mathf.Rad2Deg, -leanAngle * 1.15f, leanAngle * 1.15f) : SmoothTurn * 13f;
            float rendah = Mathf.InverseLerp(3f, 12f, v);
            float mauAngguk = !grounded ? 2.5f : Percepatan > 0f ? angkatDepan * Mathf.InverseLerp(5f, 14f, Percepatan) * Mathf.InverseLerp(1f, 7f, v) * (1f - Mathf.InverseLerp(14f, 27f, v)) : -2.6f * Mathf.InverseLerp(-7f, -24f, Percepatan) * rendah;
            if (Rebahan) mauMiring = mauAngguk = 0f;
            for (float sisa = Mathf.Min(dt, 0.1f); sisa > 0f; sisa -= 0.008f)
            {
                float h = Mathf.Min(sisa, 0.008f);
                lajuMiring += ((mauMiring - miring) * pegasMiring * pegasMiring - lajuMiring * 1.75f * pegasMiring) * h; miring += lajuMiring * h;
                lajuAngguk += ((mauAngguk - angguk) * 90f - lajuAngguk * 13f) * h; angguk += lajuAngguk * h;
            }
            angguk = Mathf.Clamp(angguk, -3f, 8f);
            Setang = Mathf.Clamp(SmoothTurn * Mathf.Lerp(1.5f, 0.55f, v / 24f) - lajuMiring * 0.0015f * rendah, -1f, 1f);
            if (lean == null) return;
            if (!adaPusat) { pusatLean = lean.localPosition; adaPusat = true; }
            // putaran bertumpu pada roda yang tetap di tanah
            Quaternion q = Quaternion.Euler(-angguk, 0f, -miring); Vector3 tumpu = new Vector3(0f, 0f, angguk > 0f ? -0.62f * size : 0.62f * size);
            lean.localRotation = q; lean.localPosition = pusatLean + tumpu - Quaternion.Euler(-angguk, 0f, 0f) * tumpu;
        }

        bool Ground(Vector3 from, Vector3 dir, float length, out RaycastHit best)
        {
            best = new RaycastHit();
            float min = float.MaxValue;
            int count = Physics.RaycastNonAlloc(from, dir, hits, length, Ragdoll.TanpaRagdoll, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].distance < min && !hits[i].collider.transform.IsChildOf(transform)) { min = hits[i].distance; best = hits[i]; }
            return min < float.MaxValue;
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            SmoothTurn = Mathf.SmoothDamp(SmoothTurn, Driving ? Mathf.Clamp(Turn, -1f, 1f) : 0f, ref lajuBelok, lembutBelok, 20f, dt);
            Gaya(dt);
            standAmount = Mathf.MoveTowards(standAmount, StandDown ? 1f : 0f, dt * 2.6f);
            if (steer != null) steer.localRotation = Quaternion.AngleAxis(Setang * steerAngle, steerAxis);
            if (stand != null) stand.localRotation = Quaternion.AngleAxis(82f * (1f - standAmount), Vector3.right);
            frontSpin = Mathf.Repeat(frontSpin + Speed * dt / (frontRadius * size) * Mathf.Rad2Deg, 360f);
            rearSpin = Mathf.Repeat(rearSpin + Speed * dt / (rearRadius * size) * Mathf.Rad2Deg, 360f);
            if (frontWheel != null) frontWheel.localRotation = Quaternion.Euler(frontSpin, 0, 0);
            if (rearWheel != null) rearWheel.localRotation = Quaternion.Euler(rearSpin, 0, 0);
            bool fire = alwaysFlames || Mathf.Abs(Speed) > flameSpeed;
            if (flames != null) foreach (GameObject f in flames) if (f != null && f.activeSelf != fire) f.SetActive(fire);
        }
    }
}
