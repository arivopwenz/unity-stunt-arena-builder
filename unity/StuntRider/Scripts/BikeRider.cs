using System.Collections;
using UnityEngine;

namespace StuntCharacters
{
    /// Naik, mengendarai, dan turun motor. Dari script: rider.Mount(); rider.Dismount();
    [RequireComponent(typeof(CharacterMotion))]
    public class BikeRider : MonoBehaviour
    {
        [Tooltip("Motor milik karakter ini")] public StuntBike bike;
        [Tooltip("Kendali keyboard: WASD/panah = jalan atau berkendara, Shift = lari, E = naik/turun")] public bool playerControlled;
        [Tooltip("Naik dan turun bergantian sendiri untuk demo")] public bool autoDemo;
        public float autoRideSeconds = 5f;
        [Tooltip("Jarak maksimum ke motor untuk menekan E")] public float mountDistance = 6f;

        /// Arah kamera (derajat) untuk berjalan. NaN = pakai Camera.main
        public static float ArahJalan = float.NaN;

        public bool OnBike { get; private set; }
        public bool Busy { get; private set; }

        const float CepatNaik = 1.35f;      // naik dan turun sedikit lebih sigap
        const float ClipSeconds = 2.8f;     // panjang animasi Mount dan Dismount
        static readonly int RidingId = Animator.StringToHash("Riding");
        static readonly int SteerId = Animator.StringToHash("Steer");

        Animator animator;
        CharacterMotion motion;

        void Awake()
        {
            animator = GetComponent<Animator>();
            motion = GetComponent<CharacterMotion>();
            Tubuh = GetComponent<Ragdoll>();
            if (GetComponent<GayaPengendara>() == null) gameObject.AddComponent<GayaPengendara>();
            if (bike != null) { bike.Menabrak -= Tertabrak; bike.Menabrak += Tertabrak; }
        }

        void OnDestroy() { if (bike != null) bike.Menabrak -= Tertabrak; }

        // ------------------------------------------------------------ ragdoll
        public Ragdoll Tubuh { get; private set; }
        /// true selama tergeletak sebagai ragdoll atau sedang bangun
        public bool Jatuh { get; private set; }
        /// Kecepatan mendatar saat berjalan kaki
        public float LajuJalan { get; private set; }
        [Tooltip("Mendarat lebih keras dari ini (m/s) membuat karakter jatuh")] public float batasMendarat = 17f;
        Vector3 posLama;
        bool motorRebah;

        void Tertabrak(Vector3 v, Vector3 titik)
        {
            if (!OnBike || !playerControlled) return;
            Vector3 terlempar = v * 0.7f + Vector3.up * (2.5f + v.magnitude * 0.12f);
            Jatuhkan(terlempar, titik, 2f);
        }

        /// Jadikan ragdoll dengan kecepatan awal v.
        public void Jatuhkan(Vector3 v, Vector3 titik, float pukul)
        {
            if (Tubuh == null || Tubuh.Aktif) return;
            bool dariMotor = OnBike, mati = Dikunci;
            Vector3 vm = bike != null ? bike.Kecepatan : Vector3.zero;
            Lepas();
            motorRebah = dariMotor;
            if (dariMotor && bike != null) bike.Rebah(vm);
            Tubuh.Mulai(Vector3.ClampMagnitude(v, 34f), titik, pukul);
            Jatuh = true; Dikunci = true; Tubuh.TahanBangun = mati;
        }

        void UrusRagdoll()
        {
            DiUdara = Tubuh.Aktif; LajuTegak = Tubuh.Kecepatan.y;
            if (Tubuh.SiapBangun) Tubuh.BangunBerdiri();
            if (Tubuh.Aktif || Tubuh.Bangkit) return;
            // sudah berdiri lagi
            Jatuh = false; Dikunci = false; DiUdara = false; LajuTegak = 0f; SaatMendarat = -10f;
            if (motorRebah && bike != null) TaruhMotor();
            motorRebah = false;
        }

        /// Motor yang tadi rebah ditegakkan di samping karakter.
        void TaruhMotor()
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 arah = Quaternion.Euler(0f, transform.eulerAngles.y + 90f + i * 90f, 0f) * Vector3.forward;
                RaycastHit h;
                if (!Physics.Raycast(transform.position + arah * 1.7f + Vector3.up * 1.5f, Vector3.down, out h, 3f, Ragdoll.TanpaRagdoll, QueryTriggerInteraction.Ignore) || h.collider.attachedRigidbody != null) continue;
                bike.Pindah(h.point + Vector3.up * 0.05f, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), Vector3.zero);
                return;
            }
            bike.Pindah(transform.position + Vector3.up * 0.05f, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), Vector3.zero);
        }

        // rintangan bergerak (palu, bandul, penyapu, gelondong) dan bola besar yang mengenai pejalan kaki
        static readonly Collider[] dekat = new Collider[24];
        readonly System.Collections.Generic.Dictionary<Rigidbody, Matrix4x4> poseLama = new System.Collections.Generic.Dictionary<Rigidbody, Matrix4x4>();

        void FixedUpdate()
        {
            if (!playerControlled || Tubuh == null) return;
            float dt = Time.fixedDeltaTime;
            Vector3 g = transform.position - posLama; posLama = transform.position; g.y = 0f;
            LajuJalan = OnBike || Busy || Jatuh ? 0f : Mathf.Min(12f, Mathf.Lerp(LajuJalan, g.magnitude / dt, 0.3f));
            if (OnBike || Busy || Jatuh || Dikunci) { if (poseLama.Count > 0) poseLama.Clear(); return; }
            float r = Mathf.Max(0.2f, Tubuh.dada[2] * 0.6f), t = Tubuh.tinggi;
            Vector3 a = transform.position + Vector3.up * (r + 0.25f), b = transform.position + Vector3.up * (t - r);
            int n = Physics.OverlapCapsuleNonAlloc(a, b, r + 1.6f, dekat, Ragdoll.TanpaRagdoll & ~(1 << Ragdoll.LapisanMotor), QueryTriggerInteraction.Ignore);
            if (n == 0) { if (poseLama.Count > 0) poseLama.Clear(); return; }
            Vector3 tengah = (a + b) * 0.5f;
            Rigidbody kena = null; Vector3 vKena = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                Rigidbody rb = dekat[i].attachedRigidbody;
                if (rb == null) continue;
                Vector3 v = rb.linearVelocity;
                if (rb.isKinematic)
                {
                    Matrix4x4 lama, kini = Matrix4x4.TRS(rb.position, rb.rotation, Vector3.one);
                    v = Vector3.zero;
                    if (poseLama.TryGetValue(rb, out lama)) v = (tengah - (lama * kini.inverse).MultiplyPoint3x4(tengah)) / dt;
                    poseLama[rb] = kini;
                }
                else if (rb.mass < 8f) continue;
                if (v.magnitude < 2f || kena != null) continue;
                foreach (Collider c in Menyentuh(a, b, r)) if (c != null && c.attachedRigidbody == rb) { kena = rb; vKena = v; break; }
            }
            if (kena != null) Jatuhkan(Vector3.ClampMagnitude(vKena * 1.15f, 20f) + Vector3.up * 2f, tengah, 2f);
        }

        static readonly Collider[] sentuh = new Collider[12];
        static Collider[] Menyentuh(Vector3 a, Vector3 b, float r)
        {
            System.Array.Clear(sentuh, 0, sentuh.Length);
            Physics.OverlapCapsuleNonAlloc(a, b, r, sentuh, Ragdoll.TanpaRagdoll & ~(1 << Ragdoll.LapisanMotor), QueryTriggerInteraction.Ignore);
            return sentuh;
        }

        void Start() { if (autoDemo) StartCoroutine(Demo()); }

        IEnumerator Demo()
        {
            while (autoDemo && bike != null)
            {
                yield return new WaitForSeconds(1.5f);
                Mount();
                while (Busy) yield return null;
                float t = 0f;
                while (t < autoRideSeconds) { t += Time.deltaTime; bike.Turn = Mathf.Sin(t * 1.6f); yield return null; }
                bike.Turn = 0f;
                Dismount();
                while (Busy) yield return null;
            }
        }

        public void Mount() { if (!Busy && !OnBike && bike != null) StartCoroutine(MountRoutine()); }
        public void Dismount() { if (!Busy && OnBike) StartCoroutine(DismountRoutine()); }

        IEnumerator MountRoutine()
        {
            Busy = true;
            motion.moveForward = false;
            motion.autoCycle = false;
            Transform point = bike.mountPoint;
            // jalan ke sisi kiri motor
            float timeout = 8f, lajuNaik = 0f; bool tadiLari = false;
            while (Flat(point.position - transform.position).magnitude > 0.06f && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                Vector3 d = Flat(point.position - transform.position); float j = d.magnitude;
                // lari kecil kalau jauh, melambat dan sudah menghadap motor saat sampai
                bool lari = j > 1.8f; if (lari) tadiLari = true; else if (j < 1.3f) tadiLari = false;
                motion.motion = j < 0.22f ? MotionType.Idle : tadiLari ? MotionType.Run : MotionType.Walk;
                float mau = tadiLari ? motion.runSpeed : motion.walkSpeed * Mathf.Lerp(0.55f, 1.35f, Mathf.InverseLerp(0.1f, 0.7f, j)); lajuNaik = Mathf.MoveTowards(lajuNaik, mau, 7f * Time.deltaTime);
                transform.position = Vector3.MoveTowards(transform.position, point.position, lajuNaik * Time.deltaTime);
                Quaternion hadap = Quaternion.Slerp(point.rotation, j > 0.05f ? Quaternion.LookRotation(d) : point.rotation, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.95f, j)));
                transform.rotation = Quaternion.Slerp(transform.rotation, hadap, 1f - Mathf.Exp(-9f * Time.deltaTime));
                yield return null;
            }
            motion.motion = MotionType.Idle;
            transform.SetParent(point, true);
            Vector3 p0 = transform.localPosition;
            Quaternion r0 = transform.localRotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.28f)
            {
                float s = Mathf.SmoothStep(0f, 1f, t);
                transform.localPosition = Vector3.Lerp(p0, Vector3.zero, s);
                transform.localRotation = Quaternion.Slerp(r0, Quaternion.identity, s);
                yield return null;
            }
            Snap();
            animator.SetFloat(SteerId, 0f);
            animator.SetBool(RidingId, true);
            float cepat0 = motion.animationSpeed; motion.animationSpeed = cepat0 * CepatNaik; float lama = ClipSeconds / CepatNaik;
            yield return new WaitForSeconds(lama * 0.5f);
            bike.Goyang(26f, -14f); // motor sedikit tertekan saat diduduki
            yield return new WaitForSeconds(lama * 0.26f);
            bike.StandDown = false; bike.Goyang(-16f, 0f);
            yield return new WaitForSeconds(lama * 0.24f + 0.06f);
            motion.animationSpeed = cepat0;
            OnBike = true;
            bike.Driving = true;
            Busy = false;
        }

        IEnumerator DismountRoutine()
        {
            Busy = true;
            bike.Throttle = 0f;
            bike.Turn = 0f;
            bike.Braking = true;
            float timeout = 5f;
            while ((Mathf.Abs(bike.Speed) > 0.25f || Mathf.Abs(bike.SmoothTurn) > 0.03f) && timeout > 0f) { timeout -= Time.deltaTime; yield return null; }
            bike.Driving = false;
            OnBike = false;
            animator.SetBool(RidingId, false);
            float cepat0 = motion.animationSpeed; motion.animationSpeed = cepat0 * CepatNaik;
            yield return new WaitForSeconds(0.3f);
            bike.StandDown = true;
            yield return new WaitForSeconds(ClipSeconds / CepatNaik * 0.45f); bike.Goyang(-18f, 8f);
            yield return new WaitForSeconds(ClipSeconds / CepatNaik * 0.55f - 0.15f);
            motion.animationSpeed = cepat0;
            transform.SetParent(null, true);
            transform.rotation = Quaternion.LookRotation(Flat(transform.forward));
            bike.Braking = false;
            Busy = false;
        }

        /// Lepas dari motor tanpa animasi, dipakai saat ganti karakter.
        public void Lepas()
        {
            StopAllCoroutines();
            transform.SetParent(null, true);
            if (Busy) motion.animationSpeed = 1f;
            bool tadiNaik = Busy || OnBike; Busy = false; OnBike = false;
            // pose berkendara tidak boleh terbawa setelah terlempar atau dipindahkan
            if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null && (tadiNaik || animator.GetBool(RidingId))) { animator.SetBool(RidingId, false); animator.Play("Locomotion", 0, 0f); }
            BerhentiJatuh();
            motion.motion = MotionType.Idle;
            if (bike != null) { bike.Driving = false; bike.Throttle = 0f; bike.Turn = 0f; bike.Braking = false; bike.StandDown = true; }
        }

        /// Duduk di motor tanpa animasi naik, dipakai saat ganti karakter di tengah jalan.
        public void NaikLangsung()
        {
            transform.SetParent(bike.mountPoint, true);
            Snap();
            motion.motion = MotionType.Idle;
            animator.SetFloat(SteerId, 0f);
            animator.SetBool(RidingId, true);
            animator.Play("Ride", 0, 0f);
            Busy = false; OnBike = true;
            BerhentiJatuh();
            bike.StandDown = false; bike.Braking = false; bike.Driving = true;
        }

        /// Groove, Disco, Shuffle, lalu berhenti. Hanya saat berdiri.
        public void JogetBerikutnya()
        {
            if (OnBike || Busy || DiUdara || Dikunci) return;
            motion.autoCycle = false;
            motion.motion = motion.motion < MotionType.DanceGroove ? MotionType.DanceGroove : motion.motion == MotionType.DanceShuffle ? MotionType.Idle : motion.motion + 1;
        }

        void Snap() { transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity; }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void Update()
        {
            if (Jatuh && !Tubuh.TahanBangun) { UrusRagdoll(); return; }
            if (Tubuh != null && Tubuh.Aktif) { DiUdara = true; LajuTegak = Tubuh.Kecepatan.y; return; }
            if (playerControlled && !Busy && !Dikunci)
            {
                if (OnBike)
                {
                    bike.Throttle = StuntInput.Vertical;
                    bike.Turn = StuntInput.Horizontal;
                    if (StuntInput.MountPressed) Dismount();
                }
                else
                {
                    if (StuntInput.MountPressed && !DiUdara && bike != null && Vector3.Distance(transform.position, bike.mountPoint.position) < mountDistance) Mount();
                    else
                    {
                        WalkAround();
                        GerakTegak();
                    }
                }
            }
        }

        void LateUpdate()
        {
            if (bike != null && (OnBike || Busy)) animator.SetFloat(SteerId, bike.Setang);
        }

        public bool DiUdara { get; private set; }
        public float LajuTegak { get; private set; }
        public float SaatMendarat { get; private set; } = -10f;
        public float KerasMendarat { get; private set; }
        public bool Dikunci { get; set; }
        public bool Tenggelam { get; set; }
        [Tooltip("Kecepatan awal lompatan (m/s)")] public float lompatan = 7.6f;
        static readonly RaycastHit[] bawah = new RaycastHit[8];

        public void BerhentiJatuh() { if (Jatuh) { Jatuh = false; Tubuh.Hentikan(); Dikunci = false; motorRebah = false; } DiUdara = false; LajuTegak = 0f; SaatMendarat = -10f; }

        /// Lompat (Spasi), gravitasi, dan mendarat saat berjalan kaki.
        void GerakTegak()
        {
            float dt = Time.deltaTime;
            bool keras = false;
            if (!DiUdara && StuntInput.JumpPressed)
            {
                DiUdara = true; LajuTegak = lompatan;
                motion.motion = MotionType.Idle;
            }
            Vector3 p = transform.position;
            // jarak periksa memakai laju frame ini, jadi tidak tembus lantai walau FPS sedang tersendat
            float turun = Mathf.Max(0f, -(LajuTegak - 19f * dt) * dt);
            float jangkau = 0.9f + (DiUdara ? 0.05f + turun : 0.45f), tanah = float.MinValue;
            if (LajuTegak - 19f * dt <= 0f)
            {
                int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.9f, Vector3.down, bawah, jangkau, Ragdoll.TanpaRagdoll, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                    if (bawah[i].point.y > tanah && !bawah[i].collider.transform.IsChildOf(transform) && bawah[i].collider.GetComponentInParent<StuntBike>() == null) tanah = bawah[i].point.y;
            }
            if (tanah > float.MinValue)
            {
                if (DiUdara) { DiUdara = false; SaatMendarat = Time.time; KerasMendarat = -LajuTegak; keras = KerasMendarat > batasMendarat; }
                LajuTegak = 0f;
                p.y = tanah;
            }
            else
            {
                DiUdara = true;
                LajuTegak = Mathf.Max(-48f, LajuTegak - 19f * dt);
                p.y += LajuTegak * dt;
            }
            transform.position = p;
            if (keras) Jatuhkan(transform.forward * 2.5f + Vector3.up * 1.5f, p, 0f);
        }

        void WalkAround()
        {
            Vector3 input = new Vector3(StuntInput.Horizontal, 0f, StuntInput.Vertical);
            if (input.sqrMagnitude < 0.01f)
            {
                if (motion.motion == MotionType.Walk || motion.motion == MotionType.Run) motion.motion = MotionType.Idle;
                return;
            }
            Transform cam = Camera.main != null ? Camera.main.transform : null;
            Vector3 dir = !float.IsNaN(ArahJalan) ? Quaternion.Euler(0f, ArahJalan, 0f) * input : cam != null ? Quaternion.LookRotation(Flat(cam.forward)) * input : input;
            bool run = StuntInput.Run;
            motion.motion = DiUdara ? MotionType.Idle : run ? MotionType.Run : MotionType.Walk;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 540f * Time.deltaTime);
            float langkah = (run ? motion.runSpeed : motion.walkSpeed) * (DiUdara ? 1.25f : 1f) * Time.deltaTime;
            RaycastHit tembok;
            if (Physics.Raycast(transform.position + Vector3.up * 0.9f, transform.forward, out tembok, langkah + 0.45f, Ragdoll.TanpaRagdoll, QueryTriggerInteraction.Ignore)
                && tembok.normal.y < 0.5f && tembok.collider.GetComponentInParent<StuntBike>() == null) return;
            transform.position += transform.forward * langkah;
        }
    }
}
