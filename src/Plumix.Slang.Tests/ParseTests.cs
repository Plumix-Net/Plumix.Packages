// Ported from slang 4.19.0: test/unit/api/singleton_test.dart
// and slang_flutter 4.19.0: test/unit/resolve_locale_list_test.dart

using System.Globalization;
using Plumix.Widgets;
using Xunit;

namespace Plumix.Slang.Tests;

public sealed class ParseTests
{
    [Fact]
    public void Parts_MatchExactly() => Assert.Equal("de-DE", Parts<Germans>("de", null, "DE"));

    [Fact]
    public void Parts_MatchTheOnlyLocaleOfTheLanguage() => Assert.Equal("de-DE", Parts<Mixed>("de", null, "CH"));

    [Fact]
    public void Parts_MatchTheFirstOfTheLanguageWithoutACountry()
        => Assert.Equal("zh-CN", Parts<Chinese>("zh", "Hans", null));

    [Fact]
    public void Parts_MatchTheFirstOfTheLanguageForAnUnknownCountry()
        => Assert.Equal("de-DE", Parts<TwoGermans>("de", null, "CH"));

    [Fact]
    public void Parts_MatchTheCountryForAnUnknownLanguage() => Assert.Equal("nl-BE", Parts<Mixed>("fr", null, "BE"));

    [Fact]
    public void Parts_MatchLanguageAndCountry() => Assert.Equal("zh-TW", Parts<Chinese>("zh", "Hant", "TW"));

    [Fact]
    public void Parts_FallBackToTheBaseLocale() => Assert.Equal("es-ES", Parts<Mixed>("fr", null, "FR"));

    // Dart compares null with null here too, and takes the first locale without a country rather than the base one.
    [Fact]
    public void Parts_UnknownLanguageWithoutACountryMatchesALocaleWithoutOne()
        => Assert.Equal("de", Parts<BaseWithCountry>("fr", null, null));

    [Theory]
    [InlineData("en-US", "en-US")]
    [InlineData("en-IN", "en-IN")]
    [InlineData("en_US", "en-US")]
    [InlineData("zh-Hant-TW", "zh-Hant-TW")]
    [InlineData("zh_Hant_TW", "zh-Hant-TW")]
    [InlineData("en", "en-GB")]
    [InlineData("fr-FR", "zh-MY")]
    [InlineData("", "zh-MY")]
    [InlineData("not a locale", "zh-MY")]
    [InlineData("en-us", "en-US")]
    public void Parse_ReadsALocaleName(string rawLocale, string expected)
        => Assert.Equal(expected, LocaleSettings<Fake<Many>>.Parse(rawLocale).Name);

    [Theory]
    [InlineData("de-DE", "de")]
    [InlineData("fr,de,en", "de")]
    [InlineData("en-GB,de-DE", "en")]
    [InlineData("fr", "en")]
    [InlineData("", "en")]
    public void ResolveLocaleList_TakesTheFirstActualMatch(string preferred, string expected)
    {
        Locale[] locales =
        [
            .. preferred.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(static name => name.Split('-'))
                .Select(static parts => new Locale(parts[0], parts.ElementAtOrDefault(1))),
        ];

        Assert.Equal(expected, LocaleSettings<Fake<EnglishUsGerman>>.ResolveLocaleList(locales).Name);
    }

    [Fact]
    public void Resolve_TheInvariantCultureIsTheBaseOne()
        => Assert.Equal("es-ES", LocaleSettings<Fake<Mixed>>.Resolve(CultureInfo.InvariantCulture).Name);

    [Fact]
    public void IsSupported_MatchesExactNamesOnly()
    {
        Assert.True(LocaleSettings<Fake<Mixed>>.IsSupported(new CultureInfo("de-DE")));
        Assert.False(LocaleSettings<Fake<Mixed>>.IsSupported(new CultureInfo("de")));
    }

    [Fact]
    public void SupportedLocales_ArePlumixLocales()
    {
        Assert.Equal(
            [
                new Locale("en", "GB"),
                new Locale("en", "IN"),
                new Locale("en", "US"),
                new Locale("zh", "CN"),
                new Locale("zh", "MY"),
                new Locale("zh", "TW", "Hant"),
            ],
            LocaleSettings<Fake<Many>>.SupportedLocales);
        Assert.Equal(Many.Names, LocaleSettings<Fake<Many>>.SupportedLocalesRaw);
    }

    private static string Parts<TCultures>(string language, string? script, string? country)
        where TCultures : ICultures
        => LocaleSettings<Fake<TCultures>>.ParseLocaleParts(language, script, country).Name;

    private sealed class Germans : ICultures
    {
        public static string[] Names => ["es-ES", "de-AU", "de-DE", "de-CH"];
    }

    private sealed class TwoGermans : ICultures
    {
        public static string[] Names => ["de-DE", "de-AU"];
    }

    private sealed class Mixed : ICultures
    {
        public static string[] Names => ["nl-BE", "es-ES", "de-DE", "zh-CN", "zh-HK"];

        public static string Base => "es-ES";
    }

    private sealed class Chinese : ICultures
    {
        public static string[] Names => ["es-ES", "zh-CN", "zh-TW", "zh-HK"];
    }

    private sealed class BaseWithCountry : ICultures
    {
        public static string[] Names => ["en-US", "de"];
    }

    private sealed class EnglishUsGerman : ICultures
    {
        public static string[] Names => ["en", "en-US", "de"];
    }

    private sealed class Many : ICultures
    {
        public static string[] Names => ["en-GB", "en-IN", "en-US", "zh-CN", "zh-MY", "zh-Hant-TW"];

        public static string Base => "zh-MY";
    }
}
