using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhCuoi100Tang.UI
{
    /// <summary>
    /// HUD mép trên khung 1080x1080 (~12% chiều cao):
    /// - Ô số Win (hỗ trợ số âm như WIN -12 / 10, nhún khi đổi)
    /// - Ô tiến độ tầng động theo goalFloors + thanh tiến độ %
    /// - Hàng icon mạng kem (cupcake)
    /// - Thanh HP Đế Đặt Bánh (đổi màu xanh/vàng/đỏ, rung và nháy khi dưới 35%)
    /// </summary>
    public class TopHudView : MonoBehaviour
    {
        [Header("Win Box (Top-Left)")]
        public RectTransform winBoxRect;
        public TMP_Text winLabel;

        [Header("Floor Progress (Top-Right)")]
        public RectTransform floorBoxRect;
        public TMP_Text floorLabel;
        public Image floorFillImage;
        public Image stageBadgeBg;
        public TMP_Text stageLabel;

        [Header("Cream Lives")]
        public RectTransform livesPillRect;
        public Image livesPillBg;
        public Image[] lifeIcons;
        public Sprite lifeFullSprite;
        public Sprite lifeEmptySprite;

        [Header("Base Pedestal HP")]
        public RectTransform baseHpContainer;
        public Image baseHpFillMask;
        public Image baseHpFill;
        public TMP_Text baseHpLabel;

        Vector2 baseHpRestPos;
        bool hasBaseHpRestPos;
        float winPunchTimer;
        float floorPunchTimer;
        float hpShakeTimer;
        float currentHpRatio = 1f;
        int lastWins = int.MinValue;
        int lastFloor = -1;

        void Awake()
        {
            if (baseHpContainer != null)
            {
                baseHpRestPos = baseHpContainer.anchoredPosition;
                hasBaseHpRestPos = true;
            }
            if (stageBadgeBg != null && stageBadgeBg.sprite == null)
            {
                stageBadgeBg.sprite = UIStyleHelper.GetRoundedRectSprite(16, 64);
                stageBadgeBg.type = Image.Type.Sliced;
            }
            if (livesPillBg != null && livesPillBg.sprite == null)
            {
                livesPillBg.sprite = UIStyleHelper.GetRoundedRectSprite(22, 64);
                livesPillBg.type = Image.Type.Sliced;
            }
            if (baseHpFillMask != null && baseHpFillMask.sprite == null)
            {
                baseHpFillMask.sprite = UIStyleHelper.GetRoundedRectSprite(28, 64);
                baseHpFillMask.type = Image.Type.Sliced;
            }
            if (floorFillImage != null && floorFillImage.sprite == null)
                floorFillImage.sprite = UIStyleHelper.GetWhiteSprite();
            if (baseHpFill != null && baseHpFill.sprite == null)
                baseHpFill.sprite = UIStyleHelper.GetWhiteSprite();
        }

        void OnEnable()
        {
            GameEvents.WinsChanged += OnWinsChanged;
            GameEvents.FloorChanged += OnFloorChanged;
            GameEvents.BaseHpChanged += OnBaseHpChanged;
            GameEvents.LivesChanged += OnLivesChanged;
            GameEvents.RoundStarted += RefreshFromRoundManager;
        }

        void OnDisable()
        {
            GameEvents.WinsChanged -= OnWinsChanged;
            GameEvents.FloorChanged -= OnFloorChanged;
            GameEvents.BaseHpChanged -= OnBaseHpChanged;
            GameEvents.LivesChanged -= OnLivesChanged;
            GameEvents.RoundStarted -= RefreshFromRoundManager;
        }

        void Start()
        {
            RefreshFromRoundManager();
        }

        void RefreshFromRoundManager()
        {
            var rm = RoundManager.I;
            if (rm == null) return;
            OnWinsChanged(rm.Wins, rm.TargetWins);
            OnFloorChanged(rm.Floor, rm.GoalFloors);
            OnBaseHpChanged(rm.BaseHp, rm.BaseMaxHp);
            OnLivesChanged(rm.Lives, rm.MaxLives);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (winPunchTimer > 0f && winBoxRect != null)
            {
                winPunchTimer = Mathf.Max(0f, winPunchTimer - dt * 3.8f);
                float s = 1f + Mathf.Sin(winPunchTimer * Mathf.PI) * 0.16f;
                winBoxRect.localScale = new Vector3(s, s, 1f);
            }

            if (floorPunchTimer > 0f && floorBoxRect != null)
            {
                floorPunchTimer = Mathf.Max(0f, floorPunchTimer - dt * 4.2f);
                float s = 1f + Mathf.Sin(floorPunchTimer * Mathf.PI) * 0.10f;
                floorBoxRect.localScale = new Vector3(s, s, 1f);
            }

            if (baseHpContainer != null && hasBaseHpRestPos)
            {
                if (hpShakeTimer > 0f)
                {
                    hpShakeTimer = Mathf.Max(0f, hpShakeTimer - dt);
                    float amp = 6f * (hpShakeTimer / 0.35f);
                    baseHpContainer.anchoredPosition = baseHpRestPos + new Vector2(
                        Mathf.Sin(Time.unscaledTime * 55f) * amp,
                        Mathf.Cos(Time.unscaledTime * 47f) * amp * 0.4f);
                }
                else if (currentHpRatio < 0.35f && currentHpRatio > 0f)
                {
                    float pulse = Mathf.Sin(Time.unscaledTime * 14f);
                    baseHpContainer.anchoredPosition = baseHpRestPos + new Vector2(pulse * 2.5f, 0f);
                    if (baseHpFill != null)
                    {
                        float blink = 0.72f + 0.28f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7f));
                        Color c = UIStyleHelper.HpLow;
                        c.a = blink;
                        baseHpFill.color = c;
                    }
                }
                else
                {
                    baseHpContainer.anchoredPosition = baseHpRestPos;
                }
            }
        }

        void OnWinsChanged(int wins, int targetWins)
        {
            if (winLabel != null)
            {
                winLabel.text = UIStyleHelper.FormatWinText(wins, targetWins);
                winLabel.color = wins < 0 ? UIStyleHelper.SabotageRed : UIStyleHelper.GoldAccent;
            }
            if (lastWins != int.MinValue && lastWins != wins)
            {
                winPunchTimer = 1f;
            }
            lastWins = wins;
        }

        void OnFloorChanged(int floor, int goalFloors)
        {
            int safeGoal = Mathf.Max(1, goalFloors);
            float ratio = Mathf.Clamp01((float)floor / safeGoal);

            if (floorLabel != null)
                floorLabel.text = UIStyleHelper.FormatFloorText(floor, safeGoal);

            if (floorFillImage != null)
                floorFillImage.fillAmount = ratio;

            if (stageLabel != null)
                stageLabel.text = GetStageCaption(ratio, floor >= safeGoal);

            if (lastFloor >= 0 && lastFloor != floor)
                floorPunchTimer = 1f;
            lastFloor = floor;
        }

        void OnBaseHpChanged(float hp, float maxHp)
        {
            float safeMax = Mathf.Max(1f, maxHp);
            float prev = currentHpRatio;
            currentHpRatio = Mathf.Clamp01(hp / safeMax);

            if (baseHpFill != null)
            {
                baseHpFill.fillAmount = currentHpRatio;
                baseHpFill.color = UIStyleHelper.GetHpColor(currentHpRatio);
            }

            if (baseHpLabel != null)
                baseHpLabel.text = $"Đế bánh {Mathf.CeilToInt(Mathf.Max(0f, hp))}/{Mathf.RoundToInt(safeMax)}";

            if (currentHpRatio < prev - 0.001f)
                hpShakeTimer = 0.35f;
        }

        void OnLivesChanged(int lives, int maxLives)
        {
            if (lifeIcons == null) return;
            int clampedMax = Mathf.Clamp(maxLives, 1, lifeIcons.Length);
            for (int i = 0; i < lifeIcons.Length; i++)
            {
                var img = lifeIcons[i];
                if (img == null) continue;
                bool slotVisible = i < clampedMax;
                img.gameObject.SetActive(slotVisible);
                if (!slotVisible) continue;

                bool alive = i < lives;
                if (lifeFullSprite != null && lifeEmptySprite != null)
                {
                    img.sprite = alive ? lifeFullSprite : lifeEmptySprite;
                    img.color = Color.white;
                }
                else
                {
                    img.sprite = UIStyleHelper.GetCircleSprite();
                    img.color = alive ? UIStyleHelper.CandyPink : new Color(0.45f, 0.45f, 0.5f, 0.45f);
                }
            }

            if (livesPillRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(livesPillRect);
            }
        }

        static string GetStageCaption(float ratio, bool reachedTop)
        {
            if (reachedTop) return "Mặt Trăng • 100%";
            if (ratio >= 0.80f) return "Vũ Trụ";
            if (ratio >= 0.60f) return "Tầng Mây Cao";
            if (ratio >= 0.40f) return "Trên Tháp Nước";
            if (ratio >= 0.20f) return "Mái Ngói Làng";
            return "Tiệm Bánh Bông Lan";
        }
    }
}
