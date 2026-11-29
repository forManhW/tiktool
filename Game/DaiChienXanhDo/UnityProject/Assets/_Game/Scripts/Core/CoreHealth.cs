using UnityEngine;

namespace DaiChienXanhDo
{
    /// <summary>Lõi của một phe. Không có cách hồi máu; về 0 là thua ván.</summary>
    public class CoreHealth : MonoBehaviour
    {
        public Team team;
        public float radius = 1.8f;

        /// <summary>Độ cao đặt thanh máu lõi (lâu đài cao khoảng 10m).</summary>
        public static float BarHeight = 9.5f;

        public float Radius => radius;
        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        public float Ratio => MaxHp > 0f ? Hp / MaxHp : 0f;

        Vector3 baseScale;
        float shakeUntil;

        void Awake()
        {
            baseScale = transform.localScale;
            ResetHp();
        }

        public void ResetHp()
        {
            MaxHp = GameSettings.Current.coreMaxHp;
            Hp = MaxHp;
            transform.localScale = baseScale;
            GameEvents.RaiseCoreHealthChanged(team, Hp, MaxHp);
        }

        public void TakeDamage(float amount, Viewer by)
        {
            var match = MatchManager.I;
            if (match == null || !match.IsFighting || Hp <= 0f || amount <= 0f) return;
            Hp = Mathf.Max(0f, Hp - amount);
            shakeUntil = Time.time + 0.15f;
            GameEvents.RaiseCoreHealthChanged(team, Hp, MaxHp);
            if (Hp <= 0f) match.OnCoreDestroyed(team);
        }

        Transform castle;
        float nextRubbleAt, nextSmokeAt;

        // Khung bao thật của mô hình lâu đài để đặt khói/lửa lên MÁI (không lọt vào trong tường)
        Bounds castleBounds;
        bool boundsReady;
        Vector3[] smokePoints;

        void EnsureSmokePoints()
        {
            if (boundsReady) return;
            boundsReady = true;
            var root = castle != null ? castle : transform;
            bool has = false;
            foreach (var rd in root.GetComponentsInChildren<Renderer>())
            {
                if (rd is ParticleSystemRenderer) continue;
                if (!has) { castleBounds = rd.bounds; has = true; } else castleBounds.Encapsulate(rd.bounds);
            }
            if (!has) castleBounds = new Bounds(transform.position + Vector3.up * 5f, new Vector3(6f, 10f, 6f));
            // 4 điểm trên mái quanh tháp chính, cao ~80% chiều cao lâu đài
            Vector3 c = castleBounds.center, e = castleBounds.extents;
            float y = castleBounds.min.y + castleBounds.size.y * 0.8f;
            smokePoints = new[]
            {
                new Vector3(c.x - e.x * 0.45f, y, c.z + e.z * 0.3f), new Vector3(c.x + e.x * 0.4f, y - 1f, c.z - e.z * 0.35f),
                new Vector3(c.x, y + 1.2f, c.z), new Vector3(c.x - e.x * 0.2f, y - 1.5f, c.z - e.z * 0.45f),
            };
        }

        /// <summary>Lâu đài bị thương: dưới 50% bốc khói nhẹ, dưới 25% cháy rực + khói đen dày, để người xem thấy cần vào cứu.</summary>
        void DamageSmoke()
        {
            float r = Ratio;
            if (r >= 0.5f || Time.time < nextSmokeAt || Fx.I == null) return;
            EnsureSmokePoints();
            bool burning = r < 0.25f;
            nextSmokeAt = Time.time + (burning ? 0.05f : 0.14f);
            int points = burning ? smokePoints.Length : 2;
            var p = smokePoints[Random.Range(0, points)] + Random.insideUnitSphere * 0.6f;
            Fx.I.CastleSmoke(p, burning);
        }

        void Update()
        {
            if (castle == null) castle = transform.Find("Castle");
            if (Hp <= 0f)
            {
                // Lâu đài sụp: rung mạnh, nghiêng, chìm xuống đất, khói bụi bốc lên
                if (castle != null)
                {
                    var p = castle.localPosition;
                    castle.localPosition = new Vector3(Random.Range(-0.08f, 0.08f), Mathf.MoveTowards(p.y, -9f, 3.5f * Time.deltaTime), Random.Range(-0.08f, 0.08f));
                    castle.localRotation = Quaternion.Slerp(castle.localRotation, Quaternion.Euler(8f, castle.localEulerAngles.y, 6f), 0.8f * Time.deltaTime);
                    if (Time.time >= nextRubbleAt && p.y > -8f) { nextRubbleAt = Time.time + 0.12f; Fx.I.Dust(transform.position + Random.insideUnitSphere * 2.5f, 3f); }
                }
                else transform.localScale = Vector3.Lerp(transform.localScale, new Vector3(baseScale.x * 1.4f, baseScale.y * 0.1f, baseScale.z * 1.4f), 5f * Time.deltaTime);
                return;
            }
            if (castle != null && castle.localPosition.y < 0f) { castle.localPosition = Vector3.zero; castle.localRotation = Quaternion.Euler(0f, castle.localEulerAngles.y, 0f); }
            DamageSmoke();
            float s = Time.time < shakeUntil ? 1f + Random.Range(-0.03f, 0.03f) : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, baseScale * s, 20f * Time.deltaTime);
        }
    }
}
