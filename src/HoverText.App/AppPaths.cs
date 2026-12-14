using System.IO;

namespace HoverText.App;

public static class AppPaths
{
    public static string DataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "HoverText");

    public static string SettingsFilePath => Path.Combine(DataDirectory, "settings.json");

    public static string ErrorLogFilePath => Path.Combine(DataDirectory, "error.log");
}
