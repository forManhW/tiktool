using System.Collections.Generic;
using UnityEngine;

namespace DaiChienXanhDo
{
    /// <summary>
    /// Tướng tiên phong: giữ sân luôn có giao tranh khi vắng quà (đầu ván, lúc mới lên live), để người lướt qua không thấy sân trống.
    /// - Chỉ xuất hiện khi trên sân KHÔNG có lính thật nào và đã yên ắng vài giây.
    /// - Mang tên top người tặng gần đây của từng phe (không có nhân vật vô danh: phe nào chưa có ai tặng thì không có tiên phong).
    /// - Không bao giờ đánh lõi; khi có lính thật vào sân một lúc thì rút lui để luật "phe chết hết thì lõi bị đánh" vẫn giữ nguyên.
    /// </summary>
    public class Vanguards : MonoBehaviour
    {
        const int PerTeam = 3;
        const float QuietBeforeSpawn = 4f;    // sân trống + không có lệnh trong ngần ấy giây thì gọi tiên phong
        const float RetireAfterReal = 6f;     // có lính thật trên sân ngần ấy giây thì tiên phong rút
        const float RespawnCooldown = 8f;

        float lastActivity, realSince = -1f, nextCheck;
        readonly float[] lastSpawn = { -99f, -99f };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<Vanguards>() != null) return;
            new GameObject("Vanguards").AddComponent<Vanguards>();
        }

        void OnEnable()
        {
            GameEvents.EffectStarted += OnEffect;
            GameEvents.PlayerJoined += OnJoined;
            GameEvents.RoundReset += OnReset;
        }

        void OnDisable()
        {
            GameEvents.EffectStarted -= OnEffect;
            GameEvents.PlayerJoined -= OnJoined;
            GameEvents.RoundReset -= OnReset;
        }

        void OnEffect(EffectNotice n) { lastActivity = Time.time; }
        void OnJoined(Viewer v) { lastActivity = Time.time; }
        void OnReset() { lastActivity = Time.time - QuietBeforeSpawn + 1.5f; lastSpawn[0] = lastSpawn[1] = -99f; } // ván mới: tiên phong ra sau ~1,5 giây

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;
            var match = MatchManager.I;
            var fm = FighterManager.I;
            if (match == null || fm == null || !match.IsFighting) return;

            int real = 0;
            var vanguards = new List<Fighter>();
            for (int t = 0; t < 2; t++)
                foreach (var f in fm.List((Team)t)) { if (f.IsVanguard) vanguards.Add(f); else real++; }

            if (real > 0)
            {
                if (realSince < 0f) realSince = Time.time;
                if (vanguards.Count > 0 && Time.time - realSince >= RetireAfterReal)
                    foreach (var v in vanguards) { Fx.I.Dust(v.transform.position, 1f); v.Die(); } // rút lui, nhường sân cho người xem
                return;
            }
            realSince = -1f;
            if (Time.time - lastActivity < QuietBeforeSpawn) return;

            // Cần cả hai phe có người để mang tên thì mới có giao tranh; một phe đứng không thì không gọi
            var donorsByTeam = new[] { DailyStore.RecentTop(Team.Blue, PerTeam), DailyStore.RecentTop(Team.Red, PerTeam) };
            if (donorsByTeam[0].Count == 0 || donorsByTeam[1].Count == 0) return;
            for (int t = 0; t < 2; t++)
            {
                var team = (Team)t;
                if (fm.Count(team) > 0 || Time.time - lastSpawn[t] < RespawnCooldown) continue;
                var donors = donorsByTeam[t];
                lastSpawn[t] = Time.time;
                foreach (var d in donors)
                {
                    var owner = new Viewer { Id = "vanguard:" + d.id, Nickname = d.nickname, Team = team, SupportTeam = team };
                    var f = fm.Spawn(team, owner, false);
                    if (f == null) break;
                    f.MarkVanguard();
                }
                Debug.Log($"[Match] Tướng tiên phong phe {team}: {string.Join(", ", donors.ConvertAll(x => x.nickname))}");
            }
        }
    }
}
