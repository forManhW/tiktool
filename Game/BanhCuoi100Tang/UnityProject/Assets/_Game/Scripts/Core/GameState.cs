using UnityEngine;

namespace BanhCuoi100Tang
{
    public enum Phase
    {
        Playing = 0,
        WinAnim = 1,
        LoseAnim = 2,
        WaitingContinue = 3,
        SessionComplete = 4,
        Paused = 5
    }

    /// <summary>
    /// Trạng thái toàn cục của phiên chơi: HUD, kết nối TikTool, phase hiện tại.
    /// </summary>
    public static class GameState
    {
        public static bool HudVisible { get; private set; } = true;
        public static string ConnectionStatus { get; private set; } = "demo";
        public static Phase CurrentPhase { get; private set; } = Phase.Playing;
        public static bool IsPaused => CurrentPhase == Phase.Paused;
        public static bool IsPlaying => CurrentPhase == Phase.Playing;

        public static string PhaseKey
        {
            get
            {
                switch (CurrentPhase)
                {
                    case Phase.Playing: return "playing";
                    case Phase.WinAnim: return "win_anim";
                    case Phase.LoseAnim: return "lose_anim";
                    case Phase.WaitingContinue: return "waiting_continue";
                    case Phase.SessionComplete: return "session_complete";
                    case Phase.Paused: return "paused";
                    default: return "playing";
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            HudVisible = true;
            ConnectionStatus = "demo";
            CurrentPhase = Phase.Playing;
        }

        public static void Init()
        {
            HudVisible = true;
            ConnectionStatus = "demo";
            CurrentPhase = Phase.Playing;
        }

        public static void SetPhase(Phase phase)
        {
            CurrentPhase = phase;
        }

        public static void SetHudVisible(bool visible)
        {
            if (HudVisible == visible) return;
            HudVisible = visible;
            GameEvents.RaiseHudVisibilityChanged(HudVisible);
        }

        public static void ToggleHud()
        {
            SetHudVisible(!HudVisible);
        }

        public static void SetConnectionStatus(string status)
        {
            string normalized = string.IsNullOrEmpty(status) ? "demo" : status;
            if (ConnectionStatus == normalized) return;
            ConnectionStatus = normalized;
            GameEvents.RaiseConnectionStatusChanged(ConnectionStatus);
        }
    }
}
