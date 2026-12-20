using System.Diagnostics;
using System.Runtime.InteropServices;
using static DriftWheel.Native;
namespace DriftWheel;

internal sealed class InputHook : IDisposable
{
    readonly WheelOutput x = new(), y = new();
    readonly Callback callback;
    readonly Thread worker;
    readonly ScrollDispatcher sender;
    readonly Action<string> report;
    readonly GameDetector detector = new();
    volatile Config config;
    volatile bool paused, stop;
    volatile int modifiers;
    bool pad;
    volatile nint target;
    nint hook;
    long blockedUntil;
    Config applied;
    internal bool Paused => paused;
    internal void Toggle() => paused = !paused;
    internal void Apply(Config value) => config = value;

    internal InputHook(Config initial, Action<string> report)
    {
        config = applied = initial;
        this.report = report;
        callback = Filter;
        sender = new ScrollDispatcher(Send);
        worker = new Thread(Run) { IsBackground = true, Name = "Wheel pump" };
        worker.Start();
    }

    static int Mods() => (GetAsyncKeyState(17) < 0 ? 1 : 0) | (GetAsyncKeyState(16) < 0 ? 2 : 0) |
                         (GetAsyncKeyState(18) < 0 ? 4 : 0);
    static bool IsPad(nuint info) => (info & 0xFFFFFF00u) == 0xFF515700u;
    void Cancel() { sender.Clear(); x.Reset(); y.Reset(); target = 0; }

    void Send(int dx, int dy, long token)
    {
        bool Valid() => !paused && !stop && target != 0 && target == GetForegroundWindow()
            && modifiers == Mods() && sender.Current(token);
        if (!Valid()) return;
        if (!Injector.Send(dx, true) || (dy != 0 && Valid() && !Injector.Send(dy, false)))
        {
            Interlocked.Exchange(ref blockedUntil, Environment.TickCount64 + 2000);
            sender.Clear();
            Trace.WriteLine("SendInput blocked");
        }
    }

    nint Filter(int code, nint msg, nint ptr)
    {
        try
        {
            if (code >= 0 && (msg == 0x20A || msg == 0x20E))
            {
                var e = Marshal.PtrToStructure<Mouse>(ptr);
                if (WheelPolicy.Physical(e.Extra, e.Flags) && Handle(e, msg == 0x20E))
                    return 1;
            }
        }
        catch (Exception ex) { Cancel(); Trace.WriteLine(ex); }
        return CallNextHookEx(0, code, msg, ptr);
    }

    bool Handle(Mouse e, bool horizontal)
    {
        var window = GetForegroundWindow();
        int mods = Mods();
        bool touch = IsPad(e.Extra) || IsPad(GetMessageExtraInfo()) || detector.RawPad;
        if (target != window || modifiers != mods || pad != touch) Cancel();
        if (paused || config != applied || window == 0 || Environment.TickCount64 < Interlocked.Read(ref blockedUntil) ||
           !detector.Allows(window, applied) || (mods & 5) != 0)
        {
            Cancel();
            return false;
        }
        int delta = e.Data >> 16;
        var profile = applied.Current;
        (delta, horizontal) = WheelPolicy.Route(delta, horizontal, (mods & 2) != 0, profile);
        var motion = profile.Resolve(detector.Exe, touch, horizontal);
        if (motion == null || delta == 0) { Cancel(); return false; }
        modifiers = mods;
        target = window;
        pad = touch;
        (horizontal ? x : y).Push(delta, motion, touch);
        return true;
    }

    bool Register()
    {
        var keys = applied.Hotkey.Split('+', StringSplitOptions.TrimEntries);
        uint mods = 0x4000;
        foreach (var k in keys[..^1])
        {
            uint bit = k.ToLowerInvariant() switch { "alt" => 1u, "ctrl" => 2u, "shift" => 4u, "win" => 8u, _ => 0u };
            if (bit == 0) return false;
            mods |= bit;
        }
        return mods != 0x4000 && Enum.TryParse<Keys>(keys[^1], true, out var key)
            && (int)key is > 0 and < 256 && RegisterHotKey(0, 1, mods, (uint)key);
    }

    void Run()
    {
        bool precise = false;
        try
        {
            hook = SetWindowsHookExW(14, callback, GetModuleHandleW(0), 0);
            if (hook == 0) { report("Не удалось установить WH_MOUSE_LL"); return; }
            if (!Register()) report("Хоткей недоступен. Используйте меню трея.");
            using var raw = new RawSource();
            long last = Stopwatch.GetTimestamp();
            while (!stop)
            {
                if (applied != config)
                {
                    Cancel();
                    UnregisterHotKey(0, 1);
                    applied = config;
                    if (!Register()) report("Не удалось зарегистрировать хоткей");
                }
                detector.Update(GetForegroundWindow(), applied);
                bool busy = x.Busy || y.Busy;
                if (busy != precise)
                {
                    if (busy) timeBeginPeriod(1); else timeEndPeriod(1);
                    precise = busy;
                }
                if (!busy) last = Stopwatch.GetTimestamp();
                MsgWaitForMultipleObjectsEx(0, 0, busy ? 3u : 100u, 0x04FF, 4);
                while (PeekMessageW(out var msg, 0, 0, 0, 1))
                {
                    if (msg.Id == 0x312) { Toggle(); Cancel(); report(paused ? "Пауза" : "Включено"); }
                    else DispatchMessageW(ref msg);
                }
                detector.RawPad = raw.RecentPad;
                long now = Stopwatch.GetTimestamp();
                double dt = Stopwatch.GetElapsedTime(last, now).TotalMilliseconds;
                if (!busy) { last = now; continue; }
                if (dt < 2) continue;
                last = now;
                if (paused || config != applied || target != GetForegroundWindow() || modifiers != Mods() ||
                   !detector.Allows(target, applied) || Environment.TickCount64 < Interlocked.Read(ref blockedUntil))
                {
                    Cancel();
                    continue;
                }
                // A late wakeup must not discard an already swallowed notch.
                double step = Math.Min(dt, 16);
                sender.Post(x.Tick(step), y.Tick(step));
            }
        }
        catch (Exception ex) { Trace.WriteLine(ex); report(ex.Message); }
        finally
        {
            if (precise) timeEndPeriod(1);
            if (hook != 0) UnhookWindowsHookEx(hook);
            UnregisterHotKey(0, 1);
        }
    }

    public void Dispose() { stop = true; worker.Join(1500); sender.Dispose(); }
}
