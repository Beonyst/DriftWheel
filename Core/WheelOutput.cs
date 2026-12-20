namespace DriftWheel;

/// <summary>Groups tiny deltas for Windows applications that round each message separately.</summary>
public sealed class WheelOutput
{
    const int Packet = 8;
    readonly ScrollEngine engine = new();
    int carry, direction;
    bool discrete;
    double remaining;

    /// <summary>True while motion or unsent units remain.</summary>
    public bool Busy => engine.Busy || carry != 0;

    /// <summary>Stop immediately on pause or target change.</summary>
    public void Reset()
    {
        engine.Reset();
        carry = direction = 0;
        remaining = 0;
    }

    /// <summary>Retain high resolution for precision devices and sub-notch input.</summary>
    public void Push(int delta, Motion motion, bool touchpad)
    {
        if (delta == 0) return;
        if (direction != Math.Sign(delta)) Reset();
        direction = Math.Sign(delta);
        discrete = !touchpad && delta % 120 == 0;
        remaining += delta * motion.StepMultiplier;
        engine.Push(delta, motion, discrete ? Packet * Math.Abs(delta / 120) : 0);
    }

    /// <summary>Round accumulated motion to the nearest packet and flush the exact remainder.</summary>
    public int Tick(double ms)
    {
        carry += engine.Tick(ms);
        int send = carry;
        if (discrete && engine.Busy)
        {
            int packets = Math.Min((Math.Abs(carry) + 3) / Packet, (int)(Math.Abs(remaining) / Packet));
            send = direction * packets * Packet;
        }
        carry -= send;
        remaining -= send;
        return send;
    }
}
