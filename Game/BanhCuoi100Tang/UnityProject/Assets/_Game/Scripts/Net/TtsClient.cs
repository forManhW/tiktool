using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Client gọi giọng loa làng Piper TTS cục bộ của TikTool (POST /api/tts { text } -> audio/wav).
    /// Tự động đọc mẫu câu từ thong_bao_tts.json (nếu có), im lặng bỏ qua nếu TTS không khả dụng.
    /// Chỉ đọc cho hiệu ứng bậc >= 5 (hoặc sự kiện ván) khi GameSettings.Current.ttsEnabled == true.
    /// </summary>
    public class TtsClient : MonoBehaviour
    {
        public static TtsClient I { get; private set; }

        const int MaxPendingLines = 3;
        const float RequestTimeoutSec = 4f;

        string apiBaseUrl = "http://127.0.0.1:3090";
        readonly Queue<string> pendingLines = new Queue<string>();
        readonly Dictionary<string, string[]> templates = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        AudioSource audioSource;
        bool isProcessing;
        bool ttsUnavailable;
        float retryAfterUnscaledTime;

        void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }
            I = this;

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            ParseArgs();
            LoadTemplates();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void ParseArgs()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--api" && !string.IsNullOrWhiteSpace(args[i + 1]))
                {
                    apiBaseUrl = args[i + 1].TrimEnd('/');
                }
            }
            string envUrl = Environment.GetEnvironmentVariable("TIKTOOL_API_URL");
            if (!string.IsNullOrWhiteSpace(envUrl))
            {
                apiBaseUrl = envUrl.TrimEnd('/');
            }
        }

        void LoadTemplates()
        {
            templates.Clear();
            string[] candidates =
            {
                Path.Combine(Application.dataPath, "..", "thong_bao_tts.json"),
                Path.Combine(Application.dataPath, "..", "..", "thong_bao_tts.json"),
                Path.Combine(Application.dataPath, "_Game", "Resources", "thong_bao_tts.json"),
                Path.Combine(Application.streamingAssetsPath, "thong_bao_tts.json"),
            };

            foreach (string path in candidates)
            {
                try
                {
                    string full = Path.GetFullPath(path);
                    if (!File.Exists(full)) continue;
                    var root = JObject.Parse(File.ReadAllText(full, Encoding.UTF8));
                    foreach (var prop in root.Properties())
                    {
                        if (prop.Value is JArray arr && arr.Count > 0)
                        {
                            var list = new List<string>(arr.Count);
                            foreach (var token in arr)
                            {
                                string s = token?.ToString();
                                if (!string.IsNullOrWhiteSpace(s)) list.Add(s);
                            }
                            if (list.Count > 0) templates[prop.Name] = list.ToArray();
                        }
                    }
                    if (templates.Count > 0) return;
                }
                catch
                {
                    // Bỏ qua lỗi đọc file, dùng mẫu dự phòng
                }
            }

            // Mẫu dự phòng cho 3 hiệu ứng cốt lõi & sự kiện ván nếu không tìm thấy file json
            templates["pha_tru_tang"] = new[] { "{ten} đập vỡ {n} tầng bánh!" };
            templates["pha_quat_tran"] = new[] { "{ten} bật quạt trần số 5 vù vù!" };
            templates["giup_cong_tang"] = new[] { "{ten} xây thêm {n} tầng bánh!" };
            templates["win"] = new[] { "Ting! Đủ tầng, cộng một Win!" };
            templates["base_broken"] = new[] { "Vỡ đế rồi! Trừ một Win." };
            templates["negative_win"] = new[] { "Win đang âm, bếp vẫn đỏ lửa!" };
        }

        public void SpeakEffect(string effectId, int tier, string userName, int amount = 1)
        {
            if (tier < 5) return;
            if (!IsEnabled()) return;

            string line = FormatTemplate(effectId, userName, amount);
            if (!string.IsNullOrWhiteSpace(line))
            {
                EnqueueLine(line);
            }
        }

        public void SpeakEvent(string eventKey, string userName = "", int amount = 1)
        {
            if (!IsEnabled()) return;
            string line = FormatTemplate(eventKey, userName, amount);
            if (!string.IsNullOrWhiteSpace(line))
            {
                EnqueueLine(line);
            }
        }

        public void SpeakRaw(string text)
        {
            if (!IsEnabled() || string.IsNullOrWhiteSpace(text)) return;
            EnqueueLine(text.Trim());
        }

        public void ClearPending()
        {
            pendingLines.Clear();
        }

        bool IsEnabled()
        {
            var s = GameSettings.Current;
            if (s == null || !s.ttsEnabled) return false;
            if (ttsUnavailable && Time.unscaledTime < retryAfterUnscaledTime) return false;
            return true;
        }

        string FormatTemplate(string key, string userName, int amount)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (!templates.TryGetValue(key, out var options) || options == null || options.Length == 0)
                return null;

            string tpl = options[UnityEngine.Random.Range(0, options.Length)];
            string cleanUser = string.IsNullOrWhiteSpace(userName) ? "Dân Làng" : userName.Trim();
            if (cleanUser.Length > 24) cleanUser = cleanUser.Substring(0, 24);

            return tpl
                .Replace("{ten}", cleanUser)
                .Replace("{n}", Mathf.Max(1, amount).ToString());
        }

        void EnqueueLine(string line)
        {
            while (pendingLines.Count >= MaxPendingLines)
            {
                pendingLines.Dequeue();
            }
            pendingLines.Enqueue(line);

            if (!isProcessing && isActiveAndEnabled)
            {
                StartCoroutine(ProcessQueue());
            }
        }

        IEnumerator ProcessQueue()
        {
            isProcessing = true;
            while (pendingLines.Count > 0)
            {
                if (!IsEnabled())
                {
                    pendingLines.Clear();
                    break;
                }

                string line = pendingLines.Dequeue();
                yield return FetchAndPlay(line);
            }
            isProcessing = false;
        }

        IEnumerator FetchAndPlay(string text)
        {
            string url = apiBaseUrl + "/api/tts";
            string json = new JObject { ["text"] = text }.ToString(Newtonsoft.Json.Formatting.None);
            byte[] bodyBytes = Encoding.UTF8.GetBytes(json);

            using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(bodyBytes);
                req.downloadHandler = new DownloadHandlerAudioClip(url, AudioType.WAV);
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = Mathf.CeilToInt(RequestTimeoutSec);

                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success || req.responseCode != 200)
                {
                    // TTS không khả dụng -> im lặng bỏ qua và thử lại sau 30 giây
                    ttsUnavailable = true;
                    retryAfterUnscaledTime = Time.unscaledTime + 30f;
                    yield break;
                }

                ttsUnavailable = false;
                AudioClip clip = null;
                try
                {
                    clip = DownloadHandlerAudioClip.GetContent(req);
                }
                catch
                {
                    yield break;
                }

                if (clip != null && audioSource != null && IsEnabled())
                {
                    float vol = GameSettings.Current != null ? Mathf.Clamp01(GameSettings.Current.sfxVolume) : 0.85f;
                    audioSource.volume = vol;
                    audioSource.clip = clip;
                    audioSource.Play();

                    float wait = Mathf.Clamp(clip.length, 0.2f, 8f);
                    float elapsed = 0f;
                    while (elapsed < wait && audioSource != null && audioSource.isPlaying)
                    {
                        elapsed += Time.unscaledDeltaTime;
                        yield return null;
                    }
                    if (audioSource != null) audioSource.clip = null;
                    Destroy(clip);
                }
            }
        }
    }
}
