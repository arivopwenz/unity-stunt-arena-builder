using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace StuntMain
{
    /// Nama peta di layar saat mulai, dan pindah peta: M = peta berikutnya, N = peta sebelumnya.
    public class PetaInfo : MonoBehaviour
    {
        public int nomor = 1, jumlah = 5;
        public string judul = "";
        public string[] adegan;
        public Color warna = Color.white;
        float mulai; GUIStyle gaya; bool pindah;

        void OnEnable() { mulai = Time.realtimeSinceStartup; pindah = false; }
        void Update()
        {
            Keyboard k = Keyboard.current; if (k == null || pindah || adegan == null || adegan.Length == 0) return;
            int d = k.mKey.wasPressedThisFrame ? 1 : k.nKey.wasPressedThisFrame ? -1 : 0; if (d == 0) return;
            string n = adegan[((nomor - 1 + d) % adegan.Length + adegan.Length) % adegan.Length];
            if (Application.CanStreamedLevelBeLoaded(n)) { pindah = true; Time.timeScale = 1f; SceneManager.LoadScene(n); }
        }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            float t = Time.realtimeSinceStartup - mulai, a = pindah ? 1f : Mathf.Clamp01((6f - t) / 1f) * Mathf.Clamp01(t / 0.6f); if (a <= 0f) return;
            if (gaya == null) gaya = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
            Color c = GUI.color;
            Tulis(judul, 0.08f, 0.07f, warna, a); Tulis(pindah ? "Memuat..." : "Map " + nomor + " dari " + jumlah + "     M = map berikutnya     N = sebelumnya", 0.165f, 0.022f, Color.white, a);
            GUI.color = c;
        }
        void Tulis(string s, float y, float u, Color w, float a)
        {
            gaya.fontSize = Mathf.RoundToInt(Screen.height * u); gaya.normal.textColor = Color.white; Rect r = new Rect(0f, Screen.height * y, Screen.width, Screen.height * 0.12f);
            GUI.color = new Color(0f, 0f, 0f, a * 0.7f); GUI.Label(new Rect(r.x + 3f, r.y + 3f, r.width, r.height), s, gaya); GUI.color = new Color(w.r, w.g, w.b, a); GUI.Label(r, s, gaya);
        }
    }
}
