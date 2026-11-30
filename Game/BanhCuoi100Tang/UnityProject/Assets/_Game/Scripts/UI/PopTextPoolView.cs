using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhCuoi100Tang.UI
{
    /// <summary>
    /// Pool 10 hiệu ứng chữ tượng thanh 2D bật nảy (squash & stretch) khi va chạm/cắt bánh/vỡ đế.
    /// Ưu tiên sprite 2D từ Assets/_Game/UI/Popups/pop_*.png, fallback chữ TMP font Baloo 2.
    /// </summary>
    public class PopTextPoolView : MonoBehaviour
    {
        public const int PoolSize = 10;

        [Serializable]
        public class PopSlot
        {
            public RectTransform root;
            public CanvasGroup group;
            public Image stickerImage;
            public TMP_Text fallbackLabel;

            [NonSerialized] public bool active;
            [NonSerialized] public float age;
            [NonSerialized] public float duration;
            [NonSerialized] public Vector2 basePos;
        }

        public RectTransform canvasRect;
        public PopSlot[] slots;
        public SpriteLookupEntry[] popupSprites;

        public float defaultDuration = 0.95f;
        public float riseDistance = 90f;

        void Awake()
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && slots[i].root != null)
                    slots[i].root.gameObject.SetActive(false);
            }
        }

        void OnEnable()
        {
            GameEvents.PopupRequested += OnPopupRequested;
            GameEvents.RoundStarted += ClearAll;
        }

        void OnDisable()
        {
            GameEvents.PopupRequested -= OnPopupRequested;
            GameEvents.RoundStarted -= ClearAll;
        }

        void ClearAll()
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                slots[i].active = false;
                if (slots[i].root != null) slots[i].root.gameObject.SetActive(false);
            }
        }

        void OnPopupRequested(string popupId, string fallbackText, Vector3 worldPos)
        {
            if (slots == null || slots.Length == 0) return;
            PopSlot slot = AcquireSlot();
            if (slot == null || slot.root == null) return;

            slot.active = true;
            slot.age = 0f;
            slot.duration = defaultDuration;
            slot.basePos = WorldToCanvasPos(worldPos);
            slot.root.gameObject.SetActive(true);
            slot.root.anchoredPosition = slot.basePos;
            slot.root.localScale = Vector3.zero;
            if (slot.group != null) slot.group.alpha = 1f;

            Sprite sp = SpriteLookupUtil.Find(popupSprites, popupId);
            if (sp != null && slot.stickerImage != null)
            {
                slot.stickerImage.sprite = sp;
                slot.stickerImage.enabled = true;
                if (slot.fallbackLabel != null) slot.fallbackLabel.enabled = false;
            }
            else
            {
                if (slot.stickerImage != null) slot.stickerImage.enabled = false;
                if (slot.fallbackLabel != null)
                {
                    slot.fallbackLabel.enabled = true;
                    slot.fallbackLabel.text = string.IsNullOrWhiteSpace(fallbackText) ? popupId.ToUpperInvariant() : fallbackText;
                }
            }
        }

        PopSlot AcquireSlot()
        {
            PopSlot oldest = slots[0];
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].active) return slots[i];
                if (slots[i].age > oldest.age) oldest = slots[i];
            }
            return oldest;
        }

        Vector2 WorldToCanvasPos(Vector3 worldPos)
        {
            Camera cam = Camera.main;
            if (cam == null || canvasRect == null)
                return new Vector2(UnityEngine.Random.Range(-110f, 110f), UnityEngine.Random.Range(-40f, 140f));

            Vector3 screen = cam.WorldToScreenPoint(worldPos);
            if (screen.z <= 0f)
                return new Vector2(0f, 80f);

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, cam, out Vector2 local))
            {
                local.x = Mathf.Clamp(local.x, -360f, 360f);
                local.y = Mathf.Clamp(local.y, -260f, 320f);
                return local;
            }
            return Vector2.zero;
        }

        void Update()
        {
            if (slots == null) return;
            float dt = Time.unscaledDeltaTime;

            for (int i = 0; i < slots.Length; i++)
            {
                PopSlot s = slots[i];
                if (s == null || !s.active) continue;

                s.age += dt;
                if (s.age >= s.duration)
                {
                    s.active = false;
                    if (s.root != null) s.root.gameObject.SetActive(false);
                    continue;
                }

                float t = s.age / s.duration;
                // Squash & stretch pop-in trong 20% đầu, sau đó nổi lên và mờ dần
                float scaleX;
                float scaleY;
                if (t < 0.18f)
                {
                    float p = t / 0.18f;
                    scaleX = Mathf.Lerp(0.3f, 1.18f, p);
                    scaleY = Mathf.Lerp(1.35f, 0.88f, p);
                }
                else if (t < 0.34f)
                {
                    float p = (t - 0.18f) / 0.16f;
                    scaleX = Mathf.Lerp(1.18f, 1f, p);
                    scaleY = Mathf.Lerp(0.88f, 1f, p);
                }
                else
                {
                    scaleX = 1f;
                    scaleY = 1f;
                }

                if (s.root != null)
                {
                    s.root.localScale = new Vector3(scaleX, scaleY, 1f);
                    s.root.anchoredPosition = s.basePos + new Vector2(0f, riseDistance * t);
                }

                if (s.group != null)
                {
                    s.group.alpha = t > 0.65f ? Mathf.Clamp01(1f - (t - 0.65f) / 0.35f) : 1f;
                }
            }
        }
    }
}
