using UnityEngine;

namespace DauTruong
{
    /// <summary>
    /// Hiệu ứng sinh động cho cụm thác nước 2 lớp (bọt đỉnh thác, tia nước cong rơi, sương mù chân thác)
    /// và mây trôi nhẹ quanh đảo bay. Dùng ParticleSystem gọn nhẹ để giữ 60 FPS.
    /// </summary>
    public class IslandAmbience : MonoBehaviour
    {
        [Header("Vị trí thác nước mới ở rìa trước")]
        public bool hasWaterfall = true;
        public Vector3 waterfallLip = new Vector3(-4.2f, -1.55f, 9.6f);
        public Vector3 waterfallBottom = new Vector3(-5.2f, -26.0f, 12.0f);
        public Vector3 waterfallDir = new Vector3(-0.41f, 0f, 0.91f);
        public Vector3 springSplashPos = new Vector3(-3.8f, -1.5f, 8.2f);
        public float waterfallWidth = 3.6f;

        [Header("Mây trôi")]
        public Transform[] clouds;

        Vector3[] cloudBase;
        float[] cloudPhase;
        float[] cloudSpeed;
        Mesh sphereMesh;

        void Start()
        {
            if (hasWaterfall)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphereMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(tmp);

                var fxMat = GameAssets.I != null ? GameAssets.I.fx : null;
                if (fxMat != null)
                {
                    BuildSpringSplash(fxMat);
                    BuildCrestFoam(fxMat);
                    BuildFallingSpray(fxMat);
                    BuildBaseMist(fxMat);
                }
            }

            if (clouds != null && clouds.Length > 0)
            {
                cloudBase = new Vector3[clouds.Length];
                cloudPhase = new float[clouds.Length];
                cloudSpeed = new float[clouds.Length];
                for (int i = 0; i < clouds.Length; i++)
                {
                    if (clouds[i] == null) continue;
                    cloudBase[i] = clouds[i].localPosition;
                    cloudPhase[i] = i * 1.37f;
                    cloudSpeed[i] = 0.22f + (i % 4) * 0.08f;
                }
            }
        }

        void Update()
        {
            if (clouds == null || cloudBase == null) return;
            float t = Time.time;
            for (int i = 0; i < clouds.Length; i++)
            {
                if (clouds[i] == null) continue;
                var p = cloudBase[i];
                float ph = cloudPhase[i];
                float sp = cloudSpeed[i];
                p.x += Mathf.Sin(t * sp + ph) * 1.4f;
                p.y += Mathf.Cos(t * sp * 1.3f + ph) * 0.35f;
                clouds[i].localPosition = p;
            }
        }

        ParticleSystem CreateMeshPs(string name, Vector3 pos, Material mat, int maxParticles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.prewarm = true;
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = sphereMesh;
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        Vector3 OutDir => waterfallDir.sqrMagnitude > 0.001f ? new Vector3(waterfallDir.x, 0f, waterfallDir.z).normalized : Vector3.forward;

        // Bọt sủi trắng nơi dòng suối nguồn từ hốc đá đổ xuống hồ trên
        void BuildSpringSplash(Material mat)
        {
            var ps = CreateMeshPs("Bot_Suoi_Nguon", springSplashPos + new Vector3(0f, 0.08f, 0f), mat, 45);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.40f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.95f, 0.99f, 1f, 0.92f),
                new Color(0.72f, 0.96f, 1f, 0.84f));
            main.gravityModifier = 0.35f;

            var em = ps.emission;
            em.rateOverTime = 18f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.55f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.35f), new Keyframe(0.35f, 1.0f), new Keyframe(1f, 0.05f)));

            ps.Play();
        }

        // Bọt trắng sủi cuộn ở mép tràn hồ đá nơi thác đổ cong ra trước
        void BuildCrestFoam(Material mat)
        {
            var d = OutDir;
            var ps = CreateMeshPs("Bot_Dinh_Thac", waterfallLip + d * 0.25f + Vector3.up * 0.06f, mat, 90);
            ps.transform.rotation = Quaternion.LookRotation(d, Vector3.up);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.48f, 0.92f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 1.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.58f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.95f, 0.99f, 1f, 0.92f),
                new Color(0.76f, 0.96f, 1f, 0.84f));
            main.gravityModifier = 0.24f;

            var em = ps.emission;
            em.rateOverTime = 30f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(waterfallWidth * 0.88f, 0.18f, 0.38f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.z = new ParticleSystem.MinMaxCurve(0.85f, 1.7f);
            vel.y = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.35f), new Keyframe(0.32f, 1.0f), new Keyframe(1f, 0.05f)));

            ps.Play();
        }

        // Giọt nước lấp lánh bắn cong dọc theo màn thác cao
        void BuildFallingSpray(Material mat)
        {
            var d = OutDir;
            var ps = CreateMeshPs("Giot_Thac_Roi", waterfallLip + d * 0.65f + Vector3.down * 0.25f, mat, 120);
            ps.transform.rotation = Quaternion.LookRotation(d, Vector3.up);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.45f, 2.25f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.32f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.97f, 1f, 1f, 0.90f),
                new Color(0.56f, 0.93f, 1f, 0.82f));
            main.gravityModifier = 0.92f;

            var em = ps.emission;
            em.rateOverTime = 34f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(waterfallWidth * 0.85f, 0.35f, 0.30f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.z = new ParticleSystem.MinMaxCurve(0.65f, 1.45f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.65f), new Keyframe(0.65f, 1f), new Keyframe(1f, 0.08f)));

            ps.Play();
        }

        // Làn sương mù cuộn tròn mềm mại lưng chừng và dưới chân thác hòa vào mây
        void BuildBaseMist(Material mat)
        {
            var d = OutDir;
            var mistPos = Vector3.Lerp(waterfallLip, waterfallBottom, 0.48f) + d * 0.65f;
            var ps = CreateMeshPs("Suong_Chan_Thac", mistPos, mat, 85);
            ps.transform.rotation = Quaternion.LookRotation(d, Vector3.up);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.25f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.96f, 0.99f, 1f, 0.78f),
                new Color(0.84f, 0.95f, 1f, 0.64f));
            main.gravityModifier = -0.08f;

            var em = ps.emission;
            em.rateOverTime = 18f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(waterfallWidth * 1.35f, 3.6f, 1.0f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.35f), new Keyframe(0.42f, 1.15f), new Keyframe(1f, 0.05f)));

            ps.Play();
        }
    }
}
