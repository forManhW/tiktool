using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace BanhCuoi100Tang.UI
{
    /// <summary>
    /// Tải bất đồng bộ và cache avatar người xem TikTok (có tự đổi .webp -> .jpeg cho Unity).
    /// </summary>
    public class AvatarCache : MonoBehaviour
    {
        const int MaxCached = 64;

        static AvatarCache inst;
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, List<Action<Texture2D>>> waiting = new Dictionary<string, List<Action<Texture2D>>>();
        static readonly Queue<string> order = new Queue<string>();
        static Sprite circleSprite;
        static Sprite ringSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            inst = null;
            cache.Clear();
            waiting.Clear();
            order.Clear();
            circleSprite = null;
            ringSprite = null;
        }

        static AvatarCache Instance
        {
            get
            {
                if (inst == null)
                {
                    var go = new GameObject("AvatarCache");
                    DontDestroyOnLoad(go);
                    inst = go.AddComponent<AvatarCache>();
                }
                return inst;
            }
        }

        public static void Get(string url, Action<Texture2D> done)
        {
            if (string.IsNullOrEmpty(url) || !(url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)))
            {
                done?.Invoke(null);
                return;
            }
            if (cache.TryGetValue(url, out var tex))
            {
                done?.Invoke(tex);
                return;
            }
            if (waiting.TryGetValue(url, out var list))
            {
                list.Add(done);
                return;
            }
            waiting[url] = new List<Action<Texture2D>> { done };
            Instance.StartCoroutine(Instance.Load(url));
        }

        IEnumerator Load(string url)
        {
            Texture2D tex = null;
            bool transient = false;
            var candidates = new List<string>(2);
            string jpeg = WebpToJpeg(url);
            if (jpeg != null) candidates.Add(jpeg);
            candidates.Add(url);

            foreach (var u in candidates)
            {
                using (var req = UnityWebRequestTexture.GetTexture(u, true))
                {
                    req.timeout = 6;
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        try { tex = DownloadHandlerTexture.GetContent(req); }
                        catch { tex = null; }
                        if (tex != null && tex.width > 8) break;
                        tex = null;
                    }
                    else if (req.result == UnityWebRequest.Result.ConnectionError || req.responseCode == 0 || req.responseCode >= 500)
                    {
                        transient = true;
                    }
                }
            }

            if (tex != null || !transient)
            {
                cache[url] = tex;
                order.Enqueue(url);
            }

            while (order.Count > MaxCached)
            {
                string old = order.Dequeue();
                if (cache.TryGetValue(old, out var t) && t != null) Destroy(t);
                cache.Remove(old);
            }

            if (waiting.TryGetValue(url, out var list))
            {
                waiting.Remove(url);
                foreach (var cb in list)
                {
                    try { cb?.Invoke(tex); }
                    catch (Exception e) { Debug.LogException(e); }
                }
            }
        }

        static string WebpToJpeg(string url)
        {
            int q = url.IndexOf('?');
            string path = q >= 0 ? url.Substring(0, q) : url;
            string query = q >= 0 ? url.Substring(q) : string.Empty;
            if (path.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
                return path.Substring(0, path.Length - 5) + ".jpeg" + query;
            if (query.IndexOf("format=webp", StringComparison.OrdinalIgnoreCase) >= 0)
                return path + query.Replace("format=webp", "format=jpeg");
            return null;
        }

        public static RawImage BuildWidget(Transform parent, string name, float size, Color ring, out GameObject root)
        {
            EnsureSprites();
            root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(size, size);

            var maskGo = new GameObject("Mask", typeof(RectTransform));
            maskGo.transform.SetParent(root.transform, false);
            var mrt = (RectTransform)maskGo.transform;
            mrt.anchorMin = Vector2.zero;
            mrt.anchorMax = Vector2.one;
            mrt.offsetMin = Vector2.one * (size * 0.06f);
            mrt.offsetMax = -Vector2.one * (size * 0.06f);
            var maskImg = maskGo.AddComponent<Image>();
            maskImg.sprite = circleSprite;
            maskImg.raycastTarget = false;
            maskGo.AddComponent<Mask>().showMaskGraphic = false;

            var picGo = new GameObject("Picture", typeof(RectTransform));
            picGo.transform.SetParent(maskGo.transform, false);
            var prt = (RectTransform)picGo.transform;
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.one;
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;
            var pic = picGo.AddComponent<RawImage>();
            pic.raycastTarget = false;

            var ringGo = new GameObject("Ring", typeof(RectTransform));
            ringGo.transform.SetParent(root.transform, false);
            var rrt = (RectTransform)ringGo.transform;
            rrt.anchorMin = Vector2.zero;
            rrt.anchorMax = Vector2.one;
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;
            var ringImg = ringGo.AddComponent<Image>();
            ringImg.sprite = ringSprite;
            ringImg.color = ring;
            ringImg.raycastTarget = false;

            root.SetActive(false);
            return pic;
        }

        public static void SetRingColor(GameObject root, Color color)
        {
            if (root == null) return;
            var ring = root.transform.Find("Ring");
            if (ring != null && ring.TryGetComponent<Image>(out var img)) img.color = color;
        }

        static void EnsureSprites()
        {
            if (circleSprite != null) return;
            circleSprite = MakeCircle(128, 0f);
            ringSprite = MakeCircle(128, 0.84f);
        }

        static Sprite MakeCircle(int n, float inner)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var px = new Color32[n * n];
            float r = n * 0.5f;
            const float edge = 1.2f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                    float a = Mathf.Clamp01((r - d) / edge);
                    if (inner > 0f) a *= Mathf.Clamp01((d - r * inner) / edge);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            sp.hideFlags = HideFlags.DontSave;
            return sp;
        }
    }
}
