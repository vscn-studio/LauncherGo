using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace LauncherGo.Ui.Controls;

internal sealed class ExtensionIcon : Image
{
    private static readonly Lazy<Bitmap> Default = new(() =>
    {
        using var stream = AssetLoader.Open(new Uri("avares://LauncherGo.Ui/Assets/app-icon.png"));
        return Bitmap.DecodeToWidth(stream, 128);
    });
    private const int MaxBytes = 4 * 1024 * 1024;
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(8), MaxResponseContentBufferSize = MaxBytes };
    private readonly Uri? _icon;
    private CancellationTokenSource? _loading;
    private Bitmap? _bitmap;

    public ExtensionIcon(Uri? icon, int size)
    {
        Width = Height = size;
        VerticalAlignment = VerticalAlignment.Center;
        Stretch = Stretch.Uniform;
        Source = Default.Value;
        _icon = icon;
    }

    protected override async void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (_icon == null) return;
        using var loading = new CancellationTokenSource();
        _loading = loading;
        try
        {
            var bitmap = await Task.Run(async () =>
            {
                if (_icon.IsFile)
                {
                    using var file = File.OpenRead(_icon.LocalPath);
                    return file.Length <= MaxBytes ? Bitmap.DecodeToWidth(file, 128) : null;
                }
                using var response = await Client.GetAsync(_icon, loading.Token).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                using var stream = await response.Content.ReadAsStreamAsync(loading.Token).ConfigureAwait(false);
                return Bitmap.DecodeToWidth(stream, 128);
            }, loading.Token);
            if (loading.IsCancellationRequested) bitmap?.Dispose();
            else if (bitmap != null) Source = _bitmap = bitmap;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or HttpRequestException or UnauthorizedAccessException or
            OperationCanceledException or ArgumentException or NotSupportedException or InvalidOperationException)
        {
            // An optional icon may be missing, unreadable, or unsupported by the image decoder.
        }
        finally { if (_loading == loading) _loading = null; }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _loading?.Cancel();
        Source = Default.Value;
        _bitmap?.Dispose();
        _bitmap = null;
        base.OnDetachedFromVisualTree(e);
    }
}
