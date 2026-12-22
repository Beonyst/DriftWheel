using Xunit;
namespace DriftWheel;

public class Tests
{
    [Fact]
    public void AppProfileSwitchesAndFallsBack()
    {
        var c = new Config();
        var name = c.AddApplication("Sample.EXE", "default");
        var p = c.Profiles[name];
        p.Mouse.DecelTau = 75;
        p.AllowInGames = true;
        Assert.Equal(name, c.ProfileFor("sample.exe"));
        Assert.Equal(200, c.Current.Mouse.DecelTau);
        c.Active = "soft";
        Assert.Equal("soft", c.ProfileFor("other.exe"));
        Assert.Equal(name, c.ProfileFor("SAMPLE.EXE"));
        Assert.Throws<ArgumentException>(() => c.AddApplication("Sample.exe", "soft"));
        Assert.Throws<ArgumentException>(() => c.AddApplication("file.txt", "soft"));
        c.RemoveProfile(name);
        Assert.Equal("soft", c.ProfileFor("sample.exe"));
    }

    [Fact]
    public void OrderedProfileRoundTrip()
    {
        string path = Path.GetTempFileName();
        try
        {
            var c = new Config { Language = "en", Theme = "dark", Hotkey = "Ctrl+Shift+F8" };
            string game = c.AddApplication("game.exe", "soft");
            c.Profiles[game].AllowInGames = true;
            c.MoveProfile(game, -1);
            c.MoveProfile("default", 1);
            c.Save(path);
            var loaded = Config.Load(path);
            Assert.Equal(new[] { game, "default", "soft" }, loaded.Profiles.Keys);
            Assert.True(loaded.Profiles[loaded.ProfileFor("game.exe")].AllowInGames);
            Assert.Equal(("en", "dark", "Ctrl+Shift+F8"), (loaded.Language, loaded.Theme, loaded.Hotkey));
            loaded.RemoveProfile("default");
            loaded.Save(path);
            Assert.Equal("soft", Config.Load(path).Active);
            loaded.RemoveProfile("soft");
            loaded.Save(path);
            Assert.Equal(200, Config.Load(path).Current.Mouse.DecelTau);
            Assert.Equal(game, loaded.ProfileFor("game.exe"));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void OldConfigAndInvalidBindings()
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """{"active":"default","profiles":{"default":{"mouse":{"decel_tau":85}}}}""");
            var c = Config.Load(path);
            Assert.Equal(("ru","light",85d), (c.Language,c.Theme,c.Current.Mouse.DecelTau));
            var name = c.AddApplication("abc.exe", c.Active);
            c.Active = name;
            Assert.Throws<InvalidDataException>(() => c.Validate());
            c.Active = "default";
            c.Profiles["other"] = new Profile { TargetExe = "ABC.exe" };
            Assert.Throws<InvalidDataException>(() => c.Validate());
        }
        finally { File.Delete(path); }
    }
    [Fact]
    public void BlockedSendDoesNotLoseNextNotch()
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var complete = new ManualResetEventSlim();
        int sent = 0;
        using var queue = new ScrollDispatcher((_, dy, _) =>
        {
            started.Set();
            release.Wait(TimeSpan.FromSeconds(3));
            if (Interlocked.Add(ref sent, dy) == -240) complete.Set();
        });
        queue.Post(0, -8);
        Assert.True(started.Wait(1000));
        for (int i = 0; i < 29; i++) queue.Post(0, -8);
        Assert.False(complete.Wait(310));
        release.Set();
        Assert.True(complete.Wait(1000));
        Assert.Equal(-240, sent);
    }

    [Fact]
    public void PauseDiscardsQueuedMotion()
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var complete = new ManualResetEventSlim();
        int sent = 0;
        using var queue = new ScrollDispatcher((_, dy, _) =>
        {
            started.Set();
            release.Wait(TimeSpan.FromSeconds(3));
            Interlocked.Add(ref sent, dy);
            if (dy > 0) complete.Set();
        });
        queue.Post(0, -8);
        Assert.True(started.Wait(1000));
        queue.Post(0, -112);
        queue.Clear();
        queue.Post(0, 8);
        release.Set();
        Assert.True(complete.Wait(1000));
        Assert.Equal(0, sent);
    }
    [Fact]
    public void BrowserPreviewTrace()
    {
        var wheel = new WheelOutput();
        var trace = new List<int[]>();
        var mouse = new Config().Current.Mouse;
        int[] starts = [0, 1200, 2400, 3600, 3660, 3720];
        foreach (var (start, end) in starts.Zip(starts.Skip(1).Append(4920)))
            for (int t = start; t < end; t += 3)
            {
                if (t == start) wheel.Push(120, mouse, false);
                int step = wheel.Tick(3);
                if (step != 0) trace.Add([t + 3, step]);
            }
        Assert.Equal(720, trace.Sum(pair => pair[1]));
        Assert.False(wheel.Busy);
        if (Environment.GetEnvironmentVariable("DRIFTWHEEL_PREVIEW") is { } folder)
            File.WriteAllText(Path.Combine(folder, "trace.js"),
                "const trace = " + System.Text.Json.JsonSerializer.Serialize(trace) + ";");
    }

    [Theory]
    [InlineData(1, 120)]
    [InlineData(1.05, 126)]
    [InlineData(.05, 6)]
    public void OneNotch(double factor, int distance)
    {
        var wheel = new WheelOutput();
        wheel.Push(-120, new Motion { StepMultiplier = factor }, false);
        var packets = Enumerable.Range(0, 300).Select(_ => wheel.Tick(3)).Where(x => x != 0).ToArray();
        Assert.All(packets, x => Assert.True(x < 0));
        Assert.Equal(-distance, packets.Sum());
        if (factor == 1) Assert.Equal(-8, packets[0]);
        Assert.False(wheel.Busy);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 1.05)]
    [InlineData(4, 1)]
    [InlineData(3, 1)]
    public void NoLatePacket(int dt, double factor)
    {
        var wheel = new WheelOutput();
        wheel.Push(120, new Motion { StepMultiplier = factor }, false);
        var ticks = new List<(int Time, int Units)>();
        for (int time = dt; time <= 1000; time += dt)
        {
            int amount = wheel.Tick(dt);
            if (amount != 0) ticks.Add((time, amount));
        }
        Assert.Equal(120 * factor, ticks.Sum(t => t.Units));
        Assert.All(ticks.TakeLast(4), t => Assert.Equal(1, t.Units));
        Assert.InRange(ticks[^1].Time - ticks[^2].Time, 1, 45);
        Assert.True(ticks[^1].Time < 320);
    }

    [Fact]
    public void TailJoinsSmoothlyAndStops()
    {
        var e = new ScrollEngine();
        e.Push(120, new Motion { AccelTime = 40, DecelTau = 100 });
        double V(double t) => e.PreviewSpeed(t);
        Assert.Equal(V(140) - V(139.999), V(140.001) - V(140), 6);
        Assert.Equal(0, V(440));
        Assert.Equal(0, V(500));
    }

    [Fact]
    public void RapidReversalsRespondOnFirstTick()
    {
        var wheel = new WheelOutput();
        for (int i = 0; i < 20; i++)
        {
            int sign = i % 2 == 0 ? 1 : -1;
            wheel.Push(120 * sign, new(), false);
            Assert.Equal(8 * sign, wheel.Tick(3));
        }
        wheel.Reset();
        Assert.Equal(0, wheel.Tick(3));
    }

    [Fact]
    public void WheelBurstAndPrecision()
    {
        foreach (bool pad in new[] { true, false })
        {
            var wheel = new WheelOutput();
            int total = 0;
            for (int i = 0; i < 1200; i++)
            {
                if (i < 300 && i % 15 == 0) wheel.Push(120, new(), pad);
                total += wheel.Tick(3);
            }
            Assert.Equal(2400, total);
            Assert.False(wheel.Busy);
        }
    }
    [Fact]
    public void SyntheticEventsPassThrough()
    {
        Assert.False(WheelPolicy.Physical(WheelPolicy.Marker, 0));
        Assert.False(WheelPolicy.Physical(0, 1));
        Assert.True(WheelPolicy.Physical(0, 0));
    }

    [Fact]
    public void ShiftOnlyConvertsVertical()
    {
        Assert.Equal((-120, true), WheelPolicy.Route(120, false, true, new()));
        Assert.Equal((120, true), WheelPolicy.Route(120, true, true, new()));
        Assert.Equal((120, false), WheelPolicy.Route(120, false, true, new() { ShiftHorizontal = false }));
    }
    [Fact]
    public void DeterministicTimeline()
    {
        static int[] Run(int dt)
        {
            var engine = new ScrollEngine();
            engine.Push(120, new Motion { Easing = Curve.Linear, AccelTime = 40, DecelTau = 80 });
            return Enumerable.Range(0, 200).Select(_ => Enumerable.Range(0, 4 / dt).Sum(_ => engine.Tick(dt))).ToArray();
        }
        Assert.Equal(Run(4), Run(4));
        Assert.Equal(Run(4), Run(1));
    }

    [Fact]
    public void BezierUsesBothAxes()
    {
        var m = new Motion { Easing = Curve.CustomBezier, X1 = .2, Y1 = .2, X2 = .7, Y2 = .7 };
        Assert.Equal(.35, ScrollEngine.Ease(m, .35), 5);
        m.X1 = .9;
        Assert.True(ScrollEngine.Ease(m, .35) < .35);
    }

    [Fact]
    public void ExponentialTail()
    {
        var e = new ScrollEngine();
        e.Push(120, new Motion { AccelTime = 40, DecelTau = 100 });
        Assert.Equal(1 / Math.E, e.PreviewSpeed(140) / e.PreviewSpeed(40), 10);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    public void Burst(int dt)
    {
        foreach (var curve in Enum.GetValues<Curve>())
        {
            var engine = new ScrollEngine();
            var m = new Motion { Easing = curve, StepMultiplier = 1.25, MaxSpeed = 1000 };
            int total = 0;
            for (int i = 0; i < 4000; i++)
            {
                if (i % 5 == 0 && i < 50) engine.Push(-120, m);
                int n = engine.Tick(dt);
                Assert.InRange(n, -dt, 0);
                total += n;
            }
            Assert.False(engine.Busy);
            Assert.Equal(-1500, total);
        }
    }

    [Fact]
    public void ReverseAndPause()
    {
        var e = new ScrollEngine();
        e.Push(120, new());
        Assert.True(e.Tick(30) > 0);
        e.Push(-120, new());
        Assert.True(e.Tick(30) < 0);
        e.Reset();
        Assert.Equal(0, e.Tick(100));
    }

    [Fact]
    public void FractionalCarry()
    {
        var e = new ScrollEngine();
        int sum = 0;
        for (int i = 0; i < 100; i++) { e.Push(1, new() { StepMultiplier = .37 }); sum += e.Tick(1000); }
        Assert.Equal(37, sum);
    }

    [Fact]
    public void Overrides()
    {
        var p = new Profile();
        p.Apps["A.exe"] = new(null, 2, 70, false);
        Assert.Null(p.Resolve("a.EXE", false, true));
        Assert.Equal(2, p.Resolve("a.exe", true, false)!.StepMultiplier);
        Assert.Equal(70, p.Resolve("a.exe", true, false)!.DecelTau);
        Assert.Same(p.TouchpadHorizontal, p.Resolve("b", true, true));
        Assert.Same(p.Mouse, p.Resolve("b", false, false));
        p.Apps["b"] = new(false);
        Assert.Null(p.Resolve("b", false, false));
    }

    [Fact]
    public void FactoryVerticalMouse()
    {
        var config = new Config();
        var mouse = config.Current.Mouse;
        Assert.Equal(200, mouse.DecelTau);
        Assert.Equal(Curve.CustomBezier, mouse.Easing);
        Assert.Equal(85, config.Current.Horizontal.DecelTau);
        Assert.Equal(26, config.Current.Touchpad.DecelTau);
        Assert.Equal(145, config.Profiles["soft"].Mouse.DecelTau);
        var wheel = new WheelOutput();
        wheel.Push(120, mouse, false);
        var packets = Enumerable.Range(0, 300).Select(_ => wheel.Tick(3)).Where(x => x != 0).ToArray();
        Assert.Equal(120, packets.Sum());
        Assert.Equal(8, packets[0]);
        Assert.All(packets.TakeLast(4), value => Assert.Equal(1, value));
        Assert.False(wheel.Busy);
    }

    [Fact]
    public void Persistence()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var c = Config.Load(path);
            c.Active = "soft";
            c.Current.Mouse.Easing = Curve.CustomBezier;
            c.Save(path);
            Assert.Equal(c.Current.Mouse, Config.Load(path).Current.Mouse);
            c.Current.Mouse.DecelTau = 0;
            Assert.Throws<InvalidDataException>(() => c.Save(path));
            Assert.Equal("soft", Config.Load(path).Active);
        }
        finally { File.Delete(path); }
    }
}
