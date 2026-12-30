using StuntCharacters;
using StuntSuara;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StuntMain
{
    /// 1-9 dan 0 = ganti karakter, P = joget (tekan lagi untuk joget berikutnya), G = jatuh ragdoll, R = kembali ke start.
    /// Hanya karakter yang dipakai yang aktif, jadi lebih ringan.
    public class GantiKarakter : MonoBehaviour
    {
        [Tooltip("Urutan tombol 1, 2, 3 ... 9, 0")] public BikeRider[] karakter;
        public int aktif;
        public Vector3 start = new Vector3(0f, 150.1f, -17f);

        static readonly Key[] Angka = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0 };
        static readonly Key[] Numpad = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9, Key.Numpad0 };
        KameraStunt kamera;
        SuaraLatar latar;
        NyawaPemain nyawa;

        public BikeRider Pemain { get { return karakter != null && aktif >= 0 && aktif < karakter.Length ? karakter[aktif] : null; } }

        void OnEnable()
        {
            kamera = GetComponent<KameraStunt>();
            latar = GetComponent<SuaraLatar>();
            nyawa = GetComponent<NyawaPemain>();
        }

        void Update()
        {
            Keyboard k = Keyboard.current;
            BikeRider p = Pemain;
            if (k == null || p == null || (nyawa != null && nyawa.Mati)) return;
            for (int i = 0; i < Angka.Length && i < karakter.Length; i++)
                if (k[Angka[i]].wasPressedThisFrame || k[Numpad[i]].wasPressedThisFrame) { Ganti(i); return; }
            if (k.pKey.wasPressedThisFrame) p.JogetBerikutnya();

            if (k.gKey.wasPressedThisFrame && !p.Jatuh) p.Jatuhkan((p.OnBike ? p.bike.Kecepatan : p.transform.forward * (2f + p.LajuJalan)) + Vector3.up * 3f, p.transform.position + Vector3.up, 1f);
            if (!p.Busy && k.rKey.wasPressedThisFrame) KeStart();
        }

        public void Ganti(int i)
        {
            BikeRider lama = Pemain, baru = i >= 0 && i < karakter.Length ? karakter[i] : null;
            if (baru == null || baru == lama || lama.Busy) return;
            bool naik = lama.OnBike;
            Vector3 pMotor = lama.bike.transform.position, pBadan = lama.transform.position, v = lama.bike.Kecepatan;
            Quaternion rMotor = lama.bike.transform.rotation, rBadan = lama.transform.rotation;
            if (lama.Jatuh || lama.bike.Rebahan)
            {
                rMotor = rBadan = Quaternion.Euler(0f, lama.transform.eulerAngles.y, 0f);
                pMotor = pBadan + rMotor * Vector3.right * 1.6f + Vector3.up * 0.1f; v = Vector3.zero;
            }
            lama.Lepas();
            lama.gameObject.SetActive(false);
            lama.bike.gameObject.SetActive(false);

            aktif = i;
            baru.bike.transform.SetPositionAndRotation(pMotor, rMotor);
            baru.bike.gameObject.SetActive(true);
            baru.gameObject.SetActive(true);
            baru.bike.Pindah(pMotor, rMotor, naik ? v : Vector3.zero);
            if (naik) baru.NaikLangsung();
            else baru.transform.SetPositionAndRotation(pBadan, rBadan);
            if (kamera != null) kamera.target = baru;
            if (latar != null) latar.pemain = baru;
        }

        public void KeStart()
        {
            BikeRider p = Pemain;
            p.BerhentiJatuh();
            p.bike.Pindah(start, Quaternion.identity, Vector3.zero);
            if (!p.OnBike) p.transform.SetPositionAndRotation(start + new Vector3(-1.6f, 0f, 0f), Quaternion.identity);
            if (kamera != null) kamera.Langsung();
        }
    }
}
