namespace HoverText.Core.Overlay;

public static class CaptureRegion
{
    /// <summary>
    /// Returns a capture rectangle of the requested size centred on the pointer and kept inside
    /// <paramref name="screenBounds"/>. Works for monitors with negative coordinates (left of or
    /// above the primary display) and never extends past the right or bottom edge.
    /// </summary>
    public static PixelRect AroundPointer(PointerPoint point, PixelSize size, PixelRect screenBounds)
    {
        int width = Math.Max(1, Math.Min(size.Width, screenBounds.Width));
        int height = Math.Max(1, Math.Min(size.Height, screenBounds.Height));
        int left = Math.Clamp(point.X - width / 2, screenBounds.Left, Math.Max(screenBounds.Left, screenBounds.Right - width));
        int top = Math.Clamp(point.Y - height / 2, screenBounds.Top, Math.Max(screenBounds.Top, screenBounds.Bottom - height));
        return new PixelRect(left, top, width, height);
    }
}
