using UnityEngine;

namespace StuntMain
{
    /// Salju, bara api, hujan neon, meses, atau debu bintang yang selalu ada di sekitar kamera.
    [DefaultExecutionOrder(1300)]
    public class CuacaPeta : MonoBehaviour
    {
        [Tooltip("Jarak di depan kamera (m)")] public float depan = 16f;
        public float atas = 4f;
        void LateUpdate()
        {
            Camera c = Camera.main; if (c == null) return;
            Vector3 f = c.transform.forward; f.y *= 0.4f;
            transform.position = c.transform.position + f * depan + Vector3.up * atas;
        }
    }
}
