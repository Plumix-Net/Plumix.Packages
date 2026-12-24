// Dart parity source (reference): pub.dev/packages/slang_flutter 4.19.0 (BaseTranslationProvider,
// InheritedLocaleData)

using System.ComponentModel;
using System.Globalization;
using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Slang;

/// <summary>
/// Provides the translations of the current locale to the widgets below and rebuilds those that read them when it
/// changes. Put it above the app. Dart's <c>TranslationProvider</c>.
/// </summary>
/// <remarks>
/// <code>
/// new TranslationProvider&lt;Strings&gt;(child: new MyApp())
///
/// // in a Build method
/// Strings t = Translations&lt;Strings&gt;.Of(context);
///
/// // in an event handler
/// LocaleSettings&lt;Strings&gt;.SetLocaleRaw("de");
/// </code>
/// </remarks>
/// <typeparam name="T">The Slang.Net generated translations class.</typeparam>
public sealed class TranslationProvider<T> : StatefulWidget
    where T : class, ITranslations<T>
{
    /// <summary>Creates the provider.</summary>
    /// <param name="child">The widget below.</param>
    /// <param name="key">The key of the widget.</param>
    public TranslationProvider(Widget child, Key? key = null) : base(key)
    {
        Child = child ?? throw new ArgumentNullException(nameof(child));
    }

    /// <summary>The widget below.</summary>
    public Widget Child { get; }

    /// <summary>
    /// The translations and the locale of the nearest provider; the widget of the context is rebuilt when they change.
    /// Dart's <c>TranslationProvider.of</c>.
    /// </summary>
    /// <param name="context">The context to look up from.</param>
    /// <exception cref="InvalidOperationException">There is no provider above.</exception>
    public static TranslationScope<T> Of(BuildContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.DependOnInheritedWidgetOfExactType<TranslationScope<T>>() ?? throw NotFound();
    }

    /// <inheritdoc />
    public override State CreateState() => new ProviderState();

    internal static InvalidOperationException NotFound()
        => new($"Please wrap your app with \"TranslationProvider<{typeof(T).Name}>\".");

    private sealed class ProviderState : State<TranslationProvider<T>>, WidgetsBindingObserver
    {
        private INotifyPropertyChanged? _generated;

        public override void InitState()
        {
            base.InitState();
            _generated = T.ChangeSource;
            _generated.PropertyChanged += OnGeneratedClassSwitched;
            LocaleState.Switched += OnSwitched;
            WidgetsBinding.Instance.AddObserver(this);
        }

        public override void Dispose()
        {
            WidgetsBinding.Instance.RemoveObserver(this);
            LocaleState.Switched -= OnSwitched;
            _generated!.PropertyChanged -= OnGeneratedClassSwitched;
            base.Dispose();
        }

        public void DidChangeLocales(IReadOnlyList<Locale>? locales)
        {
            if (locales is not null)
            {
                LocaleSettings<T>.OnDeviceLocalesChanged(locales);
            }
        }

        public override Widget Build(BuildContext context)
        {
            CultureInfo culture = LocaleSettings<T>.CurrentCulture;
            return new TranslationScope<T>(LocaleSettings<T>.GetTranslations(culture), culture, Widget.Child);
        }

        /// <summary>Someone called the generated SetCulture, perhaps without LocaleSettings.</summary>
        private void OnGeneratedClassSwitched(object? sender, PropertyChangedEventArgs e)
            => LocaleState.Set(CultureInfo.CurrentUICulture);

        private void OnSwitched()
        {
            if (Mounted)
            {
                SetState(static () => { });
            }
        }
    }
}

/// <summary>
/// What a <see cref="TranslationProvider{T}"/> provides. Dart's <c>InheritedLocaleData</c>.
/// </summary>
/// <typeparam name="T">The Slang.Net generated translations class.</typeparam>
public sealed class TranslationScope<T> : InheritedWidget
    where T : class, ITranslations<T>
{
    internal TranslationScope(T translations, CultureInfo culture, Widget child) : base(child)
    {
        Translations = translations;
        Culture = culture;
    }

    /// <summary>The translations of <see cref="Culture"/>.</summary>
    public T Translations { get; }

    /// <summary>The culture in use, one of those the generated class has. Dart's <c>locale</c>.</summary>
    public CultureInfo Culture { get; }

    /// <summary>The same culture for the <c>locale</c> of an app widget. Dart's <c>flutterLocale</c>.</summary>
    public Locale Locale => LocaleState.ToLocale(Culture);

    /// <inheritdoc />
    public override bool UpdateShouldNotify(InheritedWidget oldWidget)
    {
        var old = (TranslationScope<T>)oldWidget;
        return !ReferenceEquals(old.Translations, Translations) || !old.Culture.Equals(Culture);
    }
}
