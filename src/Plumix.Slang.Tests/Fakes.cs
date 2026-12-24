using System.ComponentModel;
using System.Globalization;

namespace Plumix.Slang.Tests;

/// <summary>The cultures of a <see cref="Fake{TCultures}"/>, the base one first unless it says otherwise.</summary>
internal interface ICultures
{
    static abstract string[] Names { get; }

    static virtual string? Base => null;
}

/// <summary>What Slang.Net generates, with the culture as the only translation.</summary>
internal sealed class Fake<TCultures> : ITranslations<Fake<TCultures>>
    where TCultures : ICultures
{
    private static readonly Dictionary<CultureInfo, Fake<TCultures>> All = TCultures.Names
        .ToDictionary(static name => new CultureInfo(name), static name => new Fake<TCultures>(name));

    private static readonly Source Instance = new();

    private Fake(string title) => Title = title;

    public string Title { get; }

    // The lookup of the generated Instance.Root.
    public static Fake<TCultures> CurrentTranslations
    {
        get
        {
            CultureInfo culture = CultureInfo.CurrentUICulture;
            CultureInfo? sameLanguage = SupportedCultures.FirstOrDefault(
                item => item.TwoLetterISOLanguageName == culture.TwoLetterISOLanguageName);
            return All.GetValueOrDefault(culture) ?? All[sameLanguage ?? BaseCulture];
        }
    }

    public static INotifyPropertyChanged ChangeSource => Instance;

    public static CultureInfo BaseCulture { get; } = new(TCultures.Base ?? TCultures.Names[0]);

    public static IReadOnlyList<CultureInfo> SupportedCultures => [.. All.Keys];

    public static void SetCulture(CultureInfo culture, bool uiOnly = false)
    {
        if (!uiOnly)
        {
            CultureInfo.CurrentCulture = culture;
        }

        CultureInfo.CurrentUICulture = culture;
        Instance.Raise();
    }

    private sealed class Source : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public void Raise() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Root"));
    }
}

/// <summary>Puts the process-wide locale back after a test and starts it in English.</summary>
public abstract class LocaleTest : IDisposable
{
    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
    private readonly CultureInfo _uiCulture = CultureInfo.CurrentUICulture;

    protected LocaleTest() => LocaleSettings<Fake<EnglishAndGerman>>.SetLocaleRaw("en");

    public virtual void Dispose()
    {
        CultureInfo.CurrentCulture = _culture;
        CultureInfo.CurrentUICulture = _uiCulture;
        GC.SuppressFinalize(this);
    }

    internal sealed class EnglishAndGerman : ICultures
    {
        public static string[] Names => ["en", "de"];
    }

    /// <summary>Another package with the same languages.</summary>
    internal sealed class OtherPackage : ICultures
    {
        public static string[] Names => ["en", "de"];
    }
}
