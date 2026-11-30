using System.Collections.Generic;
using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Quản lý hiệu ứng hình ảnh 3D Phase 5 (Tinh gọn, sạch sẽ, đẳng cấp Studio):
    /// Chỉ giữ đúng 3 hiệu ứng cốt lõi:
    ///   1. Push-Up Celebration (`giup_cong_tang`): luồng sao vàng + pháo giấy + hào quang đẩy tháp lên.
    ///   2. Smash-Down Impact (`pha_tru_tang`): sóng xung kích + kem văng + khói đập tháp xuống.
    ///   3. Quạt Trần Số 5 (`pha_quat_tran`): quạt trần 5 cánh cong bóng mịn hạ êm xuống trên đỉnh bánh kèm gió xoáy.
    /// Toàn bộ hạt dùng ParticleSystem với material VFX URP thật từ GameAssets (0 khối vuông, 0 nhân vật/động vật thừa).
    /// </summary>
    public class EffectVisuals : MonoBehaviour
    {
        public static EffectVisuals I { get; private set; }

        const int MaxActiveParticles = 28;

        struct ActiveFx
        {
            public GameObject Go;
            public float DieTime;
        }

        readonly List<ActiveFx> particles = new List<ActiveFx>(MaxActiveParticles);

        // Quạt trần số 5 (hạ êm xuống khi bật, thu lên khi tắt)
        GameObject fanRoot;
        Transform fanSpinner;
        ParticleSystem fanWindPs;
        ParticleSystem fanSparklePs;
        bool fanVisible;
        float fanBlend;
        Vector3 fanTargetTopPos;

        static Shader cachedLitShader;
        static readonly Dictionary<long, Material> materialCache = new Dictionary<long, Material>();

        void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }
            I = this;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            CleanupParticles();

            if (fanRoot != null)
            {
                float targetBlend = fanVisible ? 1f : 0f;
                fanBlend = Mathf.MoveTowards(fanBlend, targetBlend, dt * 4.5f);

                if (fanBlend <= 0.001f && !fanVisible)
                {
                    if (fanRoot.activeSelf)
                    {
                        if (fanWindPs != null && fanWindPs.isPlaying) fanWindPs.Stop();
                        if (fanSparklePs != null && fanSparklePs.isPlaying) fanSparklePs.Stop();
                        fanRoot.SetActive(false);
                    }
                }
                else
                {
                    if (!fanRoot.activeSelf) fanRoot.SetActive(true);
                    float eased = 1f - Mathf.Pow(1f - fanBlend, 3f);
                    // Hạ êm từ cao (+5.8) xuống vị trí đẹp ngay phía trên đỉnh bánh (+2.75) rõ nét trong khung 1080x1080
                    float heightOffset = Mathf.Lerp(5.8f, 2.75f, eased);
                    Vector3 desiredPos = fanTargetTopPos + new Vector3(0f, heightOffset, -0.15f);
                    fanRoot.transform.position = Vector3.Lerp(fanRoot.transform.position, desiredPos, 1f - Mathf.Exp(-10f * dt));

                    if (fanSpinner != null)
                    {
                        fanSpinner.Rotate(0f, 1180f * dt, 0f, Space.Self);
                    }
                }
            }
        }

        public void ResetFieldVisuals()
        {
            ClearParticles();
            fanVisible = false;
            fanBlend = 0f;
            if (fanRoot != null)
            {
                if (fanWindPs != null && fanWindPs.isPlaying) fanWindPs.Stop();
                if (fanSparklePs != null && fanSparklePs.isPlaying) fanSparklePs.Stop();
                fanRoot.SetActive(false);
            }
        }

        // =====================================================================
        // 1. GIÚP: XÂY THÊM TẦNG BÁNH (Push-Up Celebration VFX)
        // =====================================================================

        public void SpawnPushUpCelebration(Vector3 topPos, int amount)
        {
            var assets = GameAssets.I;
            int starCount = Mathf.Clamp(12 + amount * 2, 14, 34);
            int confettiCount = Mathf.Clamp(14 + amount * 2, 16, 40);

            SpawnPushUpStream(topPos, new Color(1f, 0.88f, 0.30f, 1f), starCount);
            SpawnConfettiShower(topPos + Vector3.up * 0.85f, confettiCount);
            SpawnImpactRing(topPos + new Vector3(0f, 0.45f, -0.35f), new Color(1f, 0.86f, 0.32f, 1f), amount >= 5 ? 5.2f : 3.8f);
            SpawnParticleBurst(topPos + Vector3.up * 0.55f, assets?.fxGlowMaterial, new Color(1f, 0.92f, 0.60f, 0.80f), 8, 1.45f, 2.2f, 0.85f);
        }

        // =====================================================================
        // 2. PHÁ: ĐẬP VỠ TẦNG BÁNH (Smash-Down Impact VFX)
        // =====================================================================

        public void SpawnSmashImpact(Vector3 topPos, int amount)
        {
            var assets = GameAssets.I;
            bool heavy = amount >= 5;

            SpawnImpactRing(topPos + new Vector3(0f, 0.45f, -0.35f), new Color(1f, 0.36f, 0.24f, 1f), heavy ? 5.8f : 4.2f);
            SpawnParticleBurst(topPos + Vector3.up * 0.45f, assets?.fxCreamSplatMaterial, new Color(1f, 0.94f, 0.84f, 1f), heavy ? 24 : 16, 0.58f, 4.8f, 1.15f);
            SpawnParticleBurst(topPos + Vector3.up * 0.55f, assets?.fxSmokeMaterial, new Color(0.95f, 0.90f, 0.88f, 0.72f), heavy ? 16 : 10, 1.15f, 3.2f, 1.1f);
            SpawnDownwardShockSparks(topPos + Vector3.up * 0.75f, heavy ? 20 : 12);
        }

        // =====================================================================
        // 3. PHÁ: QUẠT TRẦN SỐ 5 (Sleek Sculpted 5-Blade Ceiling Fan + Wind Swirl)
        // =====================================================================

        public void SetFanVisible(bool visible, Vector3 topPos)
        {
            fanVisible = visible;
            fanTargetTopPos = topPos;

            if (visible)
            {
                EnsureCeilingFanBuilt();
                if (!fanRoot.activeSelf)
                {
                    fanRoot.SetActive(true);
                    fanRoot.transform.position = topPos + new Vector3(0f, 5.4f, -0.15f);
                    fanBlend = Mathf.Max(fanBlend, 0.12f);
                }
                if (fanWindPs != null && !fanWindPs.isPlaying) fanWindPs.Play();
                if (fanSparklePs != null && !fanSparklePs.isPlaying) fanSparklePs.Play();
            }
        }

        void EnsureCeilingFanBuilt()
        {
            if (fanRoot != null) return;

            fanRoot = new GameObject("Fx_CeilingFan_Sleek");

            // Bảng màu kẹo ngọt sang trọng: vàng champagne kim loại + kem vani + xanh bạc hà bóng mịn
            var goldTrim = new Color32(246, 200, 96, 255);
            var creamBody = new Color32(255, 246, 228, 255);
            var mintBlade = new Color32(138, 224, 212, 255);
            var roseAccent = new Color32(255, 148, 178, 255);
            var lightGlobe = new Color32(255, 252, 234, 255);

            // Chụp trần + thanh treo vàng champagne gọn gàng
            CreateMeshPart("FanCanopy", EffectMeshBuilder.GetFanCanopyMesh(), fanRoot.transform,
                new Vector3(0f, 1.65f, 0f), Vector3.one, goldTrim, 0.68f);
            CreatePrimitivePart(PrimitiveType.Cylinder, fanRoot.transform,
                new Vector3(0f, 0.92f, 0f), new Vector3(0.11f, 0.78f, 0.11f), goldTrim, 0.72f);

            // Cụm quay chính (nghiêng nhẹ 12° về phía camera chính diện để thấy rõ toàn bộ 5 cánh quay tít!)
            var tiltPivot = new GameObject("FanTiltPivot");
            tiltPivot.transform.SetParent(fanRoot.transform, false);
            tiltPivot.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);

            var spinnerGo = new GameObject("FanSpinner");
            spinnerGo.transform.SetParent(tiltPivot.transform, false);
            fanSpinner = spinnerGo.transform;

            // Bầu động cơ tiện tròn mượt + viền vàng + chao đèn tròn ấm phía dưới
            CreateMeshPart("MotorBell", EffectMeshBuilder.GetFanMotorHousingMesh(), fanSpinner,
                Vector3.zero, new Vector3(1.12f, 1.05f, 1.12f), creamBody, 0.52f);
            CreatePrimitivePart(PrimitiveType.Cylinder, fanSpinner,
                new Vector3(0f, 0.02f, 0f), new Vector3(1.50f, 0.055f, 1.50f), goldTrim, 0.76f);
            CreatePrimitivePart(PrimitiveType.Sphere, fanSpinner,
                new Vector3(0f, -0.34f, 0f), new Vector3(0.56f, 0.34f, 0.56f), lightGlobe, 0.78f);

            // 5 cánh quạt thuôn cong khí động học (procedural airfoil blade) kèm tay đỡ vàng
            Mesh bladeMesh = EffectMeshBuilder.GetFanBladeMesh();
            for (int i = 0; i < 5; i++)
            {
                var arm = new GameObject($"BladeArm_{i}");
                arm.transform.SetParent(fanSpinner, false);
                arm.transform.localRotation = Quaternion.Euler(0f, i * 72f, 0f);

                // Tay đỡ kim loại vàng nối thân động cơ với cánh
                CreatePrimitivePart(PrimitiveType.Cube, arm.transform,
                    new Vector3(0.72f, 0.02f, 0f), new Vector3(0.42f, 0.06f, 0.16f), goldTrim, 0.72f);

                // Cánh cong bóng mịn (xen kẽ bạc hà / hồng dâu nhạt)
                Color32 bladeColor = (i % 2 == 0) ? mintBlade : roseAccent;
                CreateMeshPart($"Blade_{i}", bladeMesh, arm.transform,
                    Vector3.zero, Vector3.one, bladeColor, 0.58f);
            }

            // Luồng gió xoáy mạnh thổi xuống tháp bánh (ParticleSystem thật)
            var windGo = new GameObject("FanWindSwirl");
            windGo.transform.SetParent(fanRoot.transform, false);
            windGo.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            fanWindPs = ConfigureWindSwirlParticles(windGo);

            // Hạt gió lấp lánh tăng cảm giác chuyển động xoáy
            var sparkleGo = new GameObject("FanWindSparkles");
            sparkleGo.transform.SetParent(fanRoot.transform, false);
            sparkleGo.transform.localPosition = new Vector3(0f, -0.65f, 0f);
            fanSparklePs = ConfigureWindSparkleParticles(sparkleGo);

            fanRoot.SetActive(false);
        }

        // =====================================================================
        // PARTICLE SYSTEMS URP THẬT
        // =====================================================================

        void SpawnPushUpStream(Vector3 pos, Color color, int count)
        {
            var assets = GameAssets.I;
            var go = CreateParticleObject("Vfx_PushUp", pos, 1.9f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.25f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.80f, 1.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.6f, 6.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.42f, 0.78f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = color;
            main.gravityModifier = -0.38f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(count + 4, 40);

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 24f;
            shape.radius = 1.65f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.95f, 0.6f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            ApplyParticleRenderer(ps, assets?.fxStarMaterial ?? assets?.fxGlowMaterial);
            ps.Play();
        }

        void SpawnDownwardShockSparks(Vector3 pos, int count)
        {
            var assets = GameAssets.I;
            var go = CreateParticleObject("Vfx_SmashSparks", pos, 1.4f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.2f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.2f, 6.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.36f, 0.66f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(1f, 0.48f, 0.24f, 1f);
            main.gravityModifier = 0.95f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(count + 4, 28);

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 1.2f;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.76f, 0.26f), 0f), new GradientColorKey(new Color(1f, 0.24f, 0.16f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            ApplyParticleRenderer(ps, assets?.fxStarMaterial ?? assets?.fxFireMaterial);
            ps.Play();
        }

        void SpawnParticleBurst(Vector3 pos, Material mat, Color color, int count, float size, float speed, float lifetime)
        {
            var go = CreateParticleObject("Vfx_Burst", pos, lifetime + 0.5f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.25f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.65f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.65f, size * 1.25f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = color;
            main.gravityModifier = 0.55f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(count + 4, 32);

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.55f;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.55f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.18f));

            ApplyParticleRenderer(ps, mat ?? GameAssets.I?.fxStarMaterial);
            ps.Play();
        }

        void SpawnConfettiShower(Vector3 pos, int count)
        {
            var assets = GameAssets.I;
            var go = CreateParticleObject("Vfx_Confetti", pos, 2.2f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.3f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.8f, 6.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.52f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.58f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(count + 4, 48);

            var palette = new Gradient();
            palette.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color32(255, 107, 157, 255), 0.0f),
                    new GradientColorKey(new Color32(255, 212, 59, 255), 0.25f),
                    new GradientColorKey(new Color32(46, 204, 113, 255), 0.50f),
                    new GradientColorKey(new Color32(56, 189, 248, 255), 0.75f),
                    new GradientColorKey(new Color32(255, 138, 76, 255), 1.0f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            var startCol = new ParticleSystem.MinMaxGradient(palette);
            startCol.mode = ParticleSystemGradientMode.RandomColor;
            main.startColor = startCol;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 44f;
            shape.radius = 0.8f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-5f, 5f);

            ApplyParticleRenderer(ps, assets?.fxConfettiMaterial ?? assets?.fxStarMaterial);
            ps.Play();
        }

        void SpawnImpactRing(Vector3 pos, Color color, float maxSize)
        {
            var assets = GameAssets.I;
            var go = CreateParticleObject("Vfx_ImpactRing", pos, 0.9f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.1f;
            main.loop = false;
            main.startLifetime = 0.55f;
            main.startSpeed = 0f;
            main.startSize = maxSize;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 4;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.18f, 1f, 1.0f));

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            var pr = ApplyParticleRenderer(ps, assets?.fxImpactRingMaterial ?? assets?.fxGlowMaterial);
            if (pr != null) pr.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
        }

        static ParticleSystem ConfigureWindSwirlParticles(GameObject go)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.15f);
            main.startSpeed = 0.4f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.75f, 1.45f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.86f, 0.98f, 1f, 0.55f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 48;

            var emission = ps.emission;
            emission.rateOverTime = 26f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 2.15f;
            shape.rotation = new Vector3(90f, 0f, 0f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(5.5f);
            vel.y = new ParticleSystem.MinMaxCurve(-3.8f);

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.90f, 0.99f, 1f), 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.25f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            ApplyParticleRenderer(ps, GameAssets.I?.fxSmokeMaterial ?? GameAssets.I?.fxGlowMaterial);
            return ps;
        }

        static ParticleSystem ConfigureWindSparkleParticles(GameObject go)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.85f;
            main.startSpeed = 0.3f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.44f);
            main.startColor = new Color(0.72f, 0.96f, 1f, 0.9f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 32;

            var emission = ps.emission;
            emission.rateOverTime = 16f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 2.35f;
            shape.rotation = new Vector3(90f, 0f, 0f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(6.8f);
            vel.y = new ParticleSystem.MinMaxCurve(-4.2f);

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.6f, 0.95f, 1f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.3f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            ApplyParticleRenderer(ps, GameAssets.I?.fxStarMaterial ?? GameAssets.I?.fxGlowMaterial);
            return ps;
        }

        static ParticleSystemRenderer ApplyParticleRenderer(ParticleSystem ps, Material mat)
        {
            var pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr == null) return null;
            if (mat != null)
            {
                pr.sharedMaterial = mat;
            }
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                pr.sharedMaterial = new Material(sh);
            }
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            return pr;
        }

        GameObject CreateParticleObject(string name, Vector3 pos, float lifetime)
        {
            while (particles.Count >= MaxActiveParticles)
            {
                DestroySafe(particles[0].Go);
                particles.RemoveAt(0);
            }
            var go = new GameObject(name);
            go.transform.position = pos;
            particles.Add(new ActiveFx { Go = go, DieTime = Time.time + lifetime });
            return go;
        }

        void CleanupParticles()
        {
            float now = Time.time;
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                if (particles[i].Go == null || now >= particles[i].DieTime)
                {
                    DestroySafe(particles[i].Go);
                    particles.RemoveAt(i);
                }
            }
        }

        void ClearParticles()
        {
            for (int i = 0; i < particles.Count; i++) DestroySafe(particles[i].Go);
            particles.Clear();
        }

        static GameObject CreateMeshPart(string name, Mesh mesh, Transform parent, Vector3 localPos, Vector3 localScale,
            Color32 color, float smoothness)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = GetSolidMaterial(color, smoothness);
            return go;
        }

        static GameObject CreatePrimitivePart(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale,
            Color32 color, float smoothness)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = GetSolidMaterial(color, smoothness);
            return go;
        }

        static void DestroySafe(GameObject go)
        {
            if (go != null) Destroy(go);
        }

        static Material GetSolidMaterial(Color32 color, float smoothness)
        {
            long key = ((long)color.r << 32) | ((long)color.g << 24) | ((long)color.b << 16) | ((long)color.a << 8)
                     | (long)Mathf.RoundToInt(smoothness * 20f);
            if (materialCache.TryGetValue(key, out var mat) && mat != null) return mat;

            if (cachedLitShader == null)
            {
                cachedLitShader = Shader.Find("Universal Render Pipeline/Lit")
                               ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                               ?? Shader.Find("Standard");
            }
            mat = new Material(cachedLitShader);
            Color c = color;
            mat.color = c;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            materialCache[key] = mat;
            return mat;
        }
    }
}
