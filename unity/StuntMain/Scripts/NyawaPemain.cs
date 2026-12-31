using StuntCharacters;
using UnityEngine;

namespace StuntMain
{
    /// Teriak saat jatuh dari tinggi, mati saat tercebur, lalu muncul lagi di start.
    public class NyawaPemain : MonoBehaviour
    {
        public AudioClip teriakTinggi, teriakSedang, teriakBerat, cebur, mendarat;
        [Tooltip("Tinggi permukaan laut")] public float tinggiAir = 0f;
        [Tooltip("Teriak kalau jatuh secepat ini (m/s) dan tanah masih jauh")] public float lajuTeriak = 9f;
        public float detikMati = 2.6f;
        [Tooltip("Teriakan pendek saat pemain tertabrak")] public AudioClip[] kaget;
        [Range(0f, 1f)] public float volume = 0.85f;

        public bool Mati { get; private set; }

        GantiKarakter ganti;
        LayarMati layar;
        AudioSource suara;
        BikeRider korban, terakhir;
        bool sudahTeriak, tadiUdara, tadiRebah;
        float sejak;

        void OnEnable()
        {
            ganti = GetComponent<GantiKarakter>();
            layar = GetComponent<LayarMati>();
            if (suara == null) { suara = gameObject.AddComponent<AudioSource>(); suara.playOnAwake = false; suara.spatialBlend = 0f; suara.priority = 0; }
            Mati = false; sudahTeriak = tadiUdara = false; korban = terakhir = null;
            if (layar != null) layar.enabled = false;
        }

        void Update()
        {
            BikeRider p = ganti != null ? ganti.Pemain : null;
            if (p == null) return;
            if (Mati)
            {
                sejak += Time.deltaTime;
                if (korban != null && sejak < detikMati && !korban.Jatuh)
                    korban.transform.position += Vector3.down * (Mathf.Lerp(3.2f, 0.5f, sejak / 0.8f) * Time.deltaTime);
                if (sejak >= detikMati) Hidup();
                return;
            }
            if (p != terakhir) { terakhir = p; tadiUdara = false; }

            bool motor = p.OnBike;
            Vector3 pos = motor ? p.bike.transform.position : p.transform.position;
            float turun = motor ? -p.bike.Kecepatan.y : -p.LajuTegak;
            bool udara = motor ? !p.bike.DiTanah : p.DiUdara;
            if (!udara)
            {
                sudahTeriak = false;
                if (tadiUdara && !motor && p.KerasMendarat > 3f) suara.PlayOneShot(mendarat, Mathf.Clamp01(p.KerasMendarat / 16f) * 0.6f * volume);
            }
            else if (!sudahTeriak && turun > lajuTeriak && !p.Busy && Jauh(pos))
            {
                sudahTeriak = true;
                float t = Tinggi(p);
                suara.pitch = Random.Range(0.94f, 1.07f);
                suara.PlayOneShot(t > 2.2f ? teriakBerat : t > 1.85f ? teriakSedang : teriakTinggi, volume);
            }
            tadiUdara = udara;
            bool rebah = p.Jatuh;
            if (rebah && !tadiRebah)
            {
                suara.PlayOneShot(mendarat, 0.9f * volume);
                if (kaget != null && kaget.Length > 0 && !sudahTeriak)
                {
                    float tg = p.Tubuh != null ? p.Tubuh.tinggi : 1.8f;
                    suara.pitch = Mathf.Clamp(1.8f / tg, 0.72f, 1.05f) * Random.Range(0.95f, 1.06f);
                    suara.PlayOneShot(kaget[Random.Range(0, kaget.Length)], volume);
                }
            }
            tadiRebah = rebah;
            if (pos.y < tinggiAir - (motor ? 0.1f : 0.5f)) Tewas(p, motor);
        }

        bool Jauh(Vector3 pos)
        {
            RaycastHit h;
            return !Physics.Raycast(pos + Vector3.up * 0.3f, Vector3.down, out h, 16f, Ragdoll.TanpaRagdoll, QueryTriggerInteraction.Ignore) || h.point.y < tinggiAir;
        }

        static float Tinggi(BikeRider p)
        {
            Transform kepala = null;
            foreach (Transform t in p.GetComponentsInChildren<Transform>()) if (t.name == "Head") { kepala = t; break; }
            return kepala != null && !p.OnBike ? kepala.position.y - p.transform.position.y + 0.2f : p.bike != null ? 1.78f * p.bike.size : 1.8f;
        }

        void Tewas(BikeRider p, bool motor)
        {
            Mati = true; sejak = 0f; korban = p;
            suara.Stop(); suara.pitch = 1f;
            if (motor)
            {
                p.Lepas();                                  // suara cebur sudah dari motor
                p.bike.Pindah(p.bike.transform.position, p.bike.transform.rotation, p.bike.Kecepatan * 0.15f);
            }
            else suara.PlayOneShot(cebur, volume);
            Vector3 vm = motor ? p.bike.Kecepatan * 4f : new Vector3(0f, p.LajuTegak, 0f);
            if (!p.Jatuh) p.transform.rotation = Quaternion.Euler(0f, p.transform.eulerAngles.y, 0f);
            p.Dikunci = true; p.Tenggelam = true;
            if (p.Tubuh != null)
            {
                if (p.Tubuh.Aktif) p.Tubuh.TahanBangun = true;
                else { p.Jatuhkan(vm * 0.35f, p.transform.position + Vector3.up, 0f); p.Tenggelam = true; }
            }
            if (layar != null) { layar.mulai = Time.unscaledTime; layar.lama = detikMati; layar.enabled = true; }
        }

        void Hidup()
        {
            korban.Dikunci = false; korban.Tenggelam = false;
            korban.BerhentiJatuh();
            Mati = false; sudahTeriak = tadiUdara = false;
            ganti.KeStart();
        }
    }
}
