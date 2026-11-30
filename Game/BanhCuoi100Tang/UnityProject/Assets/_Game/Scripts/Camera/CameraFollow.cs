using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Straight-on FRONT-FACING studio camera (positioned along -Z looking toward +Z)
    /// with a gentle ~8° downward pitch so the 2x-tall cake tiers, frosting drips,
    /// toppings, and Left<->Right horizontal sliding read cleanly inside the 1080x1080 frame.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        public static CameraFollow I { get; private set; }

        [Header("Front-Facing Studio Framing")]
        public Vector3 baseOffset = new Vector3(0f, 2.25f, -15.6f);
        public float lookHeightOffset = -1.55f;
        public float minLookY = 2.25f;
        public float followSmoothSpeed = 6.0f;
        public float gameplayFov = 38f;

        [Header("Win / Lose Zoom Out")]
        public Vector3 winZoomOffset = new Vector3(0f, 2.7f, -19.6f);
        public Vector3 loseZoomOffset = new Vector3(0f, 2.5f, -19.2f);
        public float endSwayAmplitudeDeg = 7f;
        public float endSwaySpeed = 0.65f;

        Camera cam;
        Vector3 currentLookTarget;
        float shakeIntensity;
        float shakeDuration;
        float shakeTimer;

        bool endZoomActive;
        bool endZoomWon;
        float endSwayPhase;
        float lastKnownBaseHp = -1f;

        public float CurrentLookY => currentLookTarget.y;
        public Vector3 CurrentLookTarget => currentLookTarget;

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
            cam = GetComponent<Camera>();
            if (cam != null)
            {
                cam.fieldOfView = gameplayFov;
                cam.nearClipPlane = 0.2f;
                cam.farClipPlane = 300f;
                cam.allowHDR = false;
                cam.clearFlags = CameraClearFlags.SolidColor;
            }
        }

        void OnEnable()
        {
            GameEvents.RoundAnimationStarted += OnRoundAnimationStarted;
            GameEvents.RoundEnded += OnRoundEnded;
            GameEvents.RoundStarted += OnRoundStarted;
            GameEvents.BaseHpChanged += OnBaseHpChanged;
        }

        void OnDisable()
        {
            GameEvents.RoundAnimationStarted -= OnRoundAnimationStarted;
            GameEvents.RoundEnded -= OnRoundEnded;
            GameEvents.RoundStarted -= OnRoundStarted;
            GameEvents.BaseHpChanged -= OnBaseHpChanged;
        }

        void Start()
        {
            SnapToTowerTop();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        public void Shake(float intensity, float duration = 0.35f)
        {
            shakeIntensity = Mathf.Max(shakeIntensity, Mathf.Clamp(intensity, 0.05f, 1.4f));
            shakeDuration = Mathf.Max(shakeDuration, Mathf.Max(0.05f, duration));
            shakeTimer = Mathf.Max(shakeTimer, duration);
        }

        public void SetEndZoom(bool active, bool won)
        {
            endZoomActive = active;
            endZoomWon = won;
            if (!active) endSwayPhase = 0f;
        }

        public void SnapToTowerTop()
        {
            Vector3 look = ComputeDesiredLookTarget();
            currentLookTarget = look;
            transform.position = look + baseOffset;
            transform.LookAt(currentLookTarget);
        }

        void OnRoundAnimationStarted(RoundEndInfo info)
        {
            SetEndZoom(true, info.Won);
            if (!info.Won)
            {
                Shake(info.Reason == RoundEndReason.BaseDestroyed ? 0.80f : 0.45f, 0.60f);
            }
        }

        void OnRoundEnded(RoundEndInfo info)
        {
            SetEndZoom(true, info.Won);
        }

        void OnRoundStarted()
        {
            SetEndZoom(false, false);
            lastKnownBaseHp = -1f;
            SnapToTowerTop();
        }

        void OnBaseHpChanged(float hp, float maxHp)
        {
            if (lastKnownBaseHp >= 0f && hp < lastKnownBaseHp - 0.1f)
            {
                float dmgRatio = (lastKnownBaseHp - hp) / Mathf.Max(1f, maxHp);
                float intensity = hp <= 0f ? 0.85f : Mathf.Lerp(0.20f, 0.60f, Mathf.Clamp01(dmgRatio * 3f));
                Shake(intensity, hp <= 0f ? 0.65f : 0.35f);
            }
            lastKnownBaseHp = hp;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            Vector3 desiredLook = ComputeDesiredLookTarget();
            float smooth = 1f - Mathf.Exp(-followSmoothSpeed * dt);
            currentLookTarget = Vector3.Lerp(currentLookTarget, desiredLook, smooth);

            Vector3 desiredOffset = baseOffset;
            if (endZoomActive)
            {
                endSwayPhase += endSwaySpeed * dt;
                float yaw = Mathf.Sin(endSwayPhase) * endSwayAmplitudeDeg;
                Vector3 baseEnd = endZoomWon ? winZoomOffset : loseZoomOffset;
                desiredOffset = Quaternion.Euler(0f, yaw, 0f) * baseEnd;
            }

            Vector3 desiredPos = currentLookTarget + desiredOffset;

            Vector3 shakeOffset = Vector3.zero;
            if (shakeTimer > 0f)
            {
                shakeTimer = Mathf.Max(0f, shakeTimer - dt);
                float decay = shakeDuration > 0.001f ? Mathf.Clamp01(shakeTimer / shakeDuration) : 0f;
                float amp = shakeIntensity * decay;
                float t = Time.unscaledTime * 50f;
                shakeOffset = new Vector3(
                    Mathf.Sin(t * 1.13f) * amp,
                    Mathf.Cos(t * 1.47f) * amp * 0.9f,
                    0f);
                if (shakeTimer <= 0f)
                {
                    shakeIntensity = 0f;
                    shakeDuration = 0f;
                }
            }

            transform.position = Vector3.Lerp(transform.position, desiredPos, smooth) + shakeOffset;
            transform.LookAt(currentLookTarget + shakeOffset * 0.35f);
        }

        Vector3 ComputeDesiredLookTarget()
        {
            var tower = TowerModel.I;
            if (tower == null) return new Vector3(0f, minLookY, 0f);

            if (endZoomActive)
            {
                float y = endZoomWon
                    ? Mathf.Max(minLookY, tower.TopY - 2.6f)
                    : Mathf.Clamp(tower.TopY * 0.35f, 1.4f, 4.5f);
                return new Vector3(0f, y, 0f);
            }

            Vector3 top = tower.TopWorldPos;
            float lookY = Mathf.Max(minLookY, top.y + lookHeightOffset);
            return new Vector3(top.x * 0.18f, lookY, 0f);
        }
    }
}
