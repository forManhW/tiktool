using System;
using System.IO;
using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Cấu hình lưu tại &lt;persistentDataPath&gt;/settings.json, chỉnh qua menu F10 hoặc sửa trực tiếp.
    /// </summary>
    [Serializable]
    public class GameSettings
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;

        [Header("Luật ván & Mục tiêu")]
        public int goalFloors = 100;
        public int targetWins = 10;
        public float baseMaxHp = 100f;
        public float baseDamagePerOverflowFloor = 10f;
        public int livesPerRound = 3;
        public float queueIntervalSec = 1.0f;

        [Header("Cửa sổ & Âm thanh")]
        public int windowSize = 1080;
        public bool musicEnabled = true;
        public bool sfxEnabled = true;
        public float musicVolume = 0.65f;
        public float sfxVolume = 0.85f;
        public bool ttsEnabled = true;

        [Header("Xếp bánh (dễ chơi, nhàn tay)")]
        public float baseMoveSpeed = 2.6f;
        public float speedScaleAtTop = 1.2f;
        public float perfectToleranceRatio = 0.14f;
        public float minWidthRatio = 0.5f;

        public static GameSettings Current { get; private set; } = new GameSettings();
        public static string FilePath => Path.Combine(Application.persistentDataPath, "settings.json");

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = new GameSettings();
            Changed = null;
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var loaded = JsonUtility.FromJson<GameSettings>(File.ReadAllText(FilePath));
                    if (loaded != null) Current = loaded;
                    Current.version = CurrentVersion;
                }
                ClampValues(Current);
                SaveInternal(notify: false);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Settings] Không đọc được settings.json, dùng mặc định: {e.Message}");
                Current = new GameSettings();
            }
        }

        public static void Save()
        {
            ClampValues(Current);
            SaveInternal(notify: true);
        }

        static void SaveInternal(bool notify)
        {
            try
            {
                string dir = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(FilePath, JsonUtility.ToJson(Current, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Settings] Không lưu được settings.json: {e.Message}");
            }

            if (notify) Changed?.Invoke();
        }

        static void ClampValues(GameSettings s)
        {
            if (s == null) return;
            s.goalFloors = Mathf.Clamp(s.goalFloors, 5, 500);
            s.targetWins = Mathf.Clamp(s.targetWins, 0, 999);
            s.baseMaxHp = Mathf.Clamp(s.baseMaxHp, 10f, 5000f);
            s.baseDamagePerOverflowFloor = Mathf.Clamp(s.baseDamagePerOverflowFloor, 1f, 500f);
            s.livesPerRound = Mathf.Clamp(s.livesPerRound, 1, 5);
            s.queueIntervalSec = Mathf.Clamp(s.queueIntervalSec, 0.2f, 10f);
            s.windowSize = Mathf.Clamp(s.windowSize, 480, 2160);
            s.musicVolume = Mathf.Clamp01(s.musicVolume);
            s.sfxVolume = Mathf.Clamp01(s.sfxVolume);
            s.baseMoveSpeed = Mathf.Clamp(s.baseMoveSpeed, 0.8f, 10f);
            s.speedScaleAtTop = Mathf.Clamp(s.speedScaleAtTop, 1.0f, 2.5f);
            s.perfectToleranceRatio = Mathf.Clamp(s.perfectToleranceRatio, 0.05f, 0.35f);
            s.minWidthRatio = Mathf.Clamp(s.minWidthRatio, 0.25f, 0.9f);
        }
    }
}
