namespace HoverText.Core.Settings;

public enum TriggerKey
{
    Alt,
    Control,
    Shift
}

public enum MagnifierBackendKind
{
    GdiBitmap,
    NativeWindows,
    GpuDesktopDuplication
}

public sealed record HoverTextSettings
{
    public const int MinimumFontSize = 40;

    public const int MinimumPollIntervalMilliseconds = 30;

    public const int MaximumPollIntervalMilliseconds = 2000;

    public TriggerKey TriggerKey { get; init; }

    public int FontSize { get; init; }

    public string Foreground { get; init; } = "";

    public string Background { get; init; } = "";

    public int PollIntervalMilliseconds { get; init; }

    public bool IsOcrEnabled { get; init; }

    public bool IsMagnifierEnabled { get; init; }

    public MagnifierBackendKind MagnifierBackend { get; init; }

    public bool IsHoverTypingEnabled { get; init; }

    public bool StartWithWindows { get; init; }

    public static HoverTextSettings CreateDefault()
    {
        return new HoverTextSettings
        {
            TriggerKey = TriggerKey.Alt,
            FontSize = 56,
            Foreground = "#f8fafc",
            Background = "#111827",
            PollIntervalMilliseconds = 150,
            IsOcrEnabled = true,
            IsMagnifierEnabled = true,
            MagnifierBackend = MagnifierBackendKind.GdiBitmap,
            IsHoverTypingEnabled = false,
            StartWithWindows = false
        };
    }
}
