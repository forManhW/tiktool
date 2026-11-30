using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Phase 5 Front-Facing Horizontal Stack Controller:
    /// Slides real 3D whole-cake tiers horizontally Left <-> Right (X-axis only) strictly flush
    /// on top of the highest placed tier (bottom pivot at LocalTopY = zero gap!), pauses cleanly
    /// during viewer Sabotage strikes via PauseForSabotage(duration), uses forgiving 22% perfect snap
    /// & 68% min width floor so real 3D cakes always look lush, and spawns real 3D cake slices on trim.
    /// </summary>
    public class StackController : MonoBehaviour
    {
        public static StackController I { get; private set; }

        [Header("Horizontal Sliding Config")]
        public float slideRange = 3.10f;
        public float forgivingPerfectTolerance = 0.22f;
        public float prettyMinWidthRatio = 0.68f;
        public int perfectStreakToExpand = 3;
        public float perfectExpandRatio = 0.15f;

        // Active sliding real 3D cake state (X-axis Left <-> Right only)
        GameObject activeLayerGo;
        int activePrefabIndex;
        CakeFlavor activeFlavor;
        readonly SlideAxis currentAxis = SlideAxis.X;
        float slidePosition;
        float slideDirection = 1f;
        float activeWidthX;
        float activeWidthZ;
        int consecutivePerfects;

        // Sabotage strike pause timer: hides active layer & ignores drop while attack hits the tower
        float sabotagePauseTimer;
        bool roundHooksBound;

        public SlideAxis CurrentAxis => currentAxis;
        public int ConsecutivePerfects => consecutivePerfects;
        public bool IsSabotagePaused => sabotagePauseTimer > 0f;
        public float SabotagePauseRemaining => sabotagePauseTimer;
        public bool IsBlackoutActive => false;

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
        }

        void OnEnable()
        {
            GameEvents.RoundAnimationStarted += OnRoundAnimationStarted;
            GameEvents.RoundStarted += OnRoundStarted;
            BindRoundHooks();
        }

        void Start()
        {
            BindRoundHooks();
            if (activeLayerGo == null && GameState.CurrentPhase == Phase.Playing)
            {
                SpawnNextSlidingLayer();
            }
        }

        void OnDisable()
        {
            GameEvents.RoundAnimationStarted -= OnRoundAnimationStarted;
            GameEvents.RoundStarted -= OnRoundStarted;
            UnbindRoundHooks();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            DestroyActiveLayer();
        }

        void BindRoundHooks()
        {
            if (roundHooksBound || RoundManager.I == null) return;
            RoundManager.I.OnDropRequested += HandleDropRequested;
            RoundManager.I.OnResetFieldRequested += ResetField;
            roundHooksBound = true;
        }

        void UnbindRoundHooks()
        {
            if (!roundHooksBound) return;
            if (RoundManager.I != null)
            {
                RoundManager.I.OnDropRequested -= HandleDropRequested;
                RoundManager.I.OnResetFieldRequested -= ResetField;
            }
            roundHooksBound = false;
        }

        void HandleDropRequested() => DropCurrentLayer();

        void OnRoundAnimationStarted(RoundEndInfo info)
        {
            sabotagePauseTimer = 0f;
            DestroyActiveLayer();
        }

        void OnRoundStarted()
        {
            sabotagePauseTimer = 0f;
            if (activeLayerGo == null && GameState.CurrentPhase == Phase.Playing)
            {
                SpawnNextSlidingLayer();
            }
        }

        /// <summary>
        /// Temporarily pauses/hides the streamer's sliding cake while a Sabotage strike
        /// (pha_tru_tang / pha_quat_tran) is hitting the tower, then smoothly resumes at new top height.
        /// </summary>
        public void PauseForSabotage(float duration)
        {
            float clamped = Mathf.Clamp(duration, 0.15f, 3.0f);
            sabotagePauseTimer = Mathf.Max(sabotagePauseTimer, clamped);
            if (activeLayerGo != null) activeLayerGo.SetActive(false);
        }

        public void ResetField()
        {
            ClearActiveEffects();
            sabotagePauseTimer = 0f;
            consecutivePerfects = 0;
            DestroyActiveLayer();
            if (GameState.CurrentPhase == Phase.Playing)
            {
                SpawnNextSlidingLayer();
            }
        }

        public void ClearActiveEffects()
        {
            // Retained as clean no-op hook for RoundManager/EffectQueue compatibility
        }

        public void DropCurrentLayer()
        {
            if (IsSabotagePaused) return;
            DropCurrentLayerInternal(forceAligned: false);
        }

        public void ForceCleanDrop()
        {
            if (IsSabotagePaused)
            {
                sabotagePauseTimer = 0f;
                if (activeLayerGo != null) activeLayerGo.SetActive(true);
            }
            DropCurrentLayerInternal(forceAligned: true);
        }

        public void DropAlignedForDebug() => ForceCleanDrop();

        public void ForceMissDrop()
        {
            if (GameState.CurrentPhase != Phase.Playing) return;
            var tower = TowerModel.I;
            if (tower == null) return;
            sabotagePauseTimer = 0f;
            if (activeLayerGo == null) SpawnNextSlidingLayer();

            Vector3 dropPos = activeLayerGo != null
                ? activeLayerGo.transform.position + Vector3.up * (tower.layerHeight * 0.5f)
                : tower.TopWorldPos + Vector3.right * (slideRange + 1.2f);

            Color col = TowerModel.GetFlavorColor(activeFlavor);
            tower.SpawnFallingCutPiece(
                dropPos,
                new Vector3(activeWidthX * 0.5f, tower.layerHeight, activeWidthZ * 0.5f),
                col,
                new Vector3(slideDirection * 2.4f, 0.6f, 2.2f));

            DestroyActiveLayer();
            consecutivePerfects = 0;

            GameEvents.RaisePopupRequested("toang", "TOANG!", dropPos);
            CameraFollow.I?.Shake(0.22f, 0.25f);
            RoundManager.I?.OnMissedDrop();

            if (GameState.CurrentPhase == Phase.Playing)
            {
                SpawnNextSlidingLayer();
            }
        }

        void DropCurrentLayerInternal(bool forceAligned)
        {
            if (GameState.CurrentPhase != Phase.Playing) return;
            var tower = TowerModel.I;
            if (tower == null) return;

            if (activeLayerGo == null)
            {
                SpawnNextSlidingLayer();
                if (activeLayerGo == null) return;
            }

            Vector3 topCenter = tower.TopCenter;
            float prevCenter = topCenter.x;
            float prevWidth = tower.TopWidthX;
            float curWidth = activeWidthX;
            float curCenter = forceAligned ? prevCenter : slidePosition;

            var settings = GameSettings.Current;
            float baseTol = settings != null ? settings.perfectToleranceRatio : SliceUtil.DefaultPerfectToleranceRatio;
            float tol = Mathf.Max(baseTol, forgivingPerfectTolerance);
            float minRatio = Mathf.Max(settings != null ? settings.minWidthRatio : SliceUtil.DefaultMinWidthRatio, prettyMinWidthRatio);

            SliceResult slice = SliceUtil.ComputeSlice(
                curCenter,
                curWidth,
                prevCenter,
                prevWidth,
                tower.initialWidth,
                tol,
                minRatio);

            float dropMidY = tower.LocalTopY + tower.layerHeight * 0.5f;
            Vector3 dropWorldPos = tower.TowerRoot.TransformPoint(new Vector3(curCenter, dropMidY, 0f));
            Color flavorColor = TowerModel.GetFlavorColor(activeFlavor);

            if (slice.Missed)
            {
                tower.SpawnFallingCutPiece(
                    dropWorldPos,
                    new Vector3(activeWidthX * 0.5f, tower.layerHeight, activeWidthZ * 0.5f),
                    flavorColor,
                    new Vector3(slideDirection * 2.4f, 0.5f, 2.2f));

                DestroyActiveLayer();
                consecutivePerfects = 0;

                GameEvents.RaisePopupRequested("toang", "TOANG!", dropWorldPos);
                CameraFollow.I?.Shake(0.20f, 0.22f);
                RoundManager.I?.OnMissedDrop();

                if (GameState.CurrentPhase == Phase.Playing)
                {
                    SpawnNextSlidingLayer();
                }
                return;
            }

            float newX = slice.NewCenter;
            float newWidthX = slice.NewWidth;
            float newWidthZ = tower.initialWidth;

            bool expanded = false;
            if (slice.Perfect)
            {
                consecutivePerfects++;
                if (consecutivePerfects >= perfectStreakToExpand)
                {
                    consecutivePerfects = 0;
                    bool canExpand = newWidthX < tower.initialWidth - 0.02f;
                    newWidthX = SliceUtil.ComputeExpandedWidth(newWidthX, tower.initialWidth, perfectExpandRatio);
                    expanded = canExpand;
                }
            }
            else
            {
                consecutivePerfects = 0;

                if (slice.HasCutPiece)
                {
                    Vector3 cutLocal = new Vector3(slice.CutCenter, dropMidY, 0f);
                    Vector3 cutSize = new Vector3(slice.CutWidth, tower.layerHeight, newWidthZ * 0.5f);
                    float pushDir = slice.OffsetSigned >= 0f ? 1f : -1f;
                    Vector3 vel = new Vector3(pushDir * 2.8f, 0.8f, 2.2f);
                    tower.SpawnFallingCutPiece(tower.TowerRoot.TransformPoint(cutLocal), cutSize, flavorColor, vel);
                }

                if (TowerWobble.I != null)
                {
                    float imp = Mathf.Clamp(slice.OffsetSigned * 1.3f, -2.8f, 2.8f);
                    TowerWobble.I.AddImpulse(imp, 0f);
                }
            }

            DestroyActiveLayer();
            CakeLayerData placed = tower.PlaceLayer(newX, 0f, newWidthX, newWidthZ, activeFlavor, animatePop: true, forcedPrefabIndex: activePrefabIndex);
            Vector3 placedWorldPos = placed.Visual != null
                ? placed.Visual.transform.position + Vector3.up * (tower.layerHeight * 0.85f)
                : dropWorldPos;

            if (slice.Perfect)
            {
                string label = expanded ? "HOÀN HẢO! +15%" : "TING!";
                GameEvents.RaisePopupRequested("ting", label, placedWorldPos);
                AudioManager.I?.PlaySfx("sfx_perfect_ting", 1f, 1f + Mathf.Min(0.25f, consecutivePerfects * 0.08f));
                tower.SpawnDropParticles(placedWorldPos, perfect: true, expanded: expanded);
            }
            else
            {
                GameEvents.RaisePopupRequested("bep", "BẸP!", placedWorldPos);
                AudioManager.I?.PlaySfx("sfx_slice_bep");
                tower.SpawnDropParticles(placedWorldPos, perfect: false, expanded: false);
            }

            RoundManager.I?.OnFloorPlaced();

            if (GameState.CurrentPhase == Phase.Playing)
            {
                SpawnNextSlidingLayer();
            }
        }

        public void SyncActiveLayerToTowerTop()
        {
            var tower = TowerModel.I;
            if (tower == null || GameState.CurrentPhase != Phase.Playing) return;

            if (activeLayerGo == null)
            {
                SpawnNextSlidingLayer();
                return;
            }

            bool sizeChanged = Mathf.Abs(activeWidthX - tower.TopWidthX) > 0.01f
                            || Mathf.Abs(activeWidthZ - tower.TopWidthZ) > 0.01f;

            if (sizeChanged)
            {
                activeWidthX = tower.TopWidthX;
                activeWidthZ = tower.initialWidth;
                DestroyActiveLayer();
                activeLayerGo = tower.CreatePreviewCakeVisual(activeWidthX, activeWidthZ, activePrefabIndex, tower.TowerRoot);
            }

            activeLayerGo.SetActive(!IsSabotagePaused);
            ApplyActiveLayerTransform();
        }

        void SpawnNextSlidingLayer()
        {
            var tower = TowerModel.I;
            if (tower == null) return;

            DestroyActiveLayer();

            activeWidthX = tower.TopWidthX;
            activeWidthZ = tower.initialWidth;
            activePrefabIndex = tower.PickNextCakeIndex();
            activeFlavor = (CakeFlavor)(activePrefabIndex % 8);

            float center = tower.TopCenter.x;
            slideDirection = (tower.FloorCount % 2 == 0) ? 1f : -1f;
            slidePosition = center - slideDirection * (slideRange * 0.72f);

            activeLayerGo = tower.CreatePreviewCakeVisual(activeWidthX, activeWidthZ, activePrefabIndex, tower.TowerRoot);
            activeLayerGo.SetActive(!IsSabotagePaused);
            ApplyActiveLayerTransform();
        }

        void DestroyActiveLayer()
        {
            if (activeLayerGo != null)
            {
                Destroy(activeLayerGo);
                activeLayerGo = null;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (GameState.CurrentPhase == Phase.Paused) return;

            if (sabotagePauseTimer > 0f)
            {
                sabotagePauseTimer = Mathf.Max(0f, sabotagePauseTimer - dt);
                if (sabotagePauseTimer <= 0f && GameState.CurrentPhase == Phase.Playing)
                {
                    SyncActiveLayerToTowerTop();
                }
            }

            if (GameState.CurrentPhase != Phase.Playing) return;

            var tower = TowerModel.I;
            if (tower == null) return;

            if (IsSabotagePaused)
            {
                if (activeLayerGo != null && activeLayerGo.activeSelf) activeLayerGo.SetActive(false);
                return;
            }

            if (activeLayerGo == null) SpawnNextSlidingLayer();
            if (activeLayerGo != null && !activeLayerGo.activeSelf) activeLayerGo.SetActive(true);

            float speed = ComputeCurrentSlideSpeed();
            float targetCenter = tower.TopCenter.x;
            float minPos = targetCenter - slideRange;
            float maxPos = targetCenter + slideRange;

            slidePosition += slideDirection * speed * dt;
            if (slidePosition >= maxPos)
            {
                slidePosition = maxPos;
                slideDirection = -1f;
            }
            else if (slidePosition <= minPos)
            {
                slidePosition = minPos;
                slideDirection = 1f;
            }

            ApplyActiveLayerTransform();
        }

        float ComputeCurrentSlideSpeed()
        {
            var settings = GameSettings.Current;
            float baseSpeed = settings != null ? settings.baseMoveSpeed : 2.6f;
            float topScale = settings != null ? settings.speedScaleAtTop : 1.2f;

            var rm = RoundManager.I;
            int goal = rm != null && rm.GoalFloors > 0 ? rm.GoalFloors : 100;
            int floor = rm != null ? rm.Floor : (TowerModel.I != null ? TowerModel.I.FloorCount : 0);
            float progress = Mathf.Clamp01((float)floor / goal);

            return Mathf.Clamp(baseSpeed * Mathf.Lerp(1.0f, topScale, progress), 0.8f, 10.5f);
        }

        void ApplyActiveLayerTransform()
        {
            var tower = TowerModel.I;
            if (activeLayerGo == null || tower == null) return;

            // Bottom pivot of real 3D cake tier sits strictly flush at tower.LocalTopY (0.000m gap!)
            activeLayerGo.transform.localPosition = new Vector3(slidePosition, tower.LocalTopY, 0f);
        }
    }
}
