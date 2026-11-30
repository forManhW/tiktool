using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Decorative spring-based lean and wobble on the single tower root pivot.
    /// Gently sways the whole cake stack cohesively in response to off-center drops,
    /// ceiling fan wind, and sabotage impacts. NEVER shifts individual blocks out of alignment
    /// and NEVER collapses the tower from lean.
    /// </summary>
    public class TowerWobble : MonoBehaviour
    {
        public static TowerWobble I { get; private set; }

        [Header("Spring Parameters")]
        public float springStiffness = 34f;
        public float springDamping = 6.5f;
        public float stabilizedDamping = 16f;
        public float maxLeanDegrees = 3.8f;
        public float maxFanLeanDegrees = 8.5f;

        [Header("Pivot Target")]
        public Transform wobblePivot;

        Vector2 leanAngle;
        Vector2 leanVelocity;
        float windIntensity;
        float windTimer;
        float stabilizedTimer;
        float windPhase;

        public float CurrentLeanMagnitude => leanAngle.magnitude;
        public bool IsWindActive => windTimer > 0f;
        public bool IsStabilized => stabilizedTimer > 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            I = null;
        }

        void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(this);
                return;
            }
            I = this;
            if (wobblePivot == null) wobblePivot = transform;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        public void SetPivot(Transform pivot)
        {
            wobblePivot = pivot != null ? pivot : transform;
            ApplyRotation();
        }

        public void AddImpulse(float impulseX, float impulseZ)
        {
            float scale = IsStabilized ? 0.20f : 0.70f;
            leanVelocity.x += Mathf.Clamp(impulseX, -8f, 8f) * scale;
            leanVelocity.y += Mathf.Clamp(impulseZ, -8f, 8f) * scale;
        }

        public void AddImpulse(Vector2 impulse)
        {
            AddImpulse(impulse.x, impulse.y);
        }

        public void SetFanWind(float intensity, float duration)
        {
            windIntensity = Mathf.Max(windIntensity, Mathf.Clamp(intensity * 0.75f, 1.0f, maxFanLeanDegrees));
            windTimer = Mathf.Max(windTimer, Mathf.Max(0.1f, duration));
        }

        public void SetStabilized(float duration)
        {
            stabilizedTimer = Mathf.Max(stabilizedTimer, Mathf.Max(0.1f, duration));
        }

        public void ResetWobble()
        {
            leanAngle = Vector2.zero;
            leanVelocity = Vector2.zero;
            windIntensity = 0f;
            windTimer = 0f;
            stabilizedTimer = 0f;
            ApplyRotation();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            if (stabilizedTimer > 0f)
                stabilizedTimer = Mathf.Max(0f, stabilizedTimer - dt);

            Vector2 targetLean = Vector2.zero;
            float maxCap = maxLeanDegrees;

            if (windTimer > 0f)
            {
                windTimer = Mathf.Max(0f, windTimer - dt);
                windPhase += dt * 7.2f;
                float stabMul = IsStabilized ? 0.25f : 1f;
                float amp = windIntensity * stabMul;
                targetLean.x = Mathf.Sin(windPhase) * amp;
                targetLean.y = Mathf.Cos(windPhase * 0.73f) * amp * 0.55f;
                maxCap = maxFanLeanDegrees;
                if (windTimer <= 0f) windIntensity = 0f;
            }

            float stiffness = IsStabilized ? springStiffness * 1.9f : springStiffness;
            float damping = IsStabilized ? stabilizedDamping : springDamping;

            Vector2 accel = (targetLean - leanAngle) * stiffness - leanVelocity * damping;
            leanVelocity += accel * dt;
            leanAngle += leanVelocity * dt;

            float mag = leanAngle.magnitude;
            if (mag > maxCap)
            {
                leanAngle = leanAngle * (maxCap / mag);
                leanVelocity *= 0.6f;
            }

            ApplyRotation();
        }

        void ApplyRotation()
        {
            if (wobblePivot == null) return;
            wobblePivot.localRotation = Quaternion.Euler(leanAngle.y, 0f, -leanAngle.x);
        }
    }
}
