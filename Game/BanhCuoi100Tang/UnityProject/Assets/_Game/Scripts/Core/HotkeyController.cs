using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Phím điều khiển dùng Unity Input System:
    /// - Space / Click chuột trái: thả tầng bánh đang trượt
    /// - F2: ẩn/hiện toàn bộ HUD
    /// - F10: mở/đóng menu cài đặt
    /// - M / N: bật/tắt nhạc nền / âm thanh SFX
    /// - Ctrl+R: reset ván hiện tại (giữ số Win)
    /// - Ctrl+Shift+R: reset số Win về 0
    /// </summary>
    public class HotkeyController : MonoBehaviour
    {
        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            bool typingInField = IsTypingInInputField();

            if (kb != null)
            {
                bool ctrl = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
                bool shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

                if (kb.f2Key.wasPressedThisFrame)
                {
                    GameState.ToggleHud();
                }

                if (kb.f10Key.wasPressedThisFrame)
                {
                    if (!GameEvents.RaiseSettingsMenuRequested())
                    {
                        GameSettings.Save();
                        Application.OpenURL("file:///" + GameSettings.FilePath.Replace('\\', '/'));
                    }
                }

                if (!typingInField)
                {
                    if (kb.spaceKey.wasPressedThisFrame && GameState.CurrentPhase == Phase.Playing)
                    {
                        RoundManager.I?.RequestDrop();
                    }

                    if (kb.mKey.wasPressedThisFrame && !ctrl)
                    {
                        GameSettings.Current.musicEnabled = !GameSettings.Current.musicEnabled;
                        GameSettings.Save();
                    }

                    if (kb.nKey.wasPressedThisFrame && !ctrl)
                    {
                        GameSettings.Current.sfxEnabled = !GameSettings.Current.sfxEnabled;
                        GameSettings.Save();
                    }

                    if (ctrl && kb.rKey.wasPressedThisFrame && RoundManager.I != null)
                    {
                        if (shift) RoundManager.I.ResetWins();
                        else RoundManager.I.ResetRound();
                    }
                }
            }

            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !typingInField)
            {
                if (GameState.CurrentPhase == Phase.Playing && !IsPointerOverUi())
                {
                    RoundManager.I?.RequestDrop();
                }
            }
        }

        static bool IsTypingInInputField()
        {
            var es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null) return false;
            var input = es.currentSelectedGameObject.GetComponent<TMP_InputField>();
            return input != null && input.isFocused;
        }

        static bool IsPointerOverUi()
        {
            var es = EventSystem.current;
            return es != null && es.IsPointerOverGameObject();
        }
    }
}
