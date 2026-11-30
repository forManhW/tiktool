using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BanhCuoi100Tang.UI
{
    /// <summary>
    /// Màn kết thúc ván (Thắng +1 Win / Thua -1 Win, cho phép số Win âm):
    /// - Hiện sau khi animation thắng/thua kết thúc.
    /// - BẮT BUỘC có nút bấm "TIẾP TỤC" (hoặc phím Enter), tuyệt đối KHÔNG tự động chạy lại ván mới.
    /// - Khi đạt mục tiêu buổi live (SessionGoalReached), hiện màn tổng kết Top 5 Phá / Top 5 Giúp kèm nút Chơi tiếp / Reset Win.
    /// </summary>
    public class EndScreenView : MonoBehaviour
    {
        [Header("Round Result Panel")]
        public GameObject panelRoot;
        public Image bannerImage;
        public Sprite winBannerSprite;
        public Sprite loseBannerSprite;
        public TMP_Text titleText;
        public TMP_Text reasonText;
        public TMP_Text winDeltaText;
        public TMP_Text queueCarryNoticeText;
        public Button continueButton;

        [Header("Session Complete Summary")]
        public GameObject sessionSummaryRoot;
        public TMP_Text sessionTopPhaText;
        public TMP_Text sessionTopGiupText;
        public Button continueEndlessButton;
        public Button resetWinsButton;

        RankEntry[] latestTopPha;
        RankEntry[] latestTopGiup;
        bool isWaitingContinue;
        bool isSessionSummaryMode;

        void Awake()
        {
            if (continueButton != null)
                continueButton.onClick.AddListener(OnContinueClicked);
            if (continueEndlessButton != null)
                continueEndlessButton.onClick.AddListener(OnContinueEndlessClicked);
            if (resetWinsButton != null)
                resetWinsButton.onClick.AddListener(OnResetWinsClicked);

            HideAll();
        }

        void OnEnable()
        {
            GameEvents.RoundEnded += OnRoundEnded;
            GameEvents.RoundStarted += OnRoundStarted;
            GameEvents.LeaderboardChanged += OnLeaderboardChanged;
        }

        void OnDisable()
        {
            GameEvents.RoundEnded -= OnRoundEnded;
            GameEvents.RoundStarted -= OnRoundStarted;
            GameEvents.LeaderboardChanged -= OnLeaderboardChanged;
        }

        void Update()
        {
            if (!isWaitingContinue || isSessionSummaryMode) return;
            var kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                OnContinueClicked();
            }
        }

        void OnLeaderboardChanged(RankEntry[] topPha, RankEntry[] topGiup)
        {
            latestTopPha = topPha;
            latestTopGiup = topGiup;
            if (isSessionSummaryMode) RefreshSessionTopLists();
        }

        void OnRoundEnded(RoundEndInfo info)
        {
            isWaitingContinue = true;
            isSessionSummaryMode = info.SessionGoalReached;

            if (panelRoot != null) panelRoot.SetActive(true);

            if (bannerImage != null)
            {
                Sprite sp = info.Won ? winBannerSprite : loseBannerSprite;
                bannerImage.sprite = sp != null ? sp : UIStyleHelper.GetRoundedRectSprite(20, 64);
                bannerImage.color = sp != null ? Color.white : (info.Won ? UIStyleHelper.HelpDark : UIStyleHelper.SabotageDark);
            }

            if (titleText != null)
            {
                if (info.SessionGoalReached)
                    titleText.text = "HOÀN THÀNH MỤC TIÊU BUỔI LIVE!";
                else
                    titleText.text = info.Won ? "THẮNG VÁN! +1 WIN" : "THUA VÁN! -1 WIN";
                titleText.color = info.Won ? UIStyleHelper.GoldAccent : UIStyleHelper.SabotageRed;
            }

            if (reasonText != null)
            {
                reasonText.text = FormatReason(info.Reason);
            }

            if (winDeltaText != null)
            {
                winDeltaText.text = UIStyleHelper.FormatWinText(info.Wins, info.TargetWins);
                winDeltaText.color = info.Wins < 0 ? UIStyleHelper.SabotageRed : UIStyleHelper.CandyVanilla;
            }

            if (queueCarryNoticeText != null)
            {
                int remain = info.RemainingQueueCount > 0
                    ? info.RemainingQueueCount
                    : (RoundManager.I != null ? RoundManager.I.QueueLength : 0);
                queueCarryNoticeText.text = remain > 0
                    ? $"Còn {remain} hiệu ứng trong hàng đợi sẽ chạy tiếp ở ván sau!"
                    : "Bấm Tiếp tục để bắt đầu ván mới.";
            }

            if (continueButton != null)
                continueButton.gameObject.SetActive(!isSessionSummaryMode);

            if (sessionSummaryRoot != null)
                sessionSummaryRoot.SetActive(isSessionSummaryMode);

            if (isSessionSummaryMode) RefreshSessionTopLists();
        }

        void OnRoundStarted()
        {
            HideAll();
        }

        void HideAll()
        {
            isWaitingContinue = false;
            isSessionSummaryMode = false;
            if (panelRoot != null) panelRoot.SetActive(false);
            if (sessionSummaryRoot != null) sessionSummaryRoot.SetActive(false);
        }

        void OnContinueClicked()
        {
            if (!isWaitingContinue) return;
            RoundManager.I?.ContinueNextRound();
        }

        void OnContinueEndlessClicked()
        {
            if (RoundManager.I != null)
            {
                RoundManager.I.ContinueEndless();
                RoundManager.I.ContinueNextRound();
            }
        }

        void OnResetWinsClicked()
        {
            if (RoundManager.I != null)
            {
                RoundManager.I.ResetWins();
                RoundManager.I.ContinueNextRound();
            }
        }

        void RefreshSessionTopLists()
        {
            if (sessionTopPhaText != null)
                sessionTopPhaText.text = BuildTop5Text("TOP 5 PHÁ", latestTopPha);
            if (sessionTopGiupText != null)
                sessionTopGiupText.text = BuildTop5Text("TOP 5 GIÚP", latestTopGiup);
        }

        static string BuildTop5Text(string header, RankEntry[] entries)
        {
            var sb = new StringBuilder();
            sb.AppendLine(header);
            if (entries == null || entries.Length == 0)
            {
                sb.Append("Chưa có dữ liệu");
                return sb.ToString();
            }
            int limit = Mathf.Min(5, entries.Length);
            for (int i = 0; i < limit; i++)
            {
                sb.Append('#').Append(i + 1).Append(' ')
                  .Append(UIStyleHelper.TruncateName(entries[i].Nickname, 14))
                  .Append(" — ").Append(entries[i].Points);
                if (i < limit - 1) sb.AppendLine();
            }
            return sb.ToString();
        }

        static string FormatReason(RoundEndReason reason)
        {
            switch (reason)
            {
                case RoundEndReason.GoalReached: return "Đạt đủ tầng bánh cưới! Cô dâu chú rể cắt bánh ăn mừng!";
                case RoundEndReason.BaseDestroyed: return "Đế đặt bánh đã vỡ tan! Ông Trưởng Thôn tung dép!";
                case RoundEndReason.OutOfLives: return "Hết 3 mạng kem! Bà Tám cười hả hê!";
                default: return string.Empty;
            }
        }
    }
}
