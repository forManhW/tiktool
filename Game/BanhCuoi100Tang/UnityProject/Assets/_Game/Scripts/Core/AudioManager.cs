using System.Collections.Generic;
using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Quản lý nhạc nền (Kevin MacLeod) và âm thanh SFX theo cấu hình GameSettings.
    /// Tự tăng nhịp/chuyển nhạc cao trào khi tháp trên 80%, đế bánh dưới 35% HP, hoặc hàng đợi >= 20.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I { get; private set; }

        AudioSource musicSource;
        AudioSource sfxSource;
        readonly Dictionary<string, AudioClip> sfxLookup = new Dictionary<string, AudioClip>(System.StringComparer.OrdinalIgnoreCase);

        bool intenseMode;
        float checkIntensityAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            I = null;
        }

        void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }
            I = this;

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            LoadClipCache();
            RefreshVolumes();
            StartMusic(false);
        }

        void OnEnable()
        {
            GameSettings.Changed += RefreshVolumes;
        }

        void OnDisable()
        {
            GameSettings.Changed -= RefreshVolumes;
        }

        void Update()
        {
            if (Time.unscaledTime < checkIntensityAt) return;
            checkIntensityAt = Time.unscaledTime + 0.5f;

            var rm = RoundManager.I;
            if (rm == null) return;

            bool highTower = rm.GoalFloors > 0 && (float)rm.Floor / rm.GoalFloors >= 0.80f;
            bool lowBase = rm.BaseMaxHp > 0f && rm.BaseHp / rm.BaseMaxHp < 0.35f;
            bool hotQueue = rm.QueueLength >= 20;
            bool wantIntense = GameState.CurrentPhase == Phase.Playing && (highTower || lowBase || hotQueue);

            if (wantIntense != intenseMode)
            {
                SetMusicIntensity(wantIntense);
            }
        }

        void LoadClipCache()
        {
            sfxLookup.Clear();
            var assets = GameAssets.I;
            if (assets != null && assets.sfxClips != null)
            {
                for (int i = 0; i < assets.sfxClips.Length; i++)
                {
                    var entry = assets.sfxClips[i];
                    if (!string.IsNullOrEmpty(entry.key) && entry.clip != null)
                        sfxLookup[entry.key] = entry.clip;
                }
            }
        }

        void StartMusic(bool intense)
        {
            intenseMode = intense;
            var assets = GameAssets.I;
            if (assets == null || musicSource == null) return;

            AudioClip desired = intense
                ? (assets.bgmIntense != null ? assets.bgmIntense : assets.bgmNormal)
                : (assets.bgmNormal != null ? assets.bgmNormal : assets.bgmSneaky);

            if (desired == null) return;

            if (musicSource.clip != desired)
            {
                musicSource.clip = desired;
            }
            musicSource.pitch = intense && assets.bgmIntense == null ? 1.12f : 1.0f;

            if (GameSettings.Current.musicEnabled && !musicSource.isPlaying)
            {
                musicSource.Play();
            }
        }

        public void SetMusicIntensity(bool intense)
        {
            if (intenseMode == intense) return;
            StartMusic(intense);
        }

        public void RefreshVolumes()
        {
            var s = GameSettings.Current;
            if (musicSource != null)
            {
                musicSource.volume = s.musicEnabled ? Mathf.Clamp01(s.musicVolume) : 0f;
                if (s.musicEnabled)
                {
                    if (musicSource.clip != null && !musicSource.isPlaying) musicSource.Play();
                }
                else
                {
                    if (musicSource.isPlaying) musicSource.Pause();
                }
            }

            if (sfxSource != null)
            {
                sfxSource.volume = s.sfxEnabled ? Mathf.Clamp01(s.sfxVolume) : 0f;
            }
        }

        public void PlaySfx(string clipName, float volumeScale = 1f, float pitch = 1f)
        {
            if (string.IsNullOrEmpty(clipName)) return;
            if (!GameSettings.Current.sfxEnabled || sfxSource == null) return;

            if (!sfxLookup.TryGetValue(clipName, out var clip) || clip == null)
            {
                clip = GameAssets.I != null ? GameAssets.I.FindSfx(clipName) : null;
                if (clip != null) sfxLookup[clipName] = clip;
            }

            if (clip != null)
            {
                PlaySfx(clip, volumeScale, pitch);
            }
        }

        public void PlaySfx(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
        {
            if (clip == null || !GameSettings.Current.sfxEnabled || sfxSource == null) return;
            sfxSource.pitch = Mathf.Clamp(pitch, 0.5f, 2.0f);
            float vol = Mathf.Clamp01(GameSettings.Current.sfxVolume) * Mathf.Clamp01(volumeScale);
            if (vol > 0.001f)
            {
                sfxSource.PlayOneShot(clip, vol);
            }
        }
    }
}
