using System.Collections.Generic;
using UnityEngine;

namespace DauTruong
{
    /// <summary>Thông số chơi, chép đúng từ CFG trong game.js (bản web).</summary>
    public static class Cfg
    {
        public const int MaxFighters = 40;
        public const float BaseHp = 900f;
        public const float Speed = 3.2f;
        public const float Reach = 1.35f;
        public static readonly Vector2 PunchDamage = new Vector2(7f, 12f);
        public const float PunchKnockback = 3.5f;   // lực văng gốc, máu càng thấp văng càng xa
        public const float CritChance = 0.12f;
        public static readonly Vector2 AttackCooldown = new Vector2(0.55f, 0.95f);
        public const float EdgeMargin = 1.6f;      // võ sĩ tự tránh mép đảo trong khoảng này
        public const float IceFistFreeze = 1.6f;   // nắm đấm băng: số giây đóng băng người bị đấm
        public const float IceFistImmune = 0f;    // không miễn: vừa tan băng mà bị đấm tiếp là đóng băng lại ngay (cú nào trúng cũng băng). Trước 10/12 là 2,2 giây.   // sau khi tan băng được miễn đóng băng thêm chừng này giây (tránh bị khóa mãi)

        public static readonly Dictionary<string, float> Durations = new Dictionary<string, float>
        {
            { "sword", 20f }, { "giant", 20f }, { "invincible", 10f },
            { "robot", 20f }, { "spin", 6f }, { "fire", 15f }, { "ice", 15f }, { "freeze", 4f },
        };

        public static readonly string[] BotNames =
        {
            "Tèo", "Tí", "Sửu", "Dần", "Mão", "Bin", "Bon", "Mít", "Xoài", "Ổi", "Chuối", "Bưởi",
            "Cún", "Mèo", "Gấu", "Hổ Báo", "Bé Na", "Tý Quậy", "Đô Vật", "Lực Sĩ", "Võ Sư", "Cao Thủ",
        };

        public static readonly string[] BuffKeys = { "sword", "giant", "invincible", "robot", "spin", "fire", "ice", "frozen" };

        public static readonly Dictionary<string, string> BuffLabel = new Dictionary<string, string>
        {
            { "sword", "kiếm" }, { "giant", "khổng lồ" }, { "invincible", "bất tử" },
            { "robot", "robot" }, { "spin", "lốc xoáy" }, { "fire", "đấm lửa" }, { "ice", "đấm băng" }, { "frozen", "đóng băng" },
        };

        // Chữ ngắn hiện trên đầu thay cho emoji.
        public static readonly Dictionary<string, string> BuffTag = new Dictionary<string, string>
        {
            { "sword", "<color=#bfe3ff>KIẾM</color>" }, { "giant", "<color=#fff1d6>TO</color>" },
            { "invincible", "<color=#ffd84a>BẤT TỬ</color>" },
            { "robot", "<color=#2ef2ff>ROBOT</color>" }, { "spin", "<color=#d8f6ff>XOÁY</color>" },
            { "fire", "<color=#ff8a1a>LỬA</color>" }, { "ice", "<color=#9fe8ff>ĐẤM BĂNG</color>" }, { "frozen", "<color=#bfefff>BĂNG</color>" },
        };
    }

    public static class Rnd
    {
        public static float Range(float a, float b) => Random.Range(a, b);
        public static float Range(Vector2 v) => Random.Range(v.x, v.y);
        public static T Pick<T>(IList<T> list) => list[Random.Range(0, list.Count)];
        public static bool Chance(float p) => Random.value < p;

        public static Color Hex(uint h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);
    }
}
