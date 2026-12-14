using HoverText.Core.Overlay;
using HoverText.Core.Probing;
using HoverText.Core.Settings;

namespace HoverText.Tests;

[TestClass]
public sealed class RobustnessTests
{
    [TestMethod]
    public async Task JsonSettingsStore_returns_defaults_for_corrupt_file_and_keeps_a_backup()
    {
        string path = Path.Combine(Path.GetTempPath(), $"hovertext-{Guid.NewGuid():N}.json");
        var store = new JsonSettingsStore(path);

        try
        {
            await File.WriteAllTextAsync(path, "{ \"FontSize\": 56, ");
            HoverTextSettings loaded = await store.LoadAsync();

            Assert.AreEqual(HoverTextSettings.CreateDefault(), loaded);
            Assert.IsTrue(File.Exists(path + ".bad"));
        }
        finally
        {
            DeleteIfExists(path);
            DeleteIfExists(path + ".bad");
        }
    }

    [TestMethod]
    public async Task JsonSettingsStore_repairs_zero_poll_interval()
    {
        string path = Path.Combine(Path.GetTempPath(), $"hovertext-{Guid.NewGuid():N}.json");
        var store = new JsonSettingsStore(path);

        try
        {
            await File.WriteAllTextAsync(path, """{ "FontSize": 56, "PollIntervalMilliseconds": 0 }""");
            HoverTextSettings loaded = await store.LoadAsync();

            Assert.AreEqual(HoverTextSettings.CreateDefault().PollIntervalMilliseconds, loaded.PollIntervalMilliseconds);
        }
        finally
        {
            DeleteIfExists(path);
        }
    }

    [TestMethod]
    public async Task JsonSettingsStore_clamps_out_of_range_poll_interval()
    {
        string path = Path.Combine(Path.GetTempPath(), $"hovertext-{Guid.NewGuid():N}.json");
        var store = new JsonSettingsStore(path);

        try
        {
            await File.WriteAllTextAsync(path, """{ "FontSize": 56, "PollIntervalMilliseconds": 99999 }""");
            HoverTextSettings loaded = await store.LoadAsync();

            Assert.AreEqual(HoverTextSettings.MaximumPollIntervalMilliseconds, loaded.PollIntervalMilliseconds);
        }
        finally
        {
            DeleteIfExists(path);
        }
    }

    [TestMethod]
    public async Task JsonSettingsStore_save_leaves_no_temp_file_and_round_trips()
    {
        string path = Path.Combine(Path.GetTempPath(), $"hovertext-{Guid.NewGuid():N}.json");
        var store = new JsonSettingsStore(path);
        HoverTextSettings settings = HoverTextSettings.CreateDefault() with { FontSize = 72 };

        try
        {
            await store.SaveAsync(settings);
            await store.SaveAsync(settings with { FontSize = 80 });

            Assert.IsFalse(File.Exists(path + ".tmp"));
            Assert.AreEqual(80, (await store.LoadAsync()).FontSize);
        }
        finally
        {
            DeleteIfExists(path);
        }
    }

    [TestMethod]
    public void CaptureRegion_follows_pointer_on_monitor_with_negative_coordinates()
    {
        var leftMonitor = new PixelRect(-1920, 0, 1920, 1080);

        PixelRect area = CaptureRegion.AroundPointer(new PointerPoint(-1000, 500), new PixelSize(240, 140), leftMonitor);

        Assert.AreEqual(new PixelRect(-1120, 430, 240, 140), area);
    }

    [TestMethod]
    public void CaptureRegion_stays_inside_right_and_bottom_edges()
    {
        var monitor = new PixelRect(0, 0, 1920, 1080);

        PixelRect area = CaptureRegion.AroundPointer(new PointerPoint(1915, 1075), new PixelSize(240, 140), monitor);

        Assert.AreEqual(new PixelRect(1680, 940, 240, 140), area);
    }

    [TestMethod]
    public void CaptureRegion_stays_inside_left_edge_of_negative_monitor()
    {
        var leftMonitor = new PixelRect(-1920, -200, 1920, 1080);

        PixelRect area = CaptureRegion.AroundPointer(new PointerPoint(-1915, -195), new PixelSize(240, 140), leftMonitor);

        Assert.AreEqual(new PixelRect(-1920, -200, 240, 140), area);
    }

    [TestMethod]
    public void OcrLineSelector_picks_line_under_cursor()
    {
        OcrLineBox[] lines =
        [
            new("File Edit View", 0, 0, 300, 30),
            new("The line the user is pointing at", 0, 60, 500, 90),
            new("Status bar", 0, 120, 200, 150)
        ];

        string text = OcrLineSelector.Select(lines, cursorX: 120, cursorY: 75, maxVerticalDistance: 48);

        Assert.AreEqual("The line the user is pointing at", text);
    }

    [TestMethod]
    public void OcrLineSelector_picks_nearest_line_when_cursor_is_between_lines()
    {
        OcrLineBox[] lines =
        [
            new("Upper", 0, 0, 300, 30),
            new("Lower", 0, 60, 300, 90)
        ];

        string text = OcrLineSelector.Select(lines, cursorX: 100, cursorY: 52, maxVerticalDistance: 48);

        Assert.AreEqual("Lower", text);
    }

    [TestMethod]
    public void OcrLineSelector_falls_back_to_all_lines_when_nothing_is_near()
    {
        OcrLineBox[] lines =
        [
            new("First", 0, 0, 300, 30),
            new("Second", 0, 40, 300, 70)
        ];

        string text = OcrLineSelector.Select(lines, cursorX: 100, cursorY: 400, maxVerticalDistance: 48);

        Assert.AreEqual("First Second", text);
    }

    [TestMethod]
    public void OcrLineSelector_returns_empty_for_no_text()
    {
        Assert.AreEqual(string.Empty, OcrLineSelector.Select([], 0, 0, 48));
    }

    [TestMethod]
    public void TextProbeCachePolicy_reuses_result_while_pointer_rests()
    {
        Assert.IsTrue(TextProbeCachePolicy.CanReuse(new PointerPoint(100, 100), new PointerPoint(101, 99), TimeSpan.FromMilliseconds(300)));
    }

    [TestMethod]
    public void TextProbeCachePolicy_reprobes_after_pointer_moves()
    {
        Assert.IsFalse(TextProbeCachePolicy.CanReuse(new PointerPoint(100, 100), new PointerPoint(110, 100), TimeSpan.FromMilliseconds(50)));
    }

    [TestMethod]
    public void TextProbeCachePolicy_refreshes_stale_result()
    {
        Assert.IsFalse(TextProbeCachePolicy.CanReuse(new PointerPoint(100, 100), new PointerPoint(100, 100), TimeSpan.FromSeconds(2)));
    }

    [TestMethod]
    public void OverlayLayoutFingerprint_ignores_magnifier_position_for_same_size()
    {
        HoverTextSettings settings = HoverTextSettings.CreateDefault();
        ProbeResult first = ProbeResult.FromMagnifier(MagnifierResult.Captured(new PixelRect(10, 10, 240, 140), 3.0));
        ProbeResult moved = ProbeResult.FromMagnifier(MagnifierResult.Captured(new PixelRect(400, 300, 240, 140), 3.0));

        Assert.AreEqual(OverlayLayoutFingerprint.From(first, settings), OverlayLayoutFingerprint.From(moved, settings));
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
