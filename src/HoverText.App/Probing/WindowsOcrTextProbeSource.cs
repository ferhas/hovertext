using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using HoverText.Core.Overlay;
using HoverText.Core.Probing;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace HoverText.App.Probing;

public sealed class WindowsOcrTextProbeSource : ITextProbeSource
{
    private const int CaptureWidth = 560;
    private const int CaptureHeight = 220;
    private const int CaptureScale = 2;
    private readonly Lazy<OcrEngine?> engine = new(CreateEngine);

    public async Task<TextProbeResult> TryReadAsync(PointerPoint point, CancellationToken cancellationToken = default)
    {
        OcrEngine? ocrEngine = engine.Value;
        if (ocrEngine is null)
        {
            return TextProbeResult.None(ProbeSource.Ocr);
        }

        try
        {
            // Screen capture and upscaling are CPU work; keep them off the UI thread.
            CapturedImage capture = await Task.Run(() => CaptureAroundPoint(point), cancellationToken);
            using SoftwareBitmap bitmap = SoftwareBitmap.CreateCopyFromBuffer(
                ToBuffer(capture.Pixels),
                BitmapPixelFormat.Bgra8,
                capture.Width,
                capture.Height,
                BitmapAlphaMode.Premultiplied);
            OcrResult result = await ocrEngine.RecognizeAsync(bitmap).AsTask(cancellationToken);
            string text = SelectText(result, capture.CursorX, capture.CursorY);
            return string.IsNullOrWhiteSpace(text)
                ? TextProbeResult.None(ProbeSource.Ocr)
                : TextProbeResult.Found(text, ProbeSource.Ocr);
        }
        catch
        {
            return TextProbeResult.None(ProbeSource.Ocr);
        }
    }

    private readonly record struct CapturedImage(byte[] Pixels, int Width, int Height, double CursorX, double CursorY);

    private static IBuffer ToBuffer(byte[] pixels)
    {
        var writer = new DataWriter();
        writer.WriteBytes(pixels);
        return writer.DetachBuffer();
    }

    private static OcrEngine? CreateEngine()
    {
        OcrEngine? userProfileEngine = OcrEngine.TryCreateFromUserProfileLanguages();
        if (userProfileEngine is not null)
        {
            return userProfileEngine;
        }

        Language? chinese = OcrEngine.AvailableRecognizerLanguages
            .FirstOrDefault(language => language.LanguageTag.StartsWith("zh", StringComparison.OrdinalIgnoreCase));
        if (chinese is not null)
        {
            return OcrEngine.TryCreateFromLanguage(chinese);
        }

        Language? fallback = OcrEngine.AvailableRecognizerLanguages.FirstOrDefault();
        return fallback is null ? null : OcrEngine.TryCreateFromLanguage(fallback);
    }

    private static CapturedImage CaptureAroundPoint(PointerPoint point)
    {
        PixelRect area = CaptureRegion.AroundPointer(
            point,
            new PixelSize(CaptureWidth, CaptureHeight),
            MagnifierCaptureArea.ScreenBoundsAt(point));

        using var capture = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(capture))
        {
            graphics.CopyFromScreen(area.Left, area.Top, 0, 0, new Size(area.Width, area.Height), CopyPixelOperation.SourceCopy);
        }

        int scaledWidth = area.Width * CaptureScale;
        int scaledHeight = area.Height * CaptureScale;
        using var scaled = new Bitmap(scaledWidth, scaledHeight, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(scaled))
        {
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.DrawImage(capture, new Rectangle(0, 0, scaledWidth, scaledHeight));
        }

        // Copy raw BGRA pixels directly instead of encoding to PNG and decoding again.
        BitmapData data = scaled.LockBits(
            new Rectangle(0, 0, scaledWidth, scaledHeight),
            ImageLockMode.ReadOnly,
            PixelFormat.Format32bppArgb);
        try
        {
            int stride = scaledWidth * 4;
            byte[] pixels = new byte[stride * scaledHeight];
            for (int row = 0; row < scaledHeight; row++)
            {
                Marshal.Copy(IntPtr.Add(data.Scan0, row * data.Stride), pixels, row * stride, stride);
            }

            return new CapturedImage(
                pixels,
                scaledWidth,
                scaledHeight,
                (point.X - area.Left) * CaptureScale,
                (point.Y - area.Top) * CaptureScale);
        }
        finally
        {
            scaled.UnlockBits(data);
        }
    }

    private static string SelectText(OcrResult result, double cursorX, double cursorY)
    {
        var lines = new List<OcrLineBox>();
        foreach (OcrLine line in result.Lines)
        {
            if (line.Words.Count == 0)
            {
                continue;
            }

            double left = line.Words.Min(word => word.BoundingRect.Left);
            double top = line.Words.Min(word => word.BoundingRect.Top);
            double right = line.Words.Max(word => word.BoundingRect.Right);
            double bottom = line.Words.Max(word => word.BoundingRect.Bottom);
            lines.Add(new OcrLineBox(line.Text, left, top, right, bottom));
        }

        return OcrLineSelector.Select(lines, cursorX, cursorY, maxVerticalDistance: 24 * CaptureScale);
    }
}
