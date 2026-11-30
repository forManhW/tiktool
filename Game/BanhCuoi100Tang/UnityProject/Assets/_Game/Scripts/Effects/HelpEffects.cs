using UnityEngine;

namespace BanhCuoi100Tang
{
    // =========================================================================
    // PHE GIÚP (Phase 5 tinh gọn): Xây thêm tầng bánh (giup_cong_tang)
    // =========================================================================

    public sealed class GiupCongTangEffect : EffectBase
    {
        public override string Id => "giup_cong_tang";
        public override string DisplayName => "Xây thêm tầng bánh";
        public override int Tier => 3;
        public override EffectSide Side => EffectSide.Help;

        public override void Play(EffectContext ctx)
        {
            int amt = SafeAmount(ctx, 1, 50);
            string user = ctx.DisplayUserName(Side);

            int floorDelta = ctx.Round != null
                ? ctx.Round.ApplyFloorDelta(amt, user, ctx.TrackableUserId, Side, out _)
                : 0;

            ctx.Visuals?.SpawnPushUpCelebration(ctx.TopWorldPos, amt);

            if (amt >= 5)
            {
                ctx.EmitPopup("cuu_kip", "CỨU KỊP!", ctx.TopWorldPos + Vector3.up * 1.05f);
                ctx.Audio?.PlaySfx("sfx_powerup_help");
            }
            else
            {
                ctx.EmitPopup("ting", "TING!", ctx.TopWorldPos + Vector3.up * 0.95f);
                ctx.Audio?.PlaySfx("sfx_perfect_ting", 0.9f);
            }

            ctx.EmitNotice(this, amt, floorDelta, 0f);
        }
    }
}
