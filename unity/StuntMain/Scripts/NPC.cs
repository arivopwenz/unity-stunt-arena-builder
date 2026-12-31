using StuntCharacters;
using UnityEngine;

namespace StuntMain
{
    /// Satu NPC di barisan: diam, jatuh jadi ragdoll saat ditabrak, bangun, lalu jalan kembali ke tempatnya.
    public class NPC : MonoBehaviour
    {
        public GameObject dekat, jauh;
        public Ragdoll ragdoll;
        public Animator animator;
        public CapsuleCollider badan;
        public PoseKarakter pose;
        public bool karakter7;
        [Tooltip("Pengali jarak mulai beranimasi")] public float kaliDekat = 1f;
        public float RoarLagi { get; set; }
        public float lajuJalan = 0.95f, jari = 0.55f;

        public enum Keadaan { Baris, Jatuh, Bangun, Jalan }
        public Keadaan Sekarang { get; private set; }
        public bool Berdiri { get { return Sekarang == Keadaan.Baris || Sekarang == Keadaan.Jalan; } }

        static float selang = 1f;
        SkinnedMeshRenderer kulit;
        /// Sembunyikan sesaat kalau tepat di depan lensa, supaya pemain tetap terlihat.
        public void DekatLensa(Vector3 mata)
        {
            if (kulit == null) kulit = dekat.GetComponentInChildren<SkinnedMeshRenderer>(true);
            bool tampil = Sekarang != Keadaan.Jatuh || (ragdoll.Pinggul.position - mata).sqrMagnitude > 7f;
            if (kulit.enabled != tampil) kulit.enabled = tampil;
        }

        static readonly int SpeedId = Animator.StringToHash("Speed");
        BarisanNPC barisan;
        Vector3 tempat;
        Quaternion hadap;
        float langkah, tunggu;
        bool sedia;

        public void Siap(BarisanNPC b)
        {
            barisan = b;
            if (!sedia) { tempat = transform.position; hadap = transform.rotation; sedia = true; }
            Pulang();
        }

        void Pulang()
        {
            ragdoll.Hentikan();
            transform.SetPositionAndRotation(tempat, hadap);
            dekat.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            badan.enabled = true; langkah = 0f; if (pose != null) pose.Berjalan = false;
            Sekarang = Keadaan.Baris;
            if (dekat.activeInHierarchy) animator.SetFloat(SpeedId, 0f);
        }

        public bool TampilDekat { get { return dekat.activeSelf; } }

        public void Tampilkan(bool d)
        {
            if (d == dekat.activeSelf) return;
            if (!d && Sekarang != Keadaan.Baris) return;
            jauh.SetActive(!d); dekat.SetActive(d);
            if (d) { animator.Play(0, 0, Mathf.Repeat(tempat.x * 0.37f + tempat.z * 0.21f, 1f)); animator.speed = 0.9f + Mathf.Repeat(tempat.x * 1.7f + tempat.z, 1f) * 0.2f; animator.Update(0f); }
        }

        void OnTriggerEnter(Collider lain)
        {
            Rigidbody b = lain.attachedRigidbody;
            if (b == null || !Berdiri || barisan == null) return;
            Vector3 v = b.isKinematic ? (transform.position - b.position).normalized * 6f : b.linearVelocity;
            bool tubuh = lain.gameObject.layer == Ragdoll.Lapisan, motor = b.GetComponent<StuntBike>() != null;
            float laju = v.magnitude;
            if (laju < (tubuh ? 2.2f : 1.6f)) return;
            if (motor) v *= 0.82f; else if (tubuh) v *= 0.7f; else if (!b.isKinematic) v *= Mathf.Clamp(b.mass / 40f, 0.25f, 0.8f);
            Vector3 samping = transform.position - b.position; samping.y = 0f;
            if (motor)
            {
                // tersibak ke kiri atau kanan jalur motor, jadi menabrak barisan di sampingnya
                Vector3 kanan = Vector3.Cross(Vector3.up, v).normalized;
                float sisi = Vector3.Dot(samping, kanan);
                sisi = Mathf.Abs(sisi) > 0.2f ? Mathf.Sign(sisi) : (selang = -selang);
                v += kanan * (sisi * laju * Random.Range(0.24f, 0.42f)); samping = Vector3.zero;
            }
            Jatuhkan(v + samping.normalized * (laju * 0.16f) + Vector3.up * (0.8f + laju * (motor ? Random.Range(0.10f, 0.20f) : 0.05f)), lain.ClosestPoint(transform.position + Vector3.up), motor);
            if (motor) b.linearVelocity *= 0.985f;
        }

        public void Jatuhkan(Vector3 v, Vector3 titik, bool keras)
        {
            if (!Berdiri) return;
            Tampilkan(true);
            Sekarang = Keadaan.Jatuh; badan.enabled = false;
            ragdoll.minimal = Random.Range(4f, 7f); ragdoll.maksimal = ragdoll.minimal + 5f;
            ragdoll.Mulai(Vector3.ClampMagnitude(v, 30f), titik, keras ? 3.5f : 1f);
            barisan.Terkena(transform.position, v.magnitude, keras);
        }

        public void Jalankan(float dt)
        {
            switch (Sekarang)
            {
                case Keadaan.Jatuh:
                    Vector3 p = ragdoll.transform.position;
                    if (p.y < tempat.y - 5f) { tunggu += dt; if (tunggu > 6f) { tunggu = 0f; Pulang(); } return; } // jatuh dari arena
                    tunggu = 0f;
                    if (!ragdoll.SiapBangun) return;
                    ragdoll.BangunBerdiri();
                    Vector3 pos = dekat.transform.position; Quaternion rot = dekat.transform.rotation;
                    transform.SetPositionAndRotation(pos, rot);
                    dekat.transform.SetPositionAndRotation(pos, rot);
                    Sekarang = Keadaan.Bangun;
                    return;
                case Keadaan.Bangun:
                    if (ragdoll.Bangkit) return;
                    badan.enabled = true; RoarLagi = Time.time + 8f;
                    Sekarang = Keadaan.Jalan;
                    return;
                case Keadaan.Jalan:
                    Vector3 d = tempat - transform.position; float naik = Mathf.Abs(d.y); d.y = 0f;
                    float jarak = d.magnitude;
                    if (naik > 1.5f || jarak > 60f) { Pulang(); return; }
                    if (jarak > 0.06f)
                    {
                        langkah = Mathf.MoveTowards(langkah, 1f, dt * 3f);
                        float cepat = 1.7f;
                        animator.speed = cepat;
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 260f * dt);
                        transform.position = Vector3.MoveTowards(transform.position, new Vector3(tempat.x, Mathf.MoveTowards(transform.position.y, tempat.y, dt), tempat.z), lajuJalan * cepat * langkah * dt);
                    }
                    else
                    {
                        langkah = Mathf.MoveTowards(langkah, 0f, dt * 4f);
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, hadap, 260f * dt);
                        if (langkah <= 0f && Quaternion.Angle(transform.rotation, hadap) < 0.5f) { transform.SetPositionAndRotation(tempat, hadap); animator.speed = 1f; Sekarang = Keadaan.Baris; }
                    }
                    if (pose != null) pose.Berjalan = Sekarang == Keadaan.Jalan;
                    animator.SetFloat(SpeedId, langkah);
                    return;
            }
        }
    }
}
