using System.Runtime.InteropServices;
namespace DriftWheel;

internal static class Native
{
    internal delegate nint Callback(int code, nint message, nint data);
    [StructLayout(LayoutKind.Sequential)]
    internal struct Mouse { internal int X, Y, Data, Flags, Time; internal nuint Extra; }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Input { internal int Type; internal Mouse Mouse; }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Msg { internal nint Window; internal uint Id; internal nuint WParam; internal nint LParam; internal uint Time; internal Point Pt; internal uint Private; }
    [DllImport("user32")] internal static extern nint SetWindowsHookExW(int id, Callback cb, nint module, uint thread);
    [DllImport("kernel32")] internal static extern nint GetModuleHandleW(nint name);
    [DllImport("user32")] internal static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32")] internal static extern nint CallNextHookEx(nint hook, int code, nint msg, nint data);
    [DllImport("user32")] internal static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] internal static extern nint GetForegroundWindow();
    [DllImport("user32")] internal static extern uint GetWindowThreadProcessId(nint hwnd, out int pid);
    [DllImport("user32")] internal static extern nuint GetMessageExtraInfo();
    [DllImport("user32")] internal static extern uint SendInput(uint count, ref Input input, int size);
    [DllImport("user32")] internal static extern bool RegisterHotKey(nint hwnd, int id, uint mods, uint key);
    [DllImport("user32")] internal static extern bool UnregisterHotKey(nint hwnd, int id);
    [DllImport("user32")] internal static extern uint MsgWaitForMultipleObjectsEx(uint n, nint handles, uint ms, uint mask, uint flags);
    [DllImport("user32")] internal static extern bool PeekMessageW(out Msg msg, nint hwnd, uint min, uint max, uint remove);
    [DllImport("user32")] internal static extern nint DispatchMessageW(ref Msg msg);
    [DllImport("winmm")] internal static extern uint timeBeginPeriod(uint period);
    [DllImport("winmm")] internal static extern uint timeEndPeriod(uint period);
}
