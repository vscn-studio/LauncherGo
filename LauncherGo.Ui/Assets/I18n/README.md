# Translating LauncherGo

LauncherGo ships Simplified Chinese, English, Russian, German, French, Spanish, Polish and Brazilian Portuguese. The general settings page lists each language by its native name. Applying a language updates the open launcher, its controls and tray menu. The application stores the selection for the next launch.

## Resource files

This directory contains the interface strings for the shell, instance and version pages, settings, reports and bundled extensions. Service errors use the same cultures in `LauncherGo.Services/I18n/Messages*.resx`. Both catalogs have an invariant English file and one file per supported language. Simplified Chinese uses the `zh-hans` file for the `zh-CN` selection. The other filenames match the lowercase culture codes in `SupportedLanguages.All`.

## Adding a string

1. Choose a stable, feature-specific PascalCase key. Add it to the invariant file and every language file.
2. Request a key from `ILocalizationService` and pass values to `Format`. Older views and bundled extensions can call `Resolve(chinese, english)` or `ExtensionLayout.L(chinese, english)`. Both source strings must match the values under the same resource key, including whitespace.
3. Translate the whole sentence. Preserve line breaks, commands, URLs and format arguments such as `{0}` and `{1:0.00}`. Arguments can change position. Supply paths, instance names and other runtime data after looking up the template.
4. Give icon-only controls a localized automation name. For editable controls, use the same wording in the visible label and its accessible name.

Game and mod packages can provide their own world rule names, choices and descriptions in `assets/<domain>/lang`. The configuration editor looks up the active language in those files and falls back to the packaged launcher text or the source label.

## Checking changes

Run `dotnet test LauncherGo.Tests/LauncherGo.Tests.csproj --filter FullyQualifiedName~LocalizationServiceTests`. These tests inspect the compiled satellite resources, check key and format-argument parity, and exercise live culture changes and representative labels. Review each changed screen in context, especially short action verbs and clipped labels. The German, French, Spanish, Polish, Portuguese and Russian catalogs include machine-assisted translations. Native-speaker corrections are welcome.
