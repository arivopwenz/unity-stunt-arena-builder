using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace StuntGrafik
{
    /// Kamera cermin untuk permukaan datar. Hasilnya dipakai shader air dan lantai.
    [DefaultExecutionOrder(10000)] // sesudah kamera pengikut bergerak
    public class PantulanPlanar : MonoBehaviour
    {
        [Tooltip("Nama tekstur global: _PantulAir atau _PantulLantai")] public string namaTekstur = "_PantulAir";
        [Tooltip("Objek datar yang memantul. Yang paling dekat dengan kamera dipakai.")] public Transform[] permukaan;
        [Tooltip("Ukuran x dan z tiap permukaan (kosong = tak terbatas)")] public Vector2[] ukuran;
        [Range(0.2f, 1f)] public float resolusi = 0.5f;
        [Tooltip("Permukaan lebih jauh dari ini tidak dihitung (m)")] public float jarakAktif = 5000f;
        public float jarakPandang = 3000f;
        public LayerMask lapisan = ~0;

        Camera cermin;
        RenderTexture rt;

        void OnDisable()
        {
            Shader.SetGlobalFloat(namaTekstur + "Aktif", 0f);
            if (cermin != null) Destroy(cermin.gameObject);
            if (rt != null) { rt.Release(); Destroy(rt); }
            cermin = null; rt = null;
        }

        void LateUpdate()
        {
            Camera utama = Camera.main;
            if (utama == null) return;
            // Mode Ringan: kamera cermin dimatikan karena tiap cermin menggambar ulang seluruh arena
            UnityEngine.Rendering.RenderPipelineAsset p = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (p != null && p.name.Contains("Ringan"))
            {
                Shader.SetGlobalFloat(namaTekstur + "Aktif", 0f);
                if (cermin != null) cermin.enabled = false;
                return;
            }
            Atur(utama);
        }

        void Atur(Camera utama)
        {
            Transform dasar = Pilih(utama.transform.position);
            bool aktif = dasar != null;
            Shader.SetGlobalFloat(namaTekstur + "Aktif", aktif ? 1f : 0f);
            if (cermin == null) Buat();
            cermin.enabled = aktif;
            if (!aktif) return;

            int w = Mathf.Max(64, Mathf.RoundToInt(utama.pixelWidth * resolusi)), h = Mathf.Max(64, Mathf.RoundToInt(utama.pixelHeight * resolusi));
            if (rt == null || rt.width != w || rt.height != h)
            {
                if (rt != null) { rt.Release(); Destroy(rt); }
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR) { name = namaTekstur, useMipMap = false, wrapMode = TextureWrapMode.Clamp };
                cermin.targetTexture = rt;
            }

            float y = dasar.position.y;
            Vector3 p = utama.transform.position, f = utama.transform.forward, u = utama.transform.up;
            // rotasi biasa (bukan matriks cermin), jadi sisi segitiga tidak terbalik; shader membalik gambar kiri-kanan
            cermin.transform.SetPositionAndRotation(new Vector3(p.x, 2f * y - p.y, p.z), Quaternion.LookRotation(new Vector3(f.x, -f.y, f.z), new Vector3(u.x, -u.y, u.z)));
            cermin.fieldOfView = utama.fieldOfView;
            cermin.aspect = utama.aspect;
            cermin.nearClipPlane = utama.nearClipPlane;
            cermin.farClipPlane = Mathf.Min(utama.farClipPlane, jarakPandang);
            cermin.cullingMask = lapisan;
            cermin.ResetProjectionMatrix();
            Matrix4x4 m = cermin.worldToCameraMatrix;
            Vector3 titik = m.MultiplyPoint(new Vector3(p.x, y + 0.03f, p.z)), arah = m.MultiplyVector(Vector3.up).normalized;
            cermin.projectionMatrix = cermin.CalculateObliqueMatrix(new Vector4(arah.x, arah.y, arah.z, -Vector3.Dot(titik, arah)));
            Shader.SetGlobalTexture(namaTekstur, rt);
            Shader.SetGlobalFloat(namaTekstur + "Y", y);
        }

        Transform Pilih(Vector3 p)
        {
            Transform hasil = null;
            float terbaik = jarakAktif;
            if (permukaan == null) return null;
            for (int i = 0; i < permukaan.Length; i++)
            {
                Transform t = permukaan[i];
                if (t == null || p.y < t.position.y + 0.1f) continue;
                Vector3 d = p - t.position;
                if (ukuran != null && i < ukuran.Length)
                {
                    d.x = Mathf.Max(0f, Mathf.Abs(d.x) - ukuran[i].x * 0.5f);
                    d.z = Mathf.Max(0f, Mathf.Abs(d.z) - ukuran[i].y * 0.5f);
                }
                else { d.x = 0f; d.z = 0f; }
                if (d.magnitude < terbaik) { terbaik = d.magnitude; hasil = t; }
            }
            return hasil;
        }

        void Buat()
        {
            GameObject g = new GameObject("Cermin " + namaTekstur) { hideFlags = HideFlags.HideAndDontSave };
            cermin = g.AddComponent<Camera>();
            cermin.cameraType = CameraType.Reflection;   // tanpa efek layar penuh
            cermin.depth = -50;
            cermin.allowMSAA = false;
            cermin.clearFlags = CameraClearFlags.Skybox;
            UniversalAdditionalCameraData d = g.AddComponent<UniversalAdditionalCameraData>();
            d.renderPostProcessing = false;
            d.renderShadows = false;
            d.requiresDepthTexture = false;
            d.requiresColorTexture = false;
        }
    }
}
