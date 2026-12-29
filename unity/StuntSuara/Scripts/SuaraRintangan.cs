using UnityEngine;

namespace StuntSuara
{
    /// Desir rintangan bergerak: makin cepat geraknya, makin keras dan tinggi suaranya.
    [RequireComponent(typeof(AudioSource))]
    public class SuaraRintangan : MonoBehaviour
    {
        [Range(0f, 1f)] public float volume = 0.6f;
        [Tooltip("Ujung yang bergerak, jarak dari poros (m)")] public float lengan = 6f;
        AudioSource s;
        Quaternion r;
        Vector3 p;
        float halus;

        void OnEnable() { s = GetComponent<AudioSource>(); r = transform.rotation; p = transform.position; halus = 0f; if (!s.isPlaying) { s.time = Random.value * 1.5f; s.Play(); } }

        void Update()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            float v = Quaternion.Angle(r, transform.rotation) * Mathf.Deg2Rad * lengan / dt + (transform.position - p).magnitude / dt;
            r = transform.rotation; p = transform.position;
            halus = Mathf.Lerp(halus, v, 1f - Mathf.Exp(-6f * dt));
            float k = Mathf.Clamp01(halus / 12f);
            s.volume = volume * (0.12f + 0.88f * k);
            s.pitch = 0.7f + 0.6f * k;
        }
    }
}
