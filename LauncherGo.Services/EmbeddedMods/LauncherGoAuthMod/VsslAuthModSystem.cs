using Vintagestory.API.Common;
using Vintagestory.API.Config;
using VsslAuth.Network;

namespace VsslAuth;

public sealed class VsslAuthModSystem : ModSystem
{
    public const string ChannelName = "serverauth.auth";
    public const string LogPrefix = "[SERVER-AUTH]";

    internal static string Text(string chinese, string english) =>
        Lang.CurrentLocale?.StartsWith("zh", StringComparison.OrdinalIgnoreCase) == true ? chinese : english;

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel(ChannelName)
            .RegisterMessageType<AuthChallengePacket>()
            .RegisterMessageType<AuthMethodPacket>()
            .RegisterMessageType<AuthStatePacket>();
    }
}
