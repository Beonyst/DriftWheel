using System.Diagnostics;
using System.Runtime.InteropServices;
namespace DriftWheel;

// 64-bit Linux input_event ABI. Only one explicitly selected physical mouse is read.
internal static class Program
{
    const string Lib = "libevdev.so.2";
    const int Rel = 2, Wheel = 8, HWheel = 6, Hi = 11, HHi = 12;
    [StructLayout(LayoutKind.Sequential)]
    struct Event { internal long Sec, Usec; internal ushort Type, Code; internal int Value; }
    [StructLayout(LayoutKind.Sequential)]
    struct PollFd { internal int Fd; internal short Events, Revents; }
    [DllImport("libc")] static extern int open(string path, int flags);
    [DllImport("libc")] static extern int close(int fd);
    [DllImport("libc")] static extern nint read(int fd, out Event ev, nuint size);
    [DllImport("libc", SetLastError = true)] static extern int poll(ref PollFd poll, nuint n, int ms);
    [DllImport(Lib)] static extern int libevdev_new_from_fd(int fd, out nint dev);
    [DllImport(Lib)] static extern int libevdev_has_event_code(nint dev, int type, int code);
    [DllImport(Lib)] static extern int libevdev_enable_event_code(nint dev, int type, int code, nint data);
    [DllImport(Lib)] static extern int libevdev_grab(nint dev, int mode);
    [DllImport(Lib)] static extern void libevdev_free(nint dev);
    [DllImport(Lib)] static extern int libevdev_uinput_create_from_device(nint dev, int fd, out nint output);
    [DllImport(Lib)] static extern int libevdev_uinput_write_event(nint output, int type, int code, int value);
    [DllImport(Lib)] static extern void libevdev_uinput_destroy(nint output);
    static volatile bool done;

    static void Check(int status)
    {
        if (status < 0) throw new IOException($"libevdev: {status}");
    }
    static int Main(string[] args)
    {
        if (!OperatingSystem.IsLinux() || !Environment.Is64BitProcess || args.Length != 2)
        {
            Console.Error.WriteLine("Linux 64-bit: driftwheel-linux /dev/input/eventN config.json");
            return 2;
        }
        var config = Config.Load(args[1]);
        using var mutex = new Mutex(true, "DriftWheelLinux", out bool first);
        if (!first) return 2;
        int fd = open(args[0], 0x800);
        if (fd < 0) throw new IOException("Cannot open mouse");
        nint dev = 0, output = 0;
        try
        {
            Check(libevdev_new_from_fd(fd, out dev));
            bool Has(int type, int code) => libevdev_has_event_code(dev, type, code) != 0;
            if (!Has(1, 272) || Has(1, 30) || !Has(Rel, Wheel)) throw new IOException("Select a wheel mouse");
            bool hi = Has(Rel, Hi), hhi = Has(Rel, HHi);
            if (!hi) Check(libevdev_enable_event_code(dev, Rel, Hi, 0));
            if (!hhi && Has(Rel, HWheel)) Check(libevdev_enable_event_code(dev, Rel, HHi, 0));
            Check(libevdev_uinput_create_from_device(dev, -2, out output));
            Console.CancelKeyPress += (_, e) => { e.Cancel = true; done = true; };
            Thread.Sleep(500);
            Check(libevdev_grab(dev, 3));
            Loop(fd, output, config.Current, hi, hhi);
        }
        finally
        {
            if (output != 0) libevdev_uinput_destroy(output);
            if (dev != 0) libevdev_free(dev);
            close(fd);
        }
        return 0;
    }

    static void Loop(int fd, nint output, Profile profile, bool hi, bool hhi)
    {
        var x = new ScrollEngine();
        var y = new ScrollEngine();
        int rx = 0, ry = 0;
        var mx = profile.Resolve("", false, true);
        var my = profile.Resolve("", false, false);
        var pollfd = new PollFd { Fd = fd, Events = 1 };
        void Write(int type, int code, int val) => Check(libevdev_uinput_write_event(output, type, code, val));
        void Emit(int n, int high, int low, ref int residual)
        {
            if (n == 0) return;
            Write(Rel, high, n);
            residual += n;
            if (Math.Abs(residual) >= 120) Write(Rel, low, residual / 120);
            residual %= 120;
        }
        long last = Stopwatch.GetTimestamp();
        bool frame = false;
        while (!done)
        {
            bool busy = x.Busy || y.Busy;
            int ready = poll(ref pollfd, 1, busy ? 3 : 250);
            if (ready < 0 && Marshal.GetLastPInvokeError() == 4) continue;
            if (ready < 0 || (pollfd.Revents & ~1) != 0) throw new IOException("Device disconnected");
            if (ready > 0)
            {
                if (read(fd, out var ev, 24) != 24) throw new IOException("Short read");
                frame = ev.Type != 0 || ev.Code != 0;
                bool horizontal = ev.Code is HWheel or HHi;
                var m = horizontal ? mx : my;
                if (ev.Type == Rel && ev.Code is Wheel or Hi or HWheel or HHi && m != null)
                {
                    bool high = ev.Code is Hi or HHi;
                    if (high || !(horizontal ? hhi : hi))
                        (horizontal ? x : y).Push(high ? ev.Value : 120 * ev.Value, m);
                }
                else
                {
                    Write(ev.Type, ev.Code, ev.Value);
                    if (ev.Type == Rel && ev.Code is Wheel or HWheel && !(horizontal ? hhi : hi))
                        Write(Rel, horizontal ? HHi : Hi, 120 * ev.Value);
                }
            }
            long now = Stopwatch.GetTimestamp();
            if (!busy) last = now;
            double dt = Stopwatch.GetElapsedTime(last, now).TotalMilliseconds;
            if (frame || !busy || dt < 2) continue;
            last = now;
            int dx = x.Tick(dt), dy = y.Tick(dt);
            Emit(dx, HHi, HWheel, ref rx);
            Emit(dy, Hi, Wheel, ref ry);
            if (dx != 0 || dy != 0) Write(0, 0, 0);
        }
    }
}
