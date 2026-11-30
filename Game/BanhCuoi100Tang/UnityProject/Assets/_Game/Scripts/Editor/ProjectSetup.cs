using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BanhCuoi100Tang.EditorTools
{
    /// <summary>
    /// Dựng project Bánh Cưới 100 Tầng (Phase 5 Real 3D Cake Tiers + Clean 3-Effect Studio):
    /// - Nạp toàn bộ tầng bánh 3D thật (Tiny Treats, Reodesuxz Bakery, Kenney FoodKit, Quaternius Cakes)
    ///   và 5 lát bánh 3D thật với smooth normals 60° + vật liệu Candy-Gloss URP/Lit đồng nhất.
    /// - Nạp 8 VFX Particle materials + toàn bộ BGM/SFX vào Assets/_Game/Resources/GameAssets.asset.
    /// - Dựng scene Main.unity chính diện (front-facing) sạch gọn với ánh sáng studio 3 điểm & bục sân khấu cưới.
    /// Batchmode: -executeMethod BanhCuoi100Tang.EditorTools.ProjectSetup.Run
    /// </summary>
    public static class ProjectSetup
    {
        const string Root = "Assets/_Game";
        const string ScenePath = Root + "/Scenes/Main.unity";
        const string TexturesDir = Root + "/Art/Textures";
        const string VfxTexturesDir = Root + "/VFX/Textures";
        const string TinyTreatsDir = Root + "/Art/Food/TinyTreats_BakedGoods";
        const string ReodesuxzDir = Root + "/Art/Food/Reodesuxz_BakeryCakes";
        const string QuaterniusCakesDir = Root + "/Art/Food/Quaternius_Cakes";
        const string FoodDir = Root + "/Art/Food/Kenney_FoodKit";

        [MenuItem("Banh Cuoi 100 Tang/Setup project (tạo lại scene Main)")]
        public static void Run()
        {
            foreach (var dir in new[] { "Settings", "Materials", "Materials/AutoURP", "Materials/VFX", "Resources", "Scenes", "Prefabs" })
            {
                Directory.CreateDirectory(Path.Combine(Root, dir));
            }
            AssetDatabase.Refresh();

            EnsureUrp();
            var assets = EnsureGameAssets();
            BuildScene(assets);

            PlayerSettings.companyName = "TikTool";
            PlayerSettings.productName = "BanhCuoi100Tang";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1080;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.visibleInBackground = true;

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetup] Hoàn tất Phase 5 Real-Cake Studio Bánh Cưới 100 Tầng! Scene: " + ScenePath);
        }

        static void EnsureUrp()
        {
            const string assetPath = Root + "/Settings/URP_Asset.asset";
            const string rendererPath = Root + "/Settings/URP_Renderer.asset";
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (rp == null)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, rendererPath);
                }
                rp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(rp, assetPath);
            }

            rp.msaaSampleCount = 4;
            rp.shadowDistance = 75f;
            rp.supportsHDR = false;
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

        static Texture2D LoadSurfaceTexture(string assetPath, bool repeat = true, bool alphaTransparency = false)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
                if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
                TextureWrapMode desiredWrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                if (importer.wrapMode != desiredWrap) { importer.wrapMode = desiredWrap; dirty = true; }
                if (importer.alphaIsTransparency != alphaTransparency) { importer.alphaIsTransparency = alphaTransparency; dirty = true; }
                bool wantMip = !alphaTransparency;
                if (importer.mipmapEnabled != wantMip) { importer.mipmapEnabled = wantMip; dirty = true; }
                if (dirty) importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        static Material EnsureLitMat(string name, Color color, Texture2D baseMap = null, float metallic = 0f, float smoothness = 0.42f)
        {
            string path = $"{Root}/Materials/{name}.mat";
            string dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (m == null)
            {
                m = new Material(urpLit);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (urpLit != null && m.shader != urpLit)
            {
                m.shader = urpLit;
            }

            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", baseMap);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material EnsureParticleMat(string name, Texture2D tex, bool additive)
        {
            string path = $"{Root}/Materials/VFX/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (shader != null && m.shader != shader)
            {
                m.shader = shader;
            }

            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material EnsureSkyDomeMat()
        {
            string path = $"{Root}/Materials/SkyDome_Gradient.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (shader != null && m.shader != shader)
            {
                m.shader = shader;
            }

            m.SetTexture("_BaseMap", null);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 1f);
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Background;
            m.SetOverrideTag("RenderType", "Opaque");
            EditorUtility.SetDirty(m);
            return m;
        }

        static string SanitizeName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "Mat";
            char[] buf = raw.ToCharArray();
            for (int i = 0; i < buf.Length; i++)
            {
                char c = buf[i];
                if (!char.IsLetterOrDigit(c) && c != '_' && c != '-') buf[i] = '_';
            }
            return new string(buf);
        }

        /// <summary>
        /// Ép smooth normals 60° (ModelImporterNormals.Calculate) + remap toàn bộ vật liệu nhúng sang Candy-Gloss URP/Lit.
        /// </summary>
        static GameObject LoadUnifiedCakeModel(string assetPath, Material sharedOverride, float smoothness = 0.42f)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (importer != null)
            {
                bool changed = false;

                if (importer.importNormals != ModelImporterNormals.Calculate)
                {
                    importer.importNormals = ModelImporterNormals.Calculate;
                    changed = true;
                }
                if (Mathf.Abs(importer.normalSmoothingAngle - 60f) > 0.5f)
                {
                    importer.normalSmoothingAngle = 60f;
                    changed = true;
                }

                var subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
                var existingMap = importer.GetExternalObjectMap();
                string modelTag = SanitizeName(Path.GetFileNameWithoutExtension(assetPath));

                foreach (var obj in subAssets)
                {
                    var srcMat = obj as Material;
                    if (srcMat == null) continue;

                    Material targetMat = sharedOverride;
                    if (targetMat == null)
                    {
                        Color baseCol = Color.white;
                        if (srcMat.HasProperty("_BaseColor")) baseCol = srcMat.GetColor("_BaseColor");
                        else if (srcMat.HasProperty("_Color")) baseCol = srcMat.GetColor("_Color");
                        if (baseCol.maxColorComponent < 0.02f) baseCol = new Color(0.18f, 0.14f, 0.12f, 1f);

                        Texture2D tex = null;
                        if (srcMat.HasProperty("_BaseMap")) tex = srcMat.GetTexture("_BaseMap") as Texture2D;
                        if (tex == null && srcMat.HasProperty("_MainTex")) tex = srcMat.GetTexture("_MainTex") as Texture2D;

                        string matName = $"AutoURP/{modelTag}_{SanitizeName(srcMat.name)}";
                        targetMat = EnsureLitMat(matName, baseCol, tex, 0f, smoothness);
                    }

                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), srcMat.name);
                    if (!existingMap.TryGetValue(id, out var currentObj) || currentObj != targetMat)
                    {
                        importer.AddRemap(id, targetMat);
                        changed = true;
                    }
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        }

        static void AddIfLoaded(List<GameObject> list, GameObject go)
        {
            if (go != null) list.Add(go);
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

            // 1. Nhạc nền Kevin MacLeod (CC-BY 4.0) & SFX
            a.bgmNormal = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/bgm_monkeys_spinning_monkeys.mp3");
            a.bgmIntense = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/bgm_run_amok.mp3");
            a.bgmSneaky = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/bgm_sneaky_snitch.mp3");

            var sfxList = new List<NamedAudioClip>();
            string sfxFolder = Root + "/Audio/SFX";
            if (Directory.Exists(Path.GetFullPath(sfxFolder)))
            {
                string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { sfxFolder });
                foreach (string guid in guids)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
                    if (clip == null) continue;
                    sfxList.Add(new NamedAudioClip { key = Path.GetFileNameWithoutExtension(assetPath), clip = clip });
                }
            }
            a.sfxClips = sfxList.ToArray();

            // 2. Texture Đế & Bánh
            a.texCakeSponge = LoadSurfaceTexture(TexturesDir + "/tex_cake_sponge.png", repeat: true);
            a.texCakeDaLon = LoadSurfaceTexture(TexturesDir + "/tex_cake_dalon.png", repeat: true);
            a.texCakeBanhChung = LoadSurfaceTexture(TexturesDir + "/tex_cake_banhchung.png", repeat: true);
            a.texBasePedestal = LoadSurfaceTexture(TexturesDir + "/tex_base_pedestal.png", repeat: true);

            // 3. 8 Texture VFX & 8 Material URP Particles
            a.fxConfettiTex = LoadSurfaceTexture(VfxTexturesDir + "/fx_confetti.png", repeat: false, alphaTransparency: true);
            a.fxFireTex = LoadSurfaceTexture(VfxTexturesDir + "/fx_fire.png", repeat: false, alphaTransparency: true);
            a.fxSmokeTex = LoadSurfaceTexture(VfxTexturesDir + "/fx_smoke.png", repeat: false, alphaTransparency: true);
            a.fxStarTex = LoadSurfaceTexture(VfxTexturesDir + "/fx_star.png", repeat: false, alphaTransparency: true);
            a.fxGlowTex = LoadSurfaceTexture(VfxTexturesDir + "/fx_glow.png", repeat: false, alphaTransparency: true);
            a.fxCreamSplatTex = LoadSurfaceTexture(VfxTexturesDir + "/fx_cream_splat.png", repeat: false, alphaTransparency: true);
            a.fxImpactRingTex = LoadSurfaceTexture(VfxTexturesDir + "/fx_impact_ring.png", repeat: false, alphaTransparency: true);
            a.fxCrackDecalTex = LoadSurfaceTexture(VfxTexturesDir + "/fx_crack_decal.png", repeat: false, alphaTransparency: true);

            a.fxFireMaterial = EnsureParticleMat("FX_Fire_Add", a.fxFireTex, additive: true);
            a.fxGlowMaterial = EnsureParticleMat("FX_Glow_Add", a.fxGlowTex, additive: true);
            a.fxImpactRingMaterial = EnsureParticleMat("FX_ImpactRing_Add", a.fxImpactRingTex, additive: true);
            a.fxStarMaterial = EnsureParticleMat("FX_Star_Add", a.fxStarTex, additive: true);
            a.fxConfettiMaterial = EnsureParticleMat("FX_Confetti_Alpha", a.fxConfettiTex, additive: false);
            a.fxSmokeMaterial = EnsureParticleMat("FX_Smoke_Alpha", a.fxSmokeTex, additive: false);
            a.fxCreamSplatMaterial = EnsureParticleMat("FX_CreamSplat_Alpha", a.fxCreamSplatTex, additive: false);
            a.fxCrackDecalMaterial = EnsureParticleMat("FX_CrackDecal_Alpha", a.fxCrackDecalTex, additive: false);

            // 4. Shared Candy-Gloss URP/Lit Materials
            var tinyTreatsTex = LoadSurfaceTexture(TinyTreatsDir + "/tiny_treats_texture_1.png", repeat: false);
            var foodColormap = LoadSurfaceTexture(FoodDir + "/Textures/colormap.png", repeat: false);

            a.cakeBaseMaterial = EnsureLitMat("Cake_Sponge", Color.white, a.texCakeSponge, 0f, 0.36f);
            a.cakeDalonMaterial = EnsureLitMat("Cake_DaLon", Color.white, a.texCakeDaLon, 0f, 0.40f);
            a.cakeBanhChungMaterial = EnsureLitMat("Cake_BanhChung", Color.white, a.texCakeBanhChung, 0f, 0.32f);
            a.cakeFrostingMaterial = EnsureLitMat("Cake_Frosting", new Color32(0xFF, 0xF6, 0xE6, 0xFF), null, 0f, 0.56f);
            a.pedestalMaterial = EnsureLitMat("Pedestal_Ornate", Color.white, a.texBasePedestal, 0.22f, 0.52f);
            a.groundMaterial = EnsureLitMat("Studio_StageFloor", new Color32(0xF6, 0xDF, 0xD2, 0xFF), null, 0f, 0.36f);
            a.tinyTreatsMaterial = EnsureLitMat("CandyToy_TinyTreats", Color.white, tinyTreatsTex, 0f, 0.44f);
            a.foodKitMaterial = EnsureLitMat("CandyToy_FoodKit", Color.white, foodColormap, 0f, 0.42f);
            a.skyDomeMaterial = EnsureSkyDomeMat();

            // 5. 6 Tầng bánh 3D thật đẹp nhất (flat-topped, plateless, loại bỏ cheesecake & pancakes)
            var tierList = new List<GameObject>();
            AddIfLoaded(tierList, LoadUnifiedCakeModel(TinyTreatsDir + "/cake_strawberry.fbx", a.tinyTreatsMaterial, 0.44f));
            AddIfLoaded(tierList, LoadUnifiedCakeModel(TinyTreatsDir + "/cake_chocolate.fbx", a.tinyTreatsMaterial, 0.44f));
            AddIfLoaded(tierList, LoadUnifiedCakeModel(ReodesuxzDir + "/cake_pink_berry.fbx", null, 0.42f));
            AddIfLoaded(tierList, LoadUnifiedCakeModel(ReodesuxzDir + "/cake_ganache_pink.fbx", null, 0.44f));
            AddIfLoaded(tierList, LoadUnifiedCakeModel(ReodesuxzDir + "/cake_macaron_pink.fbx", null, 0.44f));
            AddIfLoaded(tierList, LoadUnifiedCakeModel(FoodDir + "/cake.fbx", a.foodKitMaterial, 0.42f));
            a.cakeTierPrefabs = tierList.ToArray();

            // 6. 5 Lát bánh 3D thật cho mảnh vỡ / cắt bánh bay ra
            var sliceList = new List<GameObject>();
            AddIfLoaded(sliceList, LoadUnifiedCakeModel(TinyTreatsDir + "/cake_strawberry_slice.fbx", a.tinyTreatsMaterial, 0.44f));
            AddIfLoaded(sliceList, LoadUnifiedCakeModel(TinyTreatsDir + "/cake_chocolate_slice.fbx", a.tinyTreatsMaterial, 0.44f));
            AddIfLoaded(sliceList, LoadUnifiedCakeModel(TinyTreatsDir + "/cake_birthday_slice.fbx", a.tinyTreatsMaterial, 0.44f));
            AddIfLoaded(sliceList, LoadUnifiedCakeModel(ReodesuxzDir + "/slice_strawberry_pink.fbx", null, 0.42f));
            AddIfLoaded(sliceList, LoadUnifiedCakeModel(ReodesuxzDir + "/slice_choco_cream.fbx", null, 0.42f));
            a.cakeSlicePrefabs = sliceList.ToArray();

            // 7. Bánh sinh nhật có nến (CHỈ dùng cho đỉnh thắng / trang trí đặc biệt, không xếp giữa tháp)
            var heroList = new List<GameObject>();
            AddIfLoaded(heroList, LoadUnifiedCakeModel(TinyTreatsDir + "/cake_birthday.fbx", a.tinyTreatsMaterial, 0.44f));
            AddIfLoaded(heroList, LoadUnifiedCakeModel(FoodDir + "/cake-birthday.fbx", a.foodKitMaterial, 0.42f));
            AddIfLoaded(heroList, LoadUnifiedCakeModel(ReodesuxzDir + "/cake_white_candles.fbx", null, 0.42f));
            a.heroCakePrefabs = heroList.ToArray();

            // Dọn sạch các mảng cũ không dùng ở Phase 5
            a.foodToppingPrefabs = Array.Empty<GameObject>();
            a.tinyTreatsToppingPrefabs = Array.Empty<GameObject>();
            a.strawberryPrefab = null;
            a.cherriesPrefab = null;
            a.whippedCreamPrefab = null;
            a.chocolatePrefab = null;
            a.cupcakePrefab = null;
            a.chefPrefab = null;
            a.pedestalPrefab = null;

            EditorUtility.SetDirty(a);
            Debug.Log($"[ProjectSetup] Phase 5 Real-Cake GameAssets: CakeTiers={a.cakeTierPrefabs.Length}, CakeSlices={a.cakeSlicePrefabs.Length}, HeroCakes={a.heroCakePrefabs.Length}, BGM={(a.bgmNormal != null ? "OK" : "missing")}, SFX={sfxList.Count}, VFX=8");
            return a;
        }

        static void BuildScene(GameAssets assets)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Ánh sáng studio kẹo ngọt mềm mại, không skybox lóa, không sương mù
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.60f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.50f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.30f, 0.32f);
            RenderSettings.fog = false;

            // 3-Point Studio Lighting: Key ấm + Fill hồng tím dịu + Back Rim tách khối sắc nét
            var keyGo = new GameObject("Directional Light");
            var keyLight = keyGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = 1.15f;
            keyLight.color = new Color(1.0f, 0.96f, 0.90f);
            keyLight.shadows = LightShadows.Soft;
            keyGo.transform.rotation = Quaternion.Euler(38f, -26f, 0f);

            var fillGo = new GameObject("Fill Light");
            var fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.intensity = 0.38f;
            fillLight.color = new Color(0.95f, 0.86f, 1.0f);
            fillLight.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(18f, 45f, 0f);

            var rimGo = new GameObject("Rim Light");
            var rimLight = rimGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.intensity = 0.45f;
            rimLight.color = new Color(1.0f, 0.92f, 0.78f);
            rimLight.shadows = LightShadows.None;
            rimGo.transform.rotation = Quaternion.Euler(24f, 180f, 0f);

            // Camera chính diện (Front-Facing nhìn thẳng từ -Z về +Z, nghiêng nhẹ 8° xuống mặt bánh)
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0xFF, 0xDF, 0xE6, 0xFF);
            cam.allowHDR = false;
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 450f;
            cam.depth = 0;
            camGo.AddComponent<AudioListener>();
            camGo.transform.SetPositionAndRotation(new Vector3(0f, 4.2f, -15.6f), Quaternion.Euler(8.2f, 0f, 0f));
            TryAddComponent(camGo, "BanhCuoi100Tang.CameraFollow");

            // Camera nền tô đen viền letterbox khi cửa sổ không vuông 1:1
            var bgGo = new GameObject("LetterboxCamera");
            var bg = bgGo.AddComponent<Camera>();
            bg.depth = -100;
            bg.clearFlags = CameraClearFlags.SolidColor;
            bg.backgroundColor = Color.black;
            bg.cullingMask = 0;

            // Sân khấu cưới tròn tinh gọn
            BuildStudioWeddingStage(assets);

            // Object Game trung tâm
            var gameGo = new GameObject("Game");
            var bootstrap = gameGo.AddComponent<GameBootstrap>();
            bootstrap.mainCamera = cam;
            gameGo.AddComponent<RoundManager>();
            gameGo.AddComponent<AudioManager>();
            gameGo.AddComponent<HotkeyController>();

            string[] moduleComponents =
            {
                "BanhCuoi100Tang.TowerModel",
                "BanhCuoi100Tang.TowerWobble",
                "BanhCuoi100Tang.StackController",
                "BanhCuoi100Tang.BackgroundStageController",
                "BanhCuoi100Tang.EffectQueue",
                "BanhCuoi100Tang.TikToolSource",
                "BanhCuoi100Tang.TtsClient",
                "BanhCuoi100Tang.DebugKeySource",
                "BanhCuoi100Tang.DebugHud",
                "BanhCuoi100Tang.DebugHooks"
            };
            foreach (var typeName in moduleComponents)
            {
                TryAddComponent(gameGo, typeName);
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void BuildStudioWeddingStage(GameAssets assets)
        {
            var stage = new GameObject("BakeryStaging").transform;

            var dais = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            dais.name = "Ground";
            dais.transform.SetParent(stage, false);
            dais.transform.position = new Vector3(0f, -0.35f, 0f);
            dais.transform.localScale = new Vector3(11.5f, 0.35f, 11.5f);
            if (assets.groundMaterial != null)
            {
                dais.GetComponent<Renderer>().sharedMaterial = assets.groundMaterial;
            }

            var outerRimMat = EnsureLitMat("Studio_GoldRim", new Color32(0xF0, 0xC4, 0x4D, 0xFF), null, 0.30f, 0.58f);
            var outerRim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            outerRim.name = "StageGoldTrim";
            outerRim.transform.SetParent(stage, false);
            outerRim.transform.position = new Vector3(0f, -0.05f, 0f);
            outerRim.transform.localScale = new Vector3(11.75f, 0.05f, 11.75f);
            outerRim.GetComponent<Renderer>().sharedMaterial = outerRimMat;
            UnityEngine.Object.DestroyImmediate(outerRim.GetComponent<Collider>());

            var rugRim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rugRim.name = "CenterRugRim";
            rugRim.transform.SetParent(stage, false);
            rugRim.transform.position = new Vector3(0f, 0.010f, 0f);
            rugRim.transform.localScale = new Vector3(5.8f, 0.010f, 5.8f);
            rugRim.GetComponent<Renderer>().sharedMaterial = outerRimMat;
            UnityEngine.Object.DestroyImmediate(rugRim.GetComponent<Collider>());

            var rugMat = EnsureLitMat("Studio_RugRose", new Color32(0xF5, 0x89, 0xAD, 0xFF), null, 0f, 0.24f);
            var rug = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rug.name = "CenterRug";
            rug.transform.SetParent(stage, false);
            rug.transform.position = new Vector3(0f, 0.018f, 0f);
            rug.transform.localScale = new Vector3(5.4f, 0.010f, 5.4f);
            rug.GetComponent<Renderer>().sharedMaterial = rugMat;
            UnityEngine.Object.DestroyImmediate(rug.GetComponent<Collider>());
        }

        static void TryAddComponent(GameObject target, string fullTypeName)
        {
            var t = Type.GetType(fullTypeName + ", Assembly-CSharp");
            if (t == null)
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    t = asm.GetType(fullTypeName);
                    if (t != null) break;
                }
            }
            if (t != null && typeof(Component).IsAssignableFrom(t) && target.GetComponent(t) == null)
            {
                target.AddComponent(t);
            }
        }
    }
}
