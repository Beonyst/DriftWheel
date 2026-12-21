using System.Text.Json;
using System.Text.Json.Serialization;

namespace DriftWheel;

/// <summary>Acceleration envelope, sampled over the attack interval.</summary>
public enum Curve { Linear, EaseOutCubic, EaseOutQuint, Spring, CustomBezier }

/// <summary>Times in milliseconds and speed in wheel units per second.</summary>
public sealed record Motion
{
    public double AccelTime { get; set; } = 36;
    public double DecelTau { get; set; } = 85;
    public double MaxSpeed { get; set; } = 4800;
    public double StepMultiplier { get; set; } = 1;
    public Curve Easing { get; set; } = Curve.EaseOutCubic;
    public double X1 { get; set; } = .2;
    public double Y1 { get; set; } = .65;
    public double X2 { get; set; } = .4;
    public double Y2 { get; set; } = 1;

    internal void Validate()
    {
        if (AccelTime is < 1 or > 1000 || DecelTau is < 1 or > 2000 ||
            MaxSpeed is < 120 or > 60000 || StepMultiplier is < .05 or > 10 ||
            new[] { X1, Y1, X2, Y2 }.Any(v => v is < 0 or > 1))
            throw new InvalidDataException("Параметры движения вне диапазона");
    }
}

/// <summary>Optional per-process overrides. Inertia replaces decel_tau in ms.</summary>
public sealed record Rule(bool? ScrollEnabled = null, double? Multiplier = null,
                          double? Inertia = null, bool? Horizontal = null);

/// <summary>Device and axis settings for one selectable preset.</summary>
public sealed class Profile
{
    public Motion Mouse { get; set; } = new();
    public Motion Touchpad { get; set; } = new() { AccelTime = 10, DecelTau = 26 };
    public Motion Horizontal { get; set; } = new();
    public Motion TouchpadHorizontal { get; set; } = new() { AccelTime = 10, DecelTau = 26 };
    public bool ShiftHorizontal { get; set; } = true;
    public bool ScrollEnabled { get; set; } = true;
    public bool HorizontalEnabled { get; set; } = true;
    public Dictionary<string, Rule> Apps { get; set; } = new();

    /// <summary>Null requests native pass-through.</summary>
    public Motion? Resolve(string exe, bool pad, bool horizontal)
    {
        var rule = Apps.FirstOrDefault(x => x.Key.Equals(exe, StringComparison.OrdinalIgnoreCase)).Value;
        if (!(rule?.ScrollEnabled ?? ScrollEnabled) ||
            horizontal && !(rule?.Horizontal ?? HorizontalEnabled)) return null;
        var m = pad ? horizontal ? TouchpadHorizontal : Touchpad : horizontal ? Horizontal : Mouse;
        return rule == null ? m : m with
        {
            StepMultiplier = rule.Multiplier ?? m.StepMultiplier,
            DecelTau = rule.Inertia ?? m.DecelTau
        };
    }
}

/// <summary>Shared JSON configuration with atomic replacement.</summary>
public sealed class Config
{
    public string Active { get; set; } = "default";
    public string Hotkey { get; set; } = "Ctrl+Alt+P";
    public string[] GamesBlacklist { get; set; } = ["example-game.exe"];
    public bool SkipFullscreen { get; set; } = true;
    public bool DetectGames { get; set; } = true;
    public Dictionary<string, Profile> Profiles { get; set; } = new()
    {
        ["default"] = new()
        {
            Mouse = new()
            {
                DecelTau = 200,
                Easing = Curve.CustomBezier,
                X1 = 0.5552940964698792,
                Y1 = 0.28282827138900757,
                X2 = 0,
                Y2 = 0.5252525210380554
            }
        },
        ["soft"] = new() { Mouse = new() { AccelTime = 60, DecelTau = 145 } }
    };
    [JsonIgnore] public Profile Current => Profiles[Active];
    static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, false) }
    };

    /// <summary>Reject malformed or unsafe timing values before activating a profile.</summary>
    public void Validate()
    {
        if (!Profiles.ContainsKey("default") || !Profiles.ContainsKey(Active) ||
           GamesBlacklist.Any(string.IsNullOrWhiteSpace) || string.IsNullOrWhiteSpace(Hotkey))
            throw new InvalidDataException("Проверьте profiles, active, games_blacklist и hotkey");
        foreach (var p in Profiles.Values)
        {
            foreach (var m in new[] { p.Mouse, p.Horizontal, p.Touchpad, p.TouchpadHorizontal }) m.Validate();
            foreach (var r in p.Apps.Values)
                if (r.Multiplier is < .05 or > 10 || r.Inertia is < 1 or > 2000)
                    throw new InvalidDataException("Проверьте apps");
        }
    }

    /// <summary>Create defaults only when the file is absent.</summary>
    public static Config Load(string path)
    {
        if (!File.Exists(path)) new Config().Save(path);
        var config = JsonSerializer.Deserialize<Config>(File.ReadAllText(path), Options) ?? throw new InvalidDataException();
        config.Validate();
        return config;
    }

    /// <summary>Validate and persist the entire configuration.</summary>
    public void Save(string path)
    {
        Validate();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this, Options));
        File.Move(path + ".tmp", path, true);
    }
}
