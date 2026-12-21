namespace DriftWheel;

/// <summary>Groups tiny deltas for Windows applications that round each message separately.</summary>
public sealed class WheelOutput
{
    const int Packet = 8;
    readonly ScrollEngine engine = new();
    int carry, direction;
    bool discrete;
    double sinceSend;

    /// <summary>True while motion or unsent units remain.</summary>
    public bool Busy => engine.Busy || carry != 0;

    /// <summary>Stop immediately on pause or target change.</summary>
    public void Reset()
    {
        engine.Reset();
        carry = direction = 0;
        sinceSend = 0;
    }

    /// <summary>Retain high resolution for precision devices and sub-notch input.</summary>
    public void Push(int delta, Motion motion, bool touchpad)
    {
        if (delta == 0) return;
        if (direction != Math.Sign(delta)) Reset();
        direction = Math.Sign(delta);
        discrete = !touchpad && delta % 120 == 0;
        engine.Push(delta, motion, discrete ? Packet * Math.Abs(delta / 120) : 0);
    }

    /// <summary>Batch fast motion, but never wait for a full packet at low speed.</summary>
    public int Tick(double ms)
    {
        if (!Busy || ms <= 0) return 0;
        sinceSend += ms;
        carry += engine.Tick(ms);
        if (carry == 0) return 0;
        if (discrete && engine.Busy && Math.Abs(carry) < Packet && sinceSend < 8) return 0;
        int send = carry;
        carry = 0;
        sinceSend = 0;
        return send;
    }
}
