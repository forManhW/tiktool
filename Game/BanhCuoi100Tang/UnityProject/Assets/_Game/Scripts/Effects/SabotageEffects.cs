using UnityEngine;

namespace BanhCuoi100Tang
{
    // =========================================================================
    // PHE PHÁ (Phase 5 tinh gọn):
    //  1. pha_tru_tang  : Đập vỡ tầng bánh (-amount tầng, dư trừ thẳng vào HP Đế)
    //  2. pha_quat_tran : Quạt trần số 5 (hạ quạt 5 cánh + lắc tháp 5s + thổi bay 2×amount tầng)
    // =========================================================================

    public sealed class PhaTruTangEffect : EffectBase
    {
        public override string Id => "pha_tru_tang";
        public override string DisplayName => "Đập vỡ tầng bánh";
        public override int Tier => 5;
        public override EffectSide Side => EffectSide.Sabotage;

        public override void Play(EffectContext ctx)
        {
            int amt = SafeAmount(ctx, 1, 50);
            ctx.Stack?.PauseForSabotage(0.95f);

            string user = ctx.DisplayUserName(Side);
            float ovDmg = 0f;
            int floorDelta = ctx.Round != null
                ? ctx.Round.ApplyFloorDelta(-amt, user, ctx.TrackableUserId, Side, out ovDmg)
                : 0;

            ctx.Visuals?.SpawnSmashImpact(ctx.TopWorldPos, amt);
            ctx.Wobble?.AddImpulse(Random.Range(-10f, 10f), Random.Range(-5f, 5f));
            ctx.Camera?.Shake(Mathf.Clamp(0.30f + amt * 0.025f, 0.30f, 0.85f), 0.42f);
            ctx.Audio?.PlaySfx("sfx_tower_fall");

            if (ctx.Round == null || ctx.Round.BaseHp > 0f)
            {
                ctx.EmitPopup("toang", "TOANG!", ctx.TopWorldPos + Vector3.up * 1.05f);
            }

            ctx.SpeakIfBig(this, amt);
            ctx.EmitNotice(this, amt, floorDelta, -ovDmg);
        }
    }

    public sealed class PhaQuatTranEffect : EffectBase
    {
        public override string Id => "pha_quat_tran";
        public override string DisplayName => "Quạt trần số 5";
        public override int Tier => 6;
        public override EffectSide Side => EffectSide.Sabotage;

        public override void Play(EffectContext ctx)
        {
            int amt = SafeAmount(ctx, 1, 3);
            ctx.Stack?.PauseForSabotage(1.2f);

            float duration = Mathf.Min(10f, 5f + (amt - 1) * 2.0f);
            ctx.Wobble?.SetFanWind(11.5f + amt * 1.5f, duration);
            ctx.Queue?.NotifyFanVisual(duration);

            string user = ctx.DisplayUserName(Side);
            float ovDmg = 0f;
            int floorDelta = ctx.Round != null
                ? ctx.Round.ApplyFloorDelta(-2 * amt, user, ctx.TrackableUserId, Side, out ovDmg)
                : 0;

            ctx.Visuals?.SpawnSmashImpact(ctx.TopWorldPos, 2 * amt);
            ctx.Camera?.Shake(0.42f, 0.45f);
            ctx.Audio?.PlaySfx("sfx_sabotage_alert");

            if (ctx.Round == null || ctx.Round.BaseHp > 0f)
            {
                ctx.EmitPopup("toang", "TOANG!", ctx.TopWorldPos + Vector3.up * 1.05f);
            }

            ctx.SpeakIfBig(this, amt);
            ctx.EmitNotice(this, amt, floorDelta, -ovDmg);
        }
    }
}
