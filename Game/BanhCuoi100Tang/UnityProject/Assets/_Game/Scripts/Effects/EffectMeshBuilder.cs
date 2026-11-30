using System.Collections.Generic;
using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Bộ sinh mesh 3D procedural mượt mà (có cache) cho Quạt Trần Số 5:
    /// - Thân động cơ tiện tròn liền khối (lathed bell housing) không góc cạnh.
    /// - Cánh quạt thuôn cong khí động học bo đầu tròn (curved tapered airfoil blade).
    /// </summary>
    public static class EffectMeshBuilder
    {
        static Mesh fanHousingMesh;
        static Mesh fanBladeMesh;
        static Mesh fanCanopyMesh;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            fanHousingMesh = null;
            fanBladeMesh = null;
            fanCanopyMesh = null;
        }

        /// <summary>
        /// Thân động cơ quạt trần tiện tròn kiểu chuông mềm mại.
        /// </summary>
        public static Mesh GetFanMotorHousingMesh()
        {
            if (fanHousingMesh != null) return fanHousingMesh;

            // Profile (radius, y) từ đáy lên đỉnh trục
            Vector2[] profile =
            {
                new Vector2(0.01f, -0.34f),
                new Vector2(0.28f, -0.30f),
                new Vector2(0.46f, -0.20f),
                new Vector2(0.62f, -0.08f),
                new Vector2(0.66f,  0.02f),
                new Vector2(0.60f,  0.14f),
                new Vector2(0.44f,  0.22f),
                new Vector2(0.22f,  0.28f),
                new Vector2(0.14f,  0.34f),
                new Vector2(0.01f,  0.35f)
            };

            fanHousingMesh = BuildLatheMesh("Proc_FanMotorHousing", profile, 28);
            return fanHousingMesh;
        }

        /// <summary>
        /// Chụp trần phía trên thanh treo quạt.
        /// </summary>
        public static Mesh GetFanCanopyMesh()
        {
            if (fanCanopyMesh != null) return fanCanopyMesh;

            Vector2[] profile =
            {
                new Vector2(0.01f, -0.10f),
                new Vector2(0.16f, -0.08f),
                new Vector2(0.36f,  0.02f),
                new Vector2(0.44f,  0.12f),
                new Vector2(0.42f,  0.18f),
                new Vector2(0.01f,  0.19f)
            };

            fanCanopyMesh = BuildLatheMesh("Proc_FanCanopy", profile, 24);
            return fanCanopyMesh;
        }

        /// <summary>
        /// Cánh quạt trần thuôn dài bo tròn đầu, dày ở sống giữa và mỏng dần ở mép, dọc theo trục +X.
        /// </summary>
        public static Mesh GetFanBladeMesh()
        {
            if (fanBladeMesh != null) return fanBladeMesh;

            const int lenSegs = 12;
            const int crossSegs = 10; // mặt cắt hình bầu dục dẹt kín vòng
            var verts = new List<Vector3>((lenSegs + 1) * (crossSegs + 1));
            var tris = new List<int>(lenSegs * crossSegs * 6);

            for (int i = 0; i <= lenSegs; i++)
            {
                float t = (float)i / lenSegs; // 0 ở gốc -> 1 ở chóp cánh
                float x = Mathf.Lerp(0.55f, 2.75f, t);

                // Bề rộng mở dần rồi bo tròn mềm ở đầu cánh
                float halfWidth;
                if (t < 0.80f)
                {
                    halfWidth = Mathf.Lerp(0.14f, 0.34f, Mathf.Pow(t / 0.80f, 0.75f));
                }
                else
                {
                    float tipT = (t - 0.80f) / 0.20f;
                    halfWidth = 0.34f * Mathf.Sqrt(Mathf.Max(0.002f, 1f - tipT * tipT));
                }

                float halfThick = Mathf.Lerp(0.036f, 0.018f, t);
                if (i == lenSegs)
                {
                    halfWidth = 0.01f;
                    halfThick = 0.005f;
                }

                // Độ cong nhẹ về phía sau tạo dáng cánh quạt thanh thoát
                float sweepZ = Mathf.Sin(t * Mathf.PI) * 0.14f;
                // Xoắn nghiêng khí động học nhẹ
                float twistRad = Mathf.Lerp(14f, 8f, t) * Mathf.Deg2Rad;
                float cosTw = Mathf.Cos(twistRad);
                float sinTw = Mathf.Sin(twistRad);

                for (int j = 0; j <= crossSegs; j++)
                {
                    float a = (j / (float)crossSegs) * Mathf.PI * 2f;
                    float localZ = Mathf.Cos(a) * halfWidth;
                    float localY = Mathf.Sin(a) * halfThick;

                    float ry = localY * cosTw - localZ * sinTw;
                    float rz = localY * sinTw + localZ * cosTw + sweepZ;

                    verts.Add(new Vector3(x, ry, rz));
                }
            }

            int stride = crossSegs + 1;
            for (int i = 0; i < lenSegs; i++)
            {
                for (int j = 0; j < crossSegs; j++)
                {
                    int i0 = i * stride + j;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;

                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }

            fanBladeMesh = new Mesh { name = "Proc_FanBlade" };
            fanBladeMesh.SetVertices(verts);
            fanBladeMesh.SetTriangles(tris, 0);
            fanBladeMesh.RecalculateNormals();
            fanBladeMesh.RecalculateBounds();
            return fanBladeMesh;
        }

        static Mesh BuildLatheMesh(string name, Vector2[] profile, int segs)
        {
            int rings = profile.Length;
            var verts = new List<Vector3>(rings * (segs + 1));
            var tris = new List<int>((rings - 1) * segs * 6);

            for (int r = 0; r < rings; r++)
            {
                float radius = profile[r].x;
                float y = profile[r].y;
                for (int s = 0; s <= segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius));
                }
            }

            int stride = segs + 1;
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int i0 = r * stride + s;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;

                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
