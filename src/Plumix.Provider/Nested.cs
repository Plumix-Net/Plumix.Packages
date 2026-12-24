// Dart parity source (reference): pub.dev/packages/nested 1.0.0 (nested.dart), re-exported by provider

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Provider;

/// <summary>
/// A widget with a single child that <see cref="Nested"/> and <see cref="MultiProvider"/> can put into a chain.
/// Dart's <c>SingleChildWidget</c>.
/// </summary>
/// <remarks>
/// Derive from <see cref="SingleChildStatelessWidget"/> or <see cref="SingleChildStatefulWidget"/> rather than
/// implementing it: only their elements know how to take the child the chain hands them.
/// </remarks>
public interface ISingleChildWidget
{
    /// <summary>Creates the element, which must be able to take its child from the surrounding chain.</summary>
    Element CreateElement();
}

/// <summary>
/// Merges nested single-child widgets into a linear list: <c>[a, b, c]</c> with a child is
/// <c>a(b(c(child)))</c>, without writing the nesting by hand. Dart's <c>Nested</c>.
/// </summary>
public class Nested : StatelessWidget, ISingleChildWidget
{
    /// <summary>Creates the chain.</summary>
    /// <param name="children">The widgets to nest, outermost first; at least one.</param>
    /// <param name="child">The innermost widget.</param>
    /// <param name="key">The widget key.</param>
    public Nested(IReadOnlyList<ISingleChildWidget> children, Widget? child = null, Key? key = null) : base(key)
    {
        ArgumentNullException.ThrowIfNull(children);
        if (children.Count == 0)
        {
            throw new ArgumentException("At least one widget to nest is required.", nameof(children));
        }

        NestedChildren = children;
        InnermostChild = child;
    }

    internal IReadOnlyList<ISingleChildWidget> NestedChildren { get; }

    internal Widget? InnermostChild { get; }

    /// <inheritdoc />
    public override Element CreateElement() => new NestedElement(this);

    /// <summary>Never called: the element builds the chain itself.</summary>
    /// <param name="context">The build context.</param>
    public override Widget Build(BuildContext context) => throw new InvalidOperationException("implemented internally");
}

internal sealed class NestedElement(Nested widget) : StatelessElement(widget)
{
    private NestedHookElement? _hook;

    /// <summary>The live hooks, outermost first.</summary>
    public List<NestedHookElement> Nodes { get; } = [];

    protected override void OnMount()
    {
        _hook = Parent as NestedHookElement;
        base.OnMount();
    }

    protected override void OnActivate()
    {
        base.OnActivate();
        _hook = Parent as NestedHookElement ?? _hook;
    }

    public override Widget Build()
    {
        var nested = (Nested)Widget;
        NestedHook? hook = null;
        Widget? next = _hook?.InjectedChild ?? nested.InnermostChild;
        for (int i = nested.NestedChildren.Count - 1; i >= 0; i--)
        {
            next = hook = new NestedHook(this, nested.NestedChildren[i], next);
        }

        // The hooks are updated by hand instead of letting the widgets do it: item N may be unchanged while N+1 is
        // not, and then N would not rebuild and N+1 would never see its new configuration.
        foreach (NestedHookElement node in Nodes.ToArray())
        {
            node.WrappedChild = hook!.WrappedWidget;
            node.InjectedChild = hook.InjectedChild;
            if (hook.InjectedChild is not NestedHook following)
            {
                break;
            }

            hook = following;
        }

        return next!;
    }
}

internal sealed class NestedHook(NestedElement owner, ISingleChildWidget wrappedWidget, Widget? injectedChild)
    : StatelessWidget
{
    public NestedElement Owner { get; } = owner;

    public ISingleChildWidget WrappedWidget { get; } = wrappedWidget;

    public Widget? InjectedChild { get; } = injectedChild;

    public override Element CreateElement() => new NestedHookElement(this);

    public override Widget Build(BuildContext context) => throw new InvalidOperationException("handled internally");
}

internal sealed class NestedHookElement(NestedHook widget) : StatelessElement(widget)
{
    private Widget? _injectedChild;
    private ISingleChildWidget? _wrappedChild;
    private NestedElement? _owner;

    public Widget? InjectedChild
    {
        get => _injectedChild;
        set
        {
            Widget? previous = _injectedChild;
            if (value is NestedHook next
                && previous is NestedHook current
                && Plumix.Widgets.Widget.CanUpdate((Widget)next.WrappedWidget, (Widget)current.WrappedWidget))
            {
                // Only the hook changed, and a hook is never shown: its element matters, not the widget.
                return;
            }

            if (!ReferenceEquals(previous, value))
            {
                _injectedChild = value;
                VisitChildren(static child => child.MarkNeedsBuild());
            }
        }
    }

    public ISingleChildWidget? WrappedChild
    {
        get => _wrappedChild;
        set
        {
            if (!ReferenceEquals(_wrappedChild, value))
            {
                _wrappedChild = value;
                MarkNeedsBuild();
            }
        }
    }

    protected override void OnMount()
    {
        var hook = (NestedHook)Widget;
        _owner = hook.Owner;
        _owner.Nodes.Add(this);
        _wrappedChild = hook.WrappedWidget;
        _injectedChild = hook.InjectedChild;
        base.OnMount();
    }

    protected override void OnUnmount()
    {
        _owner?.Nodes.Remove(this);
        base.OnUnmount();
    }

    public override Widget Build() => (Widget)WrappedChild!;
}

/// <summary>
/// A <see cref="StatelessWidget"/> with a single child that works both on its own and inside a
/// <see cref="MultiProvider"/>. Dart's <c>SingleChildStatelessWidget</c>.
/// </summary>
public abstract class SingleChildStatelessWidget : StatelessWidget, ISingleChildWidget
{
    /// <summary>Creates the widget.</summary>
    /// <param name="child">The child used outside a <see cref="MultiProvider"/>, which supplies its own.</param>
    /// <param name="key">The widget key.</param>
    protected SingleChildStatelessWidget(Widget? child = null, Key? key = null) : base(key)
    {
        OwnChild = child;
    }

    internal Widget? OwnChild { get; }

    /// <summary>Builds the widget around <paramref name="child"/>, whoever supplied it.</summary>
    /// <param name="context">The build context.</param>
    /// <param name="child">The child of the constructor or of the surrounding <see cref="MultiProvider"/>.</param>
    public abstract Widget BuildWithChild(BuildContext context, Widget? child);

    /// <inheritdoc />
    public override Widget Build(BuildContext context) => BuildWithChild(context, OwnChild);

    /// <inheritdoc />
    public override Element CreateElement() => new SingleChildStatelessElement(this);
}

/// <summary>The element of a <see cref="SingleChildStatelessWidget"/>.</summary>
/// <param name="widget">The widget this element is created for.</param>
public class SingleChildStatelessElement(SingleChildStatelessWidget widget) : StatelessElement(widget)
{
    private NestedHookElement? _hook;

    /// <inheritdoc />
    protected override void OnMount()
    {
        _hook = Parent as NestedHookElement;
        base.OnMount();
    }

    /// <inheritdoc />
    protected override void OnActivate()
    {
        base.OnActivate();
        _hook = Parent as NestedHookElement ?? _hook;
    }

    /// <inheritdoc />
    public override Widget Build()
        => _hook is null
            ? base.Build()
            : ((SingleChildStatelessWidget)Widget).BuildWithChild(this, _hook.InjectedChild);
}

/// <summary>
/// A <see cref="StatefulWidget"/> with a single child that works both on its own and inside a
/// <see cref="MultiProvider"/>. Its state derives from <see cref="SingleChildState{T}"/>.
/// Dart's <c>SingleChildStatefulWidget</c>.
/// </summary>
public abstract class SingleChildStatefulWidget : StatefulWidget, ISingleChildWidget
{
    /// <summary>Creates the widget.</summary>
    /// <param name="child">The child used outside a <see cref="MultiProvider"/>, which supplies its own.</param>
    /// <param name="key">The widget key.</param>
    protected SingleChildStatefulWidget(Widget? child = null, Key? key = null) : base(key)
    {
        OwnChild = child;
    }

    internal Widget? OwnChild { get; }

    /// <inheritdoc />
    public override Element CreateElement() => new SingleChildStatefulElement(this);
}

/// <summary>The state of a <see cref="SingleChildStatefulWidget"/>. Dart's <c>SingleChildState</c>.</summary>
/// <typeparam name="T">The widget type.</typeparam>
public abstract class SingleChildState<T> : State<T> where T : SingleChildStatefulWidget
{
    /// <summary>Builds the widget around <paramref name="child"/>, whoever supplied it.</summary>
    /// <param name="context">The build context.</param>
    /// <param name="child">The child of the constructor or of the surrounding <see cref="MultiProvider"/>.</param>
    public abstract Widget BuildWithChild(BuildContext context, Widget? child);

    /// <inheritdoc />
    public override Widget Build(BuildContext context)
        => BuildWithChild(
            context,
            context is SingleChildStatefulElement { Hook: { } hook } ? hook.InjectedChild : Widget.OwnChild);
}

/// <summary>The element of a <see cref="SingleChildStatefulWidget"/>.</summary>
/// <param name="widget">The widget this element is created for.</param>
public class SingleChildStatefulElement(SingleChildStatefulWidget widget) : StatefulElement(widget)
{
    internal NestedHookElement? Hook { get; private set; }

    /// <inheritdoc />
    protected override void OnMount()
    {
        Hook = Parent as NestedHookElement;
        base.OnMount();
    }

    /// <inheritdoc />
    protected override void OnActivate()
    {
        base.OnActivate();
        Hook = Parent as NestedHookElement ?? Hook;
    }
}

/// <summary>
/// A <see cref="SingleChildStatelessWidget"/> that delegates to a callback: puts any widget with a child into a
/// <see cref="MultiProvider"/>. Dart's <c>SingleChildBuilder</c>.
/// </summary>
public class SingleChildBuilder : SingleChildStatelessWidget
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the subtree; its second argument is the child.</param>
    /// <param name="child">The child used outside a <see cref="MultiProvider"/>.</param>
    /// <param name="key">The widget key.</param>
    public SingleChildBuilder(TransitionBuilder builder, Widget? child = null, Key? key = null) : base(child, key)
    {
        ArgumentNullException.ThrowIfNull(builder);
        Builder = builder;
    }

    /// <summary>Builds the subtree; its second argument is the child.</summary>
    public TransitionBuilder Builder { get; }

    /// <inheritdoc />
    public override Widget BuildWithChild(BuildContext context, Widget? child) => Builder(context, child);
}
