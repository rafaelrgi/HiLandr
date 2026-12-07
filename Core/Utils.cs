using System.Diagnostics;

namespace HiLandr.Core;

public static class Utils
{
    [Conditional("_DELAY_")]
    public static void Delay(int ms)
    {
        Thread.Sleep(ms);
    }
}
