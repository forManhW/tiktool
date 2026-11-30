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

            // ---- Ngoại cảnh: bỏ tường vuông + rừng rải đều cũ, dựng rừng theo khóm, hồ, hoa, bãi đá, xóm nhỏ ----
            var oldDecor = GameObject.Find("Decor");
            if (oldDecor != null)
                for (int i = oldDecor.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(oldDecor.transform.GetChild(i).gameObject);
            BuildScenery(decor, grassTex, dirtTex);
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

        // ================= Ngoại cảnh =================

        static Dictionary<string, Material> NatureMats() => new Dictionary<string, Material>
        {
            ["Bark_NormalTree"] = NatureMaterial("Bark", "Bark_NormalTree", Color.white),
            ["Leaves_NormalTree"] = NatureMaterial("Oak", "Leaves_NormalTree", new Color(0.31f, 0.46f, 0.15f), true),
            ["Leaves_Pine"] = NatureMaterial("Pine", "Leaf_Pine", new Color(0.22f, 0.39f, 0.19f), true),
            ["Rocks"] = NatureMaterial("Rock", "Rocks_Diffuse", new Color(0.92f, 0.92f, 0.87f)),
            ["Leaves_TwistedTree"] = NatureMaterial("Bush", "Leaves_TwistedTree", new Color(0.29f, 0.43f, 0.18f), true),
            ["Leaves"] = NatureMaterial("Fern", "Leaves", new Color(0.34f, 0.47f, 0.17f), true),
        };

        /// <summary>Khoảng cách từ điểm tới mép chỗ đi được (làn + sân lâu đài). Âm = nằm trong.</summary>
        static float FieldGap(Vector3 p)
        {
            float lane = Mathf.Max(Mathf.Abs(Arena.Across(p)) - Arena.LaneHalfWidth, Mathf.Abs(Arena.Along(p)) - Arena.CoreAlong);
            float b = Vector3.Distance(new Vector3(p.x, 0f, p.z), Arena.CorePosition(Team.Blue)) - Arena.BaseRadius;
            float r = Vector3.Distance(new Vector3(p.x, 0f, p.z), Arena.CorePosition(Team.Red)) - Arena.BaseRadius;
            return Mathf.Min(lane, Mathf.Min(b, r));
        }

        /// <summary>
        /// Ngoại cảnh kiểu tranh vẽ: cây gom thành KHÓM (cây to giữa, cây nhỏ + bụi ở rìa, nền rừng sẫm), xen bãi cỏ trống có hoa,
        /// 2 hồ nước có bờ đá, vài bãi đá, một xóm nhỏ. Phía trước camera (dưới-phải màn hình) sát làn chỉ để đồ thấp.
        /// </summary>
        static void BuildScenery(Transform parent, Texture2D grassTex, Texture2D dirtTex)
        {
            var mats = NatureMats();
            var root = new GameObject("Scenery").transform;
            root.SetParent(parent, false);
            var rng = new System.Random(2026);
            float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            // Vật liệu nền rừng (cỏ sẫm, mép mờ) + bờ đất
            var floor = ForestMaterial("Floor", "Universal Render Pipeline/Particles/Lit", new Color(0.62f, 0.72f, 0.52f));
            floor.SetTexture("_BaseMap", grassTex);
            SetForestTransparency(floor, (int)RenderQueue.Transparent - 3);
            var shore = ForestMaterial("Fringe", "Universal Render Pipeline/Particles/Lit", Color.white);

            // ---- Hồ nước ----
            var water = WaterMaterial();
            var ponds = new List<(Vector3 c, float r)> { (new Vector3(-21f, 0f, 24f), 6.5f), (new Vector3(27f, 0f, -21f), 5f) };
            foreach (var (c, r) in ponds)
            {
                MeshObject($"Pond_{c.x:0}_{c.z:0}", WobbleDisc(c, r, 64, rng, 0.14f, 1f, 1f), water, 0.035f, root);
                MeshObject($"PondShore_{c.x:0}_{c.z:0}", WobbleRing(c, r - 0.3f, r + 1.8f, 64, rng, 0.85f), shore, 0.03f, root);
                int stones = Mathf.RoundToInt(r * 1.6f);
                for (int i = 0; i < stones; i++)
                {
                    float a = i * Mathf.PI * 2f / stones + Rand(-0.2f, 0.2f);
                    var at = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r + Rand(0.1f, 0.9f));
                    if (rng.NextDouble() < 0.55) PlaceNature($"Rock_Medium_{rng.Next(1, 4)}", root, at, Rand(0f, 360f), Rand(0.45f, 1.0f), mats);
                    else PlaceNature("Fern_1", root, at, Rand(0f, 360f), Rand(0.55f, 0.85f), mats);
                }
            }

            // ---- Xóm nhỏ bên trái ----
            var hamletCenter = new Vector3(-36f, 0f, 4f);
            var avramania = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/Arena_Avramania.mat");
            if (avramania != null)
            {
                var hamlet = new GameObject("Hamlet").transform;
                hamlet.SetParent(root, false);
                MeshObject("HamletYard", WobbleRing(hamletCenter, 0f, 7.5f, 48, rng, 0.9f), shore, 0.02f, hamlet);
                PlaceMedieval("village_cottage", hamlet, hamletCenter + new Vector3(-2.5f, 0f, 2.2f), 160f, avramania, height: 4.8f);
                PlaceMedieval("village_cottage", hamlet, hamletCenter + new Vector3(3.4f, 0f, 3.4f), 205f, avramania, height: 4.3f);
                PlaceMedieval("village_well", hamlet, hamletCenter + new Vector3(0.6f, 0f, -1.4f), 20f, avramania, height: 1.9f);
                PlaceMedieval("farm_haystack_02", hamlet, hamletCenter + new Vector3(4.6f, 0f, -1.8f), 64f, avramania, height: 1.9f);
                PlaceMedieval("farm_hay_bale", hamlet, hamletCenter + new Vector3(3.2f, 0f, -2.9f), 85f, avramania, height: 0.8f);
                PlaceMedieval("props_wheelbarrow", hamlet, hamletCenter + new Vector3(-1.6f, 0f, -2.6f), 113f, avramania, height: 1.1f);
                PlaceMedieval("props_barrel", hamlet, hamletCenter + new Vector3(-3.9f, 0f, -0.4f), 42f, avramania, height: 0.86f);
                PlaceMedieval("props_crate", hamlet, hamletCenter + new Vector3(-4.6f, 0f, 0.4f), 33f, avramania, height: 0.74f);
                PlaceMedieval("props_fence_wood", hamlet, hamletCenter + new Vector3(5.8f, 0f, 0.8f), 90f, avramania, width: 3.4f);
                PlaceMedieval("farm_chicken_coop", hamlet, hamletCenter + new Vector3(-5.6f, 0f, 3.6f), 140f, avramania, height: 1.6f);
            }

            bool NearSpecial(Vector3 p, float pad)
            {
                foreach (var (c, r) in ponds) if (Vector3.Distance(p, c) < r + 2f + pad) return true;
                return Vector3.Distance(p, hamletCenter) < 9f + pad;
            }

            // ---- Khóm cây ----
            const float minX = -66f, maxX = 66f, minZ = -50f, maxZ = 70f;
            var clusters = new List<(Vector3 c, float r)>();
            for (int i = 0; i < 2500 && clusters.Count < 46; i++)
            {
                var c = new Vector3(Rand(minX, maxX), 0f, Rand(minZ, maxZ));
                float r = Rand(3f, 6.5f);
                float gap = FieldGap(c);
                bool front = Arena.Across(c) < 0f;
                if (gap < r + (front ? 7f : 4f)) continue;     // không lấn sát làn, phía trước camera chừa rộng hơn
                if (NearSpecial(c, r)) continue;
                bool ok = true;
                foreach (var (q, qr) in clusters) if (Vector3.Distance(q, c) < r + qr + Rand(2.5f, 6f)) { ok = false; break; }
                if (!ok) continue;
                clusters.Add((c, r));
            }
            var trunks = new List<Vector3>();
            foreach (var (c, r) in clusters)
            {
                bool pine = rng.NextDouble() < 0.4;
                string Tree() => pine ? (rng.NextDouble() < 0.5 ? "Pine_1" : "Pine_3") : (rng.NextDouble() < 0.6 ? "CommonTree_1" : "CommonTree_3");
                MeshObject($"ForestFloor_{clusters.IndexOf((c, r))}", WobbleRing(c, 0f, r + 1.8f, 40, rng, 0.8f), floor, 0.01f, root);
                trunks.Clear();
                PlaceNature(Tree(), root, c, Rand(0f, 360f), Rand(6.8f, 8.6f), mats);   // cây to giữa khóm
                trunks.Add(c);
                int count = Mathf.RoundToInt(r * 1.1f);
                for (int k = 0, tries = 0; k < count && tries < 60; tries++)
                {
                    float a = Rand(0f, Mathf.PI * 2f), d = Rand(r * 0.35f, r * 0.9f);
                    var p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * d;
                    bool clear = true;
                    foreach (var t in trunks) if (Vector3.Distance(t, p) < 1.9f) { clear = false; break; }
                    if (!clear) continue;
                    trunks.Add(p);
                    PlaceNature(Tree(), root, p, Rand(0f, 360f), Mathf.Lerp(6.2f, 4.2f, d / r) + Rand(-0.4f, 0.4f), mats);
                    k++;
                }
                int rim = Mathf.RoundToInt(r * 1.2f);
                for (int k = 0; k < rim; k++)
                {
                    float a = Rand(0f, Mathf.PI * 2f);
                    var p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r + Rand(0.2f, 1.4f));
                    if (FieldGap(p) < 1.5f) continue;
                    if (rng.NextDouble() < 0.6) PlaceNature("Bush_Common", root, p, Rand(0f, 360f), Rand(0.9f, 1.5f), mats);
                    else PlaceNature("Fern_1", root, p, Rand(0f, 360f), Rand(0.55f, 0.85f), mats);
                }
            }

            // ---- Bãi đá ----
            for (int i = 0, made = 0; i < 400 && made < 9; i++)
            {
                var c = new Vector3(Rand(-44f, 44f), 0f, Rand(-38f, 50f));
                if (FieldGap(c) < 3.5f || NearSpecial(c, 2f)) continue;
                bool inForest = false;
                foreach (var (q, qr) in clusters) if (Vector3.Distance(q, c) < qr + 2.5f) { inForest = true; break; }
                if (inForest) continue;
                made++;
                PlaceNature("Rock_Medium_1", root, c, Rand(0f, 360f), Rand(1.4f, 2.2f), mats);
                for (int k = 0; k < 3; k++)
                {
                    var p = c + new Vector3(Rand(-1.8f, 1.8f), 0f, Rand(-1.8f, 1.8f));
                    if (rng.NextDouble() < 0.65) PlaceNature($"Rock_Medium_{rng.Next(2, 4)}", root, p, Rand(0f, 360f), Rand(0.5f, 1.1f), mats);
                    else PlaceNature("Fern_1", root, p, Rand(0f, 360f), Rand(0.5f, 0.8f), mats);
                }
            }

            // ---- Thảm hoa + bụi lẻ trên bãi cỏ trống ----
            var flowers = FlowerMaterial();
            var flowerParts = new List<CombineInstance>();
            var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            for (int i = 0, made = 0; i < 1500 && made < 70; i++)
            {
                var p = new Vector3(Rand(-60f, 60f), 0f, Rand(-46f, 62f));
                if (FieldGap(p) < 1.6f || NearSpecial(p, 0f)) continue;
                bool inForest = false;
                foreach (var (q, qr) in clusters) if (Vector3.Distance(q, p) < qr + 1f) { inForest = true; break; }
                if (inForest) continue;
                made++;
                float s = Rand(1.6f, 3.2f);
                flowerParts.Add(new CombineInstance
                {
                    mesh = quad,
                    transform = Matrix4x4.TRS(p + Vector3.up * (0.04f + made * 0.0004f), Quaternion.Euler(90f, Rand(0f, 360f), 0f), new Vector3(s, s, 1f))
                });
                if (made % 3 == 0 && FieldGap(p) > 3f)
                    PlaceNature("Bush_Common", root, p + new Vector3(Rand(-1f, 1f), 0f, Rand(-1f, 1f)), Rand(0f, 360f), Rand(0.7f, 1.1f), mats);
            }
            var flowerMesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            flowerMesh.CombineMeshes(flowerParts.ToArray(), true, true);
            flowerMesh.RecalculateBounds();
            MeshObject("FlowerPatches", flowerMesh, flowers, 0f, root);
        }

        /// <summary>Đĩa méo nhẹ (hồ nước, nền rừng). alphaIn/alphaOut: alpha tâm và mép (dùng cho vật liệu trong suốt theo màu đỉnh).</summary>
        static Mesh WobbleDisc(Vector3 c, float r, int segs, System.Random rng, float wobble, float alphaIn, float alphaOut)
        {
            var v = new Vector3[segs + 1];
            var uv = new Vector2[v.Length];
            var col = new Color[v.Length];
            var tri = new int[segs * 3];
            v[0] = new Vector3(c.x, 0f, c.z); uv[0] = WorldUv(v[0]); col[0] = new Color(1f, 1f, 1f, alphaIn);
            float p1 = (float)rng.NextDouble() * 6.28f, p2 = (float)rng.NextDouble() * 6.28f;
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float k = 1f + wobble * (Mathf.Sin(a * 3f + p1) * 0.6f + Mathf.Sin(a * 5f + p2) * 0.4f);
                v[i + 1] = v[0] + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * k;
                uv[i + 1] = WorldUv(v[i + 1]);
                col[i + 1] = new Color(1f, 1f, 1f, alphaOut);
                tri[i * 3] = 0; tri[i * 3 + 1] = i + 1; tri[i * 3 + 2] = (i + 1) % segs + 1;
            }
            return Finish(new Mesh { vertices = v, uv = uv, colors = col, triangles = tri });
        }

        /// <summary>Vành méo nhẹ từ rIn tới rOut, alpha mép trong alphaIn, mép ngoài 0 (rIn = 0 thành đĩa mờ dần ra mép).</summary>
        static Mesh WobbleRing(Vector3 c, float rIn, float rOut, int segs, System.Random rng, float alphaIn)
        {
            if (rIn <= 0.01f)
            {
                // Đĩa: tâm đậm, giữ đậm tới 60% bán kính rồi mờ ra mép
                var v = new Vector3[segs * 2 + 1];
                var uv = new Vector2[v.Length];
                var col = new Color[v.Length];
                var tri = new int[segs * 9];
                var center = new Vector3(c.x, 0f, c.z);
                v[0] = center; uv[0] = WorldUv(center); col[0] = new Color(1f, 1f, 1f, alphaIn);
                float p1 = (float)rng.NextDouble() * 6.28f;
                for (int i = 0; i < segs; i++)
                {
                    float a = i * Mathf.PI * 2f / segs;
                    float k = 1f + 0.12f * Mathf.Sin(a * 4f + p1);
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    v[1 + i * 2] = center + dir * rOut * 0.6f * k;
                    v[2 + i * 2] = center + dir * rOut * k;
                    uv[1 + i * 2] = WorldUv(v[1 + i * 2]); uv[2 + i * 2] = WorldUv(v[2 + i * 2]);
                    col[1 + i * 2] = new Color(1f, 1f, 1f, alphaIn);
                    col[2 + i * 2] = new Color(1f, 1f, 1f, 0f);
                    int n = (i + 1) % segs, t = i * 9;
                    int ai = 1 + i * 2, ao = 2 + i * 2, bi = 1 + n * 2, bo = 2 + n * 2;
                    tri[t] = 0; tri[t + 1] = ai; tri[t + 2] = bi;
                    tri[t + 3] = ai; tri[t + 4] = ao; tri[t + 5] = bi;
                    tri[t + 6] = bi; tri[t + 7] = ao; tri[t + 8] = bo;
                }
                return Finish(new Mesh { vertices = v, uv = uv, colors = col, triangles = tri });
            }
            var m = RingFadeMesh(c, rIn, rOut, segs, alphaIn);
            return m;
        }

        static Material WaterMaterial()
        {
            var tex = SavePainted("Painted_Water", Recolor(ReadPng($"{Watercolor}/Water_03.png"), Hex("#6DB8A8"), 1.2f), false);
            var m = LaneMaterial("Scenery_Water", tex, null, 0.88f);
            return m;
        }

        /// <summary>Thảm hoa nhỏ vẽ tay (trắng, vàng, hồng, tím nhạt; không dùng xanh dương/đỏ tươi của phe), cắt alpha.</summary>
        static Material FlowerMaterial()
        {
            const int N = 256;
            var px = new Color[N * N];
            var rng = new System.Random(77);
            Color[] petals = { Hex("#FFFFFF"), Hex("#FFE27A"), Hex("#F7A8C4"), Hex("#D9B8F0"), Hex("#FFF3C4") };
            for (int i = 0; i < 46; i++)
            {
                float cx = (float)rng.NextDouble(), cy = (float)rng.NextDouble();
                float dx = cx - 0.5f, dy = cy - 0.5f;
                if (dx * dx + dy * dy > 0.17f) continue;                 // gom thành cụm tròn
                Color pc = petals[rng.Next(petals.Length)];
                float r = 0.018f + 0.016f * (float)rng.NextDouble();
                for (int p = 0; p < 5; p++)
                {
                    float a = p * Mathf.PI * 2f / 5f + (float)rng.NextDouble();
                    Dot(px, N, cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r, r * 0.85f, pc);
                }
                Dot(px, N, cx, cy, r * 0.55f, Hex("#F2B33D"));
            }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true);
            tex.SetPixels(px);
            tex.Apply();
            var saved = SavePainted("Painted_Flowers", tex, false);
            var imp = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(saved));
            if (imp != null && (imp.wrapMode != TextureWrapMode.Clamp || !imp.alphaIsTransparency))
            {
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
            var m = LaneMaterial("Scenery_Flowers", saved, null, 0.1f);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Dot(Color[] px, int n, float cx, float cy, float r, Color c)
        {
            int x0 = Mathf.FloorToInt((cx - r) * n), x1 = Mathf.CeilToInt((cx + r) * n);
            int y0 = Mathf.FloorToInt((cy - r) * n), y1 = Mathf.CeilToInt((cy + r) * n);
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(n - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(n - 1, x1); x++)
                {
                    float d = Vector2.Distance(new Vector2((x + 0.5f) / n, (y + 0.5f) / n), new Vector2(cx, cy));
                    if (d <= r) px[y * n + x] = new Color(c.r, c.g, c.b, 1f);
                }
        }
    }
}
