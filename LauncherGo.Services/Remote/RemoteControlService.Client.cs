using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using LauncherGo.Domains.Models;

namespace LauncherGo.Services;

internal sealed partial class RemoteControlService
{
    private static Uri Endpoint(string input)
    {
        if (!Uri.TryCreate(input.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.UserInfo.Length != 0 ||
            uri.Query.Length != 0 || uri.Fragment.Length != 0 || uri.AbsolutePath != "/" || uri.Host.Length == 0)
            throw new ArgumentException("Enter the HTTPS address of the agent, for example https://192.168.1.10:18766.");
        return uri;
    }

    private static (byte[] Pin, string Secret) ParseKey(string key)
    {
        if (key.Trim().Split('.') is ["LG1", { Length: 64 } pin, { Length: 64 } secret] && pin.All(Uri.IsHexDigit) && secret.All(Uri.IsHexDigit))
            return (Convert.FromHexString(pin), secret.ToUpperInvariant());
        throw new ArgumentException("Invalid pairing key. Copy the full key from the remote host.");
    }

    private static HttpClient OpenClient(RemoteConnection connection, TimeSpan timeout)
    {
        var endpoint = Endpoint(connection.Endpoint);
        var (pin, secret) = ParseKey(connection.PairingKey);
        var client = new HttpClient(new HttpClientHandler
        {
            UseProxy = false, AllowAutoRedirect = false,
            ServerCertificateCustomValidationCallback = (_, cert, _, _) => cert != null &&
                DateTime.Now >= cert.NotBefore && DateTime.Now <= cert.NotAfter &&
                CryptographicOperations.FixedTimeEquals(pin, cert.GetCertHash(HashAlgorithmName.SHA256))
        }) { BaseAddress = new Uri(endpoint, "/agent/v1/"), Timeout = timeout, MaxResponseContentBufferSize = 16 * 1024 * 1024 };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secret);
        return client;
    }

    private static async Task CheckResponse(HttpResponseMessage response, CancellationToken token)
    {
        if (!response.IsSuccessStatusCode)
        {
            var message = response.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "The pairing key was rejected. Copy the current key from the remote host.",
                HttpStatusCode.Forbidden => "The host has not granted this pairing key access to that operation.",
                HttpStatusCode.NotFound => "The remote instance or agent endpoint was not found.",
                _ => await response.Content.ReadAsStringAsync(token).ConfigureAwait(false)
            };
            throw new HttpRequestException($"{(int)response.StatusCode} · {message}", null, response.StatusCode);
        }
    }

    private static async Task<T> RequestAsync<T>(RemoteConnection connection, string path, object? body, CancellationToken token)
    {
        using var client = OpenClient(connection, path.StartsWith("hosting/", StringComparison.Ordinal)
            ? (body == null ? TimeSpan.FromSeconds(90) : TimeSpan.FromMinutes(30))
            : body == null ? TimeSpan.FromSeconds(15) : TimeSpan.FromMinutes(3));
        using var request = new HttpRequestMessage(body == null ? HttpMethod.Get : HttpMethod.Post, path);
        if (body != null) request.Content = body is HttpContent content ? content : JsonContent.Create(body);
        using var response = await client.SendAsync(request, token).ConfigureAwait(false);
        await CheckResponse(response, token).ConfigureAwait(false);
        return await response.Content.ReadFromJsonAsync<T>(token).ConfigureAwait(false) ?? throw new InvalidDataException("Empty agent response.");
    }

    public async Task<RemoteHostInfo> InspectAsync(RemoteConnection connection, CancellationToken token)
    {
        var host = await RequestAsync<RemoteHostInfo>(connection, "host", null, token);
        if (host.Protocol != 1 || host.Instances == null || host.Versions == null) throw new InvalidDataException("Unsupported LauncherGo Agent version.");
        return host;
    }

    private static string InstancePath(string id) => "instances/" + Uri.EscapeDataString(id);
    public Task<string[]> LogsAsync(RemoteConnection c, string id, CancellationToken token) =>
        RequestAsync<string[]>(c, InstancePath(id) + "/logs", null, token);
    public Task<InstalledModInfo[]> ModsAsync(RemoteConnection c, string id, CancellationToken token) =>
        RequestAsync<InstalledModInfo[]>(c, InstancePath(id) + "/mods", null, token);
    public Task ExecuteAsync(RemoteConnection c, string id, RemoteInstanceAction action, CancellationToken token) =>
        RequestAsync<bool>(c, InstancePath(id) + "/action", action, token);
    public Task CreateAsync(RemoteConnection c, RemoteInstanceCreation request, CancellationToken token) =>
        RequestAsync<bool>(c, "instances", request, token);
}
