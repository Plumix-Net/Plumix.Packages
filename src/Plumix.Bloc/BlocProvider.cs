// Dart parity source (reference): pub.dev/packages/flutter_bloc 9.1.1 (src/bloc_provider.dart)

using Plumix.Foundation;
using Plumix.Provider;
using Plumix.Widgets;

namespace Plumix.Bloc;

/// <summary>
/// Provides a bloc or cubit to the widgets below: they get it with <c>context.Read&lt;T&gt;()</c>,
/// <c>context.Watch&lt;T&gt;()</c> or <see cref="Of"/>. Dart's <c>BlocProvider</c>.
/// </summary>
/// <remarks>
/// <code>
/// new BlocProvider&lt;CounterCubit&gt;(
///     create: _ =&gt; new CounterCubit(),
///     child: new CounterPage())
/// </code>
/// </remarks>
/// <typeparam name="TBloc">The type the bloc is looked up by: the exact type argument, not a base type.</typeparam>
public class BlocProvider<TBloc> : SingleChildStatelessWidget where TBloc : class, IStateStreamableSource
{
    private readonly Func<BuildContext, TBloc>? _create;
    private readonly TBloc? _value;

    /// <summary>Creates the bloc, and closes it when the provider leaves the tree.</summary>
    /// <param name="create">Creates the bloc.</param>
    /// <param name="child">The widget below; optional only in a <see cref="MultiBlocProvider"/>.</param>
    /// <param name="lazy">Whether to wait with the creation until the bloc is first read.</param>
    /// <param name="key">The key of the widget.</param>
    public BlocProvider(Func<BuildContext, TBloc> create, Widget? child = null, bool lazy = true, Key? key = null)
        : base(child, key)
    {
        _create = create ?? throw new ArgumentNullException(nameof(create));
        Lazy = lazy;
    }

    /// <summary>
    /// Provides an existing bloc, for example to a new route, and does not close it. Dart's
    /// <c>BlocProvider.value</c>. A bloc made for this provider belongs in <c>create</c>.
    /// </summary>
    /// <param name="value">The bloc.</param>
    /// <param name="child">The widget below; optional only in a <see cref="MultiBlocProvider"/>.</param>
    /// <param name="key">The key of the widget.</param>
    public BlocProvider(TBloc value, Widget? child = null, Key? key = null) : base(child, key)
    {
        _value = value ?? throw new ArgumentNullException(nameof(value));
        Lazy = true;
    }

    /// <summary>Whether the bloc is created when it is first read rather than with the provider.</summary>
    public bool Lazy { get; }

    /// <summary>Gets the bloc from the nearest provider above.</summary>
    /// <param name="context">The context to look up from.</param>
    /// <param name="listen">Whether to rebuild the widget of the context on every state.</param>
    /// <exception cref="FlutterError">There is no such provider.</exception>
    public static TBloc Of(BuildContext context, bool listen = false)
    {
        try
        {
            return Provider.Provider.Of<TBloc>(context, listen);
        }
        catch (ProviderNotFoundException error) when (error.ValueType == typeof(TBloc))
        {
            string name = typeof(TBloc).Name;
            throw new FlutterError(
                $"""
                BlocProvider.Of() called with a context that does not contain a {name}.
                No ancestor could be found starting from the context that was passed to BlocProvider<{name}>.Of().

                This can happen if the context you used comes from a widget above the BlocProvider.

                The context used was: {context}
                """);
        }
    }

    /// <inheritdoc />
    public override Widget BuildWithChild(BuildContext context, Widget? child)
    {
        if (child is null)
        {
            throw new InvalidOperationException(
                $"BlocProvider<{typeof(TBloc).Name}> used outside of MultiBlocProvider must specify a child");
        }

        return _value is not null
            ? new InheritedProvider<TBloc>(value: _value, startListening: StartListening, lazy: Lazy, child: child)
            : new InheritedProvider<TBloc>(
                create: _create,
                dispose: static (_, bloc) => bloc.CloseAsync(),
                startListening: StartListening,
                lazy: Lazy,
                child: child);
    }

    /// <inheritdoc />
    public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
    {
        base.DebugFillProperties(properties);
        properties.Add(new DiagnosticsProperty<bool>("lazy", Lazy));
    }

    private static Action StartListening(IInheritedContext<TBloc> context, TBloc bloc)
        => bloc.Listen(context.MarkNeedsNotifyDependents).Dispose;
}

/// <summary>
/// Nests several <see cref="BlocProvider{TBloc}"/> without the indentation. Dart's <c>MultiBlocProvider</c>.
/// </summary>
/// <remarks>
/// <code>
/// new MultiBlocProvider(
///     providers:
///     [
///         new BlocProvider&lt;AuthBloc&gt;(create: _ =&gt; new AuthBloc()),
///         new BlocProvider&lt;ThemeCubit&gt;(create: _ =&gt; new ThemeCubit()),
///     ],
///     child: new App())
/// </code>
/// </remarks>
/// <param name="providers">The providers, the outermost first, without children of their own.</param>
/// <param name="child">The widget below all of them.</param>
/// <param name="key">The key of the widget.</param>
public class MultiBlocProvider(IReadOnlyList<ISingleChildWidget> providers, Widget child, Key? key = null)
    : MultiProvider(providers, child ?? throw new ArgumentNullException(nameof(child)), key: key);
