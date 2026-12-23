using ProtoBuf;

namespace VsslAuth.Network;

[ProtoContract]
public sealed class AuthChallengePacket
{
    [ProtoMember(1)] public string ChallengeId { get; set; } = string.Empty;
    [ProtoMember(2)] public string AuthUrl { get; set; } = string.Empty;
    [ProtoMember(3)] public string Mode { get; set; } = string.Empty;
    [ProtoMember(4)] public string Message { get; set; } = string.Empty;
    [ProtoMember(5)] public bool AllowsDiscourse { get; set; }
    [ProtoMember(6)] public bool AllowsOAuth2 { get; set; }
    [ProtoMember(7)] public bool AllowsOfficial { get; set; }
}

[ProtoContract]
public sealed class AuthMethodPacket
{
    [ProtoMember(1)] public string ChallengeId { get; set; } = string.Empty;
    [ProtoMember(2)] public string Method { get; set; } = string.Empty;
    [ProtoMember(3)] public string Password { get; set; } = string.Empty;
    [ProtoMember(4)] public string ConfirmPassword { get; set; } = string.Empty;
}
