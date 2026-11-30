using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace BanhCuoi100Tang.UI
{
    /// <summary>
    /// Điều khiển khung UI gốc 1080x1080: gắn Screen Space - Camera, bảo đảm EventSystem dùng
    /// InputSystemUIInputModule và xử lý phím F2 ẩn/hiện toàn bộ HUD.
    /// </summary>
    public class UIRootController : MonoBehaviour
    {
        [Header("Canvas & Containers")]
        public Canvas mainCanvas;
        public CanvasGroup rootGroup;

        [Header("Views")]
        public TopHudView topHudView;
        public SideNotificationFeedView sideNotificationFeedView;
        public QueueAndLeaderboardView queueAndLeaderboardView;
        public EndScreenView endScreenView;
        public PopTextPoolView popTextPoolView;
        public SettingsMenuView settingsMenuView;

        [Header("Camera Binding")]
        public float planeDistance = 5f;

        void Awake()
        {
            if (mainCanvas == null) mainCanvas = GetComponentInChildren<Canvas>(true);
            if (rootGroup == null && mainCanvas != null) rootGroup = mainCanvas.GetComponent<CanvasGroup>();

            EnsureEventSystem();
            TryBindCamera();
        }

        void OnEnable()
        {
            GameEvents.HudVisibilityChanged += OnHudVisibilityChanged;
        }

        void OnDisable()
        {
            GameEvents.HudVisibilityChanged -= OnHudVisibilityChanged;
        }

        void Start()
        {
            TryBindCamera();
            ApplyHudVisibility(GameState.HudVisible);
        }

        void Update()
        {
            if (mainCanvas == null) return;
            Camera desired = Camera.main;
            if (desired != null && (mainCanvas.worldCamera != desired || mainCanvas.renderMode != RenderMode.ScreenSpaceCamera))
            {
                BindCamera(desired);
            }
        }

        void TryBindCamera()
        {
            if (mainCanvas == null) return;
            Camera cam = Camera.main;
            if (cam != null) BindCamera(cam);
        }

        void BindCamera(Camera cam)
        {
            mainCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            mainCanvas.worldCamera = cam;
            mainCanvas.planeDistance = planeDistance;
        }

        void EnsureEventSystem()
        {
            var es = EventSystem.current;
            if (es == null) es = FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                var go = new GameObject("EventSystem");
                go.transform.SetParent(transform, false);
                es = go.AddComponent<EventSystem>();
            }

            if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        void OnHudVisibilityChanged(bool visible)
        {
            ApplyHudVisibility(visible);
        }

        void ApplyHudVisibility(bool visible)
        {
            if (rootGroup != null)
            {
                rootGroup.alpha = visible ? 1f : 0f;
                rootGroup.interactable = visible;
                rootGroup.blocksRaycasts = visible;
            }
            else if (mainCanvas != null)
            {
                mainCanvas.enabled = visible;
            }
        }
    }
}
