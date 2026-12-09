using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace DauTruong
{
    /// <summary>
    /// Chạy thử tự động, không cần người bấm: DauTruong.exe --autotest &lt;thư mục ảnh&gt;
    /// Thả bot và người xem, tặng lần lượt từng loại quà, chụp màn hình sau mỗi chặng, ghi kết quả vào Player.log rồi thoát.
    /// </summary>
    public class AutoTest : MonoBehaviour
    {
        string outDir;

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "--autotest");
            if (i < 0) { enabled = false; return; }
            outDir = i + 1 < args.Length && !args[i + 1].StartsWith("--") ? args[i + 1] : Path.Combine(Application.persistentDataPath, "autotest");
            Directory.CreateDirectory(outDir);
            StartCoroutine(Run());
        }

        static ViewerInfo V(int n) => new ViewerInfo { Id = "test-" + n, Nickname = new[] { "Nguyễn Văn An", "Trần Thị Bình", "Lê Hoàng Châu", "Phạm Đức Dũng" }[n % 4] };

        void Do(string action, int who, float? amount = null, float? seconds = null)
        {
            var r = ArenaGame.I.HandleAction(action, new ActionParams { Amount = amount, Seconds = seconds }, V(who));
            Debug.Log($"[AutoTest] {action} → {(r.ok ? "ok" : "LỖI " + r.error)} | còn trên đảo: {ArenaGame.I.AliveCount}");
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(outDir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[AutoTest] Chụp " + path);
            yield return null;
        }

        IEnumerator Run()
        {
            yield return new WaitForSeconds(1f);
            for (int n = 0; n < 4; n++) Do("heal", n);   // tim/quà tự thả người vào đảo
            Do("spawn_bots", 0, amount: 14);
            yield return new WaitForSeconds(4f);
            yield return Shot("01_vao_dao");

            Do("sword", 0, seconds: 6f); Do("sword", 3, seconds: 7f); Do("fire_fist", 1, seconds: 6f); Do("ice_fist", 2, seconds: 6f); Do("robot_laser", 3, seconds: 6f);
            Do("superhero", 2); // phải trả LỖI vì đã xóa siêu nhân
            // Kiểm tra độ trễ 1 giây: lúc 0.35s robot chưa biến hình, sau 1.35s robot đã biến hình xong + thấy rõ model 3D & quả cầu lửa
            yield return new WaitForSeconds(0.35f);
            bool robotEarly = ArenaGame.I.All.Any(f => f.BodyKey == "robot");
            yield return new WaitForSeconds(1.35f);
            bool robotAfter = ArenaGame.I.All.Any(f => f.BodyKey == "robot");
            Debug.Log($"[AutoTest] Kiểm tra trễ 1s & biến hình robot: luc0.35s={robotEarly}, luc1.7s={robotAfter}, soLanTrieuHoi={ArenaGame.I.RobotSummonCount}");
            int iceVictims = ArenaGame.I.All.Count(f => f.IceImmuneT > 0f);
            var iceF = ArenaGame.I.All.FirstOrDefault(f => f.Id == "test-2");
            Debug.Log($"[AutoTest] Kiểm tra nắm đấm băng: ice={iceF?.Buffs["ice"]:0.0}s, số người đã bị đấm đóng băng={iceVictims}, đang băng do đấm={ArenaGame.I.All.Count(f => f.FistFrozen)}");
            yield return Shot("02_bien_hinh");

            // Xếp hàng robot: tặng thêm khi đang là robot → chờ; robot bị hạ mà còn lượt chờ → robot mới rơi xuống, đầy máu, không bị loại
            var r3 = ArenaGame.I.All.FirstOrDefault(f => f.Id == "test-3");
            Do("robot_laser", 3, seconds: 6f);
            int r3Queue = r3?.BuffQueue["robot"].Count ?? -1;
            float r3Left = r3?.Buffs["robot"] ?? -1f;
            if (r3 != null && r3.Alive && r3.BodyKey == "robot") { r3.Hp = 1f; r3.KnockOut(null, Vector3.right); }
            Debug.Log($"[AutoTest] Kiểm tra xếp hàng robot: hangChoSauKhiTang={r3Queue} (phải 1), giayLuot1={r3Left:0.0}, " +
                      $"sauKhiBiHa: conSong={r3?.Alive}, laRobot={r3?.BodyKey == "robot"}, mau={r3?.Hp:0}/{r3?.MaxHp:0}, hangCho={r3?.BuffQueue["robot"].Count}, giayLuot2={r3?.Buffs["robot"]:0.0}");
            // Xếp hàng hiệu ứng thường: kiếm lần 2 chờ, không cộng giây
            var s0 = ArenaGame.I.All.FirstOrDefault(f => f.Id == "test-0");
            float s0Before = s0?.Buffs["sword"] ?? -1f;
            Do("sword", 0, seconds: 5f);
            Debug.Log($"[AutoTest] Kiểm tra xếp hàng kiếm: giayTruoc={s0Before:0.0}, giaySau={s0?.Buffs["sword"]:0.0} (phải bằng nhau), hangCho={s0?.BuffQueue["sword"].Count} (phải 1)");

            Do("spin", 1, seconds: 4f); Do("giant", 1, seconds: 4f); Do("invincible", 2, seconds: 2f);
            // Kiểm tra combo Nắm đấm lửa + Lốc xoáy trên cùng 1 người (#1): phải cộng dồn và di chuyển bình thường, không đứng im
            var comboF = ArenaGame.I.All.FirstOrDefault(f => f.Id == "test-1");
            Vector3 comboStart = comboF != null ? comboF.Pos : Vector3.zero;
            // chờ có người bị đấm lửa bốc cháy rồi chụp
            for (float w = 0f; w < 2.5f && !ArenaGame.I.All.Any(f => f.Alive && f.BurnT > 0.5f); w += 0.1f) yield return new WaitForSeconds(0.1f);
            var burning = ArenaGame.I.All.FirstOrDefault(f => f.Alive && f.BurnT > 0.5f);
            if (burning != null)
            {
                var vp = Camera.main.WorldToViewportPoint(burning.Pos + Vector3.up);
                Debug.Log($"[AutoTest] Có người đang bốc cháy: {burning.Name}, viewport=({vp.x:0.00},{vp.y:0.00})");
            }
            else Debug.Log("[AutoTest] Chưa ai bị đấm lửa trong 2.5s");
            yield return Shot("02c_boc_chay");
            // châm lửa người đứng xa đám đông nhất để nhìn rõ ngọn lửa bao quanh người
            var alive = ArenaGame.I.All.Where(f => f.Alive).ToList();
            var lone = alive.OrderByDescending(f => alive.Where(o => o != f).Select(o => Vector3.Distance(o.Pos, f.Pos)).DefaultIfEmpty(99f).Min()).FirstOrDefault();
            if (lone != null)
            {
                lone.BurnT = 3f;
                yield return new WaitForSeconds(0.5f);
                var lvp = Camera.main.WorldToViewportPoint(lone.Pos + Vector3.up);
                Debug.Log($"[AutoTest] Châm lửa riêng: {lone.Name}, viewport=({lvp.x:0.00},{lvp.y:0.00})");
                yield return Shot("02d_lua_rieng");
            }
            Do("lightning", 3, amount: 8);
            yield return new WaitForSeconds(1.45f); // chờ 1s intro + sét đang đánh diện rộng toàn đảo
            float comboDist = comboF != null ? Vector2.Distance(new Vector2(comboStart.x, comboStart.z), new Vector2(comboF.Pos.x, comboF.Pos.z)) : 0f;
            Debug.Log($"[AutoTest] Kiểm tra combo lửa+lốc xoáy: fire={comboF?.Buffs["fire"]:0.0}s, spin={comboF?.Buffs["spin"]:0.0}s, đã di chuyển={comboDist:0.00}m");
            yield return Shot("03_set");
            Debug.Log($"[AutoTest] Kiểm tra mây giông 3D: soLanGoiSet={ArenaGame.I.StormCount}, soLanPhatTieng={ArenaGame.I.SfxPlayed}, coTiengBom={GameAssets.I.sfxBomb != null}, coTiengSet={GameAssets.I.sfxLightning != null}");
            int bombF0 = Time.frameCount; float bombT0 = Time.realtimeSinceStartup;
            Do("bomb", 0);
            yield return new WaitForSeconds(1.15f); // máy bay vừa ngang tâm đảo, bom đang rơi
            yield return Shot("04a_may_bay");
            yield return new WaitForSeconds(0.6f); // 7 quả bom đang nổ rải khắp sân
            Debug.Log($"[AutoTest] FPS trong lúc máy bay ném bom: {(Time.frameCount - bombF0) / Mathf.Max(0.01f, Time.realtimeSinceStartup - bombT0):0}");
            yield return Shot("04_bom");
            Do("shockwave", 1);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("05a_orc_gam");
            yield return new WaitForSeconds(0.55f);
            yield return Shot("05b_orc_nhay");
            yield return new WaitForSeconds(0.4f); // chờ 1s intro + đáp đất nứt kín đảo
            yield return Shot("05_dam_dat");
            Debug.Log($"[AutoTest] Kiểm tra quái Orc 3D: soLanDapChuy={ArenaGame.I.OrcSlamCount}");
            yield return new WaitForSeconds(2.6f); // chờ các võ sĩ bị K.O despawn xong hẳn
            // Thả lại người chơi #0, #1 và 10 bot (vì sét/bom/dậm đất mạnh đã quét sạch lính thường) để kiểm tra đóng băng & bất tử
            Do("heal", 0); Do("heal", 1); Do("spawn_bots", 2, amount: 10);
            yield return new WaitForSeconds(1.6f);
            Do("freeze", 2, seconds: 5.5f);
            yield return new WaitForSeconds(0.65f);
            yield return Shot("06a_bong_tuyet");
            yield return new WaitForSeconds(0.38f);
            yield return Shot("06a2_pha_hoi");
            yield return new WaitForSeconds(0.22f);
            Debug.Log($"[AutoTest] Kiểm tra bông tuyết + thần băng 3D: bongTuyet={ArenaGame.I.SnowflakeCount}, thanBang={ArenaGame.I.IceWizardCount}"); // chờ 1s intro + băng phủ toàn đảo + đóng băng toàn bộ đối thủ
            // Ghi tọa độ các võ sĩ đang đóng băng; thử cho người #1 (đang bị băng) biến hình Robot + dậm đất → phải thành robot nhưng vẫn đứng im trong khối băng!
            var frozenSnap = ArenaGame.I.All.Where(f => f.Alive && f.IsFrozen).ToDictionary(f => f.Id, f => f.Pos);
            var f1 = ArenaGame.I.All.FirstOrDefault(f => f.Id == "test-1");
            Vector3 f1Start = f1 != null ? f1.Pos : Vector3.zero;
            yield return Shot("06_dong_bang");
            Do("robot_laser", 1, seconds: 5f);
            Do("shockwave", 1);
            yield return new WaitForSeconds(1.35f);
            float f1Drift = f1 != null ? Vector2.Distance(new Vector2(f1Start.x, f1Start.z), new Vector2(f1.Pos.x, f1.Pos.z)) : -1f;
            Debug.Log($"[AutoTest] Kiểm tra đang đóng băng vẫn biến Robot & dậm đất nhưng bất động: body={f1?.BodyKey}, stillFrozen={f1?.IsFrozen}, drift={f1Drift:0.000}m");
            yield return Shot("06a_robot_dong_bang");

            // Kiểm tra Bất tử xóa ngay đóng băng và kháng luôn lần đóng băng tiếp theo
            Do("invincible", 1, seconds: 3f);
            bool cleansedFrozen = f1 != null && !f1.IsFrozen;
            Do("freeze", 2, seconds: 2.5f);
            yield return new WaitForSeconds(1.25f);
            bool resistedFreeze = f1 != null && !f1.IsFrozen;
            Debug.Log($"[AutoTest] Kiểm tra Bất tử xóa & kháng hiệu ứng bất lợi: daXoaBang={cleansedFrozen}, khangBangMoi={resistedFreeze}");

            float maxDrift = 0f;
            int brokenEarly = 0;
            foreach (var kv in frozenSnap)
            {
                if (kv.Key == "test-1") continue; // #1 đã tự bật bất tử để giải băng
                var f = ArenaGame.I.All.FirstOrDefault(x => x.Id == kv.Key);
                if (f != null && f.Alive)
                {
                    if (!f.IsFrozen) brokenEarly++;
                    maxDrift = Mathf.Max(maxDrift, Vector2.Distance(new Vector2(kv.Value.x, kv.Value.z), new Vector2(f.Pos.x, f.Pos.z)));
                }
            }
            Debug.Log($"[AutoTest] Kiểm tra đóng băng bất động kể cả khi nhận sát thương: {frozenSnap.Count} người, bị vỡ sớm={brokenEarly}, lệch ngang tối đa = {maxDrift:0.000}m");
            // Chờ hết thời lượng đóng băng & bất tử để kiểm chứng tự hết hiệu ứng, không vĩnh viễn
            yield return new WaitForSeconds(3.2f);
            int stillFrozen = ArenaGame.I.All.Count(f => f.IsFrozen);
            int stillInv = ArenaGame.I.All.Count(f => f.Buffs["invincible"] > 0f);
            Debug.Log($"[AutoTest] Kiểm tra hết thời lượng buff: còn đóng băng={stillFrozen}, còn bất tử={stillInv}");

            // Kiểm tra chồng nhiều video cùng lúc (freeze + shockwave + bomb) và hàng đợi khi spam bomb 2 lần liên tiếp
            int bombPlaysBefore = ArenaGame.I.BomberFlybyCount;
            Do("freeze", 2, seconds: 1.5f);
            Do("shockwave", 1);
            Do("bomb", 0);
            Do("bomb", 0);
            int qAfterSpam = ArenaGame.I.BomberFlybyCount - bombPlaysBefore;
            int bombQueued = ArenaGame.I.MajorQueued("bomb");
            yield return new WaitForSeconds(1.1f);
            yield return Shot("06b_chong_video");
            yield return new WaitForSeconds(2.2f);
            Debug.Log($"[AutoTest] Kiểm tra spam bomb 2 lần: ngayLucSpam topMayBay={qAfterSpam} (phải 1), dangCho={bombQueued} (phải 1), sau 3.3s tongTop={ArenaGame.I.BomberFlybyCount - bombPlaysBefore} (phải 2, lượt 2 trễ 0.7s)");
            Do("heal", 0, amount: 50f); Do("heal_full", 1);
            Do("khong_co_lenh_nay", 0);

            // để đánh nhau tự nhiên một lúc, thả thêm bot cho đông
            yield return new WaitForSeconds(6f);
            Do("spawn_bots", 0, amount: 10);
            yield return new WaitForSeconds(6f);
            yield return Shot("07_danh_nhau");
            yield return new WaitForSeconds(14f);
            yield return Shot("08_cuoi");

            // chờ tới khi có người trụ lại cuối cùng (+1 Sống), tối đa 40 giây
            var g = ArenaGame.I;
            float wait = 40f;
            while (wait > 0f && !g.All.Any(f => f.Wins > 0)) { wait -= Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(1f);
            yield return Shot("09_nguoi_thang");
            Debug.Log(g.All.Any(f => f.Wins > 0) ? "[AutoTest] Có người trụ lại cuối cùng: OK" : "[AutoTest] LỖI: 40 giây mà chưa ai được +1 Sống");
            if (!g.All.Any(f => f.Wins > 0))
                foreach (var f in g.All)
                    Debug.Log($"[AutoTest]   còn: {f.Name} state={f.State} alive={f.Alive} pos={f.Pos} target={f.Target?.Name} hp={f.Hp:0}/{f.MaxHp:0} buffs=" +
                              string.Join(",", Cfg.BuffKeys.Where(k => f.Buffs[k] > 0f).Select(k => $"{k}:{f.Buffs[k]:0.0}")));

            Debug.Log($"[AutoTest] Xong. Còn trên đảo: {g.AliveCount}. Top: " +
                      string.Join(", ", g.All.OrderByDescending(f => f.Wins).Take(5).Select(f => $"{f.Name} sống {f.Wins} chết {f.Deaths}")));
            Debug.Log($"[AutoTest] FPS trung bình khoảng {1f / Time.smoothDeltaTime:0}");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}
