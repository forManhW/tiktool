using System;
using System.Collections.Generic;
using UnityEngine;

namespace DauTruong
{
    [Serializable]
    public struct Obstacle
    {
        public float x, z, r;
    }

    /// <summary>
    /// Mặt đất đảo bay. Bản đồ độ cao được đo sẵn trong Editor (ProjectSetup bắn tia từ trên xuống model đảo),
    /// nên lúc chạy chỉ tra bảng, không cần va chạm vật lý. Giống GRID / groundAt() của bản web.
    /// </summary>
    public class Island : MonoBehaviour
    {
        public static Island I { get; private set; }

        [Header("Bản đồ độ cao (Editor điền)")]
        public float step = 0.4f;
        public float min = -1f;
        public int size;
        public float[] heights;          // NaN = không phải mặt đất đi được
        public float radius = 12f;
        public List<Obstacle> obstacles = new List<Obstacle>();

        void Awake() { I = this; }

        public bool Has => heights != null && heights.Length == size * size && size > 0;

        /// <summary>Độ cao mặt đất tại (x, z), hoặc null nếu ngoài đảo.</summary>
        public float? GroundAt(float x, float z)
        {
            if (!Has) return Mathf.Sqrt(x * x + z * z) <= radius ? 0f : (float?)null;
            int i = Mathf.FloorToInt((x - min) / step), j = Mathf.FloorToInt((z - min) / step);
            if (i < 0 || j < 0 || i >= size || j >= size) return null;
            float v = heights[j * size + i];
            return float.IsNaN(v) ? (float?)null : v;
        }

        public bool OnIsland(float x, float z) => GroundAt(x, z).HasValue;

        /// <summary>Điểm có cách mép ít nhất margin hay không (xét theo hướng từ tâm ra).</summary>
        public bool SafeFromEdge(float x, float z, float margin)
        {
            float d = Mathf.Sqrt(x * x + z * z);
            if (d < 0.0001f) d = 1f;
            return OnIsland(x + x / d * margin, z + z / d * margin);
        }

        /// <summary>Đẩy người ra khỏi vòng tròn của vật cản (nhà, cây, lều...).</summary>
        public void PushOutOfObstacles(ref Vector3 pos, float r)
        {
            foreach (var o in obstacles)
            {
                float dx = pos.x - o.x, dz = pos.z - o.z, d = Mathf.Sqrt(dx * dx + dz * dz), m = o.r + r;
                if (d >= m) continue;
                if (d < 0.001f) { pos.x += m; continue; }
                pos.x = o.x + dx / d * m;
                pos.z = o.z + dz / d * m;
            }
        }

        /// <summary>Điểm ngẫu nhiên trên đảo, cách mép ít nhất margin.</summary>
        public Vector2 RandomSafePoint(float spread, float margin, int tries)
        {
            float x = 0f, z = 0f;
            for (int i = 0; i < tries; i++)
            {
                x = Rnd.Range(-radius, radius) * spread;
                z = Rnd.Range(-radius, radius) * spread;
                if (SafeFromEdge(x, z, margin)) break;
            }
            return new Vector2(x, z);
        }
    }
}
