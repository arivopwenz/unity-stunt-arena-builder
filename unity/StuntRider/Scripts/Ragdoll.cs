using System.Collections.Generic;
using UnityEngine;

namespace StuntCharacters
{
    /// Ragdoll fisika untuk semua karakter dan NPC: 11 bagian tubuh dengan sendi yang dibatasi seperti manusia,
    /// lemas tapi berbobot, mengapung di air, lalu bangun lagi dengan halus.
    /// Fisika dibuat hanya saat jatuh dan dibuang lagi sesudahnya, jadi tidak membebani FPS.
    [DefaultExecutionOrder(600)]
    public class Ragdoll : MonoBehaviour
    {
        public const int Lapisan = 10, LapisanMotor = 11, TanpaRagdoll = ~(1 << Lapisan);
        public static readonly List<Ragdoll> Semua = new List<Ragdoll>();

        [Header("Ukuran tubuh (diisi otomatis)")]
        public float tinggi = 1.8f, massa = 75f;
        public float kepala = 0.1f, kepalaY = 1.65f, kepalaZ, lengan = 0.07f, siku = 0.06f, paha = 0.09f, betis = 0.08f;
        [Tooltip("lebar, tinggi, tebal, pusat Y, pusat Z")] public float[] pinggul = new float[5], dada = new float[5];
        [HideInInspector] public Transform[] tulang;
        [HideInInspector] public Vector3[] posRest;
        [HideInInspector] public Quaternion[] rotRest;

        [Header("Bangun")]
        [Tooltip("Detik paling cepat bangun")] public float minimal = 1.8f;
        [Tooltip("Detik paling lama tergeletak")] public float maksimal = 6f;
        public float lamaBangun = 1.5f;
        public float tinggiAir;

        public bool Aktif { get; private set; }
        public bool Bangkit { get { return bangun > 0f; } }
        /// true = tetap tergeletak sampai dihentikan (misalnya mati)
        public bool TahanBangun { get; set; }
        public float Lama { get; private set; }
        public Vector3 Kecepatan { get { return Aktif && badan[0] != null ? badan[0].linearVelocity : Vector3.zero; } }
        public Transform Pinggul { get { return tulang != null && tulang.Length > 0 ? tulang[0] : null; } }
        public bool Diam { get { return diam > 0.6f; } }

        readonly Rigidbody[] badan = new Rigidbody[11];
        readonly List<GameObject> kolider = new List<GameObject>();
        readonly List<Collider> kol = new List<Collider>();
        readonly Dictionary<string, Transform> nama = new Dictionary<string, Transform>();
        Transform[] semuaTulang;
        Vector3[] posAsal;
        Quaternion[] rotSimpan;
        Transform induk;
        Vector3 pinggulPos;
        Quaternion pinggulRot;
        Animator animator;
        SkinnedMeshRenderer[] kulit;
        bool[] offscreenAsal;
        PhysicsMaterial licin;
        float diam, bangun, jeda;

        void Siap()
        {
            if (nama.Count > 0 && animator != null) return;
            animator = GetComponent<Animator>();
            kulit = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            offscreenAsal = new bool[kulit.Length];
            foreach (Transform t in tulang) nama[t.name] = t;
            semuaTulang = tulang[0].GetComponentsInChildren<Transform>(true);
            posAsal = new Vector3[semuaTulang.Length]; rotSimpan = new Quaternion[semuaTulang.Length];
            for (int i = 0; i < semuaTulang.Length; i++) posAsal[i] = semuaTulang[i].localPosition;
            induk = tulang[0].parent;
            licin = new PhysicsMaterial("Ragdoll") { dynamicFriction = 0.55f, staticFriction = 0.6f, bounciness = 0.12f };
        }

        Transform T(string n) { Transform t; return nama.TryGetValue(n, out t) ? t : null; }

        /// Jatuhkan tubuh dengan kecepatan awal. titik = tempat terkena.
        public void Mulai(Vector3 kecepatan, Vector3 titik, float pukul)
        {
            if (tulang == null || tulang.Length == 0) return;
            if (Aktif) { Tambah(kecepatan * 0.5f); return; }
            Siap();
            bangun = 0f;
            if (animator != null) animator.enabled = false;

            // simpan pose sekarang, bangun fisika pada pose istirahat supaya batas sendi benar, lalu kembalikan posenya
            int n = semuaTulang.Length;
            Vector3 hp = tulang[0].position; Quaternion hr = tulang[0].rotation;
            for (int i = 0; i < n; i++) rotSimpan[i] = semuaTulang[i].localRotation;
            for (int i = 0; i < tulang.Length; i++) tulang[i].SetPositionAndRotation(transform.TransformPoint(posRest[i]), transform.rotation * rotRest[i]);
            tulang[0].SetParent(null, true);
            Bangun();
            tulang[0].SetPositionAndRotation(hp, hr);
            for (int i = 1; i < n; i++) { semuaTulang[i].localRotation = rotSimpan[i]; semuaTulang[i].localPosition = posAsal[i]; }
            Physics.SyncTransforms();

            Vector3 putar = Vector3.Cross(Vector3.up, kecepatan) * Random.Range(0.10f, 0.28f) + Random.insideUnitSphere * 1.6f;
            putar = Vector3.ClampMagnitude(putar, 9f);
            Vector3 pusat = badan[1].position;
            for (int i = 0; i < 11; i++)
            {
                if (badan[i] == null) continue;
                badan[i].angularVelocity = putar;
                badan[i].linearVelocity = kecepatan + Vector3.Cross(putar, badan[i].position - pusat) + Random.insideUnitSphere * (0.5f + kecepatan.magnitude * 0.05f);
                if (pukul > 0f)
                {
                    float d = Vector3.Distance(badan[i].position, titik);
                    badan[i].linearVelocity += kecepatan.normalized * (pukul * Mathf.Clamp01(1.2f - d / Mathf.Max(0.3f, tinggi * 0.5f)));
                }
            }
            for (int i = 0; i < kulit.Length; i++) { offscreenAsal[i] = kulit[i].updateWhenOffscreen; kulit[i].updateWhenOffscreen = true; }
            Aktif = true; TahanBangun = false; Lama = 0f; diam = 0f;
            Semua.Add(this);
        }

        public void Tambah(Vector3 v) { foreach (Rigidbody b in badan) if (b != null) b.linearVelocity += v; }

        // ------------------------------------------------------------ membangun tubuh
        void Bangun()
        {
            Vector3 kanan = transform.right, atas = transform.up, depan = transform.forward;
            Transform dadaT = T("Spine1") != null ? T("Spine1") : T("Spine2") != null ? T("Spine2") : T("Spine");
            Transform hips = tulang[0], head = T("Head");
            badan[0] = Badan(hips, 0.16f);
            Kotak(hips, pinggul);
            badan[1] = Badan(dadaT, 0.30f);
            Kotak(dadaT, dada);
            Sendi(1, 0, kanan, atas, -18f, 42f, 28f, 20f);
            badan[2] = Badan(head, 0.07f);
            Bola(head, transform.TransformPoint(new Vector3(0f, kepalaY, kepalaZ)), kepala * 1.05f);
            Sendi(2, 1, kanan, atas, -35f, 45f, 45f, 28f);
            for (int s = 0; s < 2; s++)
            {
                string k = s == 0 ? "Left" : "Right";
                Transform a = T(k + "Arm"), f = T(k + "ForeArm"), h = T(k + "Hand"), u = T(k + "UpLeg"), l = T(k + "Leg"), t = T(k + "Foot"), j = T(k + "ToeBase");
                int i = 3 + s * 4;
                Vector3 da = (f.position - a.position).normalized, df = (h.position - f.position).normalized;
                Vector3 du = (l.position - u.position).normalized, dl = (t.position - l.position).normalized;
                badan[i] = Badan(a, 0.035f);
                Kapsul(a, a.position, f.position, lengan);
                Sendi(i, 1, Maju(da, depan), da, -45f, 100f, 50f, 65f);
                badan[i + 1] = Badan(f, 0.03f);
                Kapsul(f, f.position, h.position, siku);
                Bola(h, h.position + df * (0.045f * tinggi), Mathf.Max(0.05f, siku * 0.95f));
                Sendi(i + 1, i, Maju(df, depan), df, -4f, 125f, 25f, 8f);
                badan[i + 2] = Badan(u, 0.11f);
                Kapsul(u, u.position, l.position, paha);
                Sendi(i + 2, 0, Maju(du, depan), du, -25f, 95f, 20f, 32f);
                badan[i + 3] = Badan(l, 0.06f);
                Kapsul(l, l.position, t.position, betis);
                Vector3 ujung = j != null ? j.position + (j.position - t.position) * 0.35f : t.position + depan * (0.1f * tinggi);
                Kapsul(t, t.position - atas * (betis * 0.2f), ujung, Mathf.Max(0.04f, betis * 0.62f));
                Sendi(i + 3, i + 2, Maju(dl, -depan), dl, -4f, 125f, 6f, 6f);
            }
            // bagian yang bertumpuk pada pose istirahat tidak saling menabrak
            for (int x = 0; x < kol.Count; x++)
                for (int y = x + 1; y < kol.Count; y++)
                {
                    Vector3 arah; float jarak;
                    if (kol[x].attachedRigidbody == kol[y].attachedRigidbody) continue;
                    if (Physics.ComputePenetration(kol[x], kol[x].transform.position, kol[x].transform.rotation, kol[y], kol[y].transform.position, kol[y].transform.rotation, out arah, out jarak))
                        Physics.IgnoreCollision(kol[x], kol[y]);
                }
        }

        /// sumbu putar yang menggerakkan arah d ke tujuan
        static Vector3 Maju(Vector3 d, Vector3 tujuan) { Vector3 a = Vector3.Cross(d, tujuan).normalized; return Vector3.Dot(Quaternion.AngleAxis(10f, a) * d, tujuan) > Vector3.Dot(d, tujuan) ? a : -a; }

        Rigidbody Badan(Transform t, float bagian)
        {
            Rigidbody b = t.gameObject.AddComponent<Rigidbody>();
            b.mass = massa * bagian;
            b.linearDamping = 0.04f; b.angularDamping = 0.5f;
            b.interpolation = RigidbodyInterpolation.Interpolate;
            b.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            b.solverIterations = 12; b.solverVelocityIterations = 3;
            b.maxAngularVelocity = 16f; b.maxDepenetrationVelocity = 2.5f;
            b.sleepThreshold = 0.03f;
            return b;
        }

        void Sendi(int anak, int ortu, Vector3 sumbu, Vector3 batang, float min, float maks, float puntir, float samping)
        {
            Transform t = badan[anak].transform;
            ConfigurableJoint j = t.gameObject.AddComponent<ConfigurableJoint>();
            j.connectedBody = badan[ortu];
            j.anchor = Vector3.zero;
            j.axis = t.InverseTransformDirection(sumbu);
            j.secondaryAxis = t.InverseTransformDirection(batang);
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
            j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited;
            // PhysX menghitung sudut X terbalik dari Quaternion.AngleAxis
            j.lowAngularXLimit = new SoftJointLimit { limit = -maks }; j.highAngularXLimit = new SoftJointLimit { limit = -min };
            j.angularYLimit = new SoftJointLimit { limit = puntir }; j.angularZLimit = new SoftJointLimit { limit = samping };
            j.rotationDriveMode = RotationDriveMode.Slerp;
            // redaman sendi: tubuh terasa berat, tidak seperti karet
            j.slerpDrive = new JointDrive { positionSpring = 0f, positionDamper = massa * tinggi * tinggi * 0.016f, maximumForce = 1e6f };
            j.projectionMode = JointProjectionMode.PositionAndRotation; j.projectionDistance = 0.06f; j.projectionAngle = 25f;
            j.enablePreprocessing = false; j.enableCollision = false;
        }

        Transform Wadah(Transform t, Vector3 pos, Quaternion rot)
        {
            GameObject g = new GameObject("kol") { layer = Lapisan };
            kolider.Add(g);
            g.transform.SetPositionAndRotation(pos, rot);
            g.transform.SetParent(t, true);
            return g.transform;
        }
        void Catat(Collider c) { c.sharedMaterial = licin; kol.Add(c); }
        void Kotak(Transform t, float[] u)
        {
            Transform w = Wadah(t, transform.TransformPoint(new Vector3(0f, u[3], u[4])), transform.rotation);
            BoxCollider c = w.gameObject.AddComponent<BoxCollider>(); c.size = new Vector3(u[0] * 0.92f, u[1], u[2] * 0.92f); Catat(c);
        }
        void Bola(Transform t, Vector3 p, float r) { SphereCollider c = Wadah(t, p, Quaternion.identity).gameObject.AddComponent<SphereCollider>(); c.radius = r; Catat(c); }
        void Kapsul(Transform t, Vector3 a, Vector3 b, float r)
        {
            CapsuleCollider c = Wadah(t, (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, b - a)).gameObject.AddComponent<CapsuleCollider>();
            c.radius = r; c.height = Vector3.Distance(a, b) + r * 0.9f; Catat(c);
        }

        void Buang()
        {
            foreach (Rigidbody b in badan) if (b != null) { ConfigurableJoint j = b.GetComponent<ConfigurableJoint>(); if (j != null) DestroyImmediate(j); }
            for (int i = 0; i < 11; i++) { if (badan[i] != null) DestroyImmediate(badan[i]); badan[i] = null; }
            foreach (GameObject g in kolider) if (g != null) DestroyImmediate(g);
            kolider.Clear(); kol.Clear();
            for (int i = 0; i < kulit.Length; i++) kulit[i].updateWhenOffscreen = offscreenAsal[i];
            Aktif = false;
            Semua.Remove(this);
        }

        /// Berhenti seketika dan kembali ke animasi.
        public void Hentikan()
        {
            if (Aktif)
            {
                Buang();
                tulang[0].SetParent(induk, true);
                for (int i = 0; i < semuaTulang.Length; i++) { semuaTulang[i].localPosition = posAsal[i]; semuaTulang[i].localRotation = rotSimpan[i]; }
                if (animator != null) animator.enabled = true;
            }
            bangun = 0f; TahanBangun = false;
        }

        /// Bangun halus dari posisi tergeletak.
        public void BangunBerdiri()
        {
            if (!Aktif) return;
            pinggulPos = tulang[0].position; pinggulRot = tulang[0].rotation;
            Transform kp = T("Head");
            Vector3 badanAtas = kp != null ? kp.position - pinggulPos : tulang[0].up, muka = badan[1].rotation * Quaternion.Inverse(rotRest[System.Array.IndexOf(tulang, badan[1].transform)]) * Vector3.forward;
            badanAtas.y = 0f;
            Vector3 hadap = muka; hadap.y = 0f;
            if (hadap.magnitude < 0.5f && badanAtas.sqrMagnitude > 0.01f) hadap = muka.y > 0f ? -badanAtas : badanAtas;
            for (int i = 0; i < semuaTulang.Length; i++) rotSimpan[i] = semuaTulang[i].localRotation;
            Buang();
            RaycastHit h;
            Vector3 tanah = pinggulPos - Vector3.up * 0.2f;
            if (Physics.Raycast(pinggulPos + Vector3.up * 0.6f, Vector3.down, out h, 4f, TanpaRagdoll, QueryTriggerInteraction.Ignore)) tanah = h.point;
            transform.SetPositionAndRotation(tanah, Quaternion.LookRotation(hadap.sqrMagnitude > 0.001f ? hadap : Vector3.forward));
            tulang[0].SetParent(induk, true);
            for (int i = 0; i < semuaTulang.Length; i++) semuaTulang[i].localPosition = posAsal[i];
            tulang[0].SetPositionAndRotation(pinggulPos, pinggulRot);
            if (animator != null) animator.enabled = true;
            bangun = 0.0001f;
        }

        void FixedUpdate()
        {
            if (!Aktif) return;
            float dt = Time.fixedDeltaTime;
            for (int i = 0; i < 11; i++)
            {
                Rigidbody b = badan[i];
                if (b == null) continue;
                float dalam = tinggiAir - b.position.y;
                if (dalam > -0.1f)
                {
                    // mengapung lemas sebentar lalu pelan-pelan tenggelam
                    float apung = Mathf.Clamp01(dalam * 1.6f + 0.2f) * Mathf.Lerp(1.12f, 0.86f, Lama * 0.12f);
                    b.linearVelocity = b.linearVelocity * Mathf.Exp(-3.2f * dt) - Physics.gravity * (apung * dt);
                    b.angularVelocity *= Mathf.Exp(-2.5f * dt);
                }
            }
        }

        void Update()
        {
            if (!Aktif) return;
            float dt = Time.deltaTime;
            Lama += dt;
            diam = badan[0].linearVelocity.sqrMagnitude < 0.3f ? diam + dt : 0f;
        }

        public bool SiapBangun { get { return Aktif && !TahanBangun && Lama > minimal && (Diam || Lama > maksimal); } }

        void LateUpdate()
        {
            if (Aktif)
            {
                // akar mengikuti pinggul (pinggul sedang lepas dari akar), dipakai kamera dan logika permainan
                transform.position = tulang[0].position - Vector3.up * (tinggi * 0.45f);
                return;
            }
            if (bangun <= 0f) return;
            bangun += Time.deltaTime / Mathf.Max(0.1f, lamaBangun);
            if (bangun >= 1f) { bangun = 0f; return; }
            // tahap 1: dari tergeletak ke jongkok bertumpu, tahap 2: jongkok ke berdiri
            float campur = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(bangun / 0.55f)), jongkok = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((bangun - 0.42f) / 0.58f));
            Jongkok(jongkok);
            Vector3 p = Vector3.Lerp(pinggulPos, tulang[0].position, campur);
            tulang[0].SetPositionAndRotation(p, Quaternion.Slerp(pinggulRot, tulang[0].rotation, campur));
            for (int i = 1; i < semuaTulang.Length; i++)
                semuaTulang[i].localRotation = Quaternion.Slerp(rotSimpan[i], semuaTulang[i].localRotation, campur);
        }

        void Jongkok(float w)
        {
            if (w < 0.002f) return;
            Vector3 kanan = transform.right, depan = transform.forward;
            Transform u = T("LeftUpLeg"), l = T("LeftLeg"), f = T("LeftFoot");
            float panjang = Vector3.Distance(u.position, l.position) + Vector3.Distance(l.position, f.position), q = 74f * w;
            tulang[0].position -= transform.up * (panjang * (1f - Mathf.Cos(q * Mathf.Deg2Rad)));
            Putar(tulang[0], kanan, 24f * w);
            Transform d = T("Spine1") != null ? T("Spine1") : T("Spine");
            if (d != null) Putar(d, kanan, 26f * w);
            if (T("Head") != null) Putar(T("Head"), kanan, -22f * w);
            for (int s = 0; s < 2; s++)
            {
                string k = s == 0 ? "Left" : "Right"; float m = s == 0 ? -1f : 1f;
                Putar(T(k + "UpLeg"), kanan, -q - 24f * w); Putar(T(k + "UpLeg"), Vector3.up, m * 14f * w);
                Putar(T(k + "Leg"), kanan, 2f * q); Putar(T(k + "Foot"), kanan, -q);
                Putar(T(k + "Arm"), kanan, -46f * w); Putar(T(k + "Arm"), depan, m * 8f * w);
                Putar(T(k + "ForeArm"), kanan, -14f * w);
            }
        }
        static void Putar(Transform t, Vector3 sumbu, float derajat) { if (t != null) t.rotation = Quaternion.AngleAxis(derajat, sumbu) * t.rotation; }

        /// Motor yang lewat menyibak tubuh yang tergeletak.
        public static void Sibak(Vector3 pusat, Vector3 v, float jari, float dt)
        {
            for (int i = 0; i < Semua.Count; i++)
            {
                Ragdoll r = Semua[i];
                if (r.badan[0] == null || (r.badan[0].position - pusat).sqrMagnitude > 16f) continue;
                foreach (Rigidbody b in r.badan)
                {
                    if (b == null) continue;
                    Vector3 d = b.position - pusat; float m = d.magnitude;
                    if (m > jari || m < 0.001f) continue;
                    Vector3 mau = v * 0.8f + d / m * 4f + Vector3.up * 1.5f;
                    b.linearVelocity = Vector3.Lerp(b.linearVelocity, mau, 1f - Mathf.Exp(-14f * dt));
                }
            }
        }

        void OnDestroy() { Semua.Remove(this); if (Aktif && tulang[0] != null && tulang[0].parent == null) Destroy(tulang[0].gameObject); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Kosongkan() { Semua.Clear(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Tabrakan() { Physics.IgnoreLayerCollision(Lapisan, LapisanMotor, true); }
    }
}
