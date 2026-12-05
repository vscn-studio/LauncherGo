using System.Diagnostics;

namespace LauncherGo.Services;

public static class BackgroundProcessLauncher
{
    // A one-shot CLI supplies its Unix exec wrapper so detached processes do not hold SSH or pipeline IO open.
    public static string? WrapperPath { private get; set; }

    internal static ProcessStartInfo Prepare(ProcessStartInfo start)
    {
        if (WrapperPath is not { } wrapper) return start;
        start.Environment["LAUNCHERGO_CHILD_EXECUTABLE"] = start.FileName;
        start.Environment["LAUNCHERGO_CHILD_STDIN"] = start.RedirectStandardInput ? "pipe" : "null";
        start.FileName = wrapper;
        return start;
    }
}
