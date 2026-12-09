using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DauTruong.EditorTools
{
    /// <summary>
    /// Dựng project bằng code: URP, vật liệu, GameAssets, scene Main (ánh sáng, camera, đảo + đồ trang trí, đối tượng Game).
    /// Menu: Dau Truong → Setup project. Dòng lệnh: -executeMethod DauTruong.EditorTools.ProjectSetup.Run
    /// CẢNH BÁO: tạo lại scene Main.unity, mọi chỉnh tay trong scene sẽ mất.
    /// </summary>
    public static class ProjectSetup
    {
        const string Root = "Assets/_Game";
        const string Models = Root + "/Models";
        const string ScenePath = Root + "/Scenes/Main.unity";

        static readonly string[] IslandParts =
        {
            "trees_A_large", "trees_A_medium", "trees_A_small", "trees_B_large", "trees_B_medium", "trees_B_small",
            "tree_single_A", "tree_single_B",
            "rock_single_A", "rock_single_B", "rock_single_C", "rock_single_D", "rock_single_E",
            "flag_red", "flag_blue", "flag_yellow", "flag_green", "barrel", "crate_A_big", "weaponrack", "target",
            "tent", "sack", "building_windmill_red", "building_tower_A_blue", "building_home_A_red", "building_home_B_yellow",
            "fence_wood_straight",
        };

        [MenuItem("Dau Truong/Setup project (tao lai scene Main)")]
        public static void Run()
        {
            foreach (var dir in new[] { "Settings", "Materials", "Meshes", "Resources", "Scenes" })
                Directory.CreateDirectory(Path.Combine(Root, dir));
            AssetDatabase.Refresh();

            ForceLegacyAnimation();
            EnsureUrp();
            var assets = EnsureGameAssets();
            BuildScene(assets);

            PlayerSettings.companyName = "TikTool";
            PlayerSettings.productName = "DauTruong";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1080;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.visibleInBackground = true;
            UseOldInput();

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Xong. Mở Assets/_Game/Scenes/Main.unity rồi bấm Play; thử hiệu ứng bằng Test Lab của TikTool.");
        }

        // ---------------------------------------------------------------- nhập model
        /// <summary>Đảm bảo mọi file glTF nhập hoạt ảnh kiểu Legacy (component Animation), để FighterBody chơi theo tên clip.</summary>
        static void ForceLegacyAnimation()
        {
            var paths = AssetDatabase.FindAssets("", new[] { Models })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".glb") || p.EndsWith(".gltf"))
                .Distinct().ToList();
            int changed = 0;
            foreach (var p in paths)
            {
                var importer = AssetImporter.GetAtPath(p);
                if (importer == null) continue;
                var so = new SerializedObject(importer);
                var it = so.GetIterator();
                SerializedProperty anim = null;
                while (it.Next(true))
                    if (it.name == "animationMethod") { anim = it.Copy(); break; }
                if (anim == null) { if (changed == 0) Debug.LogWarning($"[Setup] Không thấy animationMethod trong importer của {p} ({importer.GetType().Name})"); continue; }
                const int Legacy = 1;   // GLTFast.AnimationMethod: None = 0, Legacy = 1, Mecanim = 2
                if (anim.intValue == Legacy) continue;
                anim.intValue = Legacy;
                so.ApplyModifiedPropertiesWithoutUndo();
                importer.SaveAndReimport();
                changed++;
            }
            Debug.Log($"[Setup] glTF: {paths.Count} file, đổi sang hoạt ảnh Legacy {changed} file.");

            // Cấu hình FBX robot Quaternius (George, Leela, Mike, Stan) sang Legacy Animation
            var fbxPaths = AssetDatabase.FindAssets("", new[] { Models + "/transform/Mechs" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                .Distinct().ToList();
            int fbxChanged = 0;
            foreach (var p in fbxPaths)
            {
                var mi = AssetImporter.GetAtPath(p) as ModelImporter;
                if (mi == null) continue;
                if (mi.animationType != ModelImporterAnimationType.Legacy)
                {
                    mi.animationType = ModelImporterAnimationType.Legacy;
                    mi.importAnimation = true;
                    mi.SaveAndReimport();
                    fbxChanged++;
                }
            }
            if (fbxPaths.Count > 0)
                Debug.Log($"[Setup] FBX Mechs: {fbxPaths.Count} file, đổi sang Legacy {fbxChanged} file.");
        }

        static GameObject Load(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) Debug.LogWarning("[Setup] Không nạp được " + path);
            return go;
        }

        // ---------------------------------------------------------------- URP, vật liệu
        static void EnsureUrp()
        {
            const string assetPath = Root + "/Settings/URP_Asset.asset";
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (rp == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, Root + "/Settings/URP_Renderer.asset");
                rp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(rp, assetPath);
            }
            rp.msaaSampleCount = 4;
            rp.shadowDistance = 70f;
            rp.supportsCameraDepthTexture = true;
            rp.supportsCameraOpaqueTexture = true;
            EditorUtility.SetDirty(rp);
            GraphicsSettings.defaultRenderPipeline = rp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = rp;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        static Material Mat(string name, string shader, Color color, System.Action<Material> extra = null)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find(shader);
            bool isNew = m == null;
            if (isNew) m = new Material(sh);
            else if (sh != null && m.shader != sh) m.shader = sh;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            extra?.Invoke(m);
            if (isNew) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D LoadTex(string relPath)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/{relPath}");
            if (tex == null) Debug.LogWarning($"[Setup] Không nạp được texture {Root}/{relPath}");
            return tex;
        }

        static Mesh SaveMeshAsset(string name, Mesh mesh)
        {
            string path = $"{Root}/Meshes/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static void Transparent(Material m, bool additive)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", 1f);
            m.SetFloat("_DstBlendAlpha", additive ? 1f : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        static GameAssets EnsureGameAssets()
        {
            const string path = Root + "/Resources/GameAssets.asset";
            var a = AssetDatabase.LoadAssetAtPath<GameAssets>(path);
            if (a == null)
            {
                a = ScriptableObject.CreateInstance<GameAssets>();
                AssetDatabase.CreateAsset(a, path);
            }

            string[] kay = { "Knight", "Barbarian", "Mage", "Rogue", "Rogue_Hooded" };
            a.fighters = kay.Select(n => Load($"{Models}/kaykit/{n}.glb")).Where(g => g != null).ToArray();
            // Bộ Quaternius Battle Mechs (George, Leela, Mike, Stan - CC0)
            string[] mechs = { "George", "Leela", "Mike", "Stan" };
            var robotList = new List<GameObject>();
            var robotMatList = new List<Material>();
            foreach (var n in mechs)
            {
                var go = Load($"{Models}/transform/Mechs/{n}.fbx");
                if (go == null) continue;
                var tex = LoadTex($"Models/transform/Mechs/Textures/{n}_Texture.png");
                var rm = Mat("Robot_" + n, "Universal Render Pipeline/Lit", Color.white, m =>
                {
                    if (tex != null) m.SetTexture("_BaseMap", tex);
                    m.SetFloat("_Smoothness", 0.46f);
                    m.SetFloat("_Metallic", 0.28f);
                });
                robotList.Add(go);
                robotMatList.Add(rm);
            }
            a.robots = robotList.ToArray();
            a.robotMats = robotMatList.ToArray();
            a.sword = Load($"{Models}/weapons/sword_1handed.gltf");
            a.bomber = Load($"{Models}/plane/Biplane_Red.glb");
            a.stormCloud = Load($"{Models}/storm/Cloud_Puffy.glb");
            a.lightningBolt = Load($"{Models}/storm/Lightning_Bolt.glb");
            a.iceCrystal = Load($"{Models}/ice/Crystal_Ice.glb");
            a.snowflake = Load($"{Models}/ice/Snowflake.glb");
            a.iceWizard = Load($"{Models}/ice/Sorceress_Ice.glb");
            a.iceStaff = Load($"{Models}/ice/Staff.glb");
            a.earthOrc = Load($"{Models}/earth/Orc_Club.glb");
            a.sfxBomb = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Sfx_NemBom.mp3");
            a.sfxLightning = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Sfx_GoiSet.mp3");
            a.sfxRobot = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Sfx_Robot.mp3");
            if (a.sfxBomb == null || a.sfxLightning == null) Debug.LogWarning("[Setup] Thiếu file tiếng Sfx_NemBom.mp3 / Sfx_GoiSet.mp3 trong _Game/Audio");
            a.props = IslandParts.Select(n => new NamedPrefab { name = n, prefab = Load($"{Models}/island/{n}.gltf") })
                .Where(p => p.prefab != null).ToArray();

            a.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "/Fonts/BeVietnamPro-ExtraBold SDF.asset");
            a.fontOutline = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Fonts/BeVietnamPro-ExtraBold SDF - Outline.mat");
            if (a.font == null) Debug.LogWarning("[Setup] Thiếu font BeVietnamPro-ExtraBold SDF");

            a.fx = Mat("Fx_Unlit", "Universal Render Pipeline/Particles/Unlit", Color.white);
            a.smoke = Mat("Fx_Khoi", "Universal Render Pipeline/Particles/Unlit", Color.white, m => Transparent(m, false));
            a.shield = Mat("Fx_Khien", "Universal Render Pipeline/Unlit", new Color(1f, 0.85f, 0.29f, 0.28f), m => Transparent(m, true));
            a.ice = Mat("Fx_Bang", "Universal Render Pipeline/Lit", new Color(0.75f, 0.94f, 1f, 0.55f), m => { Transparent(m, false); m.SetFloat("_Smoothness", 0.9f); });
            a.bomb = Mat("Bom", "Universal Render Pipeline/Lit", Rnd.Hex(0x22252e), m => m.SetFloat("_Smoothness", 0.6f));
            a.fuse = Mat("Ngoi_Bom", "Universal Render Pipeline/Lit", Rnd.Hex(0x8a6a4a), m => m.SetFloat("_Smoothness", 0.2f));
            a.pixelFx = BuildPixelFxAssets();
            a.introOverlayShader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Shaders/IntroOverlay.shader");
            if (a.introOverlayShader == null) Debug.LogWarning("[Setup] Thiếu shader IntroOverlay.shader");

            EditorUtility.SetDirty(a);
            Debug.Log($"[Setup] GameAssets: {a.fighters.Length} võ sĩ, {a.robots.Length} robot, {a.props.Length} đồ trang trí, {a.pixelFx.Length} hiệu ứng PixelFx.");
            return a;
        }

        static SpriteFxAsset[] BuildPixelFxAssets()
        {
            const string dir = Root + "/VFX/PixelFx";
            if (!Directory.Exists(dir)) return new SpriteFxAsset[0];
            var list = new List<SpriteFxAsset>();
            foreach (var jsonPath in Directory.GetFiles(dir, "*.json").OrderBy(p => p))
            {
                string name = Path.GetFileNameWithoutExtension(jsonPath);
                string texAssetPath = $"{dir}/{name}.png";
                if (!File.Exists(texAssetPath)) continue;

                // Cấu hình import giữ nét pixel sắc, nền trong suốt, không nén mờ
                var ti = AssetImporter.GetAtPath(texAssetPath) as TextureImporter;
                if (ti != null)
                {
                    bool dirty = ti.filterMode != FilterMode.Point || ti.mipmapEnabled || !ti.alphaIsTransparency
                              || ti.wrapMode != TextureWrapMode.Clamp || ti.maxTextureSize < 4096
                              || ti.textureCompression != TextureImporterCompression.Uncompressed;
                    if (dirty)
                    {
                        ti.textureType = TextureImporterType.Default;
                        ti.alphaIsTransparency = true;
                        ti.filterMode = FilterMode.Point;
                        ti.mipmapEnabled = false;
                        ti.wrapMode = TextureWrapMode.Clamp;
                        ti.maxTextureSize = 4096;
                        ti.textureCompression = TextureImporterCompression.Uncompressed;
                        ti.SaveAndReimport();
                    }
                }

                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texAssetPath);
                if (tex == null) continue;

                var root = JObject.Parse(File.ReadAllText(jsonPath));
                var framesObj = root["frames"] as JObject;
                int frames = framesObj != null ? framesObj.Count : 1;
                int cols = root["meta"]?["pixelfx"]?["columns"]?.Value<int>() ?? Mathf.CeilToInt(Mathf.Sqrt(frames));
                cols = Mathf.Max(1, cols);
                int rows = Mathf.Max(1, Mathf.CeilToInt(frames / (float)cols));
                float fps = root["meta"]?["pixelfx"]?["fps"]?.Value<float>() ?? 20f;
                float aspect = 1f;
                var firstFrame = framesObj?.Properties().FirstOrDefault()?.Value?["frame"];
                if (firstFrame != null)
                {
                    float fw = firstFrame["w"]?.Value<float>() ?? 1f;
                    float fh = firstFrame["h"]?.Value<float>() ?? 1f;
                    if (fh > 0f) aspect = fw / fh;
                }

                var mat = Mat("Vfx_" + name, "Universal Render Pipeline/Particles/Unlit", Color.white, m =>
                {
                    Transparent(m, false);
                    m.SetTexture("_BaseMap", tex);
                    m.SetFloat("_Cull", 0f);
                });

                list.Add(new SpriteFxAsset
                {
                    name = name,
                    material = mat,
                    cols = cols,
                    rows = rows,
                    frames = frames,
                    fps = fps,
                    aspect = aspect,
                });
            }
            return list.ToArray();
        }

        // ---------------------------------------------------------------- scene
        static void BuildScene(GameAssets assets)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("Mat_Troi");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Rnd.Hex(0xfff2dd);
            light.intensity = 1.7f;
            light.shadows = LightShadows.Soft;
            light.shadowBias = 0.03f;
            lightGo.transform.rotation = Quaternion.LookRotation(-new Vector3(10f, 24f, 10f));

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.94f, 0.97f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.74f, 0.84f, 0.94f);
            RenderSettings.ambientGroundColor = Rnd.Hex(0x889ec0) * 0.82f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Rnd.Hex(0xb8e4ff);
            RenderSettings.fogStartDistance = 68f;
            RenderSettings.fogEndDistance = 140f;
            var skyMat = Mat("Troi_Gradient", "DauTruong/SkyGradient", Color.white);
            RenderSettings.skybox = skyMat;

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = Rnd.Hex(0x8fd3ff);
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 300f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraRig>();
            camGo.transform.position = new Vector3(0f, 20.0f, 25.6f);
            camGo.transform.LookAt(new Vector3(0f, -2.5f, 0f));

            BuildIsland(assets);

            var game = new GameObject("Game");
            game.AddComponent<ArenaGame>();
            game.AddComponent<Fx>();
            game.AddComponent<Hud>();
            game.AddComponent<IntroOverlay>();
            game.AddComponent<TikToolSource>();
            game.AddComponent<AutoTest>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // ---------------------------------------------------------------- đảo bay
        // [tên model, góc (độ), lùi vào từ mép, độ phóng, bán kính vật cản (0 = đi xuyên được)]. -90 = phía sau (xa camera), 90 = phía trước (chỗ thác đổ).
        static readonly (string name, float deg, float inset, float k, float block)[] Deco =
        {
            // làng phía sau
            ("building_windmill_red", -90, 2.0f, 3.4f, 1.4f),
            ("building_tower_A_blue", -58, 1.8f, 2.6f, 1.1f),
            ("building_home_A_red", -122, 1.8f, 2.6f, 1.2f),
            ("building_home_B_yellow", -150, 1.6f, 2.4f, 1.1f),
            ("trees_A_large", -32, 1.3f, 1.9f, 1.1f),
            ("trees_B_large", -105, 0.6f, 1.6f, 0.9f),
            ("tree_single_B", -74, 0.7f, 2.0f, 0.5f),
            // trại lính bên trái
            ("tent", 178, 1.4f, 2.6f, 1.1f),
            ("weaponrack", 160, 0.7f, 2.6f, 0.5f),
            ("target", -168, 0.8f, 3.0f, 0.5f),
            ("tree_single_A", 145, 0.6f, 2.0f, 0.5f),
            // kho hàng bên phải
            ("crate_A_big", -8, 0.9f, 2.6f, 0.6f),
            ("barrel", 6, 0.7f, 3.0f, 0.45f),
            ("barrel", 14, 1.4f, 2.6f, 0.4f),
            ("sack", 22, 0.7f, 2.8f, 0.4f),
            ("trees_A_medium", -18, 0.8f, 1.7f, 0.8f),
            // phía trước: đá nhỏ rải rác (bỏ toàn bộ cờ lạc quẻ, nhường chỗ cho bụi cây, bụi hoa, hòm thư, xe kéo và cụm thác rìa phải-trước ~114°)
            ("rock_single_E", 34, 0.55f, 2.7f, 0f),
            ("rock_single_B", 60, 0.50f, 2.9f, 0f),
            ("rock_single_A", 86, 0.55f, 3.0f, 0f),
            ("rock_single_D", 136, 0.50f, 3.1f, 0f),
            ("rock_single_C", 148, 0.55f, 2.6f, 0f),
        };

        static void BuildIsland(GameAssets assets)
        {
            var root = new GameObject("Dao");
            var island = root.AddComponent<Island>();
            var src = Load($"{Models}/island/FloatingIsland_Aronia.glb");
            if (src == null) { Debug.LogError("[Setup] Thiếu đảo FloatingIsland_Aronia.glb, dùng đảo tròn tạm."); return; }

            var main = (GameObject)PrefabUtility.InstantiatePrefab(src);
            main.name = "Dao_Chinh";
            main.transform.SetParent(root.transform, false);
            PlaceOnTop(main, 25f, 0f);

            // Xóa hoàn toàn suối/thác thô của model cũ, san phẳng mặt đất để giữ sàn đấu 360° nguyên vẹn
            StripWaterfallAndStyleIsland(main);
            Measure(main, island);

            var rand = new System.Random(7);
            foreach (var d in Deco)
            {
                var p = RimAt(island, d.deg, d.inset);
                bool facing = d.name.StartsWith("building") || d.name == "tent" || d.name == "weaponrack" || d.name == "target";
                float yaw = facing ? p.face : (float)(rand.NextDouble() * Mathf.PI * 2.0);
                if (Prop(assets, d.name, d.k, root.transform, new Vector3(p.x, p.y, p.z), yaw) && d.block > 0f)
                    island.obstacles.Add(new Obstacle { x = p.x, z = p.z, r = d.block });
            }

            // Trang trí mặt đất (vòng đá viền sàn đấu 360°, đá rìa cỏ, hoa dại & bụi cỏ - không cản di chuyển)
            var vcolMat = Mat("Dao_TrangTri_VCol", "DauTruong/VertexColorLit", Color.white);
            BuildGroundDressing(island, root.transform, vcolMat);

            // Đồ trang trí viền phía trước đồng bộ làng quê (bụi cây, bụi hoa, hòm đưa thư, xe kéo, cụm đá nhỏ)
            BuildFrontRimProps(island, root.transform, vcolMat);

            // Cụm thác nước có hốc đá suối nguồn + hồ đá + màn thác cao 24.5m cong 2 lớp ở rìa trước-phải (114°)
            var (wfLip, wfBot, wfDir, springSplash, wfWidth) = BuildRimWaterfall(island, root.transform, vcolMat);

            // Mây bay bồng bềnh quanh đảo và ôm dòng thác
            var clouds = BuildFloatingClouds(root.transform, vcolMat, wfLip, wfBot, wfDir);
            var amb = root.AddComponent<IslandAmbience>();
            amb.hasWaterfall = true;
            amb.waterfallLip = wfLip;
            amb.waterfallBottom = wfBot;
            amb.waterfallDir = wfDir;
            amb.springSplashPos = springSplash;
            amb.waterfallWidth = wfWidth;
            amb.clouds = clouds;

            EditorUtility.SetDirty(island);
            Debug.Log($"[Setup] Đảo + thác nguồn đá cao 24.5m + đồ trang trí viền trước: bán kính {island.radius:0.0}, lưới {island.size}x{island.size}, {island.obstacles.Count} vật cản.");
        }

        static void StripWaterfallAndStyleIsland(GameObject main)
        {
            var grassTex = LoadTex("Textures/Watercolor/Grass_01.png");
            var dirtTex = LoadTex("Textures/Watercolor/Dirt_03.png");
            var stoneTex = LoadTex("Textures/Watercolor/Stone_01.png");

            int ClassifyMat(Material m, int slot, int slotCount)
            {
                if (m != null)
                {
                    string n = m.name ?? "";
                    if (n.Contains("Material.001")) return 2; // nước + thác (sẽ xóa)
                    if (n.Contains("Material.003")) return 1; // vách đá
                    if (n.Contains("Material.002")) return 0; // mặt cỏ
                    Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor")
                            : m.HasProperty("baseColorFactor") ? m.GetColor("baseColorFactor")
                            : m.HasProperty("_Color") ? m.color : Color.white;
                    if (c.b > 0.45f && c.b > c.g * 1.4f) return 2;
                    if (c.r > 0.45f && c.r > c.g * 1.4f) return 1;
                }
                if (slotCount >= 3) return Mathf.Clamp(slot, 0, 2);
                return 0;
            }

            var groundMat = Mat("Dao_MatDat", "DauTruong/IslandGround", Color.white, m =>
            {
                if (grassTex != null) m.SetTexture("_GrassTex", grassTex);
                if (dirtTex != null) m.SetTexture("_DirtTex", dirtTex);
                if (stoneTex != null) m.SetTexture("_StoneTex", stoneTex);
            });
            var cliffMat = Mat("Dao_VachDa", "DauTruong/IslandCliff", Color.white, m =>
            {
                if (stoneTex != null) m.SetTexture("_StoneTex", stoneTex);
                if (dirtTex != null) m.SetTexture("_DirtTex", dirtTex);
            });

            var renderers = main.GetComponentsInChildren<MeshRenderer>(true);
            int meshIdx = 0;
            foreach (var mr in renderers)
            {
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var orig = mf.sharedMesh;
                var origMats = mr.sharedMaterials;
                var keptSubmeshes = new List<int>();
                var keptMats = new List<Material>();
                bool hasGrass = false;

                for (int s = 0; s < Mathf.Min(origMats.Length, orig.subMeshCount); s++)
                {
                    int kind = ClassifyMat(origMats[s], s, origMats.Length);
                    if (kind == 2) continue; // bỏ hoàn toàn mesh nước + thác
                    keptSubmeshes.Add(s);
                    keptMats.Add(kind == 1 ? cliffMat : groundMat);
                    if (kind == 0) hasGrass = true;
                }

                if (keptSubmeshes.Count == 0)
                {
                    mr.gameObject.SetActive(false);
                    continue;
                }

                // Sao chép mesh không chứa nước và san phẳng phần lòng suối cũ trên mặt cỏ
                var clone = Object.Instantiate(orig);
                clone.name = $"Island_NoWater_{meshIdx}";
                var verts = clone.vertices;
                var norms = clone.normals;
                if (hasGrass && norms != null && norms.Length == verts.Length)
                {
                    var l2w = mf.transform.localToWorldMatrix;
                    var w2l = mf.transform.worldToLocalMatrix;
                    for (int i = 0; i < verts.Length; i++)
                    {
                        var w = l2w.MultiplyPoint3x4(verts[i]);
                        var wn = l2w.MultiplyVector(norms[i]).normalized;
                        float r = Mathf.Sqrt(w.x * w.x + w.z * w.z);
                        // Chỉ san phần lòng suối trũng hướng lên trên trong lòng đảo, giữ nguyên rìa vách đá ngoài
                        if (r < 11.2f && wn.y > 0.30f && w.y < -1.95f && w.y > -4.6f)
                        {
                            float t = Mathf.Clamp01((-1.95f - w.y) / 1.8f);
                            w.y = Mathf.Lerp(w.y, -1.78f, Mathf.SmoothStep(0f, 1f, t) * 0.92f);
                            verts[i] = w2l.MultiplyPoint3x4(w);
                        }
                    }
                    clone.vertices = verts;
                }

                clone.subMeshCount = keptSubmeshes.Count;
                for (int i = 0; i < keptSubmeshes.Count; i++)
                    clone.SetTriangles(orig.GetTriangles(keptSubmeshes[i]), i);
                clone.RecalculateNormals();
                clone.RecalculateBounds();
                SaveMeshAsset($"Island_NoWater_{meshIdx++}", clone);

                mf.sharedMesh = clone;
                mr.sharedMaterials = keptMats.ToArray();
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }
        }

        // ---- Tạo lưới trang trí mặt đất (vòng đá viền sàn đấu 360°, đá rìa đồng cỏ, hoa dại & bụi cỏ) ----
        static void BuildGroundDressing(Island isl, Transform parent, Material mat)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var cols = new List<Color>();
            var tris = new List<int>();
            var rng = new System.Random(42);

            void AddBox(Vector3 center, Vector3 size, float yawDeg, Color col, float tiltDeg = 0f)
            {
                var rot = Quaternion.Euler(tiltDeg, yawDeg, 0f);
                var hs = size * 0.5f;
                Vector3[] p =
                {
                    new(-hs.x, -hs.y, -hs.z), new(hs.x, -hs.y, -hs.z), new(hs.x, hs.y, -hs.z), new(-hs.x, hs.y, -hs.z),
                    new(-hs.x, -hs.y,  hs.z), new(hs.x, -hs.y,  hs.z), new(hs.x, hs.y,  hs.z), new(-hs.x, hs.y,  hs.z),
                };
                int[,] faces =
                {
                    {0, 2, 1, 0, 3, 2}, {4, 5, 6, 4, 6, 7},
                    {0, 1, 5, 0, 5, 4}, {3, 6, 2, 3, 7, 6},
                    {0, 4, 7, 0, 7, 3}, {1, 2, 6, 1, 6, 5},
                };
                Vector3[] fn = { Vector3.back, Vector3.forward, Vector3.down, Vector3.up, Vector3.left, Vector3.right };
                for (int f = 0; f < 6; f++)
                {
                    var wn = rot * fn[f];
                    int[] idx = { faces[f, 0], faces[f, 1], faces[f, 2], faces[f, 3], faces[f, 4], faces[f, 5] };
                    var map = new Dictionary<int, int>();
                    foreach (int vi in idx)
                    {
                        if (!map.TryGetValue(vi, out int nv))
                        {
                            nv = verts.Count;
                            map[vi] = nv;
                            verts.Add(center + rot * p[vi]);
                            norms.Add(wn);
                            cols.Add(col);
                        }
                        tris.Add(nv);
                    }
                }
            }

            void AddPebble(Vector3 pos, float rx, float ry, float rz, float yawDeg, Color col)
            {
                var rot = Quaternion.Euler((float)(rng.NextDouble() * 14 - 7), yawDeg, (float)(rng.NextDouble() * 14 - 7));
                Vector3[] dirs =
                {
                    Vector3.up, Vector3.down,
                    new(1, 0.15f, 0), new(-1, 0.15f, 0), new(0, 0.15f, 1), new(0, 0.15f, -1),
                    new(0.7f, 0.15f, 0.7f), new(-0.7f, 0.15f, 0.7f), new(0.7f, 0.15f, -0.7f), new(-0.7f, 0.15f, -0.7f),
                };
                Vector3 Pt(int i) => pos + rot * Vector3.Scale(dirs[i].normalized, new Vector3(rx, ry, rz));
                int[,] fcs =
                {
                    {0,6,2},{0,4,6},{0,7,4},{0,3,7},{0,9,3},{0,5,9},{0,8,5},{0,2,8},
                    {1,2,6},{1,6,4},{1,4,7},{1,7,3},{1,3,9},{1,9,5},{1,5,8},{1,8,2},
                };
                for (int f = 0; f < fcs.GetLength(0); f++)
                {
                    var v0 = Pt(fcs[f, 0]); var v1 = Pt(fcs[f, 1]); var v2 = Pt(fcs[f, 2]);
                    var n = Vector3.Cross(v1 - v0, v2 - v0).normalized;
                    int tb = verts.Count;
                    verts.Add(v0); verts.Add(v1); verts.Add(v2);
                    norms.Add(n); norms.Add(n); norms.Add(n);
                    cols.Add(col); cols.Add(col); cols.Add(col);
                    tris.Add(tb); tris.Add(tb + 1); tris.Add(tb + 2);
                }
            }

            bool NearObstacle(float x, float z, float pad)
            {
                foreach (var o in isl.obstacles)
                    if ((x - o.x) * (x - o.x) + (z - o.z) * (z - o.z) < (o.r + pad) * (o.r + pad)) return true;
                return false;
            }

            // 1) Viền đá phẳng kín vòng tròn 360° quanh sàn đấu (r = 6.35m)
            for (int i = 0; i < 36; i++)
            {
                float a = i * Mathf.PI * 2f / 36f;
                float x = Mathf.Cos(a) * 6.35f;
                float z = -0.4f + Mathf.Sin(a) * 6.35f;
                var gy = isl.GroundAt(x, z);
                if (!gy.HasValue || NearObstacle(x, z, 0.5f)) continue;
                Color c = Color.Lerp(Rnd.Hex(0xd8ccb2), Rnd.Hex(0xc2b59a), (float)rng.NextDouble());
                AddBox(new Vector3(x, gy.Value + 0.03f, z), new Vector3(0.76f, 0.07f, 0.40f),
                    -a * Mathf.Rad2Deg + 90f, c);
            }

            // 2) Cụm sỏi nhỏ trang trí rải rác quanh rìa đồng cỏ (chừa vùng hồ suối phía trước)
            Color[] meadowRocks = { Rnd.Hex(0xa2aab2), Rnd.Hex(0x8e98a0), Rnd.Hex(0xbcb5a6) };
            for (int i = 0; i < 24; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = 7.4f + (float)(rng.NextDouble() * 3.1f);
                float rx = Mathf.Cos(a) * r;
                float rz = -0.4f + Mathf.Sin(a) * r;
                if (rz > 7.6f && Mathf.Abs(rx) < 2.9f) continue;
                var gy = isl.GroundAt(rx, rz);
                if (!gy.HasValue || !isl.SafeFromEdge(rx, rz, 0.8f) || NearObstacle(rx, rz, 0.7f)) continue;
                float rad = 0.20f + (float)rng.NextDouble() * 0.24f;
                AddPebble(new Vector3(rx, gy.Value + rad * 0.25f, rz), rad * 1.25f, rad * 0.55f, rad,
                    (float)(rng.NextDouble() * 360), meadowRocks[rng.Next(meadowRocks.Length)]);
            }

            // 3) Cụm hoa dại và bụi cỏ low-poly quanh đồng cỏ ngoài vòng chiến đấu
            Color[] petals = { Rnd.Hex(0xfffdf0), Rnd.Hex(0xffd84a), Rnd.Hex(0xff94a8), Rnd.Hex(0xc8a8ff), Rnd.Hex(0xffb86c) };
            Color[] grassCols = { Rnd.Hex(0x4d9434), Rnd.Hex(0x63ad3f), Rnd.Hex(0x78bf48) };
            for (int cIdx = 0; cIdx < 56; cIdx++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = 6.9f + (float)(rng.NextDouble() * 3.8f);
                float cx = Mathf.Cos(a) * r;
                float cz = -0.4f + Mathf.Sin(a) * r;
                if (cz > 7.8f && Mathf.Abs(cx) < 2.7f) continue;
                var gy = isl.GroundAt(cx, cz);
                if (!gy.HasValue || !isl.SafeFromEdge(cx, cz, 0.7f) || NearObstacle(cx, cz, 0.65f)) continue;

                int blades = 3 + rng.Next(2);
                for (int k = 0; k < blades; k++)
                {
                    float bx = cx + (float)(rng.NextDouble() * 0.55 - 0.275);
                    float bz = cz + (float)(rng.NextDouble() * 0.55 - 0.275);
                    float by = isl.GroundAt(bx, bz) ?? gy.Value;
                    float h = 0.22f + (float)rng.NextDouble() * 0.20f;
                    AddBox(new Vector3(bx, by + h * 0.45f, bz), new Vector3(0.08f, h, 0.08f),
                        (float)(rng.NextDouble() * 360), grassCols[rng.Next(grassCols.Length)], 14f);
                }
                Color petal = petals[rng.Next(petals.Length)];
                int flowers = 2 + rng.Next(2);
                for (int k = 0; k < flowers; k++)
                {
                    float fx = cx + (float)(rng.NextDouble() * 0.65 - 0.325);
                    float fz = cz + (float)(rng.NextDouble() * 0.65 - 0.325);
                    float fy = isl.GroundAt(fx, fz) ?? gy.Value;
                    float fh = 0.18f + (float)rng.NextDouble() * 0.14f;
                    AddBox(new Vector3(fx, fy + fh * 0.5f, fz), new Vector3(0.05f, fh, 0.05f), 0f, grassCols[0]);
                    AddPebble(new Vector3(fx, fy + fh + 0.05f, fz), 0.12f, 0.07f, 0.12f, (float)(rng.NextDouble() * 360), petal);
                }
            }

            var mesh = new Mesh { name = "GroundDressing", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            SaveMeshAsset("GroundDressing", mesh);

            var go = new GameObject("TrangTri_MatDat");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        // ---- Đồ trang trí viền phía trước đồng bộ làng quê (bụi cây, bụi hoa, hòm đưa thư, xe kéo) ----
        static void BuildFrontRimProps(Island isl, Transform parent, Material mat)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var cols = new List<Color>();
            var tris = new List<int>();
            var rng = new System.Random(2026);

            void AddBox(Vector3 center, Vector3 size, Quaternion rot, Color col)
            {
                var hs = size * 0.5f;
                Vector3[] p =
                {
                    new(-hs.x, -hs.y, -hs.z), new(hs.x, -hs.y, -hs.z), new(hs.x, hs.y, -hs.z), new(-hs.x, hs.y, -hs.z),
                    new(-hs.x, -hs.y,  hs.z), new(hs.x, -hs.y,  hs.z), new(hs.x, hs.y,  hs.z), new(-hs.x, hs.y,  hs.z),
                };
                int[,] faces =
                {
                    {0, 2, 1, 0, 3, 2}, {4, 5, 6, 4, 6, 7},
                    {0, 1, 5, 0, 5, 4}, {3, 6, 2, 3, 7, 6},
                    {0, 4, 7, 0, 7, 3}, {1, 2, 6, 1, 6, 5},
                };
                Vector3[] fn = { Vector3.back, Vector3.forward, Vector3.down, Vector3.up, Vector3.left, Vector3.right };
                for (int f = 0; f < 6; f++)
                {
                    var wn = rot * fn[f];
                    int[] idx = { faces[f, 0], faces[f, 1], faces[f, 2], faces[f, 3], faces[f, 4], faces[f, 5] };
                    var map = new Dictionary<int, int>();
                    foreach (int vi in idx)
                    {
                        if (!map.TryGetValue(vi, out int nv))
                        {
                            nv = verts.Count;
                            map[vi] = nv;
                            verts.Add(center + rot * p[vi]);
                            norms.Add(wn);
                            cols.Add(col);
                        }
                        tris.Add(nv);
                    }
                }
            }

            void AddPuff(Vector3 pos, float rx, float ry, float rz, float yawDeg, Color col)
            {
                var rot = Quaternion.Euler((float)(rng.NextDouble() * 14 - 7), yawDeg, (float)(rng.NextDouble() * 14 - 7));
                Vector3[] dirs =
                {
                    Vector3.up, Vector3.down,
                    new(1, 0.15f, 0), new(-1, 0.15f, 0), new(0, 0.15f, 1), new(0, 0.15f, -1),
                    new(0.7f, 0.15f, 0.7f), new(-0.7f, 0.15f, 0.7f), new(0.7f, 0.15f, -0.7f), new(-0.7f, 0.15f, -0.7f),
                };
                Vector3 Pt(int i) => pos + rot * Vector3.Scale(dirs[i].normalized, new Vector3(rx, ry, rz));
                int[,] fcs =
                {
                    {0,6,2},{0,4,6},{0,7,4},{0,3,7},{0,9,3},{0,5,9},{0,8,5},{0,2,8},
                    {1,2,6},{1,6,4},{1,4,7},{1,7,3},{1,3,9},{1,9,5},{1,5,8},{1,8,2},
                };
                for (int f = 0; f < fcs.GetLength(0); f++)
                {
                    var v0 = Pt(fcs[f, 0]); var v1 = Pt(fcs[f, 1]); var v2 = Pt(fcs[f, 2]);
                    var n = Vector3.Cross(v1 - v0, v2 - v0).normalized;
                    int tb = verts.Count;
                    verts.Add(v0); verts.Add(v1); verts.Add(v2);
                    norms.Add(n); norms.Add(n); norms.Add(n);
                    cols.Add(col); cols.Add(col); cols.Add(col);
                    tris.Add(tb); tris.Add(tb + 1); tris.Add(tb + 2);
                }
            }

            void AddBush(Vector3 pos, float scale, bool withFlowers)
            {
                Color[] greens = { Rnd.Hex(0x469636), Rnd.Hex(0x5eb246), Rnd.Hex(0x3a7d2e), Rnd.Hex(0x6ec252) };
                AddPuff(pos + new Vector3(0f, 0.32f * scale, 0f), 0.56f * scale, 0.44f * scale, 0.52f * scale, (float)(rng.NextDouble() * 360), greens[0]);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI * 0.5f + (float)(rng.NextDouble() * 0.5);
                    float d = 0.34f * scale;
                    float r = (0.34f + (float)rng.NextDouble() * 0.14f) * scale;
                    AddPuff(pos + new Vector3(Mathf.Cos(a) * d, 0.24f * scale, Mathf.Sin(a) * d), r, r * 0.85f, r, (float)(rng.NextDouble() * 360), greens[rng.Next(greens.Length)]);
                }
                if (withFlowers)
                {
                    Color[] petals = { Rnd.Hex(0xfffdf2), Rnd.Hex(0xffd84a), Rnd.Hex(0xff8da6), Rnd.Hex(0xc8a4ff), Rnd.Hex(0xffa95c) };
                    Color pCol = petals[rng.Next(petals.Length)];
                    for (int i = 0; i < 7; i++)
                    {
                        float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                        float d = (0.14f + (float)rng.NextDouble() * 0.44f) * scale;
                        float fy = (0.42f + (float)rng.NextDouble() * 0.28f) * scale;
                        AddPuff(pos + new Vector3(Mathf.Cos(a) * d, fy, Mathf.Sin(a) * d), 0.12f * scale, 0.08f * scale, 0.12f * scale, (float)(rng.NextDouble() * 360), pCol);
                    }
                }
            }

            void AddMailbox(Vector3 pos, float yawDeg)
            {
                var rot = Quaternion.Euler(0f, yawDeg, 0f);
                Vector3 P(float x, float y, float z) => pos + rot * new Vector3(x, y, z);
                Color wood = Rnd.Hex(0x8c5a34), woodDark = Rnd.Hex(0x694022), boxCol = Rnd.Hex(0xd9483b), roofCol = Rnd.Hex(0xf2e6d0), letterCol = Rnd.Hex(0xfffdf6), flagCol = Rnd.Hex(0xffd43b);
                // Trụ gỗ + thanh chống
                AddBox(P(0f, 0.58f, 0f), new Vector3(0.16f, 1.16f, 0.16f), rot, wood);
                AddBox(P(0f, 0.08f, 0f), new Vector3(0.32f, 0.16f, 0.32f), rot, woodDark);
                AddBox(P(0f, 0.94f, 0.16f), new Vector3(0.12f, 0.12f, 0.42f), rot * Quaternion.Euler(-35f, 0f, 0f), woodDark);
                // Thân hòm thư + mái vòm nhỏ
                AddBox(P(0f, 1.24f, 0.05f), new Vector3(0.46f, 0.36f, 0.72f), rot, boxCol);
                AddBox(P(0f, 1.44f, 0.05f), new Vector3(0.50f, 0.12f, 0.76f), rot, roofCol);
                // Khe thư phía trước + phong thư trắng thò nhẹ ra
                AddBox(P(0f, 1.24f, 0.42f), new Vector3(0.34f, 0.24f, 0.04f), rot, woodDark);
                AddBox(P(0f, 1.26f, 0.46f), new Vector3(0.24f, 0.14f, 0.08f), rot * Quaternion.Euler(10f, 0f, -8f), letterCol);
                // Cần gạt báo thư màu vàng bên hông
                AddBox(P(0.26f, 1.32f, 0.14f), new Vector3(0.05f, 0.28f, 0.05f), rot, flagCol);
                AddBox(P(0.26f, 1.43f, 0.22f), new Vector3(0.05f, 0.12f, 0.16f), rot, flagCol);
            }

            void AddHandcart(Vector3 pos, float yawDeg)
            {
                var rot = Quaternion.Euler(0f, yawDeg, 0f);
                Vector3 P(float x, float y, float z) => pos + rot * new Vector3(x, y, z);
                Color wood = Rnd.Hex(0x9a6439), woodLight = Rnd.Hex(0xb87e4b), iron = Rnd.Hex(0x4a505c), hay = Rnd.Hex(0xe8c45a), sack = Rnd.Hex(0xd6c29b);
                // Sàn xe và 4 thành gỗ nghiêng kiểu xe kéo làng quê
                AddBox(P(0f, 0.46f, 0f), new Vector3(1.15f, 0.10f, 1.55f), rot, wood);
                AddBox(P(-0.56f, 0.74f, 0f), new Vector3(0.09f, 0.50f, 1.55f), rot * Quaternion.Euler(0f, 0f, 10f), woodLight);
                AddBox(P( 0.56f, 0.74f, 0f), new Vector3(0.09f, 0.50f, 1.55f), rot * Quaternion.Euler(0f, 0f, -10f), woodLight);
                AddBox(P(0f, 0.74f, -0.76f), new Vector3(1.18f, 0.50f, 0.09f), rot * Quaternion.Euler(-10f, 0f, 0f), woodLight);
                AddBox(P(0f, 0.68f,  0.76f), new Vector3(1.16f, 0.38f, 0.09f), rot * Quaternion.Euler(10f, 0f, 0f), woodLight);
                // Hai càng kéo phía trước + chân chống phía sau
                AddBox(P(-0.36f, 0.42f, 1.25f), new Vector3(0.09f, 0.09f, 1.05f), rot * Quaternion.Euler(10f, 0f, 0f), wood);
                AddBox(P( 0.36f, 0.42f, 1.25f), new Vector3(0.09f, 0.09f, 1.05f), rot * Quaternion.Euler(10f, 0f, 0f), wood);
                AddBox(P(-0.42f, 0.22f, -0.58f), new Vector3(0.09f, 0.44f, 0.09f), rot, wood);
                AddBox(P( 0.42f, 0.22f, -0.58f), new Vector3(0.09f, 0.44f, 0.09f), rot, wood);
                // Trục + 2 bánh xe gỗ có nan hoa & vành sắt
                AddBox(P(0f, 0.38f, 0.06f), new Vector3(1.48f, 0.08f, 0.08f), rot, iron);
                foreach (float sx in new[] { -0.68f, 0.68f })
                {
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI / 4f;
                        AddBox(P(sx, 0.38f + Mathf.Sin(a) * 0.34f, 0.06f + Mathf.Cos(a) * 0.34f), new Vector3(0.09f, 0.12f, 0.26f),
                            rot * Quaternion.Euler(-a * Mathf.Rad2Deg, 0f, 0f), iron);
                    }
                    AddBox(P(sx, 0.38f, 0.06f), new Vector3(0.06f, 0.66f, 0.08f), rot, wood);
                    AddBox(P(sx, 0.38f, 0.06f), new Vector3(0.06f, 0.08f, 0.66f), rot, wood);
                    AddBox(P(sx, 0.38f, 0.06f), new Vector3(0.12f, 0.16f, 0.16f), rot, iron);
                }
                // Rơm vàng + bao tải hàng nhỏ trên xe
                AddBox(P(-0.14f, 0.72f, -0.18f), new Vector3(0.68f, 0.44f, 0.84f), rot * Quaternion.Euler(0f, 8f, 0f), hay);
                AddPuff(P(0.24f, 0.72f, 0.24f), 0.30f, 0.28f, 0.34f, yawDeg + 20f, sack);
            }

            // Bụi cây xanh (bỏ cờ, rải đều ôm viền trước & hai bên sườn)
            foreach (var (deg, inset, sc) in new (float, float, float)[]
            {
                (28f, 0.7f, 1.15f), (42f, 0.6f, 0.95f), (65f, 0.65f, 1.05f),
                (92f, 0.65f, 1.15f), (132f, 0.65f, 1.1f), (146f, 0.7f, 0.95f),
                (-38f, 0.8f, 1.1f), (-142f, 0.8f, 1.05f),
            })
            {
                var p = RimAt(isl, deg, inset);
                AddBush(new Vector3(p.x, p.y, p.z), sc, false);
            }

            // Bụi hoa nhiều màu rực rỡ dọc mép trước đảo
            foreach (var (deg, inset, sc) in new (float, float, float)[]
            {
                (35f, 0.85f, 0.92f), (55f, 0.75f, 1.05f), (81f, 0.70f, 0.98f),
                (97f, 0.75f, 0.92f), (140f, 0.80f, 1.0f),
            })
            {
                var p = RimAt(isl, deg, inset);
                AddBush(new Vector3(p.x, p.y, p.z), sc, true);
            }

            // Hòm đưa thư gỗ xinh xắn ở rìa trước-trái (48°)
            {
                var p = RimAt(isl, 48f, 0.85f);
                AddMailbox(new Vector3(p.x, p.y, p.z), p.face * Mathf.Rad2Deg - 28f);
                isl.obstacles.Add(new Obstacle { x = p.x, z = p.z, r = 0.42f });
            }

            // Xe kéo gỗ chở rơm & bao tải ở rìa trước-giữa-trái (74°)
            {
                var p = RimAt(isl, 74f, 1.05f);
                AddHandcart(new Vector3(p.x, p.y, p.z), p.face * Mathf.Rad2Deg + 68f);
                isl.obstacles.Add(new Obstacle { x = p.x, z = p.z, r = 0.92f });
            }

            var mesh = new Mesh { name = "FrontRimProps", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            SaveMeshAsset("FrontRimProps", mesh);

            var go = new GameObject("TrangTri_RiaTruoc");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
        }

        // ---- Cụm thác nước có hốc đá suối nguồn + hồ đá (Uber-Stylized-Water) + màn thác dài 24.5m cong 2 lớp ở rìa trước-phải ----
        static (Vector3 lip, Vector3 bot, Vector3 outDir, Vector3 springSplash, float width) BuildRimWaterfall(Island isl, Transform parent, Material rockMat)
        {
            const float wfDeg = 114f; // rìa trước-phải màn hình, hướng chếch rõ về phía camera (+Z)
            var rim = RimAt(isl, wfDeg, 0.22f);
            float rad = wfDeg * Mathf.Deg2Rad;
            Vector3 outDir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)).normalized;
            Vector3 poolCenter = new Vector3(rim.x, 0f, rim.z) - outDir * 1.15f;
            float baseY = Mathf.Max(rim.y, isl.GroundAt(poolCenter.x, poolCenter.z) ?? rim.y);
            poolCenter.y = baseY;

            var holder = new GameObject("Cum_Thac_Nuoc").transform;
            holder.SetParent(parent, false);
            holder.position = poolCenter;
            holder.rotation = Quaternion.LookRotation(outDir, Vector3.up);

            const float poolRx = 2.15f;
            const float poolRz = 1.45f;
            const float waterLocalY = 0.30f;
            const float wfWidth = 3.55f;
            const float wfDrop = 24.5f;   // kéo dài vượt mép dưới màn hình vào biển mây, hết cụt ngủn
            const float wfOut = 2.65f;

            // Vật cản nhẹ quanh cụm hốc đá suối nguồn ở lưng hồ
            Vector3 grottoWorld = holder.TransformPoint(new Vector3(0f, 0f, -poolRz - 0.35f));
            isl.obstacles.Add(new Obstacle { x = grottoWorld.x, z = grottoWorld.z, r = 1.45f });

            // 1) Hốc đá suối nguồn + lòng hồ đá rêu ôm 3 mặt (trong hệ tọa độ cục bộ của Cum_Thac_Nuoc)
            var basinMesh = MakeSpringBasinMesh(0f, 0f, 0f, poolRx, poolRz, waterLocalY);
            SaveMeshAsset("SpringBasin", basinMesh);
            var basinGo = new GameObject("Ho_Da_Ria");
            basinGo.transform.SetParent(holder, false);
            basinGo.AddComponent<MeshFilter>().sharedMesh = basinMesh;
            var basinMr = basinGo.AddComponent<MeshRenderer>();
            basinMr.sharedMaterial = rockMat;
            basinMr.shadowCastingMode = ShadowCastingMode.On;
            basinMr.receiveShadows = true;

            // 2) Mặt nước hồ dùng shader UberStylizedWater (MIT - MatrixRex)
            var uberTexRoot = "Shaders/UberStylizedWater/Textures";
            var foamTex = LoadTex($"{uberTexRoot}/Foam 1.png");
            var noise1 = LoadTex($"{uberTexRoot}/Noise 1.png");
            var noise2 = LoadTex($"{uberTexRoot}/Noise 2.png");
            var noise3 = LoadTex($"{uberTexRoot}/Noise 3.png");
            var normal1 = LoadTex($"{uberTexRoot}/Normal 1.png");
            var caustic1 = LoadTex($"{uberTexRoot}/Caustic 1.png");

            var poolMat = Mat("Dao_MatHo_UberWater", "UberStylizedWater", Color.white, m =>
            {
                m.SetColor("_Color_Shallow", new Color(0.18f, 0.86f, 0.90f, 0.84f));
                m.SetColor("_Color_Deep", new Color(0.05f, 0.46f, 0.78f, 0.96f));
                m.SetFloat("_Water_Depth", 0.75f);
                m.SetFloat("_WorldSpaceDepth", 1f);
                m.SetFloat("_ShoreFade", 1f);
                m.SetFloat("_ShoreFade_Smoothness", 0.16f);

                m.SetFloat("_Enable_SurfaceFoam", 1f);
                m.SetColor("_SurfFoam_Color", new Color(0.95f, 0.99f, 1f, 0.95f));
                if (foamTex != null) m.SetTexture("_SurfFoam_Map", foamTex);
                m.SetFloat("_SurfFoam_Scale", 2.2f);
                m.SetVector("_SurfFoam_Pan", new Vector4(0f, -0.32f, 0f, 0f));
                m.SetFloat("_SurfFoam_Edge", 0.24f);
                m.SetFloat("_SurfFoam_EdgeSmooth", 0.25f);
                if (noise1 != null) m.SetTexture("_SurfaceDistortion_Map", noise1);
                m.SetFloat("_SurfaceDistortion_Scale", 1.5f);
                m.SetFloat("_SurfaceDistortion_Strength", 0.14f);
                m.SetVector("_SurfaceDistortion_Pan", new Vector4(0.15f, -0.25f, 0f, 0f));

                m.SetFloat("_Enable_Intersection", 1f);
                m.SetColor("_InterSec_Color", new Color(0.97f, 0.99f, 1f, 1f));
                m.SetFloat("_InterSec_Width", 0.48f);
                if (noise2 != null) m.SetTexture("_InterSec_Foam_Mask", noise2);
                m.SetFloat("_InterSec_Dissolve", 1.35f);
                m.SetFloat("_InterSec_Foam_Scale", 3.5f);
                m.SetVector("_InterSec_Foam_Pan", new Vector4(0.08f, -0.18f, 0f, 0f));

                m.SetFloat("_ENABLENORMAL", 1f); m.EnableKeyword("_ENABLENORMAL");
                if (normal1 != null) m.SetTexture("_Normal_Map", normal1);
                m.SetFloat("_Normal_Strength", 0.14f);
                m.SetFloat("_Normal_Pan", 0.16f);
                m.SetFloat("_Normal_Scale", 3.2f);

                m.SetFloat("_ENABLECAUSTICS", 1f); m.EnableKeyword("_ENABLECAUSTICS");
                if (caustic1 != null) m.SetTexture("_Caustics_Map", caustic1);
                if (noise3 != null) m.SetTexture("_Caustics_Distortion_Map", noise3);
                m.SetFloat("_Caustics_Scale", 2.2f);
                m.SetFloat("_Caustics_Pan", 0.18f);
                m.SetFloat("_Caustics_Strength", 0.75f);

                m.SetFloat("_ENABLEREFRACTION", 1f); m.EnableKeyword("_ENABLEREFRACTION");
                m.SetFloat("_Refraction_Strength", 0.18f);

                m.SetFloat("_ENABLEWAVE", 1f); m.EnableKeyword("_ENABLEWAVE");
                m.SetFloat("_1st_Wave_Height", 0.022f);
                m.SetFloat("_1st_Wave_Length", 2.6f);
                m.SetFloat("_1st_Wave_Speed", 1.15f);
                m.SetVector("_1st_Wave_Direction", new Vector4(outDir.x, 0f, outDir.z, 0f));
                m.SetFloat("_2nd_Wave_Height", 0.015f);
                m.SetFloat("_2nd_Wave_Length", 3.4f);
                m.SetFloat("_2nd_Wave_Speed", 1.35f);

                m.SetColor("_Specular_Color", new Color(1f, 0.99f, 0.92f, 1f));
                m.SetFloat("_Specular_Size", 0.78f);
                m.SetFloat("_Specular_Hardness", 0.65f);
                m.SetFloat("_Reflection_Strength", 0.25f);
                m.SetFloat("_ENABLEPLANERREFLECTION", 0f); m.DisableKeyword("_ENABLEPLANERREFLECTION");
            });

            var poolMesh = MakePoolSurfaceMesh(0f, waterLocalY, 0f, poolRx * 0.96f, poolRz * 0.96f);
            SaveMeshAsset("SpringPoolWater", poolMesh);
            var poolGo = new GameObject("Mat_Ho_Suoi");
            poolGo.transform.SetParent(holder, false);
            poolGo.AddComponent<MeshFilter>().sharedMesh = poolMesh;
            var poolMr = poolGo.AddComponent<MeshRenderer>();
            poolMr.sharedMaterial = poolMat;
            poolMr.shadowCastingMode = ShadowCastingMode.Off;
            poolMr.receiveShadows = false;

            // 3) Vật liệu thác nước 2 lớp (lõi xanh ngọc + bọt trắng chảy nhanh)
            var coreMat = Mat("Dao_Thac_Loi", "DauTruong/StylizedWaterfallLayer", Color.white, m =>
            {
                if (noise1 != null) m.SetTexture("_NoiseTex", noise1);
                if (foamTex != null) m.SetTexture("_FoamTex", foamTex);
                m.SetFloat("_FlowSpeed", 1.55f);
                m.SetFloat("_Opacity", 0.90f);
                m.SetFloat("_IsFoamVeil", 0f);
                m.SetFloat("_WaveAmp", 0.075f);
                m.renderQueue = (int)RenderQueue.Transparent + 1;
            });
            var veilMat = Mat("Dao_Thac_Bot", "DauTruong/StylizedWaterfallLayer", Color.white, m =>
            {
                if (noise2 != null) m.SetTexture("_NoiseTex", noise2);
                if (foamTex != null) m.SetTexture("_FoamTex", foamTex);
                m.SetFloat("_FlowSpeed", 2.20f);
                m.SetFloat("_Opacity", 0.92f);
                m.SetFloat("_IsFoamVeil", 1f);
                m.SetFloat("_WaveAmp", 0.105f);
                m.renderQueue = (int)RenderQueue.Transparent + 2;
            });

            // 3a) Dòng thác nguồn nhỏ chảy từ hốc đá cao xuống mặt hồ (giải thích nguồn nước hợp lý)
            Vector3 springTopLocal = new Vector3(0f, waterLocalY + 1.15f, -poolRz * 0.85f);
            var springMesh = MakeCurvedWaterfallMesh(springTopLocal, 1.30f, 1.25f, 0.72f, 0f);
            SaveMeshAsset("WaterfallSpring", springMesh);
            var springGo = new GameObject("Thac_Suoi_Nguon");
            springGo.transform.SetParent(holder, false);
            springGo.AddComponent<MeshFilter>().sharedMesh = springMesh;
            var springMr = springGo.AddComponent<MeshRenderer>();
            springMr.sharedMaterial = coreMat;
            springMr.shadowCastingMode = ShadowCastingMode.Off;
            springMr.receiveShadows = false;

            // 3b) Thác chính cong 2 lớp cao 24.5m + dải thác phụ bên cạnh (tạo dáng tầng bậc tự nhiên, không cụt ngủn)
            Vector3 lipLocal = new Vector3(0f, waterLocalY, poolRz * 0.82f);
            Vector3 botLocal = new Vector3(0f, waterLocalY - wfDrop, lipLocal.z + wfOut);

            var coreMesh = MakeCurvedWaterfallMesh(lipLocal, wfWidth, wfDrop, wfOut, 0f);
            var foamMesh = MakeCurvedWaterfallMesh(lipLocal, wfWidth * 0.98f, wfDrop * 0.98f, wfOut, 0.12f);
            var sideMesh = MakeCurvedWaterfallMesh(lipLocal + new Vector3(wfWidth * 0.56f, -0.08f, -0.18f), 1.05f, wfDrop * 0.92f, wfOut * 0.90f, 0.04f);
            SaveMeshAsset("WaterfallCore", coreMesh);
            SaveMeshAsset("WaterfallFoamVeil", foamMesh);
            SaveMeshAsset("WaterfallSideRibbon", sideMesh);

            void AttachLayer(string goName, Mesh m, Material matLayer)
            {
                var go = new GameObject(goName);
                go.transform.SetParent(holder, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = matLayer;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            AttachLayer("Thac_Nuoc_Loi", coreMesh, coreMat);
            AttachLayer("Thac_Nuoc_Bot", foamMesh, veilMat);
            AttachLayer("Thac_Nuoc_Phu", sideMesh, veilMat);

            Vector3 lipWorld = holder.TransformPoint(lipLocal);
            Vector3 botWorld = holder.TransformPoint(botLocal);
            Vector3 springSplashWorld = holder.TransformPoint(new Vector3(0f, waterLocalY, -poolRz * 0.35f));
            return (lipWorld, botWorld, outDir, springSplashWorld, wfWidth);
        }

        // Tạo lòng hồ đá sẫm + vành đá low-poly ôm 3 phía hồ (chừa miệng tràn nước phía trước +Z)
        static Mesh MakeSpringBasinMesh(float cx, float baseY, float cz, float rx, float rz, float waterY)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var cols = new List<Color>();
            var tris = new List<int>();
            var rng = new System.Random(108);

            // Đáy hồ đá ngọc sẫm nằm dưới mặt nước ~0.3m để UberStylizedWater hiện màu sâu-nông & caustics rõ đẹp
            const int seg = 28;
            int centerIdx = verts.Count;
            verts.Add(new Vector3(cx, baseY - 0.08f, cz));
            norms.Add(Vector3.up);
            cols.Add(Rnd.Hex(0x2a545e));

            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                float px = cx + Mathf.Cos(a) * rx * 1.04f;
                float pz = cz + Mathf.Sin(a) * rz * 1.04f;
                verts.Add(new Vector3(px, baseY + 0.04f, pz));
                norms.Add(Vector3.up);
                cols.Add(Rnd.Hex(0x4e6c64));
            }
            for (int i = 0; i < seg; i++)
            {
                tris.Add(centerIdx);
                tris.Add(centerIdx + 1 + i + 1);
                tris.Add(centerIdx + 1 + i);
            }

            // Vòng đá tảng thấp bo quanh mặt sau & hai bên hông hồ (góc -195°..+15°, bỏ trống miệng tràn phía +Z quanh 90°)
            void AddRock(Vector3 pos, float sx, float sy, float sz, float yaw, Color col)
            {
                var rot = Quaternion.Euler((float)(rng.NextDouble() * 14 - 7), yaw, (float)(rng.NextDouble() * 14 - 7));
                Vector3[] dirs =
                {
                    Vector3.up, Vector3.down,
                    new(1, 0.2f, 0), new(-1, 0.2f, 0), new(0, 0.2f, 1), new(0, 0.2f, -1),
                    new(0.7f, 0.2f, 0.7f), new(-0.7f, 0.2f, 0.7f), new(0.7f, 0.2f, -0.7f), new(-0.7f, 0.2f, -0.7f),
                };
                Vector3 Pt(int k) => pos + rot * Vector3.Scale(dirs[k].normalized, new Vector3(sx, sy, sz));
                int[,] fcs =
                {
                    {0,6,2},{0,4,6},{0,7,4},{0,3,7},{0,9,3},{0,5,9},{0,8,5},{0,2,8},
                    {1,2,6},{1,6,4},{1,4,7},{1,7,3},{1,3,9},{1,9,5},{1,5,8},{1,8,2},
                };
                for (int f = 0; f < fcs.GetLength(0); f++)
                {
                    var v0 = Pt(fcs[f, 0]); var v1 = Pt(fcs[f, 1]); var v2 = Pt(fcs[f, 2]);
                    var n = Vector3.Cross(v1 - v0, v2 - v0).normalized;
                    int tb = verts.Count;
                    verts.Add(v0); verts.Add(v1); verts.Add(v2);
                    norms.Add(n); norms.Add(n); norms.Add(n);
                    cols.Add(col); cols.Add(col); cols.Add(col);
                    tris.Add(tb); tris.Add(tb + 1); tris.Add(tb + 2);
                }
            }

            Color[] rockPalette = { Rnd.Hex(0x9ca5ad), Rnd.Hex(0x88939c), Rnd.Hex(0xb4aea0), Rnd.Hex(0x768c74) };
            for (int i = 0; i < 16; i++)
            {
                float t = i / 15f;
                // Chạy từ mép trái miệng thác (148°) vòng qua lưng hồ (-90°) tới mép phải miệng thác (32°)
                float deg = Mathf.Lerp(148f, 392f, t);
                float a = deg * Mathf.Deg2Rad;
                float px = cx + Mathf.Cos(a) * (rx + 0.14f);
                float pz = cz + Mathf.Sin(a) * (rz + 0.14f);
                bool nearLip = t < 0.14f || t > 0.86f;
                float sx = nearLip ? 0.62f : (0.48f + (float)rng.NextDouble() * 0.25f);
                float sy = nearLip ? 0.52f : (0.36f + (float)rng.NextDouble() * 0.24f);
                float sz = nearLip ? 0.56f : (0.44f + (float)rng.NextDouble() * 0.22f);
                AddRock(new Vector3(px, baseY + sy * 0.42f, pz), sx, sy, sz,
                    (float)(rng.NextDouble() * 360), rockPalette[rng.Next(rockPalette.Length)]);
            }

            // Hai tảng đá ngập nửa nước ngay gần mép tràn & tảng chia nhánh thác phụ
            AddRock(new Vector3(cx - 1.25f, waterY - 0.04f, cz + rz * 0.55f), 0.44f, 0.30f, 0.38f, 35f, rockPalette[0]);
            AddRock(new Vector3(cx + 1.42f, waterY + 0.06f, cz + rz * 0.72f), 0.52f, 0.38f, 0.44f, -22f, rockPalette[1]);

            // Hốc đá suối nguồn cao tầng ở lưng hồ (-Z cục bộ) để dòng nước chảy ra hợp lý và tự nhiên
            AddRock(new Vector3(cx - 1.15f, baseY + 0.78f, cz - rz - 0.15f), 0.95f, 0.92f, 0.85f, 18f, Rnd.Hex(0x8c969e));
            AddRock(new Vector3(cx + 1.12f, baseY + 0.72f, cz - rz - 0.10f), 0.90f, 0.86f, 0.82f, -24f, Rnd.Hex(0x9ca5ad));
            AddRock(new Vector3(cx, baseY + 1.18f, cz - rz - 0.48f), 1.35f, 0.95f, 0.92f, 8f, Rnd.Hex(0x7e8a92));
            AddRock(new Vector3(cx - 0.55f, baseY + 1.48f, cz - rz - 0.35f), 0.75f, 0.55f, 0.65f, 42f, Rnd.Hex(0x529b3e)); // mảng rêu + bụi xanh phủ đỉnh hốc đá
            AddRock(new Vector3(cx + 0.65f, baseY + 1.38f, cz - rz - 0.30f), 0.68f, 0.48f, 0.60f, -30f, Rnd.Hex(0x64b049));
            AddRock(new Vector3(cx - 1.65f, baseY + 0.55f, cz - rz + 0.45f), 0.62f, 0.52f, 0.58f, 15f, Rnd.Hex(0x4a9438));
            AddRock(new Vector3(cx + 1.62f, baseY + 0.52f, cz - rz + 0.50f), 0.60f, 0.48f, 0.55f, -15f, Rnd.Hex(0x5eb246));

            var mesh = new Mesh { name = "SpringBasin", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Mặt lưới oval chia mịn cho UberStylizedWater (đủ đỉnh để sóng Gerstner mượt)
        static Mesh MakePoolSurfaceMesh(float cx, float y, float cz, float rx, float rz)
        {
            const int rings = 6, segs = 28;
            var verts = new List<Vector3> { new Vector3(cx, y, cz) };
            var norms = new List<Vector3> { Vector3.up };
            var uvs = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var tris = new List<int>();

            for (int r = 1; r <= rings; r++)
            {
                float kr = r / (float)rings;
                for (int s = 0; s < segs; s++)
                {
                    float a = s * Mathf.PI * 2f / segs;
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    verts.Add(new Vector3(cx + ca * rx * kr, y, cz + sa * rz * kr));
                    norms.Add(Vector3.up);
                    uvs.Add(new Vector2(0.5f + ca * 0.5f * kr, 0.5f + sa * 0.5f * kr));
                }
            }
            for (int s = 0; s < segs; s++)
            {
                int next = (s + 1) % segs;
                tris.Add(0); tris.Add(1 + next); tris.Add(1 + s);
            }
            for (int r = 1; r < rings; r++)
            {
                int prevStart = 1 + (r - 1) * segs;
                int curStart = 1 + r * segs;
                for (int s = 0; s < segs; s++)
                {
                    int next = (s + 1) % segs;
                    int a = prevStart + s, b = prevStart + next, c = curStart + s, d = curStart + next;
                    tris.Add(a); tris.Add(b); tris.Add(d);
                    tris.Add(a); tris.Add(d); tris.Add(c);
                }
            }

            var mesh = new Mesh { name = "SpringPoolWater" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Lưới thác nước cong parabol 3D (u: ngang 0..1, v: dọc từ đỉnh xuống đáy 0..1)
        static Mesh MakeCurvedWaterfallMesh(Vector3 lipCenter, float width, float dropHeight, float forwardArc, float normalOffset)
        {
            const int cols = 26, rows = 24;
            var verts = new List<Vector3>((cols + 1) * (rows + 1));
            var norms = new List<Vector3>((cols + 1) * (rows + 1));
            var uvs = new List<Vector2>((cols + 1) * (rows + 1));
            var tris = new List<int>(cols * rows * 6);

            Vector3 Spine(float v)
            {
                // Đường cong mượt: nước lướt ngang ra khỏi mép hồ rồi đổ cong dần thành thác thẳng đứng
                float z = lipCenter.z + forwardArc * (1f - Mathf.Pow(1f - v, 2.45f));
                float y = lipCenter.y - dropHeight * Mathf.Pow(v, 1.55f);
                return new Vector3(lipCenter.x, y, z);
            }

            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows;
                Vector3 p = Spine(v);
                Vector3 pPrev = Spine(Mathf.Max(0f, v - 0.01f));
                Vector3 pNext = Spine(Mathf.Min(1f, v + 0.01f));
                Vector3 tang = (pNext - pPrev).normalized;
                // Pháp tuyến luôn hướng mượt ra phía trên và phía trước (+Y/+Z)
                Vector3 curveNorm = Vector3.Cross(tang, Vector3.right).normalized;

                // Thân thác hơi loe nhẹ xuống dưới để tự nhiên như màn nước tung sương
                float rowWidth = width * (0.94f + 0.18f * Mathf.SmoothStep(0f, 1f, v));
                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols;
                    float xOff = (u - 0.5f) * rowWidth;
                    // Độ phồng 3D nhẹ ở giữa dải thác để không phẳng lì
                    float arch = Mathf.Sin(u * Mathf.PI) * 0.28f * (0.35f + 0.65f * Mathf.Sin(v * Mathf.PI * 0.8f));
                    Vector3 sideNorm = (curveNorm + Vector3.right * ((u - 0.5f) * 0.35f)).normalized;
                    Vector3 wp = p + new Vector3(xOff, 0f, 0f) + curveNorm * arch + sideNorm * normalOffset;
                    verts.Add(wp);
                    norms.Add(sideNorm);
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = cols + 1;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int i0 = r * stride + c;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i1); tris.Add(i3);
                    tris.Add(i0); tris.Add(i3); tris.Add(i2);
                }

            var mesh = new Mesh { name = normalOffset > 0f ? "WaterfallFoamVeil" : "WaterfallCore" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---- Đám mây low-poly bồng bềnh quanh đảo và ôm dòng thác ----
        static Transform[] BuildFloatingClouds(Transform parent, Material mat, Vector3 wfLip, Vector3 wfBot, Vector3 wfDir)
        {
            var holder = new GameObject("May_Troi").transform;
            holder.SetParent(parent, false);

            var puffMesh = MakeCloudMesh();
            SaveMeshAsset("CloudPuff", puffMesh);

            Vector3 midWf = Vector3.Lerp(wfLip, wfBot, 0.52f) + wfDir * 0.9f;
            Vector3 rightWf = Vector3.Cross(Vector3.up, wfDir).normalized;

            var defs = new (Vector3 pos, Vector3 scale, float yaw)[]
            {
                // Cụm mây bồng bềnh ôm lưng chừng & chân thác để dòng thác hòa vào biển mây
                (midWf - rightWf * 2.1f + Vector3.down * 1.2f, new Vector3(3.4f, 1.55f, 2.5f), 12f),
                (midWf + rightWf * 2.2f + Vector3.down * 2.0f, new Vector3(3.6f, 1.65f, 2.6f), -16f),
                (midWf + Vector3.down * 4.5f + wfDir * 0.8f,   new Vector3(4.5f, 1.85f, 3.0f), 4f),
                // Mây quanh bầu trời phía xa và bên dưới đảo
                (new Vector3(-18.5f, -7.5f, -10f), new Vector3(4.6f, 1.8f, 3.2f), 25f),
                (new Vector3( 19.0f, -6.5f,  -8f), new Vector3(4.2f, 1.7f, 3.0f), -20f),
                (new Vector3(-15.5f, -12.5f,  9f), new Vector3(3.8f, 1.5f, 2.8f), 15f),
                (new Vector3( 16.0f, -11.8f, 10f), new Vector3(4.0f, 1.6f, 2.9f), -12f),
                (new Vector3(  0.0f, -14.5f, -20f), new Vector3(5.6f, 2.0f, 3.5f), 5f),
            };

            var list = new Transform[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                var go = new GameObject("May_" + i);
                go.transform.SetParent(holder, false);
                go.transform.localPosition = defs[i].pos;
                go.transform.localScale = defs[i].scale;
                go.transform.localRotation = Quaternion.Euler(0f, defs[i].yaw, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = puffMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                list[i] = go.transform;
            }
            return list;
        }

        static Mesh MakeCloudMesh()
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var sphere = tmp.GetComponent<MeshFilter>().sharedMesh;
            var sv = sphere.vertices;
            var sn = sphere.normals;
            var st = sphere.triangles;
            Object.DestroyImmediate(tmp);

            var puffs = new (Vector3 c, Vector3 s)[]
            {
                (new Vector3( 0.00f,  0.15f,  0.00f), new Vector3(1.15f, 0.78f, 0.95f)),
                (new Vector3(-0.78f, -0.02f,  0.10f), new Vector3(0.82f, 0.60f, 0.75f)),
                (new Vector3( 0.80f, -0.04f, -0.05f), new Vector3(0.85f, 0.62f, 0.76f)),
                (new Vector3( 0.22f,  0.30f, -0.25f), new Vector3(0.72f, 0.56f, 0.68f)),
                (new Vector3(-0.32f,  0.22f,  0.30f), new Vector3(0.68f, 0.52f, 0.65f)),
            };

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var cols = new List<Color>();
            var tris = new List<int>();
            Color topCol = new Color(1f, 1f, 1f, 1f);
            Color botCol = new Color(0.83f, 0.92f, 1f, 1f);

            foreach (var p in puffs)
            {
                int b = verts.Count;
                for (int i = 0; i < sv.Length; i++)
                {
                    var v = Vector3.Scale(sv[i], p.s) + p.c;
                    var n = Vector3.Scale(sn[i], new Vector3(1f / p.s.x, 1f / p.s.y, 1f / p.s.z)).normalized;
                    verts.Add(v);
                    norms.Add(n);
                    cols.Add(Color.Lerp(botCol, topCol, Mathf.Clamp01(n.y * 0.65f + 0.55f)));
                }
                for (int i = 0; i < st.Length; i++) tris.Add(b + st[i]);
            }

            var mesh = new Mesh { name = "CloudPuff", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static bool Prop(GameAssets a, string name, float k, Transform parent, Vector3 pos, float yaw)
        {
            var src = a.Prop(name);
            if (src == null) return false;
            var o = (GameObject)PrefabUtility.InstantiatePrefab(src);
            o.transform.SetParent(parent, false);
            o.transform.localScale = Vector3.one * k;
            o.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f));
            foreach (var r in o.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true; }
            return true;
        }

        static (float x, float z, float y, float face) RimAt(Island isl, float deg, float inset)
        {
            float a = deg * Mathf.Deg2Rad;
            float r = isl.radius;
            while (r > 2f && !isl.OnIsland(Mathf.Cos(a) * r, Mathf.Sin(a) * r)) r -= 0.15f;
            float x = Mathf.Cos(a) * (r - inset), z = Mathf.Sin(a) * (r - inset);
            return (x, z, isl.GroundAt(x, z) ?? 0f, Mathf.Atan2(-Mathf.Cos(a), -Mathf.Sin(a)));
        }

        static void PlaceOnTop(GameObject obj, float targetWidth, float y)
        {
            var b = FighterBody.MeasureBounds(obj);
            float w = Mathf.Max(b.size.x, b.size.z);
            if (w < 0.0001f) w = 1f;
            obj.transform.localScale *= targetWidth / w;
            var b2 = FighterBody.MeasureBounds(obj);
            obj.transform.position += new Vector3(-b2.center.x, y - b2.max.y, -b2.center.z);
        }

        /// <summary>Bắn tia từ trên xuống để lấy mặt sàn đi được (chỉ lấy phần gần đỉnh, bỏ thác nước, sườn đá).</summary>
        static void Measure(GameObject obj, Island isl)
        {
            var cols = new List<MeshCollider>();
            foreach (var mf in obj.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var c = mf.gameObject.AddComponent<MeshCollider>();
                c.sharedMesh = mf.sharedMesh;
                cols.Add(c);
            }
            Physics.SyncTransforms();

            var box = FighterBody.MeasureBounds(obj);
            float top = box.max.y;
            float ext = Mathf.Max(Mathf.Abs(box.min.x), box.max.x, Mathf.Abs(box.min.z), box.max.z);
            isl.step = 0.4f;
            isl.min = -ext;
            isl.size = Mathf.CeilToInt(ext * 2f / isl.step);
            var h = new float[isl.size * isl.size];
            for (int k = 0; k < h.Length; k++) h[k] = float.NaN;
            float maxR = 0f;
            for (int j = 0; j < isl.size; j++)
                for (int i = 0; i < isl.size; i++)
                {
                    float x = isl.min + (i + 0.5f) * isl.step, z = isl.min + (j + 0.5f) * isl.step;
                    if (Physics.Raycast(new Vector3(x, top + 5f, z), Vector3.down, out var hit, 100f) && hit.point.y > top - 4f && hit.normal.y > 0.55f)
                    {
                        h[j * isl.size + i] = hit.point.y - top;
                        maxR = Mathf.Max(maxR, Mathf.Sqrt(x * x + z * z));
                    }
                }
            // gọt 1 ô ở mép để chân không lơ lửng ngoài viền cỏ
            var keep = (float[])h.Clone();
            int n = isl.size;
            for (int j = 1; j < n - 1; j++)
                for (int i = 1; i < n - 1; i++)
                {
                    int k = j * n + i;
                    if (float.IsNaN(keep[k])) continue;
                    if (float.IsNaN(keep[k - 1]) || float.IsNaN(keep[k + 1]) || float.IsNaN(keep[k - n]) || float.IsNaN(keep[k + n])) h[k] = float.NaN;
                }
            isl.heights = h;
            isl.radius = maxR > 1f ? maxR : 12f;
            isl.obstacles = new List<Obstacle>();
            foreach (var c in cols) Object.DestroyImmediate(c);
            int walk = h.Count(v => !float.IsNaN(v));
            if (walk == 0) Debug.LogError("[Setup] Đo mặt đảo không được ô nào: kiểm tra model đảo hoặc va chạm.");
        }

        static void UseOldInput()
        {
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (ps == null) return;
            var so = new SerializedObject(ps);
            var p = so.FindProperty("activeInputHandler");
            if (p == null || p.intValue == 0) return;
            p.intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
