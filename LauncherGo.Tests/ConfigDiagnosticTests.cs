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
}
