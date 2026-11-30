using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhCuoi100Tang.UI
{
    /// <summary>
    /// Menu cài đặt F10 cho streamer:
    /// Chỉnh goalFloors, targetWins (0 = vô hạn), baseMaxHp, baseDamagePerOverflowFloor,
    /// livesPerRound, queueIntervalSec, windowSize, âm lượng, TTS loa làng
    /// và nút thao tác nhanh +1 Win / -1 Win / Reset Win / Xóa hàng đợi.
    /// </summary>
    public class SettingsMenuView : MonoBehaviour
    {
        [Header("Root")]
        public GameObject panelRoot;

        [Header("Input Fields")]
        public TMP_InputField goalFloorsInput;
        public TMP_InputField targetWinsInput;
        public TMP_InputField baseMaxHpInput;
        public TMP_InputField overflowDmgInput;
        public TMP_InputField livesPerRoundInput;
        public TMP_InputField queueIntervalInput;

        [Header("Window Size Buttons (720 / 1080 / 1440)")]
        public Button win720Button;
        public Button win1080Button;
        public Button win1440Button;
        public TMP_Text windowSizeLabel;

        [Header("Audio & TTS")]
        public Slider musicSlider;
        public Slider sfxSlider;
        public Toggle ttsToggle;

        [Header("Quick Streamer Actions")]
        public Button addWinButton;
        public Button subWinButton;
        public Button resetWinsButton;
        public Button clearQueueButton;

        [Header("Footer")]
        public Button saveButton;
        public Button closeButton;
        public TMP_Text feedbackText;

        int selectedWindowSize = 1080;

        void Awake()
        {
            if (win720Button != null) win720Button.onClick.AddListener(() => SelectWindowSize(720));
            if (win1080Button != null) win1080Button.onClick.AddListener(() => SelectWindowSize(1080));
            if (win1440Button != null) win1440Button.onClick.AddListener(() => SelectWindowSize(1440));

            if (addWinButton != null) addWinButton.onClick.AddListener(() => { RoundManager.I?.AdjustWins(1); ShowFeedback("Đã +1 Win"); });
            if (subWinButton != null) subWinButton.onClick.AddListener(() => { RoundManager.I?.AdjustWins(-1); ShowFeedback("Đã -1 Win"); });
            if (resetWinsButton != null) resetWinsButton.onClick.AddListener(() => { RoundManager.I?.ResetWins(); ShowFeedback("Đã reset Win về 0"); });
            if (clearQueueButton != null) clearQueueButton.onClick.AddListener(() => { RoundManager.I?.ClearQueue(); ShowFeedback("Đã xóa hàng đợi"); });

            if (saveButton != null) saveButton.onClick.AddListener(SaveSettings);
            if (closeButton != null) closeButton.onClick.AddListener(() => SetVisible(false));

            SetVisible(false);
        }

        void OnEnable()
        {
            GameEvents.SettingsMenuRequested += Toggle;
        }

        void OnDisable()
        {
            GameEvents.SettingsMenuRequested -= Toggle;
        }

        public void Toggle()
        {
            bool next = panelRoot != null && !panelRoot.activeSelf;
            SetVisible(next);
            if (next) LoadFromSettings();
        }

        void SetVisible(bool visible)
        {
            if (panelRoot != null) panelRoot.SetActive(visible);
        }

        void LoadFromSettings()
        {
            var s = GameSettings.Current;
            if (s == null) return;

            SetField(goalFloorsInput, s.goalFloors.ToString(CultureInfo.InvariantCulture));
            SetField(targetWinsInput, s.targetWins.ToString(CultureInfo.InvariantCulture));
            SetField(baseMaxHpInput, Mathf.RoundToInt(s.baseMaxHp).ToString(CultureInfo.InvariantCulture));
            SetField(overflowDmgInput, Mathf.RoundToInt(s.baseDamagePerOverflowFloor).ToString(CultureInfo.InvariantCulture));
            SetField(livesPerRoundInput, s.livesPerRound.ToString(CultureInfo.InvariantCulture));
            SetField(queueIntervalInput, s.queueIntervalSec.ToString("0.0#", CultureInfo.InvariantCulture));

            SelectWindowSize(s.windowSize > 0 ? s.windowSize : 1080);

            if (musicSlider != null) musicSlider.value = Mathf.Clamp01(s.musicVolume);
            if (sfxSlider != null) sfxSlider.value = Mathf.Clamp01(s.sfxVolume);
            if (ttsToggle != null) ttsToggle.isOn = s.ttsEnabled;

            ShowFeedback(string.Empty);
        }

        void SaveSettings()
        {
            var s = GameSettings.Current;
            if (s == null) return;

            s.goalFloors = Mathf.Clamp(ParseInt(goalFloorsInput, s.goalFloors), 5, 500);
            s.targetWins = Mathf.Clamp(ParseInt(targetWinsInput, s.targetWins), 0, 999);
            s.baseMaxHp = Mathf.Clamp(ParseFloat(baseMaxHpInput, s.baseMaxHp), 10f, 5000f);
            s.baseDamagePerOverflowFloor = Mathf.Clamp(ParseFloat(overflowDmgInput, s.baseDamagePerOverflowFloor), 1f, 500f);
            s.livesPerRound = Mathf.Clamp(ParseInt(livesPerRoundInput, s.livesPerRound), 1, 5);
            s.queueIntervalSec = Mathf.Clamp(ParseFloat(queueIntervalInput, s.queueIntervalSec), 0.2f, 10f);
            s.windowSize = selectedWindowSize;

            if (musicSlider != null) s.musicVolume = Mathf.Clamp01(musicSlider.value);
            if (sfxSlider != null) s.sfxVolume = Mathf.Clamp01(sfxSlider.value);
            if (ttsToggle != null) s.ttsEnabled = ttsToggle.isOn;

            GameSettings.Save();
            UIStyleHelper.NotifySettingsSaved();
            ShowFeedback("Đã lưu! Một số thông số áp dụng từ ván sau.");
        }

        void SelectWindowSize(int size)
        {
            selectedWindowSize = size;
            if (windowSizeLabel != null)
                windowSizeLabel.text = $"Cửa sổ vuông: {size}×{size} (áp dụng khi mở lại)";
        }

        void ShowFeedback(string msg)
        {
            if (feedbackText != null) feedbackText.text = msg;
        }

        static void SetField(TMP_InputField field, string value)
        {
            if (field != null) field.text = value;
        }

        static int ParseInt(TMP_InputField field, int fallback)
        {
            if (field == null || !int.TryParse(field.text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v))
                return fallback;
            return v;
        }

        static float ParseFloat(TMP_InputField field, float fallback)
        {
            if (field == null) return fallback;
            string raw = field.text.Trim().Replace(',', '.');
            return float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
        }
    }
}
