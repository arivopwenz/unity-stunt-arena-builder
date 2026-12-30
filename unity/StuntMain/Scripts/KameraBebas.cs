using StuntCharacters;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StuntMain
{
    /// Kamera bebas untuk cinematic manual, tanpa karakter, plus kamera statis di tiap stage.
    /// F = masuk/keluar.  [ dan ] = kamera stage sebelumnya/berikutnya.  1-9, 0 = langsung ke stage 1-10.
    /// WASD = gerak, E/Q = naik/turun, Shift = cepat, klik kanan + geser = lihat, scroll = kecepatan, Z/X = zoom.
    /// H = munculkan karakter: kamera tetap diam dan WASD mengendalikan karakter.
    [DefaultExecutionOrder(1100)]
    public class KameraBebas : MonoBehaviour
    {
        [Tooltip("Induk semua kamera stage. Geser anak-anaknya di Scene untuk mengubah angle")] public Transform kameraStage;
        [Tooltip("Kecepatan terbang (m/s)")] public float kecepatan = 14f;
        public float kaliCepat = 3.5f;
        [Tooltip("Detik sampai gerakan halus. Makin besar makin sinematik")] public float halusGerak = 0.35f;
        public float halusPutar = 0.12f;
        public float sensitif = 0.10f;
        public float fovBebas = 50f;

        public bool Aktif { get; private set; }
        public int Stage { get; private set; }
        public bool KarakterTampil { get; private set; }

        Camera cam;
        KameraStunt ikut;
        GantiKarakter ganti;
        NyawaPemain nyawa;
        Vector3 pos, laju, percepatan;
        float yaw, pitch, yawMau, pitchMau, vYaw, vPitch, fov, fovMau, vFov;
        bool naikMotor;
        Vector3 lajuMotor;
        string pesan = "", bantuan = "";
        float sampai;
        GUIStyle gaya;

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            ikut = GetComponent<KameraStunt>();
            ganti = GetComponent<GantiKarakter>();
            nyawa = GetComponent<NyawaPemain>();
            Aktif = false; KarakterTampil = true; Stage = -1; sampai = 0f;
        }

        public int JumlahStage { get { return kameraStage != null ? kameraStage.childCount : 0; } }

        void LateUpdate()
        {
            Keyboard k = Keyboard.current;
            if (k == null || cam == null) return;
            if (k.fKey.wasPressedThisFrame) { if (Aktif) Keluar(); else Masuk(); }
            if (k.rightBracketKey.wasPressedThisFrame) KeStage(Stage + 1);
            else if (k.leftBracketKey.wasPressedThisFrame) KeStage(Stage < 0 ? -1 : Stage - 1);
            if (!Aktif) return;
            if (k.hKey.wasPressedThisFrame) { if (KarakterTampil) Sembunyi(); else Muncul(); }
            if (!KarakterTampil)
                for (int i = 0; i < 10; i++)
                    if (k[i == 9 ? Key.Digit0 : Key.Digit1 + i].wasPressedThisFrame) KeStage(i);

            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Mouse m = Mouse.current;
            if (m != null && m.rightButton.isPressed)
            {
                Vector2 g = m.delta.ReadValue() * (sensitif * cam.fieldOfView / 60f);
                yawMau += g.x; pitchMau = Mathf.Clamp(pitchMau - g.y, -88f, 88f);
            }
            yaw = Mathf.SmoothDamp(yaw, yawMau, ref vYaw, halusPutar, 9999f, dt);
            pitch = Mathf.SmoothDamp(pitch, pitchMau, ref vPitch, halusPutar, 9999f, dt);
            Quaternion arah = Quaternion.Euler(pitch, yaw, 0f); // horizon selalu datar

            Vector3 mau = Vector3.zero;
            if (!KarakterTampil)
            {
                if (m != null)
                {
                    float s = m.scroll.ReadValue().y;
                    if (Mathf.Abs(s) > 0.01f) { kecepatan = Mathf.Clamp(kecepatan * (s > 0f ? 1.2f : 1f / 1.2f), 0.5f, 120f); Pesan("Kecepatan " + kecepatan.ToString("F1") + " m/s", ""); }
                }
                if (k.wKey.isPressed) mau += Vector3.forward;
                if (k.sKey.isPressed) mau += Vector3.back;
                if (k.dKey.isPressed) mau += Vector3.right;
                if (k.aKey.isPressed) mau += Vector3.left;
                mau = arah * mau;
                if (k.eKey.isPressed) mau += Vector3.up;
                if (k.qKey.isPressed) mau += Vector3.down;
                mau = Vector3.ClampMagnitude(mau, 1f) * (kecepatan * (k.leftShiftKey.isPressed ? kaliCepat : 1f));
            }
            laju = Vector3.SmoothDamp(laju, mau, ref percepatan, halusGerak, 9999f, dt);
            if (mau == Vector3.zero && laju.sqrMagnitude < 0.0004f) laju = Vector3.zero;
            pos += laju * dt;
            pos.y = Mathf.Max(pos.y, 0.8f);

            float z = (k.xKey.isPressed ? 1f : 0f) - (k.zKey.isPressed ? 1f : 0f);
            fovMau = Mathf.Clamp(fovMau + z * fovMau * 0.7f * dt, 8f, 90f);
            fov = Mathf.SmoothDamp(fov, fovMau, ref vFov, 0.15f, 9999f, dt);
            transform.SetPositionAndRotation(pos, arah);
            cam.fieldOfView = fov;
        }

        public void Masuk()
        {
            if (Aktif) return;
            if (nyawa != null && nyawa.Mati) return;
            Aktif = true; Stage = -1; KarakterTampil = true;
            Vector3 e = transform.eulerAngles;
            Pasang(transform.position, e.y, Mathf.DeltaAngle(0f, e.x), cam.fieldOfView);
            fovMau = fovBebas;
            if (ikut != null) ikut.enabled = false;
            Sembunyi();
            Pesan("KAMERA BEBAS", "WASD gerak   E/Q naik/turun   Shift cepat   Klik kanan + geser lihat   Scroll kecepatan   Z/X zoom   [ ] kamera stage   H karakter   F keluar");
        }

        public void Keluar()
        {
            if (!Aktif) return;
            if (!KarakterTampil) Muncul();
            Aktif = false; Stage = -1; sampai = 0f;
            if (ikut != null) ikut.enabled = true;
        }

        public void KeStage(int i)
        {
            int n = JumlahStage;
            if (n == 0) return;
            if (!Aktif) Masuk();
            if (!Aktif) return;
            Stage = ((i % n) + n) % n;
            Transform t = kameraStage.GetChild(Stage);
            Camera c = t.GetComponent<Camera>();
            Vector3 e = t.eulerAngles;
            Pasang(t.position, e.y, Mathf.DeltaAngle(0f, e.x), c != null ? c.fieldOfView : fovBebas);
            Pesan("Kamera " + (Stage + 1) + "/" + n + "   " + t.name, "");
        }

        void Pasang(Vector3 p, float y, float x, float f)
        {
            pos = p; yaw = yawMau = y; pitch = pitchMau = x; fov = fovMau = f;
            laju = percepatan = Vector3.zero; vYaw = vPitch = vFov = 0f;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(pitch, yaw, 0f));
            cam.fieldOfView = fov;
        }

        void Sembunyi()
        {
            BikeRider p = ganti != null ? ganti.Pemain : null;
            if (p == null || !KarakterTampil || (nyawa != null && nyawa.Mati)) return;
            if (p.Busy || p.Jatuh) p.Lepas(); // sedang naik/turun motor atau jatuh
            naikMotor = p.OnBike; lajuMotor = p.bike.Kecepatan;
            if (nyawa != null) nyawa.enabled = false;
            ganti.enabled = false;
            p.gameObject.SetActive(false);
            p.bike.gameObject.SetActive(false);
            KarakterTampil = false;
        }

        void Muncul()
        {
            BikeRider p = ganti != null ? ganti.Pemain : null;
            if (p == null || KarakterTampil) return;
            p.bike.gameObject.SetActive(true);
            p.gameObject.SetActive(true);
            p.bike.Pindah(p.bike.transform.position, p.bike.transform.rotation, naikMotor ? lajuMotor : Vector3.zero);
            if (naikMotor) p.NaikLangsung();
            ganti.enabled = true;
            if (nyawa != null) nyawa.enabled = true;
            KarakterTampil = true;
            if (Aktif) Pesan("Karakter tampil, kamera diam", "WASD mengendalikan karakter   H sembunyikan lagi");
        }

        void Pesan(string a, string b) { pesan = a; bantuan = b; sampai = Time.unscaledTime + (b.Length > 0 ? 6f : 1.8f); }

        // tulisan hilang sendiri, dan tidak ikut di rekaman F9/F10
        void OnGUI()
        {
            if (!Aktif || Event.current.type != EventType.Repaint) return;
            float a = Mathf.Clamp01((sampai - Time.unscaledTime) / 0.5f);
            if (a <= 0f) return;
            if (gaya == null) gaya = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter };
            Teks(pesan, Screen.height * 0.90f, 0.036f, FontStyle.Bold, a);
            Teks(bantuan, Screen.height * 0.95f, 0.020f, FontStyle.Normal, a);
        }

        void Teks(string s, float bawah, float ukuran, FontStyle f, float a)
        {
            if (s.Length == 0) return;
            gaya.alignment = TextAnchor.LowerCenter; gaya.normal.textColor = Color.white; gaya.wordWrap = false;
            gaya.fontSize = Mathf.RoundToInt(Screen.height * ukuran); gaya.fontStyle = f;
            Rect r = new Rect(0f, bawah - 100f, Screen.width, 100f);
            Color c = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, a * 0.75f); GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), s, gaya);
            GUI.color = new Color(1f, 1f, 1f, a); GUI.Label(r, s, gaya);
            GUI.color = c;
        }
    }
}
