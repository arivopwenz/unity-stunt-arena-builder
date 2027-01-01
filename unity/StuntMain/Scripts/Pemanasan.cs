using System.Collections;
using StuntCharacters;
using UnityEngine;

namespace StuntMain
{
    /// Di versi .exe: menampilkan semua stage dan karakter sekejap di balik layar gelap, supaya tidak tersendat saat main.
    public class Pemanasan : MonoBehaviour
    {
        public static bool Selesai { get; private set; }
        float maju;
        GUIStyle gaya;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Mulai()
        {
            Selesai = Application.isEditor;
            if (!Application.isEditor) { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Pindah; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Pindah; }
            Siapkan();
        }
        /// Pindah map dengan tombol M juga dipanaskan dulu
        static void Pindah(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) { Selesai = false; Siapkan(); }
        static void Siapkan()
        {
            if (!Application.isEditor && Camera.main != null && Camera.main.GetComponent<KameraBebas>() != null) new GameObject("Pemanasan").AddComponent<Pemanasan>();
            else Selesai = true;
        }

        IEnumerator Start()
        {
            float volume = AudioListener.volume; AudioListener.volume = 0f;
            Camera cam = Camera.main;
            KameraBebas b = cam.GetComponent<KameraBebas>();
            GantiKarakter g = cam.GetComponent<GantiKarakter>();
            KameraStunt ikut = cam.GetComponent<KameraStunt>();
            BikeRider p = g.Pemain;
            yield return null;
            // karakter: tampil bergantian di depan kamera start
            for (int i = 0; i < g.karakter.Length; i++)
            {
                BikeRider r = g.karakter[i];
                maju = 0.35f * i / g.karakter.Length;
                if (r == p) continue;
                r.bike.transform.SetPositionAndRotation(p.bike.transform.position, p.bike.transform.rotation);
                r.transform.position = p.transform.position;
                r.playerControlled = false;
                if (r.bike.flames != null) foreach (GameObject f in r.bike.flames) if (f != null) f.SetActive(true);
                r.bike.gameObject.SetActive(true); r.gameObject.SetActive(true);
                yield return null; yield return null;
                r.gameObject.SetActive(false); r.bike.gameObject.SetActive(false);
                r.playerControlled = true;
            }
            // semua sudut arena
            ikut.enabled = false;
            for (int i = 0; i < b.JumlahStage; i++)
            {
                maju = 0.35f + 0.65f * i / b.JumlahStage;
                Transform t = b.kameraStage.GetChild(i);
                for (int a = 0; a < 3; a++)
                {
                    cam.transform.SetPositionAndRotation(t.position, t.rotation * Quaternion.Euler(0f, a * 120f, 0f));
                    cam.fieldOfView = 75f;
                    yield return null;
                }
            }
            // ragdoll sekali di awal, supaya tabrakan pertama tidak tersendat
            BarisanNPC bar = FindAnyObjectByType<BarisanNPC>();
            if (bar != null)
            {
                NPC[] semua = bar.GetComponentsInChildren<NPC>(true);
                foreach (int i in new[] { 0, semua.Length - 1 })
                {
                    if (i < 0) continue;
                    semua[i].Jatuhkan(Vector3.up * 2f, semua[i].transform.position, false);
                    for (int f = 0; f < 6; f++) yield return null;
                    semua[i].Siap(bar);
                }
            }
            ikut.enabled = true;
            System.GC.Collect();
            yield return null;
            AudioListener.volume = volume;
            Selesai = true;
            Destroy(gameObject);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.depth = -100;
            Color c = GUI.color;
            GUI.color = new Color(0.02f, 0.05f, 0.10f, 1f); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            if (gaya == null) gaya = new GUIStyle(GUI.skin.label);
            gaya.alignment = TextAnchor.MiddleCenter; gaya.fontStyle = FontStyle.Bold; gaya.normal.textColor = Color.white; gaya.fontSize = Mathf.RoundToInt(Screen.height * 0.04f);
            GUI.color = Color.white; GUI.Label(new Rect(0, Screen.height * 0.42f, Screen.width, Screen.height * 0.08f), "Memuat...", gaya);
            float w = Screen.width * 0.3f; Rect r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.53f, w, Screen.height * 0.008f);
            GUI.color = new Color(1f, 1f, 1f, 0.2f); GUI.DrawTexture(r, Texture2D.whiteTexture);
            r.width = w * maju; GUI.color = new Color(1f, 0.75f, 0.15f, 1f); GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = c;
        }
    }
}
