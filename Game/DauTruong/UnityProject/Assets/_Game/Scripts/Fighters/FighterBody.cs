using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering;

namespace DauTruong
{
    /// <summary>
    /// Thân nhìn thấy được của một võ sĩ: model glTF (nhập bằng glTFast, hoạt ảnh kiểu Legacy) đã co về đúng chiều cao,
    /// ẩn vũ khí có sẵn, tô màu, tìm xương tay. Chơi hoạt ảnh theo khóa (idle, run, punch...) như glbPlay() bản web.
    /// </summary>
    public sealed class FighterBody
    {
        public readonly GameObject Go;
        public readonly BodyDef Def;
        public readonly Animation Anim;
        public Transform HandR, HandL, Muzzle;
        public float Height => Def.Height;

        public string CurKey;
        string oneShotClip;
        float oneShotEnd;
        readonly Dictionary<string, List<string>> acts = new Dictionary<string, List<string>>();
        readonly List<(Material mat, Color baseCol, Color emitCol, bool hadEmit)> flashMats = new List<(Material, Color, Color, bool)>();
        bool flashReady;
        float lastFlash = -1f;

        static readonly Regex LeftHand = new Regex(@"^(handslot\.?l|Wrist\.?L|PalmI\.?L|LowerArm\.?L)$", RegexOptions.IgnoreCase);
        static readonly Regex RightHandFallback = new Regex(@"^(PalmI\.?R|Hand\.?R|Wrist\.?R|LowerArm\.?R|UpperArm\.?R)$", RegexOptions.IgnoreCase);
        static readonly Regex FallbackMuzzle = new Regex(@"^(Head|Torso|UpperBody|Body|Chest)$", RegexOptions.IgnoreCase);

        public bool OneShotActive => oneShotClip != null;
        public bool Has(string key) => acts.ContainsKey(key);

        public FighterBody(GameObject prefab, BodyDef def, Transform parent, Color ranger, Material overrideMat = null)
        {
            Def = def;
            Go = new GameObject("Body_" + def.Kind);
            Go.transform.SetParent(parent, false);
            Go.transform.localPosition = Vector3.zero;
            Go.transform.localRotation = Quaternion.identity;

            var model = UnityEngine.Object.Instantiate(prefab);
            model.name = prefab.name;
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            // Đo chiều cao chuẩn: FBX Mechs (Blender) có localScale=100 trên xương nên dùng smr.localBounds.size.y (đúng đơn vị mét ~5.1–7.0m).
            float h;
            float footOffsetY = 0f;
            if (def.Kind == "robot")
            {
                var smr = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
                h = smr != null && smr.localBounds.size.y > 0.1f ? smr.localBounds.size.y : 6f;
            }
            else
            {
                var bounds = MeasureBounds(model);
                h = bounds.size.y > 0.01f ? bounds.size.y : 1f;
                footOffsetY = Mathf.Abs(bounds.min.y) > 0.02f ? -bounds.min.y * (def.Height / h) : 0f;
            }
            float k = def.Height / h;
            model.transform.localScale *= k;
            model.transform.SetParent(Go.transform, false);
            model.transform.localPosition = new Vector3(0f, footOffsetY, 0f);
            if (def.Kind == "robot")
                Debug.Log($"[Body] Robot {prefab.name}: localBoundsH={h:0.00} → scale={k:0.000}");

            foreach (var r in Go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                if (def.Hide != null && (def.Hide.IsMatch(r.name) || (r.transform.parent != null && def.Hide.IsMatch(r.transform.parent.name))))
                    r.enabled = false;   // vũ khí, khiên có sẵn: ẩn để đấm tay không
                if (overrideMat != null)
                {
                    var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                    for (int i = 0; i < mats.Length; i++) mats[i] = new Material(overrideMat);
                    r.materials = mats;
                }
                if (def.Tint != null) TintRenderer(r, def.Tint, ranger);
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }

            foreach (var t in Go.GetComponentsInChildren<Transform>(true))
            {
                if (def.Hand != null && t.name == def.Hand) HandR = t;
                if (HandL == null && LeftHand.IsMatch(t.name)) HandL = t;
                if (def.Muzzle != null && t.name == def.Muzzle) Muzzle = t;
            }
            if (HandR == null && def.Hand != null)
            {
                foreach (var t in Go.GetComponentsInChildren<Transform>(true))
                    if (RightHandFallback.IsMatch(t.name)) { HandR = t; break; }
            }
            if (Muzzle == null && def.Muzzle != null)
            {
                foreach (var t in Go.GetComponentsInChildren<Transform>(true))
                    if (FallbackMuzzle.IsMatch(t.name)) { Muzzle = t; break; }
            }

            Anim = Go.GetComponentInChildren<Animation>(true);
            if (Anim != null)
            {
                Anim.cullingType = AnimationCullingType.AlwaysAnimate;
                Anim.playAutomatically = false;
                var names = new List<string>();
                foreach (AnimationState st in Anim) names.Add(st.name);
                foreach (var kv in def.Clips)
                {
                    var list = new List<string>();
                    foreach (var want in kv.Value)
                    {
                        string found = FindClip(names, want);
                        if (found != null) list.Add(found);
                    }
                    if (list.Count > 0) acts[kv.Key] = list;
                }
                if (acts.Count == 0) Debug.LogWarning($"[Body] {prefab.name}: không khớp clip nào. Có: {string.Join(", ", names)}");
            }
            Play("idle");
        }

        static string FindClip(List<string> names, string want)
        {
            foreach (var n in names) if (n == want) return n;
            foreach (var n in names) if (string.Equals(n, want, StringComparison.OrdinalIgnoreCase)) return n;
            // glTFast có thể đổi ký tự lạ trong tên (vd. "RobotArmature|Idle"): so phần đuôi sau dấu | hoặc _.
            string tail = want.Contains("|") ? want.Substring(want.LastIndexOf('|') + 1) : want;
            foreach (var n in names) if (n.EndsWith("|" + tail) || n.EndsWith("_" + tail) || n.EndsWith(tail, StringComparison.OrdinalIgnoreCase)) return n;
            return null;
        }

        public static Bounds MeasureBounds(GameObject go)
        {
            bool has = false;
            var b = new Bounds(go.transform.position, Vector3.zero);
            Mesh baked = null;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                Bounds rb;
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                {
                    if (baked == null) baked = new Mesh();
                    smr.BakeMesh(baked, true);
                    baked.RecalculateBounds();
                    rb = TransformBounds(baked.bounds, Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one));
                }
                else
                {
                    rb = r.bounds;
                }
                if (!has) { b = rb; has = true; }
                else b.Encapsulate(rb);
            }
            if (baked != null) UnityEngine.Object.Destroy(baked);
            return b;
        }

        static Bounds TransformBounds(Bounds local, Matrix4x4 m)
        {
            Vector3 c = local.center, e = local.extents;
            var wb = new Bounds(m.MultiplyPoint3x4(c + new Vector3(-e.x, -e.y, -e.z)), Vector3.zero);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        wb.Encapsulate(m.MultiplyPoint3x4(c + new Vector3(sx * e.x, sy * e.y, sz * e.z)));
            return wb;
        }

        static void TintRenderer(Renderer r, Dictionary<string, string> tint, Color ranger)
        {
            var mats = r.materials;   // bản sao riêng cho người này
            foreach (var m in mats)
            {
                string key = m.name.Replace(" (Instance)", "").Trim();
                if (!tint.TryGetValue(key, out var t)) continue;
                Color c;
                if (t == "ranger") c = ranger;
                else if (t == "rangerDark") c = ranger * 0.62f;
                else if (!ColorUtility.TryParseHtmlString(t, out c)) continue;
                c.a = 1f;
                SetColor(m, c);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", key == "SciFi_Light_Accent" ? 0.85f : 0.58f);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", key == "SciFi_Light_Accent" ? 0.5f : 0.25f);
                if (key == "SciFi_Light_Accent" && m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", c * 0.75f);
                }
            }
            r.materials = mats;
        }

        public static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", c);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        /// <summary>Chớp trắng sáng trên thân nhân vật khi trúng đòn mạnh (tạo cảm giác đánh có lực).</summary>
        public void SetHitFlash(float amount)
        {
            amount = Mathf.Clamp01(amount);
            if (Mathf.Approximately(amount, lastFlash)) return;
            if (!flashReady)
            {
                if (amount <= 0.001f) return;
                flashReady = true;
                foreach (var r in Go.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.enabled) continue;
                    var mats = r.materials;
                    foreach (var m in mats)
                    {
                        if (m == null) continue;
                        Color bc = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor")
                                 : m.HasProperty("baseColorFactor") ? m.GetColor("baseColorFactor")
                                 : m.HasProperty("_Color") ? m.color : Color.white;
                        bool hadE = m.IsKeywordEnabled("_EMISSION");
                        Color ec = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
                        flashMats.Add((m, bc, ec, hadE));
                    }
                    r.materials = mats;
                }
            }
            lastFlash = amount;
            Color flashWhite = new Color(1.35f, 1.32f, 1.20f, 1f);
            Color emitFlash = new Color(0.95f, 0.90f, 0.72f, 1f);
            foreach (var entry in flashMats)
            {
                if (entry.mat == null) continue;
                SetColor(entry.mat, Color.Lerp(entry.baseCol, flashWhite, amount * 0.72f));
                if (entry.mat.HasProperty("_EmissionColor"))
                {
                    if (amount > 0.01f)
                    {
                        entry.mat.EnableKeyword("_EMISSION");
                        entry.mat.SetColor("_EmissionColor", Color.Lerp(entry.emitCol, emitFlash, amount));
                    }
                    else
                    {
                        entry.mat.SetColor("_EmissionColor", entry.emitCol);
                        if (!entry.hadEmit) entry.mat.DisableKeyword("_EMISSION");
                    }
                }
            }
        }

        public void ResetAnim() { oneShotClip = null; CurKey = null; }

        /// <summary>Chơi hoạt ảnh theo khóa. once = chạy 1 lần rồi tự trả về động tác nền.</summary>
        public bool Play(string key, bool once = false)
        {
            if (Anim == null || !acts.TryGetValue(key, out var list)) return false;
            if (!once && CurKey == key) return true;
            string clip = Rnd.Pick(list);
            var st = Anim[clip];
            bool isOne = BodyDefs.OneShot.TryGetValue(key, out float dur);
            st.wrapMode = isOne ? WrapMode.ClampForever : WrapMode.Loop;
            st.speed = isOne && dur > 0f && st.length > 0f ? st.length / dur : 1f;
            st.time = 0f;
            Anim.CrossFade(clip, 0.12f);
            CurKey = key;
            if (once)
            {
                oneShotClip = clip;
                oneShotEnd = Time.time + st.length / Mathf.Max(0.01f, st.speed);
            }
            else oneShotClip = null;
            return true;
        }

        public void Tick()
        {
            if (oneShotClip != null && CurKey != "death" && Time.time >= oneShotEnd) { oneShotClip = null; CurKey = null; }
        }
    }
}
