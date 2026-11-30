using System;
using System.IO;
using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Móc cho test tự động. Chỉ bật khi game chạy với `--test-dir <thư mục>`.
    /// Hỗ trợ các lệnh:
    ///   debug_screenshot : chụp khung hình vào <thư mục>/shot_NN.png và ghi trạng thái vào Player.log
    ///   debug_state      : ghi trạng thái chi tiết vào Player.log
    ///   debug_drop       : thả tầng bánh đang trượt chuẩn tâm (deterministic)
    ///   debug_continue   : bấm nút Tiếp tục để sang ván mới
    ///   debug_miss       : ép thả trượt 1 lần (mất 1 mạng kem)
    /// Khi không có `--test-dir`, toàn bộ lệnh debug_* đều bị từ chối.
    /// </summary>
    public class DebugHooks : MonoBehaviour
    {
        static string dir;
        static int shot;

        public static bool Enabled => !string.IsNullOrEmpty(dir);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            dir = null;
            shot = 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--test-dir" && !string.IsNullOrWhiteSpace(args[i + 1]))
                {
                    dir = Path.GetFullPath(args[i + 1]);
                }
            }

            if (Enabled)
            {
                Directory.CreateDirectory(dir);
                Debug.Log($"[Test] Bật móc test Bánh Cưới 100 Tầng, thư mục: {dir}");
            }
        }

        public static (bool ok, string error) Handle(string action)
        {
            if (!Enabled) return (false, "Móc test chưa bật (--test-dir)");

            switch (action)
            {
                case "debug_screenshot":
                {
                    shot++;
                    string file = Path.Combine(dir, $"shot_{shot:00}.png");
                    ScreenCapture.CaptureScreenshot(file);
                    LogState($"shot_{shot:00}");
                    return (true, null);
                }

                case "debug_state":
                {
                    LogState("state");
                    return (true, null);
                }

                case "debug_drop":
                {
                    if (GameState.CurrentPhase != Phase.Playing)
                        return (false, $"Không thể thả tầng khi phase={GameState.PhaseKey}");
                    if (StackController.I != null)
                        StackController.I.ForceCleanDrop();
                    else if (RoundManager.I != null)
                        RoundManager.I.OnFloorPlaced();
                    else
                        return (false, "StackController/RoundManager chưa sẵn sàng");
                    LogState("drop");
                    return (true, null);
                }

                case "debug_continue":
                {
                    if (RoundManager.I == null) return (false, "RoundManager chưa sẵn sàng");
                    RoundManager.I.ContinueNextRound();
                    LogState("continue");
                    return (true, null);
                }

                case "debug_miss":
                {
                    if (GameState.CurrentPhase != Phase.Playing)
                        return (false, $"Không thể ép thả trượt khi phase={GameState.PhaseKey}");
                    if (StackController.I != null)
                        StackController.I.ForceMissDrop();
                    else if (RoundManager.I != null)
                        RoundManager.I.OnMissedDrop();
                    else
                        return (false, "StackController/RoundManager chưa sẵn sàng");
                    LogState("miss");
                    return (true, null);
                }

                default:
                    return (false, $"Lệnh test không hỗ trợ: {action}");
            }
        }

        public static void LogState(string tag)
        {
            var rm = RoundManager.I;
            var sc = StackController.I;
            var tm = TowerModel.I;
            float fps = 1f / Mathf.Max(0.0001f, Time.smoothDeltaTime);
            Debug.Log(
                $"[Test] {tag} t={Time.unscaledTime:0.0} phase={GameState.PhaseKey} " +
                $"wins={rm?.Wins ?? 0}/{rm?.TargetWins ?? 0} " +
                $"floor={rm?.Floor ?? 0}/{rm?.GoalFloors ?? 0} (mesh={tm?.FloorCount ?? 0}) " +
                $"baseHp={(rm != null ? Mathf.RoundToInt(rm.BaseHp) : 0)}/{(rm != null ? Mathf.RoundToInt(rm.BaseMaxHp) : 0)} " +
                $"lives={rm?.Lives ?? 0}/{rm?.MaxLives ?? 0} " +
                $"queue={rm?.QueueLength ?? 0} " +
                $"fan={(EffectQueue.I != null && EffectQueue.I.IsFanActive ? 1 : 0)} " +
                $"sabPause={(sc != null && sc.IsSabotagePaused ? 1 : 0)} " +
                $"fps={fps:0}");
        }
    }
}
