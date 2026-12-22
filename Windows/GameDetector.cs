using System.Diagnostics;
using System.Runtime.InteropServices;
namespace DriftWheel;

internal sealed class GameDetector
{
    [StructLayout(LayoutKind.Sequential)]
    struct Rect { internal int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)]
    struct Info { internal int Size; internal Rect Monitor, Work; internal int Flags; }
    [DllImport("user32")] static extern bool GetWindowRect(nint hwnd, out Rect rect);
    [DllImport("user32")] static extern int GetWindowLongW(nint hwnd, int index);
    [DllImport("user32")] static extern nint MonitorFromWindow(nint hwnd, uint flags);
    [DllImport("user32")] static extern bool GetMonitorInfoW(nint monitor, ref Info info);
    nint window;
    int process;
    Task<bool>? modules;
    Config? last;
    internal string Exe { get; private set; } = "";
    internal volatile string Selected = "";
    internal bool RawPad;

    internal void Update(nint hwnd, Config config)
    {
        Native.GetWindowThreadProcessId(hwnd, out int pid);
        if (window == hwnd && pid == process && last == config) return;
        window = hwnd;
        process = pid;
        last = config;
        Exe = "";
        Selected = config.Active;
        modules = null;
        if (pid <= 0) return;
        try
        {
            using var p = Process.GetProcessById(pid);
            Exe = p.ProcessName + ".exe";
            Selected = config.ProfileFor(Exe);
            if (GameOverride(config)) return;
            if (config.DetectGames) modules = Task.Run(() => GameModules(pid));
        }
        catch (Exception ex) { Trace.WriteLine(ex.Message); }
    }

    static bool GameModules(int pid)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            foreach (ProcessModule module in p.Modules)
                if (module.ModuleName.ToLowerInvariant() is "unityplayer.dll" or "gameoverlayrenderer64.dll"
                   or "gameoverlayrenderer.dll" or "vulkan-1.dll") return true;
        }
        catch (Exception ex) { Trace.WriteLine(ex.Message); }
        return false;
    }

    bool GameOverride(Config config) => Selected != config.Active && config.Profiles[Selected].AllowInGames;

    internal bool Allows(nint hwnd, Config config)
    {
        if (hwnd == 0 || hwnd != window || Exe == "" || config.GamesBlacklist.Contains(Exe, StringComparer.OrdinalIgnoreCase))
            return false;
        if (GameOverride(config)) return true;
        if (config.DetectGames && (Exe.Contains("game", StringComparison.OrdinalIgnoreCase) ||
            modules is { IsCompleted: false } or { IsCompletedSuccessfully: true, Result: true })) return false;
        if (!config.SkipFullscreen || GetWindowLongW(hwnd, -16) >= 0) return true;
        var info = new Info { Size = Marshal.SizeOf<Info>() };
        if (!GetMonitorInfoW(MonitorFromWindow(hwnd, 2), ref info) || !GetWindowRect(hwnd, out var r)) return false;
        var b = info.Monitor;
        return r.L > b.L || r.T > b.T || r.R < b.R || r.B < b.B;
    }
}
