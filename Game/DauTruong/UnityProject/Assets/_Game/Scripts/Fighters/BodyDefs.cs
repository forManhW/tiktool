using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace DauTruong
{
    /// <summary>Một loại thân nhân vật: chiều cao, xương tay, tên clip hoạt ảnh. Chép từ models/fighters.json của bản web.</summary>
    public sealed class BodyDef
    {
        public string Kind;
        public float Height = 2f;
        public Regex Hide;
        public string Hand;
        public string Muzzle;
        public Dictionary<string, string[]> Clips;
        public Dictionary<string, string> Tint;   // tên vật liệu → "ranger" | "rangerDark" | "#rrggbb"
    }

    public static class BodyDefs
    {
        public static readonly BodyDef Base = new BodyDef
        {
            Kind = "base",
            Height = 2f,
            Hide = new Regex("^(1H_|2H_|Badge_Shield|Rectangle_Shield|Round_Shield|Spike_Shield|Barbarian_Round_Shield|Mug|Spellbook|Knife|Throwable)"),
            Hand = "handslot.r",
            Clips = new Dictionary<string, string[]>
            {
                { "idle", new[] { "Unarmed_Idle" } },
                { "run", new[] { "Running_A" } },
                { "air", new[] { "Jump_Idle" } },
                { "jump", new[] { "Jump_Full_Short" } },
                { "punch", new[] { "Unarmed_Melee_Attack_Punch_A", "Unarmed_Melee_Attack_Punch_B", "Unarmed_Melee_Attack_Kick" } },
                { "swordAttack", new[] { "1H_Melee_Attack_Slice_Diagonal", "1H_Melee_Attack_Chop", "1H_Melee_Attack_Slice_Horizontal" } },
                { "spin", new[] { "2H_Melee_Attack_Spinning" } },
                { "hit", new[] { "Hit_A", "Hit_B" } },
                { "death", new[] { "Death_A", "Death_B" } },
                { "cheer", new[] { "Cheer" } },
            },
        };

        public static readonly BodyDef Robot = new BodyDef
        {
            Kind = "robot",
            Height = 4.2f,
            Hand = "PalmI.R",
            Muzzle = "Head",
            Clips = new Dictionary<string, string[]>
            {
                { "idle", new[] { "Idle", "RobotArmature|Idle" } },
                { "run", new[] { "Run", "Walk", "RobotArmature|Run" } },
                { "air", new[] { "Jump", "RobotArmature|Jump", "RobotArmature|Jump_NoHeight" } },
                { "jump", new[] { "Jump", "RobotArmature|Jump" } },
                { "dance", new[] { "Dance", "RobotArmature|Dance" } },
                { "punch", new[] { "Punch", "Kick", "RobotArmature|Punch", "RobotArmature|Kick" } },
                { "swordAttack", new[] { "SwordSlash", "RobotArmature|SwordSlash" } },
                { "shoot", new[] { "Shoot", "RobotArmature|Shoot", "RobotArmature|Shoot_Big" } },
                { "hit", new[] { "HitRecieve_1", "HitRecieve_2", "RobotArmature|HitRecieve_1", "RobotArmature|HitRecieve_2" } },
                { "death", new[] { "Death", "RobotArmature|Death" } },
                { "cheer", new[] { "Yes", "Hello", "RobotArmature|Yes" } },
            },
        };

        /// <summary>Động tác chạy 1 lần. Số &gt; 0: ép chạy trong đúng số giây đó cho khớp nhịp đánh.</summary>
        public static readonly Dictionary<string, float> OneShot = new Dictionary<string, float>
        {
            { "punch", 0.5f }, { "swordAttack", 0.6f }, { "hit", 0.45f }, { "death", -1f },
            { "cheer", -1f }, { "jump", -1f }, { "shoot", 0.6f }, { "dance", -1f },
        };

        public static BodyDef For(string kind) => kind == "robot" ? Robot : Base;
    }
}
