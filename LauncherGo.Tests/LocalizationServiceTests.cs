using System.Globalization;
using System.Collections;
using System.Resources;
using System.Text.RegularExpressions;
using LauncherGo.Abstractions.Services.I18n;
using LauncherGo.Services;
using LauncherGo.Ui.Services.I18n;
using Xunit;

namespace LauncherGo.Tests;

[Collection("Localization")]
public sealed class LocalizationServiceTests
{
    [Fact]
    public void UsesCultureSpecificSatelliteResource()
    {
        using var cultureScope = new CultureScope();
        var service = new LocalizationService();

        Assert.True(service.SetLanguage("zh-CN"));
        Assert.Equal("语言", service["LanguageButtonText"]);
        Assert.Equal("语言", service.Resolve("语言", "Language"));

        Assert.True(service.SetLanguage("en-US"));
        Assert.Equal("Language", service["LanguageButtonText"]);
        Assert.Equal("Language", service.Resolve("语言", "Language"));
    }

    [Fact]
    public void PublishesOneCommittedChangeAndRejectsInvalidCulture()
    {
        using var cultureScope = new CultureScope();
        var service = new LocalizationService();
        service.SetLanguage("en-US");
        var changes = new List<string>();
        service.LanguageChanged += (_, args) => changes.Add(args.NewCulture.Name);

        Assert.True(service.SetLanguage("zh-CN"));
        Assert.False(service.SetLanguage("not-a-culture"));
        Assert.True(service.SetLanguage("zh-CN"));

        Assert.Single(changes);
        Assert.Equal("zh-CN", changes[0]);
        Assert.Equal("zh-CN", service.CurrentCulture.Name);
    }

    [Theory]
    [InlineData("ru-RU", "Язык")]
    [InlineData("de-DE", "Sprache")]
    [InlineData("fr-FR", "Langue")]
    [InlineData("es-ES", "Idioma")]
    [InlineData("pl-PL", "Język")]
    [InlineData("pt-BR", "Idioma")]
    public void SupportsAdditionalLauncherLanguages(string languageCode, string expectedLanguageLabel)
    {
        using var cultureScope = new CultureScope();
        var service = new LocalizationService();

        Assert.True(service.SetLanguage(languageCode));
        Assert.Equal(languageCode, service.CurrentCulture.Name);
        Assert.Equal(expectedLanguageLabel, service.Resolve("语言", "Language"));
        Assert.Equal(expectedLanguageLabel, service["LanguageButtonText"]);
    }

    [Fact]
    public void UsesTranslatedResourceForAdditionalCulture()
    {
        using var cultureScope = new CultureScope();
        var service = new LocalizationService();

        Assert.True(service.SetLanguage("fr-FR"));
        Assert.Equal("Informations sur le projet", service["AboutProjectInfoTitle"]);
    }

    [Fact]
    public void UsesNativeNamesInLanguageSelector()
    {
        Assert.Equal(
            ["中文（简体）", "English", "Русский", "Deutsch", "Français", "Español", "Polski", "Português (Brasil)"],
            SupportedLanguages.All.Select(language => language.NativeName));
    }

    [Theory]
    [InlineData("LauncherGo.Ui.Assets.I18n.Resources", typeof(LocalizationService))]
    [InlineData("LauncherGo.Services.I18n.Messages", typeof(LauncherPreferencesService))]
    public void EveryLanguageContainsTheSameKeysAndFormatArguments(string resourceName, Type owner)
    {
        var resources = new ResourceManager(resourceName, owner.Assembly);
        Dictionary<string, string> Read(CultureInfo culture) =>
            resources.GetResourceSet(culture, true, false)!.Cast<DictionaryEntry>()
                .ToDictionary(item => (string)item.Key, item => (string)item.Value!);
        var english = Read(CultureInfo.InvariantCulture);
        static string[] Arguments(string text) =>
            Regex.Matches(text, @"\{\d+(?:[^{}]*)\}").Select(m => m.Value).Order(StringComparer.Ordinal).ToArray();

        foreach (var language in SupportedLanguages.All)
        {
            var culture = CultureInfo.GetCultureInfo(language.Code == "zh-CN" ? "zh-Hans" : language.Code);
            var translated = Read(culture);
            Assert.Equal(english.Keys.Order(StringComparer.Ordinal), translated.Keys.Order(StringComparer.Ordinal));
            foreach (var (key, original) in english)
            {
                var value = translated[key];
                Assert.False(string.IsNullOrWhiteSpace(value), $"{culture.Name} {key}");
                Assert.DoesNotContain("▁", value);
                var arguments = Arguments(original);
                Assert.True(arguments.SequenceEqual(Arguments(value)), $"{culture.Name} {key} format arguments");
                foreach (Match command in Regex.Matches(original, @"(?<![\w/])/[a-z]+\b"))
                    Assert.Contains(command.Value, value, StringComparison.Ordinal);
                if (arguments.Length > 0)
                    Assert.NotNull(System.Text.CompositeFormat.Parse(value));
            }
        }
    }

    [Theory]
    [InlineData("zh-CN", "无障碍", "基础信息")]
    [InlineData("en-US", "Accessibility", "Basic information")]
    [InlineData("de-DE", "Barrierefreiheit", "Grundinformationen")]
    [InlineData("fr-FR", "Accessibilité", "Informations générales")]
    [InlineData("es-ES", "Accesibilidad", "Información básica")]
    [InlineData("pt-BR", "Acessibilidade", "Informações básicas")]
    [InlineData("pl-PL", "Dostępność", "Informacje podstawowe")]
    [InlineData("ru-RU", "Специальные возможности", "Основные сведения")]
    public void LocalizesNewAndLegacyViews(string culture, string accessibility, string basicInfo)
    {
        using var scope = new CultureScope();
        var language = new LocalizationService();
        language.SetLanguage(culture);
        Assert.Equal(accessibility, language["ShellAccessibility"]);
        Assert.Equal(basicInfo, language.Resolve("基础信息", "Basic information"));
    }

    private sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo _current = CultureInfo.CurrentCulture;
        private readonly CultureInfo _currentUi = CultureInfo.CurrentUICulture;
        private readonly CultureInfo _default = CultureInfo.DefaultThreadCurrentCulture ?? CultureInfo.InvariantCulture;
        private readonly CultureInfo _defaultUi = CultureInfo.DefaultThreadCurrentUICulture ?? CultureInfo.InvariantCulture;

        public void Dispose()
        {
            CultureInfo.CurrentCulture = _current;
            CultureInfo.CurrentUICulture = _currentUi;
            CultureInfo.DefaultThreadCurrentCulture = _default;
            CultureInfo.DefaultThreadCurrentUICulture = _defaultUi;
        }
    }
}

[CollectionDefinition("Localization", DisableParallelization = true)]
public sealed class LocalizationCollectionDefinition
{
}
