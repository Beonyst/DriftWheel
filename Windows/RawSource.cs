using System.Runtime.InteropServices;
namespace DriftWheel;

// Correlation only. Raw input may arrive after WH_MOUSE_LL.
internal sealed class RawSource : NativeWindow, IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    struct Device { internal ushort Page, Usage; internal uint Flags; internal nint Target; }
    [DllImport("user32")] static extern bool RegisterRawInputDevices(ref Device device, uint count, int size);
    [DllImport("user32")] static extern uint GetRawInputData(nint raw, uint command, nint data, ref uint size, uint header);
    long padUntil;
    internal bool RecentPad => Environment.TickCount64 < padUntil;
    internal RawSource()
    {
        CreateHandle(new CreateParams { Parent = -3 });
        var device = new Device { Page = 13, Usage = 5, Flags = 0x100, Target = Handle };
        if (!RegisterRawInputDevices(ref device, 1, Marshal.SizeOf<Device>()))
            System.Diagnostics.Trace.WriteLine("Raw touchpad unavailable");
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0xFF)
        {
            uint size = 0;
            if (GetRawInputData(m.LParam, 0x10000003, 0, ref size, (uint)(8 + 2 * IntPtr.Size)) == 0 && size > 0)
                padUntil = Environment.TickCount64 + 65;
        }
        base.WndProc(ref m);
    }
    public void Dispose()
    {
        var device = new Device { Page = 13, Usage = 5, Flags = 1 };
        RegisterRawInputDevices(ref device, 1, Marshal.SizeOf<Device>());
        DestroyHandle();
    }
}
