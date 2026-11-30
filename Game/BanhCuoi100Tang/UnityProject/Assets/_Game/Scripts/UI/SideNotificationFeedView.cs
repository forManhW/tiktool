using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhCuoi100Tang.UI
{
    /// <summary>
    /// Cột thẻ thông báo 2 bên màn hình:
    /// - Bên TRÁI: hiệu ứng GIÚP (tông xanh/vàng, trượt vào từ mép trái).
    /// - Bên PHẢI: hiệu ứng PHÁ (tông đỏ/cam, trượt vào từ mép phải).
    /// Dùng pool cố định mỗi bên (tối đa 4 thẻ đồng thời) để xả hàng đợi 1s/lệnh chồng lên nhau vẫn giữ 60 FPS.
    /// </summary>
    public class SideNotificationFeedView : MonoBehaviour
    {
        public const int MaxCardsPerSide = 4;

        [Serializable]
        public class CardSlot
        {
            public RectTransform root;
            public CanvasGroup group;
            public Image background;
            public Image effectIcon;
            public GameObject avatarRoot;
            public RawImage avatarImage;
            public TMP_Text userNameText;
            public TMP_Text effectTitleText;
            public TMP_Text deltaText;

            [NonSerialized] public bool active;
            [NonSerialized] public float age;
            [NonSerialized] public float duration;
            [NonSerialized] public int stackOrder;
            [NonSerialized] public string pendingAvatarUrl;
        }

        [Header("Pooled Slots (4 Help Left, 4 Sabotage Right)")]
        public CardSlot[] helpSlots;
        public CardSlot[] sabotageSlots;

        [Header("Sprites & Icon Lookup")]
        public Sprite helpCardSprite;
        public Sprite sabotageCardSprite;
        public SpriteLookupEntry[] effectIcons;

        [Header("Layout & Motion")]
        public float cardSpacingY = 104f;
        public float slideOffsetX = 340f;
        public float cardLifetime = 3.2f;
        public float slideInTime = 0.16f;
        public float fadeOutTime = 0.35f;

        readonly List<CardSlot> activeHelp = new List<CardSlot>(MaxCardsPerSide);
        readonly List<CardSlot> activeSabotage = new List<CardSlot>(MaxCardsPerSide);

        void Awake()
        {
            HideAll(helpSlots);
            HideAll(sabotageSlots);
        }

        void OnEnable()
        {
            GameEvents.EffectStarted += OnEffectStarted;
            GameEvents.RoundStarted += OnRoundStarted;
        }

        void OnDisable()
        {
            GameEvents.EffectStarted -= OnEffectStarted;
            GameEvents.RoundStarted -= OnRoundStarted;
        }

        void OnRoundStarted()
        {
            // Giữ UI gọn gàng khi bắt đầu ván mới (hàng đợi chưa chạy vẫn tiếp tục bắn thẻ mới)
            ClearColumn(activeHelp);
            ClearColumn(activeSabotage);
        }

        void OnEffectStarted(EffectNotice notice)
        {
            bool isHelp = notice.Side == EffectSide.Help;
            CardSlot[] pool = isHelp ? helpSlots : sabotageSlots;
            List<CardSlot> list = isHelp ? activeHelp : activeSabotage;
            if (pool == null || pool.Length == 0) return;

            CardSlot slot = AcquireSlot(pool, list);
            if (slot == null) return;

            BindSlot(slot, notice, isHelp);
            list.Insert(0, slot);
            for (int i = 0; i < list.Count; i++) list[i].stackOrder = i;
        }

        CardSlot AcquireSlot(CardSlot[] pool, List<CardSlot> activeList)
        {
            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i] != null && !pool[i].active) return pool[i];
            }
            if (activeList.Count > 0)
            {
                CardSlot oldest = activeList[activeList.Count - 1];
                activeList.RemoveAt(activeList.Count - 1);
                return oldest;
            }
            return pool[0];
        }

        void BindSlot(CardSlot slot, EffectNotice notice, bool isHelp)
        {
            slot.active = true;
            slot.age = 0f;
            slot.duration = notice.Tier >= 6 ? cardLifetime + 1.1f : cardLifetime;
            slot.pendingAvatarUrl = notice.AvatarUrl;

            if (slot.root != null) slot.root.gameObject.SetActive(true);
            if (slot.group != null) slot.group.alpha = 1f;

            if (slot.background != null)
            {
                Sprite sp = isHelp ? helpCardSprite : sabotageCardSprite;
                if (sp != null)
                {
                    slot.background.sprite = sp;
                    slot.background.color = Color.white;
                }
                else
                {
                    slot.background.sprite = UIStyleHelper.GetRoundedRectSprite(16, 64);
                    slot.background.color = UIStyleHelper.GetSideDarkColor(notice.Side);
                }
            }

            if (slot.effectIcon != null)
            {
                Sprite icon = SpriteLookupUtil.Find(effectIcons, notice.EffectId);
                slot.effectIcon.sprite = icon;
                slot.effectIcon.enabled = icon != null;
            }

            if (slot.userNameText != null)
            {
                string fallback = isHelp ? "Dân Làng" : "Bà Tám";
                string displayUser = string.IsNullOrWhiteSpace(notice.UserName) ? fallback : UIStyleHelper.TruncateName(notice.UserName, 16);
                slot.userNameText.text = notice.Amount > 1 ? $"{displayUser} x{notice.Amount}" : displayUser;
            }

            if (slot.effectTitleText != null)
            {
                slot.effectTitleText.text = string.IsNullOrWhiteSpace(notice.DisplayName) ? notice.EffectId : notice.DisplayName;
            }

            if (slot.deltaText != null)
            {
                string badge = UIStyleHelper.FormatDeltaBadge(notice.FloorDelta, notice.BaseHpDelta);
                slot.deltaText.text = badge;
                slot.deltaText.gameObject.SetActive(!string.IsNullOrEmpty(badge));
                slot.deltaText.color = isHelp ? UIStyleHelper.GoldAccent : UIStyleHelper.CandyVanilla;
            }

            if (slot.avatarRoot != null)
            {
                slot.avatarRoot.SetActive(false);
                if (!string.IsNullOrEmpty(notice.AvatarUrl) && slot.avatarImage != null)
                {
                    string expectedUrl = notice.AvatarUrl;
                    AvatarCache.Get(expectedUrl, tex =>
                    {
                        if (this == null || !slot.active || slot.pendingAvatarUrl != expectedUrl) return;
                        if (tex != null && slot.avatarImage != null && slot.avatarRoot != null)
                        {
                            slot.avatarImage.texture = tex;
                            slot.avatarRoot.SetActive(true);
                        }
                    });
                }
            }

            if (slot.root != null)
            {
                float startX = isHelp ? -slideOffsetX : slideOffsetX;
                slot.root.anchoredPosition = new Vector2(startX, 0f);
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateColumn(activeHelp, true, dt);
            UpdateColumn(activeSabotage, false, dt);
        }

        void UpdateColumn(List<CardSlot> list, bool isHelp, float dt)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                CardSlot slot = list[i];
                slot.age += dt;
                if (slot.age >= slot.duration)
                {
                    DeactivateSlot(slot);
                    list.RemoveAt(i);
                    continue;
                }

                float tSlide = Mathf.Clamp01(slot.age / slideInTime);
                float easeOut = 1f - Mathf.Pow(1f - tSlide, 3f);
                float restX = 0f;
                float startX = isHelp ? -slideOffsetX : slideOffsetX;
                float x = Mathf.Lerp(startX, restX, easeOut);

                float targetY = -slot.stackOrder * cardSpacingY;
                if (slot.root != null)
                {
                    Vector2 pos = slot.root.anchoredPosition;
                    pos.x = x;
                    pos.y = Mathf.Lerp(pos.y, targetY, 1f - Mathf.Exp(-14f * dt));
                    slot.root.anchoredPosition = pos;
                }

                if (slot.group != null)
                {
                    float remaining = slot.duration - slot.age;
                    slot.group.alpha = remaining < fadeOutTime ? Mathf.Clamp01(remaining / fadeOutTime) : 1f;
                }
            }

            for (int i = 0; i < list.Count; i++) list[i].stackOrder = i;
        }

        static void ClearColumn(List<CardSlot> list)
        {
            for (int i = 0; i < list.Count; i++) DeactivateSlot(list[i]);
            list.Clear();
        }

        static void DeactivateSlot(CardSlot slot)
        {
            if (slot == null) return;
            slot.active = false;
            slot.pendingAvatarUrl = null;
            if (slot.root != null) slot.root.gameObject.SetActive(false);
        }

        static void HideAll(CardSlot[] pool)
        {
            if (pool == null) return;
            for (int i = 0; i < pool.Length; i++) DeactivateSlot(pool[i]);
        }
    }
}
