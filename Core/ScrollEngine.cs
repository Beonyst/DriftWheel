namespace DriftWheel;

/// <summary>Single-axis deterministic integrator. Each pulse has unit area.</summary>
public sealed class ScrollEngine
{
    const int N = 128;
    readonly double[] area = new double[N + 1];
    readonly List<(double Age, double Amount)> pulses = new();
    double pending, remainder;
    Motion? motion;
    int direction;
    public bool Busy => pulses.Count != 0 || pending != 0;

    /// <summary>Evaluate the attack curve, solving Bezier x by bisection.</summary>
    public static double Ease(Motion m, double x)
    {
        static double Cubic(double a, double b, double t) =>
            3 * t * (1 - t) * ((1 - t) * a + t * b) + t * t * t;
        switch (m.Easing)
        {
            case Curve.Linear: return x;
            case Curve.EaseOutCubic: return 1 - Math.Pow(1 - x, 3);
            case Curve.EaseOutQuint: return 1 - Math.Pow(1 - x, 5);
            case Curve.Spring: return (1 - (1 + 6 * x) * Math.Exp(-6 * x)) / (1 - 7 * Math.Exp(-6));
            default:
                double lo = 0, hi = 1;
                for (int i = 0; i < 24; i++)
                {
                    double t = (lo + hi) / 2;
                    if (Cubic(m.X1, m.X2, t) < x) lo = t; else hi = t;
                }
                return Cubic(m.Y1, m.Y2, (lo + hi) / 2);
        }
    }

    /// <summary>Cancel motion and discard fractional carry.</summary>
    public void Reset()
    {
        pulses.Clear();
        direction = 0;
        pending = remainder = 0;
    }

    /// <summary>Add signed wheel units. Opposite input brakes immediately.</summary>
    public void Push(int delta, Motion m) => Push(delta, m, 0);

    /// <summary>Reserve an initial part of a notch for the first tick, within the speed limit.</summary>
    internal void Push(int delta, Motion m, int initial)
    {
        if (delta == 0) return;
        if (direction != Math.Sign(delta) || motion != m) Reset();
        if (motion != m)
        {
            motion = m with { };
            double prev = 0;
            for (int i = 1; i <= N; i++)
            {
                double next = Ease(m, i / (double)N);
                area[i] = area[i - 1] + (prev + next) * .5 * m.AccelTime / N;
                prev = next;
            }
        }
        direction = Math.Sign(delta);
        double amount = delta * m.StepMultiplier;
        double lead = direction * Math.Min(Math.Abs(amount), initial);
        pending += lead;
        amount -= lead;
        if (amount == 0) return;
        if (pulses.Count > 0 && pulses[^1].Age == 0) pulses[^1] = (0, pulses[^1].Amount + amount);
        else pulses.Add((0, amount));
    }

    /// <summary>Instantaneous uncapped speed of a single notch, in units/s.</summary>
    public double PreviewSpeed(double ms)
    {
        var m = motion!;
        double shape = ms < m.AccelTime ? Ease(m, ms / m.AccelTime) : Math.Exp((m.AccelTime - ms) / m.DecelTau);
        return 120000 * m.StepMultiplier * shape / (area[N] + m.DecelTau);
    }

    double Fraction(double t, Motion m)
    {
        double total = area[N] + m.DecelTau;
        if (t >= m.AccelTime)
            return 1 - m.DecelTau * Math.Exp((m.AccelTime - t) / m.DecelTau) / total;
        double index = t * N / m.AccelTime;
        int i = Math.Min(N - 1, (int)index);
        return (area[i] + (area[i + 1] - area[i]) * (index - i)) / total;
    }

    /// <summary>Advance by real elapsed milliseconds, returning integral high-resolution wheel units.</summary>
    public int Tick(double ms)
    {
        if (!Busy || ms <= 0) return 0;
        var m = motion!;
        for (int i = pulses.Count - 1; i >= 0; i--)
        {
            var (age, amount) = pulses[i];
            double t = age + ms;
            bool end = t >= m.AccelTime + 8 * m.DecelTau;
            pending += amount * ((end ? 1 : Fraction(t, m)) - Fraction(age, m));
            if (end) pulses.RemoveAt(i); else pulses[i] = (t, amount);
        }
        double limit = m.MaxSpeed * ms / 1000;
        double delivered = Math.Clamp(pending, -limit, limit);
        pending -= delivered;
        remainder += delivered;
        int units = (int)Math.Round(remainder, MidpointRounding.ToEven);
        remainder -= units;
        return units;
    }
}
