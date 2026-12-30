using StuntCharacters;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StuntMain
{
    /// Third person yang tenang (horizon selalu datar) dan drone jarak jauh.
    /// Koma = drone. Klik kanan + geser = lihat sekeliling. Scroll = jarak.
    [DefaultExecutionOrder(1000)]
    public class KameraStunt : MonoBehaviour
    {
        public BikeRider target;

        [Header("Third person")]
        public float jarakJalan = 4.6f;
        public float jarakMotor = 7.2f;
        [Tooltip("Derajat menunduk")] public float menunduk = 13f;
        [Tooltip("Detik sampai kamera ikut berbelok. Makin besar makin tenang")] public float lambatBelok = 0.55f;
        [Tooltip("Kecepatan putar maksimum (derajat/detik)")] public float putarMaks = 95f;
        public float fov = 58f;

        [Header("Drone")]
        public float droneJarak = 34f;
        public float droneNaik = 24f;
        [Tooltip("Derajat per detik mengelilingi pemain")] public float droneOrbit = 4f;
        public float droneFov = 34f;
        public float detikPindah = 2.5f;

        public bool Drone { get; private set; }

        Camera cam;
        Vector3 fokus, fokusDrone, laju, lajuDrone, titikLama, lajuTarget;
        float yaw, lajuYaw, pitch, zoom = 1f, jarak, campur, sudutDrone, naikDrone, jedaMouse;
        readonly RaycastHit[] kena = new RaycastHit[16];

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            Drone = false; campur = 0f; zoom = 1f; pitch = menunduk; naikDrone = droneNaik;
            Langsung();
        }

        void OnDisable() { BikeRider.ArahJalan = float.NaN; }

        /// Dipakai saat ganti karakter atau kembali ke start.
        public void Langsung()
        {
            if (target == null) return;
            Transform t = Badan();
            yaw = t.eulerAngles.y; lajuYaw = 0f; jarak = 0f;
            fokus = Titik(); fokusDrone = fokus;
            laju = lajuDrone = lajuTarget = Vector3.zero; titikLama = fokus;
            sudutDrone = yaw + 150f;
        }

        Transform Badan() { return target.OnBike && target.bike != null ? target.bike.transform : target.transform; }
        Vector3 Titik() { return Badan().position + Vector3.up * (target.OnBike ? 1.25f : 1.45f); }

        void LateUpdate()
        {
            if (target == null || cam == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Keyboard k = Keyboard.current;
            if (k != null && k.commaKey.wasPressedThisFrame)
            {
                Drone = !Drone;
                if (Drone) { sudutDrone = yaw + 150f; naikDrone = droneNaik; }
            }
            campur = Mathf.MoveTowards(campur, Drone ? 1f : 0f, dt / Mathf.Max(0.1f, detikPindah));

            // ---------------- third person
            Vector3 titik = Titik();
            titik.y = Mathf.Max(titik.y, 1.6f); // kamera tidak ikut masuk ke laut
            // datar mengikuti rapat, naik-turun dihaluskan supaya guncangan lintasan tidak terasa
            float y = Mathf.SmoothDamp(fokus.y, titik.y, ref laju.y, 0.14f, 200f, dt);
            if (Mathf.Abs(y - titik.y) > 2.5f) y = titik.y + Mathf.Sign(y - titik.y) * 2.5f;
            fokus = new Vector3(titik.x, y, titik.z);

            Mouse m = Mouse.current;
            bool lihat = m != null && m.rightButton.isPressed;
            jedaMouse = lihat ? 1.5f : jedaMouse - dt;
            if (lihat)
            {
                Vector2 g = m.delta.ReadValue();
                yaw += g.x * 0.12f; lajuYaw = 0f;
                pitch = Mathf.Clamp(pitch - g.y * 0.09f, -5f, 55f);
            }
            else if (jedaMouse <= 0f)
            {
                pitch = Mathf.MoveTowards(pitch, menunduk, 14f * dt);
                if (target.OnBike)
                {
                    Transform b = target.bike.transform;
                    Vector3 f = b.forward; f.y = 0f;
                    // di loop atau tanjakan tegak kamera diam, tidak ikut jungkir balik
                    if (b.up.y > 0.35f && f.magnitude > 0.4f && Mathf.Abs(target.bike.Speed) > 0.8f)
                        yaw = Mathf.SmoothDampAngle(yaw, Quaternion.LookRotation(f).eulerAngles.y, ref lajuYaw, lambatBelok, putarMaks, dt);
                    else lajuYaw = Mathf.MoveTowards(lajuYaw, 0f, 200f * dt);
                }
                else
                {
                    lajuYaw = 0f;
                    if (!target.Busy) yaw += StuntInput.Horizontal * 38f * dt;
                }
            }
            if (m != null)
            {
                float s = m.scroll.ReadValue().y;
                if (Mathf.Abs(s) > 0.01f) zoom = Mathf.Clamp(zoom - Mathf.Sign(s) * 0.08f, 0.6f, 1.7f);
            }
            BikeRider.ArahJalan = yaw;

            Quaternion arah = Quaternion.Euler(pitch, yaw, 0f);
            float mau = (target.OnBike || target.Busy ? jarakMotor : jarakJalan) * zoom;
            float bebas = Bebas(fokus, arah * Vector3.back, mau, 0.28f);
            // mendekat cepat supaya tidak menembus benda, menjauh pelan
            jarak = jarak <= 0.01f ? bebas : bebas < jarak ? Mathf.Lerp(jarak, bebas, 1f - Mathf.Exp(-18f * dt)) : Mathf.Lerp(jarak, bebas, 1f - Mathf.Exp(-2.2f * dt));
            Vector3 posA = fokus - arah * Vector3.forward * jarak;
            Quaternion rotA = arah;

            // ---------------- drone
            // arah laju dipakai untuk mendahului pemain, supaya tetap di tengah gambar saat ngebut
            Vector3 v1 = (titik - titikLama) / dt; titikLama = titik;
            if (v1.sqrMagnitude > 90f * 90f) v1 = lajuTarget;
            lajuTarget = Vector3.Lerp(lajuTarget, v1, 1f - Mathf.Exp(-3f * dt));
            Vector3 depan = titik + new Vector3(lajuTarget.x * 0.55f, lajuTarget.y * 1.1f, lajuTarget.z * 0.55f);
            fokusDrone.x = Mathf.SmoothDamp(fokusDrone.x, depan.x, ref lajuDrone.x, 0.55f, 200f, dt);
            fokusDrone.y = Mathf.SmoothDamp(fokusDrone.y, depan.y, ref lajuDrone.y, 1.1f, 200f, dt);
            fokusDrone.z = Mathf.SmoothDamp(fokusDrone.z, depan.z, ref lajuDrone.z, 0.55f, 200f, dt);
            if ((fokusDrone - titik).sqrMagnitude > 900f) { fokusDrone = titik; lajuDrone = Vector3.zero; }

            float halus = campur * campur * (3f - 2f * campur);
            if (campur > 0f)
            {
                sudutDrone += droneOrbit * dt;
                // naik pelan kalau pandangan terhalang, turun lagi kalau sudah bebas
                Vector3 v = Quaternion.Euler(naikDrone, sudutDrone, 0f) * Vector3.back;
                bool halang = Bebas(titik, v, droneJarak, 0.2f) < droneJarak * 0.96f;
                naikDrone = Mathf.MoveTowards(naikDrone, halang ? 62f : droneNaik, (halang ? 16f : 4f) * dt);
                float gelombang = 1f + 0.10f * Mathf.Sin(Time.time * 0.16f);
                Vector3 posB = fokusDrone + Quaternion.Euler(naikDrone, sudutDrone, 0f) * Vector3.back * (droneJarak * gelombang);
                Quaternion rotB = Quaternion.LookRotation(fokusDrone - posB, Vector3.up);
                transform.SetPositionAndRotation(Vector3.Lerp(posA, posB, halus), Quaternion.Slerp(rotA, rotB, halus));
            }
            else transform.SetPositionAndRotation(posA, rotA);
            cam.fieldOfView = Mathf.Lerp(fov, droneFov, halus);
        }

        float Bebas(Vector3 dari, Vector3 arah, float jauh, float jari)
        {
            int n = Physics.SphereCastNonAlloc(dari, jari, arah, kena, jauh, ~0, QueryTriggerInteraction.Ignore);
            float d = jauh;
            for (int i = 0; i < n; i++)
            {
                // benda bergerak (rintangan, motor, bola) diabaikan supaya kamera tidak tersentak
                if (kena[i].distance <= 0f || kena[i].collider.attachedRigidbody != null) continue;
                if (kena[i].distance < d) d = kena[i].distance;
            }
            return Mathf.Max(1.2f, d);
        }
    }
}
