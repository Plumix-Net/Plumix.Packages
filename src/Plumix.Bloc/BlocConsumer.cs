// Dart parity source (reference): pub.dev/packages/flutter_bloc 9.1.1 (src/bloc_consumer.dart)

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Bloc;

/// <summary>
/// A <see cref="BlocBuilder{TBloc,TState}"/> and a <see cref="BlocListener{TBloc,TState}"/> in one, for a widget
/// that both rebuilds and reacts. Dart's <c>BlocConsumer</c>.
/// </summary>
/// <typeparam name="TBloc">The type of the bloc.</typeparam>
/// <typeparam name="TState">The type of its states.</typeparam>
public class BlocConsumer<TBloc, TState> : StatefulWidget where TBloc : class, IStateStreamable<TState>
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the widget; must be a pure function of the state.</param>
    /// <param name="listener">Called with every new state, before the builder.</param>
    /// <param name="bloc">The bloc; by default the one of the nearest <see cref="BlocProvider{TBloc}"/>.</param>
    /// <param name="buildWhen">Decides from the previous and the new state whether to build again.</param>
    /// <param name="listenWhen">Decides from the previous and the new state whether to call the listener.</param>
    /// <param name="key">The key of the widget.</param>
    public BlocConsumer(
        Func<BuildContext, TState, Widget> builder,
        Action<BuildContext, TState> listener,
        TBloc? bloc = null,
        Func<TState, TState, bool>? buildWhen = null,
        Func<TState, TState, bool>? listenWhen = null,
        Key? key = null) : base(key)
    {
        Builder = builder ?? throw new ArgumentNullException(nameof(builder));
        Listener = listener ?? throw new ArgumentNullException(nameof(listener));
        Bloc = bloc;
        BuildWhen = buildWhen;
        ListenWhen = listenWhen;
    }

    /// <summary>The bloc, if it is not taken from the context.</summary>
    public TBloc? Bloc { get; }

    /// <summary>Builds the widget from the state.</summary>
    public Func<BuildContext, TState, Widget> Builder { get; }

    /// <summary>Called with every new state.</summary>
    public Action<BuildContext, TState> Listener { get; }

    /// <summary>Decides from the previous and the new state whether to build again.</summary>
    public Func<TState, TState, bool>? BuildWhen { get; }

    /// <summary>Decides from the previous and the new state whether to call the listener.</summary>
    public Func<TState, TState, bool>? ListenWhen { get; }

    /// <inheritdoc />
    public override State CreateState() => new ConsumerState();

    /// <inheritdoc />
    public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
    {
        base.DebugFillProperties(properties);
        properties.Add(new DiagnosticsProperty<TBloc>("bloc", Bloc));
        properties.Add(ObjectFlagProperty<Func<BuildContext, TState, Widget>>.Has("builder", Builder));
        properties.Add(ObjectFlagProperty<Action<BuildContext, TState>>.Has("listener", Listener));
        properties.Add(ObjectFlagProperty<Func<TState, TState, bool>>.Has("buildWhen", BuildWhen));
        properties.Add(ObjectFlagProperty<Func<TState, TState, bool>>.Has("listenWhen", ListenWhen));
    }

    private sealed class ConsumerState : State<BlocConsumer<TBloc, TState>>
    {
        private TBloc _bloc = null!;

        public override void InitState()
        {
            base.InitState();
            _bloc = Widget.Bloc ?? Context.Read<TBloc>();
        }

        public override void DidUpdateWidget(BlocConsumer<TBloc, TState> oldWidget)
        {
            base.DidUpdateWidget(oldWidget);
            TBloc oldBloc = oldWidget.Bloc ?? Context.Read<TBloc>();
            TBloc currentBloc = Widget.Bloc ?? oldBloc;
            if (!oldBloc.Equals(currentBloc))
            {
                _bloc = currentBloc;
            }
        }

        public override void DidChangeDependencies()
        {
            base.DidChangeDependencies();
            _bloc = Widget.Bloc ?? Context.Read<TBloc>();
        }

        public override Widget Build(BuildContext context)
        {
            BlocLookup.WatchReference(context, Widget.Bloc, _bloc);
            return new BlocBuilder<TBloc, TState>(
                bloc: _bloc,
                builder: Widget.Builder,
                buildWhen: (previous, current) =>
                {
                    if (Widget.ListenWhen?.Invoke(previous, current) ?? true)
                    {
                        Widget.Listener(context, current);
                    }

                    return Widget.BuildWhen?.Invoke(previous, current) ?? true;
                });
        }
    }
}
