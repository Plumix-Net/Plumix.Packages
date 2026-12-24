// Ported from slang_flutter 4.19.0: test/integration/multi_package/multi_package_test.dart, plus the behavior of
// its TranslationProvider that has no tests there

using System.Globalization;
using Plumix.Packages.Testing;
using Plumix.UI;
using Plumix.Widgets;
using Xunit;
using A = Plumix.Slang.Tests.Fake<Plumix.Slang.Tests.LocaleTest.EnglishAndGerman>;
using B = Plumix.Slang.Tests.Fake<Plumix.Slang.Tests.LocaleTest.OtherPackage>;

namespace Plumix.Slang.Tests;

public sealed class TranslationProviderTests : LocaleTest
{
    private readonly WidgetHarness _tester = new();
    private readonly List<string> _built = [];

    public override void Dispose()
    {
        _tester.Dispose();
        PlatformDispatcher.Instance.UpdateLocales([]);
        base.Dispose();
    }

    [Fact]
    public void ASwitchChangesBothPackages()
    {
        _tester.PumpWidget(new TranslationProvider<A>(new TranslationProvider<B>(new Probe(
            context => _built.Add(Translations<A>.Of(context).Title + context.Translations<B>().Title)))));
        LocaleSettings<A>.SetLocaleRaw("de");
        _tester.Pump();

        Assert.Equal(["enen", "dede"], _built);
    }

    [Fact]
    public void TheSameLocaleRebuildsNoReader()
    {
        _tester.PumpWidget(new TranslationProvider<A>(Reader()));
        LocaleSettings<A>.SetLocaleRaw("en");
        _tester.Pump();

        Assert.Equal(["en"], _built);
    }

    [Fact]
    public void ReadOf_DoesNotSubscribe()
    {
        _tester.PumpWidget(new TranslationProvider<A>(new Probe(
            context => _built.Add(Translations<A>.ReadOf(context).Title))));
        LocaleSettings<A>.SetLocaleRaw("de");
        _tester.Pump();

        Assert.Equal(["en"], _built);
    }

    [Fact]
    public void Of_HasTheLocale()
    {
        var probe = new Probe();
        LocaleSettings<A>.SetLocaleRaw("de");
        _tester.PumpWidget(new TranslationProvider<A>(probe));
        TranslationScope<A> scope = TranslationProvider<A>.Of(probe.Context);

        Assert.Equal("de", scope.Translations.Title);
        Assert.Equal("de", scope.Culture.Name);
        Assert.Equal(new Locale("de"), scope.Locale);
        Assert.Equal("de", Translations<A>.CultureOf(probe.Context).Name);
        Assert.Equal("de", probe.Context.TranslationCulture<A>().Name);
        Assert.Equal("de", probe.Context.ReadTranslations<A>().Title);
    }

    [Fact]
    public void Of_WithoutAProvider()
    {
        var probe = new Probe();
        _tester.PumpWidget(probe);

        Assert.Null(Translations<A>.MaybeOf(probe.Context));
        Assert.Null(Translations<A>.ReadMaybeOf(probe.Context));
        Assert.Contains(
            "TranslationProvider",
            Assert.Throws<InvalidOperationException>(() => Translations<A>.Of(probe.Context)).Message,
            StringComparison.Ordinal);
        Assert.Throws<InvalidOperationException>(() => Translations<A>.ReadOf(probe.Context));
        Assert.Throws<InvalidOperationException>(() => Translations<A>.CultureOf(probe.Context));
    }

    [Fact]
    public void TheGeneratedSetCultureIsFollowedToo()
    {
        _tester.PumpWidget(new TranslationProvider<A>(Reader()));
        A.SetCulture(new CultureInfo("de"), uiOnly: true);
        _tester.Pump();

        Assert.Equal(["en", "de"], _built);
    }

    [Fact]
    public void TheDeviceIsFollowedAfterUseDeviceLocale()
    {
        PlatformDispatcher.Instance.UpdateLocales([new Locale("en", "US")]);
        LocaleSettings<A>.UseDeviceLocale();
        _tester.PumpWidget(new TranslationProvider<A>(Reader()));

        PlatformDispatcher.Instance.UpdateLocales([new Locale("fr"), new Locale("de", "DE")]);
        _tester.Pump();
        PlatformDispatcher.Instance.UpdateLocales([new Locale("en", "GB")]);
        _tester.Pump();

        Assert.Equal(["en", "de", "en"], _built);
        Assert.True(LocaleSettings<A>.ListenToDeviceLocale);
    }

    [Fact]
    public void AChosenLocaleIsKeptWhenTheDeviceChanges()
    {
        LocaleSettings<A>.UseDeviceLocale();
        LocaleSettings<A>.SetLocaleRaw("en");
        _tester.PumpWidget(new TranslationProvider<A>(Reader()));
        PlatformDispatcher.Instance.UpdateLocales([new Locale("de")]);
        _tester.Pump();

        Assert.Equal(["en"], _built);
    }

    [Fact]
    public void AfterDisposalNothingIsHeard()
    {
        LocaleSettings<A>.UseDeviceLocale();
        _tester.PumpWidget(new TranslationProvider<A>(Reader()));
        _tester.PumpWidget(new Leaf());
        CultureInfo before = LocaleSettings<A>.CurrentCulture;
        PlatformDispatcher.Instance.UpdateLocales([new Locale(before.Name == "de" ? "en" : "de")]);

        Assert.Equal(before, LocaleSettings<A>.CurrentCulture);
        Assert.Single(_built);
        Assert.False(_tester.HasScheduledBuild);
    }

    private Probe Reader() => new(context => _built.Add(Translations<A>.Of(context).Title));
}
