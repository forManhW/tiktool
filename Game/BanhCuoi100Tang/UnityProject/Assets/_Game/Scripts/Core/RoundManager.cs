using System;
using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Quản lý vòng đời ván chơi: số Win (hỗ trợ số âm), tầng hiện tại / mục tiêu, HP Đế Đặt Bánh,
    /// mạng kem, trạng thái animation kết thúc -> WaitingContinue (KHÔNG tự khởi động lại), và giữ nguyên hàng đợi sang ván sau.
    /// </summary>
    public class RoundManager : MonoBehaviour
    {
        public static RoundManager I { get; private set; }

        [Header("Animation Wait Before Continue Button")]
        public float winAnimDuration = 1.25f;
        public float loseAnimDuration = 1.25f;

        public int Wins { get; private set; }
        public int TargetWins { get; private set; }
        public int Floor { get; private set; }
        public int GoalFloors { get; private set; }
        public float BaseHp { get; private set; }
        public float BaseMaxHp { get; private set; }
        public int Lives { get; private set; }
        public int MaxLives { get; private set; }
        public int QueueLength { get; private set; }
        public QueuePreviewItem[] QueuePreview { get; private set; } = Array.Empty<QueuePreviewItem>();
        public bool IsWaitingContinue => GameState.CurrentPhase == Phase.WaitingContinue || GameState.CurrentPhase == Phase.SessionComplete;
        public RoundEndInfo? LastRoundResult { get; private set; }

        // Hooks cho StackController / TowerModel / EffectQueue / Effects
        public Action OnResetFieldRequested;
        public Action OnClearQueueRequested;
        public Action OnDropRequested;
        public Action<int> AddTowerFloorsHandler;
        public Action<int> RemoveTowerFloorsHandler;

        float animTimer;
        RoundEndInfo pendingEndInfo;
        Phase phaseBeforePause = Phase.Playing;
        bool initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            I = null;
        }

        void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }
            I = this;
            InitializeState();
        }

        void OnEnable()
        {
            GameSettings.Changed += OnSettingsChanged;
        }

        void OnDisable()
        {
            GameSettings.Changed -= OnSettingsChanged;
        }

        void Start()
        {
            if (!initialized) InitializeState();
            BroadcastFullSnapshot();
            GameEvents.RaiseRoundStarted();
        }

        void Update()
        {
            if (SessionStore.Tick())
            {
                Wins = SessionStore.Data.wins;
                GameEvents.RaiseWinsChanged(Wins, TargetWins);
                BroadcastLeaderboard();
            }

            if (GameState.CurrentPhase == Phase.WinAnim || GameState.CurrentPhase == Phase.LoseAnim)
            {
                animTimer -= Time.unscaledDeltaTime;
                if (animTimer <= 0f)
                {
                    EnterWaitingContinue();
                }
            }
        }

        void OnApplicationQuit()
        {
            SessionStore.Save();
        }

        void InitializeState()
        {
            initialized = true;
            SessionStore.Load();
            var s = GameSettings.Current;
            Wins = SessionStore.Data.wins;
            TargetWins = s.targetWins;
            GoalFloors = Mathf.Max(5, s.goalFloors);
            BaseMaxHp = Mathf.Max(10f, s.baseMaxHp);
            BaseHp = BaseMaxHp;
            MaxLives = Mathf.Clamp(s.livesPerRound, 1, 5);
            Lives = MaxLives;
            Floor = 0;
            LastRoundResult = null;
            GameState.SetPhase(Phase.Playing);
        }

        void OnSettingsChanged()
        {
            var s = GameSettings.Current;
            GoalFloors = Mathf.Max(5, s.goalFloors);
            TargetWins = s.targetWins;
            BaseMaxHp = Mathf.Max(10f, s.baseMaxHp);
            if (BaseHp > BaseMaxHp) BaseHp = BaseMaxHp;
            MaxLives = Mathf.Clamp(s.livesPerRound, 1, 5);
            if (Lives > MaxLives) Lives = MaxLives;

            GameEvents.RaiseWinsChanged(Wins, TargetWins);
            GameEvents.RaiseFloorChanged(Floor, GoalFloors);
            GameEvents.RaiseBaseHpChanged(BaseHp, BaseMaxHp);
            GameEvents.RaiseLivesChanged(Lives, MaxLives);
        }

        public void BroadcastFullSnapshot()
        {
            GameEvents.RaiseWinsChanged(Wins, TargetWins);
            GameEvents.RaiseFloorChanged(Floor, GoalFloors);
            GameEvents.RaiseBaseHpChanged(BaseHp, BaseMaxHp);
            GameEvents.RaiseLivesChanged(Lives, MaxLives);
            GameEvents.RaiseQueueChanged(QueueLength, QueuePreview);
            BroadcastLeaderboard();
        }

        public void BroadcastLeaderboard()
        {
            GameEvents.RaiseLeaderboardChanged(GetTopPha(10), GetTopGiup(10));
        }

        public RankEntry[] GetTopPha(int count = 10) => SessionStore.GetTop(EffectSide.Sabotage, count);
        public RankEntry[] GetTopGiup(int count = 10) => SessionStore.GetTop(EffectSide.Help, count);

        public void NotifyQueueState(int totalCount, QueuePreviewItem[] preview)
        {
            QueueLength = Mathf.Max(0, totalCount);
            QueuePreview = preview ?? Array.Empty<QueuePreviewItem>();
            GameEvents.RaiseQueueChanged(QueueLength, QueuePreview);
        }

        public void RequestDrop()
        {
            if (GameState.CurrentPhase != Phase.Playing) return;
            OnDropRequested?.Invoke();
        }

        public void OnFloorPlaced()
        {
            if (GameState.CurrentPhase != Phase.Playing) return;
            Floor = Mathf.Min(GoalFloors, Floor + 1);
            GameEvents.RaiseFloorChanged(Floor, GoalFloors);

            if (Floor >= GoalFloors)
            {
                BeginRoundEnd(true, RoundEndReason.GoalReached);
            }
        }

        public void OnMissedDrop()
        {
            if (GameState.CurrentPhase != Phase.Playing) return;
            Lives = Mathf.Max(0, Lives - 1);
            GameEvents.RaiseLivesChanged(Lives, MaxLives);
            AudioManager.I?.PlaySfx("sfx_ui_error");

            if (Lives <= 0)
            {
                BeginRoundEnd(false, RoundEndReason.OutOfLives);
            }
        }

        /// <summary>
        /// Thay đổi số tầng từ hiệu ứng Giúp (+) hoặc Phá (-).
        /// Nếu trừ quá tầng 0, phần dư chuyển thành sát thương lên HP Đế Đặt Bánh và trả qua overflowBaseDmg.
        /// </summary>
        public int ApplyFloorDelta(int delta, string user, string userId, EffectSide side, out float overflowBaseDmg)
        {
            overflowBaseDmg = 0f;
            if (GameState.CurrentPhase != Phase.Playing || delta == 0) return 0;

            if (delta > 0)
            {
                int canAdd = Mathf.Max(0, GoalFloors - Floor);
                int actualAdd = Mathf.Min(delta, canAdd);
                if (actualAdd > 0)
                {
                    Floor += actualAdd;
                    AddTowerFloorsHandler?.Invoke(actualAdd);
                    GameEvents.RaiseFloorChanged(Floor, GoalFloors);
                    if (!string.IsNullOrWhiteSpace(userId))
                    {
                        RecordScore(userId, user, side, actualAdd);
                    }
                }

                if (Floor >= GoalFloors)
                {
                    BeginRoundEnd(true, RoundEndReason.GoalReached);
                }
                return actualAdd;
            }
            else
            {
                int wantRemove = -delta;
                int actualRemove = Mathf.Min(Floor, wantRemove);
                int overflowFloors = wantRemove - actualRemove;

                if (actualRemove > 0)
                {
                    Floor -= actualRemove;
                    RemoveTowerFloorsHandler?.Invoke(actualRemove);
                    GameEvents.RaiseFloorChanged(Floor, GoalFloors);
                    if (!string.IsNullOrWhiteSpace(userId))
                    {
                        RecordScore(userId, user, side, actualRemove);
                    }
                }

                if (overflowFloors > 0)
                {
                    overflowBaseDmg = overflowFloors * GameSettings.Current.baseDamagePerOverflowFloor;
                    ApplyBaseHpDelta(-overflowBaseDmg, user, userId);
                }

                return -actualRemove;
            }
        }

        /// <summary>
        /// Thay đổi HP Đế Đặt Bánh: dương là hồi máu (tối đa BaseMaxHp), âm là gây sát thương (về 0 -> thua ván).
        /// </summary>
        public float ApplyBaseHpDelta(float delta, string user, string userId)
        {
            if (GameState.CurrentPhase != Phase.Playing || Mathf.Abs(delta) < 0.001f) return 0f;

            float prev = BaseHp;
            BaseHp = Mathf.Clamp(BaseHp + delta, 0f, BaseMaxHp);
            float applied = BaseHp - prev;

            if (Mathf.Abs(applied) >= 0.001f || (delta < 0f && BaseHp <= 0f))
            {
                GameEvents.RaiseBaseHpChanged(BaseHp, BaseMaxHp);

                if (delta < 0f)
                {
                    AudioManager.I?.PlaySfx(BaseHp <= 0f ? "sfx_base_break" : "sfx_base_crack");
                    if (BaseHp <= 0f)
                    {
                        GameEvents.RaisePopupRequested("vo_de", "VỠ ĐẾ!", Vector3.up * 0.6f);
                    }
                }

                if (!string.IsNullOrWhiteSpace(userId))
                {
                    float perFloor = Mathf.Max(1f, GameSettings.Current.baseDamagePerOverflowFloor);
                    int pts = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(delta) / perFloor));
                    RecordScore(userId, user, delta >= 0f ? EffectSide.Help : EffectSide.Sabotage, pts);
                }
            }

            if (BaseHp <= 0f && GameState.CurrentPhase == Phase.Playing)
            {
                BeginRoundEnd(false, RoundEndReason.BaseDestroyed);
            }

            return applied;
        }

        public void AddLife(int count)
        {
            if (count == 0) return;
            int cap = Mathf.Max(MaxLives, 5);
            int next = Mathf.Clamp(Lives + count, 0, cap);
            if (next > MaxLives) MaxLives = next;
            Lives = next;
            GameEvents.RaiseLivesChanged(Lives, MaxLives);
        }

        public void RecordScore(string userId, string userName, EffectSide side, int points)
        {
            if (string.IsNullOrWhiteSpace(userId) || points <= 0) return;
            SessionStore.AddScore(userId, userName, side, points);
            BroadcastLeaderboard();
        }

        public void AdjustWins(int delta)
        {
            if (delta == 0) return;
            Wins += delta;
            SessionStore.SetWins(Wins);
            GameEvents.RaiseWinsChanged(Wins, TargetWins);
        }

        public void ResetWins()
        {
            Wins = 0;
            SessionStore.ResetWins();
            GameEvents.RaiseWinsChanged(Wins, TargetWins);
        }

        public void ResetLeaderboard()
        {
            SessionStore.ResetLeaderboard();
            BroadcastLeaderboard();
        }

        public void ClearQueue()
        {
            OnClearQueueRequested?.Invoke();
            NotifyQueueState(0, Array.Empty<QueuePreviewItem>());
        }

        public void PauseToggle()
        {
            if (GameState.CurrentPhase == Phase.Paused)
            {
                GameState.SetPhase(phaseBeforePause == Phase.Paused ? Phase.Playing : phaseBeforePause);
            }
            else if (GameState.CurrentPhase == Phase.Playing)
            {
                phaseBeforePause = GameState.CurrentPhase;
                GameState.SetPhase(Phase.Paused);
            }
        }

        /// <summary>
        /// Reset ván hiện tại (tháp, mạng, HP đế, hiệu ứng trên sân) nhưng KHÔNG đổi số Win và KHÔNG xóa hàng đợi.
        /// </summary>
        public void ResetRound()
        {
            StartFreshRoundInternal();
        }

        /// <summary>
        /// Streamer chuyển sang chế độ chơi vô hạn sau khi chạm targetWins.
        /// </summary>
        public void ContinueEndless()
        {
            TargetWins = 0;
            GameSettings.Current.targetWins = 0;
            GameSettings.Save();
            GameEvents.RaiseWinsChanged(Wins, TargetWins);
        }

        /// <summary>
        /// Bấm nút "Tiếp tục" trên EndScreen (hoặc Enter / debug_continue) để sang ván mới.
        /// Giữ nguyên toàn bộ lệnh chưa chạy trong hàng đợi.
        /// </summary>
        public void ContinueNextRound()
        {
            if (GameState.CurrentPhase == Phase.WinAnim || GameState.CurrentPhase == Phase.LoseAnim)
            {
                // Nếu test/streamer gọi Continue trong lúc anim đang chạy, vẫn cho chuyển sang ván mới sạch sẽ.
                StartFreshRoundInternal();
                return;
            }
            if (!IsWaitingContinue) return;
            AudioManager.I?.PlaySfx("sfx_ui_confirm");
            StartFreshRoundInternal();
        }

        void BeginRoundEnd(bool won, RoundEndReason reason)
        {
            Wins += won ? 1 : -1;
            bool sessionGoalReached = won && TargetWins > 0 && Wins >= TargetWins;
            SessionStore.RecordRound(won, reason, Wins);
            GameEvents.RaiseWinsChanged(Wins, TargetWins);

            pendingEndInfo = new RoundEndInfo
            {
                Won = won,
                Reason = reason,
                Wins = Wins,
                TargetWins = TargetWins,
                SessionGoalReached = sessionGoalReached,
                RemainingQueueCount = QueueLength
            };
            LastRoundResult = pendingEndInfo;

            GameState.SetPhase(won ? Phase.WinAnim : Phase.LoseAnim);
            animTimer = won ? Mathf.Max(0.1f, winAnimDuration) : Mathf.Max(0.1f, loseAnimDuration);

            AudioManager.I?.PlaySfx(won ? "sfx_victory_fanfare" : "sfx_tower_fall");
            GameEvents.RaiseRoundAnimationStarted(pendingEndInfo);
        }

        void EnterWaitingContinue()
        {
            pendingEndInfo.RemainingQueueCount = QueueLength;
            LastRoundResult = pendingEndInfo;
            GameState.SetPhase(pendingEndInfo.SessionGoalReached ? Phase.SessionComplete : Phase.WaitingContinue);
            GameEvents.RaiseRoundEnded(pendingEndInfo);
        }

        void StartFreshRoundInternal()
        {
            var s = GameSettings.Current;
            GoalFloors = Mathf.Max(5, s.goalFloors);
            TargetWins = s.targetWins;
            BaseMaxHp = Mathf.Max(10f, s.baseMaxHp);
            BaseHp = BaseMaxHp;
            MaxLives = Mathf.Clamp(s.livesPerRound, 1, 5);
            Lives = MaxLives;
            Floor = 0;
            LastRoundResult = null;
            animTimer = 0f;

            GameState.SetPhase(Phase.Playing);
            OnResetFieldRequested?.Invoke();

            GameEvents.RaiseWinsChanged(Wins, TargetWins);
            GameEvents.RaiseFloorChanged(Floor, GoalFloors);
            GameEvents.RaiseBaseHpChanged(BaseHp, BaseMaxHp);
            GameEvents.RaiseLivesChanged(Lives, MaxLives);
            GameEvents.RaiseQueueChanged(QueueLength, QueuePreview);
            GameEvents.RaiseRoundStarted();
        }
    }
}
