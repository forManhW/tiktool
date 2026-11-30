using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhCuoi100Tang.UI
{
    /// <summary>
    /// Bảng màu kẹo ngọt cho Bánh Cưới 100 Tầng, sprite bo góc 9-slice tạo tại runtime (có cache),
    /// tra cứu icon/popup theo ID và định dạng chữ tiếng Việt.
    /// </summary>
    public static class UIStyleHelper
    {
        // Bảng màu kẹo ngọt + 2 phe Trái (Giúp) / Phải (Phá)
        public static readonly Color CandyPink = new Color32(0xFF, 0x8F, 0xB1, 0xFF);      // #FF8FB1
        public static readonly Color CandyVanilla = new Color32(0xFF, 0xF4, 0xD6, 0xFF);   // #FFF4D6
        public static readonly Color CandyMatcha = new Color32(0x8B, 0xC3, 0x4A, 0xFF);    // #8BC34A
        public static readonly Color CandyChoco = new Color32(0x6D, 0x4C, 0x41, 0xFF);     // #6D4C41
        public static readonly Color GoldAccent = new Color32(0xFF, 0xD4, 0x3B, 0xFF);     // #FFD43B

        public static readonly Color HelpGreen = new Color32(0x2E, 0xCC, 0x71, 0xFF);      // #2ECC71
        public static readonly Color HelpDark = new Color32(0x11, 0x4B, 0x2F, 0xEB);
        public static readonly Color SabotageRed = new Color32(0xFF, 0x47, 0x57, 0xFF);    // #FF4757
        public static readonly Color SabotageOrange = new Color32(0xFF, 0x7F, 0x50, 0xFF); // #FF7F50
        public static readonly Color SabotageDark = new Color32(0x5B, 0x13, 0x1F, 0xEB);

        public static readonly Color PanelDark = new Color32(0x1B, 0x14, 0x26, 0xDB);
        public static readonly Color PanelDeep = new Color32(0x12, 0x0D, 0x1C, 0xF0);
        public static readonly Color PanelBorder = new Color32(0xFF, 0xF4, 0xD6, 0x55);

        public static readonly Color TextPrimary = new Color32(0xFF, 0xFC, 0xF5, 0xFF);
        public static readonly Color TextMuted = new Color32(0xD8, 0xCE, 0xE6, 0xD9);

        public static readonly Color HpHigh = new Color32(0x2E, 0xCC, 0x71, 0xFF);
        public static readonly Color HpMid = new Color32(0xFF, 0xC3, 0x12, 0xFF);
        public static readonly Color HpLow = new Color32(0xFF, 0x38, 0x38, 0xFF);

        public static readonly Color StatusConnected = new Color32(0x22, 0xC5, 0x5E, 0xFF);
        public static readonly Color StatusDemo = new Color32(0x38, 0xBD, 0xF8, 0xFF);
        public static readonly Color StatusWarn = new Color32(0xF5, 0x9E, 0x0B, 0xFF);
        public static readonly Color StatusError = new Color32(0xFF, 0x2B, 0x2B, 0xFF);

        public static event Action OnSettingsSaved;
        public static void NotifySettingsSaved() => OnSettingsSaved?.Invoke();

        static readonly Dictionary<long, Sprite> roundedRectCache = new Dictionary<long, Sprite>();
        static Sprite circleSprite;
        static Sprite whiteSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            roundedRectCache.Clear();
            circleSprite = null;
            whiteSprite = null;
            OnSettingsSaved = null;
        }

        public static Color GetSideColor(EffectSide side) => side == EffectSide.Help ? HelpGreen : SabotageRed;

        public static Color GetSideDarkColor(EffectSide side) => side == EffectSide.Help ? HelpDark : SabotageDark;

        public static Color GetHpColor(float ratio)
        {
            if (ratio >= 0.55f) return HpHigh;
            if (ratio >= 0.35f) return HpMid;
            return HpLow;
        }

        public static Color GetQueueHeatColor(int totalCount)
        {
            if (totalCount >= 100) return SabotageRed;
            if (totalCount >= 50) return SabotageOrange;
            if (totalCount >= 20) return GoldAccent;
            return CandyVanilla;
        }

        public static Color GetConnectionStatusColor(string status)
        {
            if (string.IsNullOrEmpty(status)) return StatusDemo;
            switch (status)
            {
                case "connected": return StatusConnected;
                case "demo": return StatusDemo;
                case "connecting":
                case "reconnecting": return StatusWarn;
                case "unauthorized":
                case "duplicate_game": return StatusError;
                default: return TextMuted;
            }
        }

        public static string FormatWinText(int wins, int targetWins)
        {
            return targetWins > 0 ? $"WIN {wins} / {targetWins}" : $"WIN {wins}";
        }

        public static string FormatFloorText(int floor, int goalFloors)
        {
            int safeGoal = Mathf.Max(1, goalFloors);
            return $"Tầng {floor} / {safeGoal}";
        }

        public static string FormatDeltaBadge(int floorDelta, float baseHpDelta)
        {
            if (floorDelta != 0 && Mathf.Abs(baseHpDelta) >= 0.5f)
            {
                string f = floorDelta > 0 ? $"+{floorDelta} TẦNG" : $"{floorDelta} TẦNG";
                int hp = Mathf.RoundToInt(baseHpDelta);
                string h = hp > 0 ? $"+{hp} HP ĐẾ" : $"{hp} HP ĐẾ";
                return $"{f} • {h}";
            }
            if (floorDelta != 0)
            {
                return floorDelta > 0 ? $"+{floorDelta} TẦNG" : $"{floorDelta} TẦNG";
            }
            if (Mathf.Abs(baseHpDelta) >= 0.5f)
            {
                int hp = Mathf.RoundToInt(baseHpDelta);
                return hp > 0 ? $"+{hp} HP ĐẾ" : $"{hp} HP ĐẾ";
            }
            return string.Empty;
        }

        public static string TruncateName(string name, int maxLen = 16)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Khách làng";
            string trimmed = name.Trim();
            if (trimmed.Length <= maxLen) return trimmed;
            return trimmed.Substring(0, maxLen - 1) + "…";
        }

        public static Sprite GetWhiteSprite()
        {
            if (whiteSprite != null) return whiteSprite;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                name = "UI_White_4x4",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var px = new Color32[16];
            var w = new Color32(255, 255, 255, 255);
            for (int i = 0; i < px.Length; i++) px[i] = w;
            tex.SetPixels32(px);
            tex.Apply(false, true);
            whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
            whiteSprite.hideFlags = HideFlags.DontSave;
            return whiteSprite;
        }

        public static Sprite GetCircleSprite()
        {
            if (circleSprite != null) return circleSprite;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                name = "UI_Circle_64",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var px = new Color32[n * n];
            float r = n * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                    byte a = (byte)(Mathf.Clamp01((r - d) / 1.25f) * 255f);
                    px[y * n + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            circleSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            circleSprite.hideFlags = HideFlags.DontSave;
            return circleSprite;
        }

        public static Sprite GetRoundedRectSprite(int radius = 16, int size = 64)
        {
            size = Mathf.Clamp(size, 16, 256);
            radius = Mathf.Clamp(radius, 2, size / 2 - 2);
            long key = ((long)size << 16) | (uint)radius;
            if (roundedRectCache.TryGetValue(key, out var cached) && cached != null) return cached;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"UI_RoundedRect_{size}_r{radius}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var px = new Color32[size * size];
            float half = size * 0.5f;
            float inner = half - radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - half) - inner);
                    float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - half) - inner);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = (byte)(Mathf.Clamp01((radius - dist) / 1.25f) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);

            var border = new Vector4(radius, radius, radius, radius);
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sp.hideFlags = HideFlags.DontSave;
            roundedRectCache[key] = sp;
            return sp;
        }
    }

    [Serializable]
    public struct SpriteLookupEntry
    {
        public string key;
        public Sprite sprite;
    }

    public static class SpriteLookupUtil
    {
        public static Sprite Find(SpriteLookupEntry[] entries, string key)
        {
            if (entries == null || string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < entries.Length; i++)
            {
                if (string.Equals(entries[i].key, key, StringComparison.OrdinalIgnoreCase))
                    return entries[i].sprite;
            }
            return null;
        }
    }
}
