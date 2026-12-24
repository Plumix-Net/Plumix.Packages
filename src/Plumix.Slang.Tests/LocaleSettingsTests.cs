// Dart parity source (reference): pub.dev/packages/slang 4.19.0 (src/api/singleton.dart); it has no tests of its own
// for switching

using System.Globalization;
using Plumix.UI;
using Plumix.Widgets;
using Xunit;
using Settings = Plumix.Slang.LocaleSettings<
    Plumix.Slang.Tests.Fake<Plumix.Slang.Tests.LocaleTest.EnglishAndGerman>>;

namespace Plumix.Slang.Tests;

public sealed class LocaleSettingsTests : LocaleTest
{
    [Fact]
    public void SetLocale_SwitchesToTheClosestSupportedCulture()
    {
        CultureInfo applied = Settings.SetLocale(new CultureInfo("de-AT"));

        Assert.Equal("de", applied.Name);
        Assert.Equal("de", Settings.CurrentCulture.Name);
        Assert.Equal("de", Settings.CurrentTranslations.Title);
        Assert.Equal("de", CultureInfo.CurrentUICulture.Name);
    }

    [Fact]
    public void SetLocaleRaw_TakesTheBaseLocaleForNonsense()
    {
        Settings.SetLocaleRaw("de");

        Assert.Equal("en", Settings.SetLocaleRaw("  ").Name);
    }

    [Fact]
    public void SetLocale_LeavesFormattingAloneUnlessAskedTo()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Settings.SetLocaleRaw("de");
        Assert.Equal(CultureInfo.InvariantCulture, CultureInfo.CurrentCulture);

        Settings.SetLocaleRaw("de", uiOnly: false);
        Assert.Equal("de", CultureInfo.CurrentCulture.Name);
    }

    [Fact]
    public async Task SetLocale_AfterAnAwaitLastsBeyondTheMethod()
    {
        await SwitchAsync();

        Assert.Equal("de", Settings.CurrentCulture.Name);
        Assert.Equal("de", Settings.CurrentTranslations.Title);

        static async Task SwitchAsync()
        {
            await Task.Yield();
            Settings.SetLocaleRaw("de");
        }
    }

    [Fact]
    public void GetTranslations_DoesNotSwitch()
    {
        Assert.Equal("de", Settings.GetTranslations(new CultureInfo("de")).Title);
        Assert.Equal("en", Settings.CurrentTranslations.Title);
        Assert.Equal("en", CultureInfo.CurrentUICulture.Name);
    }

    [Fact]
    public void LocaleStream_TellsChangesOnly()
    {
        List<string> seen = [];
        using (Settings.LocaleStream.Subscribe(new Recorder(seen)))
        {
            Assert.Empty(seen);
            Settings.SetLocaleRaw("de");
            Settings.SetLocaleRaw("de-DE");
            LocaleSettings<Fake<OtherPackage>>.SetLocaleRaw("en");
        }

        Settings.SetLocaleRaw("de");

        Assert.Equal(["de", "en"], seen);
    }

    [Fact]
    public void ListenToDeviceLocale_IsOnAfterUseDeviceLocaleOnly()
    {
        Settings.UseDeviceLocale();
        Assert.True(Settings.ListenToDeviceLocale);

        Settings.SetLocaleRaw("de", listenToDeviceLocale: null);
        Assert.True(Settings.ListenToDeviceLocale);

        Settings.SetLocaleRaw("de");
        Assert.False(Settings.ListenToDeviceLocale);
    }

    [Fact]
    public void UseDeviceLocale_TakesTheLanguagesOfTheDevice()
    {
        PlatformDispatcher.Instance.UpdateLocales([new Locale("fr", "FR"), new Locale("de", "AT")]);
        try
        {
            Assert.Equal("de", Settings.FindDeviceLocale().Name);
            Assert.Equal("de", Settings.UseDeviceLocale().Name);
        }
        finally
        {
            PlatformDispatcher.Instance.UpdateLocales([]);
        }
    }

    [Fact]
    public void Arguments_AreChecked()
    {
        Assert.Throws<ArgumentNullException>(static () => Settings.SetLocale(null!));
        Assert.Throws<ArgumentNullException>(static () => Settings.SetLocaleRaw(null!));
        Assert.Throws<ArgumentNullException>(static () => Settings.LocaleStream.Subscribe(null!));
    }

    private sealed class Recorder(List<string> seen) : IObserver<CultureInfo>
    {
        public void OnCompleted()
        {
        }

        public void OnError(Exception error)
        {
        }

        public void OnNext(CultureInfo value) => seen.Add(value.Name);
    }
}
