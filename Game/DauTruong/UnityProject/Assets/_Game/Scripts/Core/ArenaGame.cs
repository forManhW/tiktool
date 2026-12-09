using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace DauTruong
{
    public sealed class ViewerInfo
    {
        public string Id;
        public string Nickname;
        public string AvatarUrl;
    }

    /// <summary>Tham số một lệnh, giống params của bản web (TikTool gửi sao dùng vậy).</summary>
    public sealed class ActionParams
    {
        public float? Amount;
        public float? Seconds;
    }

    /// <summary>
    /// Luật chơi chung của đấu trường: danh sách võ sĩ, đánh trúng, laze, đẩy nhau, đếm người còn sống,
    /// người cuối cùng (+1 Sống), và 15 action TikTool. Chuyển từ phần hàm rời trong game.js.
    /// </summary>
    public class ArenaGame : MonoBehaviour
    {
        public static ArenaGame I { get; private set; }

        readonly Dictionary<string, Fighter> fighters = new Dictionary<string, Fighter>();   // id → võ sĩ (kể cả người đã bị loại)
        readonly List<Fighter> snapshot = new List<Fighter>();
        public int AliveCount { get; private set; }
        public Fighter FreezeCaster { get; private set; }
        bool wasCrowded;
        int nextJoinOrder;
        public bool StateDirty;   // TikToolSource gửi game_state khi true
        float hitstopT, hitstopCd;

        static Fx F => Fx.I;

        void Awake() { I = this; }

        void Start()
        {
            // Tạo sẵn 3 máy bay ném bom (ẩn) để lúc tặng quà không bị khựng vì nạp mô hình
            var warm = new List<Bomber>();
            for (int i = 0; i < 3; i++) { var b = GetBomber(); b.root.gameObject.SetActive(true); warm.Add(b); }
            foreach (var b in warm) b.root.gameObject.SetActive(false);
            var wc = new List<StormCloud>();
            for (int i = 0; i < 3; i++) wc.Add(GetCloud());
            for (int i = 0; i < 4; i++) GetBolt();
            foreach (var c in wc) c.root.gameObject.SetActive(false);
            foreach (var b in boltPool) b.root.gameObject.SetActive(false);
            // tạo sẵn 4 robot mẫu (ẩn) cho cảnh robot rơi từ trời xuống
            for (int i = 0; i < GameAssets.I.robots.Length; i++) GetRobotDummy(i).SetActive(false);
        }

        public void TriggerHitstop(float dur)
        {
            if (hitstopCd > 0f) return;
            hitstopT = Mathf.Max(hitstopT, dur);
            hitstopCd = 0.24f;
        }

        public IEnumerable<Fighter> All => fighters.Values;

        /// <summary>Bản sao danh sách để duyệt an toàn khi có người bị loại giữa chừng.</summary>
        public List<Fighter> Snapshot()
        {
            snapshot.Clear();
            snapshot.AddRange(fighters.Values);
            return snapshot;
        }

        void Update()
        {
            PumpMajorQueues();
            float rawDt = Mathf.Min(Time.deltaTime, 0.05f);
            if (hitstopCd > 0f) hitstopCd -= rawDt;
            if (hitstopT > 0f)
            {
                hitstopT -= rawDt;
                return;
            }
            float dt = rawDt, now = Time.time;
            var list = new List<Fighter>(fighters.Values);
            foreach (var f in list) if (f.State != "out") f.Update(dt, now);
            Separate();
            foreach (var f in fighters.Values)
            {
                if (!f.Alive || f.IsFrozen || f.Root.position.y >= f.GroundY + 3f) continue;
                var p = f.Root.position;
                Island.I.PushOutOfObstacles(ref p, 0.22f * f.Height);
                f.Root.position = p;
            }
            UpdateProjectiles(dt);
        }

        // ---------------------------------------------------------------- đánh nhau
        public Fighter ChooseTarget(Fighter self)
        {
            Fighter best = null;
            float bestD = float.MaxValue;
            var near = new List<Fighter>();
            foreach (var f in fighters.Values)
            {
                if (f == self || !f.Alive) continue;
                float d = (f.Pos - self.Pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = f; }
                if (d < 49f) near.Add(f);
            }
            if (near.Count > 1 && Rnd.Chance(0.3f)) return Rnd.Pick(near);
            return best;
        }

        const float KnockbackScale = 1.5f;   // bằng mức trung bình cũ (x0,8 → x2,6 theo máu) để nhịp văng khỏi đảo gần như cũ

        public void Hit(Fighter att, Fighter tgt, float dmg, float kb, Vector3 dir, float now, bool noCrit = false)
        {
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.000001f ? dir.normalized : Vector3.right;
            var at = tgt.Pos + Vector3.up * tgt.Height * 0.6f;
            if (tgt.Buffs["invincible"] > 0f)
            {
                F.Burst(at, 0xffd84a, 8, 4f, 0.15f, 0.4f);
                return;
            }
            bool crit = !noCrit && Rnd.Chance(Cfg.CritChance);
            bool frozen = tgt.IsFrozen;
            dmg = dmg * att.DmgMul * tgt.DmgTaken * (crit ? 1.8f : 1f);
            tgt.Hp -= dmg;
            tgt.HitT = 1f;
            tgt.LastHitBy = att; tgt.LastHitAt = now;
            // văng đều, không phụ thuộc máu còn lại; chỉ hiệu ứng chiến đấu (KbTaken) mới giảm văng
            float force = kb * KnockbackScale * att.KbMul * tgt.KbTaken * (crit ? 1.5f : 1f) * Rnd.Range(0.85f, 1.2f);
            bool heavy = crit || force >= 6.5f || att.Buffs["sword"] > 0f || att.Buffs["giant"] > 0f || att.Buffs["fire"] > 0f || att.Buffs["ice"] > 0f;
            if (!frozen)
            {
                tgt.PlayHit();
                tgt.Vel += dir * force;
                tgt.Vel.y += force * (heavy ? 0.35f : 0.30f);
            }

            // Hitstop cá nhân (khựng mạnh ngay khoảnh khắc va chạm) + hitstop toàn cảnh cho đòn chí mạng
            att.TriggerHitImpact(crit ? 0.075f : heavy ? 0.05f : 0.032f, -dir);
            if (!frozen) tgt.TriggerHitImpact(crit ? 0.105f : heavy ? 0.075f : 0.048f, dir);

            uint fxCol = att.Buffs["fire"] > 0f ? 0xff8a1au : att.Buffs["ice"] > 0f ? 0x9fe8ffu : att.Buffs["sword"] > 0f ? 0xbfe3ffu : 0xffe28au;
            F.Burst(at, fxCol, 6 + (crit ? 10 : heavy ? 4 : 0), heavy ? 7f : 5.5f, heavy ? 0.19f : 0.15f, 0.45f);
            F.ImpactFlash(at, dir, fxCol, crit ? 1.35f : heavy ? 1.1f : 0.85f, crit);

            bool isRobot = att != null && att.BodyKey == "robot";
            if (crit)
            {
                TriggerHitstop(0.048f);
                F.PlaySprite("crit_hit", at, 3.2f, 1.3f);
                if (att != null && att.Buffs["sword"] > 0f) F.PlaySprite("double_slash", at, 3.4f, 1.35f);
                if (isRobot) CameraRig.I.AddShake(0.26f, dir);
            }
            else
            {
                if (att != null && att.Buffs["sword"] > 0f) F.PlaySprite("double_slash", at, 3.2f, 1.35f);
                else if (att != null && att.Buffs["fire"] > 0f) F.PlaySprite("fire_ring", at, 2.5f, 2.2f);
                else if (att != null && att.Buffs["ice"] > 0f) F.PlaySprite("ice_shatter", at, 2.2f, 1.8f);
                else F.PlaySprite("hit_spark", at, heavy ? 2.2f : 1.85f, 1.25f);
                if (isRobot) CameraRig.I.AddShake(0.14f, dir);
            }
            if (tgt.Hp <= 0f)
            {
                TriggerHitstop(0.075f);
                if (isRobot) CameraRig.I.AddShake(0.32f, dir);
                tgt.KnockOut(att, dir);
            }
        }

        public void FireLaser(Fighter f, Fighter t)
        {
            var fwd = new Vector3(Mathf.Sin(f.Yaw), 0f, Mathf.Cos(f.Yaw));
            var tip = f.Body.Muzzle != null ? f.Body.Muzzle.position : f.Pos + Vector3.up * f.Height * 0.6f;
            tip += fwd * 0.6f * f.Scale;
            var aim = t.Pos + Vector3.up * t.Height * 0.5f;
            var dir = (aim - tip).normalized;
            var end = tip + dir * 30f;
            f.PlayOnce("shoot");
            F.Beam(tip, end, 0xff2e4d, 0.18f * f.Scale);
            F.Burst(tip, 0xff8a9a, 6, 3f, 0.12f, 0.25f);
            float now = Time.time;
            var seg = end - tip;
            foreach (var g in Snapshot())
            {
                if (g == f || !g.Alive) continue;
                var c = g.Pos + Vector3.up * g.Height * 0.5f;
                float tt = Mathf.Clamp01(Vector3.Dot(c - tip, seg) / seg.sqrMagnitude);
                if (Vector3.Distance(tip + seg * tt, c) < 0.5f * g.Height) Hit(f, g, 55f, 6.5f, dir, now);
            }
            CameraRig.I.AddShake(0.24f);
        }

        void Separate()
        {
            var arr = new List<Fighter>();
            foreach (var f in fighters.Values) if (f.Alive && f.Root.position.y > -0.5f) arr.Add(f);
            for (int i = 0; i < arr.Count; i++)
                for (int j = i + 1; j < arr.Count; j++)
                {
                    Fighter A = arr[i], Bf = arr[j];
                    var a = A.Root.position; var b = Bf.Root.position;
                    float ra = 0.22f * A.Height, rb = 0.22f * Bf.Height, min = ra + rb;
                    float dx = b.x - a.x, dz = b.z - a.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d > 0.0001f && d < min)
                    {
                        float push = min - d, nx = dx / d, nz = dz / d, wa = rb / min, wb = ra / min;
                        // Nhân vật đang bị đóng băng giữ nguyên vị trí như tượng băng, không bị đẩy trôi
                        if (A.IsFrozen && Bf.IsFrozen) continue;
                        if (A.IsFrozen) { wa = 0f; wb = 1f; }
                        else if (Bf.IsFrozen) { wa = 1f; wb = 0f; }
                        a.x -= nx * push * wa; a.z -= nz * push * wa;
                        b.x += nx * push * wb; b.z += nz * push * wb;
                        A.Root.position = a; Bf.Root.position = b;
                    }
                }
        }

        // ---------------------------------------------------------------- vào sàn, người cuối cùng
        public void Recount()
        {
            int alive = 0, inPlay = 0;
            Fighter last = null;
            foreach (var f in fighters.Values)
            {
                if (f.State == "fight") { alive++; last = f; }
                if (f.Alive || f.State == "ko") inPlay++;
            }
            AliveCount = alive;
            StateDirty = true;
            // từ 2 người trở lên mà chỉ còn 1: người đó trụ lại, +1 lần sống
            if (inPlay >= 2) wasCrowded = true;
            if (wasCrowded && inPlay == 1 && alive == 1)
            {
                wasCrowded = false;
                last.Wins++;
                Hud.I.ShowBanner(last.Name, "TRỤ LẠI CUỐI CÙNG!", 0xffd54fu);
                F.PlaySprite("confetti", new Vector3(last.Pos.x, 3.0f, last.Pos.z), 6.5f, 1.2f);
                F.Burst(new Vector3(last.Pos.x, 2f, last.Pos.z), 0xffc531, 24, 9f, 0.25f, 1.2f, 3f);
                Hud.I.RefreshBoard();
            }
        }

        public static string CleanName(string raw)
        {
            // giữ mọi ký tự hiển thị được, chỉ bỏ ký tự điều khiển và ký tự đổi chiều chữ
            var sb = new StringBuilder();
            foreach (char c in raw ?? "")
            {
                if (c < 0x20 || (c >= 0x7f && c <= 0x9f)) continue;
                if ((c >= '‪' && c <= '‮') || (c >= '⁦' && c <= '⁩')) continue;
                if (c == '<' || c == '>') continue;   // tránh lẫn với thẻ rich text
                sb.Append(c);
            }
            string s = sb.ToString().Trim();
            if (s.Length == 0) return "Ẩn danh";
            var si = new System.Globalization.StringInfo(s);
            return si.LengthInTextElements > 20 ? si.SubstringByTextElements(0, 20) + "…" : s;
        }

        Fighter AddFighter(string id, string name, bool isBot)
        {
            if (fighters.TryGetValue(id, out var f)) return f;
            var onRing = fighters.Values.Where(x => x.State != "out").ToList();
            if (onRing.Count >= Cfg.MaxFighters)
            {
                var bot = onRing.FirstOrDefault(x => x.IsBot);
                if (bot == null || isBot) return null;
                bot.Despawn();
                fighters.Remove(bot.Id);
                Destroy(bot.Root.gameObject);
            }
            f = new Fighter(id, name, isBot, ++nextJoinOrder);
            fighters[id] = f;
            return f;
        }

        public Fighter JoinUser(ViewerInfo user)
        {
            string id = !string.IsNullOrEmpty(user?.Id) ? user.Id : !string.IsNullOrEmpty(user?.Nickname) ? user.Nickname : "khach";
            string name = CleanName(!string.IsNullOrEmpty(user?.Nickname) ? user.Nickname : id);
            var f = AddFighter(id, name, false);
            if (f == null) { Hud.I.Feed($"Đảo đã đầy, {name} chờ chút"); return null; }
            f.Name = name;
            if (f.State == "out") { f.Spawn(); Hud.I.Feed($"{name} nhảy vào đảo!"); Recount(); }
            Hud.I.RefreshBoard();
            return f;
        }

        public void SpawnBots(int n)
        {
            for (int i = 0; i < n; i++)
            {
                string id = "bot-" + System.Guid.NewGuid().ToString("N").Substring(0, 6);
                var f = AddFighter(id, Rnd.Pick(Cfg.BotNames), true);
                f?.Spawn();
            }
            Recount();
            Hud.I.RefreshBoard();
        }

        List<Fighter> Others(Fighter f) => fighters.Values.Where(x => x != f && x.Alive).ToList();

        // ---------------------------------------------------------------- bom
        sealed class Projectile
        {
            public Transform m;
            public Vector3 from, to;
            public float t, dur, arc;
            public System.Action<Vector3> onLand;
        }
        readonly List<Projectile> projectiles = new List<Projectile>();

        void UpdateProjectiles(float dt)
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var p = projectiles[i];
                p.t += dt / p.dur;
                float k = Mathf.Min(1f, p.t);
                var pos = Vector3.Lerp(p.from, p.to, k);
                pos.y += Mathf.Sin(k * Mathf.PI) * p.arc;
                p.m.position = pos;
                p.m.Rotate(dt * 8f * Mathf.Rad2Deg, 0f, 0f);
                if (Rnd.Chance(0.6f)) F.Burst(pos + Vector3.up * 0.5f, 0xffd84a, 1, 1f, 0.1f, 0.3f, 1f, 0f);
                if (k >= 1f)
                {
                    Destroy(p.m.gameObject);
                    projectiles.RemoveAt(i);
                    p.onLand(p.to);
                }
            }
        }

        Transform MakeBomb()
        {
            var g = new GameObject("Bom").transform;
            g.SetParent(transform, false);
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(ball.GetComponent<Collider>());
            ball.GetComponent<Renderer>().sharedMaterial = GameAssets.I.bomb;
            ball.transform.SetParent(g, false);
            ball.transform.localScale = Vector3.one;
            var fuse = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(fuse.GetComponent<Collider>());
            fuse.GetComponent<Renderer>().sharedMaterial = GameAssets.I.fuse;
            fuse.transform.SetParent(g, false);
            fuse.transform.localScale = new Vector3(0.12f, 0.175f, 0.12f);
            fuse.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            return g;
        }

        // ---------------------------------------------------------------- hiệu ứng quà tặng
        float Sec(ActionParams p, string key) => p.Seconds ?? Cfg.Durations[key];

        string RunEffect(string action, Fighter f, ActionParams p)
        {
            var pos = f.Pos;
            switch (action)
            {
                case "heal_full":
                    f.Hp = f.MaxHp;
                    F.PlaySprite("heal_aoe", pos + Vector3.up * 1.1f, 3.8f, 1.6f);
                    F.Burst(new Vector3(pos.x, 0.5f, pos.z), 0x36d07a, 14, 5f, 0.2f, 1f, 3f);
                    return "HỒI FULL MÁU";
                case "heal":
                {
                    float amount = Mathf.Clamp(p.Amount ?? 30f, 1f, 1000f);
                    f.Hp = Mathf.Min(f.MaxHp, f.Hp + amount);
                    F.PlaySprite("heal", pos + Vector3.up * 1.4f, 2.8f, 1.3f);
                    F.Burst(new Vector3(pos.x, 0.5f, pos.z), 0x36d07a, 6, 3f, 0.16f, 0.8f, 3f);
                    Hud.I.Pop(new Vector3(pos.x, f.Height + 0.4f, pos.z), "+" + Mathf.RoundToInt(amount), PopStyle.Heal);
                    return null;   // hồi máu nhỏ: không hiện banner để khỏi rối màn hình khi thả tim
                }
                case "sword":
                    f.SetBuff("sword", Sec(p, "sword"));
                    F.PlaySprite("holy_pillar", pos + Vector3.up * 2.2f, 4.4f, 1.8f, Rnd.Hex(0xbfe3ff));
                    F.Burst(new Vector3(pos.x, 1.5f, pos.z), 0xbfe3ff, 12, 5f);
                    return "RÚT KIẾM";
                case "giant":
                    f.SetBuff("giant", Sec(p, "giant"));
                    F.PlaySprite("holy_pillar", pos + Vector3.up * 2.6f, 5.4f, 1.7f, Rnd.Hex(0xffe69a));
                    F.Burst(pos, 0xfff1d6, 18, 8f, 0.3f);
                    return "HÓA KHỔNG LỒ";
                case "invincible":
                    f.SetBuff("invincible", Sec(p, "invincible"));
                    F.PlaySprite("holy_pillar", pos + Vector3.up * 2.2f, 4.8f, 1.8f, Rnd.Hex(0xffd84a));
                    F.Burst(new Vector3(pos.x, 1.2f, pos.z), 0xffd84a, 14, 6f);
                    return "BẤT TỬ";
                case "robot_laser":
                    if (!f.Alive) f.Spawn();
                    f.SetBuff("robot", Sec(p, "robot"));
                    return "LÁI ROBOT BẮN LAZE";
                case "spin":
                    f.SetBuff("spin", Sec(p, "spin"));
                    return "LỐC XOÁY";
                case "fire_fist":
                    f.SetBuff("fire", Sec(p, "fire"));
                    F.PlaySprite("fire_ring", pos + Vector3.up * 1.0f, 3.8f, 1.7f);
                    F.Burst(new Vector3(pos.x, 1f, pos.z), 0xff7a1a, 18, 6f, 0.2f, 0.8f, 3f, -2f);
                    return "NẮM ĐẤM LỬA";
                case "ice_fist":
                    f.SetBuff("ice", Sec(p, "ice"));
                    F.PlaySprite("frost_nova", pos + Vector3.up * 1.0f, 3.8f, 1.7f);
                    F.Burst(new Vector3(pos.x, 1f, pos.z), 0xbfefff, 18, 6f, 0.2f, 0.8f, 3f, 1f);
                    return "NẮM ĐẤM BĂNG";
                case "lightning":
                {
                    // Luôn giáng cố định tối thiểu 8 tia sét phủ rộng khắp toàn bộ đảo (ưu tiên trúng địch, phần dư đánh đều khắp sân)
                    int totalBolts = Mathf.Clamp(Mathf.Max(8, Mathf.RoundToInt(p.Amount ?? 8f)), 8, 14);
                    StartCoroutine(LightningBarrage(f, totalBolts));
                    return "GỌI SÉT";
                }
                case "bomb":
                    // Luôn thả cố định 7 quả bom rải thảm phủ kín sân đấu khớp phi đội máy bay trên đầu
                    StartCoroutine(BombBarrage(f, 7));
                    return "NÉM BOM";
                case "shockwave":
                {
                    // Nếu người gọi đang bị đóng băng thì vẫn nổ hiệu ứng toàn sàn nhưng chính nhân vật vẫn đứng im
                    if (f.Alive && !f.IsFrozen) f.StartShockwaveSlam();
                    else ExecuteShockwaveAt(f.Alive ? f.Pos : Vector3.zero, f, f.Alive ? f.Height : 2.2f);
                    return "DẬM ĐẤT";
                }
                case "freeze":
                {
                    float sec = p.Seconds ?? Cfg.Durations["freeze"];
                    FreezeCaster = f;
                    foreach (var t in Others(f)) if (t.Buffs["invincible"] <= 0f) { t.FistFrozen = false; t.SetBuff("frozen", sec); }
                    StartCoroutine(FreezeArenaVfx(pos));
                    return "ĐÓNG BĂNG CẢ ĐẢO";
                }
            }
            return null;
        }

        // Bão sét toàn sân: cố định >= 8 tia sét đánh dồn dập khắp diện rộng sân đấu (ưu tiên đánh trúng kẻ địch + rải đều toàn đảo)
        IEnumerator LightningBarrage(Fighter from, int totalBolts)
        {
            var targets = Others(from).OrderBy(_ => Random.value).ToList();
            for (int i = 0; i < totalBolts; i++)
            {
                if (i > 0) yield return new WaitForSeconds(0.11f);
                Fighter direct = i < targets.Count && targets[i].Alive ? targets[i] : null;
                Vector3 ground;
                if (direct != null)
                {
                    ground = direct.Pos;
                }
                else
                {
                    var pt = Island.I != null
                        ? Island.I.RandomSafePoint(0.88f, 0.4f, 15)
                        : new Vector2(Rnd.Range(-8f, 8f), Rnd.Range(-8f, 8f));
                    float gy = Island.I != null ? (Island.I.GroundAt(pt.x, pt.y) ?? 0f) : 0f;
                    ground = new Vector3(pt.x, gy, pt.y);
                }

                float topY = activeClouds.Count > 0 ? CloudBottomY : 26f;
                StrikeBolt(ground, topY);
                var prev = new Vector3(ground.x + Rnd.Range(-1.2f, 1.2f), topY, ground.z + Rnd.Range(-1.2f, 1.2f));
                for (int k = 1; k <= 6; k++)
                {
                    var next = new Vector3(ground.x, topY - k * (topY - ground.y) / 6f, ground.z);
                    if (k < 6) next += new Vector3(Rnd.Range(-1f, 1f), 0f, Rnd.Range(-1f, 1f)) * 1.35f;
                    else next.y = ground.y + 0.15f;
                    F.Beam(prev, next, 0x9fd8ff, 0.12f, 0.30f);
                    prev = next;
                }
                F.PlaySprite("lightning_strike", ground + Vector3.up * 2.8f, 6.4f, 1.8f);
                F.Burst(new Vector3(ground.x, ground.y + 0.35f, ground.z), 0xe8f6ff, 16, 7.5f, 0.20f, 0.65f);
                F.ShockRing(ground, 0x9fd8ff, 3.8f, 0.45f);
                CameraRig.I.AddShake(0.28f);

                if (direct != null && direct.Alive)
                {
                    var outDir = new Vector3(ground.x, 0f, ground.z);
                    if (outDir.sqrMagnitude < 0.01f) outDir = Vector3.right;
                    Hit(from, direct, 820f, 6.5f, outDir, Time.time, noCrit: true);
                }
                else
                {
                    foreach (var t in Snapshot())
                    {
                        if (t == from || !t.Alive) continue;
                        var d = t.Pos - ground; d.y = 0f;
                        if (d.magnitude < 2.8f)
                            Hit(from, t, 580f, 5.5f, d.sqrMagnitude > 0.01f ? d : Vector3.right, Time.time, noCrit: true);
                    }
                }
            }
        }

        // Oanh tạc rải thảm cố định 7 quả bom từ trên không phủ kín toàn bộ sân đấu
        IEnumerator BombBarrage(Fighter f, int totalBombs)
        {
            var list = Others(f);
            Fighter best = null;
            int bestN = -1;
            foreach (var a in list)
            {
                int n = list.Count(b => Vector3.Distance(b.Pos, a.Pos) < 3.5f);
                if (n > bestN) { bestN = n; best = a; }
            }

            float ringR = Island.I != null ? Island.I.radius * 0.66f : 8f;
            float baseAng = Random.value * Mathf.PI * 2f;

            for (int i = 0; i < totalBombs; i++)
            {
                if (i > 0) yield return new WaitForSeconds(0.09f);
                Vector3 to;
                if (i == 0 && best != null && best.Alive)
                {
                    to = new Vector3(best.Pos.x, 0f, best.Pos.z);
                }
                else if (i == 1)
                {
                    to = new Vector3(Rnd.Range(-2.2f, 2.2f), 0f, Rnd.Range(-2.2f, 2.2f));
                }
                else
                {
                    // 5 quả bom còn lại chia đều quanh vòng rộng toàn đảo để phủ kín sân
                    float ang = baseAng + (i - 2) * (Mathf.PI * 2f / Mathf.Max(1, totalBombs - 2)) + Rnd.Range(-0.22f, 0.22f);
                    float r = ringR * Rnd.Range(0.72f, 1.05f);
                    to = new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
                }
                float gy = Island.I != null ? (Island.I.GroundAt(to.x, to.z) ?? 0f) : 0f;
                to.y = gy;

                var m = MakeBomb();
                var dropFrom = BomberBellyNear(to) ?? new Vector3(to.x + Rnd.Range(-3.5f, 3.5f), 19f, to.z + Rnd.Range(-2.5f, 2.5f));
                F.Burst(dropFrom, 0xfff1d6, 4, 2.5f, 0.16f, 0.35f, 0.5f, 0f);
                projectiles.Add(new Projectile
                {
                    m = m,
                    from = dropFrom,
                    to = to,
                    dur = 0.62f,
                    arc = 1.2f,
                    onLand = at =>
                    {
                        F.PlaySprite("grenade", at + Vector3.up * 2.0f, 6.8f, 2.2f);
                        F.Burst(at + Vector3.up * 0.5f, 0xff8a1a, 20, 9.5f, 0.28f, 0.85f, 2f);
                        F.Burst(at + Vector3.up * 0.5f, 0x555555, 10, 5f, 0.36f, 1.1f, 2f, 1f);
                        F.ShockRing(at, 0xffb21a, 5.4f, 0.48f);
                        CameraRig.I.AddShake(0.42f);
                        TriggerHitstop(0.035f);
                        foreach (var t in Snapshot())
                        {
                            if (t == f || !t.Alive) continue;
                            var d = t.Pos - at; d.y = 0f;
                            float dist = d.magnitude;
                            if (dist < 4.8f)
                                Hit(f, t, 760f * (1f - dist / 6.2f), 8.5f * (1f - dist / 6.2f),
                                    dist > 0.05f ? d : new Vector3(Rnd.Range(-1f, 1f), 0f, Rnd.Range(-1f, 1f)), Time.time, noCrit: true);
                        }
                    },
                });
            }
        }

        // ---------------------------------------------------------------- âm thanh hiệu ứng
        readonly List<AudioSource> sfxPool = new List<AudioSource>();
        public int SfxPlayed { get; private set; }

        /// <summary>Phát đoạn [from, to] giây của clip với tốc độ speed (đổi cả cao độ, giống video tua nhanh), tắt dần ở cuối. Nhiều lần cùng lúc thì chồng tiếng.</summary>
        void PlaySfx(AudioClip clip, float from, float to, float speed, float volume)
        {
            if (clip == null) return;
            AudioSource src = null;
            foreach (var s in sfxPool) if (!s.isPlaying) { src = s; break; }
            if (src == null)
            {
                src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                sfxPool.Add(src);
            }
            src.clip = clip;
            src.pitch = speed;
            src.volume = volume;
            src.time = Mathf.Clamp(from, 0f, Mathf.Max(0f, clip.length - 0.05f));
            src.Play();
            SfxPlayed++;
            StartCoroutine(StopSfxAfter(src, clip, Mathf.Max(0.1f, (to - from) / Mathf.Max(0.1f, speed)), volume));
        }

        IEnumerator StopSfxAfter(AudioSource src, AudioClip clip, float dur, float volume)
        {
            const float fade = 0.18f;
            yield return new WaitForSeconds(Mathf.Max(0f, dur - fade));
            float t = 0f;
            while (t < fade && src.clip == clip && src.isPlaying)
            {
                t += Time.deltaTime;
                src.volume = volume * (1f - t / fade);
                yield return null;
            }
            if (src.clip == clip) src.Stop();
        }

        // ---------------------------------------------------------------- triệu hồi robot (thay video intro)
        readonly Dictionary<int, (GameObject root, FighterBody body)> robotDummies = new Dictionary<int, (GameObject, FighterBody)>();
        static Material summonRingMat;
        public int RobotSummonCount { get; private set; }

        GameObject GetRobotDummy(int idx)
        {
            if (robotDummies.TryGetValue(idx, out var d)) { d.root.SetActive(true); return d.root; }
            var a = GameAssets.I;
            var root = new GameObject("Robot_Roi_Xuong_" + idx);
            root.transform.SetParent(transform, false);
            Material mat = a.robotMats != null && idx < a.robotMats.Length ? a.robotMats[idx] : null;
            var body = new FighterBody(a.robots[idx], BodyDefs.For("robot"), root.transform, Color.white, mat);
            robotDummies[idx] = (root, body);
            return root;
        }

        GameObject MakeSummonRing(float spinDir)
        {
            if (summonRingMat == null)
            {
                summonRingMat = new Material(GameAssets.I.shield);
                summonRingMat.SetTexture("_BaseMap", UiArt.AuraRingTexture(256));
                summonRingMat.SetColor("_BaseColor", new Color(0.18f, 0.95f, 1f, 0.9f));
            }
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = summonRingMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            q.name = spinDir > 0 ? "Vong_Trieu_Hoi" : "Vong_Trieu_Hoi_Trong";
            q.transform.SetParent(transform, false);
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            return q;
        }

        /// <summary>
        /// Vòng triệu hồi xanh cyan quay dưới chân người tặng, cột sáng từ trời rọi xuống, rồi đúng mẫu robot người đó sẽ biến thành
        /// rơi từ trên cao xuống, đáp đất đúng lúc biến hình (landAt giây). Đang là robot rồi thì chỉ có vòng triệu hồi.
        /// </summary>
        IEnumerator RobotSummon(Fighter f, float landAt, bool renew)
        {
            RobotSummonCount++;
            var outer = MakeSummonRing(1f);
            var inner = MakeSummonRing(-1f);
            bool drop = (renew || f.BodyKey != "robot") && GameAssets.I.robots.Length > 0;
            GameObject dummy = null;
            FighterBody dummyBody = null;
            if (drop)
            {
                int idx = f.RobotIndex;
                dummy = GetRobotDummy(idx);
                dummyBody = robotDummies[idx].body;
                dummy.SetActive(false);
            }
            const float fallDur = 0.5f, fallH = 17f;
            float t = 0f, beamTick = 0f;
            bool landed = false;
            Vector3 at = f.Pos;
            while (t < landAt + 0.45f)
            {
                float dt = Time.deltaTime;
                t += dt;
                if (f.Alive) at = f.Pos;
                float gy = Island.I != null ? (Island.I.GroundAt(at.x, at.z) ?? at.y) : at.y;
                var ground = new Vector3(at.x, gy + 0.06f, at.z);
                // vòng mở ra trong 0.3s, quay ngược chiều nhau, sau khi đáp thì tan dần
                float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.3f));
                float fadeOut = landed ? Mathf.Clamp01(1f - (t - landAt) / 0.45f) : 1f;
                outer.transform.position = ground;
                inner.transform.position = ground + Vector3.up * 0.02f;
                outer.transform.localScale = Vector3.one * (7.4f * grow * (landed ? 1f + (t - landAt) * 0.6f : 1f));
                inner.transform.localScale = Vector3.one * (4.4f * grow);
                outer.transform.Rotate(0f, 0f, dt * 140f, Space.Self);
                inner.transform.Rotate(0f, 0f, -dt * 260f, Space.Self);
                var col = new Color(0.25f, 1f, 1f, fadeOut * (0.95f + Mathf.Sin(Time.time * 22f) * 0.05f));
                summonRingMat.SetColor("_BaseColor", col);

                if (!landed)
                {
                    // cột sáng nhấp nháy rọi xuống vòng + hạt xanh bốc lên
                    if ((beamTick -= dt) <= 0f)
                    {
                        beamTick = 0.09f;
                        F.Beam(ground + Vector3.up * 22f, ground, 0x2ef2ffu, Rnd.Range(0.35f, 0.6f), 0.14f);
                        F.Burst(ground + new Vector3(Rnd.Range(-1.6f, 1.6f), 0.2f, Rnd.Range(-1.6f, 1.6f)), 0x7ff8ffu, 3, 2.5f, 0.14f, 0.5f, 3f, -3f);
                    }
                    if (drop && t >= landAt - fallDur)
                    {
                        if (!dummy.activeSelf) { dummy.SetActive(true); dummyBody.ResetAnim(); if (!dummyBody.Play("air")) dummyBody.Play("idle"); }
                        float u = Mathf.Clamp01((t - (landAt - fallDur)) / fallDur);
                        dummy.transform.position = ground + Vector3.up * (fallH * (1f - u * u));
                        dummy.transform.rotation = Quaternion.Euler(0f, f.Yaw * Mathf.Rad2Deg, 0f);
                        dummyBody.Tick();
                        if (Rnd.Chance(dt * 40f)) F.Burst(dummy.transform.position + Vector3.up * Rnd.Range(0.5f, 3.5f), 0x9ff8ffu, 2, 1.5f, 0.2f, 0.35f, 1f, 0f);
                    }
                    if (t >= landAt)
                    {
                        landed = true;
                        if (dummy != null) dummy.SetActive(false);
                        F.ShockRing(ground, 0x2ef2ffu, 7.5f, 0.55f);
                        F.ShockRing(ground, 0xffffffu, 4.5f, 0.35f);
                        F.GroundCracks(ground, 4.2f, 1.6f, 8);
                        F.Burst(ground + Vector3.up * 0.3f, 0xb89c74u, 16, 8f, 0.25f, 0.7f, 2.5f, 9f);
                        F.Burst(ground + Vector3.up * 1.2f, 0x2ef2ffu, 18, 9f, 0.2f, 0.6f, 2f, 0f);
                        CameraRig.I.AddShake(0.45f);
                        TriggerHitstop(0.04f);
                    }
                }
                yield return null;
            }
            Destroy(outer);
            Destroy(inner);
            if (dummy != null) dummy.SetActive(false);
        }

        // ---------------------------------------------------------------- tốp máy bay ném bom (thay video intro)
        sealed class Bomber
        {
            public Transform root, model, prop;
            public TrailRenderer smokeL, smokeR;
        }
        readonly List<Bomber> bomberPool = new List<Bomber>();
        readonly List<Bomber> flyingBombers = new List<Bomber>();
        static Material propBlurMat;
        public int BomberFlybyCount { get; private set; }

        const float BomberAltitude = 6.2f;   // cao hơn robot/khổng lồ, vẫn nằm phần trên giữa khung hình
        const float BomberSpeed = 16f;

        Bomber GetBomber()
        {
            foreach (var b in bomberPool) if (!b.root.gameObject.activeSelf) return b;
            var src = GameAssets.I.bomber;
            var nb = new Bomber { root = new GameObject("May_Bay_Nem_Bom").transform };
            nb.root.SetParent(transform, false);
            if (src != null)
            {
                nb.model = Instantiate(src, nb.root, false).transform;
                // mô hình gốc (sau khi nhập vào Unity): mũi hướng +X, sải cánh 3.8m → xoay mũi về +Z, phóng to cho rõ trên live
                nb.model.localRotation = Quaternion.Euler(0f, -90f, 0f);
                nb.model.localScale = Vector3.one * 1.2f;
                foreach (var c in nb.model.GetComponentsInChildren<Collider>()) Destroy(c);
            }
            else
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(body.GetComponent<Collider>());
                body.GetComponent<Renderer>().sharedMaterial = GameAssets.I.bomb;
                body.transform.SetParent(nb.root, false);
                body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                nb.model = body.transform;
            }
            // cánh quạt mờ đang quay: một đĩa trong suốt trước mũi (mô hình gốc liền một khối, không tách được cánh quạt)
            if (propBlurMat == null)
            {
                propBlurMat = new Material(GameAssets.I.shield);
                propBlurMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.30f));
            }
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(disc.GetComponent<Collider>());
            var dr = disc.GetComponent<Renderer>();
            dr.sharedMaterial = propBlurMat;
            dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            disc.transform.SetParent(nb.root, false);
            disc.transform.localPosition = new Vector3(0f, 0.03f, 1.62f);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            disc.transform.localScale = new Vector3(1.45f, 0.01f, 1.45f);
            nb.prop = disc.transform;
            nb.smokeL = MakeSmoke(nb.root, new Vector3(-2.2f, 0.25f, -0.2f));
            nb.smokeR = MakeSmoke(nb.root, new Vector3(2.2f, 0.25f, -0.2f));
            bomberPool.Add(nb);
            return nb;
        }

        static TrailRenderer MakeSmoke(Transform parent, Vector3 local)
        {
            var go = new GameObject("Khoi_Canh");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = GameAssets.I.smoke != null ? GameAssets.I.smoke : GameAssets.I.fx;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.time = 0.85f;
            tr.minVertexDistance = 0.25f;
            // đầu vệt nhỏ sát cánh, phình ra một chút rồi thon nhọn và mờ hẳn ở cuối (khói dạt dần)
            tr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.20f), new Keyframe(0.3f, 0.42f), new Keyframe(1f, 0.04f));
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.9f, 0.93f, 0.97f), 1f) },
                new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0.45f, 0.3f), new GradientAlphaKey(0.12f, 0.7f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            tr.emitting = false;
            return tr;
        }

        /// <summary>Tốp 3 máy bay xếp hình chữ V bay ngang qua đảo, ngang tâm đảo đúng lúc bom bắt đầu rơi (sau overTime giây).</summary>
        IEnumerator BomberFlyby(float overTime)
        {
            BomberFlybyCount++;
            // bay theo phương ngang màn hình (trục X), lệch nhẹ ngẫu nhiên; mỗi lượt đổi chiều ngẫu nhiên
            float side = Rnd.Chance(0.5f) ? 1f : -1f;
            float ang = Rnd.Range(-0.28f, 0.28f);
            var dir = new Vector3(Mathf.Cos(ang) * side, 0f, Mathf.Sin(ang));
            var right = new Vector3(dir.z, 0f, -dir.x);
            var center = new Vector3(0f, BomberAltitude, Rnd.Range(2.0f, 3.5f));
            Vector3[] offs = { Vector3.zero, -dir * 3.2f + right * 4.2f + Vector3.up * 0.6f, -dir * 3.2f - right * 4.2f + Vector3.up * 0.6f };
            float travel = 26f;   // từ khi xuất hiện tới tâm đảo
            float total = (travel * 2f) / BomberSpeed;
            // ngang tâm đảo ở giữa lúc 7 quả bom đang rơi (bom thả trong khoảng overTime .. overTime + 0.55s)
            float startT = overTime + 0.3f - travel / BomberSpeed;

            var group = new List<Bomber>(3);
            for (int i = 0; i < 3; i++)
            {
                var b = GetBomber();
                b.root.gameObject.SetActive(true);
                b.smokeL.Clear(); b.smokeR.Clear();
                group.Add(b);
                flyingBombers.Add(b);
            }
            if (startT > 0f) yield return new WaitForSeconds(startT);
            float t = Mathf.Max(0f, -startT);   // nếu tới muộn thì xuất phát gần hơn một chút (vẫn ngoài khung hình)
            float wob = Rnd.Range(0f, 10f);
            while (t < total)
            {
                float dt = Time.deltaTime;
                t += dt;
                for (int i = 0; i < group.Count; i++)
                {
                    var b = group[i];
                    float s = (t - travel / BomberSpeed) * BomberSpeed;   // < 0 trước tâm, > 0 sau tâm
                    var p = center + offs[i] + dir * s;
                    p.y += Mathf.Sin(Time.time * 2.4f + i * 1.7f + wob) * 0.25f;
                    b.root.position = p;
                    float roll = Mathf.Sin(Time.time * 1.8f + i * 2.3f + wob) * 7f;
                    b.root.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
                    b.prop.Rotate(0f, dt * 2200f, 0f, Space.Self);
                    bool emit = Mathf.Abs(s) < travel - 2f;
                    b.smokeL.emitting = emit; b.smokeR.emitting = emit;
                }
                yield return null;
            }
            foreach (var b in group) { b.smokeL.emitting = false; b.smokeR.emitting = false; b.root.gameObject.SetActive(false); flyingBombers.Remove(b); }
        }

        /// <summary>Vị trí bụng chiếc máy bay đang bay gần điểm rơi nhất (để bom rơi ra từ máy bay), null nếu không có máy bay nào.</summary>
        Vector3? BomberBellyNear(Vector3 target)
        {
            Bomber best = null;
            float bd = float.MaxValue;
            foreach (var b in flyingBombers)
            {
                var d = b.root.position - target; d.y = 0f;
                if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; best = b; }
            }
            if (best == null) return null;
            return best.root.position - Vector3.up * 0.7f;
        }

        // ---------------------------------------------------------------- mây giông & tia sét 3D (thay video intro)
        sealed class StormCloud
        {
            public Transform root;
            public Material mat;
        }
        sealed class Bolt
        {
            public Transform root, core, halo;
            public float life;
        }
        readonly List<StormCloud> cloudPool = new List<StormCloud>();
        readonly List<StormCloud> activeClouds = new List<StormCloud>();
        readonly List<Bolt> boltPool = new List<Bolt>();
        static Material boltCoreMat, boltHaloMat;
        static readonly Color CloudDark = new Color(0.30f, 0.32f, 0.40f);
        static readonly Color CloudFlash = new Color(0.52f, 0.58f, 0.74f);   // lóe xanh xám, không trắng hẳn để mây vẫn ra mây giông
        public int StormCount { get; private set; }
        const float CloudBottomY = 7.4f;

        StormCloud GetCloud()
        {
            foreach (var c in cloudPool) if (!c.root.gameObject.activeSelf) { c.root.gameObject.SetActive(true); return c; }
            var nc = new StormCloud { root = new GameObject("May_Giong").transform };
            nc.root.SetParent(transform, false);
            nc.mat = new Material(GameAssets.I.bomb);
            nc.mat.SetColor("_BaseColor", CloudDark);
            nc.mat.SetFloat("_Smoothness", 0.05f);
            nc.mat.EnableKeyword("_EMISSION");
            nc.mat.SetColor("_EmissionColor", Color.black);
            var src = GameAssets.I.stormCloud;
            Transform model;
            if (src != null) model = Instantiate(src, nc.root, false).transform;
            else
            {
                model = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
                Destroy(model.GetComponent<Collider>());
                model.SetParent(nc.root, false);
                model.localScale = new Vector3(530f, 200f, 190f);
            }
            // mô hình gốc rộng 530 đơn vị, gốc ở đáy mây → thu về rộng khoảng 1 m mỗi đơn vị scale của root
            model.localScale = Vector3.Scale(model.localScale, Vector3.one / 530f);
            foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = nc.mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            cloudPool.Add(nc);
            return nc;
        }

        Bolt GetBolt()
        {
            foreach (var b in boltPool) if (!b.root.gameObject.activeSelf) { b.root.gameObject.SetActive(true); return b; }
            if (boltCoreMat == null)
            {
                boltCoreMat = new Material(GameAssets.I.fx);
                boltCoreMat.SetColor("_BaseColor", new Color(1f, 0.93f, 0.35f));
                boltHaloMat = new Material(GameAssets.I.shield);
                boltHaloMat.SetColor("_BaseColor", new Color(1f, 0.85f, 0.25f, 0.28f));
            }
            var nb = new Bolt { root = new GameObject("Tia_Set").transform };
            nb.root.SetParent(transform, false);
            nb.core = MakeBoltMesh(nb.root, boltCoreMat, 1f);
            nb.halo = MakeBoltMesh(nb.root, boltHaloMat, 1.18f);
            boltPool.Add(nb);
            return nb;
        }

        static Transform MakeBoltMesh(Transform parent, Material m, float widen)
        {
            var src = GameAssets.I.lightningBolt;
            Transform t;
            if (src != null) t = Instantiate(src, parent, false).transform;
            else
            {
                t = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                Destroy(t.GetComponent<Collider>());
                t.SetParent(parent, false);
                t.localScale = new Vector3(0.38f, 0.96f, 0.19f);
            }
            // mô hình gốc cao 0.96, tâm ở giữa → root có scale (rộng, cao) tính theo mét
            t.localScale = new Vector3(t.localScale.x * widen / 0.38f, t.localScale.y / 0.96f, t.localScale.z * widen / 0.38f);
            foreach (var c in t.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return t;
        }

        /// <summary>Phóng một tia sét vàng 3D từ đáy mây xuống điểm ground, chớp vài nhịp rồi tắt.</summary>
        void StrikeBolt(Vector3 ground, float topY)
        {
            var b = GetBolt();
            float h = Mathf.Max(2f, topY - ground.y);
            b.root.position = new Vector3(ground.x, ground.y + h * 0.5f, ground.z);
            // mặt phẳng tia sét luôn quay về phía máy quay, lật trái/phải ngẫu nhiên cho đỡ giống nhau
            var cam = Camera.main != null ? Camera.main.transform.position : new Vector3(0f, 20f, 25f);
            var toCam = cam - b.root.position; toCam.y = 0f;
            b.root.rotation = Quaternion.LookRotation(toCam.sqrMagnitude > 0.01f ? toCam : Vector3.back, Vector3.up);
            // giữ gần tỉ lệ gốc (cao : rộng ≈ 2.5) để tia sét vẫn rõ dáng răng cưa, kiểu hoạt hình
            float w = h / Rnd.Range(3.4f, 3.9f) * (Rnd.Chance(0.5f) ? 1f : -1f);
            b.root.localScale = new Vector3(w, h, Mathf.Abs(w));
            b.life = 0.32f;
            StartCoroutine(BoltFlicker(b));
            // mây gần nhất lóe sáng
            StormCloud near = null; float bd = float.MaxValue;
            foreach (var c in activeClouds) { float d = (c.root.position - ground).sqrMagnitude; if (d < bd) { bd = d; near = c; } }
            if (near != null) StartCoroutine(CloudFlashOnce(near));
        }

        IEnumerator BoltFlicker(Bolt b)
        {
            float t = 0f;
            while (t < b.life)
            {
                t += Time.deltaTime;
                // chớp tắt nhanh 2 nhịp rồi mờ dần (nhịp tắt ngắn)
                bool on = t < 0.08f || (t > 0.11f && t < 0.2f) || t > 0.23f;
                b.core.gameObject.SetActive(on);
                b.halo.gameObject.SetActive(on);
                float k = t > 0.23f ? 1f - (t - 0.23f) / (b.life - 0.23f) : 1f;
                var s = b.root.localScale;
                b.root.localScale = new Vector3(Mathf.Sign(s.x) * Mathf.Max(0.05f, Mathf.Abs(s.x) * (t > 0.23f ? 0.9f : 1f)), s.y, s.z * (t > 0.23f ? 0.9f : 1f));
                if (k <= 0f) break;
                yield return null;
            }
            b.core.gameObject.SetActive(true); b.halo.gameObject.SetActive(true);
            b.root.gameObject.SetActive(false);
        }

        IEnumerator CloudFlashOnce(StormCloud c)
        {
            c.mat.SetColor("_BaseColor", CloudFlash);
            c.mat.SetColor("_EmissionColor", new Color(0.18f, 0.24f, 0.4f));
            yield return new WaitForSeconds(0.06f);
            c.mat.SetColor("_BaseColor", CloudDark);
            c.mat.SetColor("_EmissionColor", Color.black);
        }

        /// <summary>3 đám mây giông xám đen sà xuống phủ trên đảo trước khi sét đánh, ở lại suốt trận sét rồi bay lên tan đi.</summary>
        IEnumerator StormClouds(float strikeAt, int bolts)
        {
            StormCount++;
            float barrage = 0.11f * bolts + 0.5f;
            // vị trí: 1 đám lớn giữa phía sau đảo, 2 đám nhỏ hai bên (để không che người đang đánh nhau ở giữa khung hình)
            var spots = new[]
            {
                (pos: new Vector3(Rnd.Range(-1f, 1f), CloudBottomY + 0.4f, -0.5f), w: 11f),
                (pos: new Vector3(-7.2f, CloudBottomY - 0.3f, 2.0f), w: 8f),
                (pos: new Vector3(7.2f, CloudBottomY - 0.1f, 1.5f), w: 8.5f),
            };
            var group = new List<StormCloud>();
            foreach (var s in spots)
            {
                var c = GetCloud();
                c.mat.SetColor("_BaseColor", CloudDark);
                c.mat.SetColor("_EmissionColor", Color.black);
                c.root.rotation = Quaternion.Euler(0f, Rnd.Range(-20f, 20f) + (Rnd.Chance(0.5f) ? 180f : 0f), 0f);
                group.Add(c);
                activeClouds.Add(c);
            }
            // sà xuống + phồng to trong strikeAt giây
            float t = 0f, inDur = Mathf.Max(0.3f, strikeAt * 0.85f);
            while (t < inDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / inDur), e = 1f - (1f - u) * (1f - u) * (1f - u);
                for (int i = 0; i < group.Count; i++)
                {
                    group[i].root.position = spots[i].pos + Vector3.up * (7f * (1f - e));
                    group[i].root.localScale = Vector3.one * (spots[i].w * Mathf.Lerp(0.2f, 1f, e));
                }
                yield return null;
            }
            // ở lại, trôi nhẹ trong lúc sét đánh
            t = 0f;
            float hold = (strikeAt - inDur) + barrage;
            while (t < hold)
            {
                t += Time.deltaTime;
                for (int i = 0; i < group.Count; i++)
                {
                    group[i].root.position = spots[i].pos + new Vector3(Mathf.Sin(Time.time * 0.9f + i) * 0.25f, Mathf.Sin(Time.time * 1.7f + i * 2f) * 0.12f, 0f);
                    group[i].root.localScale = Vector3.one * spots[i].w;
                }
                if (Rnd.Chance(Time.deltaTime * 2.5f)) StartCoroutine(CloudFlashOnce(Rnd.Pick(group)));   // chớp lóe lẻ tẻ trong mây
                yield return null;
            }
            // bay lên, thu nhỏ rồi biến mất
            t = 0f;
            const float outDur = 0.6f;
            var from = group.Select(c => c.root.position).ToList();
            while (t < outDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / outDur);
                for (int i = 0; i < group.Count; i++)
                {
                    group[i].root.position = from[i] + Vector3.up * (6f * u * u);
                    group[i].root.localScale = Vector3.one * (spots[i].w * Mathf.Lerp(1f, 0.15f, u * u));
                }
                yield return null;
            }
            foreach (var c in group) { activeClouds.Remove(c); c.root.gameObject.SetActive(false); }
        }

        // Bão tuyết & 7 cột băng 3D phủ khắp toàn bộ sân đấu khi đóng băng cả đảo
        IEnumerator FreezeArenaVfx(Vector3 center)
        {
            var islandCenter = new Vector3(0f, Island.I != null ? (Island.I.GroundAt(0f, 0f) ?? 0f) : 0f, 0f);
            F.ShockRing(islandCenter, 0xbfefff, 13.8f, 0.85f);
            F.ShockRing(islandCenter, 0x7be8ff, 9.8f, 0.70f);
            F.ShockRing(center, 0xe8faff, 6.2f, 0.55f);
            CameraRig.I.AddShake(0.18f);   // rung nhẹ: thần băng, bông tuyết không rung thêm để còn nhìn rõ

            var spires = new List<GameObject>(7);
            float ringR = Island.I != null ? Island.I.radius * 0.62f : 7.4f;
            float baseAng = Random.value * Mathf.PI * 2f;

            for (int i = 0; i < 7; i++)
            {
                Vector3 p;
                if (i == 0)
                {
                    p = islandCenter;
                }
                else
                {
                    float a = baseAng + (i - 1) * (Mathf.PI * 2f / 6f);
                    float x = Mathf.Cos(a) * ringR;
                    float z = Mathf.Sin(a) * ringR;
                    float gy = Island.I != null ? (Island.I.GroundAt(x, z) ?? 0f) : 0f;
                    p = new Vector3(x, gy, z);
                }

                F.PlaySprite("frost_nova", p + Vector3.up * 1.6f, i == 0 ? 8.2f : 5.6f, 1.6f);
                F.Burst(p + Vector3.up * 1.1f, 0xbfefff, 14, 7.5f, 0.22f, 0.95f, 2f);

                // Cụm pha lê băng mọc lên phủ rộng mặt sân rồi tự vỡ sau 2.4s
                spires.Add(SpawnCrystal(p, i == 0 ? 3.6f : Rnd.Range(2.3f, 3.0f), BreathDelay(p) + Rnd.Range(0f, 0.12f)));
            }

            // Bọc quanh từng người bị đóng băng: 3 cụm pha lê, đứng tới khi người đó tan băng
            foreach (var t in All)
                if (t.Alive && t.IsFrozen && !t.FistFrozen) StartCoroutine(EncaseFrozen(t));

            yield return new WaitForSeconds(2.4f);
            foreach (var sp in spires) ShatterCrystal(sp);
        }

        // ---------------------------------------------------------------- quái Orc đập chùy (thay video dậm đất)
        GameObject orcGo;
        Animation orcAnim;
        public int OrcSlamCount { get; private set; }

        static string ClipOf(Animation a, params string[] keys)
        {
            if (a == null) return null;
            foreach (var k in keys)
                foreach (AnimationState st in a)
                    if (st.name.EndsWith("|" + k) || st.name == k) return st.name;
            return null;
        }

        static void PlayClip(Animation a, string clip, float fade, bool loop, float speed = 1f)
        {
            if (a == null || clip == null) return;
            a[clip].wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            a[clip].speed = speed;
            a.CrossFade(clip, fade);
        }

        /// <summary>
        /// Quái Orc khổng lồ cầm chùy (Quaternius, CC0) trồi lên ở mép trái màn hình, gầm lên, nhảy vọt rồi nện chùy xuống đất
        /// đúng lúc người tặng dậm đất (impactAt giây) — đất nứt, đá bắn, vòng sóng; xong chìm xuống đất.
        /// </summary>
        IEnumerator OrcSlam(float impactAt)
        {
            OrcSlamCount++;
            float R = Island.I != null ? Island.I.radius : 12f;
            float x0 = R * 0.68f, z0 = 1.6f;   // +x là bên trái màn hình (đối diện chỗ phù thủy băng)
            float gy = Island.I != null ? (Island.I.GroundAt(x0, z0) ?? 0f) : 0f;
            var basePos = new Vector3(x0, gy, z0);
            const float height = 5.8f;
            if (orcGo == null)
            {
                orcGo = new GameObject("Quai_Orc_Dap_Chuy");
                orcGo.transform.SetParent(transform, false);
                if (GameAssets.I.earthOrc != null)
                {
                    var model = Instantiate(GameAssets.I.earthOrc, orcGo.transform, false);
                    foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
                    orcAnim = model.GetComponentInChildren<Animation>();
                    var rs = model.GetComponentsInChildren<Renderer>();
                    foreach (var r in rs)
                    {
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                        if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
                    }
                    var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                    float k = height / Mathf.Max(0.01f, bb.size.y);
                    model.transform.localScale *= k;
                    model.transform.localPosition = new Vector3(0f, -(bb.min.y - orcGo.transform.position.y) * k, 0f);
                }
            }
            var go = orcGo;
            go.SetActive(true);
            var faceDir = new Vector3(-0.85f, 0f, 0.53f).normalized;   // nhìn vào giữa đảo, chếch về camera
            go.transform.rotation = Quaternion.LookRotation(faceDir);
            string idle = ClipOf(orcAnim, "Idle");
            string roar = ClipOf(orcAnim, "Yes", "Wave");
            string jump = ClipOf(orcAnim, "Jump_Idle", "Jump");
            string land = ClipOf(orcAnim, "Weapon", "Punch", "Jump_Land");
            PlayClip(orcAnim, roar ?? idle, 0f, true);
            F.ShockRing(basePos, 0xb89c74u, 5.5f, 0.5f);
            F.Burst(basePos + Vector3.up * 0.4f, 0xb89c74u, 22, 7f, 0.28f, 0.7f, 4f, 9f);

            const float riseDur = 0.32f, hopDur = 0.45f, hopH = 2.6f, sinkAfter = 0.75f, sinkDur = 0.4f;
            float t = 0f;
            bool hopping = false, smashed = false;
            while (t < impactAt + sinkAfter + sinkDur)
            {
                float dt = Time.deltaTime;
                t += dt;
                float y;
                if (t < riseDur) y = -height * Mathf.Pow(1f - t / riseDur, 3f);                 // trồi lên
                else if (t < impactAt - hopDur) y = 0f;
                else if (t < impactAt)
                {
                    if (!hopping) { hopping = true; PlayClip(orcAnim, jump, 0.08f, true); }
                    float u = (t - (impactAt - hopDur)) / hopDur;
                    y = hopH * 4f * u * (1f - u);                                                   // vọt lên rồi rơi
                    if (u > 0.55f && land != null && orcAnim != null && !orcAnim.IsPlaying(land))
                        PlayClip(orcAnim, land, 0.06f, false, 1.6f);                                  // giơ chùy nện xuống
                }
                else if (t < impactAt + sinkAfter) y = 0f;
                else y = -height * Mathf.SmoothStep(0f, 1f, (t - impactAt - sinkAfter) / sinkDur);  // chìm xuống
                go.transform.position = basePos + Vector3.up * y;

                if (!smashed && t >= impactAt)
                {
                    smashed = true;
                    var hit = basePos + faceDir * 2.4f;
                    F.ShockRing(hit, 0xffa820u, 7.5f, 0.5f);
                    F.ShockRing(basePos, 0xfff1d6u, 4.5f, 0.35f);
                    F.GroundCracks(hit, 5.5f, 2.2f, 9);
                    F.PlaySprite("ground_slam", hit + Vector3.up * 1.6f, 6.2f, 1.65f);
                    F.Burst(hit + Vector3.up * 0.4f, 0xb89c74u, 26, 9.5f, 0.32f, 0.8f, 6f, 9f);   // đá vụn bắn tung
                    F.Burst(hit + Vector3.up * 0.4f, 0x8a7a66u, 14, 7f, 0.45f, 0.9f, 4f, 10f);
                }
                yield return null;
            }
            go.SetActive(false);
        }

        // ---------------------------------------------------------------- thần băng phả hơi (thay video đóng băng)
        GameObject wizardGo;
        Animation wizardAnim;
        readonly List<Material> wizardMats = new List<Material>();
        float breathFromX = float.NaN;   // x của thần băng lúc phả hơi: pha lê mọc dần theo luồng hơi từ đó sang
        public int IceWizardCount { get; private set; }

        Transform staffTip;
        bool staffUpright;   // đầu quyền trượng (cụm pha lê): tỏa tuyết khi niệm phép

        /// <summary>Tô lại màu tuyết theo tên vật liệu (mẫu Quaternius dùng màu phẳng, không texture).</summary>
        static void SnowRecolor(Material m)
        {
            string n = m.name.ToLowerInvariant();
            Color c;
            if (n.StartsWith("skin")) c = new Color(1f, 0.9f, 0.86f);                                  // da sáng lạnh
            else if (n.StartsWith("white") || n.StartsWith("lightbrown")) c = new Color(0.96f, 0.99f, 1f);   // trắng tuyết
            else if (n.StartsWith("black") || n.StartsWith("metal_dark")) c = new Color(0.22f, 0.42f, 0.70f); // xanh băng đậm
            else if (n.StartsWith("gold") || n.StartsWith("metal")) c = new Color(0.72f, 0.90f, 1f);        // bạc ánh băng
            else c = new Color(0.52f, 0.78f, 0.98f);                                                    // còn lại (nâu): xanh băng
            if (m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", c);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            m.EnableKeyword("_EMISSION");
        }

        /// <summary>Quyền trượng to (gậy CC0 tô trắng băng + cụm pha lê băng phát sáng trên đỉnh) gắn đúng chỗ thanh kiếm cũ trong tay.</summary>
        void AttachIceStaff(Transform sword, float bodyH)
        {
            var mf = sword.GetComponent<MeshFilter>();
            var mb = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds : new Bounds(Vector3.up * 0.5f, new Vector3(0.1f, 1f, 0.1f));
            // trục lưỡi kiếm = cạnh dài nhất của mesh, chiều hướng về phía lưỡi (xa chuôi)
            Vector3 ext = mb.extents, axis;
            if (ext.y >= ext.x && ext.y >= ext.z) axis = Vector3.up * Mathf.Sign(mb.center.y == 0f ? 1f : mb.center.y);
            else if (ext.z >= ext.x) axis = Vector3.forward * Mathf.Sign(mb.center.z == 0f ? 1f : mb.center.z);
            else axis = Vector3.right * Mathf.Sign(mb.center.x == 0f ? 1f : mb.center.x);

            var root = new GameObject("Quyen_Truong").transform;
            // dựng gậy ở gốc tọa độ, chuẩn hóa dài 1 m dọc trục +Y, chỗ cầm (32% từ dưới lên) ở gốc
            var staff = new GameObject("Gay").transform;
            staff.SetParent(root, false);
            var mat = new Material(GameAssets.I.bomb);
            mat.SetColor("_BaseColor", new Color(0.30f, 0.55f, 0.88f));   // xanh băng đậm cho nổi trên nền trời sáng
            mat.SetFloat("_Smoothness", 0.7f);
            Transform m;
            if (GameAssets.I.iceStaff != null) m = Instantiate(GameAssets.I.iceStaff, staff, false).transform;
            else { m = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform; m.SetParent(staff, false); m.localScale = new Vector3(0.05f, 0.5f, 0.05f); }
            foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
            var rs = m.GetComponentsInChildren<Renderer>();
            foreach (var r in rs) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
            var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
            float k = 1f / Mathf.Max(0.0001f, bb.size.y);
            m.localScale *= k;
            m.localPosition = new Vector3(-bb.center.x, -(bb.min.y + bb.size.y * 0.32f), -bb.center.z) * k;
            staff.localScale = new Vector3(2.6f, 1f, 2.6f);   // gậy to bản hơn cho ra quyền trượng
            // cụm pha lê băng phát sáng trên đỉnh
            var tip = new GameObject("Dau_Truong").transform;
            tip.SetParent(root, false);
            tip.localPosition = Vector3.up * 0.58f;
            if (GameAssets.I.iceCrystal != null)
            {
                var cr = Instantiate(GameAssets.I.iceCrystal, tip, false).transform;
                foreach (var c in cr.GetComponentsInChildren<Collider>()) Destroy(c);
                var crs = cr.GetComponentsInChildren<Renderer>();
                var cm = new Material(GameAssets.I.bomb);
                cm.SetColor("_BaseColor", new Color(0.6f, 0.9f, 1f));
                cm.SetFloat("_Smoothness", 0.9f);
                cm.EnableKeyword("_EMISSION");
                cm.SetColor("_EmissionColor", new Color(0.25f, 0.7f, 1f) * 1.4f);
                foreach (var r in crs) { r.sharedMaterial = cm; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                var cb = crs[0].bounds; foreach (var r in crs) cb.Encapsulate(r.bounds);
                float ck = 0.42f / Mathf.Max(0.0001f, cb.size.y);
                cr.localScale *= ck;
                cr.localPosition = new Vector3(-cb.center.x, -cb.min.y, -cb.center.z) * ck;
            }
            staffTip = tip;
            // gắn vào tay thay kiếm: cùng chỗ, trục gậy theo trục lưỡi kiếm; dài ~60% chiều cao người
            root.SetParent(sword.parent, false);
            root.localPosition = sword.localPosition;
            // kiếm chĩa lưỡi xuống khi tay buông → gậy dựng ngược lại: đầu pha lê vươn lên trên đầu người
            root.localRotation = sword.localRotation * Quaternion.FromToRotation(Vector3.up, -axis);
            float parentScale = Mathf.Max(0.0001f, sword.parent.lossyScale.y);
            root.localScale = Vector3.one * (bodyH * 0.6f / parentScale);
        }

        /// <summary>Trễ mọc pha lê ở p theo luồng hơi quét ngang đảo từ chỗ thần băng (0 → 0.45s).</summary>
        float BreathDelay(Vector3 p)
        {
            if (float.IsNaN(breathFromX)) return Rnd.Range(0f, 0.25f);
            float r = Island.I != null ? Island.I.radius : 12f;
            return Mathf.Clamp01((p.x - breathFromX) / (r * 1.8f)) * 0.45f;
        }

        string WizardClip(params string[] keys)
        {
            if (wizardAnim == null) return null;
            foreach (var k in keys)
                foreach (AnimationState st in wizardAnim)
                    if (st.name.EndsWith("|" + k) || st.name == k) return st.name;
            return null;
        }

        void WizardPlay(string clip, float fade = 0.15f, bool loop = false)
        {
            if (clip == null || wizardAnim == null) return;
            wizardAnim[clip].wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            wizardAnim.CrossFade(clip, fade);
        }

        /// <summary>
        /// Nữ pháp sư băng (Quaternius "Hooded Adventurer", CC0, tô lại màu tuyết, cầm quyền trượng băng) cao ~5.6m trồi lên ở mép trái đảo, niệm phép,
        /// đúng lúc đóng băng (at giây) phả luồng hơi lạnh quét ngang đảo rồi chìm xuống đất biến mất.
        /// </summary>
        IEnumerator IceWizardBreath(float at)
        {
            IceWizardCount++;
            float R = Island.I != null ? Island.I.radius : 12f;
            float x0 = -R * 0.78f, z0 = 0.2f;
            float gy = Island.I != null ? (Island.I.GroundAt(x0, z0) ?? 0f) : 0f;
            var basePos = new Vector3(x0, gy, z0);
            const float height = 5.6f;
            if (wizardGo == null)
            {
                wizardGo = new GameObject("Phu_Thuy_Bang");
                wizardGo.transform.SetParent(transform, false);
                if (GameAssets.I.iceWizard != null)
                {
                    var model = Instantiate(GameAssets.I.iceWizard, wizardGo.transform, false);
                    foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
                    wizardAnim = model.GetComponentInChildren<Animation>();
                    Renderer sword = null;
                    var rs = new List<Renderer>();
                    foreach (var r in model.GetComponentsInChildren<Renderer>())
                    {
                        if (r.name.Contains("Sword")) { sword = r; r.enabled = false; continue; }   // bỏ kiếm, thay bằng quyền trượng
                        rs.Add(r);
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                        if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
                        var mats = r.materials;   // bản riêng để tô màu tuyết
                        foreach (var m in mats) { SnowRecolor(m); wizardMats.Add(m); }
                        r.materials = mats;
                    }
                    // chuẩn hóa chiều cao: đo lúc đứng ở gốc tọa độ
                    var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                    float k = height / Mathf.Max(0.01f, bb.size.y);
                    model.transform.localScale *= k;
                    model.transform.localPosition = new Vector3(0f, -(bb.min.y - wizardGo.transform.position.y) * k, 0f);
                    if (sword != null) AttachIceStaff(sword.transform, height);
                }
            }
            var go = wizardGo;
            go.SetActive(true);
            // mô hình gốc quay mặt về -Z: xoay để mặt nhìn vào giữa đảo, chếch về phía camera cho thấy mặt
            var faceDir = new Vector3(0.85f, 0f, 0.53f).normalized;
            go.transform.rotation = Quaternion.LookRotation(faceDir);   // mẫu Hooded Adventurer quay mặt về +Z
            breathFromX = x0;
            string idle = WizardClip("Idle", "Idle_Neutral");   // tay buông, quyền trượng dựng đứng
            string cast = WizardClip("Sword_Slash", "Interact");   // vung quyền trượng niệm phép
            WizardPlay(idle, 0f, true);
            if (!staffUpright && staffTip != null && wizardAnim != null)
            {
                // lần đầu: lấy tư thế đứng, xoay gậy trong tay cho dựng thẳng đứng (sau đó gậy theo tay khi vung)
                wizardAnim.Sample();
                var st = staffTip.parent;
                st.rotation = Quaternion.FromToRotation(st.up, Vector3.up) * st.rotation;
                staffUpright = true;
            }
            F.ShockRing(basePos, 0xbfefffu, 5.5f, 0.5f);
            F.Burst(basePos + Vector3.up * 0.5f, 0xe8faffu, 22, 7f, 0.26f, 0.7f, 4f, 3f);

            const float riseDur = 0.32f, breathStart = 0.45f, breathEnd = 0.55f, sinkDur = 0.4f;
            float t = 0f, puffTick = 0f;
            bool casting = false;
            var dir = new Vector3(1f, -0.34f, 0.05f).normalized;   // luồng hơi chếch xuống, quét ngang qua đảo
            float span = R * 1.9f;
            while (t < at + breathEnd + sinkDur)
            {
                float dt = Time.deltaTime;
                t += dt;
                // trồi lên từ đất (vọt quá chút rồi về), cuối cùng chìm xuống
                float rise = Mathf.Clamp01(t / riseDur);
                float y = -height * (1f - (1f - Mathf.Pow(1f - rise, 3f)));
                if (t > at + breathEnd) y = -height * Mathf.SmoothStep(0f, 1f, (t - at - breathEnd) / sinkDur);
                go.transform.position = basePos + Vector3.up * y;
                float glow = t < at ? Mathf.Lerp(0.15f, 0.45f, t / at) : Mathf.Lerp(0.55f, 0.15f, Mathf.Clamp01((t - at) / breathEnd));
                foreach (var m in wizardMats)
                {
                    var e = new Color(0.05f, 0.11f, 0.16f) * glow;   // ánh lạnh rất nhẹ, không nhuộm xanh cả mặt
                    if (m.HasProperty("emissiveFactor")) m.SetColor("emissiveFactor", e);
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", e);
                }
                if (!casting && t >= at - breathStart) { casting = true; WizardPlay(cast, 0.12f); }
                if (staffTip != null && t >= at - breathStart && t <= at + breathEnd && Rnd.Chance(dt * 30f))
                    F.Burst(staffTip.position + Vector3.up * 0.4f, 0xbfefffu, 3, 3f, 0.2f, 0.45f, 1f, -1f);

                // luồng hơi: từ miệng phả ra, đầu luồng lan dần sang phải
                if (t >= at - breathStart * 0.4f && t <= at + breathEnd)
                {
                    var mouth = go.transform.position + Vector3.up * height * 0.86f + faceDir * 0.5f;
                    float front = Mathf.Clamp01((t - (at - breathStart * 0.4f)) / (breathStart * 0.4f + 0.35f)) * span;
                    if ((puffTick -= dt) <= 0f)
                    {
                        puffTick = 0.025f;
                        // luồng hơi = đám hạt tuyết trắng xanh loe rộng dần (hình nón), không dùng tia cứng
                        for (int i = 0; i < 9; i++)
                        {
                            float d = Random.value * front;
                            var side = new Vector3(Rnd.Range(-1f, 1f), Rnd.Range(-0.6f, 0.6f), Rnd.Range(-1f, 1f)) * (0.15f + d * 0.2f);
                            uint col = Random.value < 0.6f ? 0xf2fcffu : 0xa8ecffu;
                            F.Burst(mouth + dir * d + side, col, 2, 1.2f + d * 0.12f, 0.32f + d * 0.05f, 0.55f, 0.2f, -0.4f);
                        }
                        F.Burst(mouth, 0xffffffu, 3, 3f, 0.3f, 0.3f, 0f, 0f);
                    }
                }
                yield return null;
            }
            go.SetActive(false);
            breathFromX = float.NaN;
        }

        // ---------------------------------------------------------------- pha lê băng + bông tuyết (thay video đóng băng)
        readonly List<GameObject> crystalPool = new List<GameObject>();
        static Material crystalMat, snowflakeMat;
        GameObject snowflakeGo;
        public int SnowflakeCount { get; private set; }

        /// <summary>Cụm pha lê cao h mét mọc từ đất ở p trong 0.22s (trễ delay giây). Mô hình CC0 iPoly3D.</summary>
        GameObject SpawnCrystal(Vector3 p, float h, float delay)
        {
            GameObject go = null;
            foreach (var c in crystalPool) if (!c.activeSelf) { go = c; break; }
            if (go == null)
            {
                if (crystalMat == null)
                {
                    crystalMat = new Material(GameAssets.I.bomb);
                    crystalMat.SetColor("_BaseColor", new Color(0.55f, 0.86f, 1f));
                    crystalMat.SetFloat("_Smoothness", 0.85f);
                    crystalMat.EnableKeyword("_EMISSION");
                    crystalMat.SetColor("_EmissionColor", new Color(0.10f, 0.32f, 0.48f));
                }
                go = new GameObject("Pha_Le_Bang");
                go.transform.SetParent(transform, false);
                Transform model;
                if (GameAssets.I.iceCrystal != null) model = Instantiate(GameAssets.I.iceCrystal, go.transform, false).transform;
                else
                {
                    model = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                    model.SetParent(go.transform, false);
                    model.localScale = new Vector3(0.3f, 1f, 0.3f);
                    model.localPosition = Vector3.up * 0.5f;
                }
                foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
                var rs = model.GetComponentsInChildren<Renderer>();
                foreach (var r in rs) { r.sharedMaterial = crystalMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
                // chuẩn hóa: cao đúng 1 m, đáy ở y=0, tâm ở giữa (go đang ở gốc tọa độ, scale 1)
                var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                float k = 1f / Mathf.Max(0.001f, bb.size.y);
                model.localScale *= k;
                var o = bb.center - go.transform.position;
                model.localPosition -= new Vector3(o.x, bb.min.y - go.transform.position.y, o.z) * k;
                crystalPool.Add(go);
            }
            go.SetActive(true);
            go.transform.position = p;
            go.transform.rotation = Quaternion.Euler(Rnd.Range(-10f, 10f), Rnd.Range(0f, 360f), Rnd.Range(-10f, 10f));
            go.transform.localScale = Vector3.zero;
            StartCoroutine(GrowCrystal(go, h, delay));
            return go;
        }

        IEnumerator GrowCrystal(GameObject go, float h, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (!go.activeSelf) yield break;
            F.Burst(go.transform.position + Vector3.up * 0.3f, 0xe8faffu, 6, 4f, 0.16f, 0.4f, 2f, 2f);
            for (float t = 0f; t < 0.22f && go.activeSelf; t += Time.deltaTime)
            {
                float u = t / 0.22f;
                float over = 1f + Mathf.Sin(u * Mathf.PI) * 0.18f;   // vọt quá một chút rồi về
                go.transform.localScale = new Vector3(h * 0.9f, h * u * over, h * 0.9f);
                yield return null;
            }
            if (go.activeSelf) go.transform.localScale = new Vector3(h * 0.9f, h, h * 0.9f);
        }

        void ShatterCrystal(GameObject go)
        {
            if (go == null || !go.activeSelf) return;
            float h = go.transform.localScale.y;
            F.Burst(go.transform.position + Vector3.up * h * 0.5f, 0xbfefffu, 10, 5.5f, 0.18f, 0.5f, 2f);
            go.SetActive(false);
        }

        IEnumerator EncaseFrozen(Fighter t)
        {
            var list = new List<GameObject>(3);
            float a0 = Random.value * 360f;
            for (int i = 0; i < 3; i++)
            {
                float a = (a0 + i * 120f) * Mathf.Deg2Rad;
                var p = t.Pos + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.65f;
                list.Add(SpawnCrystal(p, Rnd.Range(1.2f, 1.7f), BreathDelay(p) + i * 0.06f));
            }
            while (t.Alive && t.IsFrozen) yield return null;
            foreach (var c in list) ShatterCrystal(c);
        }

        /// <summary>
        /// Bông tuyết khổng lồ (mô hình CC0 Quaternius) hiện trên trời giữa đảo, quay tít, sáng dần; đúng lúc đóng băng (at giây)
        /// thì lóe trắng, phóng tia lạnh xuống khắp đảo rồi xoay nhanh thu nhỏ biến mất.
        /// </summary>
        IEnumerator SnowflakeSky(float at)
        {
            SnowflakeCount++;
            if (snowflakeGo == null)
            {
                snowflakeMat = new Material(GameAssets.I.bomb);
                snowflakeMat.SetFloat("_Smoothness", 0.6f);
                snowflakeMat.EnableKeyword("_EMISSION");
                snowflakeGo = new GameObject("Bong_Tuyet_Khong_Lo");
                snowflakeGo.transform.SetParent(transform, false);
                Transform model;
                if (GameAssets.I.snowflake != null) model = Instantiate(GameAssets.I.snowflake, snowflakeGo.transform, false).transform;
                else
                {
                    model = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
                    model.SetParent(snowflakeGo.transform, false);
                    model.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    model.localScale = new Vector3(1f, 0.02f, 1f);
                }
                foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
                var rs = model.GetComponentsInChildren<Renderer>();
                foreach (var r in rs) { r.sharedMaterial = snowflakeMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                // nếu bông tuyết đang nằm ngang (mỏng theo trục Y) thì dựng đứng lên cho mặt hướng theo trục Z
                var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                if (bb.size.y < Mathf.Max(bb.size.x, bb.size.z) * 0.3f)
                {
                    model.localRotation = Quaternion.Euler(90f, 0f, 0f) * model.localRotation;
                    model.localPosition = Quaternion.Euler(90f, 0f, 0f) * model.localPosition;
                    bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                }
                // chuẩn hóa: rộng 1 m, tâm ở gốc
                float k = 1f / Mathf.Max(0.001f, Mathf.Max(bb.size.x, bb.size.y));
                model.localScale *= k;
                model.localPosition = (model.localPosition - (bb.center - snowflakeGo.transform.position)) * k;
            }
            var go = snowflakeGo;
            go.SetActive(true);
            float gy = Island.I != null ? (Island.I.GroundAt(0f, 0f) ?? 0f) : 0f;
            var center = new Vector3(0f, gy + 7.0f, 0.6f);
            var cam = Camera.main != null ? Camera.main.transform : null;
            var baseCol = new Color(0.30f, 0.72f, 1f);
            float t = 0f, spin = 0f, snowTick = 0f;
            const float outDur = 0.55f, fullSize = 6.5f;
            bool burst = false;
            while (t < at + outDur)
            {
                float dt = Time.deltaTime;
                t += dt;
                float size, glow;
                if (t < at)
                {
                    float u = t / at;
                    size = fullSize * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 1.6f));
                    glow = 0.15f + u * 0.45f + Mathf.Sin(t * 30f) * 0.06f;
                    spin += dt * Mathf.Lerp(90f, 420f, u);
                    if ((snowTick -= dt) <= 0f)
                    {
                        snowTick = 0.07f;
                        var edge = center + Quaternion.Euler(0f, 0f, Random.value * 360f) * Vector3.up * size * 0.5f;
                        F.Burst(edge, 0xe8faffu, 2, 2f, 0.16f, 0.5f, 1f, -2f);   // tuyết rơi lả tả từ mép bông tuyết
                    }
                }
                else
                {
                    float u = Mathf.Clamp01((t - at) / outDur);
                    size = fullSize * (1f + u * 0.35f) * (1f - u * u);
                    glow = Mathf.Lerp(1.3f, 0.3f, u);
                    spin += dt * 900f;
                    if (!burst)
                    {
                        // đúng lúc đóng băng: lóe sáng (luồng hơi lạnh do thần băng phả)
                        F.Burst(center, 0xffffffu, 24, 10f, 0.25f, 0.6f, 2f);
                    }
                }
                snowflakeMat.SetColor("_BaseColor", baseCol);
                snowflakeMat.SetColor("_EmissionColor", baseCol * glow);
                go.transform.position = center;
                // mặt bông tuyết luôn hướng về camera, quay quanh trục nhìn
                var face = cam != null ? Quaternion.LookRotation(center - cam.position) : Quaternion.identity;
                go.transform.rotation = face * Quaternion.Euler(0f, 0f, spin);
                go.transform.localScale = Vector3.one * Mathf.Max(0.001f, size);
                yield return null;
            }
            go.SetActive(false);
        }

        /// <summary>Chạy đúng thời điểm nhân vật đáp xuống khụy gối đấm đất: địa chấn nứt đất phủ rộng toàn sân.</summary>
        public void ExecuteShockwaveImpact(Fighter f)
        {
            float gy = Island.I != null ? (Island.I.GroundAt(f.Pos.x, f.Pos.z) ?? f.GroundY) : f.GroundY;
            ExecuteShockwaveAt(new Vector3(f.Pos.x, gy, f.Pos.z), f, f.Height);
        }

        void ExecuteShockwaveAt(Vector3 at, Fighter f, float height)
        {
            var islandCenter = new Vector3(0f, Island.I != null ? (Island.I.GroundAt(0f, 0f) ?? 0f) : 0f, 0f);
            F.PlaySprite("ground_slam", at + Vector3.up * 1.8f, 7.2f, 1.65f);
            F.GroundCracks(islandCenter, 12.0f, 3.2f, 14);
            F.PowerSlamBurst(at, height);
            F.ShockRing(islandCenter, 0xfff1d6u, 13.8f, 0.72f);
            F.ShockRing(islandCenter, 0xffc531u, 10.2f, 0.58f);
            F.ShockRing(at, 0xffa820u, 6.8f, 0.48f);

            // 6 cột chấn động đất đá cố định bùng nổ rải khắp vòng rộng toàn đảo
            float ringR = Island.I != null ? Island.I.radius * 0.58f : 7.0f;
            float baseAng = Random.value * Mathf.PI * 2f;
            for (int i = 0; i < 6; i++)
            {
                float a = baseAng + i * (Mathf.PI * 2f / 6f);
                float x = Mathf.Cos(a) * ringR;
                float z = Mathf.Sin(a) * ringR;
                float gy = Island.I != null ? (Island.I.GroundAt(x, z) ?? 0f) : 0f;
                var p = new Vector3(x, gy, z);
                F.PlaySprite("ground_slam", p + Vector3.up * 1.5f, 5.2f, 1.65f);
                F.Burst(p + Vector3.up * 0.4f, 0xb89c74u, 8, 7.5f, 0.24f, 0.70f, 2.5f, 9f);
            }

            CameraRig.I.AddShake(0.48f);
            TriggerHitstop(0.055f);
            foreach (var t in Others(f))
            {
                var d = t.Pos - at; d.y = 0f;
                float dist = d.magnitude;
                if (dist < 11.5f) Hit(f, t, 780f * (1f - dist / 18f), 7.5f * (1f - dist / 14f) + 3.0f, dist > 0.05f ? d : Vector3.right, Time.time, noCrit: true);
            }
        }

        static readonly HashSet<string> Effects = new HashSet<string>
        {
            "heal_full", "heal", "sword", "giant", "invincible", "robot_laser", "spin", "fire_fist", "ice_fist", "lightning", "bomb", "shockwave", "freeze",
        };

        // 5 hiệu ứng lớn: hiện banner giữa + phát video intro trước, trễ 1 giây rồi mới thực thi hiệu ứng thật trong game
        static readonly Dictionary<string, (uint accent, string label)> MajorEffects = new Dictionary<string, (uint, string)>
        {
            { "robot_laser", (0x2ef2ffu, "LÁI ROBOT BẮN LAZE") },
            { "lightning",   (0x6bcbffu, "GỌI SÉT") },
            { "bomb",        (0xff7a1au, "NÉM BOM") },
            { "shockwave",   (0xffc83du, "DẬM ĐẤT") },
            { "freeze",      (0x7be8ffu, "ĐÓNG BĂNG CẢ ĐẢO") },
        };

        const float MajorEffectDelaySec = 1.0f;

        IEnumerator DelayedMajorEffect(string action, Fighter f, ActionParams p, float delaySec)
        {
            yield return new WaitForSeconds(delaySec);
            // Không tự phá băng khi tặng hiệu ứng khác (chỉ Bất tử mới xóa & kháng hiệu ứng bất lợi)
            RunEffect(action, f, p);
            if (action == "robot_laser") robotPending.Remove(f);
            StateDirty = true;
        }

        // ---------------------------------------------------------------- xếp hàng
        // Hiệu ứng có thời gian: action → khóa hiệu ứng trên người. Tặng thêm khi đang chạy thì xếp hàng (Fighter.BuffQueue).
        static readonly Dictionary<string, string> TimedBuff = new Dictionary<string, string>
        {
            { "sword", "sword" }, { "giant", "giant" }, { "invincible", "invincible" }, { "robot_laser", "robot" },
            { "spin", "spin" }, { "fire_fist", "fire" }, { "ice_fist", "ice" },
        };
        readonly HashSet<Fighter> robotPending = new HashSet<Fighter>();   // đã tặng robot, đang chờ 1 giây intro

        // Chiêu toàn sân: mọi chiêu đè lên nhau cho dồn dập. Cùng một chiêu thì lượt sau bắt đầu trễ SameMajorStagger giây sau lượt trước.
        readonly Dictionary<string, Queue<(Fighter f, ActionParams p)>> majorQueue = new Dictionary<string, Queue<(Fighter, ActionParams)>>();
        readonly Dictionary<string, float> majorBusyUntil = new Dictionary<string, float>();
        public int MajorQueued(string action) => majorQueue.TryGetValue(action, out var q) ? q.Count : 0;

        // Cùng một chiêu tặng dồn: vẫn chồng lên nhau nhưng lượt sau lệch ít nhất chừng này giây so với lượt trước (cho dồn dập mà không trùng khít)
        const float SameMajorStagger = 0.7f;

        void PumpMajorQueues()
        {
            foreach (var kv in majorQueue)
            {
                if (kv.Value.Count == 0) continue;
                if (majorBusyUntil.TryGetValue(kv.Key, out float until) && Time.time < until) continue;
                var (f, p) = kv.Value.Dequeue();
                StartMajor(kv.Key, f, p);
                break;   // mỗi khung hình khởi động tối đa 1 chiêu (tránh đổi Dictionary khi đang duyệt)
            }
        }

        /// <summary>Robot hết lượt (hoặc bị phá) mà còn robot đang chờ: vòng triệu hồi + robot mới rơi xuống thay.</summary>
        public void RenewRobot(Fighter f)
        {
            Hud.I.ShowBanner(f.Name, "ROBOT MỚI ĐÁP ĐẤT", 0x2ef2ffu);
            PlaySfx(GameAssets.I.sfxRobot, 0.0f, 4.45f, 1.95f, 0.45f);
            StartCoroutine(RobotSummon(f, 0.7f, true));
        }

        void StartMajor(string action, Fighter f, ActionParams p)
        {
            var major = MajorEffects[action];
            majorBusyUntil[action] = Time.time + SameMajorStagger;
            // Giảm 1/2 lực bị văng trong suốt 1s chờ intro + 3s thực thi hiệu ứng lớn (robot, sét, bom, đất, băng)
            f.CastPoiseT = Mathf.Max(f.CastPoiseT, 4.0f);
            Hud.I.Feed($"{f.Name}: {major.label}!", true);
            Hud.I.ShowBanner(f.Name, major.label, major.accent);
            // tiếng giữ đúng đoạn, tốc độ và âm lượng như lúc còn chiếu video intro
            if (action == "bomb") PlaySfx(GameAssets.I.sfxBomb, 0.0f, 2.75f, 1.25f, 0.45f);
            else if (action == "lightning") PlaySfx(GameAssets.I.sfxLightning, 0.15f, 2.85f, 1.22f, 0.48f);
            else if (action == "robot_laser") PlaySfx(GameAssets.I.sfxRobot, 0.0f, 4.45f, 1.95f, 0.45f);
            if (action == "bomb") StartCoroutine(BomberFlyby(MajorEffectDelaySec));
            else if (action == "robot_laser") { robotPending.Add(f); StartCoroutine(RobotSummon(f, MajorEffectDelaySec, false)); }
            else if (action == "shockwave") { IntroOverlay.I?.Play(action); StartCoroutine(OrcSlam(MajorEffectDelaySec + 0.46f)); }
            else if (action == "freeze") { IntroOverlay.I?.Play(action); StartCoroutine(SnowflakeSky(MajorEffectDelaySec)); StartCoroutine(IceWizardBreath(MajorEffectDelaySec)); }
            else if (action == "lightning") StartCoroutine(StormClouds(MajorEffectDelaySec, Mathf.Clamp(Mathf.Max(8, Mathf.RoundToInt(p.Amount ?? 8f)), 8, 14)));
            else IntroOverlay.I?.Play(action);
            F.ShockRing(f.Pos, major.accent, 3.6f, 0.55f);
            StartCoroutine(DelayedMajorEffect(action, f, p, MajorEffectDelaySec));
            StateDirty = true;
        }

        /// <summary>Chạy một action từ TikTool hoặc phím thử. Trả (ok, lỗi).</summary>
        public (bool ok, string error) HandleAction(string action, ActionParams p, ViewerInfo user)
        {
            p ??= new ActionParams();
            user ??= new ViewerInfo { Id = "khach", Nickname = "Khách" };
            action = (action ?? "").Trim().ToLowerInvariant();
            // không còn lệnh "join": mọi quà / tim đều tự thả người chưa có trên đảo vào rồi mới nhận hiệu ứng
            if (action == "spawn_bots") { SpawnBots(Mathf.Clamp(Mathf.RoundToInt(p.Amount ?? 1f), 1, 20)); return (true, null); }
            if (!Effects.Contains(action)) return (false, "Lệnh không hỗ trợ: " + action);
            var f = JoinUser(user);
            if (f == null) return (false, "Đảo đã đầy");
            if (p.Seconds.HasValue) p.Seconds = Mathf.Clamp(p.Seconds.Value, 1f, 300f);

            // Hiệu ứng có thời gian đang chạy (hoặc robot đang chờ đáp đất): xếp hàng, chưa làm gì thêm trên sân
            if (TimedBuff.TryGetValue(action, out var buffKey) && f.Alive &&
                (f.Buffs[buffKey] > 0f || (action == "robot_laser" && robotPending.Contains(f))))
            {
                f.BuffQueue[buffKey].Add(p.Seconds ?? Cfg.Durations[buffKey]);
                Hud.I.Feed($"{f.Name}: thêm 1 lượt {Cfg.BuffLabel[buffKey]} (chờ {f.BuffQueue[buffKey].Count})", true);
                StateDirty = true;
                return (true, null);
            }

            // robot là hiệu ứng riêng từng người (đã xếp hàng ở trên), không bắt người khác chờ
            if (action == "robot_laser") { StartMajor(action, f, new ActionParams { Amount = p.Amount, Seconds = p.Seconds }); return (true, null); }

            if (MajorEffects.ContainsKey(action))
            {
                var copy = new ActionParams { Amount = p.Amount, Seconds = p.Seconds };
                if (!majorQueue.TryGetValue(action, out var q)) majorQueue[action] = q = new Queue<(Fighter, ActionParams)>();
                bool busy = majorBusyUntil.TryGetValue(action, out float until) && Time.time < until;
                if (busy || q.Count > 0)
                {
                    q.Enqueue((f, copy));   // chạy ngay sau nhịp trễ, dòng thông báo hiện lúc chiêu thực sự bắt đầu
                    StateDirty = true;
                    return (true, null);
                }
                StartMajor(action, f, copy);
                return (true, null);
            }

            string label = RunEffect(action, f, p);
            if (label != null) Hud.I.Feed($"{f.Name}: {label}!", true);
            StateDirty = true;
            return (true, null);
        }

        /// <summary>Trả true nếu f là người vừa kích hoạt Đóng băng và trên đảo vẫn còn ít nhất 1 đối thủ đang bị đóng băng.</summary>
        public bool IsActiveFreezeCaster(Fighter f)
        {
            if (f == null || f != FreezeCaster || !f.Alive) return false;
            foreach (var x in fighters.Values)
                if (x != f && x.Alive && x.IsFrozen && !x.FistFrozen) return true;
            return false;
        }

        /// <summary>Tỉ lệ thời lượng đóng băng còn lại cao nhất của các đối thủ đang bị đóng băng (dùng cho thanh đếm ngược trên người gọi băng).</summary>
        public float FreezeRemainFraction
        {
            get
            {
                float best = 0f;
                foreach (var x in fighters.Values)
                {
                    if (x == FreezeCaster || !x.Alive || !x.IsFrozen || x.FistFrozen) continue;
                    float max = x.BuffMax.TryGetValue("frozen", out float m) && m > 0.01f ? m : Cfg.Durations["freeze"];
                    best = Mathf.Max(best, Mathf.Clamp01(x.Buffs["frozen"] / max));
                }
                return best;
            }
        }

        public IEnumerable<Fighter> Top(int n) =>
            fighters.Values
                .Where(f => !f.IsBot || f.Wins > 0)
                .OrderByDescending(f => f.Wins)
                .ThenBy(f => f.Deaths)
                .ThenBy(f => f.JoinOrder)
                .Take(n);
    }
}
