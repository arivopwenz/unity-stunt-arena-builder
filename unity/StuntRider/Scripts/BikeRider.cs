using System.Collections;
using UnityEngine;

namespace StuntCharacters
{
    /// Naik, mengendarai, dan turun motor. Dari script: rider.Mount(); rider.Dismount();
    [RequireComponent(typeof(CharacterMotion))]
    public class BikeRider : MonoBehaviour
    {
        [Tooltip("Motor milik karakter ini")] public StuntBike bike;
        [Tooltip("Kendali keyboard: WASD/panah = jalan atau berkendara, Shift = lari, E = naik/turun")] public bool playerControlled;
        [Tooltip("Naik dan turun bergantian sendiri untuk demo")] public bool autoDemo;
        public float autoRideSeconds = 5f;
        [Tooltip("Jarak maksimum ke motor untuk menekan E")] public float mountDistance = 6f;

        public bool OnBike { get; private set; }
        public bool Busy { get; private set; }

        const float ClipSeconds = 2.8f;     // panjang animasi Mount dan Dismount
        static readonly int RidingId = Animator.StringToHash("Riding");
        static readonly int SteerId = Animator.StringToHash("Steer");

        Animator animator;
        CharacterMotion motion;

        void Awake()
        {
            animator = GetComponent<Animator>();
            motion = GetComponent<CharacterMotion>();
        }

        void Start() { if (autoDemo) StartCoroutine(Demo()); }

        IEnumerator Demo()
        {
            while (autoDemo && bike != null)
            {
                yield return new WaitForSeconds(1.5f);
                Mount();
                while (Busy) yield return null;
                float t = 0f;
                while (t < autoRideSeconds) { t += Time.deltaTime; bike.Turn = Mathf.Sin(t * 1.6f); yield return null; }
                bike.Turn = 0f;
                Dismount();
                while (Busy) yield return null;
            }
        }

        public void Mount() { if (!Busy && !OnBike && bike != null) StartCoroutine(MountRoutine()); }
        public void Dismount() { if (!Busy && OnBike) StartCoroutine(DismountRoutine()); }

        IEnumerator MountRoutine()
        {
            Busy = true;
            motion.moveForward = false;
            motion.autoCycle = false;
            Transform point = bike.mountPoint;
            // jalan ke sisi kiri motor
            float timeout = 8f;
            while (Flat(point.position - transform.position).magnitude > 0.06f && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                Vector3 d = Flat(point.position - transform.position);
                motion.motion = d.magnitude > 0.35f ? MotionType.Walk : MotionType.Idle;
                transform.position = Vector3.MoveTowards(transform.position, point.position, motion.walkSpeed * Time.deltaTime);
                if (d.magnitude > 0.35f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 420f * Time.deltaTime);
                else transform.rotation = Quaternion.RotateTowards(transform.rotation, point.rotation, 420f * Time.deltaTime);
                yield return null;
            }
            motion.motion = MotionType.Idle;
            transform.SetParent(point, true);
            Vector3 p0 = transform.localPosition;
            Quaternion r0 = transform.localRotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                float s = Mathf.SmoothStep(0f, 1f, t);
                transform.localPosition = Vector3.Lerp(p0, Vector3.zero, s);
                transform.localRotation = Quaternion.Slerp(r0, Quaternion.identity, s);
                yield return null;
            }
            Snap();
            animator.SetFloat(SteerId, 0f);
            animator.SetBool(RidingId, true);
            yield return new WaitForSeconds(ClipSeconds * 0.76f);
            bike.StandDown = false;
            yield return new WaitForSeconds(ClipSeconds * 0.24f + 0.1f);
            OnBike = true;
            bike.Driving = true;
            Busy = false;
        }

        IEnumerator DismountRoutine()
        {
            Busy = true;
            bike.Throttle = 0f;
            bike.Turn = 0f;
            bike.Braking = true;
            float timeout = 5f;
            while ((Mathf.Abs(bike.Speed) > 0.25f || Mathf.Abs(bike.SmoothTurn) > 0.03f) && timeout > 0f) { timeout -= Time.deltaTime; yield return null; }
            bike.Driving = false;
            OnBike = false;
            animator.SetBool(RidingId, false);
            yield return new WaitForSeconds(0.35f);
            bike.StandDown = true;
            yield return new WaitForSeconds(ClipSeconds - 0.2f);
            transform.SetParent(null, true);
            transform.rotation = Quaternion.LookRotation(Flat(transform.forward));
            bike.Braking = false;
            Busy = false;
        }

        void Snap() { transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity; }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void Update()
        {
            if (playerControlled && !Busy)
            {
                if (OnBike)
                {
                    bike.Throttle = StuntInput.Vertical;
                    bike.Turn = StuntInput.Horizontal;
                    if (StuntInput.MountPressed) Dismount();
                }
                else
                {
                    if (StuntInput.MountPressed && bike != null && Vector3.Distance(transform.position, bike.mountPoint.position) < mountDistance) Mount();
                    else WalkAround();
                }
            }
        }

        void LateUpdate()
        {
            if (bike != null && (OnBike || Busy)) animator.SetFloat(SteerId, bike.SmoothTurn);
        }

        void WalkAround()
        {
            Vector3 input = new Vector3(StuntInput.Horizontal, 0f, StuntInput.Vertical);
            if (input.sqrMagnitude < 0.01f)
            {
                if (motion.motion == MotionType.Walk || motion.motion == MotionType.Run) motion.motion = MotionType.Idle;
                return;
            }
            Transform cam = Camera.main != null ? Camera.main.transform : null;
            Vector3 dir = cam != null ? Quaternion.LookRotation(Flat(cam.forward)) * input : input;
            bool run = StuntInput.Run;
            motion.motion = run ? MotionType.Run : MotionType.Walk;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 540f * Time.deltaTime);
            Vector3 next = transform.position + transform.forward * ((run ? motion.runSpeed : motion.walkSpeed) * Time.deltaTime);
            RaycastHit hit;
            if (Physics.Raycast(next + Vector3.up, Vector3.down, out hit, 3f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.attachedRigidbody == null) next.y = hit.point.y;
            transform.position = next;
        }
    }
}
