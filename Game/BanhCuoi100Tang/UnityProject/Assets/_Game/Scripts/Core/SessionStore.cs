using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace BanhCuoi100Tang
{
    [Serializable]
    public class SessionRankRecord
    {
        public string userId;
        public string nickname;
        public int points;
    }

    [Serializable]
    public class RoundLogRecord
    {
        public string time;
        public bool won;
        public string reason;
        public int winsAfter;
    }

    [Serializable]
    public class SessionDayData
    {
        public string date;
        public int wins; // Cho phép số âm không giới hạn (vd. -100)
        public int rounds;
        public List<SessionRankRecord> topPha = new List<SessionRankRecord>();
        public List<SessionRankRecord> topGiup = new List<SessionRankRecord>();
        public List<RoundLogRecord> history = new List<RoundLogRecord>();
    }

    /// <summary>
    /// Lưu số Win (kể cả số âm), lịch sử ván và Top Phá / Top Giúp theo ngày ở &lt;persistentDataPath&gt;/data/YYYY-MM-DD.json. Giữ 30 ngày.
    /// </summary>
    public static class SessionStore
    {
        const int KeepDays = 30;
        const int MaxHistoryEntries = 200;

        public static SessionDayData Data { get; private set; } = new SessionDayData();

        static bool dirty;
        static float nextSaveAt;
        static float nextDateCheckAt;

        static string Dir => Path.Combine(Application.persistentDataPath, "data");
        static string Today => DateTime.Now.ToString("yyyy-MM-dd");
        static string FileFor(string date) => Path.Combine(Dir, date + ".json");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Data = new SessionDayData();
            dirty = false;
            nextSaveAt = 0f;
            nextDateCheckAt = 0f;
        }

        public static void Load()
        {
            string date = Today;
            Data = new SessionDayData { date = date };
            try
            {
                Directory.CreateDirectory(Dir);
                string path = FileFor(date);
                if (File.Exists(path))
                {
                    var loaded = JsonUtility.FromJson<SessionDayData>(File.ReadAllText(path));
                    if (loaded != null) Data = loaded;
                }
                Data.date = date;
                if (Data.topPha == null) Data.topPha = new List<SessionRankRecord>();
                if (Data.topGiup == null) Data.topGiup = new List<SessionRankRecord>();
                if (Data.history == null) Data.history = new List<RoundLogRecord>();
                Prune();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SessionStore] Không tải được dữ liệu ngày: {e.Message}");
            }
        }

        public static bool Tick()
        {
            bool rolled = false;
            if (Time.unscaledTime >= nextDateCheckAt)
            {
                nextDateCheckAt = Time.unscaledTime + 10f;
                if (!string.IsNullOrEmpty(Data.date) && Data.date != Today)
                {
                    Save();
                    Load();
                    rolled = true;
                }
            }
            if (dirty && Time.unscaledTime >= nextSaveAt) Save();
            return rolled;
        }

        public static void SetWins(int wins)
        {
            Data.wins = wins;
            Save();
        }

        public static void RecordRound(bool won, RoundEndReason reason, int winsAfter)
        {
            Data.wins = winsAfter;
            Data.rounds++;
            Data.history.Add(new RoundLogRecord
            {
                time = DateTime.Now.ToString("HH:mm:ss"),
                won = won,
                reason = reason.ToString(),
                winsAfter = winsAfter
            });
            if (Data.history.Count > MaxHistoryEntries)
            {
                Data.history.RemoveRange(0, Data.history.Count - MaxHistoryEntries);
            }
            Save();
        }

        public static void AddScore(string userId, string userName, EffectSide side, int points)
        {
            if (string.IsNullOrWhiteSpace(userId) || points <= 0) return;

            var list = side == EffectSide.Help ? Data.topGiup : Data.topPha;
            SessionRankRecord rec = null;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].userId, userId, StringComparison.OrdinalIgnoreCase))
                {
                    rec = list[i];
                    break;
                }
            }

            if (rec == null)
            {
                rec = new SessionRankRecord { userId = userId };
                list.Add(rec);
            }

            if (!string.IsNullOrWhiteSpace(userName)) rec.nickname = userName.Trim();
            else if (string.IsNullOrEmpty(rec.nickname)) rec.nickname = userId;

            rec.points += points;
            MarkDirty();
        }

        public static RankEntry[] GetTop(EffectSide side, int count = 10)
        {
            var list = side == EffectSide.Help ? Data.topGiup : Data.topPha;
            if (list == null || list.Count == 0) return Array.Empty<RankEntry>();

            return list
                .Where(r => r != null && r.points > 0)
                .OrderByDescending(r => r.points)
                .Take(Mathf.Max(1, count))
                .Select(r => new RankEntry
                {
                    UserId = r.userId,
                    Nickname = string.IsNullOrWhiteSpace(r.nickname) ? r.userId : r.nickname,
                    Points = r.points
                })
                .ToArray();
        }

        public static void ResetWins()
        {
            Data.wins = 0;
            Data.rounds = 0;
            Save();
        }

        public static void ResetLeaderboard()
        {
            Data.topPha.Clear();
            Data.topGiup.Clear();
            Save();
        }

        public static void Save()
        {
            try
            {
                if (string.IsNullOrEmpty(Data.date)) Data.date = Today;
                Directory.CreateDirectory(Dir);
                File.WriteAllText(FileFor(Data.date), JsonUtility.ToJson(Data, true));
                dirty = false;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SessionStore] Không lưu được dữ liệu ngày: {e.Message}");
            }
        }

        static void MarkDirty()
        {
            if (!dirty) nextSaveAt = Time.unscaledTime + 5f;
            dirty = true;
        }

        static void Prune()
        {
            var cutoff = DateTime.Now.Date.AddDays(-KeepDays);
            foreach (var file in Directory.GetFiles(Dir, "????-??-??.json"))
            {
                if (DateTime.TryParse(Path.GetFileNameWithoutExtension(file), out var d) && d < cutoff)
                {
                    try { File.Delete(file); } catch { }
                }
            }
        }
    }
}
