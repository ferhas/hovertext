using HoverText.Core.Probing;
using HoverText.Core.Settings;

namespace HoverText.Core.Overlay;

public readonly record struct OverlayLayoutFingerprint(
    ProbeSource Source,
    ProbeDisplayKind DisplayKind,
    string DisplayText,
    int FontSize,
    string Foreground,
    string Background,
    PixelRect? AnchorBounds,
    PixelSize? MagnifierSize,
    double MagnifierScale)
{
    public static OverlayLayoutFingerprint From(ProbeResult result, HoverTextSettings settings)
    {
        // Only the magnifier's size affects layout. Its position follows the pointer every frame,
        // and including it here forced a full relayout on every magnifier frame.
        PixelRect? area = result.Magnifier?.CaptureArea;
        return new OverlayLayoutFingerprint(
            result.Source,
            result.DisplayKind,
            result.DisplayText,
            settings.FontSize,
            settings.Foreground,
            settings.Background,
            result.AnchorBounds,
            area is { } rect ? new PixelSize(rect.Width, rect.Height) : null,
            result.Magnifier?.Scale ?? 0);
    }
}
