# Plumix.Slang

[![NuGet](https://img.shields.io/nuget/v/Plumix.Slang)](https://www.nuget.org/packages/Plumix.Slang)

Type-safe translations in the widget tree of [Plumix](https://github.com/Plumix-Net/Plumix): a port of Flutter's
[slang_flutter](https://pub.dev/packages/slang_flutter) on top of the
[Slang.Net](https://www.nuget.org/packages/Slang.Net) source generator. A switch of the locale rebuilds the widgets that
read translations.

## Installation

```bash
dotnet add package Plumix.Slang --prerelease
dotnet add package Slang.Net
```

## Usage

### 1. Connect the generated class

```csharp
using System.ComponentModel;
using Plumix.Slang;
using Slang;

[Translations(InputFileName = "strings")]
public partial class Strings : ITranslations<Strings>
{
    static Strings ITranslations<Strings>.CurrentTranslations => Instance.Root;
    static INotifyPropertyChanged ITranslations<Strings>.ChangeSource => Instance;
}
```

The other members of the interface are generated. There is no reflection, so trimming and AOT are safe.

### 2. Wrap the app

```csharp
LocaleSettings<Strings>.UseDeviceLocale();

new TranslationProvider<Strings>(child: new MyApp())
```

An app widget takes its locale from the provider:

```csharp
new MaterialApp(
    locale: TranslationProvider<Strings>.Of(context).Locale,
    supportedLocales: LocaleSettings<Strings>.SupportedLocales,
    home: new HomePage())
```

### 3. Read translations

```csharp
public override Widget Build(BuildContext context)
{
    Strings t = Translations<Strings>.Of(context); // or context.Translations<Strings>()

    return new Text(t.App.Title);
}
```

In event handlers `Translations<Strings>.ReadOf(context)` reads without subscribing. `Strings.Instance.Root` still works,
but nothing is rebuilt.

### 4. Switch the locale

```csharp
LocaleSettings<Strings>.SetLocaleRaw("de");
LocaleSettings<Strings>.SetLocale(new CultureInfo("en-US"));
LocaleSettings<Strings>.UseDeviceLocale();
```

After `UseDeviceLocale` the app also follows later changes of the device's languages, until a locale is set explicitly
(`listenToDeviceLocale: null` keeps following). Call these methods on the UI thread.

An unsupported locale is replaced by the closest supported one: the only one of its language, else the one of its
language and country, else the first of its language, else the first of its country, else the base locale. `Parse`,
`Resolve`, `ResolveLocaleList` and `FindDeviceLocale` do the same without switching.

Numbers and dates keep the format of the system; pass `uiOnly: false` to switch `CultureInfo.CurrentCulture` as well.

The locale is shared by all generated classes: when a package has its own translations and `TranslationProvider`, it
switches with the app. `LocaleSettings<T>.LocaleStream` reports switches outside of the widget tree.

## Differences from Dart

- This package is the widget layer and the locale settings. What slang's generator does (plurals, contexts, linked
  translations) is up to Slang.Net. Translation overrides, plural resolvers set at run time and rich text (`TextSpan`)
  are not available because Slang.Net has nothing to build them on.
- Locales are `CultureInfo`, as in Slang.Net, instead of a generated `AppLocale` enum; `SupportedLocales` and
  `TranslationScope<T>.Locale` give Plumix's `Locale`.
- `t` and `context.t` are `LocaleSettings<T>.CurrentTranslations` and `context.Translations<T>()`: an extension cannot
  know the generated class.
- There are no `...Sync` methods and no `loadLocale`: all translations are compiled in, so nothing is loaded.
- Before the first switch the locale is `CultureInfo.CurrentUICulture`, not the base locale.

## See also

- [Plumix](https://github.com/Plumix-Net/Plumix), the framework
- [Slang.Net](https://www.nuget.org/packages/Slang.Net), the source generator
