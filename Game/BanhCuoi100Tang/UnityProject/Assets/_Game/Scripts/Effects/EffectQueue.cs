using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Hàng đợi hiệu ứng VÔ TẬN (không giới hạn số lượng, không cắt bỏ):
    /// - Mỗi `GameSettings.Current.queueIntervalSec` (mặc định 1.0s) lấy 1 lệnh khi phase == Playing.
    /// - Cho phép hiệu ứng chồng lên nhau (không chờ hiệu ứng trước kết thúc).
    /// - KHÔNG có miễn nhiễm sau cú phá lớn.
    /// - GIỮ NGUYÊN toàn bộ lệnh chưa chạy qua các ván (chỉ reset hiệu ứng đang chạy trên sân khi sang ván mới).
    /// </summary>
    public class EffectQueue : MonoBehaviour
    {
        public static EffectQueue I { get; private set; }

        struct QueuedEntry
        {
            public IEffect Effect;
            public EffectRequest Request;
        }

        readonly Queue<QueuedEntry> queue = new Queue<QueuedEntry>(64);

        float popCooldown;
        float fanVisualTimer;
        bool roundHooksBound;

        public int Count => queue.Count;
        public bool IsFanActive => fanVisualTimer > 0f;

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

            if (GetComponent<EffectVisuals>() == null)
            {
                gameObject.AddComponent<EffectVisuals>();
            }
        }

        void OnEnable()
        {
            GameEvents.RoundEnded += OnRoundEnded;
            BindRoundHooks();
        }

        void Start()
        {
            BindRoundHooks();
            BroadcastQueue();
        }

        void OnDisable()
        {
            GameEvents.RoundEnded -= OnRoundEnded;
            UnbindRoundHooks();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void BindRoundHooks()
        {
            if (roundHooksBound || RoundManager.I == null) return;
            RoundManager.I.OnResetFieldRequested += OnResetFieldOnly;
            RoundManager.I.OnClearQueueRequested += Clear;
            roundHooksBound = true;
        }

        void UnbindRoundHooks()
        {
            if (!roundHooksBound) return;
            if (RoundManager.I != null)
            {
                RoundManager.I.OnResetFieldRequested -= OnResetFieldOnly;
                RoundManager.I.OnClearQueueRequested -= Clear;
            }
            roundHooksBound = false;
        }

        /// <summary>
        /// Chỉ dọn hiệu ứng đang chạy trên sân khi sang ván mới.
        /// TUYỆT ĐỐI giữ nguyên các lệnh chưa chạy trong hàng đợi!
        /// </summary>
        void OnResetFieldOnly()
        {
            fanVisualTimer = 0f;
            EffectVisuals.I?.ResetFieldVisuals();
            popCooldown = Mathf.Min(popCooldown, 0.35f);
            BroadcastQueue();
        }

        void OnRoundEnded(RoundEndInfo info)
        {
            if (TtsClient.I == null) return;
            if (info.Won)
            {
                TtsClient.I.SpeakEvent("win");
            }
            else if (info.Reason == RoundEndReason.BaseDestroyed)
            {
                TtsClient.I.SpeakEvent("base_broken");
            }
            else if (info.Wins < 0)
            {
                TtsClient.I.SpeakEvent("negative_win");
            }
        }

        /// <summary>
        /// Xếp lệnh vào hàng đợi vô tận (không bao giờ từ chối hay cắt bỏ).
        /// </summary>
        public void Enqueue(IEffect effect, EffectRequest req)
        {
            if (effect == null) return;
            queue.Enqueue(new QueuedEntry
            {
                Effect = effect,
                Request = req
            });
            BroadcastQueue();
        }

        public void Clear()
        {
            if (queue.Count == 0) return;
            queue.Clear();
            BroadcastQueue();
        }

        public void NotifyFanVisual(float duration)
        {
            fanVisualTimer = Mathf.Max(fanVisualTimer, Mathf.Max(0.5f, duration));
            Vector3 topPos = TowerModel.I != null ? TowerModel.I.TopWorldPos : Vector3.up * 2f;
            EffectVisuals.I?.SetFanVisible(true, topPos);
        }

        void Update()
        {
            SyncVisualStates();

            if (GameState.CurrentPhase != Phase.Playing) return;

            if (popCooldown > 0f)
            {
                popCooldown = Mathf.Max(0f, popCooldown - Time.deltaTime);
            }

            if (popCooldown <= 0f && queue.Count > 0)
            {
                float interval = GameSettings.Current != null
                    ? Mathf.Clamp(GameSettings.Current.queueIntervalSec, 0.2f, 10f)
                    : 1.0f;
                popCooldown = interval;
                PopAndExecuteOne();
            }
        }

        void PopAndExecuteOne()
        {
            if (queue.Count == 0) return;
            var entry = queue.Dequeue();
            BroadcastQueue();

            var ctx = new EffectContext
            {
                Queue = this,
                Round = RoundManager.I,
                Tower = TowerModel.I,
                Wobble = TowerWobble.I,
                Stack = StackController.I,
                Camera = CameraFollow.I,
                Audio = AudioManager.I,
                Tts = TtsClient.I,
                Visuals = EffectVisuals.I,
                Request = entry.Request
            };

            try
            {
                entry.Effect.Play(ctx);
            }
            catch (Exception e)
            {
                Debug.LogError($"[EffectQueue] Lỗi chạy hiệu ứng {entry.Effect.Id}: {e}");
            }
        }

        void SyncVisualStates()
        {
            var visuals = EffectVisuals.I;
            if (visuals == null) return;

            Vector3 topPos = TowerModel.I != null ? TowerModel.I.TopWorldPos : Vector3.up * 2f;
            if (fanVisualTimer > 0f)
            {
                fanVisualTimer = Mathf.Max(0f, fanVisualTimer - Time.deltaTime);
                bool showFan = fanVisualTimer > 0f && GameState.CurrentPhase == Phase.Playing;
                visuals.SetFanVisible(showFan, topPos);
            }
        }

        public QueuePreviewItem[] BuildPreview(int maxCount = 8)
        {
            if (queue.Count == 0) return Array.Empty<QueuePreviewItem>();
            int n = Mathf.Min(maxCount, queue.Count);
            var arr = new QueuePreviewItem[n];
            int i = 0;
            foreach (var entry in queue)
            {
                if (i >= n) break;
                arr[i++] = new QueuePreviewItem
                {
                    EffectId = entry.Effect.Id,
                    Side = entry.Effect.Side,
                    UserName = entry.Request.ResolveDisplayUserName(entry.Effect.Side)
                };
            }
            return arr;
        }

        void BroadcastQueue()
        {
            var preview = BuildPreview(8);
            if (RoundManager.I != null)
            {
                RoundManager.I.NotifyQueueState(queue.Count, preview);
            }
            else
            {
                GameEvents.RaiseQueueChanged(queue.Count, preview);
            }
        }
    }
}
