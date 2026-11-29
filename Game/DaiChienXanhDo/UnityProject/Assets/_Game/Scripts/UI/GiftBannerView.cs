using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DaiChienXanhDo.UI
{
    /// <summary>
    /// UI-4.3 & UI-6: Thông báo quà / hiệu ứng bật TO, RÕ ở vùng giữa màn hình và hơi lệch theo phe
    /// (Xanh lệch trái, Đỏ lệch phải). Bật cho mọi loại hiệu ứng trong ~1 giây rồi tắt nhanh để không che trận đánh.
    /// Hỗ trợ khung 3D gift_banner.png (ô tròn bên trái cho icon, nền sáng ở giữa cho chữ, avatar tròn bên phải).
    /// </summary>
    public class GiftBannerView : MonoBehaviour
    {
        [Serializable]
        public struct EffectIconEntry
        {
            public string effectId;
            public Sprite sprite;
        }

        const int MinBannerTier = 0;
        const int MaxQueueSize = 6;

        static readonly Color BlueBgTint = new Color32(0x0B, 0x1E, 0x3D, 0xEA);
        static readonly Color RedBgTint = new Color32(0x3B, 0x0E, 0x14, 0xEA);
        static readonly Color BlueBadgeLightBg = new Color32(0x15, 0x5E, 0xD8, 0xFF);
        static readonly Color RedBadgeLightBg = new Color32(0xD6, 0x1F, 0x26, 0xFF);
        static readonly Color DarkInkColor = new Color32(0x0E, 0x17, 0x2A, 0xFF);
        static readonly Color EffectInkBlue = new Color32(0x1D, 0x4E, 0xD8, 0xFF);
        static readonly Color EffectInkRed = new Color32(0xC8, 0x1E, 0x1E, 0xFF);
        static readonly Color EffectInkBig = new Color32(0xC2, 0x41, 0x0C, 0xFF);

        [Header("Banner References")]
        public GameObject bannerRoot;
        public RectTransform animatedRect;
        public CanvasGroup canvasGroup;
        public Image frameImage;
        public Image backgroundImage;
        public Image accentGlowImage;
        public GameObject iconContainer;
        public Image iconImage;
        public TMP_Text senderText;
        public TMP_Text effectText;
        public TMP_Text teamBadgeText;
        public RectTransform textColumnRect;

        [Header("Art Frame Mode (gift_banner.png)")]
        public bool useArtFrame;

        [Header("UI-6 Effect Icons (wired by UISetupBuilder)")]
        public EffectIconEntry[] icons;

        [Header("Timing & Animation")]
        public float displayDuration = 1.05f;
        public float busyDisplayDuration = 0.85f;
        public float slideInDuration = 0.16f;
        public float fadeOutDuration = 0.16f;
        public float slideOffsetX = 90f;
        public float teamOffsetX = 76f;

        readonly List<EffectNotice> pendingQueue = new List<EffectNotice>(MaxQueueSize + 1);
        readonly Dictionary<string, Sprite> iconCache = new Dictionary<string, Sprite>(16, StringComparer.OrdinalIgnoreCase);

        Vector2 baseAnchoredPos;
        bool basePosCaptured;
        bool iconMapBuilt;
        bool isShowing;
        float elapsed;
        float currentDuration;
        Team currentTeam = Team.Blue;

        // Avatar người tặng (tạo lúc chạy, đặt bên phải vùng chữ)
        RawImage avatarPic;
        GameObject avatarRoot;
        int avatarToken;

        float defaultTextAnchorMaxX = -1f;
        float defaultTextWidth = -1f;
        const float ArtAvatarAnchorMaxX = 0.688f;
        const float FallbackAvatarReserve = 76f;

        void Awake()
        {
            CaptureBasePosition();
            BuildIconLookup();
            HideImmediate();
        }

        void OnEnable()
        {
            CaptureBasePosition();
            BuildIconLookup();
            GameEvents.EffectStarted += OnEffectStarted;
            GameEvents.RoundReset += OnRoundReset;
        }

        void OnDisable()
        {
            GameEvents.EffectStarted -= OnEffectStarted;
            GameEvents.RoundReset -= OnRoundReset;
            ClearQueueAndHide();
        }

        void CaptureBasePosition()
        {
            if (basePosCaptured || animatedRect == null) return;
            baseAnchoredPos = animatedRect.anchoredPosition;
            basePosCaptured = true;
        }

        void BuildIconLookup()
        {
            if (iconMapBuilt) return;
            iconMapBuilt = true;
            iconCache.Clear();

            if (icons == null) return;
            for (int i = 0; i < icons.Length; i++)
            {
                string id = icons[i].effectId;
                if (!string.IsNullOrEmpty(id) && icons[i].sprite != null)
                {
                    iconCache[id] = icons[i].sprite;
                }
            }
        }

        void OnEffectStarted(EffectNotice notice)
        {
            if (notice.Tier < MinBannerTier) return;
            if (string.IsNullOrEmpty(notice.EffectId)) return;

            // Khi đông khách gửi quà nhỏ liên tục, giữ hàng đợi ngắn để thông báo luôn sát thời gian thực
            if (notice.Tier <= 1)
            {
                for (int i = pendingQueue.Count - 1; i >= 0; i--)
                {
                    if (pendingQueue[i].Tier <= 1 && pendingQueue[i].Team == notice.Team)
                    {
                        pendingQueue.RemoveAt(i);
                        break;
                    }
                }
            }

            if (pendingQueue.Count >= MaxQueueSize)
            {
                int dropIdx = 0;
                for (int i = 0; i < pendingQueue.Count; i++)
                {
                    if (pendingQueue[i].Tier < pendingQueue[dropIdx].Tier) dropIdx = i;
                }
                pendingQueue.RemoveAt(dropIdx);
            }

            pendingQueue.Add(notice);

            if (!isShowing)
            {
                ShowNext();
            }
        }

        void OnRoundReset()
        {
            ClearQueueAndHide();
        }

        public void ClearQueueAndHide()
        {
            pendingQueue.Clear();
            HideImmediate();
        }

        void HideImmediate()
        {
            isShowing = false;
            elapsed = 0f;
            avatarToken++;
            if (avatarRoot != null) avatarRoot.SetActive(false);
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            if (animatedRect != null && basePosCaptured)
            {
                animatedRect.anchoredPosition = baseAnchoredPos;
                animatedRect.localScale = Vector3.one;
            }
            if (bannerRoot != null && bannerRoot != gameObject)
            {
                bannerRoot.SetActive(false);
            }
        }

        void ShowNext()
        {
            if (pendingQueue.Count == 0)
            {
                HideImmediate();
                return;
            }

            // Ưu tiên quà bậc cao hơn nếu có trong hàng đợi
            int pick = 0;
            for (int i = 1; i < pendingQueue.Count; i++)
            {
                if (pendingQueue[i].Tier > pendingQueue[pick].Tier) pick = i;
            }
            EffectNotice notice = pendingQueue[pick];
            pendingQueue.RemoveAt(pick);

            isShowing = true;
            elapsed = 0f;
            currentTeam = notice.Team;
            currentDuration = pendingQueue.Count > 0 ? Mathf.Max(0.75f, busyDisplayDuration) : Mathf.Max(0.85f, displayDuration);

            if (bannerRoot != null && bannerRoot != gameObject)
            {
                bannerRoot.SetActive(true);
            }

            Color teamColor = notice.Team.TeamColor();
            if (accentGlowImage != null)
            {
                accentGlowImage.color = new Color(teamColor.r, teamColor.g, teamColor.b, useArtFrame ? 0.55f : 0.38f);
            }

            if (useArtFrame)
            {
                if (backgroundImage != null) backgroundImage.color = Color.white;
                if (frameImage != null) frameImage.gameObject.SetActive(false);
                if (teamBadgeText != null)
                {
                    teamBadgeText.text = $"PHE {notice.Team.DisplayName()}";
                    teamBadgeText.color = notice.Team == Team.Blue ? BlueBadgeLightBg : RedBadgeLightBg;
                }
                if (senderText != null) senderText.color = DarkInkColor;
                if (effectText != null)
                {
                    effectText.color = notice.Tier >= 4 ? EffectInkBig : (notice.Team == Team.Blue ? EffectInkBlue : EffectInkRed);
                }
            }
            else
            {
                if (frameImage != null) { frameImage.gameObject.SetActive(true); frameImage.color = teamColor; }
                if (backgroundImage != null) backgroundImage.color = notice.Team == Team.Blue ? BlueBgTint : RedBgTint;
                if (teamBadgeText != null)
                {
                    teamBadgeText.text = $"PHE {notice.Team.DisplayName()}";
                    teamBadgeText.color = teamColor;
                }
            }

            string senderName = (notice.By != null && !string.IsNullOrEmpty(notice.By.Nickname))
                ? notice.By.Nickname
                : "Người xem";
            if (senderText != null)
            {
                senderText.text = senderName;
            }

            string effectLabel = !string.IsNullOrEmpty(notice.DisplayName) ? notice.DisplayName : notice.EffectId;
            if (notice.Amount > 1)
            {
                effectLabel = $"{effectLabel} x{notice.Amount}";
            }
            if (effectText != null)
            {
                effectText.text = effectLabel;
            }

            Sprite resolvedIcon = ResolveIcon(notice.EffectId);
            bool hasIcon = resolvedIcon != null;
            if (iconImage != null)
            {
                iconImage.sprite = resolvedIcon;
                iconImage.preserveAspect = true;
                iconImage.gameObject.SetActive(hasIcon);
            }
            if (iconContainer != null)
            {
                iconContainer.SetActive(hasIcon);
            }

            ShowAvatar(notice);
            ApplyAnimation(0f);
        }

        void SetTextColumnForAvatar(bool hasAvatar)
        {
            RectTransform col = textColumnRect != null ? textColumnRect : (senderText != null ? senderText.transform.parent as RectTransform : null);
            if (col == null) return;

            if (useArtFrame)
            {
                if (defaultTextAnchorMaxX < 0f) defaultTextAnchorMaxX = col.anchorMax.x;
                Vector2 amax = col.anchorMax;
                amax.x = hasAvatar ? Mathf.Min(defaultTextAnchorMaxX, ArtAvatarAnchorMaxX) : defaultTextAnchorMaxX;
                col.anchorMax = amax;
            }
            else
            {
                if (defaultTextWidth < 0f) defaultTextWidth = col.sizeDelta.x;
                col.sizeDelta = new Vector2(hasAvatar ? defaultTextWidth - FallbackAvatarReserve : defaultTextWidth, col.sizeDelta.y);
            }

            if (senderText != null) senderText.overflowMode = TextOverflowModes.Ellipsis;
            if (effectText != null) effectText.overflowMode = TextOverflowModes.Ellipsis;
        }

        void ShowAvatar(EffectNotice notice)
        {
            int token = ++avatarToken;
            if (avatarRoot != null) avatarRoot.SetActive(false);
            SetTextColumnForAvatar(false);
            string url = notice.By != null ? notice.By.AvatarUrl : null;
            if (string.IsNullOrEmpty(url)) return;

            AvatarCache.Get(url, tex =>
            {
                if (tex == null || token != avatarToken || !isShowing) return;
                if (avatarRoot == null)
                {
                    Transform parent = animatedRect != null ? animatedRect : transform;
                    float size = useArtFrame ? 78f : 72f;
                    avatarPic = AvatarCache.BuildWidget(parent, "SenderAvatar", size, Color.white, out avatarRoot);
                    var rt = (RectTransform)avatarRoot.transform;
                    if (useArtFrame)
                    {
                        rt.anchorMin = rt.anchorMax = new Vector2(0.752f, 0.418f);
                        rt.pivot = new Vector2(0.5f, 0.5f);
                        rt.anchoredPosition = Vector2.zero;
                    }
                    else
                    {
                        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
                        rt.pivot = new Vector2(0.5f, 0.5f);
                        rt.anchoredPosition = new Vector2(-50f, 0f);
                    }
                }
                avatarPic.texture = tex;
                AvatarCache.SetRingColor(avatarRoot, notice.Team.TeamColor());
                avatarRoot.transform.SetAsLastSibling();
                avatarRoot.SetActive(true);
                SetTextColumnForAvatar(true);
            });
        }

        Sprite ResolveIcon(string effectId)
        {
            if (string.IsNullOrEmpty(effectId)) return null;

            BuildIconLookup();

            if (iconCache.TryGetValue(effectId, out Sprite cached))
            {
                return cached;
            }

            Sprite fallback = Resources.Load<Sprite>($"UI/Icons/icon_{effectId}");
            iconCache[effectId] = fallback;
            return fallback;
        }

        void Update()
        {
            if (!isShowing) return;

            elapsed += Time.deltaTime;
            float total = Mathf.Max(0.7f, currentDuration);

            if (elapsed >= total)
            {
                ShowNext();
                return;
            }

            ApplyAnimation(elapsed);
        }

        void ApplyAnimation(float t)
        {
            float total = Mathf.Max(0.7f, currentDuration);
            float inDur = Mathf.Clamp(slideInDuration, 0.05f, total * 0.35f);
            float outDur = Mathf.Clamp(fadeOutDuration, 0.05f, total * 0.35f);

            // Phe Xanh lệch trái (-1) trượt từ trái vào; Phe Đỏ lệch phải (+1) trượt từ phải vào
            float sideDir = currentTeam == Team.Blue ? -1f : 1f;
            float teamShift = sideDir * teamOffsetX;

            float alpha = 1f;
            float animOffsetX = 0f;
            float scale = 1f;

            if (t < inDur)
            {
                float p = Mathf.Clamp01(t / inDur);
                float easeOut = 1f - (1f - p) * (1f - p) * (1f - p);
                alpha = Mathf.Clamp01(p * 1.6f);
                animOffsetX = sideDir * slideOffsetX * (1f - easeOut);
                float overshoot = Mathf.Sin(p * Mathf.PI) * 0.1f;
                scale = Mathf.Lerp(0.78f, 1f, easeOut) + overshoot;
            }
            else if (t > total - outDur)
            {
                float p = Mathf.Clamp01((t - (total - outDur)) / outDur);
                float easeIn = p * p;
                alpha = 1f - easeIn;
                animOffsetX = -sideDir * slideOffsetX * 0.25f * easeIn;
                scale = Mathf.Lerp(1f, 0.92f, easeIn);
            }

            if (iconImage != null && iconImage.gameObject.activeSelf)
            {
                float iconPop = Mathf.Clamp01(t / 0.22f);
                float iconScale = 1f + Mathf.Sin(iconPop * Mathf.PI) * 0.16f;
                iconImage.rectTransform.localScale = Vector3.one * iconScale;
            }

            if (canvasGroup != null) canvasGroup.alpha = alpha;
            if (animatedRect != null && basePosCaptured)
            {
                animatedRect.anchoredPosition = new Vector2(baseAnchoredPos.x + teamShift + animOffsetX, baseAnchoredPos.y);
                animatedRect.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
