using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Bảng ánh xạ tinh gọn Phase 5: đúng 3 hiệu ứng người xem (giup_cong_tang, pha_tru_tang, pha_quat_tran)
    /// + 7 hàm Quản trị + định tuyến lệnh debug_*.
    /// </summary>
    public static class EffectRegistry
    {
        static readonly Dictionary<string, IEffect> Effects = new Dictionary<string, IEffect>(StringComparer.OrdinalIgnoreCase);
        static bool initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Effects.Clear();
            initialized = false;
        }

        static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            Register(new GiupCongTangEffect());
            Register(new PhaTruTangEffect());
            Register(new PhaQuatTranEffect());
        }

        static void Register(IEffect effect)
        {
            if (effect == null || string.IsNullOrEmpty(effect.Id)) return;
            Effects[effect.Id] = effect;
        }

        public static bool TryGet(string actionId, out IEffect effect)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(actionId))
            {
                effect = null;
                return false;
            }
            return Effects.TryGetValue(actionId, out effect);
        }

        /// <summary>
        /// Cổng xử lý tập trung mọi lệnh từ TikToolSource hoặc DebugKeySource.
        /// Trả (true, null) ngay khi xếp vào hàng đợi hoặc thực thi admin/debug thành công.
        /// </summary>
        public static (bool ok, string error) HandleCommand(EffectRequest req)
        {
            EnsureInitialized();
            string action = req.ActionId;
            if (string.IsNullOrWhiteSpace(action))
                return (false, "Thiếu mã hành động (action)");

            // 1. Lệnh debug_* cho test tự động (--test-dir)
            if (action.StartsWith("debug_", StringComparison.OrdinalIgnoreCase))
            {
                return DebugHooks.Handle(action);
            }

            // 2. 7 hàm Quản trị (chạy ngay, không chờ hàng đợi)
            if (action.StartsWith("admin_", StringComparison.OrdinalIgnoreCase))
            {
                return HandleAdmin(action, req.Amount);
            }

            // 3. 3 hiệu ứng cốt lõi -> xếp vào hàng đợi vô tận
            if (!TryGet(action, out var effect))
            {
                return (false, $"Hành động không hỗ trợ: {action}");
            }

            var queue = EffectQueue.I;
            if (queue == null)
            {
                return (false, "EffectQueue chưa sẵn sàng");
            }

            // Chuẩn hóa tên mặc định cho Test Lab (không ghi vào bảng xếp hạng vì UserId giữ nguyên null/rỗng)
            if (string.IsNullOrWhiteSpace(req.UserName))
            {
                req.UserName = req.ResolveDisplayUserName(effect.Side);
                req.UserId = null;
            }

            queue.Enqueue(effect, req);
            return (true, null);
        }

        static (bool ok, string error) HandleAdmin(string action, int rawAmount)
        {
            var rm = RoundManager.I;
            if (rm == null) return (false, "RoundManager chưa sẵn sàng");

            int amount = Mathf.Max(1, rawAmount);
            switch (action)
            {
                case "admin_add_win":
                    rm.AdjustWins(amount);
                    return (true, null);

                case "admin_sub_win":
                    rm.AdjustWins(-amount);
                    return (true, null);

                case "admin_reset_round":
                    rm.ResetRound();
                    return (true, null);

                case "admin_reset_wins":
                    rm.ResetWins();
                    return (true, null);

                case "admin_pause":
                    rm.PauseToggle();
                    return (true, null);

                case "admin_clear_queue":
                    rm.ClearQueue();
                    return (true, null);

                case "admin_reset_board":
                    rm.ResetLeaderboard();
                    return (true, null);

                default:
                    return (false, $"Hàm quản trị không hỗ trợ: {action}");
            }
        }
    }
}
