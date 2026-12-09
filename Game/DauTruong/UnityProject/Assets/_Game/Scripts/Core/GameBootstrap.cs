using UnityEngine;

namespace DauTruong
{
    /// <summary>Chạy trước khi scene nạp: cửa sổ vuông, chạy nền khi mất focus (đang live dùng OBS), 60 khung hình/giây.</summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
#if !UNITY_EDITOR
            // Cửa sổ vuông 1080, nhưng không cao hơn màn hình (trừ thanh tiêu đề + taskbar).
            int fit = Display.main.systemHeight > 0 ? Display.main.systemHeight - 120 : 1080;
            int size = Mathf.Clamp(Mathf.Min(1080, fit), 480, 2160);
            Screen.SetResolution(size, size, FullScreenMode.Windowed);
#endif
        }
    }
}
