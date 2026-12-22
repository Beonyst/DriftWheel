namespace DriftWheel;

// Register on the UI thread so a conflicting shortcut can be rejected before saving.
internal sealed class Hotkey : NativeWindow, IDisposable
{
    readonly Action toggle;
    int id;
    (uint Mods, uint Key) current;

    internal Hotkey(Action toggle)
    {
        this.toggle = toggle;
        CreateHandle(new CreateParams { Parent = -3 });
    }

    internal static (uint Mods, uint Key) Parse(string text)
    {
        var parts = text.Split('+', StringSplitOptions.TrimEntries);
        uint mods = 0;
        foreach (var part in parts[..^1])
        {
            uint bit = part.ToLowerInvariant() switch { "alt" => 1u, "ctrl" => 2u, "shift" => 4u, "win" => 8u, _ => 0u };
            if (bit == 0 || (mods & bit) != 0) return default;
            mods |= bit;
        }
        if (mods == 0 || !Enum.TryParse<Keys>(parts[^1], true, out var key) ||
            (int)key is <= 0 or >= 256 || key is Keys.ControlKey or Keys.Menu or Keys.ShiftKey or Keys.LWin or Keys.RWin)
            return default;
        return (mods | 0x4000, (uint)key);
    }

    internal bool Change(string text, Action commit)
    {
        var next = Parse(text);
        if (next == default) return false;
        if (next == current) { commit(); return true; }
        int candidate = id == 1 ? 2 : 1;
        if (!Native.RegisterHotKey(Handle, candidate, next.Mods, next.Key)) return false;
        try { commit(); }
        catch { Native.UnregisterHotKey(Handle, candidate); throw; }
        if (id != 0) Native.UnregisterHotKey(Handle, id);
        current = next;
        id = candidate;
        return true;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312 && id != 0 && m.WParam == id) toggle();
        else base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (id != 0) Native.UnregisterHotKey(Handle, id);
        DestroyHandle();
    }
}
