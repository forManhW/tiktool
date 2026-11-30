using System;
using UnityEngine;

namespace BanhCuoi100Tang
{
    public enum EffectSide
    {
        Help = 0,
        Sabotage = 1
    }

    public enum RoundEndReason
    {
        GoalReached = 0,
        OutOfLives = 1,
        BaseDestroyed = 2
    }

    [Serializable]
    public struct EffectNotice
    {
        public EffectSide Side;
        public string EffectId;
        public string DisplayName;
        public int Tier;
        public int Amount;
        public int FloorDelta;
        public float BaseHpDelta;
        public string UserName;
        public string AvatarUrl;
    }

    [Serializable]
    public struct QueuePreviewItem
    {
        public string EffectId;
        public EffectSide Side;
        public string UserName;
    }

    [Serializable]
    public struct RoundEndInfo
    {
        public bool Won;
        public RoundEndReason Reason;
        public int Wins;
        public int TargetWins;
        public bool SessionGoalReached;
        public int RemainingQueueCount;
    }

    [Serializable]
    public struct RankEntry
    {
        public string UserId;
        public string Nickname;
        public int Points;
    }

    /// <summary>
    /// Hợp đồng sự kiện tĩnh giữa lõi game và UI / Camera / Audio / Net.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<int, int> WinsChanged;
        public static event Action<int, int> FloorChanged;
        public static event Action<float, float> BaseHpChanged;
        public static event Action<int, int> LivesChanged;
        public static event Action<EffectNotice> EffectStarted;
        public static event Action<int, QueuePreviewItem[]> QueueChanged;
        public static event Action<string, string, Vector3> PopupRequested;
        public static event Action<RoundEndInfo> RoundAnimationStarted;
        public static event Action<RoundEndInfo> RoundEnded;
        public static event Action RoundStarted;
        public static event Action<RankEntry[], RankEntry[]> LeaderboardChanged;
        public static event Action<bool> HudVisibilityChanged;
        public static event Action SettingsMenuRequested;
        public static event Action<string> ConnectionStatusChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            WinsChanged = null;
            FloorChanged = null;
            BaseHpChanged = null;
            LivesChanged = null;
            EffectStarted = null;
            QueueChanged = null;
            PopupRequested = null;
            RoundAnimationStarted = null;
            RoundEnded = null;
            RoundStarted = null;
            LeaderboardChanged = null;
            HudVisibilityChanged = null;
            SettingsMenuRequested = null;
            ConnectionStatusChanged = null;
        }

        public static void RaiseWinsChanged(int wins, int targetWins) => WinsChanged?.Invoke(wins, targetWins);
        public static void RaiseFloorChanged(int floor, int goalFloors) => FloorChanged?.Invoke(floor, goalFloors);
        public static void RaiseBaseHpChanged(float hp, float maxHp) => BaseHpChanged?.Invoke(hp, maxHp);
        public static void RaiseLivesChanged(int lives, int maxLives) => LivesChanged?.Invoke(lives, maxLives);
        public static void RaiseEffectStarted(EffectNotice notice) => EffectStarted?.Invoke(notice);
        public static void RaiseQueueChanged(int totalCount, QueuePreviewItem[] nextItems) => QueueChanged?.Invoke(totalCount, nextItems);
        public static void RaisePopupRequested(string popupId, string fallbackText, Vector3 worldPos) => PopupRequested?.Invoke(popupId, fallbackText, worldPos);
        public static void RaiseRoundAnimationStarted(RoundEndInfo info) => RoundAnimationStarted?.Invoke(info);
        public static void RaiseRoundEnded(RoundEndInfo info) => RoundEnded?.Invoke(info);
        public static void RaiseRoundStarted() => RoundStarted?.Invoke();
        public static void RaiseLeaderboardChanged(RankEntry[] topPha, RankEntry[] topGiup) => LeaderboardChanged?.Invoke(topPha, topGiup);
        public static void RaiseHudVisibilityChanged(bool visible) => HudVisibilityChanged?.Invoke(visible);
        public static void RaiseConnectionStatusChanged(string status) => ConnectionStatusChanged?.Invoke(status);

        public static bool RaiseSettingsMenuRequested()
        {
            var handler = SettingsMenuRequested;
            if (handler == null) return false;
            handler.Invoke();
            return true;
        }
    }
}
