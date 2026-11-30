using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DaiChienXanhDo.EditorTools
{
    /// <summary>
    /// Sân MỘT làn: một con đường lát đá thẳng nối 2 lâu đài (theo đường chéo), sân tròn lát đá quanh mỗi lâu đài,
    /// bờ đá + tường thấp + đuốc dọc 2 bên, rừng/đá lấp phần còn lại. Lính chỉ đi trên làn (Arena.Clamp).
    /// Texture nền: bộ màu nước vẽ tay của Jonas Voland (CC0), chỉnh màu theo PHONG_CACH_DO_HOA.md.
    /// Hình viên đá lát được sinh bằng code rồi phủ lớp màu nước lên.
    /// </summary>
    public static partial class ProjectSetup
    {
        const string Watercolor = Root + "/Art/Textures/Watercolor_VoxelCoreLab";
        const string Painted = Root + "/Art/Textures/Painted";
        const float CobbleTileMeters = 6f;   // một ô texture đá lát phủ 6m x 6m
        const float WallOffset = 1.25f;      // tường thấp cách mép làn
        const float WallHeight = 1.1f;

        [MenuItem("Dai Chien Xanh Do/Dựng lại làn đường (1 đường thẳng)")]
        public static void RebuildLane()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            BuildLaneInScene();
            ApplyToyStyleInScene();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Không lưu được scene Main.");
            AssetDatabase.SaveAssets();
            Debug.Log("[Lane] Đã dựng lại sân một làn.");
        }

        static void BuildLaneInScene()
        {
            // Bỏ toàn bộ đồ vẽ mặt sân cũ (đường đất mềm, vệt lãnh thổ, quảng trường giữa, vòng sân trước lâu đài)
            var markings = GameObject.Find("ArenaMarkings")?.transform ?? new GameObject("ArenaMarkings").transform;
            for (int i = markings.childCount - 1; i >= 0; i--) Object.DestroyImmediate(markings.GetChild(i).gameObject);
            foreach (string old in new[] { "FieldRimDecor", "LaneDecor" })
            {
                var go = GameObject.Find(old);
                if (go != null) Object.DestroyImmediate(go);
            }

            // ---- Texture vẽ tay ----
            Directory.CreateDirectory(Painted);
            var grassTex = SavePainted("Painted_Grass", PaintGrass(), false);
            var dirtTex = SavePainted("Painted_Dirt", Recolor(ReadPng($"{Watercolor}/Dirt_03.png"), Hex("#C9A46E"), 1.15f), false);
            var curbTex = SavePainted("Painted_CurbStone", Recolor(ReadPng($"{Watercolor}/Stone_01.png"), Hex("#D6CBB3"), 1.0f), false);
            MakeCobble(out var cobbleColor, out var cobbleHeight);
            var cobbleTex = SavePainted("Painted_Cobble", cobbleColor, false);
            var cobbleNormal = SavePainted("Painted_Cobble_Normal", cobbleHeight, true);

            // Cỏ nền + đất sân làng: màu nước, bỏ texture ảnh chụp cũ
            SetGroundMaterial("Ground_Grass", grassTex, 22f);
            SetGroundMaterial("Ground_Dirt", dirtTex, 1f);

            var cobble = LaneMaterial("Lane_Cobble", cobbleTex, cobbleNormal, 0.16f);
            var curb = LaneMaterial("Lane_Curb", curbTex, null, 0.22f);
            var fringe = ForestMaterial("Fringe", "Universal Render Pipeline/Particles/Lit", Color.white);
            fringe.SetTexture("_BaseMap", dirtTex);
            SetForestTransparency(fringe, (int)RenderQueue.Transparent - 2);

            float L = Arena.CoreAlong, W = Arena.LaneHalfWidth, R = Arena.BaseRadius;

            // ---- Mặt đường ----
            MeshObject("LaneRoad", StripMesh(-L, L, -W, W, 1f, 1f, 48), cobble, 0.02f, markings);
            foreach (Team team in new[] { Team.Blue, Team.Red })
            {
                Vector3 c = Arena.CorePosition(team);
                MeshObject($"BasePlaza_{team}", DiscMesh(c, R, 72), cobble, 0.022f, markings);
                MeshObject($"BaseFringe_{team}", RingFadeMesh(c, R - 0.1f, R + 1.6f, 72, 0.75f), fringe, 0.012f, markings);
                // Vòng màu phe khảm trên sân lâu đài (ToyStyle tô màu chuẩn)
                MeshObject($"YardTeamRing_{team}", FlatRingMesh(c, R - 1.25f, R - 0.8f, 72, 0f), curb, 0.026f, markings);
            }
            // Viền đất mờ 2 bên làn: nối mềm đá lát với cỏ
            MeshObject("LaneFringe_L", StripMesh(-L, L, W - 0.1f, W + 1.7f, 0.75f, 0f, 48), fringe, 0.012f, markings);
            MeshObject("LaneFringe_R", StripMesh(-L, L, -W + 0.1f, -W - 1.7f, 0.75f, 0f, 48), fringe, 0.012f, markings);

            // ---- Bờ đá ----
            MeshObject("LaneCurbs", CurbMesh(), curb, 0f, markings, castShadows: true);

            // ---- Tường thấp + đuốc ----
            var decor = new GameObject("LaneDecor").transform;
            var wallStone = LaneMaterial("Lane_WallStone", curbTex, null, 0.2f);
            wallStone.SetColor("_BaseColor", new Color(0.86f, 0.83f, 0.78f));
            var torchParts = TorchMaterials();
            const int segments = 10;
            const float segLen = 3.6f, gap = 1.0f;
            float pitch = segLen + gap;
            float start = -(segments * pitch - gap) * 0.5f;
            var wallMesh = new Mesh { indexFormat = IndexFormat.UInt32, name = "LaneWalls" };
            var wallParts = new List<CombineInstance>();
            var wallRng = new System.Random(11);
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < segments; i++)
                {
                    float along = start + i * pitch;
                    WallBlocks(wallParts, wallRng, along, along + segLen, side * (W + WallOffset));
                }
            wallMesh.CombineMeshes(wallParts.ToArray(), true, true);
            wallMesh.RecalculateBounds();
            MeshObject("LaneWalls", wallMesh, wallStone, 0f, decor, castShadows: true);
            foreach (float side in new[] { -1f, 1f })
            {
                float across = side * (W + WallOffset);
                for (int i = 0; i <= segments; i++)
                {
                    float along = start + i * pitch - gap * 0.5f;
                    Torch(decor, Arena.LaneDir * along + Arena.LaneAcross * across, torchParts);
                }
            }

            // ---- Rừng 2 bên làn ----
            FillOffLane(decor);
        }

        // ================= Texture =================

        static Texture2D ReadPng(string path)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!t.LoadImage(File.ReadAllBytes(path))) throw new InvalidOperationException($"Không đọc được {path}");
            return t;
        }

        /// <summary>Độ sáng tương đối của từng điểm ảnh so với trung bình (1 = bằng trung bình).</summary>
        static float[] LumRatio(Texture2D t)
        {
            var px = t.GetPixels();
            var r = new float[px.Length];
            double sum = 0;
            for (int i = 0; i < px.Length; i++) { r[i] = px[i].r * 0.3f + px[i].g * 0.59f + px[i].b * 0.11f; sum += r[i]; }
            float mean = Mathf.Max(0.001f, (float)(sum / px.Length));
            for (int i = 0; i < r.Length; i++) r[i] /= mean;
            return r;
        }

        /// <summary>Giữ nét loang màu nước của ảnh gốc nhưng đổi sang màu trong bảng màu.</summary>
        static Texture2D Recolor(Texture2D src, Color target, float amp)
        {
            var ratio = LumRatio(src);
            var outPx = new Color[ratio.Length];
            for (int i = 0; i < ratio.Length; i++)
            {
                float k = Mathf.Clamp(1f + amp * (ratio[i] - 1f), 0.55f, 1.45f);
                outPx[i] = new Color(target.r * k, target.g * k, target.b * k, 1f);
            }
            var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, true);
            t.SetPixels(outPx);
            t.Apply();
            return t;
        }

        /// <summary>Cỏ: 2 lớp màu nước chồng lên nhau, có mảng sáng/tối như tranh vẽ tay.</summary>
        static Texture2D PaintGrass()
        {
            var a = ReadPng($"{Watercolor}/Grass_01.png");
            var b = ReadPng($"{Watercolor}/Grass_03.png");
            var ra = LumRatio(a);
            var rb = b.width == a.width && b.height == a.height ? LumRatio(b) : null;
            Color light = Hex("#93C45C"), deep = Hex("#6FA048");
            var outPx = new Color[ra.Length];
            for (int i = 0; i < ra.Length; i++)
            {
                float patch = rb != null ? Mathf.Clamp01(0.5f + 1.6f * (rb[i] - 1f)) : 0.5f;
                Color baseC = Color.Lerp(deep, light, patch);
                float k = Mathf.Clamp(1f + 1.5f * (ra[i] - 1f), 0.7f, 1.3f);
                outPx[i] = new Color(baseC.r * k, baseC.g * k, baseC.b * k, 1f);
            }
            var t = new Texture2D(a.width, a.height, TextureFormat.RGBA32, true);
            t.SetPixels(outPx);
            t.Apply();
            return t;
        }

        /// <summary>Đá lát vẽ tay: viên đá bo tròn (Voronoi lặp liền mạch), mạch vữa tối, phủ loang màu nước; kèm bản đồ độ cao làm normal.</summary>
        static void MakeCobble(out Texture2D color, out Texture2D normal)
        {
            const int N = 1024, cells = 8;
            var stone = ReadPng($"{Watercolor}/Stone_01.png");
            var wash = LumRatio(stone);
            int sw = stone.width, sh = stone.height;
            var rng = new System.Random(42);
            var pts = new Vector2[cells, cells];
            var tones = new Color[cells, cells];
            Color[] palette = { Hex("#C2B7A2"), Hex("#AFA48F"), Hex("#CDC1A9"), Hex("#B8A98F"), Hex("#A7A196"), Hex("#C7B79A") };
            for (int i = 0; i < cells; i++)
                for (int j = 0; j < cells; j++)
                {
                    pts[i, j] = new Vector2((float)(0.18 + 0.64 * rng.NextDouble()), (float)(0.18 + 0.64 * rng.NextDouble()));
                    var p = palette[rng.Next(palette.Length)];
                    float v = (float)(0.94 + 0.12 * rng.NextDouble());
                    tones[i, j] = new Color(p.r * v, p.g * v, p.b * v);
                }
            Color grout = Hex("#6E6352");
            var colPx = new Color[N * N];
            var height = new float[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * cells, v = (y + 0.5f) / N * cells;
                    int ci = Mathf.FloorToInt(u), cj = Mathf.FloorToInt(v);
                    float d1 = 9f, d2 = 9f; int bi = 0, bj = 0;
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            int ii = ci + dx, jj = cj + dy;
                            int wi = ((ii % cells) + cells) % cells, wj = ((jj % cells) + cells) % cells;
                            var fp = new Vector2(ii + pts[wi, wj].x, jj + pts[wi, wj].y);
                            float d = Vector2.Distance(new Vector2(u, v), fp);
                            if (d < d1) { d2 = d1; d1 = d; bi = wi; bj = wj; }
                            else if (d < d2) d2 = d;
                        }
                    float edge = d2 - d1;                                 // khoảng cách tới mạch vữa
                    float body = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.11f, edge));
                    float pillow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.40f, edge));
                    int si = (y * sh / N) * sw + (x * sw / N);
                    float k = Mathf.Clamp(1f + 0.9f * (wash[si] - 1f), 0.75f, 1.25f);
                    Color s = tones[bi, bj] * Mathf.Lerp(0.80f, 1.06f, pillow) * k;
                    Color g = grout * k;
                    var c = Color.Lerp(g, s, body);
                    c.a = 1f;
                    colPx[y * N + x] = c;
                    height[y * N + x] = body * (0.55f + 0.45f * pillow);
                }
            color = new Texture2D(N, N, TextureFormat.RGBA32, true);
            color.SetPixels(colPx);
            color.Apply();

            var nPx = new Color[N * N];
            const float strength = 3.2f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float hl = height[y * N + (x + N - 1) % N], hr = height[y * N + (x + 1) % N];
                    float hd = height[((y + N - 1) % N) * N + x], hu = height[((y + 1) % N) * N + x];
                    var n = new Vector3((hl - hr) * strength, (hd - hu) * strength, 1f).normalized;
                    nPx[y * N + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            normal = new Texture2D(N, N, TextureFormat.RGBA32, true);
            normal.SetPixels(nPx);
            normal.Apply();
        }

        static Texture2D SavePainted(string name, Texture2D tex, bool isNormal)
        {
            string path = $"{Painted}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = !isNormal;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 4;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void SetGroundMaterial(string name, Texture2D tex, float tiling)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/{name}.mat");
            if (m == null) return;
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
            if (m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.06f);
            m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
        }

        static Material LaneMaterial(string name, Texture2D tex, Texture2D normal, float smoothness)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            if (normal != null) { m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
            else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
            EditorUtility.SetDirty(m);
            return m;
        }

        // ================= Mesh =================

        static Vector2 WorldUv(Vector3 p) => new Vector2(p.x / CobbleTileMeters, p.z / CobbleTileMeters);

        /// <summary>Lật tam giác nếu mặt đang úp xuống.</summary>
        static Mesh Finish(Mesh m)
        {
            m.RecalculateNormals();
            if (m.normals.Length > 0 && m.normals[0].y < 0f)
            {
                var t = m.triangles;
                for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
                m.triangles = t;
                m.RecalculateNormals();
            }
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Dải chữ nhật dọc làn (along × across), alpha theo 2 mép (dùng cho viền mờ).</summary>
        static Mesh StripMesh(float alongMin, float alongMax, float acrossA, float acrossB, float alphaA, float alphaB, int rows)
        {
            var v = new Vector3[(rows + 1) * 2];
            var uv = new Vector2[v.Length];
            var col = new Color[v.Length];
            var tri = new int[rows * 6];
            for (int i = 0; i <= rows; i++)
            {
                float along = Mathf.Lerp(alongMin, alongMax, i / (float)rows);
                v[i * 2] = Arena.LaneDir * along + Arena.LaneAcross * acrossA;
                v[i * 2 + 1] = Arena.LaneDir * along + Arena.LaneAcross * acrossB;
                col[i * 2] = new Color(1f, 1f, 1f, alphaA);
                col[i * 2 + 1] = new Color(1f, 1f, 1f, alphaB);
                uv[i * 2] = WorldUv(v[i * 2]);
                uv[i * 2 + 1] = WorldUv(v[i * 2 + 1]);
                if (i == rows) continue;
                int k = i * 6, a = i * 2;
                tri[k] = a; tri[k + 1] = a + 2; tri[k + 2] = a + 1;
                tri[k + 3] = a + 1; tri[k + 4] = a + 2; tri[k + 5] = a + 3;
            }
            return Finish(new Mesh { vertices = v, uv = uv, colors = col, triangles = tri });
        }

        static Mesh DiscMesh(Vector3 c, float r, int segs)
        {
            var v = new Vector3[segs + 1];
            var uv = new Vector2[v.Length];
            var tri = new int[segs * 3];
            v[0] = new Vector3(c.x, 0f, c.z);
            uv[0] = WorldUv(v[0]);
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                v[i + 1] = v[0] + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                uv[i + 1] = WorldUv(v[i + 1]);
                tri[i * 3] = 0; tri[i * 3 + 1] = i + 1; tri[i * 3 + 2] = (i + 1) % segs + 1;
            }
            return Finish(new Mesh { vertices = v, uv = uv, triangles = tri });
        }

        static Mesh RingFadeMesh(Vector3 c, float rIn, float rOut, int segs, float alphaIn)
        {
            var v = new Vector3[segs * 2];
            var uv = new Vector2[v.Length];
            var col = new Color[v.Length];
            var tri = new int[segs * 6];
            var center = new Vector3(c.x, 0f, c.z);
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v[i * 2] = center + dir * rIn;
                v[i * 2 + 1] = center + dir * rOut;
                col[i * 2] = new Color(1f, 1f, 1f, alphaIn);
                col[i * 2 + 1] = new Color(1f, 1f, 1f, 0f);
                uv[i * 2] = WorldUv(v[i * 2]);
                uv[i * 2 + 1] = WorldUv(v[i * 2 + 1]);
                int n = (i + 1) % segs, k = i * 6;
                tri[k] = i * 2; tri[k + 1] = n * 2; tri[k + 2] = i * 2 + 1;
                tri[k + 3] = i * 2 + 1; tri[k + 4] = n * 2; tri[k + 5] = n * 2 + 1;
            }
            return Finish(new Mesh { vertices = v, uv = uv, colors = col, triangles = tri });
        }

        /// <summary>Bờ đá: các khối đá thấp xếp dọc 2 mép làn và quanh sân lâu đài (chừa lối vào làn).</summary>
        static Mesh CurbMesh()
        {
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var parts = new List<CombineInstance>();
            var rng = new System.Random(5);
            float W = Arena.LaneHalfWidth, R = Arena.BaseRadius, L = Arena.CoreAlong;
            float run = L - Mathf.Sqrt(R * R - W * W);      // điểm mép làn chạm vòng sân lâu đài
            const float block = 1.35f, joint = 0.09f;
            Quaternion laneRot = Quaternion.LookRotation(Arena.LaneDir);

            void Add(Vector3 at, Quaternion rot, float len)
            {
                float h = 0.2f + 0.1f * (float)rng.NextDouble();
                float jitter = ((float)rng.NextDouble() - 0.5f) * 4f;
                parts.Add(new CombineInstance
                {
                    mesh = cube,
                    transform = Matrix4x4.TRS(at + Vector3.up * h * 0.5f, rot * Quaternion.Euler(0f, jitter, 0f), new Vector3(0.55f, h, len))
                });
            }

            foreach (float side in new[] { -1f, 1f })
                for (float a = -run + block * 0.5f; a <= run - block * 0.5f; a += block + joint)
                    Add(Arena.LaneDir * a + Arena.LaneAcross * side * (W + 0.18f), laneRot, block);

            foreach (Team team in new[] { Team.Blue, Team.Red })
            {
                Vector3 c = Arena.CorePosition(team);
                Vector3 toLane = team == Team.Blue ? Arena.LaneDir : -Arena.LaneDir;
                float open = Mathf.Asin(W / R) * Mathf.Rad2Deg + 2f;
                float rr = R + 0.18f;
                float step = (block + joint) / rr * Mathf.Rad2Deg;
                for (float ang = 0f; ang < 360f; ang += step)
                {
                    var dir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                    if (Vector3.Angle(dir, toLane) < open) continue;
                    var at = c + dir * rr;
                    if (Mathf.Abs(at.x) > Arena.HalfSize + 0.5f || Mathf.Abs(at.z) > Arena.HalfSize + 0.5f) continue;
                    Add(new Vector3(at.x, 0f, at.z), Quaternion.LookRotation(Vector3.Cross(Vector3.up, dir)), block);
                }
            }
            var m = new Mesh { indexFormat = IndexFormat.UInt32 };
            m.CombineMeshes(parts.ToArray(), true, true);
            m.RecalculateBounds();
            return m;
        }

        // ================= Đồ dọc làn =================

        /// <summary>Một đoạn tường đá thấp: 2 hàng viên đá so le + phiến đá đậy trên, chạy song song với làn.</summary>
        static void WallBlocks(List<CombineInstance> parts, System.Random rng, float alongStart, float alongEnd, float across)
        {
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            Quaternion rot = Quaternion.LookRotation(Arena.LaneDir);
            const float course = (WallHeight - 0.14f) / 2f, depth = 0.62f, joint = 0.06f;
            for (int row = 0; row < 2; row++)
            {
                float a = alongStart + (row == 1 ? 0.45f : 0f);
                if (row == 1) Block(alongStart, a - joint);
                while (a < alongEnd - 0.05f)
                {
                    float len = Mathf.Min(0.75f + 0.45f * (float)rng.NextDouble(), alongEnd - a);
                    Block(a, a + len - joint);
                    a += len;
                }
                void Block(float from, float to)
                {
                    if (to - from < 0.12f) return;
                    float shade = 0.93f + 0.07f * (float)rng.NextDouble();
                    var center = Arena.LaneDir * ((from + to) * 0.5f) + Arena.LaneAcross * across + Vector3.up * (course * (row + 0.5f));
                    parts.Add(new CombineInstance
                    {
                        mesh = cube,
                        transform = Matrix4x4.TRS(center, rot, new Vector3(depth * shade, course - 0.04f, to - from))
                    });
                }
            }
            // Phiến đậy trên: rộng hơn thân tường một chút
            var capCenter = Arena.LaneDir * ((alongStart + alongEnd) * 0.5f) + Arena.LaneAcross * across + Vector3.up * (WallHeight - 0.07f);
            parts.Add(new CombineInstance
            {
                mesh = cube,
                transform = Matrix4x4.TRS(capCenter, rot, new Vector3(depth + 0.16f, 0.14f, alongEnd - alongStart + 0.1f))
            });
        }

        static (Material wood, Material iron, Material flame) TorchMaterials()
        {
            var wood = ToyMat("Lane_TorchWood", Hex("#6B4A32"), 0.2f);
            var iron = ToyMat("Lane_TorchIron", Hex("#3C3A38"), 0.35f);
            var flame = ToyMat("Lane_TorchFlame", Hex("#FF8A1E"), 0.1f);
            flame.EnableKeyword("_EMISSION");
            flame.SetColor("_EmissionColor", Hex("#FF8A1E") * 2.6f);
            flame.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(flame);
            return (wood, iron, flame);
        }

        static void Torch(Transform parent, Vector3 at, (Material wood, Material iron, Material flame) m)
        {
            var root = new GameObject("Torch").transform;
            root.SetParent(parent, false);
            root.position = new Vector3(at.x, 0f, at.z);
            Prim(PrimitiveType.Cylinder, root, new Vector3(0f, 0.9f, 0f), new Vector3(0.16f, 0.9f, 0.16f), m.wood, true);
            Prim(PrimitiveType.Cylinder, root, new Vector3(0f, 1.86f, 0f), new Vector3(0.42f, 0.07f, 0.42f), m.iron, true);
            Prim(PrimitiveType.Sphere, root, new Vector3(0f, 2.12f, 0f), new Vector3(0.34f, 0.5f, 0.34f), m.flame, false);
        }

        static void Prim(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool shadows)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        /// <summary>Lấp phần ô vuông ngoài làn bằng cây, bụi, dương xỉ, đá. Phía trước camera (dưới-phải) chỉ để đồ thấp sát làn để không che lính.</summary>
        static void FillOffLane(Transform parent)
        {
            var mats = new Dictionary<string, Material>
            {
                ["Bark_NormalTree"] = NatureMaterial("Bark", "Bark_NormalTree", Color.white),
                ["Leaves_NormalTree"] = NatureMaterial("Oak", "Leaves_NormalTree", new Color(0.31f, 0.46f, 0.15f), true),
                ["Leaves_Pine"] = NatureMaterial("Pine", "Leaf_Pine", new Color(0.22f, 0.39f, 0.19f), true),
                ["Rocks"] = NatureMaterial("Rock", "Rocks_Diffuse", new Color(0.92f, 0.92f, 0.87f)),
                ["Leaves_TwistedTree"] = NatureMaterial("Bush", "Leaves_TwistedTree", new Color(0.29f, 0.43f, 0.18f), true),
                ["Leaves"] = NatureMaterial("Fern", "Leaves", new Color(0.34f, 0.47f, 0.17f), true),
            };
            var root = new GameObject("LaneForest").transform;
            root.SetParent(parent, false);
            string[] trees = { "CommonTree_1", "CommonTree_3", "Pine_1", "Pine_3", "CommonTree_1" };
            string[] rocks = { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3" };
            var keepClear = new[] { new Vector3(24f, 0f, -19f), new Vector3(-24f, 0f, 19f), new Vector3(22.4f, 0f, -18f), new Vector3(-22.4f, 0f, 18f) };
            var placed = new List<(Vector3 p, float r)>();
            var rng = new System.Random(23);
            float W = Arena.LaneHalfWidth, lim = Arena.HalfSize - 1.2f;

            bool Free(Vector3 p, float r)
            {
                foreach (var q in placed) if ((q.p - p).sqrMagnitude < (q.r + r) * (q.r + r)) return false;
                foreach (var k in keepClear) if ((k - p).sqrMagnitude < 16f) return false;
                return true;
            }

            for (int i = 0; i < 4000 && placed.Count < 150; i++)
            {
                var p = new Vector3((float)(rng.NextDouble() * 2 - 1) * lim, 0f, (float)(rng.NextDouble() * 2 - 1) * lim);
                float across = Arena.Across(p);
                float side = Mathf.Abs(across) - W;           // khoảng cách tới mép làn
                if (side < 2.6f) continue;                     // sau tường thấp
                float toBase = Mathf.Min((p - Arena.CorePosition(Team.Blue)).magnitude, (p - Arena.CorePosition(Team.Red)).magnitude) - Arena.BaseRadius;
                if (toBase < 2.2f) continue;
                bool front = across < 0f;                      // nửa dưới-phải màn hình, nằm giữa camera và làn
                float roll = (float)rng.NextDouble();
                string kind;
                if (front && side < 6f) kind = roll < 0.55f ? "bush" : roll < 0.8f ? "fern" : "rock";
                else if (!front && side < 4f) kind = roll < 0.5f ? "bush" : roll < 0.7f ? "rock" : "tree";
                else kind = roll < 0.62f ? "tree" : roll < 0.8f ? "bush" : roll < 0.9f ? "rock" : "fern";
                if (toBase < 4.5f && kind == "tree") kind = "bush";

                float radius = kind == "tree" ? 2.4f : kind == "rock" ? 1.1f : 0.9f;
                if (!Free(p, radius)) continue;
                float yaw = (float)(rng.NextDouble() * 360);
                switch (kind)
                {
                    case "tree":
                        PlaceNature(trees[rng.Next(trees.Length)], root, p, yaw, (float)(4.6 + rng.NextDouble() * 2.6), mats); break;
                    case "rock":
                        PlaceNature(rocks[rng.Next(rocks.Length)], root, p, yaw, (float)(0.7 + rng.NextDouble() * 1.0), mats); break;
                    case "fern":
                        PlaceNature("Fern_1", root, p, yaw, (float)(0.5 + rng.NextDouble() * 0.3), mats); break;
                    default:
                        PlaceNature("Bush_Common", root, p, yaw, (float)(0.8 + rng.NextDouble() * 0.6), mats); break;
                }
                placed.Add((p, radius));
            }
        }
    }
}
