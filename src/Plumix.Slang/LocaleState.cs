// Dart parity source (reference): pub.dev/packages/slang 4.19.0 (src/api/state.dart)

using System.Globalization;
using Plumix.Widgets;

namespace Plumix.Slang;

/// <summary>
/// The locale of the app, one for all generated classes: an app and its packages switch together. Dart's
/// <c>GlobalLocaleState</c>.
/// </summary>
/// <remarks>
/// Kept apart from <see cref="CultureInfo.CurrentUICulture"/>, which belongs to the async flow that set it: a switch
/// made after an <c>await</c> would be undone when the method returns.
/// </remarks>
internal static class LocaleState
{
    private static CultureInfo? _culture;

    /// <summary>Raised on every switch, also to the same culture, for the providers.</summary>
    public static event Action? Switched;

    /// <summary>Raised when the culture has changed, for the locale streams.</summary>
    public static event Action<CultureInfo>? Changed;

    /// <summary>The culture set last; until then the ambient one.</summary>
    public static CultureInfo Culture => _culture ?? CultureInfo.CurrentUICulture;

    public static void Set(CultureInfo culture)
    {
        bool isChanged = !culture.Equals(_culture);
        _culture = culture;
        if (isChanged)
        {
            Changed?.Invoke(culture);
        }

        Switched?.Invoke();
    }

    /// <summary>
    /// The language, script and country of a culture. Not <see cref="Locale.FromCultureInfo"/>: in Plumix 3.47.0 it
    /// loses a country spelled like the language, as in <c>de-DE</c>.
    /// </summary>
    public static Locale ToLocale(CultureInfo culture)
    {
        string[] parts = culture.Name.Split('-');
        string[] subtags = parts[1..];
        return new Locale(
            parts[0],
            subtags.FirstOrDefault(static part => part.Length is 2 or 3),
            subtags.FirstOrDefault(static part => part.Length == 4 && char.IsAsciiLetter(part[0])));
    }
}
