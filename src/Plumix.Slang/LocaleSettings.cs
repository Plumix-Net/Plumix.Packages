// Dart parity source (reference): pub.dev/packages/slang 4.19.0 (src/api/singleton.dart: AppLocaleUtils and
// LocaleSettings) and pub.dev/packages/slang_flutter 4.19.0 (their Flutter extensions)

using System.Globalization;
using System.Text.RegularExpressions;
using Plumix.UI;
using Plumix.Widgets;

namespace Plumix.Slang;

/// <summary>
/// Switches the locale of the app and finds the closest one a Slang.Net generated class has. Dart's
/// <c>LocaleSettings</c> and <c>AppLocaleUtils</c>.
/// </summary>
/// <remarks>
/// <para>The locale is shared by all generated classes: a switch through one of them rebuilds what every
/// <see cref="TranslationProvider{T}"/> provides, as in Dart. Call the members that switch on the UI thread.</para>
/// <para>Dart's <c>setLocaleSync</c>, <c>loadLocale</c> and the like have no counterpart: they exist for translations
/// loaded from deferred libraries, and Slang.Net compiles all of them in.</para>
/// </remarks>
/// <typeparam name="T">The Slang.Net generated translations class.</typeparam>
public static partial class LocaleSettings<T>
    where T : class, ITranslations<T>
{
    private static bool _isUiOnlyForDevice = true;

    /// <summary>
    /// The supported culture in use. Before the first switch it follows <see cref="CultureInfo.CurrentUICulture"/>;
    /// Dart starts with the base locale. Dart's <c>currentLocale</c>.
    /// </summary>
    public static CultureInfo CurrentCulture => Resolve(LocaleState.Culture);

    /// <summary>
    /// The translations of <see cref="CurrentCulture"/>, without a widget context and without a rebuild when it
    /// changes. Dart's <c>t</c>.
    /// </summary>
    public static T CurrentTranslations => GetTranslations(CurrentCulture);

    /// <summary>Every culture the generated class has. Dart's <c>AppLocale.values</c>.</summary>
    public static IReadOnlyList<CultureInfo> SupportedCultures => T.SupportedCultures;

    /// <summary>
    /// The same as <see cref="SupportedCultures"/> for the <c>supportedLocales</c> of an app widget. Dart's
    /// <c>supportedLocales</c>.
    /// </summary>
    public static IReadOnlyList<Locale> SupportedLocales => [.. T.SupportedCultures.Select(LocaleState.ToLocale)];

    /// <summary>The names of <see cref="SupportedCultures"/>, such as <c>en-US</c>. Dart's
    /// <c>supportedLocalesRaw</c>.</summary>
    public static IReadOnlyList<string> SupportedLocalesRaw => [.. T.SupportedCultures.Select(static c => c.Name)];

    /// <summary>The culture used when nothing else matches. Dart's <c>baseLocale</c>.</summary>
    public static CultureInfo BaseCulture => T.BaseCulture;

    /// <summary>
    /// Whether the app follows the locale of the device while a <see cref="TranslationProvider{T}"/> is mounted:
    /// true after <see cref="UseDeviceLocale"/>, false after a switch to a given locale. Dart's
    /// <c>listenToDeviceLocale</c>.
    /// </summary>
    public static bool ListenToDeviceLocale { get; set; }

    /// <summary>
    /// The cultures the app switches to, resolved to those this class has. The current one is not replayed, and
    /// observers are called in place. Dart's <c>getLocaleStream</c>.
    /// </summary>
    public static IObservable<CultureInfo> LocaleStream { get; } = new CultureStream();

    /// <summary>The translations of a culture; those of the closest one when it is not supported.</summary>
    /// <param name="culture">The culture.</param>
    public static T GetTranslations(CultureInfo culture)
    {
        // The generated class looks its translations up by the ambient culture only.
        CultureInfo ambient = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = Resolve(culture);
        try
        {
            return T.CurrentTranslations;
        }
        finally
        {
            CultureInfo.CurrentUICulture = ambient;
        }
    }

    /// <summary>
    /// Switches to <paramref name="culture"/>, or to the closest one that is supported (see <see cref="Resolve"/>).
    /// Dart's <c>setLocale</c>.
    /// </summary>
    /// <param name="culture">The requested culture.</param>
    /// <param name="uiOnly">
    /// Whether to leave <see cref="CultureInfo.CurrentCulture"/>, which formats numbers and dates, alone. C#-only: Dart
    /// has no ambient culture.
    /// </param>
    /// <param name="listenToDeviceLocale">Whether to follow the device from now on; null keeps the setting.</param>
    /// <returns>The culture that is now in use.</returns>
    public static CultureInfo SetLocale(
        CultureInfo culture,
        bool uiOnly = true,
        bool? listenToDeviceLocale = false)
    {
        ArgumentNullException.ThrowIfNull(culture);
        CultureInfo resolved = Resolve(culture);
        if (listenToDeviceLocale is { } listen)
        {
            ListenToDeviceLocale = listen;
        }

        // The providers hear of it through both; the second rebuild request of a frame costs nothing.
        T.SetCulture(resolved, uiOnly);
        LocaleState.Set(resolved);
        return resolved;
    }

    /// <summary>
    /// The same as <see cref="SetLocale"/> for a locale name such as <c>en-US</c> or <c>zh_Hant_TW</c>, for example a
    /// stored setting. Dart's <c>setLocaleRaw</c>.
    /// </summary>
    /// <param name="rawLocale">The name; see <see cref="Parse"/>.</param>
    /// <param name="uiOnly">Whether to leave the formatting of numbers and dates alone.</param>
    /// <param name="listenToDeviceLocale">Whether to follow the device from now on; null keeps the setting.</param>
    /// <returns>The culture that is now in use.</returns>
    public static CultureInfo SetLocaleRaw(
        string rawLocale,
        bool uiOnly = true,
        bool? listenToDeviceLocale = false)
        => SetLocale(Parse(rawLocale), uiOnly, listenToDeviceLocale);

    /// <summary>
    /// Switches to the locale of the device, and again whenever the user changes it there while a
    /// <see cref="TranslationProvider{T}"/> is mounted. Dart's <c>useDeviceLocale</c>.
    /// </summary>
    /// <param name="uiOnly">Whether to leave the formatting of numbers and dates alone.</param>
    /// <returns>The culture that is now in use.</returns>
    public static CultureInfo UseDeviceLocale(bool uiOnly = true)
    {
        _isUiOnlyForDevice = uiOnly;
        return SetLocale(FindDeviceLocale(), uiOnly, listenToDeviceLocale: true);
    }

    /// <summary>
    /// The supported culture that suits the languages set on the device best. Until the host has reported them it goes
    /// by <see cref="CultureInfo.InstalledUICulture"/>. Dart's <c>AppLocaleUtils.findDeviceLocale</c>.
    /// </summary>
    public static CultureInfo FindDeviceLocale()
    {
        IReadOnlyList<Locale> locales = PlatformDispatcher.Instance.Locales;
        return locales.Count > 0 ? ResolveLocaleList(locales) : Resolve(CultureInfo.InstalledUICulture);
    }

    /// <summary>
    /// The supported culture for the first of the user's languages that has one; a language that would only fall back
    /// to <see cref="BaseCulture"/> is skipped. Dart's <c>resolveLocaleList</c>.
    /// </summary>
    /// <param name="preferredLocales">The languages, the most preferred first.</param>
    public static CultureInfo ResolveLocaleList(IReadOnlyList<Locale> preferredLocales)
    {
        ArgumentNullException.ThrowIfNull(preferredLocales);
        Locale baseLocale = LocaleState.ToLocale(T.BaseCulture);
        foreach (Locale locale in preferredLocales)
        {
            CultureInfo resolved = Parse(locale.ToLanguageTag());
            if (!resolved.Equals(T.BaseCulture) || locale.LanguageCode == baseLocale.LanguageCode)
            {
                return resolved;
            }
        }

        return T.BaseCulture;
    }

    /// <summary>
    /// The supported culture for a locale name, <see cref="BaseCulture"/> when it is not one. Both <c>-</c> and
    /// <c>_</c> separate its parts. Dart's <c>AppLocaleUtils.parse</c>.
    /// </summary>
    /// <param name="rawLocale">The name.</param>
    public static CultureInfo Parse(string rawLocale)
    {
        ArgumentNullException.ThrowIfNull(rawLocale);
        Match match = LocaleRegex().Match(rawLocale);
        return match.Success
            ? ParseLocaleParts(match.Groups[1].Value, Part(match.Groups[2]), Part(match.Groups[3]))
            : T.BaseCulture;

        static string? Part(Group group) => group.Success ? group.Value : null;
    }

    /// <summary>
    /// The supported culture for the parts of a locale: the exact one; else the only one of the language; else the
    /// one of the language and the country; else the first of the language; else, for an unknown language, the first
    /// of the country; else <see cref="BaseCulture"/>. Dart's <c>AppLocaleUtils.parseLocaleParts</c>.
    /// </summary>
    /// <param name="languageCode">The language, such as <c>zh</c>.</param>
    /// <param name="scriptCode">The script, such as <c>Hant</c>.</param>
    /// <param name="countryCode">The country, such as <c>TW</c>.</param>
    public static CultureInfo ParseLocaleParts(
        string languageCode,
        string? scriptCode = null,
        string? countryCode = null)
    {
        ArgumentNullException.ThrowIfNull(languageCode);
        (CultureInfo Culture, Locale Locale)[] supported =
            [.. T.SupportedCultures.Select(static culture => (culture, LocaleState.ToLocale(culture)))];
        (CultureInfo Culture, Locale Locale)[] candidates =
            [.. supported.Where(item => IsSame(item.Locale.LanguageCode, languageCode))];

        CultureInfo? exact = candidates.FirstOrDefault(
            item => IsSame(item.Locale.ScriptCode, scriptCode) && IsSame(item.Locale.CountryCode, countryCode)).Culture;
        if (exact is not null)
        {
            return exact;
        }

        CultureInfo? sameCountry = (candidates.Length == 0 ? supported : candidates)
            .FirstOrDefault(item => IsSame(item.Locale.CountryCode, countryCode)).Culture;
        return candidates.Length switch
        {
            0 => sameCountry ?? T.BaseCulture,
            1 => candidates[0].Culture,
            _ => (countryCode is null ? null : sameCountry) ?? candidates[0].Culture,
        };

        static bool IsSame(string? left, string? right)
            => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The supported culture closest to the given one; see <see cref="ParseLocaleParts"/> for the rules. Dart's
    /// <c>AppLocaleUtils.parseAppLocale</c>.
    /// </summary>
    /// <param name="culture">The requested culture.</param>
    public static CultureInfo Resolve(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        if (culture.Name.Length == 0)
        {
            return T.BaseCulture;
        }

        Locale locale = LocaleState.ToLocale(culture);
        return ParseLocaleParts(locale.LanguageCode, locale.ScriptCode, locale.CountryCode);
    }

    /// <summary>Whether the class has translations for exactly this culture. C#-only.</summary>
    /// <param name="culture">The culture to check.</param>
    public static bool IsSupported(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        return T.SupportedCultures.Contains(culture);
    }

    /// <summary>The device has other languages now.</summary>
    internal static void OnDeviceLocalesChanged(IReadOnlyList<Locale> locales)
    {
        if (ListenToDeviceLocale)
        {
            SetLocale(ResolveLocaleList(locales), _isUiOnlyForDevice, listenToDeviceLocale: true);
        }
    }

    // Dart's RegexUtils.localeRegex without its wildcards, which only file names have.
    [GeneratedRegex("^([a-z]{2,3})(?:[_-]([a-z]{4}))?(?:[_-]([a-z]{2}|[0-9]{3}))?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LocaleRegex();

    private sealed class CultureStream : IObservable<CultureInfo>
    {
        public IDisposable Subscribe(IObserver<CultureInfo> observer)
        {
            ArgumentNullException.ThrowIfNull(observer);
            Action<CultureInfo> onChanged = culture => observer.OnNext(Resolve(culture));
            LocaleState.Changed += onChanged;
            return new Subscription(onChanged);
        }

        private sealed class Subscription(Action<CultureInfo> onChanged) : IDisposable
        {
            public void Dispose() => LocaleState.Changed -= onChanged;
        }
    }
}
