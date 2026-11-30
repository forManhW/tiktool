using UnityEngine;

namespace BanhCuoi100Tang
{
    public enum SlideAxis
    {
        X = 0,
        Z = 1
    }

    public struct SliceResult
    {
        public bool Missed;
        public bool Perfect;
        public float NewCenter;
        public float NewWidth;
        public bool HasCutPiece;
        public float CutCenter;
        public float CutWidth;
        public float OffsetSigned;
        public float OffsetRatio;
    }

    /// <summary>
    /// Pure 1D overlap and slicing math along X or Z axis.
    /// Forgiving perfect tolerance (~14% -> exact snap to prevCenter, 0 slice)
    /// and a 50% minimum width floor so streamers rarely miss while interacting with chat.
    /// </summary>
    public static class SliceUtil
    {
        public const float DefaultPerfectToleranceRatio = 0.14f;
        public const float DefaultMinWidthRatio = 0.50f;
        public const float DefaultPerfectExpandRatio = 0.15f;

        public static SliceResult ComputeSlice(
            float currentCenter,
            float currentWidth,
            float prevCenter,
            float prevWidth,
            float originalWidth,
            float perfectToleranceRatio = DefaultPerfectToleranceRatio,
            float minWidthRatio = DefaultMinWidthRatio)
        {
            float safeOriginal = Mathf.Max(0.25f, originalWidth);
            float safePrevWidth = Mathf.Clamp(prevWidth, 0.25f, safeOriginal);
            float safeCurWidth = Mathf.Clamp(currentWidth, 0.25f, safeOriginal);
            float minWidth = Mathf.Clamp(safeOriginal * Mathf.Clamp(minWidthRatio, 0.20f, 0.95f), 0.25f, safeOriginal);

            float delta = currentCenter - prevCenter;
            float absDelta = Mathf.Abs(delta);
            float perfectTol = Mathf.Max(0.06f, safePrevWidth * Mathf.Clamp(perfectToleranceRatio, 0.04f, 0.45f));

            var result = new SliceResult
            {
                OffsetSigned = delta,
                OffsetRatio = absDelta / safePrevWidth
            };

            // Forgiving perfect drop: snap center EXACTLY to layer below so tower stays crisp & aligned
            if (absDelta <= perfectTol)
            {
                result.Missed = false;
                result.Perfect = true;
                result.NewCenter = prevCenter;
                result.NewWidth = Mathf.Clamp(safePrevWidth, minWidth, safeOriginal);
                result.HasCutPiece = false;
                return result;
            }

            float curMin = currentCenter - safeCurWidth * 0.5f;
            float curMax = currentCenter + safeCurWidth * 0.5f;
            float prevMin = prevCenter - safePrevWidth * 0.5f;
            float prevMax = prevCenter + safePrevWidth * 0.5f;

            float overlapMin = Mathf.Max(curMin, prevMin);
            float overlapMax = Mathf.Min(curMax, prevMax);
            float rawOverlap = overlapMax - overlapMin;

            if (rawOverlap <= 0.001f)
            {
                result.Missed = true;
                result.Perfect = false;
                result.NewCenter = currentCenter;
                result.NewWidth = 0f;
                result.HasCutPiece = true;
                result.CutCenter = currentCenter;
                result.CutWidth = safeCurWidth;
                return result;
            }

            float clampedWidth = Mathf.Clamp(Mathf.Max(rawOverlap, minWidth), minWidth, safeOriginal);
            float overlapCenter = (overlapMin + overlapMax) * 0.5f;

            // Keep the placed tier cleanly seated within the footprint of the tier below (no zig-zag overhang)
            float maxOffset = Mathf.Max(0f, (safePrevWidth - clampedWidth) * 0.5f);
            float newCenter = Mathf.Clamp(overlapCenter, prevCenter - maxOffset, prevCenter + maxOffset);

            float cutWidth = Mathf.Max(0f, safeCurWidth - rawOverlap);
            float cutCenter = delta >= 0f
                ? curMax - cutWidth * 0.5f
                : curMin + cutWidth * 0.5f;

            result.Missed = false;
            result.Perfect = false;
            result.NewCenter = newCenter;
            result.NewWidth = clampedWidth;
            result.HasCutPiece = cutWidth > 0.04f;
            result.CutCenter = cutCenter;
            result.CutWidth = cutWidth;
            return result;
        }

        public static float ComputeExpandedWidth(
            float currentWidth,
            float originalWidth,
            float expandRatio = DefaultPerfectExpandRatio)
        {
            float safeOriginal = Mathf.Max(0.25f, originalWidth);
            float expanded = currentWidth + safeOriginal * Mathf.Clamp(expandRatio, 0.01f, 0.5f);
            return Mathf.Clamp(expanded, 0.25f, safeOriginal);
        }
    }
}
