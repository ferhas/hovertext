using HoverText.Core.Overlay;
using Forms = System.Windows.Forms;

namespace HoverText.App.Probing;

public static class MagnifierCaptureArea
{
    public const int Width = 240;
    public const int Height = 140;

    public static PixelRect FromPointer(PointerPoint point)
    {
        return CaptureRegion.AroundPointer(point, new PixelSize(Width, Height), ScreenBoundsAt(point));
    }

    public static PixelRect ScreenBoundsAt(PointerPoint point)
    {
        System.Drawing.Rectangle bounds = Forms.Screen.FromPoint(new System.Drawing.Point(point.X, point.Y)).Bounds;
        return new PixelRect(bounds.Left, bounds.Top, bounds.Width, bounds.Height);
    }
}
