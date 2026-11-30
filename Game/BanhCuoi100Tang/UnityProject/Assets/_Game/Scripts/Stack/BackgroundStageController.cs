using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Ultra-clean Candy Studio Gradient Sky Dome + subtle floating bokeh/sparkle/star particles.
    /// Zero 3D background clutter (no walls, hills, houses, trees, clouds, planes, or space rocks).
    /// Smoothly shifts vibrant 3-stop studio gradients by completion ratio (floor / goalFloors):
    /// warm strawberry-cream -> pastel sky -> dreamy candy azure -> lavender sunset -> twilight indigo -> golden moonlit glow.
    /// </summary>
    public class BackgroundStageController : MonoBehaviour
    {
        public static BackgroundStageController I { get; private set; }

        public int CurrentStage { get; private set; }
        public float CurrentProgress { get; private set; }

        Camera targetCamera;
        Light mainDirLight;

        // Vertical 3-stop gradient sky dome (dynamic 1x64 texture on double-sided URP Unlit dome)
        Transform skyDomeTf;
        Texture2D skyGradTex;
        Material skyDomeMat;
        Color curHorizon, curMid, curZenith;
        Color tgtHorizon, tgtMid, tgtZenith;
        Color desiredAmbientSky, desiredAmbientEquator, desiredAmbientGround;
        Color desiredLightColor = Color.white;
        float desiredLightIntensity = 1.15f;
        float gradUpdateAccum;

        // Subtle studio backdrop particles far behind the tower (+Z)
        Transform backdropFxRoot;
        ParticleSystem bokehPs;
        ParticleSystem starfieldPs;
        GameObject moonGlowRoot;
        ParticleSystem moonFireworksPs;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            I = null;
        }

        void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(this);
                return;
            }
            I = this;
        }

        void OnEnable()
        {
            GameEvents.FloorChanged += OnFloorChanged;
            GameEvents.RoundStarted += OnRoundStarted;
        }

        void OnDisable()
        {
            GameEvents.FloorChanged -= OnFloorChanged;
            GameEvents.RoundStarted -= OnRoundStarted;
        }

        void Start()
        {
            FindSceneReferences();
            BuildGradientSkyDome();
            BuildCleanStudioParticles();
            UpdateStageFromRatio(0f, false);
            ApplyLightingImmediate();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            if (skyGradTex != null) Destroy(skyGradTex);
            if (skyDomeMat != null) Destroy(skyDomeMat);
        }

        void FindSceneReferences()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (mainDirLight == null)
            {
                var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i] != null && lights[i].type == LightType.Directional && lights[i].shadows != LightShadows.None)
                    {
                        mainDirLight = lights[i];
                        break;
                    }
                }
                if (mainDirLight == null)
                {
                    for (int i = 0; i < lights.Length; i++)
                    {
                        if (lights[i] != null && lights[i].type == LightType.Directional)
                        {
                            mainDirLight = lights[i];
                            break;
                        }
                    }
                }
            }
        }

        void BuildGradientSkyDome()
        {
            if (skyDomeTf != null) return;

            skyGradTex = new Texture2D(1, 64, TextureFormat.RGBA32, false)
            {
                name = "CandyStudioGradientTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Shader s = Shader.Find("Universal Render Pipeline/Unlit")
                    ?? Shader.Find("Unlit/Texture")
                    ?? Shader.Find("Sprites/Default");
            skyDomeMat = new Material(s) { name = "Mat_CandyStudioSkyDome" };
            skyDomeMat.mainTexture = skyGradTex;
            if (skyDomeMat.HasProperty("_BaseMap")) skyDomeMat.SetTexture("_BaseMap", skyGradTex);
            if (skyDomeMat.HasProperty("_BaseColor")) skyDomeMat.SetColor("_BaseColor", Color.white);
            if (skyDomeMat.HasProperty("_Cull")) skyDomeMat.SetFloat("_Cull", 0f);
            skyDomeMat.renderQueue = 1000;

            var go = new GameObject("CandyStudioSkyDome");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = CakeMeshBuilder.CreateGradientSkyDomeMesh(160f, 24, 16);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = skyDomeMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            skyDomeTf = go.transform;
        }

        void UpdateSkyGradientTexture(Color horizon, Color mid, Color zenith)
        {
            if (skyGradTex == null) return;
            var cols = new Color32[64];
            for (int y = 0; y < 64; y++)
            {
                float v = y / 63f; // 0 = nadir (-Y), 0.5 = horizon, 1 = zenith (+Y)
                Color c;
                if (v < 0.36f)
                {
                    float t = v / 0.36f;
                    c = Color.Lerp(horizon * 0.90f, horizon, t);
                    c.a = 1f;
                }
                else if (v < 0.58f)
                {
                    float t = (v - 0.36f) / 0.22f;
                    c = Color.Lerp(horizon, mid, t);
                }
                else
                {
                    float t = (v - 0.58f) / 0.42f;
                    c = Color.Lerp(mid, zenith, t);
                }
                cols[y] = c;
            }
            skyGradTex.SetPixels32(cols);
            skyGradTex.Apply(false, false);
        }

        void BuildCleanStudioParticles()
        {
            var assets = GameAssets.I;
            var tower = TowerModel.I;

            var root = new GameObject("StudioBackdropFX");
            root.transform.SetParent(transform, false);
            backdropFxRoot = root.transform;

            // 1. Soft pastel floating bokeh bubbles far behind tower (z = +18..+26)
            var bokehGo = new GameObject("StudioBokehParticles");
            bokehGo.transform.SetParent(backdropFxRoot, false);
            bokehGo.transform.localPosition = new Vector3(0f, 0f, 20f);
            bokehPs = bokehGo.AddComponent<ParticleSystem>();
            var bm = bokehPs.main;
            bm.loop = true;
            bm.prewarm = true;
            bm.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            bm.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
            bm.startSize = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
            bm.maxParticles = 34;
            bm.simulationSpace = ParticleSystemSimulationSpace.Local;

            var bGrad = new Gradient();
            bGrad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color32(0xFF, 0xEC, 0xF2, 255), 0f),
                    new GradientColorKey(new Color32(0xFF, 0xF5, 0xCC, 255), 0.5f),
                    new GradientColorKey(new Color32(0xE0, 0xF4, 0xFF, 255), 1f)
                },
                new[] { new GradientAlphaKey(0.28f, 0f), new GradientAlphaKey(0.28f, 1f) });
            bm.startColor = new ParticleSystem.MinMaxGradient(bGrad) { mode = ParticleSystemGradientMode.RandomColor };

            var be = bokehPs.emission;
            be.rateOverTime = 5.5f;
            var bs = bokehPs.shape;
            bs.shapeType = ParticleSystemShapeType.Box;
            bs.scale = new Vector3(24f, 18f, 6f);
            var bv = bokehPs.velocityOverLifetime;
            bv.enabled = true;
            bv.y = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            var bc = bokehPs.colorOverLifetime;
            bc.enabled = true;
            var bFade = new Gradient();
            bFade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.32f, 0.25f), new GradientAlphaKey(0.28f, 0.75f), new GradientAlphaKey(0f, 1f) });
            bc.color = bFade;

            var br = bokehGo.GetComponent<ParticleSystemRenderer>();
            br.renderMode = ParticleSystemRenderMode.Billboard;
            if (assets != null && assets.fxGlowMaterial != null) br.sharedMaterial = assets.fxGlowMaterial;
            else if (tower != null) br.sharedMaterial = tower.GetUnlitMaterial("studio_bokeh_fb", new Color(1f, 0.96f, 0.92f, 0.25f));

            // 2. Soft twinkling studio sparkles / stars (subtle in lower stages, radiant in twilight & space)
            var starGo = new GameObject("StudioSparkleStars");
            starGo.transform.SetParent(backdropFxRoot, false);
            starGo.transform.localPosition = new Vector3(0f, 0.5f, 24f);
            starfieldPs = starGo.AddComponent<ParticleSystem>();
            var sm = starfieldPs.main;
            sm.loop = true;
            sm.prewarm = true;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 4.4f);
            sm.startSpeed = 0f;
            sm.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.68f);
            sm.maxParticles = 65;
            sm.simulationSpace = ParticleSystemSimulationSpace.Local;

            var sGrad = new Gradient();
            sGrad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color32(0xFF, 0xFA, 0xDF, 255), 0f),
                    new GradientColorKey(new Color32(0xFF, 0xE2, 0x8A, 255), 0.5f),
                    new GradientColorKey(new Color32(0xB8, 0xEA, 0xFF, 255), 1f)
                },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.9f, 1f) });
            sm.startColor = new ParticleSystem.MinMaxGradient(sGrad) { mode = ParticleSystemGradientMode.RandomColor };

            var se = starfieldPs.emission;
            se.rateOverTime = 8f;
            var ss = starfieldPs.shape;
            ss.shapeType = ParticleSystemShapeType.Box;
            ss.scale = new Vector3(28f, 22f, 6f);
            var sc = starfieldPs.colorOverLifetime;
            sc.enabled = true;
            var sFade = new Gradient();
            sFade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.25f), new GradientAlphaKey(0.85f, 0.75f), new GradientAlphaKey(0f, 1f) });
            sc.color = sFade;

            var sr = starGo.GetComponent<ParticleSystemRenderer>();
            sr.renderMode = ParticleSystemRenderMode.Billboard;
            if (assets != null && assets.fxStarMaterial != null) sr.sharedMaterial = assets.fxStarMaterial;
            else if (tower != null) sr.sharedMaterial = tower.GetUnlitMaterial("studio_star_fb", Color.white);

            // 3. Soft golden Moonlit Halo + celebratory confetti fireworks at 100%
            moonGlowRoot = new GameObject("MoonlitGlowBackdrop");
            moonGlowRoot.transform.SetParent(backdropFxRoot, false);
            moonGlowRoot.transform.localPosition = new Vector3(0f, 1.5f, 26f);

            if (assets != null && assets.fxGlowMaterial != null)
            {
                var halo = TowerModel.CreatePrimitiveNoCollider(PrimitiveType.Quad, "GoldenMoonHalo", moonGlowRoot.transform);
                halo.transform.localScale = Vector3.one * 22f;
                halo.GetComponent<Renderer>().sharedMaterial = assets.fxGlowMaterial;
            }

            var fwGo = new GameObject("MoonConfettiVFX");
            fwGo.transform.SetParent(moonGlowRoot.transform, false);
            fwGo.transform.localPosition = new Vector3(0f, 0.5f, -10f);
            moonFireworksPs = fwGo.AddComponent<ParticleSystem>();
            var fm = moonFireworksPs.main;
            fm.loop = true;
            fm.playOnAwake = false;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            fm.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.8f);
            fm.startSize = new ParticleSystem.MinMaxCurve(0.34f, 0.68f);
            fm.gravityModifier = 0.22f;
            fm.maxParticles = 55;
            var fg = new Gradient();
            fg.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color32(0xFF, 0x6B, 0x9E, 255), 0f),
                    new GradientColorKey(new Color32(0xFF, 0xD4, 0x3B, 255), 0.35f),
                    new GradientColorKey(new Color32(0x4D, 0xD0, 0xE1, 255), 0.7f),
                    new GradientColorKey(new Color32(0x8B, 0xC3, 0x4A, 255), 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            fm.startColor = new ParticleSystem.MinMaxGradient(fg) { mode = ParticleSystemGradientMode.RandomColor };

            var fe = moonFireworksPs.emission;
            fe.rateOverTime = 22f;
            var fs = moonFireworksPs.shape;
            fs.shapeType = ParticleSystemShapeType.Sphere;
            fs.radius = 5.5f;

            var fr = fwGo.GetComponent<ParticleSystemRenderer>();
            fr.renderMode = ParticleSystemRenderMode.Billboard;
            if (assets != null && assets.fxConfettiMaterial != null) fr.sharedMaterial = assets.fxConfettiMaterial;
            else if (assets != null && assets.fxStarMaterial != null) fr.sharedMaterial = assets.fxStarMaterial;

            moonGlowRoot.SetActive(false);
        }

        void OnRoundStarted()
        {
            UpdateStageFromRatio(0f, false);
        }

        void OnFloorChanged(int floor, int goalFloors)
        {
            int safeGoal = Mathf.Max(1, goalFloors);
            float ratio = Mathf.Clamp01((float)floor / safeGoal);
            UpdateStageFromRatio(ratio, floor >= safeGoal);
        }

        public void UpdateStageFromRatio(float ratio, bool reachedGoal)
        {
            CurrentProgress = Mathf.Clamp01(ratio);

            int stage;
            if (reachedGoal || CurrentProgress >= 1f) stage = 5;
            else if (CurrentProgress >= 0.80f) stage = 4;
            else if (CurrentProgress >= 0.60f) stage = 3;
            else if (CurrentProgress >= 0.40f) stage = 2;
            else if (CurrentProgress >= 0.20f) stage = 1;
            else stage = 0;

            CurrentStage = stage;

            switch (stage)
            {
                case 0: // 0-20%: Warm Strawberry-Cream Studio
                    tgtHorizon = new Color32(0xFF, 0xC2, 0xD1, 0xFF);
                    tgtMid = new Color32(0xFF, 0xDF, 0xE6, 0xFF);
                    tgtZenith = new Color32(0xFF, 0xF0, 0xDC, 0xFF);
                    desiredAmbientSky = new Color(0.62f, 0.56f, 0.60f);
                    desiredAmbientEquator = new Color(0.56f, 0.48f, 0.46f);
                    desiredAmbientGround = new Color(0.36f, 0.28f, 0.26f);
                    desiredLightColor = new Color(1.0f, 0.95f, 0.88f);
                    desiredLightIntensity = 1.12f;
                    break;
                case 1: // 20-40%: Pastel Sky & Peach Mist Studio
                    tgtHorizon = new Color32(0xFF, 0xE2, 0xCE, 0xFF);
                    tgtMid = new Color32(0x96, 0xD6, 0xFF, 0xFF);
                    tgtZenith = new Color32(0x52, 0xA8, 0xF2, 0xFF);
                    desiredAmbientSky = new Color(0.56f, 0.64f, 0.78f);
                    desiredAmbientEquator = new Color(0.52f, 0.54f, 0.58f);
                    desiredAmbientGround = new Color(0.32f, 0.32f, 0.34f);
                    desiredLightColor = new Color(1.0f, 0.96f, 0.90f);
                    desiredLightIntensity = 1.14f;
                    break;
                case 2: // 40-60%: Dreamy Candy Azure Studio
                    tgtHorizon = new Color32(0xB8, 0xEC, 0xFF, 0xFF);
                    tgtMid = new Color32(0x5C, 0xBD, 0xFA, 0xFF);
                    tgtZenith = new Color32(0x35, 0x7A, 0xD6, 0xFF);
                    desiredAmbientSky = new Color(0.50f, 0.64f, 0.82f);
                    desiredAmbientEquator = new Color(0.46f, 0.54f, 0.66f);
                    desiredAmbientGround = new Color(0.26f, 0.32f, 0.44f);
                    desiredLightColor = new Color(1.0f, 0.97f, 0.92f);
                    desiredLightIntensity = 1.14f;
                    break;
                case 3: // 60-80%: Lavender-Peach Sunset Studio
                    tgtHorizon = new Color32(0xFF, 0xB8, 0x94, 0xFF);
                    tgtMid = new Color32(0xC6, 0x86, 0xE2, 0xFF);
                    tgtZenith = new Color32(0x54, 0x4E, 0xAC, 0xFF);
                    desiredAmbientSky = new Color(0.54f, 0.48f, 0.74f);
                    desiredAmbientEquator = new Color(0.58f, 0.46f, 0.56f);
                    desiredAmbientGround = new Color(0.28f, 0.22f, 0.36f);
                    desiredLightColor = new Color(1.0f, 0.90f, 0.82f);
                    desiredLightIntensity = 1.10f;
                    break;
                case 4: // 80-99%: Twilight Indigo Studio
                    tgtHorizon = new Color32(0x3E, 0x28, 0x72, 0xFF);
                    tgtMid = new Color32(0x1D, 0x1D, 0x52, 0xFF);
                    tgtZenith = new Color32(0x0B, 0x0D, 0x26, 0xFF);
                    desiredAmbientSky = new Color(0.36f, 0.40f, 0.64f);
                    desiredAmbientEquator = new Color(0.30f, 0.30f, 0.50f);
                    desiredAmbientGround = new Color(0.18f, 0.18f, 0.32f);
                    desiredLightColor = new Color(0.92f, 0.94f, 1.0f);
                    desiredLightIntensity = 1.08f;
                    break;
                default: // 100%: Golden Moonlit Glow
                    tgtHorizon = new Color32(0x4A, 0x32, 0x7A, 0xFF);
                    tgtMid = new Color32(0x22, 0x20, 0x58, 0xFF);
                    tgtZenith = new Color32(0x0E, 0x0F, 0x2C, 0xFF);
                    desiredAmbientSky = new Color(0.46f, 0.44f, 0.64f);
                    desiredAmbientEquator = new Color(0.44f, 0.38f, 0.50f);
                    desiredAmbientGround = new Color(0.24f, 0.22f, 0.32f);
                    desiredLightColor = new Color(1.0f, 0.95f, 0.78f);
                    desiredLightIntensity = 1.15f;
                    break;
            }

            UpdateStageParticleDensity();
        }

        void UpdateStageParticleDensity()
        {
            if (starfieldPs != null)
            {
                var em = starfieldPs.emission;
                em.rateOverTime = CurrentStage >= 4 ? 22f : (CurrentStage == 3 ? 12f : 5f);
            }

            if (moonGlowRoot != null)
            {
                bool isMoon = CurrentStage == 5;
                moonGlowRoot.SetActive(isMoon);
                if (moonFireworksPs != null)
                {
                    if (isMoon && !moonFireworksPs.isPlaying) moonFireworksPs.Play();
                    else if (!isMoon && moonFireworksPs.isPlaying) moonFireworksPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        void Update()
        {
            FindSceneReferences();
            float dt = Time.deltaTime;
            float lerpT = 1f - Mathf.Exp(-3.2f * dt);

            bool blackout = StackController.I != null && StackController.I.IsBlackoutActive;
            Color hGoal = blackout ? new Color(0.03f, 0.03f, 0.06f, 1f) : tgtHorizon;
            Color mGoal = blackout ? new Color(0.02f, 0.02f, 0.05f, 1f) : tgtMid;
            Color zGoal = blackout ? new Color(0.01f, 0.01f, 0.03f, 1f) : tgtZenith;

            curHorizon = Color.Lerp(curHorizon, hGoal, lerpT);
            curMid = Color.Lerp(curMid, mGoal, lerpT);
            curZenith = Color.Lerp(curZenith, zGoal, lerpT);

            gradUpdateAccum += dt;
            if (gradUpdateAccum >= 0.04f)
            {
                gradUpdateAccum = 0f;
                UpdateSkyGradientTexture(curHorizon, curMid, curZenith);
            }

            if (targetCamera != null)
            {
                targetCamera.clearFlags = CameraClearFlags.SolidColor;
                targetCamera.allowHDR = false;
                targetCamera.backgroundColor = curMid;
                if (skyDomeTf != null)
                {
                    skyDomeTf.position = targetCamera.transform.position;
                }
            }

            if (backdropFxRoot != null)
            {
                float trackY = CameraFollow.I != null ? CameraFollow.I.CurrentLookY : (TowerModel.I != null ? TowerModel.I.TopY : 2f);
                backdropFxRoot.position = new Vector3(0f, trackY, 0f);
            }

            Color targetAmbSky = blackout ? new Color(0.05f, 0.05f, 0.09f) : desiredAmbientSky;
            Color targetAmbEq = blackout ? new Color(0.04f, 0.04f, 0.07f) : desiredAmbientEquator;
            Color targetAmbGnd = blackout ? new Color(0.02f, 0.02f, 0.04f) : desiredAmbientGround;
            float targetIntensity = blackout ? 0.08f : desiredLightIntensity;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, targetAmbSky, lerpT);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, targetAmbEq, lerpT);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, targetAmbGnd, lerpT);

            if (mainDirLight != null)
            {
                mainDirLight.color = Color.Lerp(mainDirLight.color, desiredLightColor, lerpT);
                mainDirLight.intensity = Mathf.Lerp(mainDirLight.intensity, targetIntensity, lerpT);
            }
        }

        void ApplyLightingImmediate()
        {
            curHorizon = tgtHorizon;
            curMid = tgtMid;
            curZenith = tgtZenith;
            UpdateSkyGradientTexture(curHorizon, curMid, curZenith);

            if (targetCamera != null)
            {
                targetCamera.clearFlags = CameraClearFlags.SolidColor;
                targetCamera.allowHDR = false;
                targetCamera.backgroundColor = curMid;
                if (skyDomeTf != null) skyDomeTf.position = targetCamera.transform.position;
            }
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = desiredAmbientSky;
            RenderSettings.ambientEquatorColor = desiredAmbientEquator;
            RenderSettings.ambientGroundColor = desiredAmbientGround;

            if (mainDirLight != null)
            {
                mainDirLight.color = desiredLightColor;
                mainDirLight.intensity = desiredLightIntensity;
            }
        }
    }
}
