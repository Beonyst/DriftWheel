namespace DriftWheel;

/// <summary>Decisions shared by the Windows adapter and its hardware-free tests.</summary>
public static class WheelPolicy
{
    /// <summary>Private tag written to MOUSEINPUT.dwExtraInfo.</summary>
    public const nuint Marker = 0x4452574C;

    /// <summary>Ignore both our tag and synthetic input from other programs.</summary>
    public static bool Physical(nuint extra, int flags) => extra != Marker && (flags & 3) == 0;

    /// <summary>Positive vertical movement goes left when shifted.</summary>
    public static (int Delta, bool Horizontal) Route(int delta, bool horizontal, bool shift, Profile profile) =>
        !horizontal && shift && profile.ShiftHorizontal ? (-delta, true) : (delta, horizontal);
}
