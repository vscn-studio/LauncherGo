using System.Globalization;
using System.Resources;

namespace LauncherGo.Services;

internal static class ServiceMessages
{
    private static readonly ResourceManager Resources = new("LauncherGo.Services.I18n.Messages", typeof(ServiceMessages).Assembly);

    public static string Get(string key)
    {
        var culture = CultureInfo.CurrentUICulture;
        if (culture.TwoLetterISOLanguageName == "zh") culture = CultureInfo.GetCultureInfo("zh-Hans");
        return Resources.GetString(key, culture) ?? key;
    }

    public static string Format(string key, params object?[] values) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), values);
}
