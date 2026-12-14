using System.Text.Json;

namespace HoverText.Core.Settings;

public sealed class JsonSettingsStore(string path)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true
    };

    public async Task<HoverTextSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(path))
        {
            return HoverTextSettings.CreateDefault();
        }

        try
        {
            string json = await File.ReadAllTextAsync(path, cancellationToken);
            HoverTextSettings? settings = JsonSerializer.Deserialize<HoverTextSettings>(json, Options);
            return Normalize(
                settings ?? HoverTextSettings.CreateDefault(),
                GetPropertyNames(json));
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            // A corrupt or unreadable settings file must never stop the app from starting.
            BackupUnreadableFile();
            return HoverTextSettings.CreateDefault();
        }
    }

    public async Task SaveAsync(HoverTextSettings settings, CancellationToken cancellationToken = default)
    {
        string? directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        // Write to a temporary file first so an interrupted save cannot leave a truncated settings file.
        string tempPath = path + ".tmp";
        await using (FileStream stream = File.Create(tempPath))
        {
            await JsonSerializer.SerializeAsync(stream, settings, Options, cancellationToken);
        }

        File.Move(tempPath, path, overwrite: true);
    }

    private void BackupUnreadableFile()
    {
        try
        {
            File.Copy(path, path + ".bad", overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static HoverTextSettings Normalize(HoverTextSettings settings, IReadOnlySet<string> propertyNames)
    {
        HoverTextSettings defaults = HoverTextSettings.CreateDefault();
        if (settings.FontSize < HoverTextSettings.MinimumFontSize)
        {
            settings = settings with { FontSize = HoverTextSettings.MinimumFontSize };
        }

        if (settings.PollIntervalMilliseconds < HoverTextSettings.MinimumPollIntervalMilliseconds
            || settings.PollIntervalMilliseconds > HoverTextSettings.MaximumPollIntervalMilliseconds)
        {
            settings = settings with
            {
                PollIntervalMilliseconds = Math.Clamp(
                    settings.PollIntervalMilliseconds <= 0 ? defaults.PollIntervalMilliseconds : settings.PollIntervalMilliseconds,
                    HoverTextSettings.MinimumPollIntervalMilliseconds,
                    HoverTextSettings.MaximumPollIntervalMilliseconds)
            };
        }

        if (!Enum.IsDefined(settings.TriggerKey))
        {
            settings = settings with { TriggerKey = defaults.TriggerKey };
        }

        if (!propertyNames.Contains(nameof(HoverTextSettings.IsMagnifierEnabled)))
        {
            settings = settings with { IsMagnifierEnabled = defaults.IsMagnifierEnabled };
        }

        if (!propertyNames.Contains(nameof(HoverTextSettings.MagnifierBackend))
            || !Enum.IsDefined(settings.MagnifierBackend))
        {
            settings = settings with { MagnifierBackend = defaults.MagnifierBackend };
        }

        return settings;
    }

    private static HashSet<string> GetPropertyNames(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            return [];
        }

        return document.RootElement
            .EnumerateObject()
            .Select(property => property.Name)
            .ToHashSet(StringComparer.Ordinal);
    }
}
