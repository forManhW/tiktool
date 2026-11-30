using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DaiChienXanhDo
{
    /// <summary>
    /// Chạy hiệu ứng theo bảng 2.4 của kế hoạch. Có model thật trong GameAssets thì dùng, không thì dùng khối hình cơ bản.
    /// Bậc 0–3 chạy ngay; bậc 4+ xếp hàng, khởi chạy cách nhau tối thiểu 0,2 giây.
    /// </summary>
    public class EffectManager : MonoBehaviour
    {
        public static EffectManager I { get; private set; }

        const float BigEffectSpacing = 0.2f;
        const float TornadoHeight = 16f;
        const float TornadoBaseRadius = 5f;                                 // bán kính hút trong mesh gốc
        const float TornadoScale = 1.25f;                                   // phóng to cả cột lốc cho rõ trên điện thoại
        const float TornadoKillRadius = TornadoBaseRadius * TornadoScale;

        // Tỷ lệ diện tích mặt sân (56x56m) mà mỗi hiệu ứng diện rộng bao phủ cho phần trình diễn
        const float LightningAreaFraction = 0.45f;                          // ~45% diện tích sân (~R=21m)
        const float MeteorAreaFraction = 0.55f;                             // ~55% diện tích sân (~R=23.4m)
        const float QuakeAreaFraction = 0.75f;                              // ~75% diện tích sân
        const float VolcanoAreaFraction = 0.85f;                            // ~85% diện tích sân

        /// <summary>Bán kính hình tròn chiếm đúng tỷ lệ areaFraction diện tích mặt sân.</summary>
        static float ArenaAreaRadius(float areaFraction)
        {
            float side = Arena.HalfSize * 2f;
            return Mathf.Sqrt(Mathf.Clamp01(areaFraction) * side * side / Mathf.PI);
        }

        /// <summary>Chọn điểm ngẫu nhiên trong vùng tròn chiếm areaFraction diện tích sân (kéo tâm vào trong để phủ đều, không dồn 1 góc).</summary>
        static Vector3 RandomPointInArenaArea(Vector3 preferredCenter, float areaFraction, float margin = 2f)
        {
            float radius = ArenaAreaRadius(areaFraction);
            float limit = Mathf.Max(4f, Arena.HalfSize - margin);
            // Kéo tâm về phía giữa sân theo mức độ rộng của vùng phủ để hiệu ứng bung ra khắp sân thay vì kẹt góc
            Vector3 center = Vector3.Lerp(preferredCenter, Vector3.zero, Mathf.Clamp01(areaFraction * 0.85f));
            Vector2 r = Random.insideUnitCircle * radius;
            // Sân chỉ còn một làn: điểm rơi ra rừng thì kéo về làn/sân lâu đài gần nhất
            return Arena.Clamp(new Vector3(
                Mathf.Clamp(center.x + r.x, -limit, limit),
                0f,
                Mathf.Clamp(center.z + r.y, -limit, limit)));
        }

        /// <summary>Chọn điểm ngẫu nhiên trên làn, phủ areaFraction chiều dài làn quanh giữa sân.</summary>
        static Vector3 RandomSquareInArenaArea(float areaFraction, float margin = 2f) =>
            Arena.RandomPointOnLane(Mathf.Sqrt(Mathf.Clamp01(areaFraction)), Mathf.Min(margin, 2.5f));

        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int PunchId = Animator.StringToHash("Punch");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        struct Job { public EffectDef Def; public Team Team; public Viewer By; public int Amount; }

        readonly Queue<Job> bigQueue = new Queue<Job>();
        readonly List<GameObject> spawned = new List<GameObject>();
        MaterialPropertyBlock mpb;
        float bigBusyUntil;

        public int QueuedBigEffects => bigQueue.Count;

        void Awake()
        {
            I = this;
            mpb = new MaterialPropertyBlock();
        }

        /// <param name="freshActor">actor là nhân vật chính vừa được tạo bởi chính lệnh này: tính nó là 1 trong số lính/siêu nhân được gọi, không đẻ dư.</param>
        public void Play(EffectDef def, Team team, Viewer by, Fighter actor, int amount, bool freshActor = false)
        {
            if (def.Tier >= 4) { bigQueue.Enqueue(new Job { Def = def, Team = team, By = by, Amount = amount }); return; }
            PlaySmall(def, team, by, actor, amount, freshActor);
        }

        void Update()
        {
            spawned.RemoveAll(go => go == null);
            if (bigQueue.Count == 0 || Time.time < bigBusyUntil) return;
            if (MatchManager.I == null || !MatchManager.I.IsFighting) return;
            var job = bigQueue.Dequeue();
            bigBusyUntil = Time.time + BigEffectSpacing;
            PlayBig(job);
        }

        // ---------------- Bậc 0–3 ----------------

        void PlaySmall(EffectDef def, Team team, Viewer by, Fighter actor, int amount, bool freshActor)
        {
            switch (def.Id)
            {
                case "spawn":
                    // Triệu hồi lính mang tên người tặng (nhân vật chính vừa tạo được tính là 1 lính)
                    int made = freshActor ? 1 : 0;
                    for (int i = made; i < amount; i++)
                    {
                        var f = FighterManager.I.Spawn(team, by, false);
                        if (f == null) continue;
                        made++;
                        if (actor == null) actor = f;
                    }
                    if (made < amount) TeamPower.AddLikePower(team, amount - made); // sân đầy: đổi phần dư thành sức mạnh
                    break;
                case "like_power":
                    TeamPower.AddLikePower(team, amount);
                    LikeFlash(team);
                    break;
                case "superhero":
                    // Triệu hồi siêu nhân mang tên người tặng: to, bay, mạnh x5, chịu đòn tốt, sống tới khi bị hạ
                    Fighter first = null;
                    int heroes = Mathf.Clamp(amount, 1, 10), startAt = 0;
                    if (freshActor && actor != null) { actor.MakeSuper(100000f); first = actor; startAt = 1; } // nhân vật chính vừa tạo hóa siêu nhân luôn
                    for (int i = startAt; i < heroes; i++)
                    {
                        var hero = FighterManager.I.Spawn(team, by, false);
                        if (hero == null) { TeamPower.AddLikePower(team, 5); continue; }
                        hero.MakeSuper(100000f);
                        if (first == null) first = hero;
                    }
                    if (first != null) actor = first;
                    break;
            }
            Announce(def, team, by, amount, actor != null ? actor.transform : null, actor != null ? actor.transform.position : CorePos(team));
        }

        readonly float[] nextLikeFlash = new float[2];

        /// <summary>Tim tiếp sức: lính phe đó lóe sáng màu phe (tối đa 1 lần/giây) để người xem thấy phe mình vừa được tăng sức.</summary>
        void LikeFlash(Team team)
        {
            if (Time.time < nextLikeFlash[(int)team]) return;
            nextLikeFlash[(int)team] = Time.time + 1f;
            foreach (var f in FighterManager.I.RandomAlive(team, 14))
                Fx.I.Aura(f.transform.position, team.TeamColor());
            Fx.I.Flash(CorePos(team) + Vector3.up * 4f, 6f, team.TeamColor());
        }

        /// <summary>Người tặng quà của phe khác phe mình: hiệu ứng chạy qua một lính tạm mang tên họ.</summary>
        Fighter StandIn(Team team, Viewer by)
        {
            var f = FighterManager.I.Spawn(team, by, false);
            if (f == null)
            {
                var list = FighterManager.I.RandomAlive(team, 1);
                f = list.Count > 0 ? list[0] : null;
            }
            return f;
        }

        // ---------------- Bậc 4+ ----------------

        void PlayBig(Job job)
        {
            switch (job.Def.Id)
            {
                case "lightning": StartCoroutine(Lightning(job.Team, job.By, job.Amount)); break;
                case "tank":
                    for (int i = 0; i < Mathf.Clamp(job.Amount, 1, 3); i++) StartCoroutine(Tank(job.Team, job.By, i));
                    break;
                case "meteor": StartCoroutine(Meteor(job.Team, job.By, Mathf.Clamp(job.Amount, 1, 3))); break;
                case "giant_robot": StartCoroutine(Robot(job.Team, job.By)); break;
            }
        }

        const int LightningBoltsPerWave = 6;        // số tia gây sát thương (giữ nguyên độ sát thương)
        const int LightningVisualBoltsPerWave = 10; // tia sét trình diễn bổ sung phủ ~45% diện tích sân (không cộng thêm sát thương)
        const float LightningDamage = 200f;
        const float LightningRadius = 3.4f;

        IEnumerator Lightning(Team team, Viewer by, int strikes)
        {
            Team enemy = team.Other();
            Vector3 zone = EnemyCenter(enemy);
            Vector3 focusZone = Vector3.Lerp(zone, Vector3.zero, 0.35f);
            Announce(CommandRouter.Effects["lightning"], team, by, strikes, null, focusZone);
            int waves = Mathf.Clamp(strikes, 1, 10);
            StartCoroutine(StormDim(1.1f + waves * 0.95f)); // trời tối lâu hơn tương xứng bão sét lớn
            yield return new WaitForSeconds(0.18f);
            for (int s = 0; s < waves; s++)
            {
                if (s > 0) zone = EnemyCenter(enemy);
                float power = TeamPower.Of(team);
                var dmgPoints = PickLightningPoints(enemy, zone, LightningBoltsPerWave);
                int totalBolts = dmgPoints.Count + LightningVisualBoltsPerWave;
                var plan = new List<(Vector3 at, bool dealsDamage)>(totalBolts);
                for (int i = 0; i < dmgPoints.Count; i++) plan.Add((dmgPoints[i], true));
                for (int i = 0; i < LightningVisualBoltsPerWave; i++)
                    plan.Add((RandomPointInArenaArea(zone, LightningAreaFraction), false));
                // Xáo trộn để tia sát thương và tia trình diễn rải đều trên toàn vùng bão sét
                for (int i = plan.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    var tmp = plan[i]; plan[i] = plan[j]; plan[j] = tmp;
                }

                bool coreHit = false;
                bool enemyEmpty = FighterManager.I.Count(enemy) == 0;
                for (int i = 0; i < plan.Count; i++)
                {
                    var item = plan[i];
                    Strike(item.at, ring: i % 4 == 0, crater: item.dealsDamage || i % 2 == 0);
                    if (item.dealsDamage) ApplyLightningDamage(item.at, enemy, power, by, enemyEmpty, ref coreHit);
                    if (i < plan.Count - 1) yield return new WaitForSeconds(0.035f); // 16 tia dồn dập trong ~0.55s
                }
                Sfx.Thunder();
                if (s == 0) CameraRig.I?.Shake(0.6f, 0.35f);
                yield return new WaitForSeconds(0.65f);
            }
        }

        /// <summary>Luôn chọn đủ count điểm đánh sét (ưu tiên chỗ có địch, thiếu thì rải rộng quanh khu vực địch).</summary>
        static List<Vector3> PickLightningPoints(Team enemy, Vector3 zone, int count)
        {
            var pts = new List<Vector3>(count);
            foreach (var v in Vehicle.Active)
            {
                if (pts.Count >= count) break;
                if (v != null && v.Team == enemy && v.Alive) pts.Add(v.transform.position);
            }
            var fighters = FighterManager.I.RandomAlive(enemy, count);
            foreach (var f in fighters)
            {
                if (pts.Count >= count) break;
                pts.Add(f.transform.position);
            }
            while (pts.Count < count)
            {
                Vector2 r = Random.insideUnitCircle * 12f;
                pts.Add(Arena.Clamp(zone + new Vector3(r.x, 0f, r.y)));
            }
            return pts;
        }

        void ApplyLightningDamage(Vector3 at, Team enemy, float power, Viewer by, bool enemyEmpty, ref bool coreHit)
        {
            float dmg = LightningDamage * power;
            var list = FighterManager.I.List(enemy);
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (i >= list.Count) continue;
                var f = list[i];
                Vector3 d = f.transform.position - at; d.y = 0f;
                if (d.sqrMagnitude > LightningRadius * LightningRadius) continue;
                Vector3 outDir = d.sqrMagnitude > 0.01f ? d.normalized : new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized;
                if (f.IsSuper)
                {
                    f.TakeHit(dmg, outDir * 5f); // Siêu Chiến Binh giảm 75% dmg -> không chết 1 phát
                }
                else if (f.Hp <= dmg)
                {
                    f.DieFlung(outDir * 2.8f + Vector3.up * 7.8f);
                }
                else
                {
                    f.TakeHit(dmg, outDir * 4f);
                }
            }
            foreach (var v in Vehicle.Active.ToArray())
            {
                if (v == null || v.Team != enemy || !v.Alive) continue;
                if (Flat(v.transform.position - at) <= v.HitRadius + 2.5f) v.TakeDamage(dmg);
            }
            if (!coreHit && (enemyEmpty || Flat(CorePos(enemy) - at) <= 8f))
            {
                coreHit = true;
                Core(enemy)?.TakeDamage(30f * power, by);
            }
        }

        void Strike(Vector3 at, bool ring = true, bool crater = true)
        {
            StartCoroutine(Bolt(at));
            Fx.I.Flash(at + Vector3.up * 1.4f, 10f, new Color(0.55f, 0.82f, 1f));
            Fx.I.Flash(at + Vector3.up * 0.4f, 5f, Color.white);
            Fx.I.Dust(at, 2.4f);
            if (ring) StartCoroutine(ImpactShockwave(at, 4.6f, 0.48f, electric: true));
            if (crater) StartCoroutine(ScorchedCrater(at, 2.2f, 3.6f, false));
        }

        /// <summary>Làm tối ánh nắng trong lúc giông sét rồi trả lại như cũ.</summary>
        IEnumerator StormDim(float seconds)
        {
            var sun = RenderSettings.sun;
            if (sun == null) yield break;
            if (stormDepth++ == 0) sunBase = sun.intensity;
            float target = sunBase * 0.45f;
            for (float t = 0f; t < 0.25f && sun != null; t += Time.deltaTime) { sun.intensity = Mathf.Lerp(sunBase, target, t / 0.25f); yield return null; }
            yield return new WaitForSeconds(Mathf.Max(0f, seconds - 0.5f));
            if (--stormDepth > 0) yield break;
            for (float t = 0f; t < 0.4f && sun != null; t += Time.deltaTime) { sun.intensity = Mathf.Lerp(target, sunBase, t / 0.4f); yield return null; }
            if (sun != null) sun.intensity = sunBase;
        }
        int stormDepth;
        float sunBase;

        IEnumerator Tank(Team team, Viewer by, int index)
        {
            Team enemy = team.Other();
            var tank = MakeTank(team);
            var tankHp = tank.AddComponent<Vehicle>();
            tankHp.Init(team, by, 600f, 20f, 3.4f, 2.6f); // thanh máu + tên người triệu hồi
            Vector3 start = CorePos(team) + new Vector3(index * 2.5f - 2.5f, 0f, -(index * 2.5f - 2.5f));
            tank.transform.position = start;
            if (index == 0) Announce(CommandRouter.Effects["tank"], team, by, 1, tank.transform, start); // một lượt quà = một thông báo
            Fx.I.Dust(start, 2.5f);

            // Xe tăng = đánh XA: tiến dọc làn tới khi mục tiêu vào tầm thì dừng lại bắn, không lao vào cận chiến, không cán lính.
            // Ưu tiên mục tiêu: xe tăng/robot địch > lính địch trong tầm nhìn > lõi địch.
            float nextShot = Time.time + 1.2f, nextDust = 0f, nextPick = 0f;
            Vehicle foeVehicle = null;
            Fighter foeFighter = null;
            while (tank != null && tankHp.Alive)
            {
                Vector3 pos = tank.transform.position;
                if (Time.time >= nextPick)
                {
                    nextPick = Time.time + 0.3f;
                    foeVehicle = Vehicle.Nearest(enemy, pos, out _);
                    foeFighter = NearestFighterInRange(enemy, pos, TankSight);
                }
                int shotKind; // 1 xe/robot, 2 lính, 3 lõi
                Vector3 aim;
                float standoff;
                if (foeVehicle != null && foeVehicle.Alive) { shotKind = 1; aim = foeVehicle.transform.position; standoff = TankRange * 0.8f; }
                else if (foeFighter != null && foeFighter.IsAlive) { shotKind = 2; aim = foeFighter.transform.position; standoff = TankRange * 0.7f; }
                else { shotKind = 3; aim = CorePos(enemy); standoff = TankRange * 0.8f; }

                Vector3 to = aim - pos; to.y = 0f;
                float dist = to.magnitude;
                // Chỉ tiến tới khi mục tiêu chưa vào tầm; vào tầm thì đứng yên bắn. Không bao giờ đi lùi.
                Vector3 move = dist > standoff ? to / dist * 4f : Vector3.zero;
                bool moving = move.sqrMagnitude > 0.01f;
                if (moving) tank.transform.position = Arena.Clamp(pos + move * Time.deltaTime);

                Vector3 face = (moving && dist > TankRange) ? move : to; face.y = 0f;
                if (face.sqrMagnitude > 0.01f) tank.transform.rotation = Quaternion.Slerp(tank.transform.rotation, Quaternion.LookRotation(face.normalized), 4f * Time.deltaTime);
                if (moving && Time.time >= nextDust) { nextDust = Time.time + 0.15f; Fx.I.Dust(pos - tank.transform.forward * 1.5f, 0.6f); }
                if (dist > TankRange) shotKind = 0;   // chỉ bắn khi mục tiêu đã vào tầm
                if (shotKind != 0 && Time.time >= nextShot)
                {
                    nextShot = Time.time + 1.6f;
                    Vector3 dir = aim - pos; dir.y = 0f; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : tank.transform.forward;
                    Vector3 muzzle = pos + dir * 2.4f + Vector3.up * 1.4f;
                    Fx.I.Flash(muzzle, 2.5f, new Color(1f, 0.8f, 0.4f));
                    Fx.I.Dust(muzzle, 0.9f);
                    Sfx.TankShot();
                    var hitVehicle = shotKind == 1 ? foeVehicle : null;
                    float power = TeamPower.Of(team);
                    StartCoroutine(Shell(muzzle, aim + Vector3.up, at =>
                    {
                        if (shotKind == 1) { if (hitVehicle != null) hitVehicle.TakeDamage(70f * power); }
                        else if (shotKind == 2) SplashFighters(enemy, at, 2.4f, 150f * power);
                        else Core(enemy)?.TakeDamage(20f * power, by);
                    }));
                }
                yield return null;
            }
            if (tank != null) { Fx.I.Explosion(tank.transform.position + Vector3.up, 1.4f); Sfx.Explosion(0.9f); Destroy(tank); }
        }

        const float TankRange = 14f;       // tầm bắn
        const float TankSight = 18f;       // tầm nhìn lính địch để dừng lại bắn
        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        /// <summary>Lính địch gần nhất trong tầm; Siêu Chiến Binh được ưu tiên như mục tiêu gần hơn 6m.</summary>
        static Fighter NearestFighterInRange(Team enemy, Vector3 from, float range)
        {
            Fighter best = null;
            float bestScore = float.MaxValue;
            foreach (var f in FighterManager.I.List(enemy))
            {
                float d = Flat(f.transform.position - from);
                if (d > range) continue;
                float score = d - (f.IsSuper ? 6f : 0f);
                if (score < bestScore) { bestScore = score; best = f; }
            }
            return best;
        }

        /// <summary>Đạn nổ: lính thường trong vùng chết, Siêu Chiến Binh chỉ mất máu.</summary>
        static void SplashFighters(Team team, Vector3 center, float radius, float superDamage)
        {
            var list = FighterManager.I.List(team);
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (i >= list.Count) continue;
                var f = list[i];
                Vector3 d = f.transform.position - center; d.y = 0f;
                if (d.sqrMagnitude > radius * radius) continue;
                if (f.IsSuper) f.TakeHit(superDamage, d.normalized * 4f);
                else f.DieFlung(d.normalized * 3f + Vector3.up * 6f);
            }
        }

        IEnumerator Shell(Vector3 from, Vector3 to, System.Action<Vector3> onHit)
        {
            var shell = Track(GameObject.CreatePrimitive(PrimitiveType.Sphere));
            Destroy(shell.GetComponent<Collider>());
            shell.transform.localScale = Vector3.one * 0.45f;
            SetMat(shell, GameAssets.I.meteorMaterial);
            float flight = Mathf.Lerp(0.35f, 0.6f, Mathf.InverseLerp(4f, TankRange, Flat(to - from)));
            for (float t = 0f; t < 1f && shell != null; t += Time.deltaTime / flight)
            {
                shell.transform.position = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 2f;
                Fx.I.FireTrail(shell.transform.position, 0.35f);
                yield return null;
            }
            if (shell != null) Destroy(shell);
            Fx.I.Explosion(to, 1f);
            Sfx.Explosion(0.8f);
            onHit?.Invoke(to);
        }

        const int MeteorDamageRocksPerWave = 12;  // số viên gây sát thương mỗi đợt (giữ nguyên độ sát thương)
        const int MeteorVisualRocksPerWave = 14;  // số viên trình diễn bổ sung rải rộng ~55% diện tích sân (không gây thêm sát thương)

        IEnumerator Meteor(Team team, Viewer by, int waves)
        {
            Team enemy = team.Other();
            Vector3 zone = MeteorZone(enemy);
            Vector3 focusZone = Vector3.Lerp(zone, Vector3.zero, 0.4f);
            Announce(CommandRouter.Effects["meteor"], team, by, waves, null, focusZone);
            for (int w = 0; w < waves; w++)
            {
                if (w > 0) zone = MeteorZone(enemy);
                float power = TeamPower.Of(team);
                // 12 viên gây sát thương: giữ nguyên logic đón đầu xe tăng/robot địch + đánh vào đám lính địch.
                // 14 viên trình diễn bổ sung: rải rộng ~55% diện tích sân cho hiệu ứng mưa thiên thạch hoành tráng, không cộng sát thương.
                var vehicles = new List<Vehicle>();
                foreach (var v in Vehicle.Active)
                    if (v != null && v.Team == enemy && v.Alive && vehicles.Count < 3) vehicles.Add(v);
                int aimed = vehicles.Count * MeteorRocksPerVehicle;

                int total = MeteorDamageRocksPerWave + MeteorVisualRocksPerWave;
                var plan = new List<(Vector3 target, bool dealsDamage, float size)>(total);
                for (int i = 0; i < MeteorDamageRocksPerWave; i++)
                {
                    Vector3 target;
                    if (i < aimed)
                    {
                        var v = vehicles[i % vehicles.Count];
                        Vector2 j = Random.insideUnitCircle * 1.2f;
                        target = v != null && v.Alive ? v.PredictPosition(MeteorFallSeconds) + new Vector3(j.x, 0f, j.y) : zone;
                    }
                    else
                    {
                        Vector2 r = Random.insideUnitCircle * 9f;
                        target = zone + new Vector3(r.x, 0f, r.y);
                    }
                    plan.Add((Arena.Clamp(target), true, Random.Range(1.8f, 2.5f)));
                }
                for (int i = 0; i < MeteorVisualRocksPerWave; i++)
                {
                    plan.Add((RandomPointInArenaArea(zone, MeteorAreaFraction), false, Random.Range(1.35f, 2.45f)));
                }
                for (int i = plan.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    var tmp = plan[i]; plan[i] = plan[j]; plan[j] = tmp;
                }

                for (int i = 0; i < plan.Count; i++)
                {
                    var item = plan[i];
                    if (item.dealsDamage)
                    {
                        StartCoroutine(FallingRock(item.target, enemy, 2.8f, item.size, true,
                            onImpact: at => MeteorImpact(at, enemy, power, by)));
                    }
                    else
                    {
                        StartCoroutine(FallingRock(item.target, null, 0f, item.size, true,
                            crater: i % 2 == 0, shockwave: i % 2 == 0));
                    }
                    yield return new WaitForSeconds(0.11f); // 26 viên rơi dồn dập trong ~2.85s
                }
                CameraRig.I?.Shake(0.8f, 0.4f);
                yield return new WaitForSeconds(0.5f);
            }
        }

        const int MeteorRocksPerVehicle = 3;      // số viên nhắm thẳng mỗi xe tăng/robot địch trong một đợt
        const float MeteorFallSeconds = 1.1f;     // thời gian một viên rơi (khớp fallDuration của FallingRock)

        /// <summary>Vùng mưa: đám lính địch; địch hết lính nhưng còn xe tăng/robot thì nhắm vào xe đó thay vì lâu đài trống.</summary>
        static Vector3 MeteorZone(Team enemy)
        {
            if (FighterManager.I.Count(enemy) == 0)
                foreach (var v in Vehicle.Active)
                    if (v != null && v.Team == enemy && v.Alive) return v.transform.position;
            return EnemyCenter(enemy);
        }

        const float MeteorCoreZone = 8f;          // viên rơi trong bán kính này quanh lâu đài mới trừ máu lõi
        const float MeteorCoreDamage = 22f;       // mỗi viên trúng vùng lâu đài (đợt rơi sát lâu đài trống quân ~150–220)
        const float MeteorVehicleDamage = 250f;   // mỗi viên trúng xe tăng/robot địch

        /// <summary>Một viên thiên thạch chạm đất: phá xe tăng/robot địch gần đó; chỉ trừ lõi khi rơi trúng vùng lâu đài.</summary>
        void MeteorImpact(Vector3 at, Team enemy, float power, Viewer by)
        {
            foreach (var v in Vehicle.Active.ToArray())
            {
                if (v == null || v.Team != enemy || !v.Alive) continue;
                if (Flat(v.transform.position - at) > v.HitRadius + 2.5f) continue;
                v.TakeDamage(MeteorVehicleDamage * power);
                Debug.Log($"[Match] Thiên thạch trúng {v.name}: -{MeteorVehicleDamage * power:0} máu, còn {v.Hp:0}/{v.MaxHp:0}");
            }
            if (Flat(CorePos(enemy) - at) <= MeteorCoreZone) Core(enemy)?.TakeDamage(MeteorCoreDamage * power, by);
        }

        /// <summary>Tâm đám quân địch; không còn ai thì chỗ giữa lõi địch và giữa sân.</summary>
        static Vector3 EnemyCenter(Team enemy)
        {
            var list = FighterManager.I.List(enemy);
            if (list.Count == 0) return Vector3.Lerp(CorePos(enemy), Vector3.zero, 0.1f); // hết lính: dồn mưa sát lâu đài
            Vector3 sum = Vector3.zero;
            foreach (var f in list) sum += f.transform.position;
            return sum / list.Count;
        }

        IEnumerator FallingRock(Vector3 point, Team? victims, float killRadius, float size, bool fiery, bool volcanoSplash = false, System.Action<Vector3> onImpact = null, bool crater = true, bool shockwave = true)
        {
            EnsureVfxResources();

            // Khung mang thiên thạch (tách riêng phần xoay đá và đuôi lửa hướng theo vận tốc)
            var carrier = Track(new GameObject(fiery ? "MeteorCarrier" : "RockCarrier"));
            var prefab = GameAssets.I.meteorPrefab;
            var rock = prefab != null ? Instantiate(prefab, carrier.transform, false) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            if (prefab == null) rock.transform.SetParent(carrier.transform, false);
            foreach (var col in rock.GetComponentsInChildren<Collider>()) Destroy(col);
            float h = prefab != null ? FighterManager.MeasureHeight(rock) : 1f;
            rock.transform.localScale *= size / Mathf.Max(0.01f, h);
            if (prefab == null || fiery) SetMat(rock, fiery ? MeteorGlow() : GameAssets.I.meteorMaterial);

            Vector3 from = point + new Vector3(10f, 25f, 10f); // rơi chéo rõ đường bay, tránh lọt sát ống kính camera
            Vector3 fallDir = (point - from).normalized;
            carrier.transform.position = from;
            carrier.transform.localScale = Vector3.one * 0.05f;

            GameObject plasmaRoot = null;
            TrailRenderer trail = null;
            GameObject telegraphRoot = null;
            Renderer teleDiscR = null, teleOuterR = null, teleInnerR = null;
            Transform teleInnerTr = null;
            float telegraphRadius = killRadius > 0.1f ? killRadius : Mathf.Max(1.9f, size * 1.05f);

            if (fiery)
            {
                // Lớp vỏ plasma lửa gọn sắc ôm theo thân đá và kéo đuôi ngược hướng rơi (trong suốt cam-đỏ, không chói vàng bệt)
                plasmaRoot = new GameObject("PlasmaCone");
                plasmaRoot.transform.SetParent(carrier.transform, false);
                plasmaRoot.transform.rotation = Quaternion.LookRotation(fallDir);

                var outerShell = MakeVfxMesh("PlasmaOuter", plasmaRoot.transform, plasmaConeMesh, matPlasmaOuter);
                outerShell.transform.localScale = new Vector3(size * 0.72f, size * 0.72f, size * 0.92f);
                var innerShell = MakeVfxMesh("PlasmaCore", plasmaRoot.transform, plasmaConeMesh, matPlasmaCore);
                innerShell.transform.localScale = new Vector3(size * 0.46f, size * 0.46f, size * 0.64f);

                // Dải lửa TrailRenderer rực trắng -> cam -> đỏ cam dọc đường bay
                trail = carrier.AddComponent<TrailRenderer>();
                trail.sharedMaterial = matMeteorTrail;
                trail.time = 0.36f;
                trail.minVertexDistance = 0.25f;
                trail.startWidth = size * 0.72f;
                trail.endWidth = 0.06f;
                trail.numCapVertices = 4;
                trail.textureMode = LineTextureMode.Stretch;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.colorGradient = meteorTrailGradient;
                trail.Clear();

                // Vòng cảnh báo điểm rơi ngay trên mặt đất
                telegraphRoot = Track(new GameObject("MeteorTelegraph"));
                telegraphRoot.transform.position = new Vector3(point.x, 0f, point.z);

                var disc = MakeVfxMesh("DangerDisc", telegraphRoot.transform, discMesh, matSolidAlpha);
                disc.transform.localPosition = new Vector3(0f, 0.065f, 0f);
                disc.transform.localScale = Vector3.one * telegraphRadius;
                teleDiscR = disc.GetComponent<Renderer>();

                var outer = MakeVfxMesh("OuterRing", telegraphRoot.transform, ringMesh, matSolidAdditive);
                outer.transform.localPosition = new Vector3(0f, 0.085f, 0f);
                outer.transform.localScale = Vector3.one * telegraphRadius;
                teleOuterR = outer.GetComponent<Renderer>();

                var inner = MakeVfxMesh("LockRing", telegraphRoot.transform, ringMesh, matSolidAdditive);
                inner.transform.localPosition = new Vector3(0f, 0.095f, 0f);
                inner.transform.localScale = Vector3.one * (telegraphRadius * 0.16f);
                teleInnerTr = inner.transform;
                teleInnerR = inner.GetComponent<Renderer>();
            }

            Vector3 spin = Random.onUnitSphere * 340f;
            float fallDuration = fiery ? 1.1f : 0.6f;
            float fxAccum = 0f;
            const float fxStep = 1f / 45f;

            for (float t = 0f; t < 1f && carrier != null; t += Time.deltaTime / fallDuration)
            {
                float progress = Mathf.Clamp01(t);
                // Tăng tốc rơi mượt theo đường cong và phóng to êm trong 0.15s đầu để không che đột ngột ống kính
                float spawnIn = Mathf.SmoothStep(0.05f, 1f, Mathf.Clamp01(progress / 0.15f));
                float curve = progress * progress * 0.8f + progress * 0.2f;
                Vector3 pos = Vector3.Lerp(from, point, curve);
                carrier.transform.position = pos;
                carrier.transform.localScale = Vector3.one * spawnIn;
                if (rock != null) rock.transform.Rotate(spin * Time.deltaTime);

                if (fiery)
                {
                    if (plasmaRoot != null)
                    {
                        float flicker = 0.94f + 0.12f * Mathf.Sin(Time.time * 42f + size * 7f);
                        plasmaRoot.transform.localScale = new Vector3(1f, 1f, flicker);
                    }

                    // Cập nhật vòng cảnh báo khóa mục tiêu (vòng trong mở rộng khớp khít vòng ngoài đúng lúc t=1)
                    if (telegraphRoot != null)
                    {
                        float popIn = Mathf.Clamp01(progress / 0.14f);
                        float pulse = 0.5f + 0.5f * Mathf.Sin(progress * 26f);
                        float urgency = Mathf.Clamp01((progress - 0.72f) / 0.28f);

                        Color discCol = new Color(0.95f, 0.14f, 0.03f, Mathf.Lerp(0.14f, 0.28f, progress) * popIn);
                        SetBlockColor(teleDiscR, ToLinearColor(discCol));

                        Color outerCol = Color.Lerp(new Color(1f, 0.28f, 0.05f, 0.88f), new Color(1f, 0.82f, 0.26f, 0.96f), urgency * 0.65f);
                        SetBlockColor(teleOuterR, ToLinearColor(outerCol, 1.38f + urgency * 0.45f));

                        float innerScale = Mathf.Lerp(0.16f, 1.0f, progress) * telegraphRadius;
                        teleInnerTr.localScale = new Vector3(innerScale, 1f, innerScale);
                        Color innerCol = Color.Lerp(new Color(1f, 0.72f, 0.14f, 0.86f), new Color(1f, 0.95f, 0.68f, 0.96f), urgency * 0.75f + pulse * 0.2f);
                        SetBlockColor(teleInnerR, ToLinearColor(innerCol, 1.52f + urgency * 0.42f));
                    }

                    // Đuôi lửa + khói đen + tia tàn lửa tiết chế theo bước thời gian cố định
                    fxAccum += Time.deltaTime;
                    if (fxAccum >= fxStep)
                    {
                        fxAccum -= fxStep;
                        Fx.I.FireTrail(pos, size * 0.88f);
                        Fx.I.SmokeTrail(pos - fallDir * (size * 0.65f), size * 0.85f);
                        Fx.I.MeteorEmbers(pos - fallDir * (size * 0.3f), -fallDir, size);
                    }
                }
                yield return null;
            }

            if (telegraphRoot != null) Destroy(telegraphRoot);

            if (carrier != null)
            {
                if (fiery && trail != null)
                {
                    // Ẩn đá và vỏ plasma ngay khi va chạm, giữ dải lửa tan tự nhiên 0.35s
                    if (rock != null) rock.SetActive(false);
                    if (plasmaRoot != null) plasmaRoot.SetActive(false);
                    Destroy(carrier, 0.35f);
                }
                else
                {
                    Destroy(carrier);
                }
            }

            if (fiery)
            {
                float impactScale = volcanoSplash ? 1.08f : 1.35f;
                Fx.I.Explosion(point, impactScale);
                Sfx.Explosion(volcanoSplash ? 0.55f : 0.7f);

                float shockMaxR = Mathf.Max(telegraphRadius, size) * 1.82f;
                if (shockwave) StartCoroutine(ImpactShockwave(point, shockMaxR, 0.45f));
                if (crater) StartCoroutine(ScorchedCrater(point, telegraphRadius * (volcanoSplash ? 0.95f : 1.05f), volcanoSplash ? 3.5f : 4.5f, volcanoSplash));
            }
            else
            {
                Fx.I.Dust(point, size * 1.5f);
            }

            if (victims.HasValue) FighterManager.I.KillInRadius(victims.Value, point, killRadius);
            onImpact?.Invoke(point);
        }

        /// <summary>Sóng xung kích 2 vòng màu vàng-cam lan nhanh trên mặt đất khi thiên thạch/dung nham rơi trúng.</summary>
        IEnumerator ImpactShockwave(Vector3 point, float maxRadius, float duration, bool electric = false, bool seismic = false)
        {
            EnsureVfxResources();
            var root = Track(new GameObject("ImpactShockwave"));
            root.transform.position = new Vector3(point.x, 0f, point.z);

            var lead = MakeVfxMesh("ShockLead", root.transform, seismic ? thinRingMesh : ringMesh, matSolidAdditive);
            lead.transform.localPosition = new Vector3(0f, 0.11f, 0f);
            var leadR = lead.GetComponent<Renderer>();

            var trailRing = MakeVfxMesh("ShockTrail", root.transform, seismic ? thinRingMesh : ringMesh, matSolidAdditive);
            trailRing.transform.localPosition = new Vector3(0f, 0.105f, 0f);
            var trailR = trailRing.GetComponent<Renderer>();

            for (float t = 0f; t < 1f && root != null; t += Time.deltaTime / duration)
            {
                float p = Mathf.Clamp01(t);
                float ease = 1f - Mathf.Pow(1f - p, 3f);
                float rLead = Mathf.Lerp(0.55f, maxRadius, ease);
                float rTrail = Mathf.Lerp(0.35f, maxRadius * 0.82f, Mathf.Pow(ease, 1.15f));
                float fade = 1f - p * p;

                lead.transform.localScale = new Vector3(rLead, 1f, rLead);
                trailRing.transform.localScale = new Vector3(rTrail, 1f, rTrail);

                Color leadCol, trailCol;
                if (electric)
                {
                    leadCol = Color.Lerp(new Color(0.9f, 0.97f, 1f, fade), new Color(0.35f, 0.65f, 1f, fade * 0.85f), p);
                    trailCol = new Color(0.25f, 0.5f, 1f, fade * 0.7f);
                }
                else if (seismic)
                {
                    leadCol = new Color(1f, 0.85f, 0.55f, fade * 0.5f);
                    trailCol = new Color(0.8f, 0.6f, 0.35f, fade * 0.25f);
                }
                else
                {
                    leadCol = Color.Lerp(new Color(1f, 0.94f, 0.68f, fade * 0.92f), new Color(1f, 0.52f, 0.1f, fade * 0.8f), p);
                    trailCol = new Color(1f, 0.32f, 0.05f, fade * 0.72f);
                }
                SetBlockColor(leadR, ToLinearColor(leadCol, 1.68f));
                SetBlockColor(trailR, ToLinearColor(trailCol, 1.38f));
                yield return null;
            }
            if (root != null) Destroy(root);
        }

        /// <summary>Hố cháy đen + khe dung nham phát sáng nguội dần (hoặc vũng dung nham sủi bọt cho Núi Lửa).</summary>
        IEnumerator ScorchedCrater(Vector3 point, float radius, float lifetime, bool magmaSplash)
        {
            EnsureVfxResources();
            var root = Track(new GameObject(magmaSplash ? "MagmaSplash" : "ScorchedCrater"));
            root.transform.position = new Vector3(point.x, 0f, point.z);
            root.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            var scorch = MakeVfxMesh("Scorch", root.transform, discMesh, magmaSplash ? matMagmaSplashBase : matCraterScorch);
            scorch.transform.localPosition = new Vector3(0f, 0.055f, 0f);
            scorch.transform.localScale = Vector3.one * radius;
            var scorchR = scorch.GetComponent<Renderer>();

            var glow = MakeVfxMesh("MagmaGlow", root.transform, discMesh, magmaSplash ? matMagmaSplashGlow : matCraterMagma);
            glow.transform.localPosition = new Vector3(0f, 0.062f, 0f);
            glow.transform.localScale = Vector3.one * (radius * (magmaSplash ? 0.92f : 0.86f));
            var glowR = glow.GetComponent<Renderer>();

            float nextBubble = Time.time + Random.Range(0.2f, 0.5f);
            float elapsed = 0f;
            while (elapsed < lifetime && root != null)
            {
                elapsed += Time.deltaTime;
                float norm = Mathf.Clamp01(elapsed / lifetime);

                // Lớp than đen giữ sắc nét phần lớn thời gian rồi mờ dần ở 32% cuối
                float scorchAlpha = norm < 0.68f ? 0.92f : Mathf.Lerp(0.92f, 0f, (norm - 0.68f) / 0.32f);
                SetBlockColor(scorchR, new Color(1f, 1f, 1f, scorchAlpha));

                // Khe dung nham nhấp nháy nóng rực rồi nguội đỏ sẫm dần
                float glowFade = Mathf.Clamp01(1f - norm / 0.86f);
                float pulse = 0.82f + 0.18f * Mathf.Sin(Time.time * (magmaSplash ? 8.5f : 5.5f) + point.x);
                Color magmaCol = Color.Lerp(new Color(1f, 0.72f, 0.2f, glowFade), new Color(0.95f, 0.18f, 0.03f, glowFade * 0.7f), norm);
                SetBlockColor(glowR, ToLinearColor(magmaCol, (magmaSplash ? 2.25f : 2.0f) * pulse));

                if (glowFade > 0.25f && Time.time >= nextBubble)
                {
                    nextBubble = Time.time + (magmaSplash ? Random.Range(0.3f, 0.55f) : Random.Range(0.5f, 0.9f));
                    Fx.I.MagmaBubble(point, radius * 0.75f);
                }
                yield return null;
            }
            if (root != null) Destroy(root);
        }

        // Robot = quà lớn bậc thấp nhất (dưới sấm sét, thiên thạch): đánh bằng TIA LAZE từ mắt, chủ động nhắm
        // xe tăng/robot địch > lính địch > lõi. Tiến tới khi mục tiêu chưa vào tầm laze thì đứng lại bắn.
        // Không còn giẫm chết cả vùng: chỉ lính nằm ngay dưới chân khi đang đi mới bị giẫm.
        const float RobotHp = 1200f, RobotLife = 20f;
        const float RobotSight = 20f, RobotLaserRange = 13f, RobotLaserEvery = 1.6f, RobotSpeed = 4f;
        const float RobotLaserVehicle = 90f, RobotLaserCore = 25f, RobotLaserSuper = 120f, RobotLaserSplash = 1.6f;

        IEnumerator Robot(Team team, Viewer by)
        {
            Team enemy = team.Other();
            var robot = MakeRobot(team, out Animator anim);
            var robotHp = robot.AddComponent<Vehicle>();
            robotHp.Init(team, by, RobotHp, RobotLife, GameAssets.I.robotHeight + 1.2f, 4f);
            Vector3 land = CorePos(team) + (Vector3.zero - CorePos(team)).normalized * 4f;
            robot.transform.position = land + Vector3.up * 25f;
            Vector3 face = CorePos(enemy) - land; face.y = 0f;
            robot.transform.rotation = Quaternion.LookRotation(face.normalized);
            Announce(CommandRouter.Effects["giant_robot"], team, by, 1, robot.transform, land);

            // Rơi xuống sân
            for (float t = 0f; t < 1f && robot != null; t += Time.deltaTime / 0.8f)
            {
                robot.transform.position = Vector3.Lerp(land + Vector3.up * 25f, land, t * t);
                yield return null;
            }
            Fx.I.Dust(land, 6f);
            Fx.I.Explosion(land, 1.2f);
            Sfx.Stomp(); Sfx.Explosion(1f);
            FighterManager.I.KillInRadius(enemy, land, 2.5f);
            CameraRig.I?.Shake(0.8f, 0.4f);

            float nextShot = Time.time + 0.8f, nextStomp = 0f, nextPick = 0f;
            Vehicle foe = null;
            Fighter foeFighter = null;
            Color beam = team.TeamColor();
            while (robot != null && robotHp.Alive)
            {
                Vector3 pos = robot.transform.position;
                if (Time.time >= nextPick)
                {
                    nextPick = Time.time + 0.3f;
                    foe = Vehicle.Nearest(enemy, pos, out float vd);
                    if (vd > RobotSight) foe = null;
                    foeFighter = NearestFighterInRange(enemy, pos, RobotSight);
                }
                int kind; Vector3 aim;
                if (foe != null && foe.Alive) { kind = 1; aim = foe.transform.position; }
                else if (foeFighter != null && foeFighter.IsAlive) { kind = 2; aim = foeFighter.transform.position; }
                else { kind = 3; aim = CorePos(enemy); }

                Vector3 to = aim - pos; to.y = 0f;
                float dist = to.magnitude;
                float reach = kind == 3 ? RobotLaserRange - 2f : RobotLaserRange;
                bool walking = dist > reach;
                if (walking) robot.transform.position = Arena.Clamp(pos + to / dist * RobotSpeed * Time.deltaTime);
                if (anim != null) anim.SetFloat(SpeedId, walking ? RobotSpeed : 0f);
                if (to.sqrMagnitude > 0.01f) robot.transform.rotation = Quaternion.Slerp(robot.transform.rotation, Quaternion.LookRotation(to.normalized), 4f * Time.deltaTime);

                if (walking && Time.time >= nextStomp)
                {
                    nextStomp = Time.time + 0.6f;
                    Fx.I.Dust(robot.transform.position, 1.8f);
                    Sfx.Stomp();
                    FighterManager.I.KillInRadius(enemy, robot.transform.position, 1.8f);
                }

                if (!walking && Time.time >= nextShot)
                {
                    nextShot = Time.time + RobotLaserEvery;
                    if (anim != null) anim.SetTrigger(PunchId);
                    float h = GameAssets.I.robotHeight;
                    Vector3 eye = robot.transform.position + Vector3.up * (h * 0.86f) + robot.transform.forward * (h * 0.12f);
                    Vector3 hit = aim + Vector3.up * (kind == 1 ? 1.4f : kind == 2 ? 0.7f : 2.5f);
                    float power = TeamPower.Of(team);
                    var hitVehicle = foe;
                    int k = kind;
                    StartCoroutine(Laser(eye, hit, beam, at =>
                    {
                        if (k == 1) { if (hitVehicle != null) hitVehicle.TakeDamage(RobotLaserVehicle * power); }
                        else if (k == 2) SplashFighters(enemy, at, RobotLaserSplash, RobotLaserSuper * power);
                        else Core(enemy)?.TakeDamage(RobotLaserCore * power, by);
                    }));
                }
                yield return null;
            }
            if (robot != null) { Fx.I.Explosion(robot.transform.position + Vector3.up * 3f, 2f); Destroy(robot); }
        }

        /// <summary>Tia laze từ mắt robot: quầng màu phe + thân sáng + lõi trắng, đầu tia tóe lửa; trúng ở nhịp 0,1 giây.</summary>
        /// <summary>Tổng số phát laze robot đã bắn (ghi vào log test).</summary>
        public static int LaserShots;

        IEnumerator Laser(Vector3 from, Vector3 to, Color team, System.Action<Vector3> onHit)
        {
            LaserShots++;
            var root = Track(new GameObject("Laser"));
            var pts = new[] { from, to };
            var flat = new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(1f, 1f));
            var lines = new List<(LineRenderer lr, float w)>
            {
                (BoltLine(root.transform, pts, new Color(team.r, team.g, team.b, 0.45f), flat), 1.3f),
                (BoltLine(root.transform, pts, Color.Lerp(team, Color.white, 0.45f), flat), 0.55f),
                (BoltLine(root.transform, pts, Color.white, flat), 0.22f),
            };
            Fx.I.Flash(from, 1.8f, Color.Lerp(team, Color.white, 0.5f));
            Sfx.TankShot();
            const float life = 0.55f;
            bool hit = false;
            float nextSpark = 0f;
            for (float t = 0f; t < life && root != null; t += Time.deltaTime)
            {
                float grow = Mathf.Clamp01(t / 0.06f);
                float fade = 1f - Mathf.Clamp01((t - 0.38f) / (life - 0.38f));
                float flicker = 0.85f + 0.15f * Mathf.Sin(t * 90f);
                foreach (var (lr, w) in lines) lr.widthMultiplier = w * grow * fade * flicker;
                if (!hit && t >= 0.1f)
                {
                    hit = true;
                    onHit?.Invoke(new Vector3(to.x, 0f, to.z));
                    Fx.I.Explosion(new Vector3(to.x, 0f, to.z), 0.55f);
                    Fx.I.Shockwave(to, 1.6f, Color.Lerp(team, Color.white, 0.4f));
                    Sfx.Explosion(0.5f);
                }
                if (Time.time >= nextSpark)
                {
                    nextSpark = Time.time + 0.06f;
                    Fx.I.Hit(to, team, false);
                }
                yield return null;
            }
            if (root != null) Destroy(root);
        }

        /// <summary>
        /// Thảm họa: 0 = động đất (đất nứt, bụi tung, rung mạnh), 1 = lốc xoáy (cột gió quét ngang sân),
        /// 2 = núi lửa (mưa đá lửa trúng từng người). Lính chết dần ngay chỗ thảm họa đi qua; hết 4,5 giây
        /// mà chưa đủ số thì phần còn lại chết ngẫu nhiên, để tỉ lệ chết mỗi phe vẫn đúng như cài đặt.
        /// </summary>
        public void PlayDisaster(int kind, int blueKill, int redKill) => StartCoroutine(Disaster(kind, new[] { blueKill, redKill }));

        IEnumerator Disaster(int kind, int[] quota)
        {
            Sfx.Siren();
            const float duration = 4.5f;
            if (kind == 1)
            {
                // Lốc xoáy: mọc lên ở mép sân gần đám đông, lao vào chỗ đông lính, hút lính xung quanh vào,
                // cuốn bay xoay vòng lên trời rồi văng ra. Không rung màn hình để nhìn rõ cột gió.
                Vector3 crowd = CrowdCenter();
                Vector3 fromDir = crowd.sqrMagnitude > 1f ? -crowd.normalized : new Vector3(Mathf.Cos(Random.value * 6.28f), 0f, Mathf.Sin(Random.value * 6.28f));
                fromDir = Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f) * fromDir;
                Vector3 p = Arena.Clamp(crowd + fromDir * 22f);
                var rig = MakeTornado();
                Track(rig.root);
                const float linger = 1.3f; // ở lại thêm để hút nốt người còn thiếu rồi mới tan

                Vector2 coreUv = Vector2.zero, midUv = Vector2.zero, ribbonUv = Vector2.zero;
                float nextKill = 0f, nextGoal = 0f;
                Vector3 goal = crowd;
                bool sweptRest = false;
                for (float t = 0f; t < duration + linger; t += Time.deltaTime)
                {
                    float dt = Time.deltaTime;
                    if (Time.time >= nextGoal) { nextGoal = Time.time + 0.4f; goal = NearestVictim(p, quota, out _) ?? crowd; }
                    Vector3 step = goal - p; step.y = 0f;
                    if (t < duration && step.magnitude > 0.5f) p += step.normalized * Mathf.Min(step.magnitude, 7.5f * dt);
                    p = Arena.Clamp(p);
                    Vector3 wobble = new Vector3(Mathf.Sin(t * 3f), 0f, Mathf.Cos(t * 2.3f)) * 1.2f;
                    float grow = Mathf.Clamp01(t / 0.55f) * Mathf.Clamp01((duration + linger - t) / 0.55f); // mọc lên rồi tan dần
                    float horiz = Mathf.Lerp(0.25f, 1f, grow);

                    if (rig.root != null)
                    {
                        rig.root.transform.position = p + wobble;
                        rig.funnelBody.localScale = new Vector3(horiz, Mathf.Max(0.05f, grow), horiz);
                        rig.groundSuction.localScale = new Vector3(horiz, 1f, horiz);

                        // Xoay các lớp phễu + dải gió 3D + vành mây bão
                        rig.coreLayer.Rotate(0f, 400f * dt, 0f);
                        rig.midLayer.Rotate(0f, 260f * dt, 0f);
                        rig.ribbonLayer.Rotate(0f, 540f * dt, 0f);
                        rig.outerLayer.Rotate(0f, -210f * dt, 0f);
                        rig.cloudCrown.Rotate(0f, 95f * dt, 0f);
                        if (rig.suctionVortex != null) rig.suctionVortex.Rotate(0f, -380f * dt, 0f);
                        if (rig.killRing != null) rig.killRing.Rotate(0f, 120f * dt, 0f);

                        // Cuộn vân gió ngược lên trên & sang ngang tạo cảm giác cuồng phong xé gió rõ rệt
                        coreUv.x = (coreUv.x + 0.55f * dt) % 1f;
                        coreUv.y = (coreUv.y - 0.85f * dt) % 1f;
                        midUv.x = (midUv.x + 1.45f * dt) % 1f;
                        midUv.y = (midUv.y - 1.65f * dt) % 1f;
                        ribbonUv.y = (ribbonUv.y - 2.35f * dt) % 1f;
                        matTornadoCore.mainTextureOffset = coreUv;
                        matTornadoMid.mainTextureOffset = midUv;
                        matTornadoRibbon.mainTextureOffset = ribbonUv;

                        // Cập nhật các mảnh đá/gỗ bị cuốn xoay tròn leo dần lên quanh phễu
                        for (int i = 0; i < rig.debris.Length; i++)
                        {
                            var d = rig.debris[i];
                            d.heightNorm = (d.heightNorm + d.riseSpeed * dt) % 1f;
                            d.angle += d.orbitSpeed * dt;
                            rig.debris[i] = d;
                            float k = Mathf.Lerp(0.06f, 0.88f, d.heightNorm);
                            FunnelProfile(k, TornadoHeight, out Vector3 center, out float fr);
                            float rad = fr + d.radialOffset;
                            d.tr.localPosition = center + new Vector3(Mathf.Cos(d.angle) * rad, 0f, Mathf.Sin(d.angle) * rad);
                            d.tr.Rotate(d.tumble * dt);
                        }
                    }

                    Fx.I.Tornado(p + wobble, Time.time);
                    Transform eye = rig.root != null ? rig.root.transform : null;
                    PullToward(p + wobble, TornadoKillRadius * 2.4f, 3.2f * dt);
                    if (t < duration && Time.time >= nextKill) { nextKill = Time.time + 0.12f; KillNear(p + wobble, TornadoKillRadius, quota, eye); }
                    if (t >= duration && !sweptRest)
                    {
                        // Hết giờ mà chưa đủ số: hút nốt những người gần lốc nhất vào (không chết ngẫu nhiên ở chỗ khác)
                        sweptRest = true;
                        for (int k = 0; k < 2; k++)
                            foreach (var f in NearestFighters((Team)k, p, quota[k])) { f.DieInVortex(eye, 1.35f); quota[k]--; }
                    }
                    yield return null;
                }
                if (rig.root != null) Destroy(rig.root, 0.05f);
            }
            else if (kind == 0)
            {
                // Động đất: 4 cú chấn động ngắn phủ ~75% diện tích sân. Mỗi cú mở khe nứt cả ở chỗ có nạn nhân lẫn
                // rải đều khắp mặt sân, mảng đá trồi lên dọc khe và hàng chục vụn đất đá bật nảy khắp nơi.
                // Sát thương vẫn tính đúng theo quota (40% lính/phe), không đổi.
                const int pulses = 4;
                var cracks = new List<(Vector3 origin, Vector3 dir, float len, float width)>();
                for (int pulse = 0; pulse < pulses; pulse++)
                {
                    CameraRig.I?.Shake(0.9f, 0.35f);

                    // Mở 2–3 khe nứt mỗi nhịp (tổng 9 khe): khe đầu đi qua vùng có nạn nhân, các khe còn lại phủ rộng 75% diện tích sân
                    int newCracks = pulse == 0 ? 3 : 2;
                    for (int c = 0; c < newCracks; c++)
                    {
                        Vector3 focus = c == 0
                            ? (NearestVictim(CrowdCenter() + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f)), quota, out _) ?? RandomSquareInArenaArea(QuakeAreaFraction, 6f))
                            : RandomSquareInArenaArea(QuakeAreaFraction, 6f);
                        float ang = Random.Range(0f, Mathf.PI * 2f);
                        Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                        float len = Random.Range(18f, 28f);
                        float width = Random.Range(2.8f, 3.8f);
                        Vector3 origin = Arena.Clamp(focus - dir * len * 0.5f);
                        cracks.Add((origin, dir, len, width));
                        StartCoroutine(QuakeFissure(origin, ang, len, width, duration + 2.5f - pulse * (duration / pulses), delay: c * 0.08f));
                        int slabs = c == 0 ? 6 : 4; // xếp đều dọc hai mép khe như mặt đất bị xé lật lên
                        for (int s = 0; s < slabs; s++)
                        {
                            float along = (s + 0.5f) / slabs * len * 0.9f + len * 0.05f + Random.Range(-0.6f, 0.6f);
                            float side = (s % 2 == 0 ? 1f : -1f) * width * Random.Range(0.6f, 0.7f);
                            StartCoroutine(RisingSlab(origin + dir * along + new Vector3(-dir.z, 0f, dir.x) * side, dir, side > 0f, duration + 1.5f - pulse * (duration / pulses)));
                        }
                    }

                    // Vụn đất và đá bật nảy dày đặc (14 mảnh/nhịp = 56 mảnh) phủ 75% diện tích sân (chỉ trình diễn, không cộng sát thương)
                    for (int d = 0; d < 14; d++)
                    {
                        var gp = RandomSquareInArenaArea(QuakeAreaFraction, 2.5f);
                        if (d < 7) Fx.I.QuakeBurst(gp, Random.Range(0.95f, 1.55f));
                        StartCoroutine(BouncingRock(gp, Random.Range(0.32f, 1.05f)));
                    }

                    // Người chết: gần khe nứt nhất trước, hất tung khỏi mặt đất
                    for (int t = 0; t < 2; t++)
                    {
                        int n = Mathf.CeilToInt(quota[t] / (float)(pulses - pulse));
                        foreach (var f in NearestToCracks((Team)t, cracks, n))
                        {
                            Vector3 fp = f.transform.position;
                            Fx.I.QuakeBurst(fp, 0.9f);
                            Vector2 r = Random.insideUnitCircle;
                            f.DieFlung(new Vector3(r.x * 2.5f, Random.Range(7f, 10f), r.y * 2.5f));
                            quota[t]--;
                        }
                    }
                    yield return new WaitForSeconds(duration / pulses);
                }
            }
            else
            {
                // Núi lửa phun trào: miệng núi lửa 3D bùng to lên đúng chính giữa sân đấu, cột dung nham + khói đen cuộn cao,
                // bắn tổng 56 mảnh đá lửa & vụn nham thạch phủ ~85% diện tích sân:
                // - 32 viên gây sát thương (giữ nguyên độ sát thương như trước)
                // - 24 viên trình diễn bổ sung cho mưa dung nham phủ rộng hoành tráng (không cộng thêm sát thương).
                Vector3 vent = Vector3.zero; // cố định đúng tâm sân đấu (0, 0, 0)
                quota[0] = quota[1] = 0; // không giết ngẫu nhiên ngoài chỗ đá rơi
                CameraRig.I?.Shake(0.95f, 0.45f);
                StartCoroutine(VolcanoConeAndPlume(vent, duration + 1.2f));
                yield return new WaitForSeconds(0.3f);

                const int damageEjecta = 32;
                const int visualEjecta = 24;
                const int waves = 8;
                int dmgPerWave = damageEjecta / waves;
                int visPerWave = visualEjecta / waves;
                float waveGap = (duration - 0.3f) / waves;
                for (int w = 0; w < waves; w++)
                {
                    if (w == 2 || w == 5) CameraRig.I?.Shake(0.55f, 0.25f);
                    for (int k = 0; k < dmgPerWave + visPerWave; k++)
                    {
                        bool dealsDamage = k < dmgPerWave;
                        Vector3 landing = RandomSquareInArenaArea(VolcanoAreaFraction, 2f);
                        // Tránh rơi đè ngay trong lòng miệng núi lửa
                        if (Flat(landing - vent) < 4.5f)
                            landing = Arena.Clamp(vent + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized * Random.Range(7f, 18f));
                        float sz = dealsDamage ? Random.Range(1.15f, 2.55f) : Random.Range(0.7f, 1.95f);
                        StartCoroutine(VolcanoEjecta(vent + Vector3.up * 4.8f, landing, sz, Random.Range(0f, 0.28f),
                            dealsDamage: dealsDamage, crater: dealsDamage || k % 2 == 0));
                    }
                    yield return new WaitForSeconds(waveGap);
                }
                yield return new WaitForSeconds(1.2f);
            }
            // Còn thiếu thì cho chết ngẫu nhiên để đúng tỉ lệ
            for (int t = 0; t < 2; t++)
                foreach (var f in FighterManager.I.RandomAlive((Team)t, Mathf.Max(0, quota[t]))) { Fx.I.Dust(f.transform.position, 1.5f); f.DieFlung(Vector3.up * 5f); }
        }

        /// <summary>Vết nứt địa chấn xé toạc mặt sân với rãnh tối và viền sáng cam-hổ phách, tự mờ sạch sau động đất.</summary>
        IEnumerator QuakeFissure(Vector3 origin, float angleRad, float length, float width, float totalLifetime, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            EnsureVfxResources();

            var root = Track(new GameObject("QuakeFissure"));
            root.transform.position = new Vector3(origin.x, 0f, origin.z);
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));
            root.transform.rotation = Quaternion.LookRotation(dir);

            var chasm = MakeVfxMesh("Chasm", root.transform, fissureMesh, matFissureDark);
            chasm.transform.localPosition = new Vector3(0f, 0.058f, 0f);
            var chasmR = chasm.GetComponent<Renderer>();

            var glow = MakeVfxMesh("SeismicGlow", root.transform, fissureMesh, matFissureGlow);
            glow.transform.localPosition = new Vector3(0f, 0.066f, 0f);
            var glowR = glow.GetComponent<Renderer>();

            const float ripTime = 0.38f;
            float elapsed = 0f;
            float nextDust = 0f;
            while (elapsed < totalLifetime && root != null)
            {
                elapsed += Time.deltaTime;
                float rip = Mathf.Clamp01(elapsed / ripTime);
                float curLen = Mathf.Lerp(0.4f, length, 1f - Mathf.Pow(1f - rip, 2.2f));
                chasm.transform.localScale = new Vector3(width, 1f, curLen);
                glow.transform.localScale = new Vector3(width * 0.9f, 1f, curLen); // viền cam nằm gọn trong mép nứt, không loang ra cỏ

                if (rip < 1f && Time.time >= nextDust)
                {
                    nextDust = Time.time + 0.09f;
                    Vector3 tip = root.transform.position + root.transform.forward * curLen;
                    Fx.I.QuakeBurst(tip, 0.85f);
                }

                float norm = Mathf.Clamp01(elapsed / totalLifetime);
                float alpha = norm < 0.72f ? 1f : Mathf.Lerp(1f, 0f, (norm - 0.72f) / 0.28f);
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 10f + angleRad * 3f);

                SetBlockColor(chasmR, new Color(0.35f, 0.3f, 0.28f, alpha)); // rãnh tối đen đặc, sắc cạnh
                SetBlockColor(glowR, ToLinearColor(new Color(1f, 0.45f, 0.06f, alpha * 0.55f), 1.15f * pulse)); // ánh dung nham dịu ở đáy rãnh
                yield return null;
            }
            if (root != null) Destroy(root);
        }

        /// <summary>count lính của một phe đứng gần các khe nứt nhất.</summary>
        static List<Fighter> NearestToCracks(Team team, List<(Vector3 origin, Vector3 dir, float len, float width)> cracks, int count)
        {
            var list = new List<Fighter>(FighterManager.I.List(team));
            if (count <= 0 || list.Count == 0) return new List<Fighter>();
            float Dist(Fighter f)
            {
                float best = float.MaxValue;
                Vector3 p = f.transform.position;
                foreach (var c in cracks)
                {
                    Vector3 rel = p - c.origin; rel.y = 0f;
                    float along = Mathf.Clamp(Vector3.Dot(rel, c.dir), 0f, c.len);
                    best = Mathf.Min(best, Flat(rel - c.dir * along) - c.width * 0.5f);
                }
                return best;
            }
            var dist = new Dictionary<Fighter, float>();
            foreach (var f in list) dist[f] = Dist(f);
            list.Sort((x, y) => dist[x].CompareTo(dist[y]));
            if (list.Count > count) list.RemoveRange(count, list.Count - count);
            return list;
        }

        /// <summary>Mảng đất đá trồi bật lên dọc mép khe nứt, nghiêng ra ngoài, rồi lún xuống khi động đất tan.</summary>
        IEnumerator RisingSlab(Vector3 at, Vector3 crackDir, bool rightSide, float life)
        {
            EnsureVfxResources();
            var go = Track(new GameObject("QuakeSlab"));
            go.AddComponent<MeshFilter>().sharedMesh = debrisMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = matDebrisRock;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            Vector3 size = new Vector3(Random.Range(2.2f, 3.2f), Random.Range(2.4f, 3.4f), Random.Range(2.6f, 3.8f));
            go.transform.localScale = size;
            Quaternion rot = Quaternion.LookRotation(crackDir) * Quaternion.Euler(0f, Random.Range(-20f, 20f), (rightSide ? -1f : 1f) * Random.Range(18f, 32f));
            go.transform.rotation = rot;
            Vector3 down = new Vector3(at.x, -size.y * 0.5f, at.z), up = new Vector3(at.x, size.y * 0.08f, at.z);
            go.transform.position = down;
            Fx.I.Dust(at, 1.4f);
            const float rise = 0.22f, sink = 0.6f;
            for (float t = 0f; t < life && go != null; t += Time.deltaTime)
            {
                float k;
                if (t < rise) k = 1f - Mathf.Pow(1f - t / rise, 3f);
                else if (t > life - sink) k = Mathf.Clamp01((life - t) / sink);
                else k = 1f;
                go.transform.position = Vector3.LerpUnclamped(down, up, k);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        /// <summary>Tảng đá / vụn đất bật nảy tung lên mặt sân trong Động Đất.</summary>
        IEnumerator BouncingRock(Vector3 origin, float scale = -1f)
        {
            EnsureVfxResources();
            var go = Track(new GameObject("QuakeRock"));
            go.AddComponent<MeshFilter>().sharedMesh = debrisMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = matDebrisRock;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            if (scale <= 0f) scale = Random.Range(0.45f, 0.85f);
            go.transform.localScale = Vector3.one * scale;
            Vector3 pos = origin + Vector3.up * 0.3f;
            Vector3 vel = new Vector3(Random.Range(-4.5f, 4.5f), Random.Range(7.5f, 12.5f), Random.Range(-4.5f, 4.5f));
            Vector3 spin = Random.onUnitSphere * 420f;
            int bounces = 0;

            for (float t = 0f; t < 1.35f && go != null; t += Time.deltaTime)
            {
                float dt = Time.deltaTime;
                vel.y -= 26f * dt;
                pos += vel * dt;
                if (pos.y < 0.25f)
                {
                    pos.y = 0.25f;
                    vel.y = Mathf.Abs(vel.y) * 0.45f;
                    vel.x *= 0.7f; vel.z *= 0.7f;
                    if (bounces == 0) Fx.I.Dust(pos, 0.9f);
                    bounces++;
                }
                go.transform.position = pos;
                go.transform.Rotate(spin * dt);
                float fadeScale = t > 1.0f ? Mathf.Lerp(scale, 0.01f, (t - 1.0f) / 0.35f) : scale;
                go.transform.localScale = Vector3.one * fadeScale;
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        // ---------------- Cấu trúc Lốc Xoáy sắc nét ----------------

        struct DebrisOrbit
        {
            public Transform tr;
            public float heightNorm, angle, orbitSpeed, riseSpeed, radialOffset;
            public Vector3 tumble;
        }

        struct TornadoRig
        {
            public GameObject root;
            public Transform funnelBody, coreLayer, midLayer, ribbonLayer, outerLayer, cloudCrown;
            public Transform groundSuction, suctionVortex, killRing;
            public DebrisOrbit[] debris;
        }

        /// <summary>
        /// Cột lốc xoáy tương phản cao: lõi bão xanh-xám đậm (#26384C) + lớp gió xoắn sáng (#C8E4F8)
        /// + 4 dải lụa gió xoắn ốc 3D nổi bật + mũ mây bão + vòng hút mặt đất 5m + 9 mảnh vụn bay xoay quanh.
        /// </summary>
        TornadoRig MakeTornado()
        {
            EnsureVfxResources();
            var root = new GameObject("Tornado");

            var body = new GameObject("FunnelBody").transform;
            body.SetParent(root.transform, false);

            var core = MakeVfxMesh("Core", body, funnelMesh, matTornadoCore).transform;
            core.localScale = new Vector3(0.78f, 1f, 0.78f);

            var mid = MakeVfxMesh("Mid", body, funnelMesh, matTornadoMid).transform;
            mid.localScale = new Vector3(1.0f, 1f, 1.0f);

            var ribbons = MakeVfxMesh("Ribbons", body, ribbonHelixMesh, matTornadoRibbon).transform;
            ribbons.localScale = Vector3.one;

            var outer = MakeVfxMesh("OuterGust", body, funnelMesh, matTornadoOuter).transform;
            outer.localScale = new Vector3(1.13f, 0.98f, 1.13f);

            // Vành mây bão bán trong suốt xoáy mềm trên đỉnh phễu (không dùng khối đá đặc che tầm nhìn)
            var crown = new GameObject("CloudCrown").transform;
            crown.SetParent(body, false);
            crown.localPosition = new Vector3(0f, 14.0f, 0f);

            var cloudLow = MakeVfxMesh("StormCloudLow", crown, discMesh, matTornadoCloudDark);
            cloudLow.transform.localPosition = new Vector3(0f, -0.35f, 0f);
            cloudLow.transform.localScale = new Vector3(7.6f, 1f, 7.6f);

            var cloudMid = MakeVfxMesh("StormCloudMid", crown, discMesh, matTornadoCloudDark);
            cloudMid.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            cloudMid.transform.localRotation = Quaternion.Euler(0f, 65f, 0f);
            cloudMid.transform.localScale = new Vector3(9.0f, 1f, 9.0f);

            var cloudRim = MakeVfxMesh("StormCloudRim", crown, discMesh, matTornadoCloudRim);
            cloudRim.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            cloudRim.transform.localRotation = Quaternion.Euler(0f, 145f, 0f);
            cloudRim.transform.localScale = new Vector3(8.2f, 1f, 8.2f);

            // 28 mảnh đá, gỗ và mảnh vỡ to nhỏ bay xoay dày đặc quanh toàn thân cột lốc xoáy
            const int debrisCount = 28;
            var debris = new DebrisOrbit[debrisCount];
            for (int i = 0; i < debrisCount; i++)
            {
                bool wood = i % 3 == 0;
                var chunk = MakeVfxMesh($"Debris_{i}", body, debrisMesh, wood ? matDebrisWood : matDebrisRock);
                float sz = Random.Range(0.7f, 1.75f);
                chunk.transform.localScale = wood
                    ? new Vector3(0.36f, 0.24f, 1.4f) * sz
                    : new Vector3(0.62f, 0.52f, 0.7f) * sz;
                debris[i] = new DebrisOrbit
                {
                    tr = chunk.transform,
                    heightNorm = (float)i / debrisCount,
                    angle = i * 1.1f,
                    orbitSpeed = Random.Range(5.2f, 9.2f),
                    riseSpeed = Random.Range(0.18f, 0.34f),
                    radialOffset = Random.Range(0.35f, 2.3f),
                    tumble = new Vector3(Random.Range(200f, 420f), Random.Range(200f, 420f), Random.Range(140f, 320f)),
                };
            }

            // Dưới chân lốc chỉ giữ bóng bão mờ tự nhiên, bỏ hẳn các vòng tròn 2D phẳng
            var ground = new GameObject("GroundSuction").transform;
            ground.SetParent(root.transform, false);

            var shadow = MakeVfxMesh("StormShadow", ground, discMesh, matTornadoShadow);
            shadow.transform.localPosition = new Vector3(0f, 0.055f, 0f);
            shadow.transform.localScale = Vector3.one * (TornadoBaseRadius * 0.9f);

            root.transform.localScale = Vector3.one * TornadoScale;

            return new TornadoRig
            {
                root = root,
                funnelBody = body,
                coreLayer = core,
                midLayer = mid,
                ribbonLayer = ribbons,
                outerLayer = outer,
                cloudCrown = crown,
                groundSuction = ground,
                suctionVortex = null,
                killRing = null,
                debris = debris,
            };
        }

        void KillNear(Vector3 center, float radius, int[] quota, Transform vortex)
        {
            for (int t = 0; t < 2; t++)
            {
                if (quota[t] <= 0) continue;
                var list = FighterManager.I.List((Team)t);
                for (int i = list.Count - 1; i >= 0 && quota[t] > 0; i--)
                {
                    if (i >= list.Count) continue;
                    var f = list[i];
                    Vector3 d = f.transform.position - center; d.y = 0f;
                    if (d.sqrMagnitude > radius * radius) continue;
                    Fx.I.VortexPull(f.transform.position);
                    f.DieInVortex(vortex, 1.35f); // bị nhấc bổng, xoay nhiều vòng bám thân phễu rồi văng ra
                    quota[t]--;
                }
            }
        }

        /// <summary>Lính trong vùng hút bị kéo dần về phía tâm lốc.</summary>
        static void PullToward(Vector3 center, float radius, float maxStep)
        {
            for (int t = 0; t < 2; t++)
                foreach (var f in FighterManager.I.List((Team)t))
                {
                    Vector3 d = center - f.transform.position; d.y = 0f;
                    float m = d.magnitude;
                    if (m > radius || m < 0.01f) continue;
                    f.Nudge(d / m * maxStep * (1f - m / radius) * 2f);
                }
        }

        /// <summary>Tâm của toàn bộ lính trên sân (không có ai thì giữa sân).</summary>
        static Vector3 CrowdCenter()
        {
            Vector3 sum = Vector3.zero; int n = 0;
            for (int t = 0; t < 2; t++) foreach (var f in FighterManager.I.List((Team)t)) { sum += f.transform.position; n++; }
            return n > 0 ? sum / n : Vector3.zero;
        }

        /// <summary>Lính gần nhất thuộc phe còn phải mất người (để thảm họa đi tới đúng chỗ có nạn nhân).</summary>
        static Vector3? NearestVictim(Vector3 from, int[] quota, out Fighter who)
        {
            who = null; float best = float.MaxValue;
            for (int t = 0; t < 2; t++)
            {
                if (quota[t] <= 0) continue;
                foreach (var f in FighterManager.I.List((Team)t))
                {
                    float d = Flat(f.transform.position - from);
                    if (d < best) { best = d; who = f; }
                }
            }
            return who != null ? who.transform.position : (Vector3?)null;
        }

        /// <summary>count lính gần điểm nhất của một phe.</summary>
        static List<Fighter> NearestFighters(Team team, Vector3 from, int count)
        {
            var list = new List<Fighter>(FighterManager.I.List(team));
            list.Sort((x, y) => Flat(x.transform.position - from).CompareTo(Flat(y.transform.position - from)));
            if (list.Count > count) list.RemoveRange(Mathf.Max(0, count), list.Count - Mathf.Max(0, count));
            return list;
        }

        /// <summary>Miệng núi lửa 3D low-poly trồi bùng lên ở giữa sân, phun cột dung nham + khói đen khổng lồ liên tục.</summary>
        IEnumerator VolcanoConeAndPlume(Vector3 vent, float totalSeconds)
        {
            EnsureVfxResources();
            var root = Track(new GameObject("VolcanoVent"));
            root.transform.position = new Vector3(vent.x, 0f, vent.z);

            var coneGo = MakeVfxMesh("ConeBody", root.transform, volcanoConeMesh, matVolcanoRock);
            coneGo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            var calderaGo = MakeVfxMesh("CalderaLava", root.transform, discMesh, matCraterMagma);
            calderaGo.transform.localPosition = new Vector3(0f, 5.2f, 0f);
            calderaGo.transform.localScale = Vector3.one * 2.65f;
            var calderaR = calderaGo.GetComponent<Renderer>();

            Fx.I.Explosion(vent + Vector3.up * 2f, 2.4f);
            Sfx.Explosion(1f);
            StartCoroutine(ImpactShockwave(vent, 10f, 0.55f));
            StartCoroutine(ScorchedCrater(vent, 6.2f, totalSeconds + 3.5f, true));

            const float riseDur = 0.45f, sinkDur = 0.85f;
            float nextBurst = 0f;
            for (float t = 0f; t < totalSeconds && root != null; t += Time.deltaTime)
            {
                float yScale;
                if (t < riseDur) yScale = 1f - Mathf.Pow(1f - t / riseDur, 3f);
                else if (t > totalSeconds - sinkDur) yScale = Mathf.Clamp01((totalSeconds - t) / sinkDur);
                else yScale = 1f;

                root.transform.localScale = new Vector3(Mathf.Lerp(0.6f, 1f, yScale), Mathf.Max(0.05f, yScale), Mathf.Lerp(0.6f, 1f, yScale));

                float pulse = 0.85f + 0.25f * Mathf.Sin(Time.time * 12f);
                SetBlockColor(calderaR, ToLinearColor(new Color(1f, 0.72f, 0.14f, 1f), 2.8f * pulse));

                if (t < totalSeconds - sinkDur)
                {
                    Vector3 mouth = vent + Vector3.up * (5.2f * yScale);
                    Fx.I.LavaFountain(mouth, 1.5f);
                    if (Time.time >= nextBurst)
                    {
                        nextBurst = Time.time + 0.45f;
                        Fx.I.Explosion(mouth, 1.25f);
                        Fx.I.SmokeTrail(mouth + Vector3.up * 1.5f, 3.6f);
                    }
                }
                yield return null;
            }
            if (root != null) Destroy(root);
        }

        /// <summary>Mảnh đá lửa lớn nhỏ bắn vọt parabol từ miệng núi lửa lao ngẫu nhiên khắp sân; chỉ viên dealsDamage mới giết lính.</summary>
        IEnumerator VolcanoEjecta(Vector3 from, Vector3 to, float size, float delay, bool dealsDamage = true, bool crater = true)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            EnsureVfxResources();

            var carrier = Track(new GameObject("VolcanoBomb"));
            var prefab = GameAssets.I.meteorPrefab;
            var rock = prefab != null ? Instantiate(prefab, carrier.transform, false) : MakeVfxMesh("Rock", carrier.transform, debrisMesh, MeteorGlow());
            if (prefab != null)
            {
                rock.transform.SetParent(carrier.transform, false);
                foreach (var col in rock.GetComponentsInChildren<Collider>()) Destroy(col);
                float h = FighterManager.MeasureHeight(rock);
                rock.transform.localScale *= size / Mathf.Max(0.01f, h);
                SetMat(rock, MeteorGlow());
            }
            else
            {
                rock.transform.localScale = Vector3.one * (size * 1.15f);
            }

            var trail = carrier.AddComponent<TrailRenderer>();
            trail.sharedMaterial = matMeteorTrail;
            trail.time = 0.34f;
            trail.minVertexDistance = 0.25f;
            trail.startWidth = size * 0.75f;
            trail.endWidth = 0.08f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.colorGradient = meteorTrailGradient;

            float dist = Flat(to - from);
            float flight = Mathf.Lerp(0.75f, 1.25f, Mathf.InverseLerp(5f, 32f, dist));
            float arcHeight = Mathf.Lerp(11f, 20f, Mathf.InverseLerp(5f, 32f, dist));
            Vector3 spin = Random.onUnitSphere * 420f;
            float fxAccum = 0f;

            for (float t = 0f; t < 1f && carrier != null; t += Time.deltaTime / flight)
            {
                float p = Mathf.Clamp01(t);
                Vector3 pos = Vector3.Lerp(from, to, p);
                pos.y += Mathf.Sin(p * Mathf.PI) * arcHeight;
                carrier.transform.position = pos;
                if (rock != null) rock.transform.Rotate(spin * Time.deltaTime);

                fxAccum += Time.deltaTime;
                if (fxAccum >= 0.03f)
                {
                    fxAccum = 0f;
                    Fx.I.FireTrail(pos, size * 0.85f);
                    Fx.I.SmokeTrail(pos, size * 0.9f);
                }
                yield return null;
            }

            if (carrier != null)
            {
                if (rock != null) rock.SetActive(false);
                Destroy(carrier, 0.3f);
            }

            float impactRadius = Mathf.Lerp(2.6f, 3.6f, Mathf.InverseLerp(1.1f, 2.6f, size));
            Fx.I.Explosion(to, size * 0.72f);
            if (dealsDamage) Sfx.Explosion(0.45f);
            if (dealsDamage || crater) StartCoroutine(ImpactShockwave(to, impactRadius * 1.55f, 0.42f));
            if (crater) StartCoroutine(ScorchedCrater(to, impactRadius * 0.9f, 4.2f, true));

            if (!dealsDamage) yield break;

            // Đập trúng lính nào (cả 2 phe) trong vùng nổ thì hất văng chết ngay (chừa tối thiểu disasterMinPerTeam/phe)
            int minKeep = GameSettings.Current != null ? GameSettings.Current.disasterMinPerTeam : 3;
            for (int tm = 0; tm < 2; tm++)
            {
                var list = FighterManager.I.List((Team)tm);
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (list.Count <= minKeep) break;
                    if (i >= list.Count) continue;
                    var f = list[i];
                    Vector3 d = f.transform.position - to; d.y = 0f;
                    if (d.sqrMagnitude > impactRadius * impactRadius) continue;
                    Vector3 outDir = d.sqrMagnitude > 0.01f ? d.normalized : new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized;
                    f.DieFlung(outDir * 4f + Vector3.up * Random.Range(7.5f, 11f));
                }
            }
        }

        // ---------------- Tiện ích ----------------

        void Announce(EffectDef def, Team team, Viewer by, int amount, Transform target, Vector3 position)
        {
            GameEvents.RaiseEffectStarted(new EffectNotice
            {
                Team = team, EffectId = def.Id, DisplayName = def.DisplayName, Tier = def.Tier,
                Amount = amount, By = by, Position = position, Target = target,
            });
            if (def.Tier >= 3) Sfx.Gift();
            if (def.Tier >= 1 && def.Tier < 4) // quà lớn đã có banner mang đúng icon đó, không thả thêm icon giữa sân
            {
                Vector3 at = target != null ? target.position + Vector3.up * (def.Tier >= 5 ? 6f : 3.2f) : position + Vector3.up * 3f;
                Fx.I.IconPop(GameAssets.I.EffectIcon(def.Id), at, def.Tier >= 4 ? 3.2f : 1.6f);
            }
            if (def.Tier >= 3 && by != null)
                GameEvents.RaiseNotice($"{by.Nickname}: {def.DisplayName} cho phe {team.DisplayName()}!", NoticeKind.Gift);
        }

        /// <summary>
        /// Tia sét khổng lồ, rộng và lâu hơn (~0,85s): quầng xanh sáng rộng + lõi trắng + 3–5 nhánh phụ tỏa rộng,
        /// chớp mạnh hai nhịp rồi tắt mượt.
        /// </summary>
        IEnumerator Bolt(Vector3 at)
        {
            const int n = 16;
            Vector3 top = at + new Vector3(Random.Range(-5.5f, 5.5f), 36f, Random.Range(-5.5f, 5.5f));
            var path = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                path[i] = Vector3.Lerp(top, at, t);
                if (i > 0 && i < n - 1) path[i] += new Vector3(Random.Range(-2.4f, 2.4f), 0f, Random.Range(-2.4f, 2.4f)) * (1f - t * 0.45f);
            }

            var lines = new List<(LineRenderer lr, float width)>();
            var root = Track(new GameObject("Bolt"));
            lines.Add((BoltLine(root.transform, path, new Color(0.30f, 0.58f, 1f, 0.36f), MainTaper), 2.4f));  // quầng rộng
            lines.Add((BoltLine(root.transform, path, new Color(0.58f, 0.85f, 1f, 0.86f), MainTaper), 1.05f)); // thân chính
            lines.Add((BoltLine(root.transform, path, Color.white, MainTaper), 0.45f));                         // lõi chói
            int branches = Random.Range(3, 6);
            for (int b = 0; b < branches; b++)
            {
                int from = Random.Range(3, n - 4);
                var br = new Vector3[6];
                Vector3 dir = new Vector3(Random.Range(-1.2f, 1.2f), -1.0f, Random.Range(-1.2f, 1.2f)).normalized;
                br[0] = path[from];
                for (int k = 1; k < br.Length; k++) br[k] = br[k - 1] + dir * Random.Range(2.0f, 3.2f) + new Vector3(Random.Range(-1.1f, 1.1f), 0f, Random.Range(-1.1f, 1.1f));
                lines.Add((BoltLine(root.transform, br, new Color(0.78f, 0.92f, 1f, 0.92f), BranchTaper), 0.65f));
            }

            const float life = 0.85f;
            for (float t = 0f; t < life && root != null; t += Time.deltaTime)
            {
                bool off = (t > 0.12f && t < 0.17f) || (t > 0.32f && t < 0.36f); // nháy mạnh 2 nhịp
                float fade = 1f - Mathf.Clamp01((t - 0.36f) / (life - 0.36f));
                foreach (var (lr, w) in lines)
                {
                    lr.enabled = !off;
                    lr.widthMultiplier = w * Mathf.Lerp(0.28f, 1f, fade);
                }
                yield return null;
            }
            if (root != null) Destroy(root);
        }

        // Thân sét thon từ trên mây xuống, phình nhẹ gần chỗ đánh; nhánh phụ nhọn dần về đầu mút
        static readonly AnimationCurve MainTaper = new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0.8f));
        static readonly AnimationCurve BranchTaper = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.05f));

        static LineRenderer BoltLine(Transform parent, Vector3[] pts, Color color, AnimationCurve taper)
        {
            var go = new GameObject("BoltLine");
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = pts.Length;
            lr.SetPositions(pts);
            lr.widthCurve = taper;
            lr.numCapVertices = 3;
            lr.numCornerVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            // Vật liệu hạt cộng sáng nhận màu từng đường: quầng xanh + lõi trắng chồng lên nhau thành tia rực
            EnsureVfxResources();
            var mat = matSolidAdditive != null ? matSolidAdditive : GameAssets.I.boltMaterial;
            if (mat != null) lr.sharedMaterial = mat;
            lr.startColor = lr.endColor = color;
            return lr;
        }

        /// <summary>Thêm vòng màu phe dưới chân để biết xe tăng/robot của phe nào.</summary>
        static void AddTeamRing(GameObject root, Team team, float radius)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            ring.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
            var r = ring.GetComponent<Renderer>();
            r.sharedMaterial = TeamMaterials.Ring(team);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        GameObject MakeTank(Team team)
        {
            var a = GameAssets.I;
            if (a.tankPrefab == null) return MakeBox(team, new Vector3(2f, 1.2f, 3f), $"Tank_{team}");
            var root = new GameObject($"Tank_{team}");
            var model = Instantiate(a.tankPrefab, root.transform, false);
            model.transform.localRotation = Quaternion.Euler(0f, a.tankYawOffset, 0f) * model.transform.localRotation; // model gốc quay ngược
            TeamMaterials.DressVehicle(model, team); // thân màu phe, kim loại màu phe đậm, xích đen
            var b = Bounds(model);
            float length = Mathf.Max(b.size.x, b.size.z);
            if (length > 0.01f) model.transform.localScale *= a.tankLength / length;
            b = Bounds(model);
            model.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z); // tâm xe về gốc, bánh chạm đất
            foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
            AddHollowTeamRing(root, team, 2.35f);
            return Track(root);
        }

        /// <summary>Vòng rỗng màu phe sắc nét đặt sát mặt đất quanh xe tăng để nổi bật từ góc nhìn 55°.</summary>
        static void AddHollowTeamRing(GameObject root, Team team, float radius)
        {
            EnsureVfxResources();
            var ring = MakeVfxMesh("TeamGroundRing", root.transform, ringMesh, team == Team.Blue ? matTeamRingBlue : matTeamRingRed);
            ring.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            ring.transform.localScale = new Vector3(radius, 1f, radius);
        }

        GameObject MakeRobot(Team team, out Animator anim)
        {
            var a = GameAssets.I;
            anim = null;
            if (a.robotPrefab == null) return MakeBox(team, new Vector3(3f, 7f, 3f), $"Robot_{team}");
            var root = new GameObject($"Robot_{team}");
            var model = Instantiate(a.robotPrefab, root.transform, false);
            float h = FighterManager.MeasureHeight(model);
            if (h > 0.01f) model.transform.localScale *= a.robotHeight / h;
            TeamMaterials.MakeMatte(model, a.RobotTexture(team)); // họa tiết đã tô lại theo phe: sơn màu phe, chi tiết vàng, kim loại xám
            foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
            anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = a.robotController;
            anim.applyRootMotion = false;
            return Track(root);
        }

        /// <summary>Cắm cờ màu phe (Kenney Castle Kit) lên xe tăng/robot.</summary>
        static void AttachFlag(GameObject root, Team team, Vector3 localPos, float height)
        {
            var prefab = GameAssets.I.flagPrefab;
            if (prefab == null) return;
            var f = Instantiate(prefab, root.transform, false);
            f.name = "TeamFlag";
            float h = FighterManager.MeasureHeight(f);
            if (h > 0.01f) f.transform.localScale *= height / h;
            f.transform.localPosition = localPos;
            foreach (var c in f.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var r in f.GetComponentsInChildren<Renderer>())
            {
                var arr = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < arr.Length; i++) arr[i] = TeamMaterials.Flag(team);
                r.sharedMaterials = arr;
            }
        }

        GameObject MakeBox(Team team, Vector3 size, string name)
        {
            var go = new GameObject(name);
            var hull = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(hull.GetComponent<Collider>());
            hull.transform.SetParent(go.transform, false);
            hull.transform.localScale = size;
            hull.transform.localPosition = Vector3.up * size.y * 0.5f;
            SetMat(go, GameAssets.I.TeamMaterial(team));
            return Track(go);
        }

        static Bounds Bounds(GameObject go)
        {
            bool has = false; Bounds b = default;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds); }
            return b;
        }

        static void SetMat(GameObject go, Material mat)
        {
            if (mat == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
        }

        static GameObject MakeVfxMesh(string name, Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        void SetBlockColor(Renderer r, Color linearColor)
        {
            if (r == null) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            mpb.SetColor(BaseColorId, linearColor);
            r.SetPropertyBlock(mpb);
        }

        static Color ToLinearColor(Color srgb, float hdrMultiplier = 1f)
        {
            Color lin = srgb.linear;
            return new Color(lin.r * hdrMultiplier, lin.g * hdrMultiplier, lin.b * hdrMultiplier, srgb.a);
        }

        // ---------------- Tài nguyên VFX tạo một lần & dùng chung ----------------

        static bool vfxReady;
        static Mesh thinRingMesh, volcanoConeMesh;
        static Mesh ringMesh, discMesh, suctionRingMesh, plasmaConeMesh, funnelMesh, ribbonHelixMesh, fissureMesh, debrisMesh;
        static Texture2D solidWhiteTex, softDiscTex, plasmaShellTex, meteorTrailTex;
        static Texture2D craterScorchTex, craterMagmaTex, magmaSplashTex, magmaSplashGlowTex;
        static Texture2D windCoreTex, windStreakTex, ribbonTex, suctionRingTex, stormCloudTex, fissureDarkTex, fissureGlowTex;
        static Material meteorGlow, matSolidAdditive, matSolidAlpha, matPlasmaOuter, matPlasmaCore, matMeteorTrail;
        static Material matCraterScorch, matCraterMagma, matMagmaSplashBase, matMagmaSplashGlow;
        static Material matTornadoCore, matTornadoMid, matTornadoRibbon, matTornadoOuter, matTornadoSuction, matTornadoKillRing, matTornadoShadow;
        static Material matTornadoCloudDark, matTornadoCloudRim, matDebrisRock, matDebrisWood, matVolcanoRock, matFissureDark, matFissureGlow;
        static Material matTeamRingBlue, matTeamRingRed;
        static Gradient meteorTrailGradient;

        static void EnsureVfxResources()
        {
            if (vfxReady && ringMesh != null && matTornadoCore != null) return;
            vfxReady = true;

            // Meshes
            ringMesh = BuildFlatRing(0.88f, 1.0f, 48, "VfxRing");
            thinRingMesh = BuildFlatRing(0.975f, 1.0f, 96, "VfxThinRing"); // sóng địa chấn bán kính lớn: vòng mảnh
            discMesh = BuildFlatDisc(1.0f, 40, "VfxDisc");
            suctionRingMesh = BuildPlanarAnnulus(0.18f, 1.0f, 48, "VfxSuctionAnnulus");
            plasmaConeMesh = BuildPlasmaCone(20, 14);
            funnelMesh = BuildFunnel(TornadoHeight, 36, 22, 1.75f);
            ribbonHelixMesh = BuildRibbonHelices(TornadoHeight, 4, 44);
            fissureMesh = BuildFissureStrip(18);
            debrisMesh = BuildDebrisChunk();
            volcanoConeMesh = BuildVolcanoConeMesh(5.8f, 2.7f, 5.5f, 12);

            // Textures
            solidWhiteTex = BuildSolidWhiteTexture();
            softDiscTex = BuildSoftDiscTexture();
            plasmaShellTex = BuildPlasmaShellTexture();
            meteorTrailTex = BuildMeteorTrailTexture();
            BuildCraterTextures(out craterScorchTex, out craterMagmaTex);
            BuildMagmaSplashTextures(out magmaSplashTex, out magmaSplashGlowTex);
            windCoreTex = BuildWindCoreTexture();
            windStreakTex = BuildWindStreakTexture();
            ribbonTex = BuildRibbonTexture();
            suctionRingTex = BuildSuctionRingTexture();
            stormCloudTex = BuildStormCloudTexture();
            BuildFissureTextures(out fissureDarkTex, out fissureGlowTex);

            // Materials (sao chép từ fxAdditiveMaterial / fxSmokeMaterial để đảm bảo URP shader luôn có mặt trong bản build)
            matSolidAdditive = CloneParticleMat("Vfx_SolidAdd", additive: true, solidWhiteTex, Color.white);
            matSolidAlpha = CloneParticleMat("Vfx_SolidAlpha", additive: false, solidWhiteTex, Color.white);
            matPlasmaOuter = CloneParticleMat("Vfx_PlasmaOuter", additive: true, plasmaShellTex, new Color(1.0f, 0.30f, 0.04f, 0.46f));
            matPlasmaCore = CloneParticleMat("Vfx_PlasmaCore", additive: true, plasmaShellTex, new Color(1.0f, 0.65f, 0.16f, 0.42f));
            matMeteorTrail = CloneParticleMat("Vfx_MeteorTrail", additive: true, meteorTrailTex, new Color(1.35f, 1.35f, 1.35f, 0.92f));

            matCraterScorch = CloneParticleMat("Vfx_CraterScorch", additive: false, craterScorchTex, Color.white);
            matCraterMagma = CloneParticleMat("Vfx_CraterMagma", additive: true, craterMagmaTex, Color.white);
            matMagmaSplashBase = CloneParticleMat("Vfx_MagmaSplashBase", additive: false, magmaSplashTex, Color.white);
            matMagmaSplashGlow = CloneParticleMat("Vfx_MagmaSplashGlow", additive: true, magmaSplashGlowTex, Color.white);

            // Lốc xoáy: màu bão xanh-xám đậm rõ nét, tương phản mạnh trên nền sân cỏ
            matTornadoCore = CloneParticleMat("Vfx_TornadoCore", additive: false, windCoreTex, new Color(0.14f, 0.22f, 0.32f, 0.96f));
            matTornadoMid = CloneParticleMat("Vfx_TornadoMid", additive: false, windStreakTex, new Color(0.45f, 0.68f, 0.85f, 0.84f));
            matTornadoRibbon = CloneParticleMat("Vfx_TornadoRibbon", additive: true, ribbonTex, new Color(0.68f, 0.88f, 1.0f, 0.58f));
            matTornadoOuter = CloneParticleMat("Vfx_TornadoOuter", additive: false, windStreakTex, new Color(0.42f, 0.54f, 0.64f, 0.44f));
            matTornadoSuction = CloneParticleMat("Vfx_TornadoSuction", additive: false, suctionRingTex, new Color(0.62f, 0.91f, 1.0f, 0.68f));
            matTornadoKillRing = CloneParticleMat("Vfx_TornadoKillRing", additive: false, solidWhiteTex, new Color(0.32f, 0.84f, 1.0f, 0.82f));
            matTornadoShadow = CloneParticleMat("Vfx_TornadoShadow", additive: false, softDiscTex, new Color(0.06f, 0.10f, 0.16f, 0.42f));

            matTornadoCloudDark = CloneParticleMat("Vfx_TornadoCloudDark", additive: false, stormCloudTex, new Color(0.12f, 0.20f, 0.30f, 0.62f));
            matTornadoCloudRim = CloneParticleMat("Vfx_TornadoCloudRim", additive: false, stormCloudTex, new Color(0.55f, 0.76f, 0.92f, 0.44f));
            matDebrisRock = MakeLitMat("Vfx_DebrisRock", new Color(0.28f, 0.32f, 0.36f), 0.1f);
            matDebrisWood = MakeLitMat("Vfx_DebrisWood", new Color(0.58f, 0.38f, 0.20f), 0.12f);
            matVolcanoRock = MakeLitMat("Vfx_VolcanoRock", new Color(0.22f, 0.14f, 0.12f), 0.08f);

            matFissureDark = CloneParticleMat("Vfx_FissureDark", additive: false, fissureDarkTex, Color.white);
            matFissureGlow = CloneParticleMat("Vfx_FissureGlow", additive: true, fissureGlowTex, Color.white);

            matTeamRingBlue = CloneParticleMat("Vfx_TeamRingBlue", additive: true, solidWhiteTex, new Color(0.26f, 0.68f, 1.35f, 0.85f));
            matTeamRingRed = CloneParticleMat("Vfx_TeamRingRed", additive: true, solidWhiteTex, new Color(1.35f, 0.28f, 0.24f, 0.85f));

            meteorTrailGradient = new Gradient();
            meteorTrailGradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.97f, 0.82f), 0f),
                    new GradientColorKey(new Color(1f, 0.62f, 0.12f), 0.26f),
                    new GradientColorKey(new Color(0.95f, 0.20f, 0.04f), 0.65f),
                    new GradientColorKey(new Color(0.45f, 0.06f, 0.02f), 1f),
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.92f, 0.3f),
                    new GradientAlphaKey(0.52f, 0.7f),
                    new GradientAlphaKey(0f, 1f),
                });
        }

        static Material CloneParticleMat(string name, bool additive, Texture2D tex, Color baseColor)
        {
            var src = additive ? GameAssets.I.fxAdditiveMaterial : GameAssets.I.fxSmokeMaterial;
            Material m;
            if (src != null)
            {
                m = new Material(src) { name = name };
            }
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
                m = new Material(sh) { name = name };
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", additive ? 2f : 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                m.SetOverrideTag("RenderType", "Transparent");
            }
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", baseColor);
            m.SetFloat("_Cull", 0f);
            return m;
        }

        static Material MakeLitMat(string name, Color color, float smoothness)
        {
            var src = GameAssets.I.groundMaterial ?? GameAssets.I.meteorMaterial;
            var sh = src != null ? src.shader : Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(sh) { name = name };
            m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        static Material MeteorGlow()
        {
            EnsureVfxResources();
            if (meteorGlow != null) return meteorGlow;
            var sh = GameAssets.I.meteorMaterial != null ? GameAssets.I.meteorMaterial.shader : Shader.Find("Universal Render Pipeline/Lit");
            meteorGlow = new Material(sh) { name = "MeteorGlow" };
            // Đá núi lửa obsidian tối nổi khối 3D rõ cạnh, phát sáng cam-đỏ vừa phải (không phụ thuộc UV palette FBX gây chói vàng bệt)
            meteorGlow.SetColor("_BaseColor", new Color(0.18f, 0.07f, 0.05f));
            if (meteorGlow.HasProperty("_Metallic")) meteorGlow.SetFloat("_Metallic", 0f);
            if (meteorGlow.HasProperty("_Smoothness")) meteorGlow.SetFloat("_Smoothness", 0.16f);
            meteorGlow.EnableKeyword("_EMISSION");
            meteorGlow.SetColor("_EmissionColor", new Color(1.0f, 0.30f, 0.04f) * 1.15f);
            return meteorGlow;
        }

        // ---------------- Tạo Mesh thủ tục ----------------

        static void FunnelProfile(float k, float height, out Vector3 center, out float radius)
        {
            radius = Mathf.Lerp(0.72f, 6.8f, Mathf.Pow(k, 1.55f) * 0.75f + k * 0.25f) * (1f + 0.05f * Mathf.Sin(k * 10f));
            center = new Vector3(Mathf.Sin(k * 3.8f) * 0.75f * k, k * height, Mathf.Cos(k * 2.9f) * 0.55f * k);
        }

        /// <summary>Phễu lốc xoáy 2 mặt (mặt ngoài + mặt trong đảo chiều) để nhìn từ 55° trên xuống vẫn thấy rõ lõi phễu.</summary>
        static Mesh BuildFunnel(float height, int seg, int rings, float twist)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int j = 0; j <= rings; j++)
            {
                float k = (float)j / rings;
                FunnelProfile(k, height, out Vector3 center, out float r);
                float off = k * twist * Mathf.PI * 2f;
                for (int i = 0; i <= seg; i++)
                {
                    float a = (float)i / seg * Mathf.PI * 2f + off;
                    v.Add(center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                    uv.Add(new Vector2((float)i / seg * 3f, k));
                }
            }
            int w = seg + 1;
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = j * w + i;
                    // Mặt ngoài
                    t.Add(a); t.Add(a + w); t.Add(a + 1);
                    t.Add(a + 1); t.Add(a + w); t.Add(a + w + 1);
                    // Mặt trong (đảo winding để không bị back-face culling khi nhìn từ 55° xuống miệng phễu)
                    t.Add(a); t.Add(a + 1); t.Add(a + w);
                    t.Add(a + 1); t.Add(a + w + 1); t.Add(a + w);
                }
            var m = new Mesh { name = "TornadoFunnel" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>4 dải gió xoắn ốc 3D hai mặt quấn quanh bên ngoài phễu để ngay cả ảnh tĩnh cũng thấy rõ chuyển động xoáy.</summary>
        static Mesh BuildRibbonHelices(float height, int ribbonCount, int steps)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int rIdx = 0; rIdx < ribbonCount; rIdx++)
            {
                float phase = rIdx * Mathf.PI * 2f / ribbonCount;
                float kMin = 0.03f + (rIdx % 2) * 0.04f;
                float kMax = 0.94f - (rIdx % 2) * 0.04f;
                int baseVert = v.Count;

                for (int s = 0; s <= steps; s++)
                {
                    float f = (float)s / steps;
                    float k = Mathf.Lerp(kMin, kMax, f);
                    FunnelProfile(k, height, out Vector3 center, out float fr);
                    float rr = fr + 0.28f + 0.45f * k;
                    float ang = phase + k * 2.35f * Mathf.PI * 2f;
                    Vector3 radial = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    Vector3 p = center + radial * rr;

                    // Dải nghiêng nhẹ ra ngoài để góc nhìn 55° từ trên xuống luôn bắt trọn bề rộng dải sáng
                    float halfW = Mathf.Lerp(0.16f, 0.42f, k) * Mathf.Sin(f * Mathf.PI);
                    Vector3 bandDir = (Vector3.up * 0.85f + radial * 0.52f).normalized;
                    v.Add(p - bandDir * halfW);
                    v.Add(p + bandDir * halfW);
                    uv.Add(new Vector2(0f, f * 2.4f));
                    uv.Add(new Vector2(1f, f * 2.4f));
                }

                for (int s = 0; s < steps; s++)
                {
                    int a = baseVert + s * 2;
                    t.Add(a); t.Add(a + 2); t.Add(a + 1);
                    t.Add(a + 1); t.Add(a + 2); t.Add(a + 3);
                    t.Add(a); t.Add(a + 1); t.Add(a + 2);
                    t.Add(a + 1); t.Add(a + 3); t.Add(a + 2);
                }
            }
            var m = new Mesh { name = "TornadoRibbons" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Vỏ plasma lửa thuôn gọn dọc trục +Z (đầu ở +0.34 sau mũi đá, đuôi lửa vuốt nhọn về -3.2).</summary>
        static Mesh BuildPlasmaCone(int seg, int rings)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int j = 0; j <= rings; j++)
            {
                float k = (float)j / rings;
                float z, r;
                if (k < 0.14f)
                {
                    float n = k / 0.14f;
                    z = Mathf.Lerp(0.36f, 0.12f, n);
                    r = Mathf.Lerp(0.05f, 0.62f, Mathf.Sin(n * Mathf.PI * 0.5f));
                }
                else
                {
                    float n = (k - 0.14f) / 0.86f;
                    z = Mathf.Lerp(0.12f, -3.2f, n);
                    r = Mathf.Lerp(0.62f, 0.04f, Mathf.Pow(n, 0.85f)) * (1f + 0.04f * Mathf.Sin(n * 18f));
                }
                for (int i = 0; i <= seg; i++)
                {
                    float a = (float)i / seg * Mathf.PI * 2f;
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z));
                    uv.Add(new Vector2((float)i / seg * 2f, k));
                }
            }
            int w = seg + 1;
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = j * w + i;
                    t.Add(a); t.Add(a + 1); t.Add(a + w);
                    t.Add(a + 1); t.Add(a + w + 1); t.Add(a + w);
                    t.Add(a); t.Add(a + w); t.Add(a + 1);
                    t.Add(a + 1); t.Add(a + w); t.Add(a + w + 1);
                }
            var m = new Mesh { name = "MeteorPlasmaCone" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Mesh BuildFlatRing(float innerR, float outerR, int seg, string name)
        {
            var verts = new Vector3[(seg + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[seg * 6];
            for (int i = 0; i <= seg; i++)
            {
                float frac = (float)i / seg;
                float a = frac * Mathf.PI * 2f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * innerR, 0f, s * innerR);
                verts[i * 2 + 1] = new Vector3(c * outerR, 0f, s * outerR);
                uvs[i * 2] = new Vector2(frac, 0f);
                uvs[i * 2 + 1] = new Vector2(frac, 1f);
                if (i < seg)
                {
                    int k = i * 6, b = i * 2;
                    tris[k] = b; tris[k + 1] = b + 2; tris[k + 2] = b + 1;
                    tris[k + 3] = b + 2; tris[k + 4] = b + 3; tris[k + 5] = b + 1;
                }
            }
            var m = new Mesh { name = name, vertices = verts, uv = uvs, triangles = tris };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Mesh BuildFlatDisc(float radius, int seg, string name)
        {
            var verts = new Vector3[seg + 1];
            var uvs = new Vector2[seg + 1];
            var tris = new int[seg * 3];
            verts[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < seg; i++)
            {
                float a = (float)i / seg * Mathf.PI * 2f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts[i + 1] = new Vector3(c * radius, 0f, s * radius);
                uvs[i + 1] = new Vector2(c * 0.5f + 0.5f, s * 0.5f + 0.5f);
                tris[i * 3] = 0;
                tris[i * 3 + 1] = (i + 1) % seg + 1;
                tris[i * 3 + 2] = i + 1;
            }
            var m = new Mesh { name = name, vertices = verts, uv = uvs, triangles = tris };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Mesh BuildPlanarAnnulus(float innerR, float outerR, int seg, string name)
        {
            var verts = new Vector3[(seg + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[seg * 6];
            for (int i = 0; i <= seg; i++)
            {
                float a = (float)i / seg * Mathf.PI * 2f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * innerR, 0f, s * innerR);
                verts[i * 2 + 1] = new Vector3(c * outerR, 0f, s * outerR);
                uvs[i * 2] = new Vector2(c * innerR * 0.5f + 0.5f, s * innerR * 0.5f + 0.5f);
                uvs[i * 2 + 1] = new Vector2(c * outerR * 0.5f + 0.5f, s * outerR * 0.5f + 0.5f);
                if (i < seg)
                {
                    int k = i * 6, b = i * 2;
                    tris[k] = b; tris[k + 1] = b + 2; tris[k + 2] = b + 1;
                    tris[k + 3] = b + 2; tris[k + 4] = b + 3; tris[k + 5] = b + 1;
                }
            }
            var m = new Mesh { name = name, vertices = verts, uv = uvs, triangles = tris };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Dải vết nứt răng cưa chạy dọc từ z = 0 đến z = 1 để scale Z xé toạc mặt đất mượt mà.</summary>
        static Mesh BuildFissureStrip(int seg)
        {
            var verts = new Vector3[(seg + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[seg * 6];
            for (int i = 0; i <= seg; i++)
            {
                float t = (float)i / seg;
                // Sin(PI) trong float ra số âm rất nhỏ -> Pow(âm, 0.55) = NaN ở đỉnh cuối, nên kẹp về >= 0.
                float taper = Mathf.Max(0f, Mathf.Sin(t * Mathf.PI));
                float zig = taper * (0.28f * Mathf.Sin(t * 17.3f) + 0.14f * Mathf.Cos(t * 31.7f));
                float hw = 0.5f * Mathf.Lerp(0.08f, 1.0f, Mathf.Pow(taper, 0.55f)) * (0.85f + 0.25f * Mathf.Abs(Mathf.Sin(t * 23f)));
                verts[i * 2] = new Vector3(zig - hw, 0f, t);
                verts[i * 2 + 1] = new Vector3(zig + hw, 0f, t);
                uvs[i * 2] = new Vector2(0f, t * 2.5f);
                uvs[i * 2 + 1] = new Vector2(1f, t * 2.5f);
                if (i < seg)
                {
                    int k = i * 6, b = i * 2;
                    tris[k] = b; tris[k + 1] = b + 2; tris[k + 2] = b + 1;
                    tris[k + 3] = b + 1; tris[k + 4] = b + 2; tris[k + 5] = b + 3;
                }
            }
            var m = new Mesh { name = "QuakeFissureStrip", vertices = verts, uv = uvs, triangles = tris };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Khối nón núi lửa 3D low-poly gồ ghề sắc cạnh, có miệng phun ở đỉnh để đổ dung nham sáng.</summary>
        static Mesh BuildVolcanoConeMesh(float height, float topRadius, float bottomRadius, int sides)
        {
            var rawVerts = new List<Vector3>();
            var rawTris = new List<int>();
            const int rings = 3;
            for (int r = 0; r <= rings; r++)
            {
                float k = (float)r / rings;
                float y = k * height;
                float baseRad = Mathf.Lerp(bottomRadius, topRadius, Mathf.Pow(k, 0.85f));
                for (int i = 0; i < sides; i++)
                {
                    float a = (float)i / sides * Mathf.PI * 2f;
                    float jag = 1f + 0.14f * Mathf.Sin(i * 3.1f + r * 2.3f);
                    float rr = baseRad * jag;
                    rawVerts.Add(new Vector3(Mathf.Cos(a) * rr, y + (r == rings ? 0.35f * Mathf.Sin(i * 2.7f) : 0f), Mathf.Sin(a) * rr));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int i = 0; i < sides; i++)
                {
                    int next = (i + 1) % sides;
                    int a = r * sides + i, b = r * sides + next;
                    int c = (r + 1) * sides + i, d = (r + 1) * sides + next;
                    rawTris.Add(a); rawTris.Add(c); rawTris.Add(b);
                    rawTris.Add(b); rawTris.Add(c); rawTris.Add(d);
                }
            // Tách đỉnh theo mặt để ánh sáng low-poly nổi khối sắc cạnh
            var verts = new Vector3[rawTris.Count];
            var idx = new int[rawTris.Count];
            for (int i = 0; i < rawTris.Count; i++) { verts[i] = rawVerts[rawTris[i]]; idx[i] = i; }
            var m = new Mesh { name = "VfxVolcanoCone", vertices = verts, triangles = idx };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Khối đa giác thô (12 đỉnh) làm mảnh đá/gỗ bay quanh lốc xoáy và mây bão low-poly.</summary>
        static Mesh BuildDebrisChunk()
        {
            float p = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] raw =
            {
                new Vector3(-1, p, 0), new Vector3(1, p, 0), new Vector3(-1, -p, 0), new Vector3(1, -p, 0),
                new Vector3(0, -1, p), new Vector3(0, 1, p), new Vector3(0, -1, -p), new Vector3(0, 1, -p),
                new Vector3(p, 0, -1), new Vector3(p, 0, 1), new Vector3(-p, 0, -1), new Vector3(-p, 0, 1),
            };
            for (int i = 0; i < raw.Length; i++)
            {
                float jitter = 0.42f + 0.14f * Mathf.Sin(i * 4.3f + 1.1f);
                raw[i] = raw[i].normalized * jitter;
            }
            int[] tris =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            // Tách đỉnh theo từng mặt để ánh sáng low-poly sắc cạnh rõ nét
            var verts = new Vector3[tris.Length];
            var idx = new int[tris.Length];
            for (int i = 0; i < tris.Length; i++) { verts[i] = raw[tris[i]]; idx[i] = i; }
            var m = new Mesh { name = "VfxDebrisChunk", vertices = verts, triangles = idx };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // ---------------- Tạo Texture thủ tục ----------------

        static Texture2D BuildSolidWhiteTexture()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[16];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D BuildSoftDiscTexture()
        {
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S * 0.5f, S * 0.5f)) / (S * 0.5f);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            return tex;
        }

        /// <summary>Vỏ lửa plasma: đầu xung kích cam-vàng trong suốt, đuôi lửa xé rách mờ dần về cuối.</summary>
        static Texture2D BuildPlasmaShellTexture()
        {
            const int W = 64, H = 128;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (float)x / W, v = (float)y / H;
                    float nose = Mathf.SmoothStep(0f, 0.07f, v);
                    float tailFade = Mathf.Pow(Mathf.Clamp01(1f - v), 1.35f);
                    float tongues = 0.55f + 0.45f * Mathf.Sin(u * Mathf.PI * 10f + v * 7f) * Mathf.PerlinNoise(u * 8f, v * 4f);
                    float band = Mathf.Lerp(1f, Mathf.Clamp01(tongues * 1.25f), Mathf.SmoothStep(0.12f, 0.65f, v));
                    float a = Mathf.Clamp01(nose * tailFade * band);
                    Color col = Color.Lerp(new Color(1f, 0.98f, 0.85f), new Color(1f, 0.38f, 0.06f), Mathf.SmoothStep(0.08f, 0.72f, v));
                    col.a = a;
                    tex.SetPixel(x, y, col);
                }
            tex.Apply();
            return tex;
        }

        /// <summary>Vệt sáng cho TrailRenderer: tâm trắng-nóng sắc nét, mép mềm đều.</summary>
        static Texture2D BuildMeteorTrailTexture()
        {
            const int W = 64, H = 32;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (float)x / (W - 1);
                    float v = (float)y / (H - 1);
                    float across = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(v * 2f - 1f)), 1.55f);
                    float along = Mathf.SmoothStep(0f, 0.06f, u) * Mathf.SmoothStep(1f, 0.15f, u);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(across * along)));
                }
            tex.Apply();
            return tex;
        }

        /// <summary>Hố thiên thạch: vành cháy than đen + khe dung nham rực sáng tỏa ra từ tâm.</summary>
        static void BuildCraterTextures(out Texture2D scorch, out Texture2D magma)
        {
            const int S = 256;
            scorch = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            magma = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float nx = (x + 0.5f) / S * 2f - 1f;
                    float ny = (y + 0.5f) / S * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);

                    float rays = 0.5f + 0.5f * Mathf.Sin(ang * 11f + 0.4f) * Mathf.Cos(ang * 7f - 1.1f);
                    float n = Mathf.PerlinNoise(nx * 4.5f + 5f, ny * 4.5f + 5f);
                    float edge = 0.72f + 0.22f * rays + 0.08f * n;
                    float scorchA = Mathf.SmoothStep(edge, edge * 0.48f, r);
                    float shade = Mathf.Lerp(0.05f, 0.15f, Mathf.SmoothStep(0.15f, 0.65f, r) * n);
                    scorch.SetPixel(x, y, new Color(shade, shade * 0.75f, shade * 0.65f, scorchA * 0.94f));

                    // Khe nứt dung nham phát sáng tỏa tia ở tâm hố
                    float crackWave = Mathf.Abs(Mathf.Sin(ang * 6f + n * 2.8f));
                    float crackWave2 = Mathf.Abs(Mathf.Sin(ang * 9f - n * 2.2f + 1.1f));
                    float crackLine = 1f - Mathf.Min(crackWave, crackWave2);
                    float radialCrack = Mathf.SmoothStep(0.76f, 0.97f, crackLine) * Mathf.SmoothStep(0.72f, 0.12f, r);
                    float hotCenter = Mathf.SmoothStep(0.36f, 0.04f, r) * (0.65f + 0.35f * n);
                    float glow = Mathf.Clamp01(Mathf.Max(radialCrack, hotCenter));
                    Color mc = Color.Lerp(new Color(1f, 0.38f, 0.05f), new Color(1f, 0.95f, 0.55f), Mathf.Clamp01(hotCenter + radialCrack * 0.4f));
                    magma.SetPixel(x, y, new Color(mc.r, mc.g, mc.b, glow));
                }
            scorch.Apply();
            magma.Apply();
        }

        /// <summary>Vũng dung nham núi lửa: viền đá bazan tối bao quanh hồ dung nham sủi bọt nóng rực.</summary>
        static void BuildMagmaSplashTextures(out Texture2D baseTex, out Texture2D glowTex)
        {
            const int S = 128;
            baseTex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            glowTex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float nx = (x + 0.5f) / S * 2f - 1f;
                    float ny = (y + 0.5f) / S * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);
                    float blob = 0.72f + 0.16f * Mathf.Sin(ang * 5f + 0.7f) + 0.09f * Mathf.Sin(ang * 9f - 1.3f);
                    float n = Mathf.PerlinNoise(nx * 5f + 3f, ny * 5f + 7f);

                    float baseA = Mathf.SmoothStep(blob + 0.06f, blob - 0.14f, r);
                    baseTex.SetPixel(x, y, new Color(0.11f, 0.05f, 0.04f, baseA * 0.92f));

                    float pool = Mathf.SmoothStep(blob - 0.08f, blob * 0.32f, r);
                    float bubbles = Mathf.SmoothStep(0.45f, 0.88f, Mathf.PerlinNoise(nx * 7f + 11f, ny * 7f + 2f));
                    float gA = Mathf.Clamp01(pool * (0.68f + 0.32f * bubbles));
                    Color gc = Color.Lerp(new Color(1f, 0.32f, 0.04f), new Color(1f, 0.92f, 0.4f), bubbles * pool);
                    glowTex.SetPixel(x, y, new Color(gc.r, gc.g, gc.b, gA));
                }
            baseTex.Apply();
            glowTex.Apply();
        }

        /// <summary>Vân lõi lốc xoáy đậm chắc để tạo hình bóng xanh-xám nổi bật trên nền cỏ và đất.</summary>
        static Texture2D BuildWindCoreTexture()
        {
            const int W = 128, H = 128;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (float)x / W, v = (float)y / H;
                    float band = 0.5f + 0.5f * Mathf.Sin((u * 4f + v * 2f) * Mathf.PI * 2f);
                    float n = Mathf.PerlinNoise(u * 8f + 1f, v * 5f + 3f);
                    float density = 0.62f + 0.28f * band + 0.15f * n;
                    float fade = Mathf.SmoothStep(0f, 0.08f, v) * Mathf.SmoothStep(1f, 0.9f, v);
                    float lum = 0.72f + 0.28f * band;
                    tex.SetPixel(x, y, new Color(lum, lum, lum, Mathf.Clamp01(density * fade)));
                }
            tex.Apply();
            return tex;
        }

        /// <summary>Vân gió xiên sắc nét tương phản cao cho lớp Mid lốc xoáy (cuộn lên mỗi frame).</summary>
        static Texture2D BuildWindStreakTexture()
        {
            const int W = 256, H = 256;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (float)x / W, v = (float)y / H;
                    float s1 = Mathf.Pow(0.5f + 0.5f * Mathf.Sin((u * 5f + v * 2f) * Mathf.PI * 2f), 4.2f);
                    float s2 = Mathf.Pow(0.5f + 0.5f * Mathf.Sin((u * 10f + v * 3f + 0.35f) * Mathf.PI * 2f), 5.5f) * 0.75f;
                    float n = Mathf.PerlinNoise(u * 14f, v * 7f);
                    float streak = Mathf.Clamp01(s1 * 0.95f + s2 + n * 0.18f);
                    float fade = Mathf.SmoothStep(0f, 0.10f, v) * Mathf.SmoothStep(1f, 0.86f, v);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(streak * fade)));
                }
            tex.Apply();
            return tex;
        }

        /// <summary>Vân phát sáng cho các dải gió xoắn ốc 3D quanh lốc xoáy.</summary>
        static Texture2D BuildRibbonTexture()
        {
            const int W = 64, H = 128;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                wrapModeU = TextureWrapMode.Clamp,
                wrapModeV = TextureWrapMode.Repeat,
            };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (float)x / (W - 1), v = (float)y / H;
                    float core = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 1.35f);
                    float surge = 0.52f + 0.48f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(v * Mathf.PI * 2f), 1.6f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(core * surge)));
                }
            tex.Apply();
            return tex;
        }

        /// <summary>Vòng hút xoáy mặt đất cho Lốc Xoáy: 6 cung gió xoắn xanh băng trong suốt + mắt bão mở rõ lính bên dưới.</summary>
        static Texture2D BuildSuctionRingTexture()
        {
            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float nx = (x + 0.5f) / S * 2f - 1f;
                    float ny = (y + 0.5f) / S * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);

                    float spiral = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(ang * 6f + r * 12.5f), 5.5f);
                    float bodyMask = Mathf.SmoothStep(0.24f, 0.42f, r) * Mathf.SmoothStep(0.95f, 0.58f, r);
                    float rimDash = Mathf.SmoothStep(0.87f, 0.92f, r) * Mathf.SmoothStep(0.99f, 0.94f, r) *
                                    (0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(ang * 12f), 2.5f));
                    float a = Mathf.Clamp01(spiral * bodyMask * 0.85f + rimDash * 0.85f);
                    Color col = Color.Lerp(new Color(0.52f, 0.88f, 1f), new Color(0.92f, 0.98f, 1f), spiral * 0.6f);
                    col.a = a;
                    tex.SetPixel(x, y, col);
                }
            tex.Apply();
            return tex;
        }

        /// <summary>Vành mây bão xoáy mềm bán trong suốt cho đỉnh lốc xoáy (chừa mắt bão ở tâm để thấy rõ phễu bên trong).</summary>
        static Texture2D BuildStormCloudTexture()
        {
            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float nx = (x + 0.5f) / S * 2f - 1f;
                    float ny = (y + 0.5f) / S * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);

                    float swirl = 0.5f + 0.5f * Mathf.Sin(ang * 5f + r * 7.5f);
                    float billow = Mathf.PerlinNoise(nx * 3.8f + 4.2f, ny * 3.8f + 1.9f);
                    float ringMask = Mathf.SmoothStep(0.26f, 0.56f, r) * Mathf.SmoothStep(1.0f, 0.64f, r);
                    float cloud = ringMask * (0.45f + 0.35f * billow + 0.25f * swirl);
                    float shade = 0.72f + 0.28f * swirl;
                    tex.SetPixel(x, y, new Color(shade, shade, shade, Mathf.Clamp01(cloud)));
                }
            tex.Apply();
            return tex;
        }

        /// <summary>Vân vết nứt Động Đất: rãnh đất sâu đen kịt + đường nứt phát sáng cam-hổ phách dọc mép.</summary>
        static void BuildFissureTextures(out Texture2D darkTex, out Texture2D glowTex)
        {
            const int W = 128, H = 128;
            darkTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapModeU = TextureWrapMode.Clamp, wrapModeV = TextureWrapMode.Repeat };
            glowTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapModeU = TextureWrapMode.Clamp, wrapModeV = TextureWrapMode.Repeat };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (float)x / (W - 1), v = (float)y / H;
                    float jagged = (Mathf.PerlinNoise(v * 9f + 2f, u * 3f) - 0.5f) * 0.16f;
                    float dist = Mathf.Abs((u + jagged) - 0.5f) * 2f;

                    float chasmA = Mathf.SmoothStep(0.76f, 0.28f, dist);
                    float shade = Mathf.Lerp(0.03f, 0.16f, Mathf.SmoothStep(0.18f, 0.72f, dist));
                    darkTex.SetPixel(x, y, new Color(shade, shade * 0.78f, shade * 0.62f, chasmA * 0.95f));

                    float edgeGlow = Mathf.SmoothStep(0.62f, 0.34f, dist) * Mathf.SmoothStep(0.06f, 0.28f, dist);
                    float coreVein = Mathf.SmoothStep(0.16f, 0f, dist) * (0.55f + 0.45f * Mathf.Sin(v * Mathf.PI * 6f));
                    float gA = Mathf.Clamp01(edgeGlow * 0.9f + coreVein);
                    Color gc = Color.Lerp(new Color(1f, 0.45f, 0.06f), new Color(1f, 0.9f, 0.45f), coreVein);
                    glowTex.SetPixel(x, y, new Color(gc.r, gc.g, gc.b, gA));
                }
            darkTex.Apply();
            glowTex.Apply();
        }

        GameObject Track(GameObject go) { spawned.Add(go); return go; }
        static CoreHealth Core(Team team) => MatchManager.I != null ? MatchManager.I.Core(team) : null;
        static Vector3 CorePos(Team team) { var c = Core(team); return c != null ? c.transform.position : Arena.CorePosition(team); }

        /// <summary>Dọn vật thể hiệu ứng khi reset ván. Hàng đợi hiệu ứng lớn được giữ lại để quà không bị mất.</summary>
        public void ClearAll()
        {
            StopAllCoroutines();
            // Giông sét đang làm tối trời mà coroutine bị dừng giữa chừng: trả lại ánh nắng, không để sân tối mãi
            if (stormDepth > 0 && RenderSettings.sun != null) RenderSettings.sun.intensity = sunBase;
            stormDepth = 0;
            foreach (var go in spawned) if (go != null) Destroy(go);
            spawned.Clear();
        }
    }
}
