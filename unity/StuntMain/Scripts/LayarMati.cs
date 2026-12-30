using UnityEngine;

namespace StuntMain
{
    /// Layar meredup dan tulisan saat tercebur. Hanya aktif selama mati, jadi tidak membebani FPS.
    public class LayarMati : MonoBehaviour
    {
        public string tulisan = "TERCEBUR!";
        [HideInInspector] public float mulai, lama = 2.6f;
        GUIStyle gaya;

        void OnGUI()
        {
            float t = Time.unscaledTime - mulai;
            if (t > lama + 0.5f) { enabled = false; return; }
            float gelap = t < lama ? Mathf.Clamp01((t - 0.3f) / (lama - 0.5f)) : Mathf.Clamp01(1f - (t - lama) / 0.5f);
            Color c = GUI.color;
            GUI.color = new Color(0f, 0.06f, 0.14f, gelap * 0.96f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            if (gaya == null) gaya = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            gaya.alignment = TextAnchor.MiddleCenter; gaya.fontStyle = FontStyle.Bold; gaya.normal.textColor = Color.white; gaya.fontSize = Mathf.RoundToInt(Screen.height * 0.10f);
            Rect r = new Rect(0, Screen.height * 0.36f, Screen.width, Screen.height * 0.2f);
            float a = Mathf.Clamp01(t * 4f) * (t < lama ? 1f : gelap);
            GUI.color = new Color(0f, 0f, 0f, a * 0.6f);
            GUI.Label(new Rect(r.x + 4, r.y + 4, r.width, r.height), tulisan, gaya);
            GUI.color = new Color(1f, 0.86f, 0.25f, a);
            GUI.Label(r, tulisan, gaya);
            GUI.color = c;
        }
    }
}
