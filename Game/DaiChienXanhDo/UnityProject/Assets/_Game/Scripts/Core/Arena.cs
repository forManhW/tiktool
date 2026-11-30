using UnityEngine;

namespace DaiChienXanhDo
{
    /// <summary>
    /// Hình học sân đấu. Camera nhìn theo trục +Z nên trên màn hình:
    /// Lõi Xanh (-X,-Z) ở góc dưới bên trái, Lõi Đỏ (+X,+Z) ở góc trên bên phải.
    /// Chỗ đi được: MỘT làn thẳng nối 2 lâu đài (theo đường chéo) + sân tròn quanh mỗi lâu đài.
    /// Phần còn lại của ô vuông là rừng/đá trang trí, lính không bước vào.
    /// </summary>
    public static class Arena
    {
        public const float HalfSize = 28f;      // ô vuông bao ngoài 56 x 56
        public const float CoreOffset = 22f;
        public const float LaneHalfWidth = 7.5f; // làn rộng 15m
        public const float BaseRadius = 10.5f;   // sân tròn quanh lâu đài

        /// <summary>Hướng làn: từ Lõi Xanh sang Lõi Đỏ.</summary>
        public static readonly Vector3 LaneDir = new Vector3(1f, 0f, 1f).normalized;
        /// <summary>Hướng ngang làn (chỉ về góc trên bên trái màn hình).</summary>
        public static readonly Vector3 LaneAcross = new Vector3(-1f, 0f, 1f).normalized;
        /// <summary>Khoảng cách từ giữa sân tới mỗi lâu đài theo trục làn.</summary>
        public static readonly float CoreAlong = CoreOffset * Mathf.Sqrt(2f);

        public static Vector3 CorePosition(Team team) =>
            team == Team.Blue ? new Vector3(-CoreOffset, 0f, -CoreOffset) : new Vector3(CoreOffset, 0f, CoreOffset);

        public static float Along(Vector3 p) => p.x * LaneDir.x + p.z * LaneDir.z;
        public static float Across(Vector3 p) => p.x * LaneAcross.x + p.z * LaneAcross.z;

        /// <summary>Điểm có nằm trên chỗ đi được (làn hoặc sân lâu đài) không.</summary>
        public static bool OnField(Vector3 p)
        {
            if (Mathf.Abs(p.x) > HalfSize || Mathf.Abs(p.z) > HalfSize) return false;
            if (Mathf.Abs(Across(p)) <= LaneHalfWidth && Mathf.Abs(Along(p)) <= CoreAlong) return true;
            return InBase(p, Team.Blue) || InBase(p, Team.Red);
        }

        static bool InBase(Vector3 p, Team team)
        {
            var d = p - CorePosition(team); d.y = 0f;
            return d.sqrMagnitude <= BaseRadius * BaseRadius;
        }

        /// <summary>Kéo một điểm về chỗ đi được gần nhất (làn hoặc sân lâu đài).</summary>
        public static Vector3 Clamp(Vector3 p)
        {
            var q = new Vector3(Mathf.Clamp(p.x, -HalfSize, HalfSize), p.y, Mathf.Clamp(p.z, -HalfSize, HalfSize));
            if (OnField(q)) return q;

            float along = Mathf.Clamp(Along(q), -CoreAlong, CoreAlong);
            float across = Mathf.Clamp(Across(q), -LaneHalfWidth, LaneHalfWidth);
            Vector3 best = LaneDir * along + LaneAcross * across;
            best.y = p.y;
            float bestD = (best - q).sqrMagnitude;
            foreach (Team team in new[] { Team.Blue, Team.Red })
            {
                Vector3 c = CorePosition(team);
                Vector3 d = q - c; d.y = 0f;
                if (d.sqrMagnitude < 0.0001f) continue;
                Vector3 edge = c + d.normalized * BaseRadius;
                edge = new Vector3(Mathf.Clamp(edge.x, -HalfSize, HalfSize), p.y, Mathf.Clamp(edge.z, -HalfSize, HalfSize));
                float dd = (edge - q).sqrMagnitude;
                if (dd < bestD) { best = edge; bestD = dd; }
            }
            return best;
        }

        /// <summary>Điểm ngẫu nhiên trên làn. spread (0..1) = phần chiều dài làn tính từ giữa sân.</summary>
        public static Vector3 RandomPointOnLane(float spread = 1f, float margin = 1f)
        {
            float halfLen = CoreAlong * Mathf.Clamp01(spread);
            float halfWide = Mathf.Max(0.5f, LaneHalfWidth - margin);
            return LaneDir * Random.Range(-halfLen, halfLen) + LaneAcross * Random.Range(-halfWide, halfWide);
        }

        /// <summary>Điểm ngẫu nhiên trên nửa làn của một phe (nửa sân chia theo đường chéo x+z=0).</summary>
        public static Vector3 RandomPointOnHalf(Team team)
        {
            float along = Random.Range(2f, CoreAlong - 4f) * (team == Team.Blue ? -1f : 1f);
            return LaneDir * along + LaneAcross * Random.Range(-LaneHalfWidth + 1f, LaneHalfWidth - 1f);
        }
    }
}
