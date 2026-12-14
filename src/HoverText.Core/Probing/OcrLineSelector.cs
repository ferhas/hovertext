namespace HoverText.Core.Probing;

/// <summary>One recognised OCR line with its bounding box in capture-image coordinates.</summary>
public readonly record struct OcrLineBox(string Text, double Left, double Top, double Right, double Bottom);

public static class OcrLineSelector
{
    /// <summary>
    /// Picks the text the user is pointing at: the line under the cursor, otherwise the nearest line
    /// within <paramref name="maxVerticalDistance"/>. When nothing is close, all lines are returned
    /// (the previous behaviour) so text is never silently dropped.
    /// </summary>
    public static string Select(
        IReadOnlyList<OcrLineBox> lines,
        double cursorX,
        double cursorY,
        double maxVerticalDistance)
    {
        List<OcrLineBox> nonEmpty = lines
            .Where(line => !string.IsNullOrWhiteSpace(line.Text))
            .ToList();
        if (nonEmpty.Count == 0)
        {
            return string.Empty;
        }

        OcrLineBox? best = null;
        double bestScore = double.MaxValue;
        foreach (OcrLineBox line in nonEmpty)
        {
            double vertical = Distance(cursorY, line.Top, line.Bottom);
            if (vertical > maxVerticalDistance)
            {
                continue;
            }

            double horizontal = Distance(cursorX, line.Left, line.Right);
            // Vertical distance dominates: the cursor's row matters more than how far along it is.
            double score = vertical * 4 + horizontal;
            if (score < bestScore)
            {
                bestScore = score;
                best = line;
            }
        }

        return best is { } selected
            ? selected.Text.Trim()
            : string.Join(' ', nonEmpty.Select(line => line.Text.Trim()));
    }

    private static double Distance(double value, double min, double max)
    {
        if (value < min)
        {
            return min - value;
        }

        return value > max ? value - max : 0;
    }
}
