using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Kết nối Game Gateway của TikTool (ws://127.0.0.1:8765) cho Bánh Cưới 100 Tầng (wedding-cake-100):
    ///   gửi game_hello -> nhận game_hello_ack -> nhận game_action -> trả command_result ngay khi xếp hàng
    ///   -> gửi game_state (<= 5 lần/giây) gồm phase, wins, targetWins, floor, goalFloors, baseHp, baseMaxHp,
    ///      lives, queueLength, queuePreview, topPha, topGiup, result.
    /// Hỗ trợ tham số dòng lệnh: --session <id> --token <token> [--ws <url>] [--test-dir <dir>].
    /// </summary>
    public class TikToolSource : MonoBehaviour
    {
        public const string GameId = "wedding-cake-100";

        [Header("Chỉ dùng khi chạy trong Unity Editor")]
        public string editorSessionId;
        public string editorToken;
        public string editorWsUrl = "ws://127.0.0.1:8765";

        string sessionId;
        string token;
        string wsUrl = "ws://127.0.0.1:8765";
        ClientWebSocket socket;
        CancellationTokenSource cts;
        readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1);
        bool authenticated;
        bool stateDirty;
        float nextStateAt;

        void Start()
        {
            ParseArgs();
            if (string.IsNullOrEmpty(sessionId) || string.IsNullOrEmpty(token))
            {
                GameState.SetConnectionStatus("demo");
                Debug.Log("[TikTool] Không có --session/--token: chạy chế độ demo (F5-F8 Phá, Shift+F5-F8 Giúp).");
                return;
            }

            SubscribeEvents();
            cts = new CancellationTokenSource();
            _ = RunLoop(cts.Token);
        }

        void SubscribeEvents()
        {
            GameEvents.WinsChanged += OnDirty2Int;
            GameEvents.FloorChanged += OnDirty2Int;
            GameEvents.BaseHpChanged += OnDirty2Float;
            GameEvents.LivesChanged += OnDirty2Int;
            GameEvents.QueueChanged += OnDirtyQueue;
            GameEvents.RoundAnimationStarted += OnDirtyEnd;
            GameEvents.RoundEnded += OnDirtyEnd;
            GameEvents.RoundStarted += OnDirtyVoid;
            GameEvents.LeaderboardChanged += OnDirtyBoard;
        }

        void UnsubscribeEvents()
        {
            GameEvents.WinsChanged -= OnDirty2Int;
            GameEvents.FloorChanged -= OnDirty2Int;
            GameEvents.BaseHpChanged -= OnDirty2Float;
            GameEvents.LivesChanged -= OnDirty2Int;
            GameEvents.QueueChanged -= OnDirtyQueue;
            GameEvents.RoundAnimationStarted -= OnDirtyEnd;
            GameEvents.RoundEnded -= OnDirtyEnd;
            GameEvents.RoundStarted -= OnDirtyVoid;
            GameEvents.LeaderboardChanged -= OnDirtyBoard;
        }

        void OnDirty2Int(int a, int b) => stateDirty = true;
        void OnDirty2Float(float a, float b) => stateDirty = true;
        void OnDirtyQueue(int count, QueuePreviewItem[] preview) => stateDirty = true;
        void OnDirtyEnd(RoundEndInfo info) => stateDirty = true;
        void OnDirtyVoid() => stateDirty = true;
        void OnDirtyBoard(RankEntry[] a, RankEntry[] b) => stateDirty = true;

        void ParseArgs()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                switch (args[i])
                {
                    case "--session": sessionId = args[i + 1]; break;
                    case "--token": token = args[i + 1]; break;
                    case "--ws": wsUrl = args[i + 1]; break;
                }
            }
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(sessionId)) sessionId = editorSessionId;
            if (string.IsNullOrEmpty(token)) token = editorToken;
            if (!string.IsNullOrEmpty(editorWsUrl) && wsUrl == "ws://127.0.0.1:8765") wsUrl = editorWsUrl;
#endif
        }

        async Task RunLoop(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                GameState.SetConnectionStatus("connecting");
                socket = new ClientWebSocket();
                int? closeCode = null;
                try
                {
                    await socket.ConnectAsync(new Uri(wsUrl), ct);
                    await Send(new JObject
                    {
                        ["type"] = "game_hello",
                        ["gameId"] = GameId,
                        ["sessionId"] = sessionId,
                        ["token"] = token,
                        ["role"] = "game"
                    });
                    await ReceiveLoop(ct);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception e) { Debug.LogWarning($"[TikTool] Mất kết nối: {e.Message}"); }

                authenticated = false;
                if (socket != null && socket.CloseStatus.HasValue) closeCode = (int)socket.CloseStatus.Value;
                socket?.Dispose();
                socket = null;

                if (closeCode == 4003)
                {
                    GameState.SetConnectionStatus("unauthorized");
                    Debug.LogError("[TikTool] Token không hợp lệ (4003). Bấm Start Game lại trong TikTool.");
                    break;
                }
                GameState.SetConnectionStatus(closeCode == 4009 ? "duplicate_game" : "reconnecting");
                try { await Task.Delay(3000, ct); } catch (OperationCanceledException) { break; }
            }
        }

        async Task ReceiveLoop(CancellationToken ct)
        {
            var buffer = new byte[16 * 1024];
            while (socket != null && socket.State == WebSocketState.Open)
            {
                using (var ms = new MemoryStream())
                {
                    WebSocketReceiveResult r;
                    do
                    {
                        r = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                        if (r.MessageType == WebSocketMessageType.Close)
                        {
                            try { await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None); } catch { }
                            return;
                        }
                        ms.Write(buffer, 0, r.Count);
                    } while (!r.EndOfMessage);

                    Handle(Encoding.UTF8.GetString(ms.ToArray()));
                }
            }
        }

        void Handle(string json)
        {
            JObject msg;
            try { msg = JObject.Parse(json); } catch { return; }
            switch ((string)msg["type"])
            {
                case "game_hello_ack":
                    authenticated = true;
                    GameState.SetConnectionStatus("connected");
                    Debug.Log("[TikTool] Đã kết nối Game Gateway (wedding-cake-100).");
                    stateDirty = true;
                    nextStateAt = 0f;
                    break;
                case "game_action":
                    HandleAction(msg);
                    break;
            }
        }

        void HandleAction(JObject msg)
        {
            string commandId = (string)msg["id"];
            string action = (string)msg["action"];
            var p = msg["params"] as JObject;
            var source = msg["source"] as JObject;
            var user = source?["user"] as JObject;

            int count = Mathf.Max(1, Mathf.RoundToInt(p?["count"]?.Value<float>() ?? 1f));
            int amount = Mathf.Max(1, Mathf.RoundToInt(p?["amount"]?.Value<float>() ?? count));
            int minTier = Mathf.Clamp(Mathf.RoundToInt(p?["min"]?.Value<float>() ?? 1f), 1, 8);
            int maxTier = Mathf.Clamp(Mathf.RoundToInt(p?["max"]?.Value<float>() ?? 7f), minTier, 8);

            string userId = (string)user?["id"] ?? (string)user?["uniqueId"] ?? (string)user?["username"];
            string userName = (string)user?["nickname"] ?? (string)user?["username"];
            string avatarUrl = (string)user?["avatarUrl"];

            // Nếu là lệnh từ Test Lab không có tên người xem -> không ghi bảng xếp hạng
            if (string.IsNullOrWhiteSpace(userName))
            {
                userId = null;
            }

            var req = new EffectRequest
            {
                CommandId = commandId,
                ActionId = action,
                Amount = amount,
                MinTier = minTier,
                MaxTier = maxTier,
                UserId = userId,
                UserName = userName,
                AvatarUrl = avatarUrl,
                EventType = (string)source?["eventType"] ?? (string)source?["mode"] ?? "test"
            };

            var (ok, error) = EffectRegistry.HandleCommand(req);
            stateDirty = true;

            // Trả command_result ngay lập tức khi lệnh được xếp vào hàng đợi (hoặc chạy admin/debug)
            _ = Send(new JObject
            {
                ["type"] = "command_result",
                ["commandId"] = commandId,
                ["status"] = ok ? "success" : "failed",
                ["error"] = ok ? null : (error ?? "Action unavailable"),
                ["executedAt"] = DateTime.UtcNow.ToString("o")
            });
        }

        void Update()
        {
            if (!authenticated) return;
            if (Time.unscaledTime >= nextStateAt && (stateDirty || Time.unscaledTime - nextStateAt > 1.5f))
            {
                stateDirty = false;
                nextStateAt = Time.unscaledTime + 0.2f;
                _ = Send(new JObject
                {
                    ["type"] = "game_state",
                    ["state"] = BuildState()
                });
            }
        }

        public static JObject BuildState()
        {
            var rm = RoundManager.I;
            var previewArr = new JArray();
            if (rm != null && rm.QueuePreview != null)
            {
                int limit = Mathf.Min(8, rm.QueuePreview.Length);
                for (int i = 0; i < limit; i++)
                {
                    var item = rm.QueuePreview[i];
                    previewArr.Add(new JObject
                    {
                        ["id"] = item.EffectId ?? "",
                        ["side"] = item.Side == EffectSide.Help ? "giup" : "pha",
                        ["user"] = item.UserName ?? ""
                    });
                }
            }

            var topPhaArr = new JArray();
            var topGiupArr = new JArray();
            if (rm != null)
            {
                var pha = rm.GetTopPha(5);
                if (pha != null)
                {
                    for (int i = 0; i < pha.Length; i++)
                        topPhaArr.Add(new JArray(pha[i].Nickname ?? "", pha[i].Points));
                }

                var giup = rm.GetTopGiup(5);
                if (giup != null)
                {
                    for (int i = 0; i < giup.Length; i++)
                        topGiupArr.Add(new JArray(giup[i].Nickname ?? "", giup[i].Points));
                }
            }

            JToken resultToken = JValue.CreateNull();
            if (rm != null && rm.LastRoundResult.HasValue)
            {
                var info = rm.LastRoundResult.Value;
                resultToken = new JObject
                {
                    ["won"] = info.Won,
                    ["reason"] = FormatReasonKey(info.Reason),
                    ["wins"] = info.Wins,
                    ["targetWins"] = info.TargetWins,
                    ["sessionGoalReached"] = info.SessionGoalReached
                };
            }

            return new JObject
            {
                ["phase"] = GameState.PhaseKey,
                ["wins"] = rm != null ? rm.Wins : 0,
                ["targetWins"] = rm != null ? rm.TargetWins : 10,
                ["floor"] = rm != null ? rm.Floor : 0,
                ["goalFloors"] = rm != null ? rm.GoalFloors : 100,
                ["baseHp"] = rm != null ? Mathf.RoundToInt(rm.BaseHp) : 100,
                ["baseMaxHp"] = rm != null ? Mathf.RoundToInt(rm.BaseMaxHp) : 100,
                ["lives"] = rm != null ? rm.Lives : 3,
                ["queueLength"] = rm != null ? rm.QueueLength : 0,
                ["queuePreview"] = previewArr,
                ["topPha"] = topPhaArr,
                ["topGiup"] = topGiupArr,
                ["result"] = resultToken
            };
        }

        static string FormatReasonKey(RoundEndReason reason)
        {
            switch (reason)
            {
                case RoundEndReason.GoalReached: return "goal_reached";
                case RoundEndReason.OutOfLives: return "out_of_lives";
                case RoundEndReason.BaseDestroyed: return "base_destroyed";
                default: return "unknown";
            }
        }

        async Task Send(JObject value)
        {
            var s = socket;
            if (s == null || s.State != WebSocketState.Open) return;
            var bytes = Encoding.UTF8.GetBytes(value.ToString(Newtonsoft.Json.Formatting.None));
            await sendLock.WaitAsync();
            try
            {
                if (s.State == WebSocketState.Open)
                {
                    await s.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
                }
            }
            catch (Exception e) { Debug.LogWarning($"[TikTool] Gửi thất bại: {e.Message}"); }
            finally { sendLock.Release(); }
        }

        void OnDestroy()
        {
            UnsubscribeEvents();
            cts?.Cancel();
            try { socket?.Abort(); } catch { }
        }
    }
}
