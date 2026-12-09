using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using LauncherGo.QQBot.Configuration;
using LauncherGo.QQBot.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class QQBotWebhookTests
{
    [Fact]
    public void EnabledEndpointRequiresSecretAndLinkedGroup()
    {
        var settings = new RobotWebhookSettings();
        Assert.Null(RobotWebhook.Validate(settings, []));
        settings.Enabled = true;
        settings.GroupId = 42;
        Assert.NotNull(RobotWebhook.Validate(settings, [42]));
        settings.Secret = "test";
        Assert.NotNull(RobotWebhook.Validate(settings, [21]));
        Assert.Null(RobotWebhook.Validate(settings, [42]));
    }

    [Fact]
    public async Task PostAuthenticatesRawDiscourseBodyAndReportsDeliveryResult()
    {
        const string secret = "webhook-test-secret";
        const string post = """{"post":{"topic_title":"接龙","topic_id":71,"post_number":2,"username":"Sam","raw":"新的回复"}}""";
        var messages = new List<string>();
        await using var app = await RobotWebhook.StartAsync(new() { Port = 0, Secret = secret }, (text, _) =>
        {
            if (text == "offline") throw new InvalidOperationException();
            messages.Add(text);
            return Task.CompletedTask;
        }, default);
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
            async Task<HttpStatusCode> Post(string body, string? signature = null, bool bearer = false, string media = "application/json")
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, RobotWebhook.Path)
                {
                    Content = new StringContent(body, Encoding.UTF8, media)
                };
                if (bearer) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secret);
                request.Headers.ExpectContinue = true;
                if (signature != null)
                {
                    request.Headers.Add("X-Discourse-Event-Signature", signature);
                    request.Headers.Add("X-Discourse-Event", "post_created");
                    request.Headers.Add("X-Discourse-Instance", "https://forum.example");
                }
                using var response = await client.SendAsync(request);
                return response.StatusCode;
            }
            var signature = "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(post)));
            Assert.Equal(HttpStatusCode.Unauthorized, await Post(post));
            Assert.Equal(HttpStatusCode.Unauthorized, await Post(post + " ", signature));
            Assert.Equal(HttpStatusCode.BadRequest, await Post("{", bearer: true));
            Assert.Equal(HttpStatusCode.RequestEntityTooLarge, await Post(new string('a', 1024 * 1024 + 1), bearer: true, media: "text/plain"));
            Assert.Equal(HttpStatusCode.NoContent, await Post(post, signature));
            Assert.Equal(HttpStatusCode.NoContent, await Post("""{"text":"通知","group_id":999}""", bearer: true));
            Assert.Equal(HttpStatusCode.NoContent, await Post("维护结束", bearer: true, media: "text/plain"));
            Assert.Equal(HttpStatusCode.ServiceUnavailable, await Post("offline", bearer: true, media: "text/plain"));
            Assert.Equal(["Discourse · post_created\n接龙\nSam\n新的回复\nhttps://forum.example/t/-/71/2", "通知", "维护结束"], messages);
        }
        finally { await app.StopAsync(); }
    }
}
