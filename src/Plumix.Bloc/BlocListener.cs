// Dart parity source (reference): pub.dev/packages/flutter_bloc 9.1.1 (src/bloc_listener.dart,
// src/multi_bloc_listener.dart)

using Plumix.Foundation;
using Plumix.Provider;
using Plumix.Widgets;

namespace Plumix.Bloc;

/// <summary>
/// Calls <c>listener</c> once for every new state, for what must not happen in a build: navigation, dialogs,
/// snack bars. Does not rebuild anything. Dart's <c>BlocListener</c>.
/// </summary>
/// <remarks>
/// <code>
/// new BlocListener&lt;AuthBloc, AuthState&gt;(
///     listener: (context, state) =&gt; Navigator.Of(context).PushNamed("/login"),
///     listenWhen: (previous, current) =&gt; current is SignedOut,
///     child: new HomePage())
/// </code>
/// </remarks>
/// <typeparam name="TBloc">The type of the bloc.</typeparam>
/// <typeparam name="TState">The type of its states.</typeparam>
/// <param name="listener">Called with every new state; not with the one the bloc already has.</param>
/// <param name="bloc">The bloc; by default the one of the nearest <see cref="BlocProvider{TBloc}"/>.</param>
/// <param name="listenWhen">Decides from the previous and the new state whether to call the listener.</param>
/// <param name="child">The widget below; optional only in a <see cref="MultiBlocListener"/>.</param>
/// <param name="key">The key of the widget.</param>
public class BlocListener<TBloc, TState>(
    Action<BuildContext, TState> listener,
    TBloc? bloc = null,
    Func<TState, TState, bool>? listenWhen = null,
    Widget? child = null,
    Key? key = null) : BlocListenerBase<TBloc, TState>(listener, bloc, listenWhen, child, key)
    where TBloc : class, IStateStreamable<TState>;

/// <summary>The base class of widgets that listen to a bloc. Dart's <c>BlocListenerBase</c>.</summary>
/// <typeparam name="TBloc">The type of the bloc.</typeparam>
/// <typeparam name="TState">The type of its states.</typeparam>
public abstract class BlocListenerBase<TBloc, TState> : SingleChildStatefulWidget
    where TBloc : class, IStateStreamable<TState>
{
    /// <summary>Creates the widget.</summary>
    /// <param name="listener">Called with every new state.</param>
    /// <param name="bloc">The bloc; by default the one of the nearest provider.</param>
    /// <param name="listenWhen">Decides whether to call the listener.</param>
    /// <param name="child">The widget below.</param>
    /// <param name="key">The key of the widget.</param>
    protected BlocListenerBase(
        Action<BuildContext, TState> listener,
        TBloc? bloc = null,
        Func<TState, TState, bool>? listenWhen = null,
        Widget? child = null,
        Key? key = null) : base(child, key)
    {
        Listener = listener ?? throw new ArgumentNullException(nameof(listener));
        Bloc = bloc;
        ListenWhen = listenWhen;
    }

    /// <summary>The bloc, if it is not taken from the context.</summary>
    public TBloc? Bloc { get; }

    /// <summary>Called with every new state.</summary>
    public Action<BuildContext, TState> Listener { get; }

    /// <summary>Decides from the previous and the new state whether to call the listener.</summary>
    public Func<TState, TState, bool>? ListenWhen { get; }

    /// <inheritdoc />
    public override State CreateState() => new ListenerState();

    /// <inheritdoc />
    public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
    {
        base.DebugFillProperties(properties);
        properties.Add(new DiagnosticsProperty<TBloc>("bloc", Bloc));
        properties.Add(ObjectFlagProperty<Action<BuildContext, TState>>.Has("listener", Listener));
        properties.Add(ObjectFlagProperty<Func<TState, TState, bool>>.Has("listenWhen", ListenWhen));
    }

    private sealed class ListenerState : SingleChildState<BlocListenerBase<TBloc, TState>>
    {
        private IDisposable? _subscription;
        private TBloc _bloc = null!;
        private TState _previousState = default!;

        public override void InitState()
        {
            base.InitState();
            Subscribe(Widget.Bloc ?? Context.Read<TBloc>());
        }

        public override void DidUpdateWidget(BlocListenerBase<TBloc, TState> oldWidget)
        {
            base.DidUpdateWidget(oldWidget);
            TBloc oldBloc = oldWidget.Bloc ?? Context.Read<TBloc>();
            TBloc currentBloc = Widget.Bloc ?? oldBloc;
            if (!oldBloc.Equals(currentBloc))
            {
                Subscribe(currentBloc);
            }
        }

        public override void DidChangeDependencies()
        {
            base.DidChangeDependencies();
            TBloc bloc = Widget.Bloc ?? Context.Read<TBloc>();
            if (!_bloc.Equals(bloc))
            {
                Subscribe(bloc);
            }
        }

        public override Widget BuildWithChild(BuildContext context, Widget? child)
        {
            if (child is null)
            {
                throw new InvalidOperationException(
                    $"BlocListener<{typeof(TBloc).Name}, {typeof(TState).Name}> used outside of MultiBlocListener "
                    + "must specify a child");
            }

            BlocLookup.WatchReference(context, Widget.Bloc, _bloc);
            return child;
        }

        public override void Dispose()
        {
            _subscription?.Dispose();
            base.Dispose();
        }

        private void Subscribe(TBloc bloc)
        {
            _subscription?.Dispose();
            _bloc = bloc;
            _previousState = bloc.State;
            _subscription = bloc.Stream.Subscribe(OnState);
        }

        private void OnState(TState state)
        {
            if (!Mounted)
            {
                return;
            }

            if (Widget.ListenWhen?.Invoke(_previousState, state) ?? true)
            {
                Widget.Listener(Context, state);
            }

            _previousState = state;
        }
    }
}

/// <summary>
/// Nests several <see cref="BlocListener{TBloc,TState}"/> without the indentation. Dart's <c>MultiBlocListener</c>.
/// </summary>
/// <param name="listeners">The listeners, the outermost first, without children of their own.</param>
/// <param name="child">The widget below all of them.</param>
/// <param name="key">The key of the widget.</param>
public class MultiBlocListener(IReadOnlyList<ISingleChildWidget> listeners, Widget child, Key? key = null)
    : MultiProvider(listeners, child ?? throw new ArgumentNullException(nameof(child)), key: key);

internal static class BlocLookup
{
    /// <summary>
    /// Rebuilds the widget when the provider above has another bloc, not on every state. Not needed when the widget
    /// was given its bloc.
    /// </summary>
    public static void WatchReference<TBloc>(BuildContext context, TBloc? explicitBloc, TBloc current)
        where TBloc : class
    {
        if (explicitBloc is null)
        {
            context.Select((TBloc bloc) => ReferenceEquals(bloc, current));
        }
    }
}
