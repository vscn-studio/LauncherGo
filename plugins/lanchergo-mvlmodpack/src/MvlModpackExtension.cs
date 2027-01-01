using System.Collections.Specialized;
using Avalonia.Controls;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;

namespace LauncherGo.MvlModpack;

public sealed class MvlModpackExtension : ILauncherGoExtension
{
    private readonly Dictionary<string, ModpackPublisher> _publishers = new(StringComparer.OrdinalIgnoreCase);
    private ILauncherGoExtensionApi? _api;

    public IReadOnlyList<LauncherGoExtensionPage> GetPages() =>
        [new("mvlmodpack", "MVL Modpack", "Package") { ChineseTitle = "MVL 整合包" }];

    public async Task StartAsync(ILauncherGoExtensionApi api, CancellationToken cancellationToken)
    {
        _api = api;
        if (api.Instances is INotifyCollectionChanged profiles) profiles.CollectionChanged += OnProfilesChanged;
        foreach (var profile in api.Instances.GetProfiles())
            await ForProfile(profile.Id).StartAsync(cancellationToken).ConfigureAwait(false);
    }

    internal ModpackPublisher ForProfile(string profileId)
    {
        lock (_publishers)
        {
            ObjectDisposedException.ThrowIf(_api == null, this);
            if (_publishers.TryGetValue(profileId, out var publisher)) return publisher;
            publisher = new ModpackPublisher(_api, profileId);
            _publishers.Add(profileId, publisher);
            return publisher;
        }
    }

    private void OnProfilesChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.Action != NotifyCollectionChangedAction.Remove || args.OldItems == null) return;
        foreach (InstanceProfile profile in args.OldItems)
        {
            lock (_publishers)
            {
                if (_api != null && _publishers.TryGetValue(profile.Id, out var publisher))
                    _ = RetireAsync(_api, profile, publisher);
            }
        }
    }

    private async Task RetireAsync(ILauncherGoExtensionApi api, InstanceProfile profile, ModpackPublisher publisher)
    {
        try { await publisher.StopAsync().ConfigureAwait(false); }
        catch (Exception ex) { api.Log(profile.Name + " · " + ex.Message, "Error"); }
        finally { lock (_publishers) _publishers.Remove(profile.Id); }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        ModpackPublisher[] publishers;
        lock (_publishers)
        {
            if (_api?.Instances is INotifyCollectionChanged profiles) profiles.CollectionChanged -= OnProfilesChanged;
            _api = null;
            publishers = [.. _publishers.Values];
            _publishers.Clear();
        }
        await Task.WhenAll(publishers.Select(publisher => publisher.StopAsync())).ConfigureAwait(false);
    }

    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui) =>
        pageId == "mvlmodpack" ? ModpackPage.Build(api, ui, this) : throw new ArgumentOutOfRangeException(nameof(pageId));
}
