using UnityEngine;

namespace StuntCharacters
{
    public enum MotionType { Idle, Walk, Run, Wave, DanceGroove, DanceDisco, DanceShuffle }

    /// Pilih gerakan dari Inspector (bisa diganti saat Play) atau dari script: GetComponent<CharacterMotion>().Play(MotionType.Wave);
    [RequireComponent(typeof(Animator))]
    public class CharacterMotion : MonoBehaviour
    {
        [Tooltip("Gerakan yang dimainkan")] public MotionType motion = MotionType.Idle;
        [Tooltip("Kecepatan animasi, 1 = normal")] public float animationSpeed = 1f;

        [Header("Maju otomatis")]
        [Tooltip("Karakter maju saat Walk/Run dengan kecepatan yang pas dengan langkahnya")] public bool moveForward;
        public float walkSpeed = 0.9f;
        public float runSpeed = 2.7f;

        [Header("Demo")]
        [Tooltip("Ganti gerakan otomatis bergiliran")] public bool autoCycle;
        public float cycleSeconds = 4f;

        const float WaveSeconds = 3.2f;
        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int DanceId = Animator.StringToHash("Dance");
        static readonly int WaveId = Animator.StringToHash("Wave");

        Animator animator;
        MotionType current, afterWave;
        float speed, waveTimer, cycleTimer;

        public void Play(MotionType m) { motion = m; }

        void Start()
        {
            animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
            current = MotionType.Idle;
        }

        void OnEnable()
        {
            // Animator kembali ke awal setiap objek diaktifkan lagi
            current = MotionType.Idle; speed = 0f;
        }

        void Update()
        {
            if (autoCycle)
            {
                cycleTimer += Time.deltaTime;
                if (cycleTimer >= cycleSeconds) { cycleTimer = 0f; motion = (MotionType)(((int)motion + 1) % 7); }
            }
            if (motion != current)
            {
                if (motion == MotionType.Wave)
                {
                    afterWave = current;
                    waveTimer = WaveSeconds / Mathf.Max(0.05f, animationSpeed);
                    animator.SetTrigger(WaveId);
                }
                current = motion;
                animator.SetInteger(DanceId, current >= MotionType.DanceGroove ? (int)current - (int)MotionType.DanceGroove + 1 : 0);
            }
            if (current == MotionType.Wave && !autoCycle)
            {
                waveTimer -= Time.deltaTime;
                if (waveTimer <= 0f) motion = afterWave;
            }
            float target = current == MotionType.Walk ? 1f : current == MotionType.Run ? 2f : 0f;
            speed = Mathf.MoveTowards(speed, target, Time.deltaTime * 5f);
            animator.SetFloat(SpeedId, speed);
            animator.speed = animationSpeed;
            if (moveForward && speed > 0f)
            {
                float v = speed <= 1f ? Mathf.Lerp(0f, walkSpeed, speed) : Mathf.Lerp(walkSpeed, runSpeed, speed - 1f);
                transform.position += transform.forward * (v * animationSpeed * Time.deltaTime);
            }
        }
    }
}
