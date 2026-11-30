using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhCuoi100Tang.UI
{
    /// <summary>
    /// Thanh mép dưới (~12% chiều cao khung 1080x1080):
    /// - Thanh hàng đợi var vô tận: đếm tổng lệnh đang chờ (vd. 128) + tối đa 8 icon kế tiếp (viền xanh Giúp / đỏ Phá).
    /// - Dải Top Phá / Top Giúp gọn dưới cùng (luân phiên Top 1-3).
    /// - Chấm trạng thái kết nối TikTool nhỏ ở góc dưới phải.
    /// </summary>
    public class QueueAndLeaderboardView : MonoBehaviour
    {
        [Serializable]
        public class QueueSlot
        {
            public GameObject root;
            public Image border;
            public Image icon;
        }

        [Header("Infinite Queue Bar")]
        public TMP_Text queueCountText;
        public QueueSlot[] previewSlots;
        public SpriteLookupEntry[] effectIcons;

        [Header("Compact Leaderboard")]
        public Image leaderboardBg;
        public TMP_Text topPhaText;
        public TMP_Text topGiupText;

        [Header("Connection Status Dot")]
        public Image connStatusBg;
        public Image statusDot;
        public TMP_Text statusLabel;

        RankEntry[] cachedTopPha;
        RankEntry[] cachedTopGiup;
        float rankCycleTimer;
        int rankDisplayIndex;
        int currentQueueCount;

        void Awake()
        {
            if (leaderboardBg != null && leaderboardBg.sprite == null)
            {
                leaderboardBg.sprite = UIStyleHelper.GetRoundedRectSprite(12, 48);
                leaderboardBg.type = Image.Type.Sliced;
            }
            if (connStatusBg != null && connStatusBg.sprite == null)
            {
                connStatusBg.sprite = UIStyleHelper.GetRoundedRectSprite(14, 48);
                connStatusBg.type = Image.Type.Sliced;
            }
            if (statusDot != null && statusDot.sprite == null)
            {
                statusDot.sprite = UIStyleHelper.GetCircleSprite();
            }
            if (previewSlots != null)
            {
                var outer = UIStyleHelper.GetRoundedRectSprite(10, 48);
                for (int i = 0; i < previewSlots.Length; i++)
                {
                    var slot = previewSlots[i];
                    if (slot == null || slot.root == null) continue;
                    if (slot.border != null)
                    {
                        slot.border.sprite = outer;
                        slot.border.type = Image.Type.Sliced;
                    }
                    var inner = slot.root.transform.Find("Inner");
                    if (inner != null && inner.TryGetComponent<Image>(out var innerImg))
                    {
                        innerImg.sprite = UIStyleHelper.GetRoundedRectSprite(8, 48);
                        innerImg.type = Image.Type.Sliced;
                    }
                }
            }
        }

        void OnEnable()
        {
            GameEvents.QueueChanged += OnQueueChanged;
            GameEvents.LeaderboardChanged += OnLeaderboardChanged;
            GameEvents.ConnectionStatusChanged += OnConnectionStatusChanged;
        }

        void OnDisable()
        {
            GameEvents.QueueChanged -= OnQueueChanged;
            GameEvents.LeaderboardChanged -= OnLeaderboardChanged;
            GameEvents.ConnectionStatusChanged -= OnConnectionStatusChanged;
        }

        void Start()
        {
            OnQueueChanged(RoundManager.I != null ? RoundManager.I.QueueLength : 0, null);
            OnConnectionStatusChanged(GameState.ConnectionStatus);
            RefreshLeaderboardText();
        }

        void Update()
        {
            rankCycleTimer += Time.unscaledDeltaTime;
            if (rankCycleTimer >= 4f)
            {
                rankCycleTimer = 0f;
                rankDisplayIndex = (rankDisplayIndex + 1) % 3;
                RefreshLeaderboardText();
            }

            if (currentQueueCount >= 20 && queueCountText != null)
            {
                float s = 1f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 0.06f;
                queueCountText.rectTransform.localScale = new Vector3(s, s, 1f);
            }
            else if (queueCountText != null)
            {
                queueCountText.rectTransform.localScale = Vector3.one;
            }
        }

        void OnQueueChanged(int totalCount, QueuePreviewItem[] nextItems)
        {
            currentQueueCount = Mathf.Max(0, totalCount);

            if (queueCountText != null)
            {
                queueCountText.text = currentQueueCount > 0
                    ? $"Hàng đợi: {currentQueueCount}"
                    : "Hàng đợi: 0";
                queueCountText.color = UIStyleHelper.GetQueueHeatColor(currentQueueCount);
            }

            if (previewSlots == null) return;
            int count = nextItems != null ? nextItems.Length : 0;
            for (int i = 0; i < previewSlots.Length; i++)
            {
                var slot = previewSlots[i];
                if (slot == null || slot.root == null) continue;
                bool show = i < count;
                slot.root.SetActive(show);
                if (!show) continue;

                QueuePreviewItem item = nextItems[i];
                if (slot.border != null)
                    slot.border.color = UIStyleHelper.GetSideColor(item.Side);

                if (slot.icon != null)
                {
                    Sprite sp = SpriteLookupUtil.Find(effectIcons, item.EffectId);
                    slot.icon.sprite = sp;
                    slot.icon.enabled = sp != null;
                }
            }
        }

        void OnLeaderboardChanged(RankEntry[] topPha, RankEntry[] topGiup)
        {
            cachedTopPha = topPha;
            cachedTopGiup = topGiup;
            RefreshLeaderboardText();
        }

        void RefreshLeaderboardText()
        {
            if (topPhaText != null)
            {
                topPhaText.text = FormatRankLine("Top Phá", cachedTopPha, rankDisplayIndex);
            }
            if (topGiupText != null)
            {
                topGiupText.text = FormatRankLine("Top Giúp", cachedTopGiup, rankDisplayIndex);
            }
        }

        static string FormatRankLine(string prefix, RankEntry[] entries, int idx)
        {
            if (entries == null || entries.Length == 0) return $"{prefix}: Chưa có";
            int safeIdx = idx % entries.Length;
            RankEntry e = entries[safeIdx];
            string nick = UIStyleHelper.TruncateName(e.Nickname, 14);
            return $"{prefix} #{safeIdx + 1}: {nick} ({e.Points})";
        }

        void OnConnectionStatusChanged(string status)
        {
            if (statusDot != null)
                statusDot.color = UIStyleHelper.GetConnectionStatusColor(status);

            if (statusLabel != null)
            {
                statusLabel.text = string.IsNullOrEmpty(status) ? "demo" : status;
            }
        }
    }
}
