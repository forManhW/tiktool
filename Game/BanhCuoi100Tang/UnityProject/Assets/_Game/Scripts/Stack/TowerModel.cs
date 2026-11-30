using System.Collections.Generic;
using UnityEngine;

namespace BanhCuoi100Tang
{
    public enum CakeFlavor
    {
        Strawberry,
        Chocolate,
        PinkBerry,
        GanachePink,
        Cheesecake,
        MacaronPink,
        ClassicCake,
        PancakeStack
    }

    public class CakeLayerData
    {
        public int FloorNumber;
        public Vector3 Center;
        public float WidthX;
        public float WidthZ;
        public int PrefabIndex;
        public CakeFlavor Flavor;
        public Color PrimaryColor;
        public GameObject Visual;
    }

    /// <summary>
    /// Phase 5 Real 3D Cake Stack:
    /// Every placed tier and sliding tier is instantiated directly from real 3D CC0 whole-cake FBX models
    /// (GameAssets.I.cakeTierPrefabs) auto-normalized by true combined Bounds so tiers sit 100% flush.
    /// Flying cut/smashed debris uses real 3D cake slice FBXs (GameAssets.I.cakeSlicePrefabs).
    /// Ornate golden wedding pedestal sits beneath floor 1 (zero characters, zero procedural cake boxes).
    /// </summary>
    public class TowerModel : MonoBehaviour
    {
        public static TowerModel I { get; private set; }

        [Header("Real 3D Cake Tier Dimensions")]
        public float initialWidth = 3.7f;
        public float layerHeight = 1.12f;
        public float pedestalHeight = 1.00f;
        public float pedestalWidth = 4.6f;

        [Header("Performance Caps")]
        public int maxSimultaneousFallingPieces = 10;
        public int maxDebrisPerRemoval = 6;
        public float debrisLifetime = 1.75f;

        struct PrefabBoundsInfo
        {
            public Vector3 Size;
            public Vector3 Center;
            public float MinY;
        }

        struct PopAnim
        {
            public Transform Target;
            public float Age;
            public float Delay;
            public float Duration;
            public float Strength;
        }

        struct FallingDebris
        {
            public GameObject Go;
            public Vector3 BaseScale;
            public float DieTime;
        }

        readonly List<CakeLayerData> layers = new List<CakeLayerData>(128);
        readonly List<PopAnim> activePopAnims = new List<PopAnim>(24);
        readonly List<FallingDebris> activeDebris = new List<FallingDebris>(16);
        readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>(32);
        readonly Dictionary<GameObject, PrefabBoundsInfo> boundsCache = new Dictionary<GameObject, PrefabBoundsInfo>(24);

        Transform towerRoot;
        Transform pedestalRoot;
        GameObject pedestalIntactRoot;
        GameObject pedestalMidCracks;
        GameObject pedestalHeavyCracks;
        Renderer pedestalBodyRenderer;
        ParticleSystem pedestalSmokePs;
        GameObject winHeroCakeGo;

        // Juicy Push-Up / Smash-Down vertical spring on the whole stack
        float towerPumpScaleY = 1f;
        float towerPumpVelocity;

        float baseHpRatio = 1f;
        bool pedestalShattered;
        int tierCounter;
        Shader cachedLitShader;
        Shader cachedUnlitShader;
        bool roundHooksBound;

        public int FloorCount => layers.Count;
        public float TopY => pedestalHeight + layers.Count * layerHeight;
        public float LocalTopY => layers.Count * layerHeight;
        public Transform TowerRoot => towerRoot != null ? towerRoot : transform;
        public Transform PedestalRoot => pedestalRoot != null ? pedestalRoot : transform;

        public Vector3 TopCenter
        {
            get
            {
                if (layers.Count == 0) return Vector3.zero;
                return layers[layers.Count - 1].Center;
            }
        }

        public float TopWidthX => layers.Count == 0 ? initialWidth : layers[layers.Count - 1].WidthX;
        public float TopWidthZ => layers.Count == 0 ? initialWidth : layers[layers.Count - 1].WidthZ;

        public Vector3 TopWorldPos
        {
            get
            {
                Vector3 localTop = new Vector3(TopCenter.x, LocalTopY, TopCenter.z);
                return TowerRoot.TransformPoint(localTop);
            }
        }

        public IReadOnlyList<CakeLayerData> Layers => layers;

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
            EnsureHierarchy();
            BuildPedestal();
        }

        void OnEnable()
        {
            GameEvents.BaseHpChanged += OnBaseHpChanged;
            GameEvents.RoundAnimationStarted += OnRoundAnimationStarted;
            BindRoundHooks();
        }

        void Start()
        {
            BindRoundHooks();
        }

        void OnDisable()
        {
            GameEvents.BaseHpChanged -= OnBaseHpChanged;
            GameEvents.RoundAnimationStarted -= OnRoundAnimationStarted;
            UnbindRoundHooks();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            foreach (var kv in materialCache)
            {
                if (kv.Value != null) Destroy(kv.Value);
            }
            materialCache.Clear();
            boundsCache.Clear();
        }

        void BindRoundHooks()
        {
            if (roundHooksBound || RoundManager.I == null) return;
            RoundManager.I.AddTowerFloorsHandler += HandleRoundAddFloors;
            RoundManager.I.RemoveTowerFloorsHandler += HandleRoundRemoveFloors;
            RoundManager.I.OnResetFieldRequested += ResetTower;
            roundHooksBound = true;
        }

        void UnbindRoundHooks()
        {
            if (!roundHooksBound) return;
            if (RoundManager.I != null)
            {
                RoundManager.I.AddTowerFloorsHandler -= HandleRoundAddFloors;
                RoundManager.I.RemoveTowerFloorsHandler -= HandleRoundRemoveFloors;
                RoundManager.I.OnResetFieldRequested -= ResetTower;
            }
            roundHooksBound = false;
        }

        void HandleRoundAddFloors(int count) => AddPerfectFloors(count);
        void HandleRoundRemoveFloors(int count) => RemoveTopFloors(count, out _);

        void OnRoundAnimationStarted(RoundEndInfo info)
        {
            if (info.Won)
            {
                SpawnWinHeroCakeCrown();
            }
        }

        void SpawnWinHeroCakeCrown()
        {
            if (winHeroCakeGo != null) Destroy(winHeroCakeGo);
            var assets = GameAssets.I;
            GameObject heroPrefab = null;
            if (assets != null && assets.heroCakePrefabs != null && assets.heroCakePrefabs.Length > 0)
            {
                heroPrefab = assets.heroCakePrefabs[0];
            }
            if (heroPrefab == null) return;

            winHeroCakeGo = BuildNormalizedCakeInstance(
                heroPrefab,
                "WinHeroCandleCake",
                TowerRoot,
                TopWidthX * 0.96f,
                layerHeight * 1.15f,
                initialWidth * 0.96f,
                seatOverlapFactor: 1.0f);
            winHeroCakeGo.transform.localPosition = new Vector3(TopCenter.x, LocalTopY, 0f);

            activePopAnims.Add(new PopAnim
            {
                Target = winHeroCakeGo.transform,
                Age = 0f,
                Delay = 0f,
                Duration = 0.35f,
                Strength = 1.4f
            });
            TriggerPushUpImpulse(1.3f);
            SpawnDropParticles(TopWorldPos + Vector3.up * layerHeight, perfect: true, expanded: true);
        }

        public void TriggerPushUpImpulse(float strength = 1.0f)
        {
            towerPumpVelocity += Mathf.Clamp(strength, 0.3f, 2.2f) * 1.15f;
        }

        public void TriggerSmashDownImpulse(float strength = 1.0f)
        {
            float s = Mathf.Clamp(strength, 0.3f, 2.4f);
            towerPumpScaleY = Mathf.Min(towerPumpScaleY, 1f - 0.08f * Mathf.Min(1.5f, s));
            towerPumpVelocity -= s * 1.45f;
        }

        void EnsureHierarchy()
        {
            if (pedestalRoot == null)
            {
                var pGo = new GameObject("BasePedestalRoot");
                pGo.transform.SetParent(transform, false);
                pGo.transform.localPosition = Vector3.zero;
                pedestalRoot = pGo.transform;
            }

            if (towerRoot == null)
            {
                var tGo = new GameObject("TowerWobbleRoot");
                tGo.transform.SetParent(transform, false);
                tGo.transform.localPosition = new Vector3(0f, pedestalHeight, 0f);
                towerRoot = tGo.transform;
            }

            var wobble = GetComponent<TowerWobble>();
            if (wobble == null) wobble = gameObject.AddComponent<TowerWobble>();
            wobble.SetPivot(towerRoot);
        }

        void BuildPedestal()
        {
            if (pedestalIntactRoot != null) Destroy(pedestalIntactRoot);

            pedestalIntactRoot = new GameObject("PedestalIntact");
            pedestalIntactRoot.transform.SetParent(pedestalRoot, false);

            var assets = GameAssets.I;
            Texture2D pedTex = assets != null ? assets.texBasePedestal : null;

            Material goldBrightMat = GetMaterial("pedestal_gold_rim", new Color32(0xFF, 0xD6, 0x5A, 0xFF), 0.58f, 0.38f);
            Material marbleTrimMat = GetMaterial("pedestal_marble_ring", new Color32(0xFA, 0xF0, 0xDF, 0xFF), 0.48f, 0.10f);
            Material ornateMat = GetTexturedMaterial("pedestal_ornate_intact", pedTex != null ? Color.white : new Color32(0xC8, 0x86, 0x45, 0xFF), pedTex, new Vector2(2f, 1f), 0.42f, 0.16f);

            var bodyGo = new GameObject("OrnatePedestalBody");
            bodyGo.transform.SetParent(pedestalIntactRoot.transform, false);
            bodyGo.AddComponent<MeshFilter>().sharedMesh = CakeMeshBuilder.GetOrnatePedestalMesh(pedestalWidth * 0.50f, pedestalHeight, 32);
            pedestalBodyRenderer = bodyGo.AddComponent<MeshRenderer>();
            pedestalBodyRenderer.sharedMaterial = ornateMat;

            var baseRing = CreatePrimitiveNoCollider(PrimitiveType.Cylinder, "PedestalBaseGoldRing", pedestalIntactRoot.transform);
            baseRing.transform.localPosition = new Vector3(0f, 0.048f, 0f);
            baseRing.transform.localScale = new Vector3(pedestalWidth * 0.96f, 0.048f, pedestalWidth * 0.96f);
            baseRing.GetComponent<Renderer>().sharedMaterial = goldBrightMat;

            var midRing = CreatePrimitiveNoCollider(PrimitiveType.Cylinder, "PedestalMidGoldRing", pedestalIntactRoot.transform);
            midRing.transform.localPosition = new Vector3(0f, pedestalHeight * 0.57f, 0f);
            midRing.transform.localScale = new Vector3(pedestalWidth * 0.64f, 0.034f, pedestalWidth * 0.64f);
            midRing.GetComponent<Renderer>().sharedMaterial = goldBrightMat;

            var topMarblePlate = CreatePrimitiveNoCollider(PrimitiveType.Cylinder, "PedestalTopMarblePlate", pedestalIntactRoot.transform);
            topMarblePlate.transform.localPosition = new Vector3(0f, pedestalHeight - 0.025f, 0f);
            topMarblePlate.transform.localScale = new Vector3(pedestalWidth * 1.05f, 0.025f, pedestalWidth * 1.05f);
            topMarblePlate.GetComponent<Renderer>().sharedMaterial = marbleTrimMat;

            var topGoldLip = CreatePrimitiveNoCollider(PrimitiveType.Cylinder, "PedestalTopGoldLip", pedestalIntactRoot.transform);
            topGoldLip.transform.localPosition = new Vector3(0f, pedestalHeight - 0.062f, 0f);
            topGoldLip.transform.localScale = new Vector3(pedestalWidth * 1.08f, 0.025f, pedestalWidth * 1.08f);
            topGoldLip.GetComponent<Renderer>().sharedMaterial = goldBrightMat;

            float beadRadius = pedestalWidth * 0.54f;
            for (int i = 0; i < 16; i++)
            {
                float a = (i / 16f) * Mathf.PI * 2f;
                var bead = CreatePrimitiveNoCollider(PrimitiveType.Sphere, $"PedestalPearl_{i}", pedestalIntactRoot.transform);
                bead.transform.localPosition = new Vector3(Mathf.Cos(a) * beadRadius, pedestalHeight - 0.115f, Mathf.Sin(a) * beadRadius);
                bead.transform.localScale = Vector3.one * 0.17f;
                bead.GetComponent<Renderer>().sharedMaterial = goldBrightMat;
            }

            Material crackMat = (assets != null && assets.fxCrackDecalMaterial != null)
                ? assets.fxCrackDecalMaterial
                : GetMaterial("pedestal_crack", new Color32(0x28, 0x16, 0x12, 0xFF), 0.1f);

            pedestalMidCracks = new GameObject("MidCracks");
            pedestalMidCracks.transform.SetParent(pedestalIntactRoot.transform, false);
            float colR = pedestalWidth * 0.308f;
            float platR = pedestalWidth * 0.538f;
            BuildCrackQuad(pedestalMidCracks.transform, colR, pedestalHeight * 0.45f, -90f, 0.58f, crackMat);
            BuildCrackQuad(pedestalMidCracks.transform, colR, pedestalHeight * 0.44f, -60f, 0.50f, crackMat);
            BuildCrackQuad(pedestalMidCracks.transform, platR, pedestalHeight - 0.10f, -105f, 0.40f, crackMat);
            pedestalMidCracks.SetActive(false);

            pedestalHeavyCracks = new GameObject("HeavyCracks");
            pedestalHeavyCracks.transform.SetParent(pedestalIntactRoot.transform, false);
            BuildCrackQuad(pedestalHeavyCracks.transform, colR, pedestalHeight * 0.46f, -120f, 0.68f, crackMat);
            BuildCrackQuad(pedestalHeavyCracks.transform, colR, pedestalHeight * 0.45f, -75f, 0.64f, crackMat);
            BuildCrackQuad(pedestalHeavyCracks.transform, platR, pedestalHeight - 0.10f, -80f, 0.48f, crackMat);
            BuildCrackQuad(pedestalHeavyCracks.transform, platR, pedestalHeight - 0.10f, -130f, 0.44f, crackMat);
            pedestalHeavyCracks.SetActive(false);

            EnsurePedestalSmokeParticles();

            pedestalShattered = false;
            baseHpRatio = 1f;
        }

        static void BuildCrackQuad(Transform parent, float radius, float y, float angleDeg, float size, Material mat)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            var q = CreatePrimitiveNoCollider(PrimitiveType.Quad, "CrackDecal", parent);
            q.transform.localPosition = new Vector3(Mathf.Cos(rad) * radius, y, Mathf.Sin(rad) * radius);
            q.transform.LookAt(parent.position + new Vector3(Mathf.Cos(rad) * (radius + 2f), y, Mathf.Sin(rad) * (radius + 2f)));
            q.transform.Rotate(0f, 180f, 0f, Space.Self);
            q.transform.localScale = new Vector3(size, size, 1f);
            q.GetComponent<Renderer>().sharedMaterial = mat;
        }

        void EnsurePedestalSmokeParticles()
        {
            if (pedestalSmokePs != null) return;
            var go = new GameObject("PedestalSmokeVFX");
            go.transform.SetParent(pedestalRoot, false);
            go.transform.localPosition = new Vector3(0f, pedestalHeight * 0.55f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 2.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startColor = new Color(0.32f, 0.30f, 0.34f, 0.78f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;

            var emission = ps.emission;
            emission.rateOverTime = 10f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = pedestalWidth * 0.36f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.55f, 1f, 1.6f));

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.35f, 0.32f, 0.36f), 0f), new GradientColorKey(new Color(0.22f, 0.22f, 0.25f), 1f) },
                new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = grad;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            if (GameAssets.I != null && GameAssets.I.fxSmokeMaterial != null)
                rend.sharedMaterial = GameAssets.I.fxSmokeMaterial;
            else
                rend.sharedMaterial = GetUnlitMaterial("vfx_smoke_fb", new Color(0.35f, 0.35f, 0.38f, 0.6f));

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            pedestalSmokePs = ps;
        }

        public void SpawnDropParticles(Vector3 worldPos, bool perfect, bool expanded)
        {
            var assets = GameAssets.I;
            if (perfect)
            {
                SpawnOneShotBurst(
                    worldPos + Vector3.up * 0.25f,
                    assets != null ? assets.fxStarMaterial : null,
                    new Color(1f, 0.88f, 0.32f, 1f),
                    expanded ? 22 : 12,
                    speedMin: 2.2f, speedMax: 4.8f,
                    sizeMin: 0.35f, sizeMax: 0.65f,
                    life: 0.75f, gravity: 2.4f);

                if (expanded)
                {
                    SpawnOneShotBurst(
                        worldPos + Vector3.up * 0.45f,
                        assets != null ? assets.fxConfettiMaterial : null,
                        Color.white,
                        24,
                        speedMin: 3.0f, speedMax: 6.0f,
                        sizeMin: 0.30f, sizeMax: 0.50f,
                        life: 1.15f, gravity: 3.8f,
                        rainbow: true);
                }
            }
            else
            {
                SpawnOneShotBurst(
                    worldPos + Vector3.up * 0.15f,
                    assets != null ? assets.fxCreamSplatMaterial : null,
                    new Color(1f, 0.95f, 0.86f, 0.95f),
                    12,
                    speedMin: 1.8f, speedMax: 3.8f,
                    sizeMin: 0.32f, sizeMax: 0.62f,
                    life: 0.65f, gravity: 5.5f);
            }
        }

        public void SpawnOneShotBurst(
            Vector3 worldPos,
            Material particleMat,
            Color tint,
            int count,
            float speedMin,
            float speedMax,
            float sizeMin,
            float sizeMax,
            float life,
            float gravity,
            bool rainbow = false)
        {
            var go = new GameObject("CakeBurstVFX");
            go.transform.position = worldPos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = life;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.65f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.gravityModifier = gravity / 9.81f;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(4, count);

            if (rainbow)
            {
                var g = new Gradient();
                g.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color32(0xFF, 0x6B, 0x9E, 255), 0f),
                        new GradientColorKey(new Color32(0xFF, 0xD4, 0x3B, 255), 0.35f),
                        new GradientColorKey(new Color32(0x4D, 0xD0, 0xE1, 255), 0.7f),
                        new GradientColorKey(new Color32(0x8B, 0xC3, 0x4A, 255), 1f)
                    },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
                main.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
            }
            else
            {
                main.startColor = tint;
            }

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 1, 40)) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.85f;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = fade;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.sharedMaterial = particleMat != null ? particleMat : GetUnlitMaterial("vfx_fallback_star", tint);

            ps.Play();
        }

        void OnBaseHpChanged(float hp, float maxHp)
        {
            UpdateBasePedestalVisual(hp, maxHp);
        }

        public void UpdateBasePedestalVisual(float hp, float maxHp)
        {
            float safeMax = Mathf.Max(1f, maxHp);
            float ratio = Mathf.Clamp01(hp / safeMax);
            if (ratio < baseHpRatio - 0.01f)
            {
                TriggerSmashDownImpulse(1.1f);
            }
            baseHpRatio = ratio;

            if (pedestalIntactRoot == null) return;

            if (ratio <= 0f)
            {
                if (!pedestalShattered) ShatterPedestal();
                if (pedestalSmokePs != null && pedestalSmokePs.isPlaying)
                    pedestalSmokePs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                return;
            }

            if (pedestalShattered)
            {
                pedestalShattered = false;
                pedestalIntactRoot.SetActive(true);
            }

            if (pedestalMidCracks != null) pedestalMidCracks.SetActive(ratio < 0.50f);
            if (pedestalHeavyCracks != null) pedestalHeavyCracks.SetActive(ratio < 0.25f);

            if (pedestalSmokePs != null)
            {
                if (ratio < 0.25f && !pedestalSmokePs.isPlaying) pedestalSmokePs.Play();
                else if (ratio >= 0.25f && pedestalSmokePs.isPlaying) pedestalSmokePs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            var assets = GameAssets.I;
            Texture2D pedTex = assets != null ? assets.texBasePedestal : null;
            Material mat;
            if (ratio < 0.25f)
                mat = GetTexturedMaterial("pedestal_ornate_crit", new Color32(0xD4, 0x62, 0x58, 0xFF), pedTex, new Vector2(2f, 1f), 0.30f, 0.12f);
            else if (ratio < 0.50f)
                mat = GetTexturedMaterial("pedestal_ornate_dmg", new Color32(0xE6, 0xA8, 0x86, 0xFF), pedTex, new Vector2(2f, 1f), 0.36f, 0.15f);
            else
                mat = GetTexturedMaterial("pedestal_ornate_intact", pedTex != null ? Color.white : new Color32(0xC8, 0x86, 0x45, 0xFF), pedTex, new Vector2(2f, 1f), 0.42f, 0.16f);

            if (pedestalBodyRenderer != null) pedestalBodyRenderer.sharedMaterial = mat;
        }

        void ShatterPedestal()
        {
            pedestalShattered = true;
            if (pedestalIntactRoot != null) pedestalIntactRoot.SetActive(false);

            Vector3 origin = pedestalRoot.position + new Vector3(0f, pedestalHeight * 0.5f, 0f);
            var assets = GameAssets.I;
            SpawnOneShotBurst(origin, assets != null ? assets.fxSmokeMaterial : null, new Color(0.55f, 0.45f, 0.38f, 0.85f), 14, 1.5f, 3.8f, 0.5f, 1.1f, 1.0f, 1.5f);

            for (int i = 0; i < 6; i++)
            {
                float side = (i % 2 == 0) ? 1f : -1f;
                Vector3 offset = new Vector3(side * Random.Range(0.5f, 1.4f), Random.Range(-0.1f, 0.25f), Random.Range(0.2f, 0.9f));
                Vector3 impulse = new Vector3(side * Random.Range(2.6f, 4.6f), Random.Range(2.2f, 3.8f), Random.Range(1.8f, 3.4f));
                SpawnFallingSliceInternal(origin + offset, 1.15f, impulse, i);
            }
        }

        public int PickNextCakeIndex()
        {
            int idx = tierCounter++;
            var prefabs = GameAssets.I != null ? GameAssets.I.cakeTierPrefabs : null;
            if (prefabs != null && prefabs.Length > 0) return idx % prefabs.Length;
            return idx % 8;
        }

        public CakeFlavor PickNextFlavor()
        {
            return (CakeFlavor)(PickNextCakeIndex() % 8);
        }

        public static Color GetFlavorColor(CakeFlavor flavor)
        {
            switch (flavor)
            {
                case CakeFlavor.Strawberry: return new Color32(0xF8, 0x88, 0xAE, 0xFF);
                case CakeFlavor.Chocolate: return new Color32(0x72, 0x4A, 0x3A, 0xFF);
                case CakeFlavor.PinkBerry: return new Color32(0xFF, 0x9E, 0xBE, 0xFF);
                case CakeFlavor.GanachePink: return new Color32(0xF5, 0xC6, 0xD6, 0xFF);
                case CakeFlavor.Cheesecake: return new Color32(0xFA, 0xE2, 0xA8, 0xFF);
                case CakeFlavor.MacaronPink: return new Color32(0xFF, 0xA6, 0xC8, 0xFF);
                case CakeFlavor.ClassicCake: return new Color32(0xF8, 0xDC, 0xA2, 0xFF);
                default: return new Color32(0xF6, 0xC8, 0x6E, 0xFF);
            }
        }

        public CakeLayerData PlaceLayer(
            float centerX,
            float centerZ,
            float widthX,
            float widthZ,
            CakeFlavor? forcedFlavor = null,
            bool animatePop = true,
            int forcedPrefabIndex = -1)
        {
            EnsureHierarchy();

            int floorNum = layers.Count + 1;
            int prefabIdx = forcedPrefabIndex >= 0 ? forcedPrefabIndex : PickNextCakeIndex();
            CakeFlavor flavor = forcedFlavor ?? (CakeFlavor)(prefabIdx % 8);
            Color primary = GetFlavorColor(flavor);

            // Pivot at bottom of tier so squash/stretch always anchors flush against tier below!
            float bottomLocalY = (floorNum - 1) * layerHeight;

            var layer = new CakeLayerData
            {
                FloorNumber = floorNum,
                Center = new Vector3(centerX, bottomLocalY, 0f),
                WidthX = Mathf.Clamp(widthX, initialWidth * 0.50f, initialWidth),
                WidthZ = Mathf.Clamp(widthZ, initialWidth * 0.50f, initialWidth),
                PrefabIndex = prefabIdx,
                Flavor = flavor,
                PrimaryColor = primary
            };

            layer.Visual = CreateCakeVisual(layer, TowerRoot);
            layers.Add(layer);

            if (animatePop && layer.Visual != null)
            {
                activePopAnims.Add(new PopAnim
                {
                    Target = layer.Visual.transform,
                    Age = 0f,
                    Delay = 0f,
                    Duration = 0.24f,
                    Strength = 1.05f
                });
            }

            return layer;
        }

        /// <summary>
        /// Help Push-Up: stacks <paramref name="count"/> real 3D whole-cake tiers cleanly centered on top
        /// with a juicy staggered Push-Up spring pump and celebratory golden sparkles!
        /// </summary>
        public void AddPerfectFloors(int count)
        {
            if (count <= 0) return;

            float cx = TopCenter.x;
            float wx = TopWidthX;
            float wz = initialWidth;

            int animateCount = Mathf.Min(count, 6);
            int animStartIdx = count - animateCount;

            for (int i = 0; i < count; i++)
            {
                var placed = PlaceLayer(cx, 0f, wx, wz, null, animatePop: false);
                if (i >= animStartIdx && placed.Visual != null)
                {
                    int order = i - animStartIdx;
                    activePopAnims.Add(new PopAnim
                    {
                        Target = placed.Visual.transform,
                        Age = 0f,
                        Delay = order * 0.045f,
                        Duration = 0.28f,
                        Strength = 1.35f
                    });
                }
            }

            TriggerPushUpImpulse(Mathf.Lerp(0.75f, 1.65f, Mathf.Clamp01(count / 12f)));
            SpawnDropParticles(TopWorldPos, perfect: true, expanded: count >= 3);

            if (StackController.I != null)
                StackController.I.SyncActiveLayerToTowerTop();
        }

        /// <summary>
        /// Sabotage Smash-Down: compresses the remaining tower downward and launches real 3D cake slices
        /// (GameAssets.I.cakeSlicePrefabs) cleanly sideways/away from the front camera!
        /// </summary>
        public int RemoveTopFloors(int count, out int overflowCount)
        {
            if (count <= 0)
            {
                overflowCount = 0;
                return 0;
            }

            TriggerSmashDownImpulse(Mathf.Lerp(0.85f, 1.9f, Mathf.Clamp01(count / 15f)));

            int removed = Mathf.Min(count, layers.Count);
            overflowCount = Mathf.Max(0, count - removed);

            int spawnedThisCall = 0;
            int step = Mathf.Max(1, removed / Mathf.Max(1, maxDebrisPerRemoval));

            Vector3 impactPos = TopWorldPos;
            var assets = GameAssets.I;
            SpawnOneShotBurst(impactPos, assets != null ? assets.fxCreamSplatMaterial : null, new Color(1f, 0.94f, 0.84f, 0.95f), 14, 2.2f, 4.8f, 0.35f, 0.72f, 0.75f, 5.0f);

            for (int i = 0; i < removed; i++)
            {
                int lastIdx = layers.Count - 1;
                CakeLayerData layer = layers[lastIdx];
                layers.RemoveAt(lastIdx);

                Vector3 worldPos = layer.Visual != null
                    ? layer.Visual.transform.position + Vector3.up * (layerHeight * 0.5f)
                    : TowerRoot.TransformPoint(layer.Center + Vector3.up * (layerHeight * 0.5f));

                if (layer.Visual != null) Destroy(layer.Visual);

                if (spawnedThisCall < maxDebrisPerRemoval && (i % step == 0))
                {
                    spawnedThisCall++;
                    float sideSign = (spawnedThisCall % 2 == 0) ? 1f : -1f;
                    Vector3 impulse = new Vector3(
                        sideSign * Random.Range(3.2f, 5.4f),
                        Random.Range(1.4f, 3.0f),
                        Random.Range(2.0f, 3.8f));
                    Vector3 spawnPos = worldPos + new Vector3(sideSign * 1.15f, 0f, 0.45f);
                    SpawnFallingSliceInternal(spawnPos, Random.Range(1.25f, 1.55f), impulse, layer.PrefabIndex);
                }
            }

            if (StackController.I != null)
                StackController.I.SyncActiveLayerToTowerTop();

            return removed;
        }

        public void ShrinkTopLayer(float ratio, float minRatio = 0.68f)
        {
            if (layers.Count == 0 || ratio <= 0f) return;

            float clampShrink = Mathf.Clamp(ratio, 0.01f, 0.50f);
            float minW = initialWidth * Mathf.Clamp(minRatio, 0.50f, 0.95f);

            CakeLayerData top = layers[layers.Count - 1];
            top.WidthX = Mathf.Max(minW, top.WidthX * (1f - clampShrink));
            top.WidthZ = initialWidth;

            RebuildLayerVisual(top);

            if (StackController.I != null)
                StackController.I.SyncActiveLayerToTowerTop();
        }

        public void RestoreTopWidth()
        {
            if (layers.Count > 0)
            {
                CakeLayerData top = layers[layers.Count - 1];
                top.WidthX = initialWidth;
                top.WidthZ = initialWidth;
                RebuildLayerVisual(top);
            }

            if (StackController.I != null)
                StackController.I.SyncActiveLayerToTowerTop();
        }

        /// <summary>
        /// Spawns a real 3D cake slice (GameAssets.I.cakeSlicePrefabs) tumbling away from the front camera.
        /// </summary>
        public void SpawnFallingCutPiece(Vector3 worldPos, Vector3 size, Color color, Vector3 extraVelocity = default)
        {
            Vector3 impulse = extraVelocity.sqrMagnitude > 0.01f
                ? extraVelocity
                : new Vector3(Random.Range(-2.2f, 2.2f), 0.8f, 2.2f);
            float targetSliceSize = Mathf.Clamp(Mathf.Max(size.x, size.y) * 1.1f, 1.15f, 1.65f);
            SpawnFallingSliceInternal(worldPos, targetSliceSize, BiasAwayFromFrontCamera(impulse), tierCounter);
        }

        public void ResetTower()
        {
            for (int i = 0; i < layers.Count; i++)
            {
                if (layers[i].Visual != null) Destroy(layers[i].Visual);
            }
            layers.Clear();
            activePopAnims.Clear();

            if (winHeroCakeGo != null)
            {
                Destroy(winHeroCakeGo);
                winHeroCakeGo = null;
            }

            for (int i = 0; i < activeDebris.Count; i++)
            {
                if (activeDebris[i].Go != null) Destroy(activeDebris[i].Go);
            }
            activeDebris.Clear();

            tierCounter = 0;
            baseHpRatio = 1f;
            pedestalShattered = false;
            towerPumpScaleY = 1f;
            towerPumpVelocity = 0f;
            if (towerRoot != null) towerRoot.localScale = Vector3.one;

            if (pedestalRoot != null) pedestalRoot.localPosition = Vector3.zero;
            if (pedestalIntactRoot != null) pedestalIntactRoot.SetActive(true);
            UpdateBasePedestalVisual(1f, 1f);

            if (TowerWobble.I != null)
                TowerWobble.I.ResetWobble();
        }

        public GameObject CreateCakeVisual(CakeLayerData data, Transform parent)
        {
            GameObject prefab = ResolveCakeTierPrefab(data.PrefabIndex);
            var go = BuildNormalizedCakeInstance(
                prefab,
                $"CakeFloor_{data.FloorNumber}",
                parent,
                data.WidthX,
                layerHeight,
                data.WidthZ,
                seatOverlapFactor: 1.28f,
                sinkBottomFrac: 0.05f);
            go.transform.localPosition = data.Center;
            return go;
        }

        public GameObject CreatePreviewCakeVisual(float widthX, float widthZ, int prefabIndex, Transform parent)
        {
            GameObject prefab = ResolveCakeTierPrefab(prefabIndex);
            return BuildNormalizedCakeInstance(
                prefab,
                "SlidingCakeLayer",
                parent,
                widthX,
                layerHeight,
                widthZ,
                seatOverlapFactor: 1.28f,
                sinkBottomFrac: 0.05f);
        }

        public GameObject CreatePreviewCakeVisual(float widthX, float widthZ, CakeFlavor flavor, Transform parent)
        {
            return CreatePreviewCakeVisual(widthX, widthZ, (int)flavor, parent);
        }

        void RebuildLayerVisual(CakeLayerData data)
        {
            if (data.Visual != null) Destroy(data.Visual);
            data.Visual = CreateCakeVisual(data, TowerRoot);
            activePopAnims.Add(new PopAnim
            {
                Target = data.Visual.transform,
                Age = 0f,
                Delay = 0f,
                Duration = 0.22f,
                Strength = 1.0f
            });
        }

        static GameObject ResolveCakeTierPrefab(int index)
        {
            var assets = GameAssets.I;
            if (assets == null || assets.cakeTierPrefabs == null || assets.cakeTierPrefabs.Length == 0)
                return null;
            int len = assets.cakeTierPrefabs.Length;
            int safe = ((index % len) + len) % len;
            return assets.cakeTierPrefabs[safe];
        }

        static GameObject ResolveCakeSlicePrefab(int index)
        {
            var assets = GameAssets.I;
            if (assets == null || assets.cakeSlicePrefabs == null || assets.cakeSlicePrefabs.Length == 0)
                return null;
            int len = assets.cakeSlicePrefabs.Length;
            int safe = ((index % len) + len) % len;
            return assets.cakeSlicePrefabs[safe];
        }

        /// <summary>
        /// Instantiates a real 3D whole-cake FBX prefab and normalizes it via cached true Bounds:
        /// - Centered on X and Z inside the root.
        /// - Exact bottom (bounds.min.y) placed cleanly at local y = 0 so every tier sits 100% flush.
        /// - Scaled to fill (targetWidthX, targetHeight * seatOverlapFactor, targetWidthZ) cleanly.
        /// </summary>
        GameObject BuildNormalizedCakeInstance(
            GameObject prefab,
            string goName,
            Transform parent,
            float targetWidthX,
            float targetHeight,
            float targetWidthZ,
            float seatOverlapFactor,
            float sinkBottomFrac = 0f)
        {
            var root = new GameObject(goName);
            root.transform.SetParent(parent, false);

            if (prefab != null)
            {
                PrefabBoundsInfo b = GetPrefabBounds(prefab);
                var inst = Instantiate(prefab, root.transform, false);
                inst.name = prefab.name;
                StripColliders(inst);

                float safeX = Mathf.Max(0.01f, b.Size.x);
                float safeY = Mathf.Max(0.01f, b.Size.y);
                float safeZ = Mathf.Max(0.01f, b.Size.z);

                float sx = targetWidthX / safeX;
                float sy = (targetHeight * seatOverlapFactor) / safeY;
                float sz = targetWidthZ / safeZ;

                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = new Vector3(sx, sy, sz);
                inst.transform.localPosition = new Vector3(
                    -b.Center.x * sx,
                    -b.MinY * sy - targetHeight * sinkBottomFrac,
                    -b.Center.z * sz);
                return root;
            }

            // Ultra-rare fallback only if GameAssets has no cakeTierPrefabs assigned
            var cyl = CreatePrimitiveNoCollider(PrimitiveType.Cylinder, "FallbackCake", root.transform);
            cyl.transform.localPosition = new Vector3(0f, targetHeight * 0.5f, 0f);
            cyl.transform.localScale = new Vector3(targetWidthX, targetHeight * 0.5f, targetWidthZ);
            cyl.GetComponent<Renderer>().sharedMaterial = GetMaterial("fallback_cake_pink", new Color32(0xFF, 0x9A, 0xB8, 0xFF), 0.42f);
            return root;
        }

        PrefabBoundsInfo GetPrefabBounds(GameObject prefab)
        {
            if (boundsCache.TryGetValue(prefab, out PrefabBoundsInfo cached))
                return cached;

            var temp = Instantiate(prefab);
            temp.transform.position = Vector3.zero;
            temp.transform.rotation = Quaternion.identity;
            temp.transform.localScale = Vector3.one;

            Bounds b = MeasureLocalBounds(temp);
            Destroy(temp);

            var info = new PrefabBoundsInfo
            {
                Size = b.size,
                Center = b.center,
                MinY = b.min.y
            };
            boundsCache[prefab] = info;
            return info;
        }

        public static Bounds MeasureLocalBounds(GameObject root)
        {
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBounds = false;
            var rends = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (!hasBounds)
                {
                    b = rends[i].bounds;
                    hasBounds = true;
                }
                else
                {
                    b.Encapsulate(rends[i].bounds);
                }
            }
            return hasBounds ? b : new Bounds(Vector3.zero, Vector3.one);
        }

        static Vector3 BiasAwayFromFrontCamera(Vector3 impulse)
        {
            if (impulse.z < 1.6f) impulse.z = Random.Range(1.8f, 3.2f);
            return impulse;
        }

        void SpawnFallingSliceInternal(Vector3 worldPos, float targetSize, Vector3 impulse, int sliceIndex)
        {
            while (activeDebris.Count >= maxSimultaneousFallingPieces)
            {
                if (activeDebris[0].Go != null) Destroy(activeDebris[0].Go);
                activeDebris.RemoveAt(0);
            }

            var go = new GameObject("RealCakeSliceDebris");
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(0f, 360f), Random.Range(-15f, 15f));

            GameObject slicePrefab = ResolveCakeSlicePrefab(sliceIndex);
            if (slicePrefab != null)
            {
                PrefabBoundsInfo b = GetPrefabBounds(slicePrefab);
                float maxDim = Mathf.Max(b.Size.x, b.Size.y, b.Size.z, 0.01f);
                float s = targetSize / maxDim;
                var inst = Instantiate(slicePrefab, go.transform, false);
                inst.name = slicePrefab.name;
                StripColliders(inst);
                inst.transform.localScale = Vector3.one * s;
                inst.transform.localPosition = -b.Center * s;
            }
            else
            {
                var fb = CreatePrimitiveNoCollider(PrimitiveType.Cylinder, "SliceFallback", go.transform);
                fb.transform.localScale = new Vector3(targetSize * 0.7f, targetSize * 0.35f, targetSize * 0.7f);
                fb.GetComponent<Renderer>().sharedMaterial = GetMaterial("slice_fb", new Color32(0xFF, 0xA8, 0xC4, 0xFF), 0.4f);
            }

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.linearVelocity = impulse;
            rb.angularVelocity = new Vector3(
                Random.Range(-4.5f, 4.5f),
                Random.Range(-4.5f, 4.5f),
                Random.Range(-4.5f, 4.5f));

            activeDebris.Add(new FallingDebris
            {
                Go = go,
                BaseScale = Vector3.one,
                DieTime = Time.time + debrisLifetime
            });
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float now = Time.time;

            // Whole-tower Push-Up / Smash-Down spring physics
            if (towerRoot != null)
            {
                float accel = (1f - towerPumpScaleY) * 95f - towerPumpVelocity * 11f;
                towerPumpVelocity += accel * dt;
                towerPumpScaleY = Mathf.Clamp(towerPumpScaleY + towerPumpVelocity * dt, 0.78f, 1.14f);
                if (Mathf.Abs(towerPumpScaleY - 1f) < 0.001f && Mathf.Abs(towerPumpVelocity) < 0.005f)
                {
                    towerPumpScaleY = 1f;
                    towerPumpVelocity = 0f;
                }
                float invXZ = 1f / Mathf.Sqrt(Mathf.Max(0.5f, towerPumpScaleY));
                towerRoot.localScale = new Vector3(invXZ, towerPumpScaleY, invXZ);
            }

            // Individual tier squash & stretch pop-in animations (bottom-anchored so zero gap!)
            for (int i = activePopAnims.Count - 1; i >= 0; i--)
            {
                PopAnim anim = activePopAnims[i];
                if (anim.Target == null)
                {
                    activePopAnims.RemoveAt(i);
                    continue;
                }

                if (anim.Delay > 0f)
                {
                    anim.Delay -= dt;
                    anim.Target.localScale = Vector3.one;
                    activePopAnims[i] = anim;
                    continue;
                }

                anim.Age += dt;
                float t = Mathf.Clamp01(anim.Age / anim.Duration);
                if (t >= 1f)
                {
                    anim.Target.localScale = Vector3.one;
                    activePopAnims.RemoveAt(i);
                }
                else
                {
                    // Expand slightly outward & upward without ever dipping below 1.0 in Y (zero air gaps!)
                    float s = Mathf.Sin(t * Mathf.PI) * anim.Strength;
                    float sxz = 1f + s * 0.10f;
                    float sy = 1f + s * 0.05f;
                    anim.Target.localScale = new Vector3(sxz, sy, sxz);
                    activePopAnims[i] = anim;
                }
            }

            // Cleanup expired falling 3D cake slices (auto-destroy <= 1.75s, quadratic shrink)
            for (int i = activeDebris.Count - 1; i >= 0; i--)
            {
                var d = activeDebris[i];
                if (d.Go == null || now >= d.DieTime)
                {
                    if (d.Go != null) Destroy(d.Go);
                    activeDebris.RemoveAt(i);
                    continue;
                }

                float remain = d.DieTime - now;
                if (remain < 0.85f)
                {
                    float f = Mathf.Clamp01(remain / 0.85f);
                    d.Go.transform.localScale = d.BaseScale * (f * f);
                }
            }

            // Critical pedestal (< 25% HP): frantic shake
            if (!pedestalShattered && pedestalRoot != null)
            {
                if (baseHpRatio < 0.25f && baseHpRatio > 0f)
                {
                    float shake = 0.07f * (1f - baseHpRatio / 0.25f) + 0.025f;
                    pedestalRoot.localPosition = new Vector3(
                        Mathf.Sin(now * 48f) * shake,
                        0f,
                        Mathf.Cos(now * 41f) * shake);
                }
                else
                {
                    pedestalRoot.localPosition = Vector3.zero;
                }
            }
        }

        public Material GetMaterial(string key, Color color, float smoothness, float metallic = 0f)
        {
            return GetTexturedMaterial(key, color, null, Vector2.one, smoothness, metallic);
        }

        public Material GetTexturedMaterial(string key, Color color, Texture2D tex, Vector2 tiling, float smoothness, float metallic = 0f)
        {
            if (materialCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            if (cachedLitShader == null)
            {
                cachedLitShader = Shader.Find("Universal Render Pipeline/Lit")
                    ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                    ?? Shader.Find("Standard")
                    ?? Shader.Find("Sprites/Default");
            }

            var mat = new Material(cachedLitShader) { name = "Mat_" + key };
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (tex != null)
            {
                mat.mainTexture = tex;
                mat.mainTextureScale = tiling;
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", tex);
                    mat.SetTextureScale("_BaseMap", tiling);
                }
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            materialCache[key] = mat;
            return mat;
        }

        public Material GetUnlitMaterial(string key, Color color)
        {
            if (materialCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            if (cachedUnlitShader == null)
            {
                cachedUnlitShader = Shader.Find("Universal Render Pipeline/Unlit")
                    ?? Shader.Find("Unlit/Color")
                    ?? Shader.Find("Sprites/Default")
                    ?? Shader.Find("Standard");
            }

            var mat = new Material(cachedUnlitShader) { name = "Unlit_" + key };
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            materialCache[key] = mat;
            return mat;
        }

        public static void StripColliders(GameObject root)
        {
            if (root == null) return;
            var cols = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) Destroy(cols[i]);
        }

        public static GameObject CreatePrimitiveNoCollider(PrimitiveType type, string name, Transform parent)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }
    }
}
