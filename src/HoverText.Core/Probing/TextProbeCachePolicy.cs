using HoverText.Core.Overlay;

namespace HoverText.Core.Probing;

/// <summary>
/// Decides when the last hover-text probe can be reused. While the pointer rests on the same spot,
/// re-running UI Automation and OCR every poll interval only burns CPU; the result is refreshed
/// periodically so text that changes under a still pointer is still picked up.
/// </summary>
public static class TextProbeCachePolicy
{
    public const int StationaryTolerancePixels = 2;

    public static readonly TimeSpan MaxAge = TimeSpan.FromMilliseconds(1000);

    public static bool CanReuse(PointerPoint cachedPoint, PointerPoint currentPoint, TimeSpan age)
    {
        return age >= TimeSpan.Zero
            && age < MaxAge
            && Math.Abs(cachedPoint.X - currentPoint.X) <= StationaryTolerancePixels
            && Math.Abs(cachedPoint.Y - currentPoint.Y) <= StationaryTolerancePixels;
    }
}
