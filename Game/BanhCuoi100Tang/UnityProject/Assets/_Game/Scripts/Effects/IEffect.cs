using System;
using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Thông tin lệnh hiệu ứng đi từ TikTool / phím test vào EffectRegistry & EffectQueue.
    /// </summary>
    [Serializable]
    public struct EffectRequest
    {
        public string CommandId;
        public string ActionId;
        public int Amount;
        public int MinTier;
        public int MaxTier;
        public string UserId;
        public string UserName;
        public string AvatarUrl;
        public string EventType;

        /// <summary>
        /// Trả tên hiển thị hợp lệ: nếu là Test Lab không có người gửi thì dùng tên mặc định
        /// ("Bà Tám" cho Phá, "Dân Làng" cho Giúp) mà KHÔNG ghi vào bảng xếp hạng (UserId rỗng).
        /// </summary>
        public string ResolveDisplayUserName(EffectSide side)
        {
            if (!string.IsNullOrWhiteSpace(UserName)) return UserName.Trim();
            return side == EffectSide.Help ? "Dân Làng" : "Bà Tám";
        }

        public bool HasTrackableUser => !string.IsNullOrWhiteSpace(UserId);
    }

    /// <summary>
    /// Ngữ cảnh truyền vào IEffect.Play(ctx), cung cấp truy cập lõi game, tháp bánh, camera, âm thanh, TTS và hình ảnh 3D.
    /// </summary>
    public sealed class EffectContext
    {
        public EffectQueue Queue;
        public RoundManager Round;
        public TowerModel Tower;
        public TowerWobble Wobble;
        public StackController Stack;
        public CameraFollow Camera;
        public AudioManager Audio;
        public TtsClient Tts;
        public EffectVisuals Visuals;
        public EffectRequest Request;

        public string DisplayUserName(EffectSide side) => Request.ResolveDisplayUserName(side);
        public string TrackableUserId => Request.HasTrackableUser ? Request.UserId : null;

        public Vector3 TopWorldPos => Tower != null ? Tower.TopWorldPos : new Vector3(0f, 1.5f, 0f);
        public Vector3 BaseWorldPos => Tower != null ? Tower.PedestalRoot.position : Vector3.zero;

        public void EmitNotice(IEffect effect, int amount, int floorDelta, float baseHpDelta, string overrideDisplayName = null)
        {
            string user = DisplayUserName(effect.Side);
            GameEvents.RaiseEffectStarted(new EffectNotice
            {
                Side = effect.Side,
                EffectId = effect.Id,
                DisplayName = string.IsNullOrEmpty(overrideDisplayName) ? effect.DisplayName : overrideDisplayName,
                Tier = effect.Tier,
                Amount = Mathf.Max(1, amount),
                FloorDelta = floorDelta,
                BaseHpDelta = baseHpDelta,
                UserName = user,
                AvatarUrl = Request.AvatarUrl
            });
        }

        public void EmitPopup(string popupId, string fallbackText, Vector3 worldPos)
        {
            GameEvents.RaisePopupRequested(popupId, fallbackText, worldPos);
        }

        public void SpeakIfBig(IEffect effect, int amount = 1)
        {
            if (effect.Tier < 5) return;
            Tts?.SpeakEffect(effect.Id, effect.Tier, DisplayUserName(effect.Side), amount);
        }
    }

    /// <summary>
    /// Giao diện chuẩn cho mọi hiệu ứng Phá / Giúp trong Bánh Cưới 100 Tầng.
    /// </summary>
    public interface IEffect
    {
        string Id { get; }
        string DisplayName { get; }
        int Tier { get; }
        EffectSide Side { get; }
        void Play(EffectContext ctx);
    }

    /// <summary>
    /// Lớp nền gọn cho hiệu ứng Phá & Giúp.
    /// </summary>
    public abstract class EffectBase : IEffect
    {
        public abstract string Id { get; }
        public abstract string DisplayName { get; }
        public abstract int Tier { get; }
        public abstract EffectSide Side { get; }

        public abstract void Play(EffectContext ctx);

        protected static int SafeAmount(EffectContext ctx, int min, int max)
        {
            int raw = ctx != null ? ctx.Request.Amount : 1;
            return Mathf.Clamp(raw <= 0 ? 1 : raw, min, max);
        }
    }
}
