using System.Collections.Generic;
using UnityEngine;

namespace DauTruong
{
    /// <summary>
    /// Hiệu ứng đơn giản của bản web, làm lại bằng Particle System và LineRenderer có pool:
    /// burst (hạt khối vuông), beam (tia laze, sét), shockRing (vòng sóng trên mặt đất).
    /// Đây là mức "giống bản web". Phần làm đẹp (giai đoạn 6) thay dần từng cái.
    /// </summary>
    public class Fx : MonoBehaviour
    {
        public static Fx I { get; private set; }

        ParticleSystem fall, lightG, flat, rise;
        Mesh cube;
        Material mat;
        readonly Dictionary<string, (ParticleSystem ps, SpriteFxAsset meta)> spriteSystems = new Dictionary<string, (ParticleSystem, SpriteFxAsset)>();

        sealed class Line
        {
            public LineRenderer outer, inner;
            public float life, max, width;
            public bool ring;
            public bool crack;
            public bool slash;
            public float maxR;
        }
        readonly List<Line> active = new List<Line>();
        readonly Stack<Line> poolBeams = new Stack<Line>(), poolRings = new Stack<Line>(), poolCracks = new Stack<Line>(), poolSlashes = new Stack<Line>();
        AnimationCurve slashCurve, crackOuterCurve, crackInnerCurve;

        sealed class CraterProp
        {
            public GameObject go;
            public Material decalMat;
            public Vector3 basePos;
            public float sinkDepth;
            public float life, max;
        }
        readonly List<CraterProp> craterProps = new List<CraterProp>();
        Material rockSlabMat;

        void Awake()
        {
            I = this;
            mat = GameAssets.I.fx;
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            fall = MakeSystem("Hat_Roi", 0.92f);
            lightG = MakeSystem("Hat_Nhe", 0.12f);
            flat = MakeSystem("Hat_Lo_Lung", 0f);
            rise = MakeSystem("Hat_Bay_Len", -0.25f);
            slashCurve = new AnimationCurve(
                new Keyframe(0f, 0.05f),
                new Keyframe(0.28f, 0.92f),
                new Keyframe(0.55f, 1.0f),
                new Keyframe(0.82f, 0.72f),
                new Keyframe(1f, 0.02f)
            );
            // Đường cong thuôn nhọn sắc từ tâm miệng hố ra tới mũi nứt mảnh như đá vỡ thật
            crackOuterCurve = new AnimationCurve(
                new Keyframe(0f, 1.0f),
                new Keyframe(0.25f, 0.68f),
                new Keyframe(0.58f, 0.30f),
                new Keyframe(0.85f, 0.09f),
                new Keyframe(1f, 0.0f)
            );
            crackInnerCurve = new AnimationCurve(
                new Keyframe(0f, 1.0f),
                new Keyframe(0.22f, 0.62f),
                new Keyframe(0.52f, 0.18f),
                new Keyframe(0.76f, 0.0f),
                new Keyframe(1f, 0.0f)
            );
            InitSpriteSystems();
        }

        void InitSpriteSystems()
        {
            var list = GameAssets.I != null ? GameAssets.I.pixelFx : null;
            if (list == null) return;
            foreach (var fx in list)
            {
                if (string.IsNullOrEmpty(fx.name) || fx.material == null || spriteSystems.ContainsKey(fx.name)) continue;
                var go = new GameObject("SpriteFx_" + fx.name);
                go.transform.SetParent(transform, false);
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = ps.main;
                main.playOnAwake = false;
                main.loop = true;
                main.duration = 1f;
                main.maxParticles = 64;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startSize3D = true;
                main.gravityModifier = 0f;

                var em = ps.emission;
                em.rateOverTime = 0f;

                var shape = ps.shape;
                shape.enabled = false;

                var tsa = ps.textureSheetAnimation;
                tsa.enabled = true;
                tsa.mode = ParticleSystemAnimationMode.Grid;
                tsa.numTilesX = Mathf.Max(1, fx.cols);
                tsa.numTilesY = Mathf.Max(1, fx.rows);
                tsa.animation = ParticleSystemAnimationType.WholeSheet;
                tsa.cycleCount = 1;
                float totalCells = Mathf.Max(1f, fx.cols * fx.rows);
                float endNorm = Mathf.Clamp01((Mathf.Max(1, fx.frames) - 0.5f) / totalCells);
                tsa.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, endNorm));

                var r = go.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Billboard;
                r.sharedMaterial = fx.material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.sortingFudge = -2f;

                ps.Play();
                spriteSystems[fx.name] = (ps, fx);
            }
        }

        /// <summary>Phát hiệu ứng sprite sheet từ thư viện patch-gg/pixelfx (billboard GPU, dùng chung pool).</summary>
        public void PlaySprite(string name, Vector3 pos, float height = 2.5f, float speedMul = 1f, Color? tint = null)
        {
            if (!spriteSystems.TryGetValue(name, out var entry)) return;
            var fx = entry.meta;
            float dur = (Mathf.Max(1, fx.frames) / Mathf.Max(1f, fx.fps)) / Mathf.Max(0.2f, speedMul);
            var ep = new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = Vector3.zero,
                startSize3D = new Vector3(height * Mathf.Max(0.2f, fx.aspect), height, 1f),
                startLifetime = dur,
                startColor = tint ?? Color.white,
            };
            entry.ps.Emit(ep, 1);
        }

        ParticleSystem MakeSystem(string name, float gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1f;
            main.maxParticles = 4000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            main.startRotation3D = true;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.05f));
            var rol = ps.rotationOverLifetime;
            rol.enabled = true;
            rol.separateAxes = true;
            rol.x = 6f;
            rol.y = 4f;
            rol.z = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = cube;
            r.sharedMaterial = mat;
            r.alignment = ParticleSystemRenderSpace.World;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        /// <summary>Nổ hạt. Tham số giống burst() bản web: màu, số hạt, tốc độ, cỡ, thời gian sống, độ bốc lên, trọng lực.</summary>
        public void Burst(Vector3 pos, uint color, int n = 10, float speed = 5f, float size = 0.18f, float life = 0.6f, float up = 2f, float gravity = 9f)
        {
            var ps = gravity >= 5f ? fall : gravity >= 0.5f ? lightG : gravity > -0.5f ? flat : rise;
            var c = Rnd.Hex(color);
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < n; i++)
            {
                var v = new Vector3(Rnd.Range(-1f, 1f), Rnd.Range(0f, 1f) * up, Rnd.Range(-1f, 1f));
                if (v.sqrMagnitude < 0.0001f) v = Vector3.up;
                ep.position = pos;
                ep.velocity = v.normalized * speed * Rnd.Range(0.4f, 1f);
                ep.startSize = size * Rnd.Range(0.6f, 1.3f);
                ep.startLifetime = life;
                ep.startColor = c;
                ep.rotation3D = new Vector3(Rnd.Range(0f, 360f), Rnd.Range(0f, 360f), Rnd.Range(0f, 360f));
                ps.Emit(ep, 1);
            }
        }

        LineRenderer MakeLR(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCapVertices = 2;
            lr.loop = loop;
            lr.useWorldSpace = !loop;
            if (loop)
            {
                const int N = 40;
                lr.positionCount = N;
                lr.alignment = LineAlignment.TransformZ;
                for (int i = 0; i < N; i++)
                {
                    float a = i * Mathf.PI * 2f / N;
                    lr.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f));
                }
            }
            else lr.positionCount = 2;
            return lr;
        }

        /// <summary>Tia sáng từ from tới to (laze, đoạn sét). Lõi trắng, viền màu.</summary>
        public void Beam(Vector3 from, Vector3 to, uint color, float width = 0.14f, float life = 0.28f)
        {
            var l = poolBeams.Count > 0 ? poolBeams.Pop() : new Line { outer = MakeLR("Tia", false), inner = MakeLR("Tia_Loi", false) };
            l.ring = false; l.life = l.max = life; l.width = width;
            var c = Rnd.Hex(color);
            l.outer.startColor = l.outer.endColor = c;
            l.inner.startColor = l.inner.endColor = Color.white;
            l.outer.SetPosition(0, from); l.outer.SetPosition(1, to);
            l.inner.SetPosition(0, from); l.inner.SetPosition(1, to);
            l.outer.gameObject.SetActive(true); l.inner.gameObject.SetActive(true);
            SetBeamWidth(l, 1.5f);
            active.Add(l);
        }

        static void SetBeamWidth(Line l, float k)
        {
            l.outer.widthMultiplier = l.width * 2f * k;
            l.inner.widthMultiplier = l.width * 0.8f * k;
        }

        /// <summary>Vòng sóng nở ra trên mặt đất.</summary>
        public void ShockRing(Vector3 pos, uint color, float maxR, float life = 0.5f)
        {
            var l = poolRings.Count > 0 ? poolRings.Pop() : new Line { outer = MakeLR("Vong_Song", true) };
            l.ring = true; l.life = l.max = life; l.maxR = maxR;
            var t = l.outer.transform;
            t.position = pos + Vector3.up * 0.08f;
            t.rotation = Quaternion.Euler(90f, 0f, 0f);
            t.localScale = Vector3.one * 0.5f;
            l.outer.startColor = l.outer.endColor = Rnd.Hex(color);
            l.outer.widthMultiplier = 0.35f;
            l.outer.gameObject.SetActive(true);
            active.Add(l);
        }

        /// <summary>Tia va chạm bắn theo hướng đánh + vòng xung kích nhỏ ngay điểm trúng đòn.</summary>
        public void ImpactFlash(Vector3 pos, Vector3 dir, uint color, float scale = 1f, bool isCrit = false)
        {
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
            var right = new Vector3(-dir.z, 0f, dir.x);
            int rays = isCrit ? 6 : 3;
            for (int i = 0; i < rays; i++)
            {
                float spread = (i - (rays - 1) * 0.5f) * (isCrit ? 0.55f : 0.45f) + Rnd.Range(-0.18f, 0.18f);
                var rayDir = (dir + right * spread + Vector3.up * Rnd.Range(-0.35f, 0.55f)).normalized;
                float len = (isCrit ? 1.75f : 1.05f) * scale * Rnd.Range(0.75f, 1.25f);
                Beam(pos - rayDir * 0.15f, pos + rayDir * len, isCrit ? 0xffd84au : color, (isCrit ? 0.12f : 0.075f) * scale, isCrit ? 0.20f : 0.14f);
            }
            // Luồng khí bị đánh bật ra phía sau nạn nhân (thay vòng tròn loang trông như vũng nước)
            var airEp = new ParticleSystem.EmitParams();
            int puffs = isCrit ? 12 : 7;
            for (int i = 0; i < puffs; i++)
            {
                var v = (dir * Rnd.Range(1.0f, 1.6f) + right * Rnd.Range(-0.45f, 0.45f) + Vector3.up * Rnd.Range(-0.15f, 0.35f)).normalized;
                airEp.position = pos + v * 0.15f;
                airEp.velocity = v * Rnd.Range(6f, isCrit ? 12f : 9f);
                airEp.startSize = (isCrit ? 0.42f : 0.30f) * scale * Rnd.Range(0.7f, 1.2f);
                airEp.startLifetime = Rnd.Range(0.16f, 0.26f);
                airEp.startColor = new Color(1f, 1f, 1f, 0.85f);
                airEp.rotation3D = Vector3.zero;
                fall.Emit(airEp, 1);
            }
            // Tia hạt bắn mạnh theo đúng chiều đòn đánh
            var c = Rnd.Hex(color);
            var ep = new ParticleSystem.EmitParams();
            int count = isCrit ? 14 : 7;
            for (int i = 0; i < count; i++)
            {
                var v = (dir * Rnd.Range(0.6f, 1.4f) + right * Rnd.Range(-0.7f, 0.7f) + Vector3.up * Rnd.Range(0.15f, 0.9f)).normalized;
                ep.position = pos;
                ep.velocity = v * Rnd.Range(5f, isCrit ? 13f : 9f);
                ep.startSize = (isCrit ? 0.22f : 0.14f) * scale * Rnd.Range(0.6f, 1.3f);
                ep.startLifetime = isCrit ? 0.48f : 0.32f;
                ep.startColor = isCrit && i % 2 == 0 ? Color.white : c;
                ep.rotation3D = new Vector3(Rnd.Range(0f, 360f), Rnd.Range(0f, 360f), Rnd.Range(0f, 360f));
                fall.Emit(ep, 1);
            }
        }

        /// <summary>Chùm 3 vệt chém ánh sáng hình trăng khuyết sắc nét kèm tia lửa quét theo đòn vung kiếm.</summary>
        public void SlashArc(Vector3 pos, float yawRad, float radius, uint color, bool reverse = false)
        {
            var baseCol = Rnd.Hex(color);
            var brightCol = Color.Lerp(baseCol, Color.white, 0.45f);
            float dirSign = reverse ? -1f : 1f;

            // 1) Vệt chính rộng bản + lõi trắng rực, chém chéo mạnh theo chiều vung kiếm
            SpawnSlashRibbon(pos, yawRad, radius * 1.02f, 1.38f, 0.56f * dirSign, 0.54f, 0.28f, baseCol, Color.white, reverse);
            // 2) Vệt sóng thứ hai ở vòng trong tạo cảm giác dư ảnh kiếm khí đa tầng
            SpawnSlashRibbon(pos + Vector3.up * (0.14f * dirSign), yawRad, radius * 0.72f, 1.18f, 0.34f * dirSign, 0.34f, 0.23f, brightCol, Color.white, reverse);
            // 3) Vệt tia mảnh cực sắc ở mép ngoài lưỡi kiếm
            SpawnSlashRibbon(pos - Vector3.up * (0.10f * dirSign), yawRad, radius * 1.18f, 1.50f, 0.70f * dirSign, 0.16f, 0.19f, Color.white, Color.white, reverse);

            // Tia lửa ánh sáng bắn dọc theo đường cong lưỡi kiếm
            var ep = new ParticleSystem.EmitParams();
            const int sparks = 12;
            for (int i = 0; i < sparks; i++)
            {
                float t = i / (float)(sparks - 1);
                float a = Mathf.Lerp(yawRad - 1.3f * dirSign, yawRad + 1.3f * dirSign, t);
                float yOff = Mathf.Lerp(-0.35f * dirSign, 0.42f * dirSign, t) + Mathf.Sin(t * Mathf.PI) * 0.22f;
                var rDir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                var tangent = new Vector3(Mathf.Cos(a) * dirSign, 0.18f, -Mathf.Sin(a) * dirSign);
                ep.position = pos + rDir * (radius * Rnd.Range(0.75f, 1.15f)) + Vector3.up * yOff;
                ep.velocity = (tangent * 5.5f + rDir * 3.5f) * Rnd.Range(0.6f, 1.25f);
                ep.startSize = Rnd.Range(0.11f, 0.22f);
                ep.startLifetime = Rnd.Range(0.20f, 0.36f);
                ep.startColor = i % 2 == 0 ? Color.white : brightCol;
                ep.rotation3D = new Vector3(Rnd.Range(0f, 360f), Rnd.Range(0f, 360f), Rnd.Range(0f, 360f));
                lightG.Emit(ep, 1);
            }
        }

        void SpawnSlashRibbon(Vector3 pos, float yawRad, float radius, float halfSpan, float slantY, float width, float life, Color outerCol, Color innerCol, bool reverse)
        {
            const int segs = 12;
            var l = poolSlashes.Count > 0 ? poolSlashes.Pop() : MakeSlashLine();
            l.ring = false; l.crack = false; l.slash = true;
            l.life = l.max = life; l.width = width;
            l.outer.positionCount = segs;
            l.inner.positionCount = segs;

            float start = yawRad + (reverse ? halfSpan : -halfSpan);
            float end = yawRad + (reverse ? -halfSpan : halfSpan);
            for (int i = 0; i < segs; i++)
            {
                float t = i / (float)(segs - 1);
                float a = Mathf.Lerp(start, end, t);
                float yOff = Mathf.Lerp(-slantY, slantY, t) + Mathf.Sin(t * Mathf.PI) * 0.20f;
                float r = radius * (0.90f + 0.16f * Mathf.Sin(t * Mathf.PI));
                var p = pos + new Vector3(Mathf.Sin(a) * r, yOff, Mathf.Cos(a) * r);
                l.outer.SetPosition(i, p);
                l.inner.SetPosition(i, p + Vector3.up * 0.02f);
            }

            l.outer.startColor = new Color(outerCol.r, outerCol.g, outerCol.b, 0.15f);
            l.outer.endColor = new Color(outerCol.r, outerCol.g, outerCol.b, 1f);
            l.inner.startColor = new Color(innerCol.r, innerCol.g, innerCol.b, 0.25f);
            l.inner.endColor = new Color(innerCol.r, innerCol.g, innerCol.b, 1f);
            l.outer.widthMultiplier = width;
            l.inner.widthMultiplier = width * 0.42f;
            l.outer.gameObject.SetActive(true);
            l.inner.gameObject.SetActive(true);
            active.Add(l);
        }

        Line MakeSlashLine()
        {
            var outer = MakeLR("Vet_Chem", false);
            var inner = MakeLR("Vet_Chem_Loi", false);
            outer.widthCurve = slashCurve;
            inner.widthCurve = slashCurve;
            outer.numCornerVertices = 3;
            inner.numCornerVertices = 3;
            return new Line { outer = outer, inner = inner };
        }

        /// <summary>Bụi trượt phía sau nhân vật khi bị đánh văng đi nhanh.</summary>
        public void DustTrail(Vector3 pos, Vector3 vel)
        {
            var ep = new ParticleSystem.EmitParams
            {
                position = pos + new Vector3(Rnd.Range(-0.25f, 0.25f), 0.25f, Rnd.Range(-0.25f, 0.25f)),
                velocity = -vel * 0.12f + Vector3.up * Rnd.Range(0.6f, 1.4f),
                startSize = Rnd.Range(0.22f, 0.38f),
                startLifetime = Rnd.Range(0.28f, 0.45f),
                startColor = new Color(0.95f, 0.92f, 0.84f, 0.85f),
                rotation3D = new Vector3(Rnd.Range(0f, 360f), Rnd.Range(0f, 360f), Rnd.Range(0f, 360f)),
            };
            lightG.Emit(ep, 1);
        }

        /// <summary>Miệng hố địa chấn + mạng vết nứt đá vỡ phân nhánh thuôn nhọn + mảnh đá hất tung quanh viền hố.</summary>
        public void GroundCracks(Vector3 center, float radius = 11.8f, float life = 3.2f, int branches = 10)
        {
            // 1) Decal miệng hố vỡ nứt & lõi dung nham nằm gọn trên quảng trường đá phẳng ở giữa sân
            SpawnCraterDecal(center, Mathf.Clamp(radius * 0.62f, 6.2f, 7.6f), life);

            // 2) Các mảnh đá low-poly bật nghiêng quanh viền miệng hố rồi từ từ chìm xuống đất
            SpawnCraterRockSlabs(center, life);

            // 3) Các nhánh nứt 3D bám địa hình thuôn nhọn (kèm nhánh phụ chẻ đôi tự nhiên)
            int primaryCount = Mathf.Clamp(branches, 7, 10);
            float baseOffset = Random.value * Mathf.PI * 2f;
            for (int b = 0; b < primaryCount; b++)
            {
                float startAng = baseOffset + b * (Mathf.PI * 2f / primaryCount) + Rnd.Range(-0.22f, 0.22f);
                float len = radius * Rnd.Range(0.58f, 0.96f);
                var pts = BuildJaggedCrackPoints(center, startAng, len, Mathf.Max(9, Mathf.CeilToInt(len / 0.4f)), out Vector3 midPt, out float midAng);
                SpawnTaperedCrackLine(pts, 0.28f, life, true);

                // 65% nhánh chính chẻ thêm 1 nhánh phụ mảnh hơn tạo mạng đá vỡ tự nhiên
                if (Rnd.Chance(0.70f))
                {
                    float forkAng = midAng + (Rnd.Chance(0.5f) ? 1f : -1f) * Rnd.Range(0.45f, 0.78f);
                    float forkLen = len * Rnd.Range(0.32f, 0.48f);
                    var subPts = BuildJaggedCrackPoints(midPt, forkAng, forkLen, Mathf.Max(5, Mathf.CeilToInt(forkLen / 0.4f)), out _, out _);
                    SpawnTaperedCrackLine(subPts, 0.16f, life * 0.88f, false);
                }
            }
        }

        Vector3[] BuildJaggedCrackPoints(Vector3 start, float startAng, float len, int segs, out Vector3 midPt, out float midAng)
        {
            var pts = new Vector3[segs];
            float ang = startAng;
            Vector3 cur = start;
            float step = len / Mathf.Max(1, segs - 1);
            midPt = start; midAng = startAng;
            int midIdx = segs / 2;

            for (int s = 0; s < segs; s++)
            {
                if (s > 0)
                {
                    ang += Rnd.Range(-0.34f, 0.34f) * Mathf.Sqrt(Mathf.Clamp01(step / 1.2f));   // bước nhỏ thì bẻ góc nhỏ, giữ dáng răng cưa
                    cur.x += Mathf.Cos(ang) * step;
                    cur.z += Mathf.Sin(ang) * step;
                }
                float gy = (Island.I != null ? Island.I.GroundAt(cur.x, cur.z) : null) ?? start.y;
                pts[s] = new Vector3(cur.x, gy, cur.z);
                if (s == midIdx) { midPt = pts[s]; midAng = ang; }
            }
            return pts;
        }

        void SpawnTaperedCrackLine(Vector3[] pts, float width, float life, bool hasGlow)
        {
            var l = poolCracks.Count > 0 ? poolCracks.Pop() : MakeCrackLine();
            l.ring = false; l.crack = true; l.slash = false; l.life = l.max = life; l.width = width;
            // nằm phẳng sát mặt đất (không quay theo camera), mỗi điểm bám đúng độ cao địa hình
            l.outer.alignment = LineAlignment.TransformZ;
            l.inner.alignment = LineAlignment.TransformZ;
            l.outer.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            l.inner.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            l.outer.positionCount = pts.Length;
            l.inner.positionCount = pts.Length;
            for (int i = 0; i < pts.Length; i++)
            {
                l.outer.SetPosition(i, pts[i] + Vector3.up * 0.035f);
                l.inner.SetPosition(i, pts[i] + Vector3.up * 0.045f);
            }
            // màu đất: viền nâu sẫm, lòng khe gần đen; không còn lõi vàng phát sáng
            l.outer.startColor = new Color(0.30f, 0.22f, 0.15f, 0.92f);
            l.outer.endColor = new Color(0.34f, 0.26f, 0.18f, 0.0f);
            l.inner.startColor = new Color(0.08f, 0.06f, 0.045f, 0.96f);
            l.inner.endColor = new Color(0.12f, 0.09f, 0.06f, 0.0f);
            l.outer.widthMultiplier = width;
            l.inner.widthMultiplier = width * 0.45f;
            l.outer.gameObject.SetActive(true);
            l.inner.gameObject.SetActive(true);
            active.Add(l);
        }

        Line MakeCrackLine()
        {
            var outer = MakeLR("Nut_Dat_Vien", false);
            var inner = MakeLR("Nut_Dat_Sang", false);
            outer.numCapVertices = 0;
            inner.numCapVertices = 0;
            outer.numCornerVertices = 2;
            inner.numCornerVertices = 2;
            outer.widthCurve = crackOuterCurve;
            inner.widthCurve = crackInnerCurve;
            return new Line { outer = outer, inner = inner };
        }

        void SpawnCraterDecal(Vector3 center, float size, float life)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Ho_Dam_Dat_Decal";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            float gy = (Island.I != null ? Island.I.GroundAt(center.x, center.z) : null) ?? center.y;
            go.transform.position = new Vector3(center.x, gy + 0.13f, center.z);
            go.transform.rotation = Quaternion.Euler(90f, Rnd.Range(0f, 360f), 0f);
            go.transform.localScale = new Vector3(size, size, 1f);

            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var m = new Material(GameAssets.I.shield);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", 1f);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetTexture("_BaseMap", UiArt.CraterDecalTexture(256));
            m.SetColor("_BaseColor", Color.white);
            r.sharedMaterial = m;

            craterProps.Add(new CraterProp { go = go, decalMat = m, basePos = go.transform.position, sinkDepth = 0f, life = life, max = life });
        }

        void SpawnCraterRockSlabs(Vector3 center, float life)
        {
            if (rockSlabMat == null)
            {
                rockSlabMat = new Material(GameAssets.I.bomb);
                rockSlabMat.SetColor("_BaseColor", new Color(0.42f, 0.38f, 0.34f, 1f));
                if (rockSlabMat.HasProperty("_Smoothness")) rockSlabMat.SetFloat("_Smoothness", 0.14f);
            }
            const int count = 9;
            float baseAng = Random.value * Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float a = baseAng + i * (Mathf.PI * 2f / count) + Rnd.Range(-0.22f, 0.22f);
                float dist = Rnd.Range(1.7f, 4.4f);
                float x = center.x + Mathf.Cos(a) * dist;
                float z = center.z + Mathf.Sin(a) * dist;
                float gy = (Island.I != null ? Island.I.GroundAt(x, z) : null) ?? center.y;

                var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.name = "Manh_Da_Vo";
                Destroy(slab.GetComponent<Collider>());
                slab.transform.SetParent(transform, false);
                var r = slab.GetComponent<Renderer>();
                r.sharedMaterial = rockSlabMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

                float sx = Rnd.Range(0.75f, 1.35f);
                float sy = Rnd.Range(0.42f, 0.72f);
                float sz = Rnd.Range(0.60f, 1.05f);
                slab.transform.localScale = new Vector3(sx, sy, sz);
                // Nghiêng vểnh ra ngoài tạo cảm giác nền đá bị hất tung lên bởi lực dậm đất
                float yawDeg = -a * Mathf.Rad2Deg + 90f;
                slab.transform.rotation = Quaternion.Euler(Rnd.Range(26f, 48f), yawDeg, Rnd.Range(-14f, 14f));
                var bp = new Vector3(x, gy + sy * 0.36f, z);
                slab.transform.position = bp - Vector3.up * 0.45f;

                craterProps.Add(new CraterProp
                {
                    go = slab,
                    decalMat = null,
                    basePos = bp,
                    sinkDepth = sy * 1.4f + 0.35f,
                    life = life * Rnd.Range(0.85f, 1.0f),
                    max = life,
                });
            }
        }

        /// <summary>Vòng hào quang năng lượng vàng dâng quanh người và các tia sức mạnh bắn tỏa ra khi dậm đất.</summary>
        public void PowerSlamBurst(Vector3 pos, float height)
        {
            // 3 vòng hào quang dâng quanh người
            ShockRing(pos + Vector3.up * 0.10f, 0xffd84au, 3.6f, 0.55f);
            ShockRing(pos + Vector3.up * (height * 0.45f), 0xfff3b0u, 2.8f, 0.48f);
            ShockRing(pos + Vector3.up * (height * 0.85f), 0xffb020u, 2.2f, 0.42f);

            // Mảnh đá/đất và tia năng lượng vàng bắn văng từ tâm dậm đất
            Burst(pos + Vector3.up * 0.35f, 0xffd84au, 18, 9.5f, 0.24f, 0.65f, 3.2f, 6f);
            Burst(pos + Vector3.up * 0.25f, 0xb89c74u, 16, 8.0f, 0.28f, 0.78f, 2.4f, 10f);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var l = active[i];
                l.life -= dt;
                if (l.life <= 0f)
                {
                    l.outer.gameObject.SetActive(false);
                    if (l.inner != null) l.inner.gameObject.SetActive(false);
                    if (l.crack) poolCracks.Push(l);
                    else if (l.slash) poolSlashes.Push(l);
                    else (l.ring ? poolRings : poolBeams).Push(l);
                    active.RemoveAt(i);
                    continue;
                }
                float k = l.life / l.max;
                if (l.ring)
                {
                    float grow = 1f - k;
                    l.outer.transform.localScale = Vector3.one * (0.5f + grow * l.maxR);
                    l.outer.widthMultiplier = 0.06f + 0.34f * k;
                }
                else if (l.crack)
                {
                    float fade = Mathf.Clamp01(k * 2.2f);
                    l.outer.widthMultiplier = l.width * fade;
                    float glow = Mathf.Clamp01(k * 1.6f);
                    l.inner.widthMultiplier = l.width * 0.42f * glow;
                }
                else if (l.slash)
                {
                    float fade = Mathf.Clamp01(k * 1.4f);
                    l.outer.widthMultiplier = l.width * (0.45f + 0.75f * fade);
                    l.inner.widthMultiplier = l.width * 0.42f * fade;
                }
                else SetBeamWidth(l, 0.5f + k);
            }

            // Cập nhật decal miệng hố & mảnh đá vỡ bật lên rồi chìm xuống mượt
            for (int i = craterProps.Count - 1; i >= 0; i--)
            {
                var cp = craterProps[i];
                cp.life -= dt;
                if (cp.life <= 0f || cp.go == null)
                {
                    if (cp.decalMat != null) Destroy(cp.decalMat);
                    if (cp.go != null) Destroy(cp.go);
                    craterProps.RemoveAt(i);
                    continue;
                }
                float age = cp.max - cp.life;
                float k = cp.life / cp.max;
                if (cp.decalMat != null)
                {
                    float alpha = Mathf.Min(Mathf.Clamp01(age / 0.10f), Mathf.Clamp01(k * 2.4f));
                    cp.decalMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, alpha));
                }
                else
                {
                    float popUp = Mathf.Clamp01(age / 0.12f);
                    float sink = k < 0.28f ? 1f - (k / 0.28f) : 0f;
                    float yOff = Mathf.Lerp(-0.45f, 0f, popUp) - cp.sinkDepth * sink;
                    cp.go.transform.position = cp.basePos + Vector3.up * yOff;
                }
            }
        }
    }
}
