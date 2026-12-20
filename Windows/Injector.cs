using System.Runtime.InteropServices;
using static DriftWheel.Native;
namespace DriftWheel;

internal static class Injector
{
    internal const nuint Marker = WheelPolicy.Marker;
    internal static bool Send(int delta, bool horizontal)
    {
        if (delta == 0) return true;
        var input = new Input { Mouse = new Mouse { Data = delta, Flags = horizontal ? 0x1000 : 0x800, Extra = Marker } };
        return SendInput(1, ref input, Marshal.SizeOf<Input>()) == 1;
    }
}
