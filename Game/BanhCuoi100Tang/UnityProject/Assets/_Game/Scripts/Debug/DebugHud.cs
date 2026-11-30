using System.Collections.Generic;
using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Giao diện IMGUI dự phòng tối giản cho Bánh Cưới 100 Tầng.
    /// Tự động bị tắt bởi UIBootstrap khi Assets/_Game/Resources/UI/UIRoot.prefab được nạp.
    /// </summary>
    public class DebugHud : MonoBehaviour
    {
        struct NoticeLine
        {
            public EffectSide Side;
            public string Text;
            public float Until;
        }

        readonly List<NoticeLine> notices = new List<NoticeLine>(12);
        GUIStyle labelStyle;
        GUIStyle bigStyle;
        GUIStyle smallStyle;
        Texture2D whiteTex;
        Camera cachedCam;

        void OnEnable()
        {
            GameEvents.EffectStarted += OnEffectStarted;
        }

        void OnDisable()
        {
            GameEvents.EffectStarted -= OnEffectStarted;
        }

        void OnEffectStarted(EffectNotice n)
        {
            string delta = n.FloorDelta != 0
                ? (n.FloorDelta > 0 ? $"+{n.FloorDelta} tầng" : $"{n.FloorDelta} tầng")
                : (Mathf.Abs(n.BaseHpDelta) >= 0.5f ? $"{Mathf.RoundToInt(n.BaseHpDelta):+0;-0} HP đế" : "");
            notices.Add(new NoticeLine
            {
                Side = n.Side,
                Text = $"{n.UserName}: {n.DisplayName}" + (string.IsNullOrEmpty(delta) ? "" : $" ({delta})"),
                Until = Time.unscaledTime + 3.2f
            });
            if (notices.Count > 8) notices.RemoveAt(0);
        }

        void EnsureStyles()
        {
            if (labelStyle != null) return;
            whiteTex = Texture2D.whiteTexture;
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                richText = true
            };
            bigStyle = new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter };
            smallStyle = new GUIStyle(labelStyle);
        }

        void OnGUI()
        {
            if (!GameState.HudVisible) return;
            if (cachedCam == null) cachedCam = Camera.main;
            if (cachedCam == null) return;
            EnsureStyles();

            Rect px = cachedCam.pixelRect;
            Rect area = new Rect(px.x, Screen.height - px.yMax, px.width, px.height);
            float s = Mathf.Max(0.5f, area.height / 1080f);

            labelStyle.fontSize = Mathf.RoundToInt(22 * s);
            bigStyle.fontSize = Mathf.RoundToInt(36 * s);
            smallStyle.fontSize = Mathf.RoundToInt(17 * s);

            var rm = RoundManager.I;
            if (rm == null) return;

            // Thanh trên cùng
            Box(new Rect(area.x + 16 * s, area.y + 14 * s, area.width - 32 * s, 86 * s), new Color(0.08f, 0.06f, 0.14f, 0.72f));
            string winText = rm.TargetWins > 0 ? $"WIN {rm.Wins} / {rm.TargetWins}" : $"WIN {rm.Wins}";
            string winColor = rm.Wins < 0 ? "#FF4757" : "#FFD43B";
            GUI.Label(new Rect(area.x + 30 * s, area.y + 20 * s, 360 * s, 36 * s), $"<color={winColor}>{winText}</color>", labelStyle);
            GUI.Label(new Rect(area.x + area.width - 340 * s, area.y + 20 * s, 310 * s, 36 * s), $"Tầng {rm.Floor} / {rm.GoalFloors}", labelStyle);
            GUI.Label(new Rect(area.x + 30 * s, area.y + 56 * s, 360 * s, 30 * s), $"Mạng: {rm.Lives}/{rm.MaxLives}", smallStyle);
            GUI.Label(new Rect(area.x + area.width - 340 * s, area.y + 56 * s, 310 * s, 30 * s), $"Đế bánh: {Mathf.CeilToInt(rm.BaseHp)}/{Mathf.RoundToInt(rm.BaseMaxHp)} HP", smallStyle);

            // Cột thông báo: Giúp (Trái) / Phá (Phải)
            notices.RemoveAll(x => Time.unscaledTime > x.Until);
            int helpIdx = 0;
            int sabIdx = 0;
            for (int i = 0; i < notices.Count; i++)
            {
                var line = notices[i];
                if (line.Side == EffectSide.Help)
                {
                    var r = new Rect(area.x + 18 * s, area.y + 130 * s + helpIdx * 42 * s, 400 * s, 36 * s);
                    Box(r, new Color(0.08f, 0.32f, 0.18f, 0.78f));
                    GUI.Label(new Rect(r.x + 8 * s, r.y, r.width - 16 * s, r.height), line.Text, smallStyle);
                    helpIdx++;
                }
                else
                {
                    var r = new Rect(area.xMax - 418 * s, area.y + 130 * s + sabIdx * 42 * s, 400 * s, 36 * s);
                    Box(r, new Color(0.40f, 0.08f, 0.12f, 0.78f));
                    GUI.Label(new Rect(r.x + 8 * s, r.y, r.width - 16 * s, r.height), line.Text, smallStyle);
                    sabIdx++;
                }
            }

            // Màn chờ bấm Tiếp tục khi kết thúc ván
            if (rm.IsWaitingContinue)
            {
                var panel = new Rect(area.x + area.width * 0.2f, area.y + area.height * 0.36f, area.width * 0.6f, 220 * s);
                Box(panel, new Color(0.10f, 0.07f, 0.16f, 0.90f));
                string title = rm.LastRoundResult.HasValue && rm.LastRoundResult.Value.Won ? "THẮNG VÁN! +1 WIN" : "THUA VÁN! -1 WIN";
                GUI.Label(new Rect(panel.x, panel.y + 20 * s, panel.width, 50 * s), title, bigStyle);
                GUI.Label(new Rect(panel.x, panel.y + 78 * s, panel.width, 34 * s), $"Hàng đợi còn lại: {rm.QueueLength} lệnh", bigStyle);
                if (GUI.Button(new Rect(panel.x + panel.width * 0.25f, panel.y + 134 * s, panel.width * 0.5f, 56 * s), "TIẾP TỤC"))
                {
                    rm.ContinueNextRound();
                }
            }

            // Thanh đáy: hàng đợi + trạng thái
            Box(new Rect(area.x + 16 * s, area.yMax - 58 * s, area.width - 32 * s, 44 * s), new Color(0.08f, 0.06f, 0.14f, 0.72f));
            GUI.Label(new Rect(area.x + 28 * s, area.yMax - 52 * s, 420 * s, 32 * s), $"Hàng đợi: {rm.QueueLength} | {GameState.PhaseKey}", smallStyle);
            string status = $"{GameState.ConnectionStatus} · {(1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)):0} FPS";
            GUI.Label(new Rect(area.xMax - 320 * s, area.yMax - 52 * s, 290 * s, 32 * s), status, smallStyle);
        }

        void Box(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, whiteTex);
            GUI.color = prev;
        }
    }
}
