using System.Runtime.InteropServices;
using System.Text.Json;

namespace LauncherGo.Services;

internal static class GameFrameworkResolver
{
    // hostfxr applies framework reconciliation, rollForward, applyPatches and preview rules.
    [StructLayout(LayoutKind.Sequential)]
    private struct Parameters
    {
        public nuint Size;
        public nint HostPath;
        public nint Root;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Auto)]
    private delegate int ResolveFrameworks(string config, ref Parameters parameters, nint callback, nint context);

    private static readonly Lazy<ResolveFrameworks> Resolve = new(() =>
    {
        var name = OperatingSystem.IsWindows() ? "hostfxr.dll" : "libhostfxr.so";
        var folder = Path.Combine(DotNetRuntimeRequirement.GetSharedRoot(), "host", "fxr");
        var library = Directory.EnumerateDirectories(folder).OrderByDescending(d =>
            Version.TryParse(Path.GetFileName(d).Split('-')[0], out var version) ? version : null)
            .Select(d => Path.Combine(d, name)).First(File.Exists);
        var handle = NativeLibrary.Load(library);
        return Marshal.GetDelegateForFunctionPointer<ResolveFrameworks>(
            NativeLibrary.GetExport(handle, "hostfxr_resolve_frameworks_for_runtime_config"));
    });

    internal static string FindRoot(string config, string executable, IReadOnlyList<string> roots)
    {
        foreach (var root in roots)
        {
            var parameters = new Parameters
            {
                Size = (nuint)Marshal.SizeOf<Parameters>(),
                Root = OperatingSystem.IsWindows() ? Marshal.StringToCoTaskMemUni(root) : Marshal.StringToCoTaskMemUTF8(root)
            };
            try
            {
                if (Resolve.Value(config, ref parameters, 0, 0) == 0) return root;
            }
            finally { Marshal.FreeCoTaskMem(parameters.Root); }
        }
        using var document = JsonDocument.Parse(File.ReadAllBytes(config),
            new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var frameworks = new List<string>();
        if (document.RootElement.TryGetProperty("runtimeOptions", out var options))
        {
            if (options.TryGetProperty("framework", out var framework)) frameworks.Add(Describe(framework));
            if (options.TryGetProperty("frameworks", out var multiple))
                frameworks.AddRange(multiple.EnumerateArray().Select(Describe));
        }
        throw new InvalidOperationException(ServiceMessages.Format("GameRuntimeCannotResolve", executable, string.Join(", ", frameworks)));
    }

    private static string Describe(JsonElement framework) =>
        $"{framework.GetProperty("name").GetString()} {framework.GetProperty("version").GetString()}";
}
