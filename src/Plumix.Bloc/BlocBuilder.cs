// Dart parity source (reference): pub.dev/packages/flutter_bloc 9.1.1 (src/bloc_builder.dart)

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Bloc;

/// <summary>Builds a widget from the state of a bloc, again for every new state. Dart's <c>BlocBuilder</c>.</summary>
/// <remarks>
/// <code>
/// new BlocBuilder&lt;CounterCubit, int&gt;(
///     builder: (context, count) =&gt; new Text($"{count}"))
/// </code>
/// </remarks>
/// <typeparam name="TBloc">The type of the bloc.</typeparam>
/// <typeparam name="TState">The type of its states.</typeparam>
public class BlocBuilder<TBloc, TState> : BlocBuilderBase<TBloc, TState>
    where TBloc : class, IStateStreamable<TState>
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the widget; must be a pure function of the state.</param>
    /// <param name="bloc">The bloc; by default the one of the nearest <see cref="BlocProvider{TBloc}"/>.</param>
    /// <param name="buildWhen">Decides from the previous and the new state whether to build again.</param>
    /// <param name="key">The key of the widget.</param>
    public BlocBuilder(
        Func<BuildContext, TState, Widget> builder,
        TBloc? bloc = null,
        Func<TState, TState, bool>? buildWhen = null,
        Key? key = null) : base(bloc, buildWhen, key)
    {
        Builder = builder ?? throw new ArgumentNullException(nameof(builder));
    }

    /// <summary>Builds the widget from the state.</summary>
    public Func<BuildContext, TState, Widget> Builder { get; }

    /// <inheritdoc />
    public override Widget Build(BuildContext context, TState state) => Builder(context, state);

    /// <inheritdoc />
    public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
    {
        base.DebugFillProperties(properties);
        properties.Add(ObjectFlagProperty<Func<BuildContext, TState, Widget>>.Has("builder", Builder));
    }
}

/// <summary>The base class of widgets built from the state of a bloc. Dart's <c>BlocBuilderBase</c>.</summary>
/// <typeparam name="TBloc">The type of the bloc.</typeparam>
/// <typeparam name="TState">The type of its states.</typeparam>
/// <param name="bloc">The bloc; by default the one of the nearest <see cref="BlocProvider{TBloc}"/>.</param>
/// <param name="buildWhen">Decides from the previous and the new state whether to build again.</param>
/// <param name="key">The key of the widget.</param>
public abstract class BlocBuilderBase<TBloc, TState>(
    TBloc? bloc = null,
    Func<TState, TState, bool>? buildWhen = null,
    Key? key = null) : StatefulWidget(key)
    where TBloc : class, IStateStreamable<TState>
{
    /// <summary>The bloc, if it is not taken from the context.</summary>
    public TBloc? Bloc { get; } = bloc;

    /// <summary>
    /// Decides from the previous and the new state whether to build again. The previous state is the last one the
    /// bloc emitted, not the last one built.
    /// </summary>
    public Func<TState, TState, bool>? BuildWhen { get; } = buildWhen;

    /// <summary>Builds the widget from the state.</summary>
    /// <param name="context">The context of the widget.</param>
    /// <param name="state">The state.</param>
    public abstract Widget Build(BuildContext context, TState state);

    /// <inheritdoc />
    public override State CreateState() => new BuilderState();

    /// <inheritdoc />
    public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
    {
        base.DebugFillProperties(properties);
        properties.Add(ObjectFlagProperty<Func<TState, TState, bool>>.Has("buildWhen", BuildWhen));
        properties.Add(new DiagnosticsProperty<TBloc>("bloc", Bloc));
    }

    private sealed class BuilderState : State<BlocBuilderBase<TBloc, TState>>
    {
        private TBloc _bloc = null!;
        private TState _state = default!;

        public override void InitState()
        {
            base.InitState();
            Use(Widget.Bloc ?? Context.Read<TBloc>());
        }

        public override void DidUpdateWidget(BlocBuilderBase<TBloc, TState> oldWidget)
        {
            base.DidUpdateWidget(oldWidget);
            TBloc oldBloc = oldWidget.Bloc ?? Context.Read<TBloc>();
            TBloc currentBloc = Widget.Bloc ?? oldBloc;
            if (!oldBloc.Equals(currentBloc))
            {
                Use(currentBloc);
            }
        }

        public override void DidChangeDependencies()
        {
            base.DidChangeDependencies();
            TBloc bloc = Widget.Bloc ?? Context.Read<TBloc>();
            if (!_bloc.Equals(bloc))
            {
                Use(bloc);
            }
        }

        public override Widget Build(BuildContext context)
        {
            BlocLookup.WatchReference(context, Widget.Bloc, _bloc);
            return new BlocListener<TBloc, TState>(
                bloc: _bloc,
                listenWhen: Widget.BuildWhen,
                listener: (_, state) => SetState(() => _state = state),
                child: Widget.Build(context, _state));
        }

        private void Use(TBloc bloc)
        {
            _bloc = bloc;
            _state = bloc.State;
        }
    }
}
