using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LauncherGo.QQBot.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.QQBot.Services;

internal static class RobotWebhook
{
    internal const string Path = "/webhook";
    private const int MaxBodyBytes = 1024 * 1024;
    private const int MaxMessageLength = 1800;

    public static string? Validate(RobotWebhookSettings settings, IEnumerable<long> groups)
    {
        if (!settings.Enabled) return null;
        if (!IPAddress.TryParse(settings.ListenAddress, out _) || settings.Port is < 1 or > 65535)
            return L("请填写有效的 Webhook 监听 IP 和端口。", "Enter a valid webhook listen IP and port.");
        if (settings.GroupId <= 0 || !groups.Contains(settings.GroupId))
            return L("Webhook 目标必须是此机器人已绑定的群。", "Choose a webhook target group linked to this bot.");
        if (string.IsNullOrWhiteSpace(settings.Secret))
            return L("请填写 Webhook 共享密钥。", "Enter a webhook secret.");
        return null;
    }

    public static async Task<WebApplication> StartAsync(RobotWebhookSettings settings,
        Func<string, CancellationToken, Task> send, CancellationToken cancellationToken)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { Args = [], ContentRootPath = AppContext.BaseDirectory });
        builder.Configuration.Sources.Clear();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(server =>
        {
            server.Listen(IPAddress.Parse(settings.ListenAddress), settings.Port);
            server.Limits.MaxRequestBodySize = MaxBodyBytes;
            server.Limits.MaxConcurrentConnections = 32;
        });
        var app = builder.Build();
        try
        {
            var key = Encoding.UTF8.GetBytes(settings.Secret);
            app.MapPost(Path, async context =>
            {
                var result = await ReceiveAsync(context, key, send, app.Lifetime.ApplicationStopping);
                await result.ExecuteAsync(context);
            });
            await app.StartAsync(cancellationToken).ConfigureAwait(false);
            return app;
        }
        catch
        {
            await app.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static async Task<IResult> ReceiveAsync(HttpContext context, byte[] key,
        Func<string, CancellationToken, Task> send, CancellationToken stopping)
    {
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, stopping);
        var token = lifetime.Token;
        var request = context.Request;
        bool discourse = request.Headers.TryGetValue("X-Discourse-Event-Signature", out var signature);
        if (!discourse && (!AuthenticationHeaderValue.TryParse(request.Headers.Authorization, out var auth) ||
            !auth.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase) || auth.Parameter is null ||
            !CryptographicOperations.FixedTimeEquals(key, Encoding.UTF8.GetBytes(auth.Parameter))))
            return Results.Unauthorized();

        bool isText = !discourse && string.Equals(request.ContentType?.Split(';')[0].Trim(), "text/plain", StringComparison.OrdinalIgnoreCase);
        if (!isText && !request.HasJsonContentType()) return Results.StatusCode(415);
        if (request.ContentLength > MaxBodyBytes) return Results.StatusCode(413);
        using var buffer = new MemoryStream();
        await request.Body.CopyToAsync(buffer, token).ConfigureAwait(false);
        var body = buffer.GetBuffer().AsMemory(0, (int)buffer.Length);
        if (discourse)
        {
            var expected = "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(key, body.Span));
            if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expected), Encoding.ASCII.GetBytes(signature.ToString())))
                return Results.Unauthorized();
        }

        string? message;
        if (isText) message = Encoding.UTF8.GetString(body.Span);
        else
        {
            try
            {
                using var document = JsonDocument.Parse(body);
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object) return Results.BadRequest();
                message = discourse ? FormatDiscourse(root, request.Headers["X-Discourse-Event"].ToString(),
                    request.Headers["X-Discourse-Instance"].ToString()) : Field(root, "text") ?? Field(root, "message");
            }
            catch (JsonException) { return Results.BadRequest(); }
        }
        if (!discourse && message != null) message = RobotOneBotMessageBuilder.PlainText(Clip(message, MaxMessageLength));
        if (string.IsNullOrWhiteSpace(message)) return Results.BadRequest();
        try
        {
            await send(Clip(message.Trim(), MaxMessageLength), token).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (Exception) when (!token.IsCancellationRequested) { return Results.StatusCode(503); }
    }

    private static string? FormatDiscourse(JsonElement root, string eventName, string instance)
    {
        bool isPost = root.TryGetProperty("post", out var item);
        if (!isPost && !root.TryGetProperty("topic", out item))
            return string.IsNullOrWhiteSpace(eventName) ? null : $"💬 Discourse · {eventName}";
        if (item.ValueKind != JsonValueKind.Object) return null;
        var eventLabel = eventName switch
        {
            "topic_created" => "📝 Discourse 新话题",
            "post_created" => "💬 Discourse 新回复",
            "topic_edited" => "✏️ Discourse 话题更新",
            _ => string.IsNullOrWhiteSpace(eventName) ? "💬 Discourse" : $"💬 Discourse · {eventName}"
        };
        var lines = new List<string> { eventLabel };
        bool isDestroyed = eventName is "topic_destroyed" or "post_destroyed";
        var title = isDestroyed ? null : Field(item, isPost ? "topic_title" : "title");
        if (title != null) lines.Add(Excerpt(title, 320));
        if (Field(item, "username") is { } username) lines.Add($"👤 {Clip(username, 100)}");
        if (!isDestroyed && Field(item, "raw") is { } excerpt)
            lines.Add(Excerpt(excerpt, 240));
        if (Uri.TryCreate(instance, UriKind.Absolute, out var site) && site.Scheme is "https" or "http" &&
            item.TryGetProperty(isPost ? "topic_id" : "id", out var id) && id.ValueKind == JsonValueKind.Number &&
            id.TryGetInt64(out var topicId) && topicId > 0)
        {
            var slug = Field(item, isPost ? "topic_slug" : "slug");
            var topicPath = string.IsNullOrWhiteSpace(slug) || slug == "-"
                ? $"/t/{topicId}"
                : $"/t/{Uri.EscapeDataString(slug)}/{topicId}";
            var url = $"{site.GetLeftPart(UriPartial.Path).TrimEnd('/')}{topicPath}";
            if (isPost && item.TryGetProperty("post_number", out var number) && number.ValueKind == JsonValueKind.Number &&
                number.TryGetInt32(out var postNumber) && postNumber > 0) url += $"/{postNumber}";
            lines.Add(url);
        }
        return string.Join("\n", lines);
    }

    private static string? Field(JsonElement obj, string name) =>
        obj.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string Excerpt(string text, int length)
    {
        var plain = RobotOneBotMessageBuilder.PlainText(Clip(text, MaxMessageLength));
        return Clip(string.Join(' ', plain.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)), length);
    }

    private static string Clip(string text, int max) => text.Length <= max ? text :
        text[..(char.IsHighSurrogate(text[max - 2]) ? max - 2 : max - 1)] + "…";
}
