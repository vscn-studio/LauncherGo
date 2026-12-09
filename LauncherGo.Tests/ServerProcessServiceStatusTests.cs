using System.Diagnostics;
using System.Runtime.InteropServices;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class ServerProcessServiceStatusTests
{
    [Fact]
    public void MemorySamplingRefreshesTheTrackedProcessWorkingSet()
    {
        using var process = Process.GetCurrentProcess();
        var before = process.WorkingSet64;
        const int size = 64 * 1024 * 1024;
        var allocation = Marshal.AllocHGlobal(size);
        try
        {
            for (int offset = 0; offset < size; offset += 4096) Marshal.WriteByte(allocation, offset, 1);
            Assert.Equal(before, process.WorkingSet64);
            Assert.True(SingleServerProcessController.TryGetWorkingSet64(process) > before + size / 2);
        }
        finally { Marshal.FreeHGlobal(allocation); }
    }

    [Fact]
    public void GetCurrentStatus_OnlyReadsCache()
    {
        var service = new ServerProcessService(new ThrowingProfileService());

        var status = service.GetCurrentStatus("profile-1");

        Assert.Equal("profile-1", status.ProfileId);
        Assert.False(status.IsRunning);
    }

    private sealed class ThrowingProfileService : IInstanceProfileService
    {
        public IReadOnlyList<string> GetInstalledVersions() => throw new InvalidOperationException();

        public IReadOnlyList<InstanceProfile> GetProfiles() => throw new InvalidOperationException();

        public InstanceProfile? GetProfileById(string profileId) => throw new InvalidOperationException();

        public InstanceProfile CreateProfile(string profileName, string version) =>
            throw new InvalidOperationException();

        public InstanceProfile ImportProfile(string directoryPath) => throw new InvalidOperationException();

        public void UpdateProfile(InstanceProfile profile) => throw new InvalidOperationException();

        public int DeleteProfiles(IReadOnlyCollection<string> profileIds, bool deleteData) =>
            throw new InvalidOperationException();

        public string GetDefaultSaveFilePath(string profileId) => throw new InvalidOperationException();

        public string EnsureVersionInstalled(string version) => throw new InvalidOperationException();
    }
}
