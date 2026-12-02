using LauncherGo.Ui.Controls;
using Xunit;

namespace LauncherGo.Tests;

public sealed class ConfigDiagnosticTests
{
    [Fact]
    public void JsonErrorMapsUtf8PositionToTheOriginalToken()
    {
        const string text = "{\r\n  \"中文🌍\":wrong\r\n}";
        var error = Assert.IsType<ConfigDiagnostic>(ConfigDiagnostic.Parse(text, ".json"));
        Assert.Equal("wrong", text.Substring(error.Offset, error.Length));
        Assert.NotEmpty(error.Reason);
    }

    [Fact]
    public void EndOfDocumentCanBeMarkedWithoutSelectingAPreviousCharacter()
    {
        const string text = "{\n  \"x\":";
        var error = Assert.IsType<ConfigDiagnostic>(ConfigDiagnostic.Parse(text, ".json"));
        Assert.Equal(text.Length, error.Offset);
        Assert.Equal(0, error.Length);
    }

    [Fact]
    public void XmlLineOffsetsSupportCrAndCrLf()
    {
        const string text = "<root>\r\n<a>\r</b></root>";
        var error = Assert.IsType<ConfigDiagnostic>(ConfigDiagnostic.Parse(text, ".xml"));
        Assert.Equal("b", text.Substring(error.Offset, error.Length));
    }

    [Fact]
    public void JsonCommentsAndTrailingCommasDependOnTheFileType()
    {
        const string text = "{\n// note\n\"x\": true,\n}";
        Assert.Null(ConfigDiagnostic.Parse(text, ".jsonc"));
        Assert.NotNull(ConfigDiagnostic.Parse(text, ".json"));
    }

    [Fact]
    public void TomlConfigWithAndWithoutFinalNewlineUsesTheSameSyntaxChecks()
    {
        const string valid = "bindAddr = '127.0.0.1'\nbindPort = 7070";
        const string invalid = "# 配置\n[[proxies]";
        Assert.True(ConfigDiagnostic.Supports(".toml"));
        Assert.Null(ConfigDiagnostic.Parse(valid, ".toml"));
        Assert.Null(ConfigDiagnostic.Parse(valid + "\n", ".toml"));
        var error = Assert.IsType<ConfigDiagnostic>(ConfigDiagnostic.Parse(invalid, ".toml"));
        Assert.InRange(error.Offset, invalid.IndexOf('\n') + 1, invalid.Length);
        Assert.NotEmpty(error.Reason);
    }
}
