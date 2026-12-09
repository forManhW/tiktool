using System;
using System.IO;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace DauTruong
{
    /// <summary>
    /// Kết nối Game Gateway của TikTool (ws://127.0.0.1:8765), cùng giao thức với sdk/tiktool-game.js:
    ///   gửi game_hello → nhận game_hello_ack → nhận game_action → trả command_result → gửi game_state (≤ 5 lần/giây).
    /// sessionId/token lấy từ dòng lệnh: --session &lt;id&gt; --token &lt;token&gt; [--ws &lt;url&gt;].
    /// Không có session thì chỉ chạy cảnh đảo trống (không có phím thử, mọi lệnh phải đến từ TikTool). Chép từ Đại Chiến Xanh Đỏ, đổi id game và trạng thái gửi đi.
    /// </summary>
    public class TikToolSource : MonoBehaviour
    {
        public const string GameId = "dau-truong";

        [Header("Chỉ dùng khi chạy trong Unity Editor (copy từ Game URL của TikTool)")]
        public string editorSessionId;
        public string editorToken;
        public string editorWsUrl = "ws://127.0.0.1:8765";

        public static string Status { get; private set; } = "demo";

        string sessionId, token, wsUrl = "ws://127.0.0.1:8765";
        ClientWebSocket socket;
        CancellationTokenSource cts;
        readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1);
        bool authenticated;
        float nextStateAt;

        void Start()
        {
            ParseArgs();
            if (string.IsNullOrEmpty(sessionId) || string.IsNullOrEmpty(token))
            {
                Status = "demo";
                Debug.Log("[TikTool] Không có --session/--token: không kết nối TikTool.");
                return;
            }
            cts = new CancellationTokenSource();
            _ = RunLoop(cts.Token);
        }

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
                Status = "connecting";
                socket = new ClientWebSocket();
                int? closeCode = null;
                try
                {
                    await socket.ConnectAsync(new Uri(wsUrl), ct);
                    await Send(new JObject { ["type"] = "game_hello", ["gameId"] = GameId, ["sessionId"] = sessionId, ["token"] = token, ["role"] = "game" });
                    await ReceiveLoop(ct);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception e) { Debug.LogWarning($"[TikTool] Mất kết nối: {e.Message}"); }

                authenticated = false;
                if (socket.CloseStatus.HasValue) closeCode = (int)socket.CloseStatus.Value;
                socket.Dispose();
                socket = null;

                if (closeCode == 4003) { Status = "unauthorized"; Debug.LogError("[TikTool] Token không hợp lệ (4003). Bấm Start Game lại trong TikTool."); break; }
                Status = closeCode == 4009 ? "duplicate_game" : "reconnecting";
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
                    // Unity chạy phần tiếp theo của await trên luồng chính, nên gọi luật chơi trực tiếp được.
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
                    Status = "connected";
                    Debug.Log("[TikTool] Đã kết nối.");
                    nextStateAt = 0f;
                    if (ArenaGame.I != null) ArenaGame.I.StateDirty = true;
                    break;
                case "game_action":
                    HandleAction(msg);
                    break;
            }
        }

        static float? Num(JToken t)
        {
            if (t == null || t.Type == JTokenType.Null) return null;
            try { return t.Value<float>(); } catch { return null; }
        }

        void HandleAction(JObject msg)
        {
            string commandId = (string)msg["id"];
            var p = msg["params"] as JObject;
            var source = msg["source"] as JObject;
            var user = source?["user"] as JObject;

            var viewer = user == null ? null : new ViewerInfo
            {
                Id = (string)user["id"] ?? (string)user["userId"] ?? (string)user["uniqueId"] ?? (string)user["nickname"],
                Nickname = (string)user["nickname"] ?? (string)user["uniqueId"] ?? (string)user["username"],
                AvatarUrl = (string)user["avatarUrl"],
            };
            var ap = new ActionParams { Amount = Num(p?["amount"]), Seconds = Num(p?["seconds"]) };

            (bool ok, string error) result;
            try { result = ArenaGame.I != null ? ArenaGame.I.HandleAction((string)msg["action"], ap, viewer) : (false, "Game chưa sẵn sàng"); }
            catch (Exception e) { Debug.LogException(e); result = (false, e.Message); }

            _ = Send(new JObject
            {
                ["type"] = "command_result",
                ["commandId"] = commandId,
                ["status"] = result.ok ? "success" : "failed",
                ["error"] = result.ok ? null : (result.error ?? "Action unavailable"),
                ["executedAt"] = DateTime.UtcNow.ToString("o"),
            });
        }

        void Update()
        {
            if (!authenticated || ArenaGame.I == null) return;
            bool dirty = ArenaGame.I.StateDirty;
            if (Time.unscaledTime >= nextStateAt && (dirty || Time.unscaledTime - nextStateAt > 2f))
            {
                ArenaGame.I.StateDirty = false;
                nextStateAt = Time.unscaledTime + 0.2f;
                _ = Send(new JObject { ["type"] = "game_state", ["state"] = BuildState() });
            }
        }

        // Giống getState() của bản web: số người còn trên đảo + top 5 theo Sống.
        static JObject BuildState()
        {
            var g = ArenaGame.I;
            var top = new JArray(g.Top(3).Select(f => new JArray(f.Name, f.Wins, f.Deaths)));
            return new JObject { ["alive"] = g.AliveCount, ["top"] = top };
        }

        async Task Send(JObject value)
        {
            var s = socket;
            if (s == null || s.State != WebSocketState.Open) return;
            var bytes = Encoding.UTF8.GetBytes(value.ToString(Newtonsoft.Json.Formatting.None));
            await sendLock.WaitAsync();
            try { await s.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None); }
            catch (Exception e) { Debug.LogWarning($"[TikTool] Gửi thất bại: {e.Message}"); }
            finally { sendLock.Release(); }
        }

        void OnDestroy()
        {
            cts?.Cancel();
            try { socket?.Abort(); } catch { }
        }
    }
}
