using System;
using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Khởi động game trước khi scene nạp (settings, cửa sổ vuông 1:1, chạy nền cho OBS),
    /// duy trì viền đen letterbox 1:1 khi cửa sổ bị kéo méo, và đảm bảo toàn bộ singleton Core/Stack/Effects/Camera/Net/Debug được gắn sạch.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        public Camera mainCamera;

        Camera letterboxCamera;
        int lastScreenW;
        int lastScreenH;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void PreSceneInit()
        {
            GameSettings.Load();
            GameState.Init();
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;

#if !UNITY_EDITOR
            int fit = Display.main.systemHeight > 0 ? Display.main.systemHeight - 120 : 1080;
            int size = Mathf.Clamp(Mathf.Min(GameSettings.Current.windowSize, fit), 480, 2160);
            Screen.SetResolution(size, size, FullScreenMode.Windowed);
#endif
        }

        void Awake()
        {
            EnsureCoreComponents();
            EnsureGameplayAndNetComponents();
            EnsureCameras();
            ApplySquareLetterbox(force: true);
        }

        void LateUpdate()
        {
            if (Screen.width != lastScreenW || Screen.height != lastScreenH)
            {
                ApplySquareLetterbox(force: false);
            }
        }

        void EnsureCoreComponents()
        {
            if (GetComponent<RoundManager>() == null) gameObject.AddComponent<RoundManager>();
            if (GetComponent<AudioManager>() == null) gameObject.AddComponent<AudioManager>();
            if (GetComponent<HotkeyController>() == null) gameObject.AddComponent<HotkeyController>();
        }

        void EnsureGameplayAndNetComponents()
        {
            // Gắn các singleton của Stack, Effects, Net, Debug nếu chưa có sẵn trong scene
            string[] gameComponents =
            {
                "BanhCuoi100Tang.TowerModel",
                "BanhCuoi100Tang.TowerWobble",
                "BanhCuoi100Tang.StackController",
                "BanhCuoi100Tang.BackgroundStageController",
                "BanhCuoi100Tang.EffectQueue",
                "BanhCuoi100Tang.TikToolSource",
                "BanhCuoi100Tang.TtsClient",
                "BanhCuoi100Tang.DebugKeySource",
                "BanhCuoi100Tang.DebugHud",
                "BanhCuoi100Tang.DebugHooks"
            };

            for (int i = 0; i < gameComponents.Length; i++)
            {
                EnsureComponentByName(gameObject, gameComponents[i]);
            }
        }

        void EnsureCameras()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                mainCamera = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            mainCamera.depth = 0;
            EnsureComponentByName(mainCamera.gameObject, "BanhCuoi100Tang.CameraFollow");

            // Camera nền tô đen viền letterbox khi cửa sổ không vuông 1:1
            var existingBg = GameObject.Find("LetterboxCamera");
            if (existingBg != null)
            {
                letterboxCamera = existingBg.GetComponent<Camera>();
            }
            if (letterboxCamera == null)
            {
                var bgGo = new GameObject("LetterboxCamera");
                letterboxCamera = bgGo.AddComponent<Camera>();
            }
            letterboxCamera.depth = -100;
            letterboxCamera.clearFlags = CameraClearFlags.SolidColor;
            letterboxCamera.backgroundColor = Color.black;
            letterboxCamera.cullingMask = 0;
        }

        void ApplySquareLetterbox(bool force)
        {
            int w = Screen.width;
            int h = Screen.height;
            if (w <= 0 || h <= 0) return;
            if (!force && w == lastScreenW && h == lastScreenH) return;

            lastScreenW = w;
            lastScreenH = h;

            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null) return;

            float fw = w;
            float fh = h;
            Rect r = fw > fh
                ? new Rect((1f - fh / fw) * 0.5f, 0f, fh / fw, 1f)
                : new Rect(0f, (1f - fw / fh) * 0.5f, 1f, fw / fh);

            if (mainCamera.rect != r)
            {
                mainCamera.rect = r;
            }
        }

        static void EnsureComponentByName(GameObject target, string fullTypeName)
        {
            if (target == null || string.IsNullOrEmpty(fullTypeName)) return;
            Type t = FindType(fullTypeName);
            if (t == null || !typeof(Component).IsAssignableFrom(t)) return;
            if (FindFirstObjectByType(t) != null) return;
            if (target.GetComponent(t) == null)
            {
                target.AddComponent(t);
            }
        }

        static Type FindType(string fullTypeName)
        {
            var t = Type.GetType(fullTypeName + ", Assembly-CSharp");
            if (t != null) return t;
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                t = assemblies[i].GetType(fullTypeName);
                if (t != null) return t;
            }
            return null;
        }
    }
}
