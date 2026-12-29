using StuntCharacters;
using UnityEngine;

namespace StuntSuara
{
    /// Semua suara satu motor: mesin, ban, boost, mendarat, tabrakan, cincin, tercebur.
    [RequireComponent(typeof(StuntBike))]
    public class SuaraMotor : MonoBehaviour
    {
        public AudioClip idle, rendah, tinggi, nyala, ban, boost, mendarat, tabrakan, pantul, cincin, cebur, standar, naik;
        [Range(0f, 1f)] public float volumeMesin = 0.45f;
        [Range(0f, 1f)] public float volumeEfek = 0.85f;
        [Tooltip("Motor pemain terdengar penuh, motor lain hanya dari dekat")] public bool pemain;
        public float tinggiAir = 0.5f;

        const int Gigi = 5;
        StuntBike motor;
        AudioSource a, b, c, d, efek;
        bool jalan, standarTurun = true, basah;
        float hidup, putaran, jedaEfek;
        int gigi;

        void OnEnable()
        {
            motor = GetComponent<StuntBike>();
            if (efek == null)
            {
                a = Buat(idle, true); b = Buat(rendah, true); c = Buat(tinggi, true); d = Buat(ban, true);
                efek = Buat(null, false);
            }
            jalan = false; standarTurun = true; basah = false; hidup = 0f; putaran = 0f; gigi = 0;
        }

        AudioSource Buat(AudioClip klip, bool ulang)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.clip = klip; s.loop = ulang; s.playOnAwake = false; s.volume = 0f;
            s.spatialBlend = pemain ? 0.35f : 1f;
            s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 4f; s.maxDistance = pemain ? 120f : 28f;
            s.dopplerLevel = pemain ? 0f : 0.6f; s.priority = pemain ? 10 : 150;
            if (!ulang) s.volume = 1f;
            return s;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            jedaEfek -= dt;
            if (motor.Driving != jalan)
            {
                jalan = motor.Driving;
                if (jalan) { Bunyi(nyala, 0.8f); a.Play(); b.Play(); c.Play(); d.Play(); }
            }
            if (motor.StandDown != standarTurun)
            {
                standarTurun = motor.StandDown;
                Bunyi(standar, 0.6f);
                if (!standarTurun) Bunyi(naik, 0.5f);
            }

            hidup = Mathf.MoveTowards(hidup, jalan ? 1f : 0f, dt * (jalan ? 1.6f : 1.1f));
            if (hidup <= 0f && !jalan) { if (a.isPlaying) { a.Stop(); b.Stop(); c.Stop(); d.Stop(); } }
            else
            {
                float laju = Mathf.Abs(motor.Speed), n = Mathf.Clamp01(laju / Mathf.Max(1f, motor.topSpeed)), gas = Mathf.Clamp01(motor.Throttle);
                // perpindahan gigi: naik saat putaran penuh, turun saat rendah
                float g = n * Gigi;
                if (g > gigi + 1.02f && gigi < Gigi - 1) gigi++;
                else if (g < gigi - 0.12f && gigi > 0) gigi--;
                float sasaran = laju < 0.6f ? gas * 0.35f : Mathf.Clamp01(0.28f + 0.72f * (g - gigi)) * (gas > 0.1f ? 1f : 0.72f);
                putaran = Mathf.Lerp(putaran, sasaran, 1f - Mathf.Exp(-9f * dt));
                float vol = volumeMesin * hidup;
                a.pitch = 0.95f + putaran * 1.1f; b.pitch = 0.70f + putaran * 1.05f; c.pitch = 0.62f + putaran * 0.62f;
                a.volume = vol * Mathf.Clamp01(1f - putaran * 2.6f);
                b.volume = vol * Mathf.Clamp01(1f - Mathf.Abs(putaran - 0.45f) * 2.1f) * (0.65f + 0.35f * gas);
                c.volume = vol * Mathf.Clamp01((putaran - 0.45f) * 1.9f) * (0.55f + 0.45f * gas);
                float selip = Mathf.Clamp01(Mathf.Abs(motor.SmoothTurn) - 0.55f) * 1.6f * Mathf.Clamp01((laju - 9f) / 10f);
                if (motor.Braking || motor.Throttle < -0.1f) selip = Mathf.Max(selip, Mathf.Clamp01((motor.Speed - 5f) / 10f) * 0.8f);
                d.volume = Mathf.MoveTowards(d.volume, selip * 0.35f * volumeEfek * hidup, dt * 2f);
                d.pitch = 0.85f + 0.3f * n;
            }

            bool dalamAir = transform.position.y < tinggiAir;
            if (dalamAir && !basah) Bunyi(cebur, 1f);
            basah = dalamAir;
        }

        void OnCollisionEnter(Collision k)
        {
            float kuat = k.relativeVelocity.magnitude;
            if (kuat < 3.5f || jedaEfek > 0f || k.contactCount == 0) return;
            jedaEfek = 0.18f;
            float v = Mathf.Clamp01((kuat - 2.5f) / 16f);
            string nama = k.collider.transform.name + " " + (k.collider.transform.parent != null ? k.collider.transform.parent.name : "");
            if (nama.Contains("Bumper") || nama.Contains("Balloon") || nama.Contains("SoccerBall") || nama.Contains("Tyre")) Bunyi(pantul, 0.4f + 0.6f * v);
            else if (Vector3.Dot(k.GetContact(0).normal, transform.up) > 0.6f) Bunyi(mendarat, 0.35f + 0.65f * v);
            else Bunyi(tabrakan, 0.3f + 0.7f * v);
        }

        void OnTriggerEnter(Collider lain)
        {
            if (lain.GetComponent("BoostPad") != null) Bunyi(boost, 1f);
            else if (lain.name == "Suara Cincin") Bunyi(cincin, 0.9f);
        }

        void Bunyi(AudioClip k, float v)
        {
            if (k == null || efek == null) return;
            efek.pitch = Random.Range(0.96f, 1.05f);
            efek.PlayOneShot(k, v * volumeEfek * (pemain ? 1f : 0.6f));
        }
    }
}
