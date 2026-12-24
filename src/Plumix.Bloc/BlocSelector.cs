// Dart parity source (reference): pub.dev/packages/flutter_bloc 9.1.1 (src/bloc_selector.dart)

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Bloc;

/// <summary>
/// Builds a widget from a part of the state of a bloc, again only when that part changes. Dart's
/// <c>BlocSelector</c>.
/// </summary>
/// <remarks>
/// <code>
/// new BlocSelector&lt;CartBloc, CartState, int&gt;(
///     selector: state =&gt; state.Items.Count,
///     builder: (context, count) =&gt; new Text($"{count}"))
/// </code>
/// </remarks>
/// <typeparam name="TBloc">The type of the bloc.</typeparam>
/// <typeparam name="TState">The type of its states.</typeparam>
/// <typeparam name="TSelected">The type of the selected part; compared with its default equality.</typeparam>
public class BlocSelector<TBloc, TState, TSelected> : StatefulWidget where TBloc : class, IStateStreamable<TState>
{
    /// <summary>Creates the widget.</summary>
    /// <param name="selector">Takes the part out of the state; the result must be immutable.</param>
    /// <param name="builder">Builds the widget from that part.</param>
    /// <param name="bloc">The bloc; by default the one of the nearest <see cref="BlocProvider{TBloc}"/>.</param>
    /// <param name="key">The key of the widget.</param>
    public BlocSelector(
        Func<TState, TSelected> selector,
        Func<BuildContext, TSelected, Widget> builder,
        TBloc? bloc = null,
        Key? key = null) : base(key)
    {
        Selector = selector ?? throw new ArgumentNullException(nameof(selector));
        Builder = builder ?? throw new ArgumentNullException(nameof(builder));
        Bloc = bloc;
    }

    /// <summary>The bloc, if it is not taken from the context.</summary>
    public TBloc? Bloc { get; }

    /// <summary>Builds the widget from the selected part.</summary>
    public Func<BuildContext, TSelected, Widget> Builder { get; }

    /// <summary>Takes the part out of the state.</summary>
    public Func<TState, TSelected> Selector { get; }

    /// <inheritdoc />
    public override State CreateState() => new SelectorState();

    /// <inheritdoc />
    public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
    {
        base.DebugFillProperties(properties);
        properties.Add(new DiagnosticsProperty<TBloc>("bloc", Bloc));
        properties.Add(ObjectFlagProperty<Func<BuildContext, TSelected, Widget>>.Has("builder", Builder));
        properties.Add(ObjectFlagProperty<Func<TState, TSelected>>.Has("selector", Selector));
    }

    private sealed class SelectorState : State<BlocSelector<TBloc, TState, TSelected>>
    {
        private TBloc _bloc = null!;
        private TSelected _selected = default!;

        public override void InitState()
        {
            base.InitState();
            Use(Widget.Bloc ?? Context.Read<TBloc>());
        }

        public override void DidUpdateWidget(BlocSelector<TBloc, TState, TSelected> oldWidget)
        {
            base.DidUpdateWidget(oldWidget);
            TBloc oldBloc = oldWidget.Bloc ?? Context.Read<TBloc>();
            TBloc currentBloc = Widget.Bloc ?? oldBloc;
            if (!oldBloc.Equals(currentBloc))
            {
                Use(currentBloc);
            }
            else if (oldWidget.Selector != Widget.Selector)
            {
                _selected = Widget.Selector(_bloc.State);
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
                listener: OnState,
                child: Widget.Builder(context, _selected));
        }

        private void OnState(BuildContext context, TState state)
        {
            TSelected selected = Widget.Selector(state);
            if (!EqualityComparer<TSelected>.Default.Equals(_selected, selected))
            {
                SetState(() => _selected = selected);
            }
        }

        private void Use(TBloc bloc)
        {
            _bloc = bloc;
            _selected = Widget.Selector(bloc.State);
        }
    }
}
