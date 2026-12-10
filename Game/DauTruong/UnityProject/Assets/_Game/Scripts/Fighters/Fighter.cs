using System.Collections.Generic;
using UnityEngine;

namespace DauTruong
{
    /// <summary>
    /// Một võ sĩ trên đảo. Chuyển gần như từng dòng từ class Fighter của game.js.
    /// Trạng thái: out (không trên đảo) → drop (đang rơi xuống) → fight → falling (rơi khỏi đảo) | ko (hết máu, bay đi).
    /// Chuyển động tự viết (không dùng Rigidbody) để giữ đúng cảm giác văng của bản web.
    /// </summary>
    public sealed class Fighter
    {
        public readonly string Id;
        public string Name;
        public readonly bool IsBot;
        public readonly int JoinOrder;
        public int Wins, Deaths;

        public readonly Transform Root;
        readonly Dictionary<string, FighterBody> bodies = new Dictionary<string, FighterBody>();
        public string BodyKey = "base";
        public FighterBody Body;

        public Vector3 Vel;
        public readonly Dictionary<string, float> Buffs = new Dictionary<string, float>();
        public readonly Dictionary<string, float> BuffMax = new Dictionary<string, float>();
        /// <summary>Các lượt cùng loại đang xếp hàng (số giây từng lượt). Hết lượt đang chạy thì lượt kế tiếp bắt đầu như mới.</summary>
        public readonly Dictionary<string, List<float>> BuffQueue = new Dictionary<string, List<float>>();
        readonly HashSet<string> activeBuffs = new HashSet<string>();
        GameObject swordGo, shieldGo, iceGo, slamAuraGo, fireOrbitGo, iceOrbitGo, groundAuraGo;
        Material groundAuraMat, saberBladeMat, saberHaloMat;
        TrailRenderer swordTrail;
        Transform[] fireOrbs, iceOrbs;
        static Material fireCoreMat, fireHaloMat, iceCoreMat, iceHaloMat;

        public string State = "out";
        public float Hp, MaxHp;
        float targetScale = 1f;
        // Phóng to riêng phần nhìn khi có hiệu ứng chiến đấu (x1,3) để dễ thấy trên live; tầm đánh, mép đảo vẫn tính theo cỡ gốc.
        const float CombatBoost = 1.3f;
        float baseScale = 1f, boost = 1f;
        public float GScale => baseScale;
        public float Yaw;
        float tiltX, tiltZ;

        public Fighter Target;
        float retarget, attackCd, atkT = -1f, laserCd, koT, spinTick, hopCd, strafe, burnTick, dustTick;
        public float HitT, HitFreeze, MoveAmt;
        Vector3 hitRecoilDir;
        bool atkHit, punchSide;
        // Hiệu ứng nhảy lên → lao xuống → khụy gối đấm đất (Dậm đất / shockwave)
        float slamT = -1f;
        bool slamHitDone;
        float slamStartY;
        public bool IsFrozen => activeBuffs.Contains("frozen") || B("frozen") > 0f;
        public bool IsSlamming => slamT >= 0f;
        public Fighter LastHitBy;
        public float LastHitAt;
        public float BurnT;
        float flameTick;

        // ---------- Ngọn lửa bao quanh người đang bốc cháy ----------
        // Các lưỡi lửa low-poly (vàng ở gốc → cam → đỏ ở chóp) đứng vòng quanh người, lay động liên tục.
        const int FlameTongues = 9;
        GameObject burnAura;
        Transform[] burnFlames;
        float[] burnPhase, burnTall;
        float burnShow;
        static Mesh flameMesh;

        static Mesh FlameMesh()
        {
            if (flameMesh != null) return flameMesh;
            // khối lửa 5 cạnh: đáy nhọn, phình ở 1/3, thắt lại rồi chóp xoắn lệch lên trên
            const int N = 5;
            float[] ys = { 0f, 0.28f, 0.62f, 1f };
            float[] rs = { 0.10f, 0.5f, 0.3f, 0f };
            float[] tw = { 0f, 0f, 0.5f, 0f };
            var cols = new[] { new Color(1f, 0.93f, 0.45f), new Color(1f, 0.78f, 0.2f), new Color(1f, 0.45f, 0.08f), new Color(0.92f, 0.2f, 0.06f) };
            var verts = new System.Collections.Generic.List<Vector3>();
            var vc = new System.Collections.Generic.List<Color>();
            var tris = new System.Collections.Generic.List<int>();
            Vector3 P(int ring, int i)
            {
                if (ring == 3) return new Vector3(0.12f, 1f, 0.05f);
                float a = (i + tw[ring]) * Mathf.PI * 2f / N;
                return new Vector3(Mathf.Cos(a) * rs[ring], ys[ring], Mathf.Sin(a) * rs[ring]);
            }
            void Tri(Vector3 a, Color ca, Vector3 b, Color cb, Vector3 c, Color cc)
            {
                int k = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                vc.Add(ca); vc.Add(cb); vc.Add(cc);
                tris.Add(k); tris.Add(k + 1); tris.Add(k + 2);
            }
            for (int r = 0; r < 3; r++)
                for (int i = 0; i < N; i++)
                {
                    int j = (i + 1) % N;
                    var a = P(r, i); var b = P(r, j); var c = P(r + 1, i); var d = P(r + 1, j);
                    Tri(a, cols[r], c, cols[r + 1], b, cols[r]);
                    if (r < 2) Tri(b, cols[r], c, cols[r + 1], d, cols[r + 1]);
                }
            // nắp đáy
            for (int i = 0; i < N; i++) Tri(Vector3.zero, cols[0], P(0, i), cols[0], P(0, (i + 1) % N), cols[0]);
            flameMesh = new Mesh { name = "Luoi_Lua" };
            flameMesh.SetVertices(verts); flameMesh.SetColors(vc); flameMesh.SetTriangles(tris, 0);
            flameMesh.RecalculateNormals(); flameMesh.RecalculateBounds();
            return flameMesh;
        }

        void UpdateBurnAura(float dt)
        {
            bool on = BurnT > 0f && Alive && Root != null;
            burnShow = Mathf.MoveTowards(burnShow, on ? 1f : 0f, dt * (on ? 6f : 3f));
            if (burnShow <= 0f) { if (burnAura != null && burnAura.activeSelf) burnAura.SetActive(false); return; }
            if (burnAura == null)
            {
                burnAura = new GameObject("Lua_Chay_Quanh_Nguoi");
                burnAura.transform.SetParent(Root, false);   // người bị xóa thì lửa mất theo
                burnFlames = new Transform[FlameTongues];
                burnPhase = new float[FlameTongues];
                burnTall = new float[FlameTongues];
                for (int i = 0; i < FlameTongues; i++)
                {
                    var t = new GameObject("Luoi_Lua_" + i);
                    t.transform.SetParent(burnAura.transform, false);
                    t.AddComponent<MeshFilter>().sharedMesh = FlameMesh();
                    var mr = t.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = GameAssets.I.fx;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    burnFlames[i] = t.transform;
                    burnPhase[i] = Random.value * 10f;
                    burnTall[i] = i % 3 == 0 ? Random.Range(0.95f, 1.15f) : Random.Range(0.55f, 0.8f);
                }
            }
            if (!burnAura.activeSelf) burnAura.SetActive(true);
            // bám theo người nhưng không nghiêng/xoay theo thân để lửa luôn bốc thẳng lên
            float h = Height, rad = h * 0.17f, tt = Time.time;
            burnAura.transform.position = Root.position;
            burnAura.transform.rotation = Quaternion.Euler(0f, tt * 40f, 0f);
            burnAura.transform.localScale = Vector3.one / Mathf.Max(0.01f, Scale);   // h đã tính theo Scale
            for (int i = 0; i < FlameTongues; i++)
            {
                float ph = burnPhase[i] + tt * 11f;
                float a = i * Mathf.PI * 2f / FlameTongues;
                float flick = 1f + 0.22f * Mathf.Sin(ph) + 0.1f * Mathf.Sin(ph * 2.3f + 1f);
                float tall = h * burnTall[i] * flick * burnShow;
                float wide = h * 0.40f * (0.85f + 0.15f * Mathf.Sin(ph * 1.7f)) * burnShow;
                var f = burnFlames[i];
                f.localPosition = new Vector3(Mathf.Cos(a) * rad, h * 0.02f, Mathf.Sin(a) * rad);
                // nghiêng nhẹ ra ngoài + lắc qua lại như lửa bị gió thổi
                f.localRotation = Quaternion.Euler(Mathf.Sin(ph * 0.8f) * 8f, -a * Mathf.Rad2Deg, -12f + Mathf.Sin(ph * 1.3f) * 7f);
                f.localScale = new Vector3(wide, tall, wide);
            }
        }
        // ---------- Hào quang "vận khí" bao quanh người đang có hiệu ứng chiến đấu ----------
        // Vỏ trứng mờ ôm quanh người, vệt sáng chạy ngược lên trên như khí bốc; chỉ vẽ nửa vỏ phía sau (cull mặt trước)
        // nên không phủ màu lên chính nhân vật. Màu theo hiệu ứng nổi bật nhất.
        GameObject kiAura;
        Material kiMat;
        float kiShow, kiSpark;
        string kiKey;
        static Mesh kiMesh;

        static Mesh KiMesh()
        {
            if (kiMesh != null) return kiMesh;
            const int Seg = 24;
            float[] ys = { 0f, 0.10f, 0.32f, 0.58f, 0.84f, 1f };
            float[] rs = { 0.40f, 0.58f, 0.70f, 0.66f, 0.48f, 0.16f };
            float[] al = { 0.35f, 0.85f, 1f, 0.95f, 0.6f, 0f };
            var verts = new System.Collections.Generic.List<Vector3>();
            var cols = new System.Collections.Generic.List<Color>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();
            for (int r = 0; r < ys.Length; r++)
                for (int i = 0; i <= Seg; i++)
                {
                    float a = i * Mathf.PI * 2f / Seg;
                    verts.Add(new Vector3(Mathf.Cos(a) * rs[r], ys[r], Mathf.Sin(a) * rs[r]));
                    cols.Add(new Color(1f, 1f, 1f, al[r]));
                    uvs.Add(new Vector2(i / (float)Seg * 3f, ys[r]));
                }
            int row = Seg + 1;
            for (int r = 0; r < ys.Length - 1; r++)
                for (int i = 0; i < Seg; i++)
                {
                    int a = r * row + i, b = a + 1, c = a + row, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            kiMesh = new Mesh { name = "Vo_Hao_Quang" };
            kiMesh.SetVertices(verts); kiMesh.SetColors(cols); kiMesh.SetUVs(0, uvs); kiMesh.SetTriangles(tris, 0);
            kiMesh.RecalculateNormals(); kiMesh.RecalculateBounds();
            return kiMesh;
        }

        void UpdateKiAura(float dt)
        {
            string key = Alive && BodyKey != "robot" ? PrimaryBuffKey : null;
            bool on = key != null && key != "sword" && !IsFrozen;   // chỉ cầm kiếm: không có aura (kiếm laze đã đủ nổi)
            if (on) kiKey = key;
            kiShow = Mathf.MoveTowards(kiShow, on ? 1f : 0f, dt * (on ? 5f : 3f));
            if (kiShow <= 0f) { if (kiAura != null && kiAura.activeSelf) kiAura.SetActive(false); return; }
            if (kiAura == null)
            {
                kiAura = new GameObject("Hao_Quang_Van_Khi");
                kiAura.transform.SetParent(Root, false);
                kiAura.AddComponent<MeshFilter>().sharedMesh = KiMesh();
                var mr = kiAura.AddComponent<MeshRenderer>();
                kiMat = new Material(GameAssets.I.smoke);
                kiMat.SetTexture("_BaseMap", UiArt.KiWispTexture());
                kiMat.SetFloat("_Cull", 1f);
                kiMat.SetFloat("_SoftParticlesEnabled", 0f); kiMat.DisableKeyword("_SOFTPARTICLES_ON");
                kiMat.SetFloat("_CameraFadingEnabled", 0f); kiMat.DisableKeyword("_FADING_ON");   // chỉ vẽ mặt sau: hào quang hiện quanh viền người, không đè lên người
                mr.sharedMaterial = kiMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            if (!kiAura.activeSelf) kiAura.SetActive(true);
            float tt = Time.time, h = Body.Height;
            float flick = 1f + 0.05f * Mathf.Sin(tt * 13f) + 0.03f * Mathf.Sin(tt * 29f + 1f);
            kiAura.transform.localPosition = Vector3.zero;
            kiAura.transform.localRotation = Quaternion.Euler(0f, tt * 50f, 0f);
            kiAura.transform.localScale = new Vector3(h * 1.05f * (0.85f + 0.15f * kiShow), h * 1.45f * flick * kiShow, h * 1.05f * (0.85f + 0.15f * kiShow));
            kiMat.SetTextureOffset("_BaseMap", new Vector2(tt * 0.05f, -tt * 1.35f));
            var c = Color.Lerp(Rnd.Hex(BuffColorHex(kiKey)), Color.white, 0.12f);
            c.a = 0.8f * kiShow;
            kiMat.SetColor("_BaseColor", c);
            // đốm khí li ti bay lên quanh người
            if (on && (kiSpark -= dt) <= 0f)
            {
                kiSpark = 0.07f;
                float a = Random.value * Mathf.PI * 2f, r = h * 0.42f * Scale;
                var sp = Root.position + new Vector3(Mathf.Cos(a) * r, Height * Random.Range(0.05f, 0.7f), Mathf.Sin(a) * r);
                F.Burst(sp, BuffColorHex(kiKey), 1, 0.5f, 0.07f * Scale, 0.55f, 3.2f, -5f);
            }
        }

        public Fighter BurnBy;
        public float IceImmuneT;   // còn bao lâu nữa mới bị nắm đấm băng đóng băng lại được
        public bool FistFrozen;    // đang bị băng do nắm đấm băng (không phải Đóng băng cả đảo)
        public float CastPoiseT; // thời gian giảm 1/2 lực văng khi vừa tung chiêu chiến đấu toàn sàn (sét, bom, đất, băng)
        public float GroundY;
        Vector3? hopDir;

        static ArenaGame G => ArenaGame.I;
        static Island Isl => Island.I;
        static Fx F => Fx.I;

        public Fighter(string id, string name, bool isBot, int joinOrder)
        {
            Id = id; Name = name; IsBot = isBot; JoinOrder = joinOrder;
            Root = new GameObject("Vo_Si").transform;
            Root.SetParent(G.transform, false);
            foreach (var k in Cfg.BuffKeys) { Buffs[k] = 0f; BuffMax[k] = 0f; BuffQueue[k] = new List<float>(); }
            Body = MakeBody("base");
            bodies["base"] = Body;
            Root.gameObject.SetActive(false);
        }

        public bool Alive => State == "drop" || State == "fight";
        public float Scale => Root.localScale.x;
        public float Height => Body.Height * Scale;
        public Vector3 Pos => Root.position;

        public bool HasBuff => PrimaryBuffKey != null;

        static readonly string[] BuffPriority = { "robot", "invincible", "fire", "ice", "sword", "giant", "spin" };

        /// <summary>Khóa hiệu ứng nổi bật nhất đang bật trên nhân vật (dùng để tô màu khung tên, vòng chân và thanh thời gian).</summary>
        public string PrimaryBuffKey
        {
            get
            {
                foreach (var k in BuffPriority)
                    if (Buffs.TryGetValue(k, out float v) && v > 0f) return k;
                if (G != null && G.IsActiveFreezeCaster(this)) return "freeze_caster";
                return null;
            }
        }

        public float PrimaryBuffFraction
        {
            get
            {
                string k = PrimaryBuffKey;
                if (k == null) return 0f;
                if (k == "freeze_caster") return G != null ? G.FreezeRemainFraction : 0f;
                float max = BuffMax.TryGetValue(k, out float m) && m > 0.01f ? m : (Cfg.Durations.TryGetValue(k, out float d) ? d : 1f);
                return Mathf.Clamp01(Buffs[k] / max);
            }
        }

        public static uint BuffColorHex(string key)
        {
            switch (key)
            {
                case "robot": return 0x2ef2ffu;
                case "invincible": return 0xffd84au;
                case "fire": return 0xff6a1au;
                case "ice": return 0x9fe8ffu;
                case "sword": return 0x6ce5ffu;
                case "giant": return 0xffe28au;
                case "spin": return 0xb8f2ffu;
                case "frozen":
                case "freeze_caster": return 0x7be8ffu;
                default: return 0xffffffu;
            }
        }

        float B(string k) => Buffs[k];

        int robotIdx = -1;

        /// <summary>Mẫu robot (0..3) võ sĩ này sẽ biến thành; chọn ngẫu nhiên một lần rồi giữ cố định (robot rơi từ trời xuống phải giống robot lúc biến hình).</summary>
        public int RobotIndex
        {
            get
            {
                var a = GameAssets.I;
                if (robotIdx < 0 && a.robots.Length > 0) robotIdx = Random.Range(0, a.robots.Length);
                return robotIdx;
            }
        }

        FighterBody MakeBody(string kind)
        {
            var a = GameAssets.I;
            var list = kind == "robot" ? a.robots : a.fighters;
            int idx = kind == "robot" ? RobotIndex : Random.Range(0, list.Length);
            Material mat = kind == "robot" && a.robotMats != null && idx < a.robotMats.Length ? a.robotMats[idx] : null;
            return new FighterBody(list[idx], BodyDefs.For(kind), Root, Color.white, mat);
        }

        public void Spawn()
        {
            foreach (var k in Cfg.BuffKeys) SetBuff(k, 0f);
            EndSlamVisuals();
            slamT = -1f; slamHitDone = false;
            MaxHp = Cfg.BaseHp; Hp = MaxHp;
            var p = Isl.RandomSafePoint(0.7f, 2.5f, 20);
            Root.gameObject.SetActive(true);
            Root.position = new Vector3(p.x, Rnd.Range(10f, 15f), p.y);
            Yaw = Rnd.Range(0f, Mathf.PI * 2f); tiltX = tiltZ = 0f;
            ApplyRotation();
            Root.localScale = Vector3.one; targetScale = 1f; baseScale = 1f; boost = 1f;
            Vel = Vector3.zero;
            State = "drop"; Target = null; retarget = 0f;
            attackCd = Rnd.Range(0.3f, 1f); atkT = -1f; HitT = 0f; HitFreeze = 0f; MoveAmt = 0f;
            LastHitBy = null; LastHitAt = 0f; laserCd = 1f; koT = 0f; spinTick = 0f;
            BurnT = 0f; BurnBy = null; burnTick = 0f; IceImmuneT = 0f; FistFrozen = false; CastPoiseT = 0f; hopCd = 1f; dustTick = 0f;
            strafe = Rnd.Range(-1f, 1f);
            GroundY = 0f;
            Body.SetHitFlash(0f);
            Body.Go.transform.localPosition = Vector3.zero;
            Body.Go.transform.localRotation = Quaternion.identity;
            Body.ResetAnim();
            Hud.I.Attach(this);
        }

        public void Despawn()
        {
            State = "out";
            Root.gameObject.SetActive(false);
            Hud.I.Detach(this);
        }

        void ApplyRotation() => Root.rotation = Quaternion.Euler(tiltX * Mathf.Rad2Deg, Yaw * Mathf.Rad2Deg, tiltZ * Mathf.Rad2Deg);

        // ---- chỉ số theo hiệu ứng
        public float Speed
        {
            get
            {
                float s = Cfg.Speed;
                if (B("robot") > 0) s *= 0.85f;
                if (B("giant") > 0) s *= 1.15f;
                if (B("spin") > 0) s *= 1.3f;
                return s;
            }
        }
        public float Reach => (B("sword") > 0 ? 2.2f : Cfg.Reach) * GScale * (Body.Height / 2f);
        // Phân bậc sát thương theo độ lớn hiệu ứng: Băng (x1.3, bù lại có khống chế) < Lửa (x1.5) < Kiếm (x2.2) < Khổng lồ (x2.8) < Robot (x4.0)
        public float DmgMul => (B("ice") > 0 ? 1.3f : 1f) * (B("fire") > 0 ? 1.5f : 1f) * (B("sword") > 0 ? 2.2f : 1f) * (B("giant") > 0 ? 2.8f : 1f) * (B("robot") > 0 ? 4.0f : 1f);
        public float KbMul => (B("sword") > 0 ? 1.6f : 1f) * (B("giant") > 0 ? 1.7f : 1f) * (B("robot") > 0 ? 1.4f : 1f);
        // Giảm khoảng cách bị văng khi có hiệu ứng chiến đấu: đang mang hiệu ứng (kiếm, lửa, băng, xoáy, khổng lồ, robot, bất tử) còn 30%;
        // vừa gọi chiêu toàn sân (robot, sét, bom, đất, băng) còn 50% trong 4 giây. Khổng lồ và robot còn giảm thêm.
        public float KbTaken => (HasBuff ? 0.30f : (CastPoiseT > 0f ? 0.50f : 1f))
            * (B("giant") > 0 ? 0.35f : 1f)
            * (B("robot") > 0 ? 0.15f : 1f);
        public float DmgTaken => B("robot") > 0 ? 0.5f : 1f;

        // ---- đổi thân (biến hình). Chỉ có 1 biến hình duy nhất: robot ↔ người thường
        void RefreshBody()
        {
            var a = GameAssets.I;
            string want = B("robot") > 0 && a.robots.Length > 0 ? "robot" : "base";
            if (want == BodyKey) return;
            Body.Go.SetActive(false);
            if (!bodies.TryGetValue(want, out var nb)) { nb = MakeBody(want); bodies[want] = nb; }
            BodyKey = want; Body = nb;
            Body.Go.SetActive(true);
            Body.ResetAnim();
            // gắn lại đồ theo thân mới (kể cả khi đang có kiếm rồi mới lên robot → đổi sang kiếm ánh sáng khổng lồ!)
            DestroySword();
            if (B("sword") > 0) AttachSword();
            if (shieldGo != null) shieldGo.transform.localScale = Vector3.one * Body.Height * 0.62f * 2f;
            if (fireOrbitGo != null) { DestroyFireOrbs(); if (B("fire") > 0) CreateFireOrbs(); }
            if (iceOrbitGo != null) { DestroyIceOrbs(); if (B("ice") > 0) CreateIceOrbs(); }
            if (iceGo != null)
            {
                iceGo.transform.localScale = new Vector3(0.75f, 1.05f, 0.75f) * Body.Height;
                iceGo.transform.localPosition = Vector3.up * Body.Height * 0.5f;
            }
            if (IsFrozen && Body.Anim != null) foreach (AnimationState st in Body.Anim) st.speed = 0f;
            if (Alive)
            {
                var p = Pos + Vector3.up * Height * 0.5f;
                uint col = want == "robot" ? 0x2ef2ffu : 0xffffffu;
                F.PlaySprite("holy_pillar", Pos + Vector3.up * 2.6f, 5.6f, 1.8f, Rnd.Hex(col));
                F.Burst(p, col, 22, 8f, 0.22f, 0.8f, 2f);
                F.ShockRing(Pos, 0xffffff, 5f, 0.5f);
                if (want == "robot") CameraRig.I.AddShake(0.32f);
            }
        }

        void DestroySword()
        {
            if (swordGo != null) { Object.Destroy(swordGo); swordGo = null; }
            if (saberBladeMat != null) { Object.Destroy(saberBladeMat); saberBladeMat = null; }
            if (saberHaloMat != null) { Object.Destroy(saberHaloMat); saberHaloMat = null; }
            swordTrail = null;
        }

        void AttachSword()
        {
            DestroySword();
            if (BodyKey == "robot") { AttachRobotLightsaber(); return; }
            var hand = Body.HandR;
            var src = GameAssets.I.sword;
            if (hand == null || src == null) return;
            swordGo = Object.Instantiate(src, hand, false);
            swordGo.name = "Kiem";
            const float nativeLen = 1.78f;
            float wantLen = 1.16f * Body.Height; // phóng to x2 để dễ nhìn rõ trên livestream
            float ws = Mathf.Max(0.0001f, hand.lossyScale.x);
            swordGo.transform.localScale = Vector3.one * (wantLen * Scale / (nativeLen * ws));

            // Gắn dải vệt sáng (TrailRenderer) ngay mũi lưỡi kiếm để kéo vệt ánh sáng mượt theo mọi đường vung
            var tipGo = new GameObject("Vet_Kiem");
            tipGo.transform.SetParent(swordGo.transform, false);
            tipGo.transform.localPosition = FindSwordTipLocal(swordGo.transform);
            swordTrail = tipGo.AddComponent<TrailRenderer>();
            swordTrail.sharedMaterial = GameAssets.I.fx;
            swordTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            swordTrail.receiveShadows = false;
            swordTrail.time = 0.24f;
            swordTrail.minVertexDistance = 0.06f;
            swordTrail.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.42f),
                new Keyframe(0.35f, 0.26f),
                new Keyframe(1f, 0f)
            );
            UpdateSwordTrailColor();
        }

        /// <summary>Dựng cây kiếm ánh sáng năng lượng khổng lồ cho Robot khi vừa có Robot vừa có Kiếm.</summary>
        void AttachRobotLightsaber()
        {
            var hand = Body.HandR != null ? Body.HandR : Body.Go.transform;
            swordGo = new GameObject("Kiem_Anh_Sang_Robot");
            swordGo.transform.SetParent(hand, false);
            float ws = Mathf.Max(0.0001f, hand.lossyScale.x);
            swordGo.transform.localScale = Vector3.one * (Scale / ws);
            if (hand == Body.Go.transform)
                swordGo.transform.localPosition = new Vector3(0.95f, Body.Height * 0.50f, 0.65f);
            else
                swordGo.transform.localPosition = Vector3.zero;
            // Cầm kiếm hơi hướng ra phía trước và chếch lên cho dáng chém uy lực
            swordGo.transform.localRotation = Quaternion.Euler(58f, 0f, -14f);

            // Chuôi kiếm kim loại tối + vòng phát sáng
            var hilt = Prim(PrimitiveType.Cylinder, GameAssets.I.bomb, swordGo.transform);
            hilt.name = "Chuoi_Kiem";
            hilt.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            hilt.transform.localScale = new Vector3(0.24f, 0.50f, 0.24f);

            // Chắn tay phát năng lượng ngang
            var guard = Prim(PrimitiveType.Cube, GameAssets.I.bomb, swordGo.transform);
            guard.name = "Chan_Tay";
            guard.transform.localPosition = new Vector3(0f, 0.78f, 0f);
            guard.transform.localScale = new Vector3(0.95f, 0.16f, 0.28f);

            saberBladeMat = new Material(GameAssets.I.shield);
            saberHaloMat = new Material(GameAssets.I.shield);
            var coreMat = GameAssets.I.fx;

            // Lưỡi kiếm ánh sáng dài 4.8m: lõi trắng rực + lớp plasma phát sáng + hào quang ngoài
            float bladeLen = Body.Height * 1.18f; // ~5.0m cực kỳ nổi bật trên tay robot 4.2m
            float bladeCenterY = 0.86f + bladeLen * 0.5f;

            var core = Prim(PrimitiveType.Capsule, coreMat, swordGo.transform);
            core.name = "Loi_Kiem";
            core.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            core.transform.localPosition = new Vector3(0f, bladeCenterY, 0f);
            core.transform.localScale = new Vector3(0.18f, bladeLen * 0.5f, 0.18f);

            var sheath = Prim(PrimitiveType.Capsule, saberBladeMat, swordGo.transform);
            sheath.name = "Lop_Plasma";
            sheath.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sheath.transform.localPosition = new Vector3(0f, bladeCenterY, 0f);
            sheath.transform.localScale = new Vector3(0.40f, bladeLen * 0.52f, 0.40f);

            var halo = Prim(PrimitiveType.Capsule, saberHaloMat, swordGo.transform);
            halo.name = "Hao_Quang_Kiem";
            halo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            halo.transform.localPosition = new Vector3(0f, bladeCenterY, 0f);
            halo.transform.localScale = new Vector3(0.72f, bladeLen * 0.54f, 0.72f);

            // 2 chốt phát sáng hai đầu chắn tay
            var emitter = Prim(PrimitiveType.Cube, saberBladeMat, swordGo.transform);
            emitter.name = "Vach_Nang_Luong";
            emitter.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            emitter.transform.localPosition = new Vector3(0f, 0.84f, 0f);
            emitter.transform.localScale = new Vector3(1.18f, 0.10f, 0.16f);

            // Vệt sáng khổng lồ kéo theo đầu lưỡi kiếm ánh sáng
            var tipGo = new GameObject("Vet_Kiem_Robot");
            tipGo.transform.SetParent(swordGo.transform, false);
            tipGo.transform.localPosition = new Vector3(0f, 0.86f + bladeLen * 0.86f, 0f);
            swordTrail = tipGo.AddComponent<TrailRenderer>();
            swordTrail.sharedMaterial = GameAssets.I.fx;
            swordTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            swordTrail.receiveShadows = false;
            swordTrail.time = 0.28f;
            swordTrail.minVertexDistance = 0.08f;
            swordTrail.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.88f),
                new Keyframe(0.35f, 0.52f),
                new Keyframe(1f, 0f)
            );
            UpdateSwordTrailColor();
        }

        static Vector3 FindSwordTipLocal(Transform sword)
        {
            var rs = sword.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return Vector3.up * 1.4f;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            Vector3 cMin = sword.InverseTransformPoint(b.min);
            Vector3 cMax = sword.InverseTransformPoint(b.max);
            Vector3 best = cMax;
            if (cMin.sqrMagnitude > cMax.sqrMagnitude) best = cMin;
            return best * 0.88f;
        }

        void UpdateSwordTrailColor()
        {
            bool fiery = B("fire") > 0f;
            var main = fiery ? new Color(1f, 0.48f, 0.08f, 1f) : new Color(0.18f, 0.92f, 1f, 1f);
            if (saberBladeMat != null) saberBladeMat.SetColor("_BaseColor", new Color(main.r, main.g, main.b, 0.78f));
            if (saberHaloMat != null) saberHaloMat.SetColor("_BaseColor", new Color(main.r, main.g, main.b, 0.30f));
            if (swordTrail == null) return;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(main, 0.45f), new GradientColorKey(main, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.75f, 0.5f), new GradientAlphaKey(0f, 1f) }
            );
            swordTrail.colorGradient = grad;
        }

        void CreateFireOrbs()
        {
            DestroyFireOrbs();
            if (fireCoreMat == null)
            {
                fireCoreMat = new Material(GameAssets.I.fx);
                fireCoreMat.color = new Color(1f, 0.94f, 0.55f, 1f);
            }
            if (fireHaloMat == null)
            {
                fireHaloMat = new Material(GameAssets.I.shield);
                fireHaloMat.color = new Color(1f, 0.38f, 0.04f, 0.55f);
            }

            fireOrbitGo = new GameObject("Cau_Lua_Quay");
            fireOrbitGo.transform.SetParent(Root, false);
            fireOrbs = new Transform[3];
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.96f, 0.65f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.06f), 0.45f), new GradientColorKey(new Color(0.9f, 0.12f, 0.02f), 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.70f, 0.5f), new GradientAlphaKey(0f, 1f) }
            );
            var curve = new AnimationCurve(new Keyframe(0f, 0.34f), new Keyframe(0.45f, 0.18f), new Keyframe(1f, 0f));

            for (int i = 0; i < 3; i++)
            {
                var orb = new GameObject("Qua_Cau_Lua_" + i).transform;
                orb.SetParent(fireOrbitGo.transform, false);

                var core = Prim(PrimitiveType.Sphere, fireCoreMat, orb);
                core.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                core.transform.localScale = Vector3.one * (0.26f * Body.Height);

                var halo = Prim(PrimitiveType.Sphere, fireHaloMat, orb);
                halo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                halo.transform.localScale = Vector3.one * (0.48f * Body.Height);

                var tr = orb.gameObject.AddComponent<TrailRenderer>();
                tr.sharedMaterial = GameAssets.I.fx;
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tr.receiveShadows = false;
                tr.time = 0.30f;
                tr.minVertexDistance = 0.06f;
                tr.widthCurve = curve;
                tr.colorGradient = grad;

                fireOrbs[i] = orb;
            }
            UpdateOrbs(fireOrbs, Time.time, 1f);
        }

        // dir = 1: quay xuôi (lửa), dir = -1: quay ngược và lệch pha (băng) để hai bộ quả cầu không đè lên nhau khi có cả hai
        void UpdateOrbs(Transform[] orbs, float now, float dir)
        {
            if (orbs == null) return;
            bool spinning = B("spin") > 0f;
            float r = (spinning ? 0.96f : 0.80f) * Body.Height;
            float baseH = Body.Height * 0.56f;
            float ampH = Body.Height * (spinning ? 0.28f : 0.22f);
            float spd = spinning ? 7.5f : 4.6f;
            float phase = dir > 0f ? 0f : Mathf.PI / 3f;
            for (int i = 0; i < orbs.Length; i++)
            {
                if (orbs[i] == null) continue;
                float ang = dir * now * spd + phase + i * (Mathf.PI * 2f / orbs.Length);
                float y = baseH + Mathf.Sin(now * 6.2f + i * 2.1f + phase) * ampH;
                orbs[i].localPosition = new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r);
                if (dir < 0f) orbs[i].localRotation = Quaternion.Euler(45f, now * 160f + i * 40f, 45f);
            }
        }

        void DestroyFireOrbs()
        {
            if (fireOrbitGo != null) { Object.Destroy(fireOrbitGo); fireOrbitGo = null; }
            fireOrbs = null;
        }

        /// <summary>Nắm đấm băng: 3 tinh thể băng (khối lập phương xoay chéo) quay ngược chiều quanh người, kéo vệt sương lạnh.</summary>
        void CreateIceOrbs()
        {
            DestroyIceOrbs();
            if (iceCoreMat == null)
            {
                iceCoreMat = new Material(GameAssets.I.fx);
                iceCoreMat.color = new Color(0.86f, 0.98f, 1f, 1f);
            }
            if (iceHaloMat == null)
            {
                iceHaloMat = new Material(GameAssets.I.shield);
                iceHaloMat.color = new Color(0.45f, 0.85f, 1f, 0.50f);
            }

            iceOrbitGo = new GameObject("Tinh_The_Bang_Quay");
            iceOrbitGo.transform.SetParent(Root, false);
            iceOrbs = new Transform[3];
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.62f, 0.91f, 1f), 0.45f), new GradientColorKey(new Color(0.25f, 0.6f, 1f), 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.65f, 0.5f), new GradientAlphaKey(0f, 1f) }
            );
            var curve = new AnimationCurve(new Keyframe(0f, 0.30f), new Keyframe(0.45f, 0.16f), new Keyframe(1f, 0f));

            for (int i = 0; i < 3; i++)
            {
                var orb = new GameObject("Tinh_The_Bang_" + i).transform;
                orb.SetParent(iceOrbitGo.transform, false);

                var core = Prim(PrimitiveType.Cube, iceCoreMat, orb);
                core.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                core.transform.localScale = Vector3.one * (0.20f * Body.Height);

                var halo = Prim(PrimitiveType.Cube, iceHaloMat, orb);
                halo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                halo.transform.localScale = Vector3.one * (0.36f * Body.Height);

                var tr = orb.gameObject.AddComponent<TrailRenderer>();
                tr.sharedMaterial = GameAssets.I.fx;
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tr.receiveShadows = false;
                tr.time = 0.30f;
                tr.minVertexDistance = 0.06f;
                tr.widthCurve = curve;
                tr.colorGradient = grad;

                iceOrbs[i] = orb;
            }
            UpdateOrbs(iceOrbs, Time.time, -1f);
        }

        void DestroyIceOrbs()
        {
            if (iceOrbitGo != null) { Object.Destroy(iceOrbitGo); iceOrbitGo = null; }
            iceOrbs = null;
        }

        /// <summary>Hiệu ứng bám theo cú đấm: lửa thì đốt cháy mất máu từ từ, băng thì đóng băng ngắn (có miễn nhiễm sau khi tan).</summary>
        void ApplyFistEffects(Fighter f)
        {
            if (!f.Alive || f.Buffs["invincible"] > 0f) return;
            if (B("fire") > 0f) { f.BurnT = 3f; f.BurnBy = this; }
            if (B("ice") > 0f && !f.IsFrozen && f.IceImmuneT <= 0f)
            {
                f.SetBuff("frozen", Cfg.IceFistFreeze);
                if (!f.IsFrozen) return;
                f.FistFrozen = true;
                f.IceImmuneT = Cfg.IceFistFreeze + Cfg.IceFistImmune;
                var at = f.Pos + Vector3.up * f.Height * 0.55f;
                F.PlaySprite("frost_nova", at, 2.6f * f.Scale, 1.7f);
                F.Burst(at, 0xbfefff, 12, 5.5f, 0.18f, 0.6f, 2f);
            }
        }

        static GameObject Prim(PrimitiveType t, Material m, Transform parent)
        {
            var go = GameObject.CreatePrimitive(t);
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.transform.SetParent(parent, false);
            return go;
        }

        // ---- Kích hoạt chuỗi động tác Dậm Đất: nhảy lên tụ lực → lao xuống → khụy gối đấm đất ----
        public void StartShockwaveSlam()
        {
            if (!Alive) return;
            slamT = 0f;
            slamHitDone = false;
            slamStartY = GroundY;
            atkT = -1f;
            HitFreeze = 0f;
            Vel = Vector3.zero;
            EndSlamVisuals();
            // Vòng hào quang vàng bao quanh người khi nhảy lên tụ lực
            slamAuraGo = Prim(PrimitiveType.Cylinder, GameAssets.I.shield, Root);
            slamAuraGo.name = "Hao_Quang_Dam_Dat";
            slamAuraGo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            slamAuraGo.transform.localScale = new Vector3(Body.Height * 0.95f, 0.08f, Body.Height * 0.95f);
            slamAuraGo.transform.localPosition = Vector3.up * Body.Height * 0.35f;
            if (!Body.Play("jump", true)) Body.Play("cheer", true);
            F.ShockRing(Pos, 0xffd84au, 3.2f, 0.35f);
            F.Burst(Pos + Vector3.up * 0.4f, 0xffd84au, 14, 5f, 0.18f, 0.45f, 3f, -2f);
        }

        void EndSlamVisuals()
        {
            if (slamAuraGo != null) { Object.Destroy(slamAuraGo); slamAuraGo = null; }
            if (Body != null && Body.Go != null)
            {
                Body.Go.transform.localPosition = Vector3.zero;
                Body.Go.transform.localRotation = Quaternion.identity;
                if (Body.Anim != null && !IsFrozen) foreach (AnimationState st in Body.Anim) st.speed = 1f;
            }
        }

        /// <summary>Xóa toàn bộ hiệu ứng bất lợi đang bám trên nhân vật (đóng băng, thiêu đốt, khựng đòn).</summary>
        public void CleanseNegativeEffects()
        {
            if (IsFrozen) SetBuff("frozen", 0f);
            BurnT = 0f;
            BurnBy = null;
            HitFreeze = 0f;
        }

        // ---- bật / tắt hiệu ứng (seconds = 0 là tắt). Dùng activeBuffs để đảm bảo hết giờ luôn dọn sạch!
        public void SetBuff(string kind, float seconds)
        {
            if (!Buffs.ContainsKey(kind)) return;
            // Đang Bất tử thì kháng hoàn toàn hiệu ứng bất lợi (không thể bị đóng băng)
            if (kind == "frozen" && seconds > 0f && Buffs["invincible"] > 0f) return;
            bool had = activeBuffs.Contains(kind);
            // Tặng thêm khi hiệu ứng đang chạy: không cộng giây vào lượt cũ mà xếp hàng, hết lượt này mới tới lượt sau (như mới)
            if (seconds > 0f && had && kind != "frozen")
            {
                BuffQueue[kind].Add(seconds);
                return;
            }
            if (seconds > 0f)
            {
                Buffs[kind] = kind == "frozen" ? Mathf.Max(Buffs[kind], 0f) + seconds : seconds;
                BuffMax[kind] = !had ? Buffs[kind] : Mathf.Max(BuffMax[kind], Buffs[kind]);
                activeBuffs.Add(kind);
                // Bất tử: lập tức xóa sạch mọi hiệu ứng bất lợi hiện có (đóng băng, thiêu đốt...) kể cả khi gia hạn
                if (kind == "invincible") CleanseNegativeEffects();
            }
            else
            {
                Buffs[kind] = 0f;
                BuffMax[kind] = 0f;
                BuffQueue[kind].Clear();
                activeBuffs.Remove(kind);
            }
            bool on = activeBuffs.Contains(kind);
            if (on == had) return;
            switch (kind)
            {
                case "sword":
                    if (on) AttachSword();
                    else DestroySword();
                    break;
                case "fire":
                    if (on) CreateFireOrbs();
                    else DestroyFireOrbs();
                    UpdateSwordTrailColor();
                    break;
                case "ice":
                    if (on) CreateIceOrbs();
                    else DestroyIceOrbs();
                    break;
                case "spin":
                    if (on)
                    {
                        atkT = -1f;
                        spinTick = 0f;
                        Body.ResetAnim();
                    }
                    break;
                case "giant":
                {
                    targetScale = on ? 2.1f : 1f;
                    float ratio = MaxHp > 0 ? Hp / MaxHp : 1f;
                    MaxHp = on ? Cfg.BaseHp * 2f : Cfg.BaseHp;
                    Hp = on ? MaxHp : Mathf.Min(MaxHp, Mathf.Max(1f, ratio * MaxHp));
                    break;
                }
                case "invincible":
                    if (on)
                    {
                        shieldGo = Prim(PrimitiveType.Sphere, GameAssets.I.shield, Root);
                        shieldGo.name = "Khien";
                        shieldGo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        shieldGo.transform.localScale = Vector3.one * Body.Height * 0.62f * 2f;
                        shieldGo.transform.localPosition = Vector3.up * Body.Height * 0.5f;
                    }
                    else if (shieldGo != null) { Object.Destroy(shieldGo); shieldGo = null; }
                    break;
                case "robot":
                    if (on) Hp = MaxHp;
                    RefreshBody();
                    break;
                case "frozen":
                    if (on)
                    {
                        // Khóa đứng yên hoàn toàn: triệt tiêu vận tốc ngang, dừng động tác & tạo khối băng
                        Vel.x = 0f; Vel.z = 0f;
                        if (Vel.y > 0f) Vel.y = 0f;
                        atkT = -1f; HitFreeze = 0f;
                        if (slamT >= 0f) { slamT = -1f; EndSlamVisuals(); }
                        if (iceGo == null)
                        {
                            iceGo = Prim(PrimitiveType.Cube, GameAssets.I.ice, Root);
                            iceGo.name = "Bang";
                        }
                        iceGo.transform.localScale = new Vector3(0.75f, 1.05f, 0.75f) * Body.Height;
                        iceGo.transform.localPosition = Vector3.up * Body.Height * 0.5f;
                        if (Body.Anim != null) foreach (AnimationState st in Body.Anim) st.speed = 0f;
                    }
                    else
                    {
                        FistFrozen = false;
                        if (iceGo != null) { Object.Destroy(iceGo); iceGo = null; }
                        if (Body.Anim != null) foreach (AnimationState st in Body.Anim) st.speed = 1f;
                        Body.ResetAnim();
                        if (Alive)
                        {
                            F.PlaySprite("ice_shatter", Pos + Vector3.up * 1.2f, 3.2f, 1.8f);
                            F.Burst(new Vector3(Pos.x, 1f, Pos.z), 0xbfefff, 10, 5f, 0.2f);
                        }
                    }
                    break;
            }
        }

        public void TriggerHitImpact(float freezeSec, Vector3 dir)
        {
            HitFreeze = Mathf.Max(HitFreeze, freezeSec);
            hitRecoilDir = dir;
            if (Body.Anim != null) foreach (AnimationState st in Body.Anim) st.speed = 0f;
        }

        // ---- mỗi khung hình
        public void Update(float dt, float now)
        {
            // Đếm ngược thời lượng mọi hiệu ứng (trước cả HitFreeze để không bao giờ bị treo)
            if (CastPoiseT > 0f) CastPoiseT = Mathf.Max(0f, CastPoiseT - dt);
            if (IceImmuneT > 0f) IceImmuneT = Mathf.Max(0f, IceImmuneT - dt);
            foreach (var k in Cfg.BuffKeys)
            {
                if (Buffs[k] > 0f && (Buffs[k] -= dt) <= 0f)
                {
                    if (k != "frozen" && Alive && BuffQueue[k].Count > 0) { StartNextBuffTurn(k); continue; }
                    SetBuff(k, 0f);
                    if (Alive && k != "frozen") Hud.I.Feed($"{Name} hết {Cfg.BuffLabel[k]}");
                }
            }
            // Khựng ngắn riêng từng nhân vật khi vừa chạm đòn (hitstop cá nhân + rung thân mạnh)
            if (HitFreeze > 0f && !IsFrozen)
            {
                HitFreeze -= dt;
                Body.SetHitFlash(Mathf.Clamp01(HitT));
                Body.Go.transform.localPosition = new Vector3(Rnd.Range(-0.07f, 0.07f), Rnd.Range(-0.03f, 0.03f), Rnd.Range(-0.07f, 0.07f));
                if (HitFreeze <= 0f)
                {
                    Body.Go.transform.localPosition = Vector3.zero;
                    if (Body.Anim != null && !IsFrozen) foreach (AnimationState st in Body.Anim) st.speed = 1f;
                }
                return;
            }
            var pos = Root.position;
            float lerpK = 1f - Mathf.Exp(-5f * dt);
            baseScale = Mathf.Lerp(baseScale, targetScale, lerpK);
            // kiếm, bất tử, lửa, băng, lốc xoáy: to x1,3 (khổng lồ và robot đã to sẵn nên giữ nguyên)
            bool combat = Alive && BodyKey != "robot" && B("giant") <= 0f &&
                          (B("sword") > 0f || B("invincible") > 0f || B("fire") > 0f || B("ice") > 0f || B("spin") > 0f);
            boost = Mathf.Lerp(boost, combat ? CombatBoost : 1f, lerpK);
            Root.localScale = Vector3.one * (baseScale * boost);

            if (State == "ko")
            {
                koT += dt;
                Vel.y -= 14f * dt;
                pos += Vel * dt;
                Root.position = pos;
                tiltX += dt * 9f; tiltZ += dt * 6f;
                ApplyRotation();
                if (koT > 2.5f || pos.y < -25f) { Eliminate(); return; }
                Animate(dt, now);
                return;
            }

            UpdateBurnAura(dt);
            UpdateKiAura(dt);
            // cháy: mất máu từ từ (kháng hoàn toàn khi đang bất tử)
            if (BurnT > 0f && Alive)
            {
                if (B("invincible") > 0f) { BurnT = 0f; BurnBy = null; }
                else
                {
                    BurnT -= dt; burnTick -= dt;
                    // tàn lửa nhỏ bay lên từ ngọn lửa bao quanh người
                    if ((flameTick -= dt) <= 0f)
                    {
                        flameTick = 0.12f;
                        float a = Random.value * Mathf.PI * 2f;
                        var fp = pos + new Vector3(Mathf.Cos(a) * 0.3f * Scale, Height * Rnd.Range(0.5f, 0.95f), Mathf.Sin(a) * 0.3f * Scale);
                        F.Burst(fp, Random.value < 0.5f ? 0xffd84au : 0xff7a1au, 1, 0.8f, 0.09f * Scale, 0.6f, 3f, -4f);
                    }
                    if (burnTick <= 0f)
                    {
                        burnTick = 0.5f;
                        F.Burst(pos + Vector3.up * Height * 0.6f, 0xff7a1a, 4, 2f, 0.16f, 0.5f, 3f, -2f);
                        Hp -= 12f;
                        if (Hp <= 0f) { KnockOut(BurnBy, new Vector3(Rnd.Range(-1f, 1f), 0f, Rnd.Range(-1f, 1f))); return; }
                    }
                }
            }

            bool frozen = IsFrozen;
            bool moving = false;
            bool lone = State == "fight" && G.AliveCount == 1;

            // Khi bị đóng băng: bất động hoàn toàn (không đi, không xoay, không trượt, không chạy hoạt ảnh)
            if (frozen)
            {
                Vel.x = 0f; Vel.z = 0f;
                if (Body.Anim != null) foreach (AnimationState st in Body.Anim) st.speed = 0f;
                float? fgy = Isl.GroundAt(pos.x, pos.z);
                if (fgy.HasValue) GroundY = fgy.Value;
                if (pos.y > GroundY + 0.01f)
                {
                    Vel.y -= 22f * dt;
                    pos.y = Mathf.Max(GroundY, pos.y + Vel.y * dt);
                    if (pos.y <= GroundY) Vel.y = 0f;
                }
                Root.position = pos;
                HitT = Mathf.Max(0f, HitT - dt * 5.5f);
                Body.SetHitFlash(HitT);
                return;
            }

            // Chuỗi động tác Dậm Đất: 0..0.34s nhảy lên tụ lực → 0.34..0.46s lao xuống → 0.46..0.78s khụy gối đấm đất
            if (slamT >= 0f && State == "fight")
            {
                slamT += dt;
                float? sgy = Isl.GroundAt(pos.x, pos.z);
                if (sgy.HasValue) GroundY = sgy.Value;
                const float leapEnd = 0.34f, impactAt = 0.46f, holdEnd = 0.78f;

                if (slamT < leapEnd)
                {
                    float u = slamT / leapEnd;
                    pos.y = slamStartY + Mathf.Sin(u * Mathf.PI * 0.5f) * 3.1f;
                    Body.Go.transform.localPosition = Vector3.zero;
                    Body.Go.transform.localRotation = Quaternion.Euler(-16f * u, 0f, 0f);
                    if (Rnd.Chance(dt * 18f))
                        F.Burst(pos + new Vector3(Rnd.Range(-0.5f, 0.5f), 0.3f, Rnd.Range(-0.5f, 0.5f)), 0xffd84au, 1, 2.2f, 0.14f, 0.35f, 3f, -2f);
                }
                else if (slamT < impactAt)
                {
                    float u = (slamT - leapEnd) / (impactAt - leapEnd);
                    pos.y = Mathf.Lerp(slamStartY + 3.1f, GroundY, u * u);
                    Body.Go.transform.localPosition = Vector3.zero;
                    Body.Go.transform.localRotation = Quaternion.Euler(Mathf.Lerp(-16f, 36f, u), 0f, 0f);
                    if (Body.CurKey != "punch") Body.Play("punch", true);
                }
                else
                {
                    pos.y = GroundY;
                    if (!slamHitDone)
                    {
                        slamHitDone = true;
                        Root.position = pos;
                        G.ExecuteShockwaveImpact(this);
                        if (Body.Anim != null) foreach (AnimationState st in Body.Anim) st.speed = 0f;
                    }
                    // Tư thế khụy gối, cúi người tay đấm thẳng xuống mặt đất nứt toác rồi đứng dậy mượt
                    float u = Mathf.Clamp01((slamT - impactAt) / (holdEnd - impactAt));
                    float crouch = u < 0.65f ? 1f : 1f - (u - 0.65f) / 0.35f;
                    Body.Go.transform.localPosition = new Vector3(0f, -0.26f * Body.Height * crouch, 0f);
                    Body.Go.transform.localRotation = Quaternion.Euler(36f * crouch, 0f, 0f);
                    if (slamT >= holdEnd)
                    {
                        slamT = -1f;
                        EndSlamVisuals();
                        Body.ResetAnim();
                    }
                }
                if (slamAuraGo != null)
                {
                    float pulse = slamHitDone ? 1.55f : (0.95f + Mathf.Sin(now * 16f) * 0.12f);
                    slamAuraGo.transform.localScale = new Vector3(Body.Height * pulse, 0.08f, Body.Height * pulse);
                    slamAuraGo.transform.Rotate(0f, dt * 240f, 0f);
                }
                Vel = Vector3.zero;
                Root.position = pos;
                HitT = Mathf.Max(0f, HitT - dt * 5.5f);
                Body.SetHitFlash(HitT * 0.5f);
                ApplyRotation();
                return;
            }

            if (State == "fight")
            {
                moving = lone ? Celebrate(dt, ref pos) : Fight(dt, now, ref pos);
                if (State != "fight") return;   // vừa bị K.O trong lúc đánh (vd. laze phản)
            }

            // vật lý: vận tốc văng, ma sát, trọng lực
            pos += Vel * dt;
            float? gy = Isl.GroundAt(pos.x, pos.z);
            if (gy.HasValue) GroundY = gy.Value;
            bool grounded = gy.HasValue && pos.y <= gy.Value + 0.001f;
            float fr = Mathf.Exp(-(grounded ? 4f : 0.6f) * dt);
            Vel.x *= fr; Vel.z *= fr;
            Vel.y -= 22f * dt;
            if (gy.HasValue && pos.y + Vel.y * dt <= gy.Value && pos.y > gy.Value - 0.6f)
            {
                if (State == "drop")
                {
                    State = "fight";
                    F.Burst(pos, 0xfff1d6, 12, 4f, 0.2f);
                    if (BodyKey == "robot") CameraRig.I.AddShake(0.22f);
                    G.Recount();
                }
                else if (Vel.y < -6f) F.Burst(pos, 0xe8dcc0, 6, 3f, 0.15f, 0.4f);
                pos.y = gy.Value; Vel.y = 0f;
            }
            if (!gy.HasValue && pos.y < GroundY - 1.2f && State == "fight")
            {
                State = "falling";
                F.Burst(pos + Vector3.up * 0.8f, 0xffe46b, 14, 6f, 0.22f, 0.65f, 2f);
                G.Recount();
            }
            if (State == "falling")
            {
                tiltX += dt * 3f;
                if (pos.y < -18f) { Root.position = pos; Eliminate(); return; }
            }
            Root.position = pos;
            HitT = Mathf.Max(0f, HitT - dt * 5.5f);
            Body.SetHitFlash(HitT);
            // Vệt bụi trượt khi nhân vật đang bị đánh văng đi nhanh
            float hSpeedSq = Vel.x * Vel.x + Vel.z * Vel.z;
            if ((hSpeedSq > 26f || State == "ko") && (dustTick -= dt) <= 0f)
            {
                dustTick = 0.055f;
                F.DustTrail(pos, Vel);
            }
            MoveAmt = Mathf.Lerp(MoveAmt, moving ? 1f : 0f, 1f - Mathf.Exp(-10f * dt));
            if (B("spin") > 0f && !frozen && Alive) Yaw += dt * 16f;
            ApplyRotation();
            if (B("fire") > 0f && Alive && Rnd.Chance(dt * 14f)) EmitFire();
            if (B("ice") > 0f && Alive && Rnd.Chance(dt * 12f)) EmitFrost();
            if (!frozen) Animate(dt, now);
        }

        // đi tới (dx, dz) nhưng không tự bước ra gần mép đảo
        void Step(ref Vector3 p, float dx, float dz)
        {
            float nx = p.x + dx, nz = p.z + dz;
            float margin = Cfg.EdgeMargin * GScale;
            if (Isl.SafeFromEdge(nx, nz, margin) ||
                (!Isl.SafeFromEdge(p.x, p.z, margin) && Mathf.Sqrt(nx * nx + nz * nz) < Mathf.Sqrt(p.x * p.x + p.z * p.z)))
            {
                p.x = nx; p.z = nz; return;
            }
            // bị mép chặn: trượt dọc mép (bỏ thành phần hướng ra ngoài)
            float d = Mathf.Max(0.0001f, Mathf.Sqrt(p.x * p.x + p.z * p.z)), ox = p.x / d, oz = p.z / d;
            float outw = dx * ox + dz * oz;
            float tx = dx - ox * Mathf.Max(0f, outw), tz = dz - oz * Mathf.Max(0f, outw);
            if (Isl.SafeFromEdge(p.x + tx, p.z + tz, margin)) { p.x += tx; p.z += tz; }
            else
            {
                float len = Mathf.Sqrt(dx * dx + dz * dz) * 0.5f;
                p.x -= ox * len; p.z -= oz * len;
            }
        }

        bool Fight(float dt, float now, ref Vector3 pos)
        {
            bool moving = false;
            retarget -= dt;
            if (Target == null || !Target.Alive || retarget <= 0f)
            {
                Target = G.ChooseTarget(this);
                retarget = Rnd.Range(1.5f, 4f); strafe = Rnd.Range(-1f, 1f);
            }
            var t = Target;
            if (t == null) return false;
            float dx = t.Pos.x - pos.x, dz = t.Pos.z - pos.z;
            float dist = Mathf.Max(0.001f, Mathf.Sqrt(dx * dx + dz * dz));
            if (B("spin") <= 0f) Yaw = LerpAngle(Yaw, Mathf.Atan2(dx, dz), 1f - Mathf.Exp(-10f * dt));
            float want = Reach * 0.8f + 0.25f * t.GScale * (t.Body.Height / 2f);
            bool spinning = B("spin") > 0f;
            if (spinning) atkT = -1f; // Không để đòn đánh tay trước đó khóa đứng im khi đang xoay lốc xoáy
            if (spinning || (dist > want && atkT < 0f))
            {
                float k = Speed / dist;
                Step(ref pos, (dx * k + (-dz / dist) * strafe * 0.8f) * dt, (dz * k + (dx / dist) * strafe * 0.8f) * dt);
                moving = true;
            }
            // lốc xoáy: quét trúng mọi người xung quanh (cộng dồn trọn vẹn với nắm đấm lửa, kiếm, robot)
            if (spinning)
            {
                if (BodyKey == "robot" && (laserCd -= dt) <= 0f) { laserCd = 1.1f; G.FireLaser(this, t); }
                if ((spinTick -= dt) <= 0f)
                {
                    spinTick = 0.3f;
                    bool fiery = B("fire") > 0f;
                    float r = 2.2f * GScale * (Body.Height / 2f);
                    foreach (var f in G.Snapshot())
                    {
                        if (f == this || !f.Alive) continue;
                        var d = f.Pos - pos; d.y = 0f;
                        if (d.magnitude < r)
                        {
                            G.Hit(this, f, 8f, 4f, d.sqrMagnitude > 0f ? d : Vector3.right, now);
                            ApplyFistEffects(f);
                        }
                    }
                    if (fiery)
                    {
                        F.Burst(pos + Vector3.up, 0xff6a1au, 7, 7f, 0.17f, 0.42f, 0.8f, -1f);
                        F.Burst(pos + Vector3.up * 0.8f, 0xffd84au, 4, 5.5f, 0.14f, 0.35f, 0.5f, -1f);
                        F.PlaySprite("fire_ring", pos + Vector3.up * 0.9f, 3.2f * Scale, 2.0f);
                    }
                    else
                    {
                        F.Burst(pos + Vector3.up, 0xd8f6ff, 5, 6f, 0.14f, 0.35f, 0.3f, 0f);
                    }
                    if (B("ice") > 0f) F.Burst(pos + Vector3.up * 0.9f, 0xbfefff, 5, 6f, 0.15f, 0.40f, 0.6f, -0.5f);
                    if (B("sword") > 0f)
                        F.SlashArc(pos + Vector3.up * Height * 0.55f, Yaw, Reach * 0.90f, fiery ? 0xff8a1au : 0x6ce5ffu, punchSide = !punchSide);
                }
                return true;
            }
            attackCd -= dt;
            if (dist <= Reach + 0.3f * t.GScale && attackCd <= 0f && atkT < 0f)
            {
                atkT = 0f; atkHit = false; punchSide = !punchSide;
                attackCd = Rnd.Range(Cfg.AttackCooldown);
                // Khi Robot cầm kiếm: xen kẽ đòn chém kiếm ánh sáng (SwordSlash) và đòn đấm/đá thường của Robot
                bool useSwordAnim = B("sword") > 0f && Body.Has("swordAttack") && (BodyKey != "robot" || punchSide);
                Body.Play(useSwordAnim ? "swordAttack" : "punch", true);
            }
            // robot bắn laze
            if (BodyKey == "robot" && (laserCd -= dt) <= 0f) { laserCd = 1.1f; G.FireLaser(this, t); }
            if (atkT >= 0f)
            {
                atkT += dt / (B("sword") > 0f ? 0.6f : 0.5f);
                if (!atkHit && atkT >= 0.45f) { atkHit = true; ResolveMelee(now); }
                if (atkT >= 1f) atkT = -1f;
            }
            return moving;
        }

        // còn một mình trên sàn: nhảy lung tung ăn mừng
        bool Celebrate(float dt, ref Vector3 pos)
        {
            Target = null; atkT = -1f;
            if (pos.y > GroundY + 0.001f)
            {
                if (hopDir.HasValue) Step(ref pos, hopDir.Value.x * dt, hopDir.Value.z * dt);
                return false;
            }
            hopCd -= dt;
            if (hopCd > 0f) return false;
            hopCd = Rnd.Range(0.5f, 1.4f);
            // chọn điểm ngẫu nhiên an toàn trên đảo
            var tp = Isl.RandomSafePoint(0.6f, 3f, 10);
            float dx = tp.x - pos.x, dz = tp.y - pos.z, d = Mathf.Max(1f, Mathf.Sqrt(dx * dx + dz * dz)), sp = Mathf.Min(4f, d);
            if (Mathf.Sqrt(dx * dx + dz * dz) < 0.0001f) d = 1f;
            hopDir = new Vector3(dx / d * sp, 0f, dz / d * sp);
            Yaw = Mathf.Atan2(dx, dz);
            Vel.y = Rnd.Range(6f, 9f);
            if (Rnd.Chance(0.35f))
            {
                Vel.y = 0f; hopDir = null;
                Body.Play(Body.Has("dance") ? "dance" : "cheer", true);
                hopCd = 1.6f;
            }
            else if (!Body.Play("jump", true)) Body.Play("cheer", true);
            return false;
        }

        void EmitFire()
        {
            uint[] cols = { 0xff5a1a, 0xffb21a, 0xffe14a };
            if (fireOrbs != null && fireOrbs.Length > 0)
            {
                var orb = fireOrbs[Random.Range(0, fireOrbs.Length)];
                if (orb != null)
                {
                    F.Burst(orb.position, Rnd.Pick(cols), 1, 1.8f, 0.16f, 0.45f, 3f, -2.5f);
                    return;
                }
            }
            Vector3 p;
            var hands = new List<Transform>(2);
            if (Body.HandR != null) hands.Add(Body.HandR);
            if (Body.HandL != null) hands.Add(Body.HandL);
            if (hands.Count > 0) p = Rnd.Pick(hands).position;
            else p = Pos + Vector3.up * Height * 0.55f;
            F.Burst(p, Rnd.Pick(cols), 1, 1.2f, 0.14f, 0.45f, 3f, -3f);
        }

        void EmitFrost()
        {
            uint[] cols = { 0xffffff, 0xbfefff, 0x7bd0ff };
            Vector3 p;
            if (iceOrbs != null && iceOrbs.Length > 0 && iceOrbs[0] != null) p = iceOrbs[Random.Range(0, iceOrbs.Length)].position;
            else if (Body.HandR != null) p = Body.HandR.position;
            else p = Pos + Vector3.up * Height * 0.55f;
            // tuyết rơi nhẹ xuống (trọng lực dương) thay vì bốc lên như lửa
            F.Burst(p, Rnd.Pick(cols), 1, 1.0f, 0.12f, 0.55f, 3f, 1.5f);
        }

        void ResolveMelee(float now)
        {
            var fwd = new Vector3(Mathf.Sin(Yaw), 0f, Mathf.Cos(Yaw));
            if (B("sword") > 0f && (BodyKey != "robot" || punchSide))
            {
                float arcR = BodyKey == "robot" ? Reach * 1.15f : Reach * 0.94f;
                F.SlashArc(Pos + Vector3.up * Height * 0.55f, Yaw, arcR, B("fire") > 0f ? 0xff8a1au : 0x2ef2ffu, punchSide);
            }
            bool any = false;
            foreach (var f in G.Snapshot())
            {
                if (f == this || !f.Alive) continue;
                var d = f.Pos - Pos; d.y = 0f;
                float dist = d.magnitude;
                if (dist > Reach + 0.5f * f.GScale) continue;
                if (dist > 0.01f && Vector3.Dot(d / dist, fwd) < 0.35f) continue;   // phải ở phía trước
                G.Hit(this, f, Rnd.Range(Cfg.PunchDamage), Cfg.PunchKnockback, d.sqrMagnitude > 0f ? d : fwd, now);
                ApplyFistEffects(f);
                any = true;
                if (B("sword") <= 0f && B("giant") <= 0f && BodyKey != "robot") break;   // đấm tay chỉ trúng 1 người
            }
            if (!any) attackCd *= 0.5f;
        }

        void Animate(float dt, float now)
        {
            if (shieldGo != null)
            {
                float k = Body.Height * 0.62f * 2f * (1f + Mathf.Sin(now * 8f) * 0.04f);
                shieldGo.transform.localScale = Vector3.one * k;
                shieldGo.transform.localPosition = Vector3.up * Body.Height * 0.5f;
            }
            if (fireOrbitGo != null) UpdateOrbs(fireOrbs, now, 1f);
            if (iceOrbitGo != null) UpdateOrbs(iceOrbs, now, -1f);
            UpdateGroundAura(dt, now);
            var b = Body;
            b.Tick();
            if (State == "ko") { if (b.CurKey != "death") b.Play("death", true); }
            else if (!b.OneShotActive)
            {
                bool falling = State == "drop" || State == "falling";
                string key = B("spin") > 0f && b.Has("spin") ? "spin" : falling ? "air" : MoveAmt > 0.35f ? "run" : "idle";
                if (!b.Play(key)) b.Play("idle");
            }
        }

        void UpdateGroundAura(float dt, float now)
        {
            string key = Alive ? PrimaryBuffKey : null;
            if (key == null)
            {
                if (groundAuraGo != null && groundAuraGo.activeSelf) groundAuraGo.SetActive(false);
                return;
            }
            if (groundAuraGo == null)
            {
                groundAuraMat = new Material(GameAssets.I.shield);
                groundAuraMat.SetTexture("_BaseMap", UiArt.AuraRingTexture(128));
                groundAuraGo = Prim(PrimitiveType.Quad, groundAuraMat, Root);
                groundAuraGo.name = "Hao_Quang_Chan";
                groundAuraGo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                groundAuraGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                groundAuraGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            if (!groundAuraGo.activeSelf) groundAuraGo.SetActive(true);
            float pulse = 1f + Mathf.Sin(now * 6f) * 0.06f;
            float sz = Body.Height * 1.60f * pulse;
            groundAuraGo.transform.localScale = new Vector3(sz, sz, 1f);
            float rotSpd = B("spin") > 0f ? 260f : 95f;
            groundAuraGo.transform.Rotate(0f, 0f, dt * rotSpd, Space.Self);
            var c = Rnd.Hex(BuffColorHex(key));
            c.a = 0.72f + Mathf.Sin(now * 8f) * 0.12f;
            groundAuraMat.SetColor("_BaseColor", c);
        }

        public void PlayHit()
        {
            if (!Body.OneShotActive && BodyKey != "robot") Body.Play("hit", true);
        }

        public void PlayOnce(string key) => Body.Play(key, true);

        /// <summary>Lượt tiếp theo trong hàng bắt đầu: đủ thời gian của lượt đó, và robot/khổng lồ được hồi đầy máu như vừa mới gọi.</summary>
        void StartNextBuffTurn(string k)
        {
            float s = BuffQueue[k][0];
            BuffQueue[k].RemoveAt(0);
            Buffs[k] = s;
            BuffMax[k] = s;
            int left = BuffQueue[k].Count;
            Hud.I.Feed($"{Name}: {Cfg.BuffLabel[k]} lượt mới!" + (left > 0 ? $" (còn chờ {left})" : ""), true);
            if (k == "robot" || k == "giant") Hp = MaxHp;
            if (k == "robot") { G.RenewRobot(this); return; }
            if (k == "invincible") CleanseNegativeEffects();
            if (k == "spin") spinTick = 0f;
            F.PlaySprite("holy_pillar", Pos + Vector3.up * 2.4f, 4.6f, 1.8f, Rnd.Hex(BuffColorHex(k)));
            F.ShockRing(Pos, BuffColorHex(k), 3.6f, 0.45f);
        }

        public void KnockOut(Fighter by, Vector3 dir)
        {
            if (State == "ko") return;
            // Robot bị hạ mà còn robot đang chờ: robot cũ nổ tung, robot mới rơi xuống thay, người chơi không bị loại
            if (Alive && B("robot") > 0f && BuffQueue["robot"].Count > 0)
            {
                var boom = Pos + Vector3.up * Height * 0.5f;
                F.PlaySprite("grenade", boom, 5.5f, 2f);
                F.Burst(boom, 0x2ef2ffu, 18, 8f, 0.22f, 0.7f, 2f);
                Hud.I.Feed(by != null && by != this ? $"{by.Name} phá nát robot của {Name}!" : $"Robot của {Name} hỏng!");
                StartNextBuffTurn("robot");
                return;
            }
            if (IsFrozen) SetBuff("frozen", 0f);
            Hp = 0f; State = "ko"; koT = 0f;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.right;
            Vel += dir.normalized * 7f;
            Vel.y = Rnd.Range(8f, 11f);
            Hud.I.Feed(by != null && by != this ? $"{by.Name} hạ gục {Name}!" : $"{Name} gục ngã!");
            var at = Pos + Vector3.up * Height * 0.6f;
            F.PlaySprite("crit_hit", at, 3.6f, 1.3f);
            F.Burst(at, 0xff4d5e, 12, 8f, 0.22f, 0.7f);
            G.Recount();
        }

        void Eliminate()
        {
            var by = State == "ko" ? null : (LastHitBy != null && Time.time - LastHitAt < 5f ? LastHitBy : null);
            if (State != "ko") Hud.I.Feed(by != null ? $"{by.Name} đấm {Name} văng khỏi đảo!" : $"{Name} rơi khỏi đảo");
            Deaths++;
            Despawn();
            G.Recount();
            Hud.I.RefreshBoard();
        }

        public static float LerpAngle(float a, float b, float t)
        {
            float d = b - a;
            while (d > Mathf.PI) d -= Mathf.PI * 2f;
            while (d < -Mathf.PI) d += Mathf.PI * 2f;
            return a + d * t;
        }
    }
}
