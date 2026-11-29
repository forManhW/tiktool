using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DaiChienXanhDo.UI
{
    /// <summary>
    /// UI-4.5: Banner chiến thắng đặt giữa màn hình (chỉ hiện ở Live tự động).
    /// Dùng dải băng 3D banner_win_blue.png / banner_win_red.png kèm "MVP: &lt;tên&gt;" và Avatar MVP viền vàng.
    /// </summary>
    public class WinBannerView : MonoBehaviour
    {
        static readonly Color BlueBgColor = new Color32(0x0A, 0x1E, 0x42, 0xF0);
        static readonly Color RedBgColor = new Color32(0x42, 0x0B, 0x10, 0xF0);
        static readonly Color MvpGoldColor = new Color32(0xFF, 0xE0, 0x66, 0xFF);

        [Header("Banner References")]
        public GameObject bannerRoot;
        public RectTransform animatedRect;
        public CanvasGroup canvasGroup;
        public Image backgroundImage;
        public Image borderImage;
        public Image accentRibbonImage;
        public TMP_Text titleText;
        public GameObject mvpContainer;
        public TMP_Text mvpText;

        [Header("Art Sprites (banner_win_blue / banner_win_red)")]
        public Sprite blueWinSprite;
        public Sprite redWinSprite;

        [Header("Animation")]
        public float scaleInDuration = 0.42f;
        public float fadeOutDuration = 0.35f;

        bool isShowing;
        float elapsed;
        float duration;

        // Avatar MVP viền vàng nhô lên trên đỉnh băng rôn
        RawImage mvpPic;
        GameObject mvpAvatarRoot;
        int mvpToken;

        void Awake()
        {
            HideImmediate();
        }

        void OnEnable()
        {
            GameEvents.RoundWon += OnRoundWon;
            GameEvents.RoundReset += OnRoundReset;
        }

        void OnDisable()
        {
            GameEvents.RoundWon -= OnRoundWon;
            GameEvents.RoundReset -= OnRoundReset;
            HideImmediate();
        }

        void OnRoundWon(Team winner, Viewer mvp)
        {
            Color teamColor = winner.TeamColor();

            if (titleText != null)
            {
                titleText.text = $"PHE {winner.DisplayName()} THẮNG!";
                titleText.color = Color.white;
            }

            bool hasMvp = mvp != null && !string.IsNullOrEmpty(mvp.Nickname);
            if (mvpText != null)
            {
                mvpText.text = hasMvp ? $"MVP: {mvp.Nickname}" : string.Empty;
                mvpText.color = MvpGoldColor;
                if (mvpContainer == null)
                    mvpText.gameObject.SetActive(hasMvp);
            }
            if (mvpContainer != null)
            {
                mvpContainer.SetActive(hasMvp);
            }

            Sprite artSprite = winner == Team.Blue ? blueWinSprite : redWinSprite;
            if (artSprite != null && backgroundImage != null)
            {
                backgroundImage.sprite = artSprite;
                backgroundImage.type = Image.Type.Simple;
                backgroundImage.preserveAspect = true;
                backgroundImage.color = Color.white;
                if (borderImage != null) borderImage.gameObject.SetActive(false);
                if (accentRibbonImage != null) accentRibbonImage.gameObject.SetActive(false);
            }
            else
            {
                if (borderImage != null) { borderImage.gameObject.SetActive(true); borderImage.color = teamColor; }
                if (accentRibbonImage != null) { accentRibbonImage.gameObject.SetActive(true); accentRibbonImage.color = teamColor; }
                if (backgroundImage != null) backgroundImage.color = winner == Team.Blue ? BlueBgColor : RedBgColor;
            }

            duration = GameSettings.Current != null && GameSettings.Current.celebrateSeconds > 0f
                ? GameSettings.Current.celebrateSeconds
                : 7f;
            elapsed = 0f;
            isShowing = true;

            if (bannerRoot != null && bannerRoot != gameObject)
            {
                bannerRoot.SetActive(true);
            }

            ShowMvpAvatar(hasMvp ? mvp.AvatarUrl : null, artSprite != null);
            ApplyAnimation(0f);
        }

        void ShowMvpAvatar(string url, bool usingArtBanner)
        {
            int token = ++mvpToken;
            if (mvpAvatarRoot != null) mvpAvatarRoot.SetActive(false);
            if (string.IsNullOrEmpty(url)) return;
            AvatarCache.Get(url, tex =>
            {
                if (tex == null || token != mvpToken || !isShowing) return;
                if (mvpAvatarRoot == null)
                {
                    Transform parent = animatedRect != null ? animatedRect : transform;
                    mvpPic = AvatarCache.BuildWidget(parent, "MvpAvatar", 112f, MvpGoldColor, out mvpAvatarRoot);
                    var rt = (RectTransform)mvpAvatarRoot.transform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.pivot = new Vector2(0.5f, 0f);
                    rt.anchoredPosition = new Vector2(0f, usingArtBanner ? -12f : -18f);
                }
                mvpPic.texture = tex;
                mvpAvatarRoot.transform.SetAsLastSibling();
                mvpAvatarRoot.SetActive(true);
            });
        }

        void OnRoundReset()
        {
            HideImmediate();
        }

        public void HideImmediate()
        {
            isShowing = false;
            elapsed = 0f;
            mvpToken++;
            if (mvpAvatarRoot != null) mvpAvatarRoot.SetActive(false);
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            if (animatedRect != null) animatedRect.localScale = Vector3.one;
            if (bannerRoot != null && bannerRoot != gameObject)
            {
                bannerRoot.SetActive(false);
            }
        }

        void Update()
        {
            if (!isShowing) return;

            elapsed += Time.deltaTime;
            if (elapsed >= duration)
            {
                HideImmediate();
                return;
            }

            ApplyAnimation(elapsed);
        }

        void ApplyAnimation(float t)
        {
            float inDur = Mathf.Clamp(scaleInDuration, 0.1f, duration * 0.4f);
            float outDur = Mathf.Clamp(fadeOutDuration, 0.05f, duration * 0.4f);

            float alpha = 1f;
            float scale = 1f;

            if (t < inDur)
            {
                float p = Mathf.Clamp01(t / inDur);
                const float c1 = 1.70158f;
                const float c3 = c1 + 1f;
                float pm1 = p - 1f;
                float easeBack = 1f + c3 * pm1 * pm1 * pm1 + c1 * pm1 * pm1;
                scale = Mathf.LerpUnclamped(0.55f, 1f, easeBack);
                alpha = Mathf.Clamp01(p * 2f);
            }
            else if (t > duration - outDur)
            {
                float p = Mathf.Clamp01((t - (duration - outDur)) / outDur);
                alpha = 1f - p * p;
                scale = Mathf.Lerp(1f, 0.94f, p);
            }
            else
            {
                scale = 1f + 0.02f * Mathf.Sin((t - inDur) * 4f);
            }

            if (canvasGroup != null) canvasGroup.alpha = alpha;
            if (animatedRect != null) animatedRect.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
