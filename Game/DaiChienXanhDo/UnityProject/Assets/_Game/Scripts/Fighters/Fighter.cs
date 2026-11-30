using UnityEngine;

namespace DaiChienXanhDo
{
    /// <summary>
    /// Một chiến binh. AI: tìm địch gần nhất → đi tới → đấm. Phe địch hết lính thì đi đánh lõi địch.
    /// Có model thật (GameAssets.fighterModels) thì dùng hoạt ảnh: Speed, Punch, Hit, Dead, Win.
    /// Không dùng physics để chạy nhẹ với 200 lính.
    /// </summary>
    public class Fighter : MonoBehaviour
    {
        public Team Team { get; private set; }
        public Viewer Owner { get; private set; }
        public bool IsMain { get; private set; }
        /// <summary>Tướng tiên phong giữ sân khi vắng quà: đánh nhau với lính địch nhưng không bao giờ đánh lõi.</summary>
        public bool IsVanguard { get; private set; }
        public void MarkVanguard() { IsVanguard = true; }
        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        public bool IsAlive { get; private set; }
        public bool IsDying => dying;
        public bool IsSuper => Time.time < superUntil;
        public float SpawnTime { get; private set; }
        public string Label => Owner != null ? Owner.Nickname : "";

        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int PunchId = Animator.StringToHash("Punch");
        static readonly int HitId = Animator.StringToHash("Hit");
        static readonly int DeadId = Animator.StringToHash("Dead");
        static readonly int WinId = Animator.StringToHash("Win");

        [SerializeField] Transform body;      // phần hình để làm hiệu ứng nhún/biến hình
        Animator anim;
        Renderer[] renderers;
        Material[][] originalMaterials;
        float bodyBaseY;
        Quaternion bodyBaseRot = Quaternion.identity;

        // ---- Chiêu ngẫu nhiên (chỉ lính thường / Siêu Chiến Binh, chỉ với đối thủ cùng cấp) ----
        enum Move { None, Kick, Uppercut, Spin, Dash }
        Move pose;
        float poseStart, poseEnd, nextSpecialAt, hitStopUntil, stunUntil;
        static float globalSpecialAt;
        bool airborne;
        Vector3 airVel;
        float airDamage;
        int bounces;
        static readonly System.Collections.Generic.List<Fighter> scratch = new System.Collections.Generic.List<Fighter>();
        static readonly string[] KickWords = { "BỐP!", "ĐÁ BAY!", "BỤP!" };
        static readonly string[] UpperWords = { "HỰ!", "CHÍU!", "VÚT!" };
        static readonly string[] SpinWords = { "VÙ!", "XOAY!" };
        static readonly string[] DashWords = { "RẦM!", "HÚC!" };
        /// <summary>Test: ép ra chiêu ở mọi cú đấm hợp lệ (lệnh debug_specials).</summary>
        public static bool DebugAlwaysSpecial;
        /// <summary>Tổng số chiêu đã ra (ghi vào log test).</summary>
        public static int SpecialCount;
        /// <summary>Đang bị đá/hất bay giữa không trung.</summary>
        public bool IsAirborne => airborne;
        Fighter target;
        Vehicle targetVehicle;   // xe tăng / robot địch đang vây đánh
        float retargetAt, nextPunchAt, superUntil, flashUntil, lungeUntil, deathAt, nextAuraAt;
        Vector3 knock, personalOffset, lastPos;
        int chargedPunches, comboPunches;
        bool superVisual, dying;

        Transform hpBar, hpFill;
        static MaterialPropertyBlock flashBlock;
        bool flashing;
        float whiteUntil;

        public void SetHpBar(Transform bar, Transform fill) { hpBar = bar; hpFill = fill; }

        /// <summary>Thanh máu: hiện trên đầu mọi lính (kể cả lính thường Xanh/Đỏ) khi đã mất máu, luôn quay về camera.</summary>
        void UpdateHpBar()
        {
            if (hpBar == null) return;
            float ratio = MaxHp > 0f ? Mathf.Clamp01(Hp / MaxHp) : 0f;
            bool show = IsAlive && ratio < 0.999f;
            if (hpBar.gameObject.activeSelf != show) hpBar.gameObject.SetActive(show);
            if (!show) return;
            var cam = CameraRig.I != null ? CameraRig.I.cam : null;
            if (cam != null) hpBar.rotation = cam.transform.rotation;
            float h = GameAssets.I.fighterHeight;
            hpBar.localPosition = new Vector3(0f, IsSuper ? h * 1.6f + 1.5f : h + 0.35f, 0f); // Siêu Chiến Binh to x1,6 và bay cao 1,2
            hpFill.localScale = new Vector3(ratio, hpFill.localScale.y, 1f);
            hpFill.localPosition = new Vector3(-(1f - ratio) * 0.5f, 0f, 0f);
        }

        /// <summary>Trúng đòn: cả người chớp trắng một thoáng.</summary>
        void UpdateHitFlash()
        {
            bool want = Time.time < whiteUntil;
            if (want == flashing || renderers == null) return;
            flashing = want;
            if (flashBlock == null) { flashBlock = new MaterialPropertyBlock(); flashBlock.SetColor("_BaseColor", new Color(1f, 1f, 1f, 1f)); }
            foreach (var r in renderers) if (r != null) r.SetPropertyBlock(want ? flashBlock : null);
        }

        public void SetBody(Transform bodyTransform, Animator animator = null)
        {
            body = bodyTransform;
            anim = animator;
            bodyBaseY = body != null ? body.localPosition.y : 0f;
            bodyBaseRot = body != null ? body.localRotation : Quaternion.identity;
            renderers = body != null ? body.GetComponentsInChildren<Renderer>(true) : GetComponentsInChildren<Renderer>(true);
            originalMaterials = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++) originalMaterials[i] = renderers[i].sharedMaterials;
        }

        public void Init(Team team, Viewer owner, bool isMain, Vector3 position)
        {
            var s = GameSettings.Current;
            Team = team; Owner = owner; IsMain = isMain; IsVanguard = false;
            MaxHp = s.fighterHp; Hp = MaxHp;
            IsAlive = true; dying = false;
            flung = false; vortex = null; flingVel = Vector3.zero; flingSpin = Vector3.zero;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            SpawnTime = Time.time;
            target = null; retargetAt = 0f; nextPunchAt = Time.time + Random.Range(0f, 0.5f);
            superUntil = 0f; flashUntil = 0f; lungeUntil = 0f;
            knock = Vector3.zero;
            chargedPunches = 0; comboPunches = 0;
            pose = Move.None; poseEnd = 0f; hitStopUntil = 0f; stunUntil = 0f; airborne = false; airVel = Vector3.zero;
            nextSpecialAt = Time.time + Random.Range(1f, 3f);
            if (body != null) body.localRotation = bodyBaseRot;
            if (anim != null) anim.speed = 1f;
            personalOffset = Random.insideUnitSphere * 1.5f; personalOffset.y = 0f;
            transform.position = position;
            lastPos = position;
            if (body == null && transform.childCount > 0) SetBody(transform.GetChild(0));
            gameObject.SetActive(true);
            if (anim != null)
            {
                anim.Rebind();
                anim.SetBool(DeadId, false);
                anim.SetBool(WinId, false);
            }
            superVisual = true; ApplySuperVisual(false);
            Fx.I.Dust(position, 0.8f);
        }

        public void AddChargedPunches(int count) { chargedPunches += Mathf.Max(1, count); nextPunchAt = Mathf.Min(nextPunchAt, Time.time); }
        public void AddCombo(int punches) { comboPunches += Mathf.Max(1, punches); nextPunchAt = Mathf.Min(nextPunchAt, Time.time); }

        public void MakeSuper(float seconds)
        {
            superUntil = Mathf.Max(superUntil, Time.time) + seconds;
            Hp = MaxHp;
            Fx.I.Flash(transform.position + Vector3.up * 1.5f, 4f, Team.TeamColor());
        }

        /// <summary>Tên trạng thái hoạt ảnh hiện tại (để test): Idle, Walk, Punch, Hit, Death, Victory.</summary>
        public string AnimState
        {
            get
            {
                if (anim == null || !anim.isActiveAndEnabled) return "none";
                var info = anim.GetCurrentAnimatorStateInfo(0);
                foreach (var n in new[] { "Idle", "Walk", "Punch", "Hit", "Death", "Victory" }) if (info.IsName(n)) return n;
                return "?";
            }
        }

        /// <summary>Bị đẩy nhẹ (tránh chồng lên lính khác). Không tính là đi bộ.</summary>
        public void Nudge(Vector3 offset)
        {
            var p = Arena.Clamp(transform.position + offset);
            lastPos += p - transform.position;
            transform.position = p;
        }

        public void Celebrate()
        {
            if (anim != null && IsAlive) anim.SetBool(WinId, true);
        }

        public void TakeHit(float damage, Vector3 knockback)
        {
            if (!IsAlive) return;
            if (IsSuper) { damage *= 0.25f; knockback *= 0.2f; }
            Hp -= damage;
            knock += knockback;
            flashUntil = Time.time + 0.08f;
            whiteUntil = Time.time + 0.07f;
            // Bị đấm thì giật người lại, trừ khi chính mình đang ra đòn (để 2 bên thấy rõ đấm qua đấm lại)
            if (anim != null && Time.time > lungeUntil + 0.25f) anim.SetTrigger(HitId);
            if (Hp <= 0f) Die();
        }

        /// <summary>Chết: rời khỏi trận ngay (không còn bị nhắm), nhưng nằm lại 1,2 giây để chạy hoạt ảnh gục.</summary>
        public void Die()
        {
            if (!IsAlive) return;
            IsAlive = false;
            airborne = false;
            if (anim != null) anim.speed = 1f;
            FighterManager.I.Release(this);
            if (anim != null && gameObject.activeInHierarchy)
            {
                dying = true;
                deathAt = Time.time + 1.2f;
                anim.SetBool(DeadId, true);
            }
            else FighterManager.I.ReturnToPool(this);
        }

        // Chết kiểu bị hất tung (nổ, động đất) hoặc bị lốc cuốn bay vòng lên rồi văng ra.
        bool flung;
        Vector3 flingVel, flingSpin;
        Transform vortex;
        float vortexUntil, vortexAngle, vortexRadius, vortexHeight;

        /// <summary>Chết và bị hất văng theo vận tốc (rơi theo trọng lực, xoay người giữa không trung).</summary>
        public void DieFlung(Vector3 velocity, float hold = 1.6f)
        {
            if (!BeginBodyDeath(hold)) return;
            flung = true;
            flingVel = velocity;
            flingSpin = Random.onUnitSphere * 520f;
        }

        /// <summary>Bị lốc cuốn: xoay vòng quanh tâm lốc và bốc lên cao, sau đó văng ra ngoài.</summary>
        public void DieInVortex(Transform center, float swirlSeconds = 0.9f)
        {
            if (center == null) { DieFlung(Vector3.up * 9f); return; }
            if (!BeginBodyDeath(swirlSeconds + 1.8f)) return;
            flung = true;
            vortex = center;
            vortexUntil = Time.time + swirlSeconds;
            Vector3 d = transform.position - center.position; d.y = 0f;
            vortexAngle = Mathf.Atan2(d.z, d.x);
            vortexRadius = Mathf.Max(1.2f, d.magnitude);
            vortexHeight = transform.position.y;
            flingSpin = Random.onUnitSphere * 720f;
        }

        bool BeginBodyDeath(float hold)
        {
            if (!IsAlive) return false;
            IsAlive = false;
            airborne = false;
            if (anim != null) anim.speed = 1f;
            FighterManager.I.Release(this);
            if (!gameObject.activeInHierarchy) { FighterManager.I.ReturnToPool(this); return false; }
            dying = true;
            deathAt = Time.time + hold;
            if (anim != null) anim.SetBool(DeadId, true);
            return true;
        }

        void UpdateFlung(float dt)
        {
            Vector3 p = transform.position;
            if (vortex != null && Time.time < vortexUntil)
            {
                // Xoay vòng quanh tâm lốc, bán kính co lại, bốc dần lên cao
                vortexAngle += 9f * dt;
                vortexRadius = Mathf.Lerp(vortexRadius, 1.4f, 2.5f * dt);
                vortexHeight += 9f * dt;
                Vector3 c = vortex.position;
                p = new Vector3(c.x + Mathf.Cos(vortexAngle) * vortexRadius, vortexHeight, c.z + Mathf.Sin(vortexAngle) * vortexRadius);
                if (Time.time + dt >= vortexUntil)
                {
                    // Văng ra theo hướng tiếp tuyến + ra ngoài
                    Vector3 tangent = new Vector3(-Mathf.Sin(vortexAngle), 0f, Mathf.Cos(vortexAngle));
                    Vector3 outward = new Vector3(Mathf.Cos(vortexAngle), 0f, Mathf.Sin(vortexAngle));
                    flingVel = tangent * 9f + outward * 6f + Vector3.up * 3f;
                    vortex = null;
                }
            }
            else if (flingVel != Vector3.zero || p.y > 0f)
            {
                flingVel.y -= 22f * dt;
                p += flingVel * dt;
                if (p.y <= 0f)
                {
                    p.y = 0f;
                    flingVel = Vector3.zero;
                    flingSpin = Vector3.zero;
                    transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                    Fx.I.Dust(p, 0.7f);
                }
            }
            if (flingSpin != Vector3.zero) transform.Rotate(flingSpin * dt, Space.World);
            transform.position = p;
        }

        void Update()
        {
            if (dying)
            {
                if (flung) UpdateFlung(Time.deltaTime);
                UpdateHpBar();
                if (flashing) { whiteUntil = 0f; UpdateHitFlash(); }
                if (Time.time >= deathAt)
                {
                    dying = false;
                    if (anim != null) anim.speed = 1f;
                    Fx.I.Poof(new Vector3(transform.position.x, 0f, transform.position.z));
                    FighterManager.I.ReturnToPool(this);
                }
                return;
            }
            if (!IsAlive) return;
            if (airborne) { UpdateAirborne(Time.deltaTime); Animate(); return; }
            if (Time.time < hitStopUntil) { if (anim != null) anim.speed = 0f; Animate(); return; }
            if (anim != null && anim.speed == 0f) anim.speed = 1f;
            var match = MatchManager.I;
            if (match == null || !match.IsFighting) { SetSpeed(0f); Animate(); return; }

            float dt = Time.deltaTime;
            var s = GameSettings.Current;
            Vector3 pos = transform.position;

            if (knock.sqrMagnitude > 0.01f)
            {
                pos += knock * dt;
                knock = Vector3.Lerp(knock, Vector3.zero, 6f * dt);
            }

            if (target == null || !target.IsAlive || Time.time >= retargetAt)
            {
                target = FighterManager.I.NearestEnemy(this);
                targetVehicle = Vehicle.Nearest(Team.Other(), transform.position, out _);
                retargetAt = Time.time + Random.Range(0.3f, 0.6f);
            }

            CoreHealth enemyCore = null;
            Vector3 aim;      // thứ bị đánh (để tính tầm đấm và hướng mặt)
            Vector3 dest;     // điểm đi tới
            float range;
            // Xe tăng / robot địch ở gần (không xa hơn lính địch gần nhất quá 6m) thì xông vào vây đánh nó trước
            bool onVehicle = false;
            if (targetVehicle != null && targetVehicle.Alive)
            {
                Vector3 dv = targetVehicle.transform.position - pos; dv.y = 0f;
                float targetDist = target != null ? Vector3.Distance(target.transform.position, pos) : float.MaxValue;
                onVehicle = dv.magnitude < targetDist + 6f;
            }
            if (onVehicle)
            {
                range = targetVehicle.HitRadius + 0.6f;   // đứng ngoài vùng bị cán / giẫm
                aim = targetVehicle.transform.position;
                Vector3 side = personalOffset.sqrMagnitude > 0.01f ? personalOffset.normalized : Vector3.forward;
                dest = aim + side * (targetVehicle.HitRadius + 0.35f);
            }
            else if (target != null)
            {
                range = IsSuper ? 1.9f : 1.3f;
                aim = target.transform.position;
                // Mỗi lính tiếp cận từ một hướng riêng để vây quanh mục tiêu, không dồn thành một cục.
                Vector3 side = personalOffset.sqrMagnitude > 0.01f ? personalOffset.normalized : Vector3.forward;
                dest = aim + side * range * 0.75f;
            }
            else if (IsVanguard)
            {
                // Tiên phong không phá lõi: hết địch thì về giữ vị trí giữa sân bên phe mình
                Vector3 home = Arena.CorePosition(Team);
                Vector3 rally = Vector3.Lerp(home, Vector3.zero, 0.55f) + personalOffset * 1.5f;
                range = -1f; // đứng ở điểm tập kết thì không ra đòn vào không khí
                aim = rally;
                dest = rally;
            }
            else
            {
                enemyCore = match.Core(Team.Other());
                if (enemyCore == null) { transform.position = pos; Animate(); return; }
                range = enemyCore.Radius + 0.9f;
                aim = enemyCore.transform.position;
                Vector3 side = personalOffset.sqrMagnitude > 0.01f ? personalOffset.normalized : Vector3.forward;
                dest = aim + side * (enemyCore.Radius + 0.6f);
            }

            Vector3 toAim = aim - pos; toAim.y = 0f;
            float aimDist = toAim.magnitude;
            Vector3 toDest = dest - pos; toDest.y = 0f;
            float destDist = toDest.magnitude;

            bool walking = false;
            if (Time.time < stunUntil)
            {
                // Vừa bị đá bay rơi xuống: choáng một nhịp, không đánh không đi
            }
            else if (aimDist <= range)
            {
                // Đã áp sát: đứng tấn mà đấm. Chỉ nhích rất chậm vào chỗ vây, không tính là đi bộ.
                if (Time.time >= nextPunchAt) Punch(onVehicle ? null : target, onVehicle ? null : enemyCore, onVehicle ? targetVehicle : null);
                if (destDist > 0.05f) pos += toDest / destDist * Mathf.Min(destDist, s.fighterSpeed * 0.15f * dt);
            }
            else if (destDist > 0.01f)
            {
                float speed = s.fighterSpeed * (IsSuper ? 1.6f : 1f);
                pos += toDest / destDist * Mathf.Min(destDist, speed * dt);
                walking = true;
            }
            if (aimDist > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toAim / aimDist), 12f * dt);

            pos.y = 0f;
            pos = Arena.Clamp(pos);
            SetSpeed(walking && dt > 0f ? (pos - lastPos).magnitude / dt : 0f);
            lastPos = pos;
            transform.position = pos;

            if (IsSuper && Time.time >= nextAuraAt) { nextAuraAt = Time.time + 0.05f; Fx.I.Aura(pos, Team.TeamColor()); }
            Animate();
        }

        void SetSpeed(float speed)
        {
            if (anim != null) anim.SetFloat(SpeedId, speed);
        }

        void Punch(Fighter enemy, CoreHealth core, Vehicle vehicle = null)
        {
            var s = GameSettings.Current;
            float power = TeamPower.Of(Team);
            float damage = s.fighterDamage * power;
            float interval = s.punchInterval;
            float knockForce = 2f;
            bool strong = false;
            bool giftPunch = comboPunches > 0 || chargedPunches > 0;   // đòn từ quà thì không thay bằng chiêu ngẫu nhiên

            if (comboPunches > 0) { comboPunches--; damage *= 2f; interval = 0.22f; knockForce = 3f; }
            else if (chargedPunches > 0) { chargedPunches--; damage *= 4f; knockForce = 9f; flashUntil = Time.time + 0.15f; strong = true; }
            if (IsSuper) { damage *= 5f; knockForce *= 1.5f; interval *= 0.6f; strong = true; }

            nextPunchAt = Time.time + interval * Random.Range(0.9f, 1.15f); // lệch nhịp nhẹ để 2 bên không đấm cùng lúc
            lungeUntil = Time.time + 0.3f;
            if (anim != null) { anim.ResetTrigger(PunchId); anim.SetTrigger(PunchId); }

            Vector3 hitPoint;
            if (enemy != null && !giftPunch && TrySpecial(enemy, s.fighterDamage * power * (IsSuper ? 5f : 1f))) return;
            if (enemy != null)
            {
                Vector3 dir = enemy.transform.position - transform.position; dir.y = 0f;
                enemy.TakeHit(damage, dir.normalized * knockForce);
                hitPoint = Vector3.Lerp(transform.position, enemy.transform.position, 0.6f) + Vector3.up * (IsSuper ? 2.2f : 1.25f);
            }
            else if (vehicle != null)
            {
                vehicle.TakeDamage(damage);
                hitPoint = Vector3.Lerp(transform.position, vehicle.transform.position, 0.45f) + Vector3.up * 1.4f;
            }
            else if (core != null)
            {
                core.TakeDamage(s.coreDamagePerPunch * power * (IsSuper ? 3f : 1f), Owner);
                hitPoint = Vector3.Lerp(transform.position, core.transform.position, 0.5f) + Vector3.up * 1.4f;
            }
            else return;

            Fx.I.Hit(hitPoint, Team.TeamColor(), strong);
            if (strong && enemy != null && Random.value < 0.35f) Fx.I.ComicText(IsSuper ? "BÙM!" : "BỐP!", hitPoint + Vector3.up * 0.9f, Team.TeamColor(), IsSuper ? 2.4f : 1.9f);
            Sfx.Punch(strong);
        }

        // ================= Chiêu ngẫu nhiên =================

        /// <summary>
        /// Thỉnh thoảng thay cú đấm thường bằng một chiêu: đá bay, đấm móc, quét vòng, húc lao.
        /// Chỉ ra chiêu với đối thủ cùng cấp (lính thường với lính thường, Siêu Chiến Binh với Siêu Chiến Binh).
        /// Sát thương chỉ nhỉnh hơn đòn thường (x1,2–1,5) để quà tặng vẫn quyết định trận.
        /// </summary>
        bool TrySpecial(Fighter enemy, float baseDamage)
        {
            if (enemy.IsSuper != IsSuper || enemy.airborne || !enemy.IsAlive) return false;
            if (Time.time < nextSpecialAt || Time.time < globalSpecialAt) return false;
            if (!DebugAlwaysSpecial && Random.value > (IsSuper ? 0.16f : 0.08f)) return false;
            nextSpecialAt = Time.time + Random.Range(2.5f, 4.5f);
            globalSpecialAt = Time.time + 0.1f;   // cả sân tối đa ~10 chiêu mỗi giây
            SpecialCount++;

            Vector3 dir = enemy.transform.position - transform.position; dir.y = 0f;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
            Color tc = Team.TeamColor();
            float h = IsSuper ? 2.2f : 1.25f;
            Vector3 hitPoint = Vector3.Lerp(transform.position, enemy.transform.position, 0.6f) + Vector3.up * h;
            float wordSize = IsSuper ? 2.4f : 1.9f;   // đủ to để đọc được ở góc nhìn toàn cảnh
            var move = (Move)Random.Range(1, 5);
            switch (move)
            {
                case Move.Kick:
                    enemy.Launch(dir * 8.5f + Vector3.up * 6.5f, baseDamage * 1.5f);
                    Fx.I.Hit(hitPoint, tc, true);
                    Fx.I.ComicText(Pick(KickWords), hitPoint + Vector3.up, tc, wordSize);
                    break;
                case Move.Uppercut:
                    enemy.Launch(dir * 1.5f + Vector3.up * 10.5f, baseDamage * 1.4f);
                    Fx.I.Hit(hitPoint + Vector3.up * 0.4f, tc, true);
                    Fx.I.ComicText(Pick(UpperWords), hitPoint + Vector3.up * 1.3f, tc, wordSize);
                    break;
                case Move.Spin:
                {
                    // Quét vòng: trúng mọi lính địch cùng cấp (hoặc thấp hơn) trong 2,8m
                    CollectEnemies(enemy.Team, transform.position, 2.8f);
                    foreach (var f in scratch)
                    {
                        Vector3 out_ = f.transform.position - transform.position; out_.y = 0f;
                        out_ = out_.sqrMagnitude > 0.001f ? out_.normalized : dir;
                        Fx.I.Hit(f.transform.position + Vector3.up * h, tc, false);
                        f.TakeHit(baseDamage * 1.2f, out_ * 7f);
                    }
                    Fx.I.Shockwave(transform.position, 3f, Color.Lerp(tc, Color.white, 0.5f));
                    Fx.I.ComicText(Pick(SpinWords), transform.position + Vector3.up * (h + 1.2f), tc, wordSize);
                    break;
                }
                default:
                {
                    // Húc lao: phóng người tới trước, hất văng cả hàng địch trên đường
                    knock += dir * 12f;
                    Vector3 side = Vector3.Cross(Vector3.up, dir);
                    CollectEnemies(enemy.Team, transform.position + dir * 2.1f, 2.6f);
                    foreach (var f in scratch)
                    {
                        Vector3 rel = f.transform.position - transform.position; rel.y = 0f;
                        float along = Vector3.Dot(rel, dir), lateral = Vector3.Dot(rel, side);
                        if (along < -0.3f || along > 4.2f || Mathf.Abs(lateral) > 1.4f) continue;
                        Fx.I.Hit(f.transform.position + Vector3.up * h, tc, false);
                        f.TakeHit(baseDamage * 1.3f, dir * 8f + side * Mathf.Sign(lateral) * 2.5f);
                    }
                    Fx.I.Dust(transform.position, 1.2f);
                    Fx.I.Shockwave(transform.position + dir * 1.5f, 1.8f, Color.Lerp(tc, Color.white, 0.5f));
                    Fx.I.ComicText(Pick(DashWords), hitPoint + Vector3.up, tc, wordSize);
                    move = Move.Dash;
                    break;
                }
            }
            pose = move; poseStart = Time.time; poseEnd = Time.time + (move == Move.Spin ? 0.4f : 0.35f);
            hitStopUntil = Time.time + 0.06f;     // khựng một nhịp cho cú đánh "có lực"
            nextPunchAt = Time.time + GameSettings.Current.punchInterval * 1.3f;
            lungeUntil = Time.time + 0.3f;
            Sfx.Punch(true);
            if (IsSuper) CameraRig.I?.Shake(0.35f, 0.18f);
            return true;
        }

        static string Pick(string[] words) => words[Random.Range(0, words.Length)];

        /// <summary>Lính địch còn sống, không đang bay, cùng cấp hoặc thấp hơn mình, trong bán kính (chép ra danh sách tạm để an toàn khi có lính chết giữa vòng lặp).</summary>
        void CollectEnemies(Team team, Vector3 center, float radius)
        {
            scratch.Clear();
            foreach (var f in FighterManager.I.List(team))
            {
                if (f == null || !f.IsAlive || f.airborne) continue;
                if (f.IsSuper && !IsSuper) continue;
                Vector3 d = f.transform.position - center; d.y = 0f;
                if (d.sqrMagnitude <= radius * radius) scratch.Add(f);
            }
        }

        /// <summary>Bị đá/hất bay: bay theo vận tốc, rơi xuống mới mất máu, nảy một cái rồi choáng một nhịp.</summary>
        public void Launch(Vector3 velocity, float landDamage)
        {
            if (!IsAlive || airborne) return;
            if (IsSuper) velocity *= 0.65f;
            airborne = true;
            airVel = velocity;
            airDamage = landDamage;
            bounces = 0;
            knock = Vector3.zero;
            whiteUntil = Time.time + 0.08f;
            if (anim != null) { anim.speed = 1f; anim.SetTrigger(HitId); }
        }

        void UpdateAirborne(float dt)
        {
            Vector3 p = transform.position;
            airVel.y -= 24f * dt;
            p += airVel * dt;
            var flat = Arena.Clamp(new Vector3(p.x, 0f, p.z));   // không bay qua tường ra rừng
            p.x = flat.x; p.z = flat.z;
            Vector3 spinAxis = Vector3.Cross(Vector3.up, new Vector3(airVel.x, 0f, airVel.z));
            if (spinAxis.sqrMagnitude > 0.01f) transform.Rotate(spinAxis.normalized, 540f * dt, Space.World);
            if (p.y > 0f) { transform.position = p; lastPos = p; return; }

            p.y = 0f;
            transform.position = p;
            lastPos = p;
            Color dust = new Color(0.9f, 0.85f, 0.75f);
            if (bounces == 0)
            {
                // Lần chạm đất đầu: mất máu, bụi + vòng sóng, nảy lên thấp
                bounces = 1;
                Fx.I.Dust(p, 0.9f);
                Fx.I.Shockwave(p, 1.5f, dust);
                Sfx.Punch(false);
                Vector3 bounce = new Vector3(airVel.x * 0.4f, Mathf.Max(2.5f, -airVel.y * 0.3f), airVel.z * 0.4f);
                Hp -= IsSuper ? airDamage * 0.25f : airDamage;
                if (Hp <= 0f)
                {
                    Hp = 0f;
                    airborne = false;
                    transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                    DieFlung(bounce, 1.3f);
                    return;
                }
                airVel = bounce;
                return;
            }
            airborne = false;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Fx.I.Dust(p, 0.6f);
            stunUntil = Time.time + 0.45f;
        }

        void Animate()
        {
            UpdateHpBar();
            UpdateHitFlash();
            if (body == null) return;
            bool super = IsSuper;
            if (super != superVisual) ApplySuperVisual(super);

            // Có hoạt ảnh thật thì chỉ nhích nhẹ người tới khi đấm; greybox thì lao mạnh hơn cho dễ thấy.
            float lunge = Time.time < lungeUntil - 0.18f ? (anim != null ? 0.2f : 0.35f) : 0f;
            float hover = super ? 1.2f + Mathf.Sin(Time.time * 4f) * 0.15f : 0f;
            // Dáng ra chiêu (bộ nhân vật không có hoạt ảnh đá nên nghiêng/nhấc/xoay cả thân bằng code)
            Quaternion poseRot = Quaternion.identity;
            float poseLift = 0f, poseFwd = 0f;
            bool posing = pose != Move.None && Time.time < poseEnd;
            if (posing)
            {
                float k = Mathf.InverseLerp(poseStart, poseEnd, Time.time);
                float bell = Mathf.Sin(k * Mathf.PI);
                switch (pose)
                {
                    case Move.Kick: poseRot = Quaternion.Euler(-38f * bell, 0f, 0f); poseLift = 0.3f * bell; poseFwd = 0.35f * bell; break;
                    case Move.Uppercut: poseRot = Quaternion.Euler(-18f * bell, 0f, 0f); poseLift = 0.75f * bell; break;
                    case Move.Spin: poseRot = Quaternion.Euler(0f, 360f * k, 0f); poseLift = 0.15f * bell; break;
                    case Move.Dash: poseRot = Quaternion.Euler(24f * bell, 0f, 0f); poseFwd = 0.55f * bell; break;
                }
                body.localRotation = bodyBaseRot * poseRot;
            }
            else
            {
                if (pose != Move.None) pose = Move.None;
                body.localRotation = Quaternion.Slerp(body.localRotation, bodyBaseRot, 18f * Time.deltaTime);
            }
            Vector3 targetLocal = new Vector3(0f, bodyBaseY + hover + poseLift, lunge + poseFwd);
            body.localPosition = Vector3.Lerp(body.localPosition, targetLocal, (posing ? 40f : 25f) * Time.deltaTime);

            float flash = Time.time < flashUntil ? 1.15f : 1f;
            float scale = (super ? 1.6f : 1f) * flash;
            body.localScale = Vector3.Lerp(body.localScale, Vector3.one * scale, 20f * Time.deltaTime);
        }

        void ApplySuperVisual(bool super)
        {
            superVisual = super;
            if (renderers == null) return;
            var assets = GameAssets.I;
            bool greybox = anim == null && assets.FighterPrefab(Team) == null;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                if (super)
                {
                    var arr = new Material[renderers[i].sharedMaterials.Length];
                    for (int k = 0; k < arr.Length; k++)
                        arr[k] = anim != null && k < originalMaterials[i].Length ? TeamMaterials.Hero(originalMaterials[i][k], Team) : TeamMaterials.Super(Team);
                    renderers[i].sharedMaterials = arr;
                }
                else if (greybox)
                {
                    var mat = assets.TeamMaterial(Team);
                    if (mat != null) renderers[i].sharedMaterial = mat;
                }
                else
                {
                    renderers[i].sharedMaterials = originalMaterials[i];
                }
            }
        }
    }
}
