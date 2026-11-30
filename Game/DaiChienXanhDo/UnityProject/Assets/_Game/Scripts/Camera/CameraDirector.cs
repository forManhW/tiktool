using System.Collections.Generic;
using UnityEngine;

namespace DaiChienXanhDo
{
    /// <summary>
    /// Đạo diễn camera cho chế độ Live tự động. Ưu tiên:
    /// toàn cảnh thảm họa, thiên thạch và sấm sét &gt; thắng ván (10) &gt; Robot (7) &gt; Xe tăng (5)
    /// &gt; Siêu Chiến Binh (3) &gt; lõi sắp vỡ (2.5) &gt; người mới vào (2) &gt; triệu hồi lính (1) &gt; toàn cảnh.
    /// Hiệu ứng to hơn được chen ngang nhanh (0,35s) để luôn ưu tiên focus hiệu ứng to.
    /// Tự chuyển sang nhìn toàn cảnh khi:
    ///   (1) Trong 2 giây có trên 10 hiệu ứng xuất hiện từ cả 2 phe, hoặc
    ///   (2) Trong 2 giây có 2 hiệu ứng đáng chú ý (bậc 3+) của phe Xanh và phe Đỏ cách nhau &gt;= 22m (vượt khung zoom).
    /// Cảnh nhỏ (người vào, lính) chỉ lướt qua ~1 giây ở tầm vừa, không xếp hàng dài: chỉ giữ cảnh nhỏ mới nhất,
    /// và giữa hai cảnh nhỏ luôn có một nhịp toàn cảnh. Không có gì để quay thì giữ toàn cảnh hai lâu đài.
    /// </summary>
    public class CameraDirector : MonoBehaviour
    {
        public static CameraDirector I { get; private set; }

        class Shot
        {
            public string Label;
            public Transform Target;
            public Vector3 Position;
            public float Priority, Hold, Distance, Created;
        }

        struct RecentEffect
        {
            public float Time;
            public Team Team;
            public int Tier;
            public Transform Target;
            public Vector3 Position;

            public Vector3 CurrentPos => Target != null ? Target.position : Position;
        }

        const float WinPriority = 10f;
        const float MinHold = 1f, BigPreemptHold = 0.35f, StaleAfter = 6f, BurstWindow = 2f;
        const int BurstLimit = 3, MaxQueue = 10;
        // Cảnh nhỏ: ưu tiên <= 2, giữ ngắn, tầm vừa; hết hạn nhanh; nghỉ ở toàn cảnh giữa hai cảnh nhỏ
        const float SmallPriority = 2f, SmallHold = 1f, SmallDistance = 26f, SmallStale = 1.5f, SmallCooldown = 2f;
        // Toàn cảnh tự động:
        // - Giao tranh dày đặc cả 2 phe: trên 10 hiệu ứng trong 2 giây có đủ Xanh + Đỏ -> nhìn toàn cảnh
        // - Tách 2 đầu sân: 2 hiệu ứng bậc 3+ của Xanh và Đỏ trong 2 giây cách nhau >= 22m (FOV 40° ở 30m chỉ phủ ~22m) -> nhìn toàn cảnh
        const float ChaosWindow = 2f, ChaosOverviewHold = 2f;
        const int ChaosEffectLimit = 10;
        const int SplitMinTier = 3;
        const float SplitOverviewDistance = 22f, SplitOverviewHold = 2.5f;

        float lastSmallEnd = -99f;
        float forcedOverviewUntil;
        float wideEffectUntil;
        string wideEffectReason;
        string forcedOverviewReason;

        static bool IsSmall(Shot s) => s.Priority <= SmallPriority;

        readonly List<Shot> queue = new List<Shot>();
        readonly List<float> recentJoins = new List<float>();
        readonly List<RecentEffect> recentEffects = new List<RecentEffect>();
        readonly int[] burstCount = new int[2];
        float burstFlushAt;
        Shot current;
        float currentStart;
        readonly float[] lastCoreShot = new float[2];

        public bool IsWideEffectActive => Time.time < wideEffectUntil;
        public bool IsForcedOverview => IsWideEffectActive || Time.time < forcedOverviewUntil;
        public string DebugShotSummary =>
            IsWideEffectActive ? wideEffectReason :
            IsForcedOverview ? (forcedOverviewReason ?? "forced_overview") :
            current != null ? $"{current.Label}(p{current.Priority:0.#})" : "overview";

        void Awake()
        {
            I = this;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void OnEnable()
        {
            GameEvents.PlayerJoined += OnJoined;
            GameEvents.EffectStarted += OnEffect;
            GameEvents.CoreHealthChanged += OnCore;
            GameEvents.RoundWon += OnWon;
            GameEvents.RoundReset += OnReset;
            GameEvents.ModeChanged += OnMode;
            GameEvents.MatchEventStarted += OnMatchEvent;
        }

        void OnDisable()
        {
            GameEvents.PlayerJoined -= OnJoined;
            GameEvents.EffectStarted -= OnEffect;
            GameEvents.CoreHealthChanged -= OnCore;
            GameEvents.RoundWon -= OnWon;
            GameEvents.RoundReset -= OnReset;
            GameEvents.ModeChanged -= OnMode;
            GameEvents.MatchEventStarted -= OnMatchEvent;
        }

        void Request(string label, Transform target, Vector3 pos, float priority, float hold, float distance)
        {
            if (GameState.Mode != GameMode.LiveAuto) return;
            if (IsForcedOverview && priority < WinPriority) return;
            var shot = new Shot { Label = label, Target = target, Position = pos, Priority = priority, Hold = hold, Distance = distance, Created = Time.time };
            if (IsSmall(shot)) queue.RemoveAll(IsSmall); // cảnh nhỏ mới thay cảnh nhỏ cũ, không xếp hàng
            queue.Add(shot);
            while (queue.Count > MaxQueue) RemoveLowestPriority();
        }

        void RemoveLowestPriority()
        {
            int worst = 0;
            for (int i = 1; i < queue.Count; i++)
            {
                if (queue[i].Priority < queue[worst].Priority ||
                    (Mathf.Approximately(queue[i].Priority, queue[worst].Priority) && queue[i].Created < queue[worst].Created))
                    worst = i;
            }
            queue.RemoveAt(worst);
        }

        void RecordEffect(float now, EffectNotice n)
        {
            recentEffects.Add(new RecentEffect { Time = now, Team = n.Team, Tier = n.Tier, Target = n.Target, Position = n.Position });
            recentEffects.RemoveAll(e => now - e.Time > ChaosWindow);

            if (recentEffects.Count > ChaosEffectLimit && HasBothTeams(recentEffects))
            {
                bool entering = now >= forcedOverviewUntil || forcedOverviewReason != "chaos_overview";
                forcedOverviewUntil = Mathf.Max(forcedOverviewUntil, now + ChaosOverviewHold);
                forcedOverviewReason = "chaos_overview";
                EnterForcedOverview(entering ? $"[Match] Toàn cảnh giao tranh: {recentEffects.Count} hiệu ứng từ cả 2 phe trong {ChaosWindow:0.#}s." : null);
                return;
            }

            if (n.Tier >= SplitMinTier && TryFindDistantOppositeEffect(n, out float maxDist))
            {
                bool entering = now >= forcedOverviewUntil;
                forcedOverviewUntil = Mathf.Max(forcedOverviewUntil, now + SplitOverviewHold);
                if (entering || forcedOverviewReason != "chaos_overview") forcedOverviewReason = "split_overview";
                EnterForcedOverview(entering ? $"[Match] Toàn cảnh 2 đầu sân: hiệu ứng Xanh và Đỏ cách nhau {maxDist:0}m." : null);
            }
        }

        bool TryFindDistantOppositeEffect(EffectNotice n, out float maxDist)
        {
            maxDist = 0f;
            Vector3 myPos = n.Target != null ? n.Target.position : n.Position;
            for (int i = 0; i < recentEffects.Count; i++)
            {
                var other = recentEffects[i];
                if (other.Team == n.Team || other.Tier < SplitMinTier) continue;
                float d = FlatDistance(myPos, other.CurrentPos);
                if (d > maxDist) maxDist = d;
            }
            return maxDist >= SplitOverviewDistance;
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static bool HasBothTeams(List<RecentEffect> list)
        {
            bool hasBlue = false, hasRed = false;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Team == Team.Blue) hasBlue = true;
                else if (list[i].Team == Team.Red) hasRed = true;
                if (hasBlue && hasRed) return true;
            }
            return false;
        }

        void EnterForcedOverview(string logMessage)
        {
            queue.RemoveAll(s => s.Priority < WinPriority);
            if (current != null && current.Priority < WinPriority) current = null;
            if (GameState.Mode == GameMode.LiveAuto && CameraRig.I != null && current == null)
                CameraRig.I.Overview();
            if (!string.IsNullOrEmpty(logMessage)) Debug.Log(logMessage);
        }

        void OnJoined(Viewer v)
        {
            float now = Time.time;
            recentJoins.RemoveAll(t => now - t > BurstWindow);
            recentJoins.Add(now);
            if (recentJoins.Count > BurstLimit)
            {
                // Quá nhiều người vào cùng lúc: gom thành một thông báo thay vì giật camera liên tục.
                burstCount[(int)v.Team]++;
                if (burstFlushAt <= 0f) burstFlushAt = now + BurstWindow;
                return;
            }
            if (v.Fighter != null) Request("join", v.Fighter.transform, v.Fighter.transform.position, 2f, SmallHold, SmallDistance);
        }

        void OnEffect(EffectNotice n)
        {
            if (n.EffectId == "lightning")
            {
                HoldWideEffect("lightning", 0.5f + 1.5f * Mathf.Clamp(n.Amount, 1, 10));
                return;
            }
            if (n.EffectId == "meteor")
            {
                HoldWideEffect("meteor", 1.5f + 3.75f * Mathf.Clamp(n.Amount, 1, 3));
                return;
            }
            if (IsWideEffectActive) return;

            RecordEffect(Time.time, n);
            if (IsForcedOverview) return;

            if (n.Tier >= 4)
            {
                bool robot = n.EffectId == "giant_robot";
                Request(n.EffectId, n.Target, n.Position, n.Tier, robot ? 2f : 1.5f, robot ? 32f : 30f);
            }
            else if (n.Tier >= 3)
            {
                Request(n.EffectId, n.Target, n.Position, 3f, 1.2f, SmallDistance);
            }
            else if (n.Tier >= 1)
            {
                Request(n.EffectId, n.Target, n.Position, 1f, SmallHold, SmallDistance);
            }
        }

        void OnCore(Team team, float hp, float max)
        {
            if (max <= 0f || hp <= 0f || hp / max > 0.2f) return;
            if (Time.time - lastCoreShot[(int)team] < 15f) return;
            lastCoreShot[(int)team] = Time.time;
            var core = MatchManager.I != null ? MatchManager.I.Core(team) : null;
            if (core != null) Request("core_low", null, core.transform.position, 2.5f, 1.5f, 30f);
        }

        void OnWon(Team winner, Viewer mvp)
        {
            var loserCore = MatchManager.I != null ? MatchManager.I.Core(winner.Other()) : null;
            queue.Clear();
            recentEffects.Clear();
            forcedOverviewUntil = 0f;
            forcedOverviewReason = null;
            current = null;
            if (loserCore != null) Request("win", null, loserCore.transform.position, WinPriority, GameSettings.Current.celebrateSeconds, 22f);
        }

        void OnReset()
        {
            queue.Clear();
            recentEffects.Clear();
            forcedOverviewUntil = 0f;
            forcedOverviewReason = null;
            current = null;
            if (GameState.Mode == GameMode.LiveAuto && CameraRig.I != null) CameraRig.I.Overview();
        }

        void HoldWideEffect(string reason, float duration)
        {
            wideEffectUntil = Mathf.Max(wideEffectUntil, Time.time + duration);
            wideEffectReason = reason + "_overview";
            recentEffects.Clear();
            queue.RemoveAll(s => s.Priority < WinPriority);
            current = null;
            CameraRig.I?.Overview(true);
            Debug.Log($"[Match] Camera toàn cảnh: {reason}.");
        }

        void OnMatchEvent(MatchEventNotice n)
        {
            if (n.Id == "disaster") HoldWideEffect("disaster", 5f);
        }

        void OnMode(GameMode mode)
        {
            queue.Clear();
            recentEffects.Clear();
            forcedOverviewUntil = 0f;
            forcedOverviewReason = null;
            current = null;
            if (mode == GameMode.LiveAuto && CameraRig.I != null) CameraRig.I.Overview();
        }

        void Update()
        {
            if (burstFlushAt > 0f && Time.time >= burstFlushAt)
            {
                burstFlushAt = 0f;
                for (int t = 0; t < 2; t++)
                {
                    if (burstCount[t] > 0) GameEvents.RaiseNotice($"+{burstCount[t]} chiến binh mới vào phe {((Team)t).DisplayName()}", NoticeKind.Join);
                    burstCount[t] = 0;
                }
            }

            if (IsWideEffectActive || GameState.Mode != GameMode.LiveAuto || CameraRig.I == null) return;
            float now = Time.time;
            if (recentEffects.Count > 0) recentEffects.RemoveAll(e => now - e.Time > ChaosWindow);

            if (now < forcedOverviewUntil && (current == null || current.Priority < WinPriority))
            {
                current = null;
                queue.RemoveAll(s => s.Priority < WinPriority);
                if (CameraRig.I.Following != null || !CameraRig.I.IsOverview) CameraRig.I.Overview();
                return;
            }

            queue.RemoveAll(s => now - s.Created > (IsSmall(s) ? SmallStale : StaleAfter));

            if (current != null)
            {
                float elapsed = now - currentStart;
                bool targetGone = current.Target != null && !current.Target.gameObject.activeInHierarchy;
                Shot better = Best(now);
                bool bigOverride = better != null && better.Priority > current.Priority && (better.Priority >= 4f || (IsSmall(current) && better.Priority >= 3f));
                float preemptMin = bigOverride ? BigPreemptHold : MinHold;
                bool done = elapsed >= current.Hold || targetGone || (better != null && better.Priority > current.Priority && elapsed >= Mathf.Min(preemptMin, current.Hold));
                if (done)
                {
                    if (IsSmall(current)) lastSmallEnd = now;
                    current = null;
                }
            }

            if (current == null)
            {
                var next = Best(now);
                if (next != null)
                {
                    queue.Remove(next);
                    current = next;
                    currentStart = now;
                    CameraRig.I.Focus(next.Target, next.Position, next.Distance);
                }
                else if (CameraRig.I.Following != null || now - currentStart > 0.3f)
                {
                    CameraRig.I.Overview(); // nhịp chính của stream: thấy cả hai lâu đài và giữa sân
                }
            }
        }

        /// <summary>Cảnh tốt nhất được phép quay lúc này (cảnh nhỏ phải đợi hết nhịp nghỉ toàn cảnh).</summary>
        Shot Best(float now)
        {
            bool smallReady = now - lastSmallEnd >= SmallCooldown;
            Shot best = null;
            foreach (var s in queue)
            {
                if (IsSmall(s) && !smallReady) continue;
                if (best == null || s.Priority > best.Priority || (Mathf.Approximately(s.Priority, best.Priority) && s.Created < best.Created))
                    best = s;
            }
            return best;
        }
    }
}
