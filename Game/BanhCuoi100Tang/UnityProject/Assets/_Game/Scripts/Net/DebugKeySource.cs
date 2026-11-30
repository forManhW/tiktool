using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Phím test nhanh 3 hiệu ứng cốt lõi Phase 5 (không xung đột với F2 ẩn HUD hay F10 cài đặt):
    /// - F5 = pha_tru_tang (-1)  |  Shift+F5 = giup_cong_tang (+1)
    /// - F6 = pha_tru_tang (-5)  |  Shift+F6 = giup_cong_tang (+5)
    /// - F7 = pha_quat_tran (1)  |  Shift+F7 = giup_cong_tang (+10)
    /// - F8 = pha_tru_tang (-15) |  Shift+F8 = giup_cong_tang (+20)
    /// </summary>
    public class DebugKeySource : MonoBehaviour
    {
        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || IsTypingInInputField()) return;

            bool shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

            if (kb.f5Key.wasPressedThisFrame)
                Trigger(shift ? "giup_cong_tang" : "pha_tru_tang", 1);
            if (kb.f6Key.wasPressedThisFrame)
                Trigger(shift ? "giup_cong_tang" : "pha_tru_tang", 5);
            if (kb.f7Key.wasPressedThisFrame)
                Trigger(shift ? "giup_cong_tang" : "pha_quat_tran", shift ? 10 : 1);
            if (kb.f8Key.wasPressedThisFrame)
                Trigger(shift ? "giup_cong_tang" : "pha_tru_tang", shift ? 20 : 15);
        }

        static void Trigger(string actionId, int amount)
        {
            var req = new EffectRequest
            {
                CommandId = Guid.NewGuid().ToString("N"),
                ActionId = actionId,
                Amount = Mathf.Max(1, amount),
                MinTier = 1,
                MaxTier = 6,
                UserId = null, // Phím test không ghi vào bảng xếp hạng
                UserName = null,
                AvatarUrl = null,
                EventType = "debug_key"
            };

            var (ok, err) = EffectRegistry.HandleCommand(req);
            if (!ok)
            {
                Debug.LogWarning($"[DebugKeySource] Lệnh {actionId} thất bại: {err}");
            }
        }

        static bool IsTypingInInputField()
        {
            var es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null) return false;
            var input = es.currentSelectedGameObject.GetComponent<TMP_InputField>();
            return input != null && input.isFocused;
        }
    }
}
