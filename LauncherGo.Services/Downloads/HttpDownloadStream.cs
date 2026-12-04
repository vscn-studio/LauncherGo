using LauncherGo.Domains.Models;

namespace LauncherGo.Services.Downloads;

internal static class HttpDownloadStream
{
    public static async Task<long> CopyAsync(HttpContent content, Stream destination, CancellationToken token,
        IProgress<DownloadProgress>? transfer = null, IProgress<double>? fraction = null, long? expectedSize = null)
    {
        var total = content.Headers.ContentLength ?? expectedSize;
        await using var source = await content.ReadAsStreamAsync(token).ConfigureAwait(false);
        var buffer = new byte[128 * 1024];
        long received = 0;
        transfer?.Report(new(0, total));
        int read;
        while ((read = await source.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
        {
            await destination.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(false);
            received += read;
            transfer?.Report(new(received, total));
            if (total is > 0) fraction?.Report((double)received / total.Value);
        }
        if (total.HasValue && received != total.Value) throw new EndOfStreamException(ServiceMessages.Get("HttpDownloadStreamIncompleteDownload"));
        fraction?.Report(1);
        return received;
    }
}
