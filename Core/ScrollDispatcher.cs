namespace DriftWheel;

/// <summary>Single writer for synchronous OS input. The hook never waits on the OS call.</summary>
public sealed class ScrollDispatcher : IDisposable
{
    readonly object gate = new();
    readonly Thread worker;
    readonly Action<int,int,long> write;
    int x, y;
    long generation;
    bool stopped;

    /// <summary>Start a dedicated sender. The callback runs outside the queue lock.</summary>
    public ScrollDispatcher(Action<int,int,long> write)
    {
        this.write = write;
        worker = new Thread(Run) { IsBackground = true, Name = "Wheel sender" };
        worker.Start();
    }

    /// <summary>Combine delayed packets without accumulating a growing queue.</summary>
    public void Post(int dx, int dy)
    {
        if (dx == 0 && dy == 0) return;
        lock (gate)
        {
            x += dx;
            y += dy;
            Monitor.Pulse(gate);
        }
    }

    /// <summary>Check that an in-flight packet still belongs to the active gesture.</summary>
    public bool Current(long token) => Interlocked.Read(ref generation) == token;

    /// <summary>Discard unsent packets on pause or target change.</summary>
    public void Clear()
    {
        lock (gate)
        {
            Interlocked.Increment(ref generation);
            x = y = 0;
        }
    }

    void Run()
    {
        while (true)
        {
            int dx, dy;
            long token;
            lock (gate)
            {
                while (!stopped && x == 0 && y == 0) Monitor.Wait(gate);
                if (stopped) return;
                dx = x;
                dy = y;
                token = generation;
                x = y = 0;
            }
            write(dx, dy, token);
        }
    }

    /// <summary>Stop after the current system call returns.</summary>
    public void Dispose()
    {
        lock (gate)
        {
            stopped = true;
            Monitor.Pulse(gate);
        }
        worker.Join(1000);
    }
}
