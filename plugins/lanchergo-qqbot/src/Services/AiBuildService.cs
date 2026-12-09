using System.Globalization;
using System.Text.RegularExpressions;
using System.Text.Json.Nodes;
using LauncherGo.QQBot.Configuration;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.QQBot.Services;

internal sealed class AiBuildService(string dataDirectory)
{
    private static readonly SemaphoreSlim GenerationGate = new(1, 1);
    private static readonly Regex VersionPattern = new(@"^1\.(?:22|23)\.\d+(?:-(?:rc|pre)\.\d+)?$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private readonly AiBuildCredits _credits = new(dataDirectory);
    private readonly AiBuildGenerator _generator = new();

    public int Balance(long qq) => _credits.Balance(qq);

    public bool Redeem(long qq, string code) => _credits.Redeem(qq, code);

    public IReadOnlyList<AiBuildCredits.Account> Accounts() => _credits.Accounts();

    public IReadOnlyList<AiBuildCredits.CreditCode> Codes() => _credits.Codes();

    public void SetBalance(long qq, int balance) => _credits.SetBalance(qq, balance);

    public void AddCodes(IReadOnlyList<(string Code, int Credits)> codes) => _credits.AddCodes(codes);

    public async Task HandleAsync(
        RobotSettings settings, Vs2QQProcessService.Vs2QQOneBotClient oneBot,
        JsonObject message, string arguments, CancellationToken cancellationToken)
    {
        var userId = Vs2QQProcessService.ReadPositiveId(message, "user_id");
        if (userId <= 0 || Vs2QQProcessService.ReadPositiveId(message, "group_id") > 0)
        {
            await SendReply(oneBot, userId, "请私聊机器人使用 /buildprint。");
            return;
        }
        var parts = arguments.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length > 0 && parts[0].Equals("code", StringComparison.OrdinalIgnoreCase))
        {
            var reply = parts.Length < 2 ? "用法：/buildprint code <兑换码>" :
                _credits.Redeem(userId, parts[1]) ? $"积分兑换成功，当前余额 {_credits.Balance(userId)}。" : "兑换码无效或已被使用。";
            await SendReply(oneBot, userId, reply);
            return;
        }
        if (!settings.AiBuildEnabled)
        {
            await SendReply(oneBot, userId, "AI 建筑功能已关闭，请联系机器人管理员。");
            return;
        }
        if (!TryParseArguments(arguments, out var detail, out var version, out var prompt))
        {
            await SendReply(oneBot, userId, "用法：/buildprint <质量1-10> <游戏版本号> <提示词>\n例如：/buildprint <10> <1.22.7> <生成一个中世纪茅厕>");
            return;
        }
        if (!VersionPattern.IsMatch(version))
        {
            await SendReply(oneBot, userId, "游戏版本格式无效。可选正式版 1.22.x、1.23.x，以及 1.23.0-pre.1 至 pre.3。");
            return;
        }
        if (!AiBuildGenerator.SupportsVersion(version))
        {
            await SendReply(oneBot, userId, "扩展没有内置此游戏版本的原版注册表。请在扩展设置中查看当前支持的版本。");
            return;
        }
        var aiSettings = settings.Ai ?? new RobotAiSettings();
        if (string.IsNullOrWhiteSpace(aiSettings.BaseUrl) || string.IsNullOrWhiteSpace(aiSettings.Model))
        {
            await SendReply(oneBot, userId, "AI 服务尚未配置。请在 QQ Bot 扩展设置中配置 AI 地址和模型。");
            return;
        }
        var messageId = Vs2QQProcessService.ReadMessageId(message);
        if (string.IsNullOrWhiteSpace(messageId))
        {
            await SendReply(oneBot, userId, "OneBot 未提供消息 ID，无法安全处理积分请求，请重试。");
            return;
        }
        int balance = _credits.Balance(userId);
        var requestId = userId.ToString(CultureInfo.InvariantCulture) + ":" + messageId;
        if (!_credits.TryCharge(userId, requestId))
        {
            await SendReply(oneBot, userId, balance == 0 ? "AI 建筑积分不足。请私聊发送 /buildprint code <兑换码> 兑换积分。" : "这条指令已处理，或当前积分不足。请稍后查询余额。");
            return;
        }

        string? tempPath = null;
        bool uploaded = false;
        bool gateHeld = false;
        try
        {
            if (!await GenerationGate.WaitAsync(0, cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("AI 建筑正在处理另一个生成请求，请稍后重试。");
            gateHeld = true;
            await SendReply(oneBot, userId, $"已受理 AI 建筑生成，消耗 1 积分。当前余额 {balance - 1}。蓝图完成后会发送 ZIP 文件。");
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromMinutes(12));
            (byte[] archive, string usage, string name) result;
            try { result = await _generator.GenerateAsync(aiSettings, detail, version, prompt, timeout.Token).ConfigureAwait(false); }
            finally { GenerationGate.Release(); gateHeld = false; }
            Directory.CreateDirectory(Path.Combine(dataDirectory, "aibuild-temp"));
            tempPath = Path.Combine(dataDirectory, "aibuild-temp", Guid.NewGuid().ToString("N") + ".zip");
            await File.WriteAllBytesAsync(tempPath, result.archive, cancellationToken).ConfigureAwait(false);
            await oneBot.UploadPrivateFileAsync(userId, tempPath, SafeFileName(result.name) + "-AI蓝图.zip", cancellationToken).ConfigureAwait(false);
            uploaded = true;
            await SendReply(oneBot, userId, $"蓝图 ZIP 已发送。{result.usage} · 积分余额 {balance - 1}。解压后打开 preview/index.html，选择 preview/blueprint.json，并可加载本机游戏资源目录预览。");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            if (gateHeld) GenerationGate.Release();
            if (!uploaded) _credits.Refund(userId, requestId);
        }
        catch (Exception ex)
        {
            if (gateHeld) GenerationGate.Release();
            if (!uploaded)
            {
                _credits.Refund(userId, requestId);
                await SendReply(oneBot, userId, $"AI 蓝图生成或发送失败，本次未扣积分。{SafeError(ex.Message)}");
            }
        }
        finally
        {
            if (tempPath is not null) try { File.Delete(tempPath); } catch { }
        }
    }

    internal static bool TryParseArguments(string value, out int detail, out string version, out string prompt)
    {
        detail = 0;
        version = "";
        prompt = "";
        var parts = value.Trim().Split(' ', 3, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 3) return false;
        string first = parts[0].Trim('<', '>', ' ');
        version = parts[1].Trim('<', '>', ' ');
        prompt = parts[2].Trim();
        if (prompt.Length >= 2 && prompt[0] == '<' && prompt[^1] == '>') prompt = prompt[1..^1].Trim();
        return int.TryParse(first, NumberStyles.None, CultureInfo.InvariantCulture, out detail) && detail is >= 1 and <= 10 &&
               prompt.Length is >= 1 and <= 2000;
    }

    private static async Task SendReply(Vs2QQProcessService.Vs2QQOneBotClient oneBot, long user, string text)
    {
        if (user > 0) await oneBot.SendPrivateMsgAsync(user, text, CancellationToken.None).ConfigureAwait(false);
    }

    private static string SafeError(string value) => value.Length > 300 ? value[..300] : value;

    private static string SafeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var name = new string(value.Where(character => !invalid.Contains(character) && !char.IsControl(character)).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(name) ? "VintageStory" : name.Length > 80 ? name[..80] : name;
    }
}
