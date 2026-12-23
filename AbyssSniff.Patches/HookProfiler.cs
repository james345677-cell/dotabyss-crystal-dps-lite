using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace AbyssSniff.Patches;

public static class HookProfiler
{
    public enum P
    {
        Other = 0,
        SweepButton = 1,
        SweepTmp = 2,
        SweepText = 3,
        OverlayGui = 4,
        DpsDamage = 5,
        DpsIcon = 6
    }

    public static long T0() => 0L;
    public static long Begin() => 0L;
    public static void Add(P slot, long t0) { }

    public static Il2CppReferenceArray<UnityEngine.Object> Sweep(Il2CppSystem.Type t)
    {
        return Resources.FindObjectsOfTypeAll(t);
    }
}
