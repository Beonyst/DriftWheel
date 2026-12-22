using Microsoft.Win32;
namespace DriftWheel;

internal static class Installation
{
    // Never run an arbitrary command line from the uninstall registry.
    internal static string? Uninstaller() => Find(AppContext.BaseDirectory);
    internal static string? Find(string directory)
    {
        using var entry = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Beonyst.DriftWheel_is1");
        if (entry?.GetValue("InstallLocation") is not string dir ||
            entry.GetValue("UninstallString") is not string command) return null;
        string path = command.Trim().Trim('"');
        string file = Path.GetFileName(path);
        if (!System.Text.RegularExpressions.Regex.IsMatch(file, @"^unins[0-9]{3}\.exe$",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase)) return null;
        var expected = Path.Combine(directory, file);
        return expected.Equals(Path.Combine(dir, file), StringComparison.OrdinalIgnoreCase) &&
            expected.Equals(path, StringComparison.OrdinalIgnoreCase) && File.Exists(expected) &&
            File.Exists(Path.ChangeExtension(expected, ".dat")) ? expected : null;
    }
}
