using System.Collections.Generic;
using UnityEngine;

namespace DaiChienXanhDo
{
    /// <summary>
    /// Đạo diễn camera cho chế độ Live tự động. Ưu tiên:
    /// thắng ván (4) &gt; quà bậc 4+ (3) &gt; người mới vào (2) &gt; lõi sắp vỡ (1.5) &gt; quà bậc 1–3 (1) &gt; toàn cảnh.
    /// Mỗi cảnh giữ tối thiểu 1 giây trước khi bị cảnh ưu tiên cao hơn chen ngang; cảnh chờ quá 6 giây thì bỏ.
    /// Cảnh nhỏ (người vào, quà bậc 1–3) chỉ lướt qua ~1 giây ở tầm vừa, không xếp hàng dài: chỉ giữ cảnh nhỏ mới nhất,
    /// và giữa hai cảnh nhỏ luôn có một nhịp toàn cảnh. Không có gì để quay thì giữ toàn cảnh hai lâu đài.
    /// </summary>
    public class CameraDirector : MonoBehaviour
    {
        class Shot
        {
            public Transform Target;
            public Vector3 Position;
            public float Priority, Hold, Distance, Created;
        }

        const float MinHold = 1f, StaleAfter = 6f, BurstWindow = 2f;
        const int BurstLimit = 3;
        // Cảnh nhỏ: ưu tiên <= 2, giữ ngắn, tầm vừa; hết hạn nhanh; nghỉ ở toàn cảnh giữa hai cảnh nhỏ
        const float SmallPriority = 2f, SmallHold = 1f, SmallDistance = 26f, SmallStale = 1.5f, SmallCooldown = 2f;
        float lastSmallEnd = -99f;

        static bool IsSmall(Shot s) => s.Priority <= SmallPriority;

        readonly List<Shot> queue = new List<Shot>();
        readonly List<float> recentJoins = new List<float>();
        readonly int[] burstCount = new int[2];
        float burstFlushAt;
        Shot current;
        float currentStart;
        readonly float[] lastCoreShot = new float[2];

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

        void Request(Transform target, Vector3 pos, float priority, float hold, float distance)
        {
            if (GameState.Mode != GameMode.LiveAuto) return;
            var shot = new Shot { Target = target, Position = pos, Priority = priority, Hold = hold, Distance = distance, Created = Time.time };
            if (IsSmall(shot)) queue.RemoveAll(IsSmall); // cảnh nhỏ mới thay cảnh nhỏ cũ, không xếp hàng
            queue.Add(shot);
            if (queue.Count > 10) queue.RemoveAt(0);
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
            if (v.Fighter != null) Request(v.Fighter.transform, v.Fighter.transform.position, 2f, SmallHold, SmallDistance);
        }

        void OnEffect(EffectNotice n)
        {
            // Chỉ khoảnh khắc cực lớn (robot rơi) giữ ~2 giây; xe tăng/sét/thiên thạch ~1,5 giây rồi trả về toàn cảnh
            if (n.Tier >= 4) Request(n.Target, n.Position, 3f, n.EffectId == "giant_robot" ? 2f : 1.5f, n.EffectId == "giant_robot" ? 32f : 30f);
            else if (n.Tier >= 1) Request(n.Target, n.Position, 1f, SmallHold, SmallDistance);
        }

        void OnCore(Team team, float hp, float max)
        {
            if (max <= 0f || hp <= 0f || hp / max > 0.2f) return;
            if (Time.time - lastCoreShot[(int)team] < 15f) return;
            lastCoreShot[(int)team] = Time.time;
            var core = MatchManager.I != null ? MatchManager.I.Core(team) : null;
            if (core != null) Request(null, core.transform.position, 2.5f, 1.5f, 30f);
        }

        void OnWon(Team winner, Viewer mvp)
        {
            var loserCore = MatchManager.I != null ? MatchManager.I.Core(winner.Other()) : null;
            queue.Clear();
            current = null;
            if (loserCore != null) Request(null, loserCore.transform.position, 4f, GameSettings.Current.celebrateSeconds, 22f);
        }

        void OnReset()
        {
            queue.Clear();
            current = null;
            if (GameState.Mode == GameMode.LiveAuto && CameraRig.I != null) CameraRig.I.Overview();
        }

        /// <summary>Thảm họa: lùi ra gần toàn cảnh để thấy lốc xoáy / vết nứt / mưa đá lửa.</summary>
        void OnMatchEvent(MatchEventNotice n)
        {
            if (n.Id == "disaster") Request(null, CameraRig.OverviewPivot, 3.5f, 5f, CameraRig.OverviewDistance * 0.95f); // giữ đủ 2 lâu đài trong khung
        }

        void OnMode(GameMode mode)
        {
            queue.Clear();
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

            if (GameState.Mode != GameMode.LiveAuto || CameraRig.I == null) return;
            float now = Time.time;
            queue.RemoveAll(s => now - s.Created > (IsSmall(s) ? SmallStale : StaleAfter));

            if (current != null)
            {
                float elapsed = now - currentStart;
                bool targetGone = current.Target != null && !current.Target.gameObject.activeInHierarchy;
                Shot better = Best(now);
                bool done = elapsed >= current.Hold || targetGone || (better != null && better.Priority > current.Priority && elapsed >= Mathf.Min(MinHold, current.Hold));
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
