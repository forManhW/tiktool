using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace DauTruong
{
    /// <summary>
    /// Phát video intro hiệu ứng lớn phủ trực tiếp lên sân đấu (5 slot độc lập chạy song song ở từng góc,
    /// KHÔNG dừng trận đấu, KHÔNG chờ hiệu ứng khác).
    /// Nếu cùng 1 chiêu bị gửi liên tiếp nhiều lần, slot đó tự xếp hàng và chiếu tiếp ngay khi video trước kết thúc.
    /// Đọc tự động file ở StreamingAssets/Intros/{action}.webm (ưu tiên alpha) hoặc .mp4 (tách phông xanh / nền đen bằng GPU shader).
    /// </summary>
    public class IntroOverlay : MonoBehaviour
    {
        public static IntroOverlay I { get; private set; }

        const int MaxQueuePerSlot = 4;

        sealed class SlotDef
        {
            public string Action;
            public Vector2 Anchor;
            public Vector2 Pivot;
            public Vector2 Pos;
            public Vector2 Size;
            public int DefaultMode;       // 0=Alpha(.webm), 1=ChromaGreen, 2=LumaBlack
            public float StartSec;
            public float EndSec;
            public float Speed;
            public float KeyThreshold;
            public float KeySmooth;
            public Vector4 EdgeFade;      // (L, R, B, T)
            public float Volume;
            public bool AudioOnly;        // chỉ phát tiếng của video, không hiện hình (hiệu ứng đã làm bằng 3D)
        }

        sealed class Slot
        {
            public SlotDef Def;
            public string FilePath;
            public int Mode;
            public VideoPlayer Player;
            public AudioSource Audio;
            public RenderTexture Rt;
            public RawImage Img;
            public Material Mat;
            public bool Playing;
            public bool ReadyShown;
            public bool PreparingStart;
            public int Queued;
            public float Elapsed;
            public float MaxWallDur;
            public int PlayCount;
        }

        static readonly SlotDef[] Defs =
        {
            // Lái robot không còn video: vòng triệu hồi + robot 3D rơi từ trời xuống (ArenaGame.RobotSummon)
            // Đóng băng: hình đã thay bằng bông tuyết + pha lê băng 3D (ArenaGame.SnowflakeSky), video chỉ còn để phát tiếng
            new SlotDef
            {
                Action = "freeze",
                Anchor = new Vector2(0f, 0.5f), Pivot = new Vector2(0f, 0.5f),
                Pos = new Vector2(-10f, -15f), Size = new Vector2(1127f, 634f),
                DefaultMode = 1, StartSec = 0.35f, EndSec = 3.55f, Speed = 1.35f,
                KeyThreshold = 0.13f, KeySmooth = 0.24f,
                EdgeFade = new Vector4(0f, 0.14f, 0.08f, 0.08f), Volume = 0.45f, AudioOnly = true,
            },
            // Dậm đất: hình đã thay bằng quái Orc 3D nhảy lên đập chùy (ArenaGame.OrcSlam), video chỉ còn để phát tiếng
            new SlotDef
            {
                Action = "shockwave",
                Anchor = new Vector2(1f, 0.5f), Pivot = new Vector2(1f, 0.5f),
                Pos = new Vector2(10f, -45f), Size = new Vector2(1151f, 648f),
                DefaultMode = 1, StartSec = 0.45f, EndSec = 3.55f, Speed = 1.35f,
                KeyThreshold = 0.13f, KeySmooth = 0.22f,
                EdgeFade = new Vector4(0.14f, 0f, 0.06f, 0.06f), Volume = 0.48f, AudioOnly = true,
            },
            // Ném bom không còn video: tốp máy bay 3D thật bay qua đảo (ArenaGame.BomberFlyby)
            // Gọi sét không còn video: mây giông và tia sét 3D thật trên đảo (ArenaGame.StormClouds)
        };

        readonly Dictionary<string, Slot> slots = new Dictionary<string, Slot>();
        RectTransform canvasRt;
        Shader overlayShader;

        void Awake()
        {
            I = this;
            overlayShader = GameAssets.I != null && GameAssets.I.introOverlayShader != null
                ? GameAssets.I.introOverlayShader
                : Shader.Find("DauTruong/IntroOverlay");
            BuildCanvas();
            BuildSlots();
        }

        void BuildCanvas()
        {
            var go = new GameObject("Intro_Overlay_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9; // Nằm ngay trên sân đấu 3D, ngay dưới HUD (sortingOrder 10) để Bảng Vinh Danh & Banner luôn rõ nét
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRt = (RectTransform)go.transform;
        }

        void BuildSlots()
        {
            string dir = Path.Combine(Application.streamingAssetsPath, "Intros");
            if (!Directory.Exists(dir))
            {
                Debug.Log($"[IntroOverlay] Chưa có thư mục {dir}, bỏ qua video intro.");
                return;
            }

            foreach (var def in Defs)
            {
                string webm = Path.Combine(dir, def.Action + ".webm");
                string mp4 = Path.Combine(dir, def.Action + ".mp4");
                string path = File.Exists(webm) ? webm : (File.Exists(mp4) ? mp4 : null);
                if (path == null) continue;

                int mode = path.EndsWith(".webm", StringComparison.OrdinalIgnoreCase) ? 0 : def.DefaultMode;
                var slot = CreateSlot(def, path, mode);
                slots[def.Action] = slot;
            }
            Debug.Log($"[IntroOverlay] Đã nạp {slots.Count}/{Defs.Length} video intro từ {dir}");
        }

        Slot CreateSlot(SlotDef def, string path, int mode)
        {
            var rt = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.name = "RT_Intro_" + def.Action;
            rt.Create();
            ClearRT(rt);

            var host = new GameObject("Intro_" + def.Action, typeof(RectTransform), typeof(RawImage), typeof(VideoPlayer), typeof(AudioSource));
            host.transform.SetParent(canvasRt, false);

            var rect = host.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = def.Anchor;
            rect.pivot = def.Pivot;
            rect.anchoredPosition = def.Pos;
            rect.sizeDelta = def.Size;

            var mat = overlayShader != null ? new Material(overlayShader) : null;
            if (mat != null)
            {
                mat.SetFloat("_Mode", mode);
                mat.SetFloat("_Opacity", 0f);
                mat.SetFloat("_KeyThreshold", def.KeyThreshold);
                mat.SetFloat("_KeySmooth", def.KeySmooth);
                mat.SetFloat("_Spill", 0.92f);
                mat.SetFloat("_MaskWatermark", mode == 0 ? 0f : 1f);
                mat.SetVector("_EdgeFade", def.EdgeFade);
            }

            var img = host.GetComponent<RawImage>();
            img.texture = rt;
            img.material = mat;
            img.raycastTarget = false;
            img.enabled = false;

            var audio = host.GetComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            audio.volume = def.Volume;

            var vp = host.GetComponent<VideoPlayer>();
            vp.playOnAwake = false;
            vp.isLooping = false;
            vp.skipOnDrop = true;
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = rt;
            vp.audioOutputMode = VideoAudioOutputMode.AudioSource;
            vp.SetTargetAudioSource(0, audio);
            vp.source = VideoSource.Url;
            vp.url = new Uri(path).AbsoluteUri;
            vp.playbackSpeed = def.Speed;

            var slot = new Slot
            {
                Def = def,
                FilePath = path,
                Mode = mode,
                Player = vp,
                Audio = audio,
                Rt = rt,
                Img = img,
                Mat = mat,
                MaxWallDur = Mathf.Max(0.6f, (def.EndSec - def.StartSec) / Mathf.Max(0.25f, def.Speed)),
            };

            vp.errorReceived += (_, msg) =>
            {
                Debug.LogWarning($"[IntroOverlay] Lỗi video {def.Action}: {msg}");
                FinishOrNext(slot);
            };
            vp.loopPointReached += _ =>
            {
                if (slot.Playing) FinishOrNext(slot);
            };
            vp.prepareCompleted += p =>
            {
                if (!slot.Playing)
                {
                    p.time = def.StartSec;
                    return;
                }
                if (slot.PreparingStart)
                {
                    slot.PreparingStart = false;
                    StartPreparedPlayback(slot);
                }
            };

            // Pre-warm sẵn bộ giải mã ngay khi vào game để lúc nổ chiêu chạy tức thì
            vp.Prepare();
            return slot;
        }

        /// <summary>
        /// Kích hoạt video intro cho action. Nếu chiêu này đang chiếu thì xếp hàng để hết video 1 tự chiếu tiếp video 2.
        /// Các chiêu khác nhau luôn chiếu song song độc lập.
        /// </summary>
        public bool Play(string action)
        {
            if (string.IsNullOrEmpty(action) || !slots.TryGetValue(action, out var slot)) return false;

            if (slot.Playing)
            {
                if (slot.Queued < MaxQueuePerSlot) slot.Queued++;
                return true;
            }

            BeginSlot(slot);
            return true;
        }

        public bool IsPlaying(string action) => slots.TryGetValue(action, out var s) && s.Playing;
        public int GetQueueCount(string action) => slots.TryGetValue(action, out var s) ? s.Queued : 0;
        public int GetPlayCount(string action) => slots.TryGetValue(action, out var s) ? s.PlayCount : 0;

        void BeginSlot(Slot slot)
        {
            slot.Playing = true;
            slot.ReadyShown = false;
            slot.Elapsed = 0f;
            slot.PlayCount++;
            ClearRT(slot.Rt);
            if (slot.Mat != null) slot.Mat.SetFloat("_Opacity", 0f);
            slot.Img.enabled = false;

            var vp = slot.Player;
            vp.playbackSpeed = slot.Def.Speed;
            if (vp.isPrepared)
            {
                slot.PreparingStart = false;
                StartPreparedPlayback(slot);
            }
            else
            {
                slot.PreparingStart = true;
                vp.Prepare();
            }
        }

        void StartPreparedPlayback(Slot slot)
        {
            var vp = slot.Player;
            vp.playbackSpeed = slot.Def.Speed;
            vp.time = slot.Def.StartSec;
            vp.Play();
        }

        void FinishOrNext(Slot slot)
        {
            slot.Player.Pause();
            if (slot.Queued > 0)
            {
                slot.Queued--;
                BeginSlot(slot);
                return;
            }

            slot.Playing = false;
            slot.ReadyShown = false;
            slot.PreparingStart = false;
            slot.Img.enabled = false;
            if (slot.Mat != null) slot.Mat.SetFloat("_Opacity", 0f);
            ClearRT(slot.Rt);
            // Tua sẵn về đầu đoạn cắt cho lần kích hoạt kế tiếp
            if (slot.Player.isPrepared) slot.Player.time = slot.Def.StartSec;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var kv in slots)
            {
                var s = kv.Value;
                if (!s.Playing) continue;
                if (s.PreparingStart)
                {
                    s.Elapsed += dt;
                    if (s.Elapsed > 2.5f) FinishOrNext(s); // phòng lỗi codec treo
                    continue;
                }

                var vp = s.Player;
                if (!s.ReadyShown)
                {
                    // Chờ khung hình đầu tiên ở đúng vùng startSec được giải mã để không chớp khung cũ
                    if (vp.frame >= 0 && vp.time >= s.Def.StartSec - 0.12)
                    {
                        s.ReadyShown = true;
                        s.Elapsed = 0f;
                        s.Img.enabled = !s.Def.AudioOnly;
                    }
                    else
                    {
                        s.Elapsed += dt;
                        if (s.Elapsed > 0.6f)
                        {
                            s.ReadyShown = true;
                            s.Elapsed = 0f;
                            s.Img.enabled = !s.Def.AudioOnly;
                        }
                        continue;
                    }
                }

                s.Elapsed += dt;
                float remainByTime = (float)((s.Def.EndSec - vp.time) / Mathf.Max(0.25f, s.Def.Speed));
                float remainByWall = s.MaxWallDur - s.Elapsed;
                float remain = Mathf.Min(remainByTime, remainByWall);

                if (vp.time >= s.Def.EndSec || s.Elapsed >= s.MaxWallDur + 0.35f)
                {
                    FinishOrNext(s);
                    continue;
                }

                // Mờ vào nhanh (0.12s) và tan mượt cuối đoạn (0.30s)
                float alphaIn = Mathf.Clamp01(s.Elapsed / 0.12f);
                float alphaOut = Mathf.Clamp01(remain / 0.30f);
                float op = Mathf.Min(alphaIn, alphaOut);
                if (s.Mat != null) s.Mat.SetFloat("_Opacity", op);
                else s.Img.color = new Color(1f, 1f, 1f, op);
            }
        }

        static void ClearRT(RenderTexture rt)
        {
            if (rt == null) return;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            GL.Clear(true, true, Color.clear);
            RenderTexture.active = prev;
        }

        void OnDestroy()
        {
            foreach (var kv in slots)
            {
                if (kv.Value.Rt != null) kv.Value.Rt.Release();
                if (kv.Value.Mat != null) Destroy(kv.Value.Mat);
            }
        }
    }
}
