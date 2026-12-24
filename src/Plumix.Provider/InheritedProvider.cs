// Dart parity source (reference): pub.dev/packages/provider 6.1.5 (src/inherited_provider.dart)

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Provider;

/// <summary>
/// The build context handed to <c>startListening</c>: the place in the tree where a value is provided, with the
/// means to tell its readers that the value changed. Dart's <c>InheritedContext</c>.
/// </summary>
/// <typeparam name="T">The provided type.</typeparam>
public interface IInheritedContext<out T> : BuildContext
{
    /// <summary>
    /// The provided value. Reading it creates the value if it is still lazy and starts listening to it.
    /// </summary>
    T Value { get; }

    /// <summary>Whether <see cref="Value"/> was already created; reading this never creates it.</summary>
    bool HasValue { get; }

    /// <summary>Marks the provider as changed: every widget that watches it rebuilds in the next frame.</summary>
    void MarkNeedsNotifyDependents();
}

internal interface IInheritedProvider
{
    Widget BuildProvider(Widget? child, Key? key);
}

/// <summary>
/// The generic implementation behind every provider: exposes a value to the subtree, creates it lazily, listens to
/// it and disposes of it. Use it to write providers of your own; apps normally use <see cref="Provider{T}"/>,
/// <see cref="ChangeNotifierProvider{T}"/> and the others. Dart's <c>InheritedProvider</c>.
/// </summary>
/// <typeparam name="T">The provided type; readers look it up by this exact type.</typeparam>
public class InheritedProvider<T> : SingleChildStatelessWidget, IInheritedProvider
{
    private readonly bool? _lazy;

    /// <summary>Creates a value, then exposes it to the subtree.</summary>
    /// <param name="create">Creates the value, once, when it is first read (see <paramref name="lazy"/>).</param>
    /// <param name="update">
    /// Computes the value from the previous one; called again whenever the provider rebuilds or something it
    /// watches changes. Either this or <paramref name="create"/> is required.
    /// </param>
    /// <param name="updateShouldNotify">Whether a value returned by <paramref name="update"/> rebuilds the readers;
    /// by default, when it is not equal to the previous one.</param>
    /// <param name="debugCheckInvalidValueType">Rejects values that this kind of provider cannot follow.</param>
    /// <param name="startListening">Subscribes to the value when it is first read; returns the unsubscriber.</param>
    /// <param name="dispose">Disposes of the value when the provider leaves the tree.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="lazy">Pass <c>false</c> to create the value at once instead of on the first read.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public InheritedProvider(
        Func<BuildContext, T>? create = null,
        Func<BuildContext, T?, T>? update = null,
        Func<T, T, bool>? updateShouldNotify = null,
        Action<T>? debugCheckInvalidValueType = null,
        Func<IInheritedContext<T>, T, Action>? startListening = null,
        Action<BuildContext, T>? dispose = null,
        TransitionBuilder? builder = null,
        bool? lazy = null,
        Widget? child = null,
        Key? key = null)
        : this(
            new CreateDelegate<T>(
                create,
                update,
                updateShouldNotify,
                debugCheckInvalidValueType,
                startListening,
                dispose),
            builder,
            lazy,
            child,
            key)
    {
    }

    /// <summary>Exposes an existing value to the subtree. The provider never disposes of it.</summary>
    /// <param name="value">The value.</param>
    /// <param name="updateShouldNotify">Whether replacing the value rebuilds the readers; by default, when the new
    /// one is not equal to the previous one.</param>
    /// <param name="startListening">Subscribes to the value when it is first read; returns the unsubscriber.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="lazy">Pass <c>false</c> to start listening at once instead of on the first read.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public InheritedProvider(
        T value,
        Func<T, T, bool>? updateShouldNotify = null,
        Func<IInheritedContext<T>, T, Action>? startListening = null,
        TransitionBuilder? builder = null,
        bool? lazy = null,
        Widget? child = null,
        Key? key = null)
        : this(new ValueDelegate<T>(value, updateShouldNotify, startListening), builder, lazy, child, key)
    {
    }

    private protected InheritedProvider(
        ProviderDelegate<T> providerDelegate,
        TransitionBuilder? builder,
        bool? lazy,
        Widget? child,
        Key? key)
        : base(child, key)
    {
        Delegate = providerDelegate;
        Builder = builder;
        _lazy = lazy;
    }

    /// <summary>
    /// Builds the subtree with a context below the provider, so it can read the value; takes the child as its
    /// second argument.
    /// </summary>
    public TransitionBuilder? Builder { get; }

    internal ProviderDelegate<T> Delegate { get; }

    internal bool IsEager => _lazy == false;

    /// <inheritdoc />
    public override Element CreateElement() => new InheritedProviderElement(this);

    /// <inheritdoc />
    public override Widget BuildWithChild(BuildContext context, Widget? child) => BuildProvider(child, null);

    /// <inheritdoc />
    public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
    {
        base.DebugFillProperties(properties);
        Delegate.DebugFillProperties(properties);
    }

    Widget IInheritedProvider.BuildProvider(Widget? child, Key? key) => BuildProvider(child, key);

    private InheritedProviderScope<T> BuildProvider(Widget? child, Key? key)
    {
        Widget? scoped = child;
        if (Builder is { } builder)
        {
            scoped = new Builder(context => builder(context, child));
        }

        return new InheritedProviderScope<T>(
            this,
            scoped ?? throw new InvalidOperationException(
                $"{ToStringShort()} used outside of MultiProvider must specify a child"),
            key);
    }
}

/// <summary>Shows the state of the value in the diagnostics of the provider, not only in those of its scope.</summary>
internal sealed class InheritedProviderElement(SingleChildStatelessWidget widget) : SingleChildStatelessElement(widget)
{
    public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
    {
        base.DebugFillProperties(properties);
        VisitChildren(child => child.DebugFillProperties(properties));
    }
}

/// <summary>The inherited widget readers depend on. Dart's <c>_InheritedProviderScope</c>.</summary>
internal sealed class InheritedProviderScope<T>(InheritedProvider<T> owner, Widget child, Key? key)
    : InheritedWidget(child, key)
{
    public InheritedProvider<T> Owner { get; } = owner;

    /// <summary>Never by itself: the element decides, from what the delegate says.</summary>
    public override bool UpdateShouldNotify(InheritedWidget oldWidget) => false;

    public override Element CreateElement() => new InheritedProviderScopeElement<T>(this);
}

/// <summary>What a widget selected from a provider, and when those selectors go stale.</summary>
internal sealed class SelectorDependency<T>
{
    public bool ShouldClearSelectors { get; set; }

    public bool ClearScheduled { get; set; }

    /// <summary>Each returns whether the part it reads differs from what the widget was built with.</summary>
    public List<SelectorAspect<T>> Selectors { get; } = [];
}

internal delegate bool SelectorAspect<in T>(T value);

/// <summary>Holds the value, its subscription and its readers. Dart's <c>_InheritedProviderScopeElement</c>.</summary>
internal sealed class InheritedProviderScopeElement<T> : InheritedElement, IInheritedContext<T>
{
    /// <summary>The dependency of a widget that watches the whole value.</summary>
    private static readonly object WholeValue = new();

    private readonly ProviderDelegateState<T> _delegateState;
    private bool _shouldNotifyDependents;
    private bool _updatedShouldNotify;
    private bool _isBuildFromExternalSources;

    public InheritedProviderScopeElement(InheritedProviderScope<T> widget) : base(widget)
    {
        _delegateState = widget.Owner.Delegate.CreateState(this);
    }

    public InheritedProvider<T> Provider => ((InheritedProviderScope<T>)Widget).Owner;

    /// <summary>Off while a listener is being attached: a value that notifies at once must not mark the tree.</summary>
    public bool IsNotifyDependentsEnabled { get; set; } = true;

    /// <summary>On inside <c>create</c>, which runs once and so must not subscribe to anything.</summary>
    public bool IsInheritLocked { get; set; }

    public T Value => _delegateState.Value;

    public bool HasValue => _delegateState.HasValue;

    /// <summary>A provider that reads its own type means the one above it.</summary>
    public override InheritedElement? GetElementForInheritedWidgetOfExactType<TWidget>()
    {
        if (typeof(TWidget) != Widget.GetType())
        {
            return base.GetElementForInheritedWidgetOfExactType<TWidget>();
        }

        InheritedElement? result = null;
        VisitAncestorElements(parent =>
        {
            result = parent.Widget is TWidget && parent is InheritedElement scope
                ? scope
                : parent.GetElementForInheritedWidgetOfExactType<TWidget>();
            return false;
        });
        return result;
    }

    public override TWidget? DependOnInheritedWidgetOfExactType<TWidget>(object? aspect = null) where TWidget : class
    {
        if (typeof(TWidget) != Widget.GetType())
        {
            return base.DependOnInheritedWidgetOfExactType<TWidget>(aspect);
        }

        return GetElementForInheritedWidgetOfExactType<TWidget>() is { } ancestor
            ? DependOnInheritedElement(ancestor, aspect) as TWidget
            : null;
    }

    public override InheritedWidget DependOnInheritedElement(InheritedElement ancestor, object? aspect = null)
    {
        if (IsInheritLocked)
        {
            throw new FlutterError(
                "Tried to listen to an InheritedWidget in a life-cycle that will never be called again.\n"
                + "This error typically happens when calling Provider.Of with `listen` set to true (context.Watch), "
                + "in the `create` callback of a provider.\n"
                + "It is called only once in the lifetime of the widget, so there is no way to handle an update of "
                + "what it listened to.\n"
                + "To fix, consider:\n"
                + "- passing `listen: false` to Provider.Of (context.Read)\n"
                + "- using a provider that handles updates (like ProxyProvider).");
        }

        return base.DependOnInheritedElement(ancestor, aspect);
    }

    public override void Reassemble()
    {
        base.Reassemble();
        if (HasValue && Value is IReassembleHandler handler)
        {
            handler.Reassemble();
        }
    }

    public override void UpdateDependencies(Element dependent, object? aspect)
    {
        object? dependencies = GetDependencies(dependent);
        if (dependencies is not null and not SelectorDependency<T>)
        {
            // Once subscribed to everything, a widget stays subscribed to everything.
            return;
        }

        if (aspect is not SelectorAspect<T> selector)
        {
            SetDependencies(dependent, WholeValue);
            return;
        }

        var dependency = dependencies as SelectorDependency<T> ?? new SelectorDependency<T>();
        if (dependency.ShouldClearSelectors)
        {
            dependency.ShouldClearSelectors = false;
            dependency.Selectors.Clear();
        }

        if (!dependency.ClearScheduled)
        {
            // Selectors of one build pile up; the first one of the next build starts afresh.
            dependency.ClearScheduled = true;
            EventLoop.ScheduleMicrotask(() =>
            {
                dependency.ClearScheduled = false;
                dependency.ShouldClearSelectors = true;
            });
        }

        dependency.Selectors.Add(selector);
        SetDependencies(dependent, dependency);
    }

    public override void NotifyDependent(InheritedWidget oldWidget, Element dependent)
    {
        bool shouldNotify = false;
        switch (GetDependencies(dependent))
        {
            case null:
                break;
            case SelectorDependency<T> dependency:
                // Select cannot be used in DidChangeDependencies, so a dependent that rebuilds anyway needs no answer.
                if (dependent.Dirty)
                {
                    return;
                }

                T value = Value;
                using (ProviderDebugState.EnterSelector())
                {
                    shouldNotify = dependency.Selectors.Exists(hasChanged => hasChanged(value));
                }

                break;
            default:
                shouldNotify = true;
                break;
        }

        if (shouldNotify)
        {
            dependent.DidChangeDependencies();
        }
    }

    public override void Update(Widget newWidget)
    {
        ProviderDelegate<T> newDelegate = ((InheritedProviderScope<T>)newWidget).Owner.Delegate;
        if (Provider.Delegate.GetType() != newDelegate.GetType())
        {
            throw new InvalidOperationException(
                $"Rebuilt {Provider.ToStringShort()} using a different constructor.\n"
                + "This is likely a mistake and is unsupported.\n"
                + "If you're in this situation, consider passing a `key` unique to each individual constructor.");
        }

        _isBuildFromExternalSources = true;
        _updatedShouldNotify = _delegateState.WillUpdateDelegate(newDelegate);
        base.Update(newWidget);
        _updatedShouldNotify = false;
    }

    public override void Updated(ProxyWidget oldWidget)
    {
        base.Updated(oldWidget);
        if (_updatedShouldNotify)
        {
            NotifyClients(oldWidget);
        }
    }

    public override void DidChangeDependencies()
    {
        _isBuildFromExternalSources = true;
        base.DidChangeDependencies();
    }

    public override Widget Build()
    {
        if (Provider.IsEager)
        {
            _ = Value;
        }

        _delegateState.Build(_isBuildFromExternalSources);
        _isBuildFromExternalSources = false;
        if (_shouldNotifyDependents)
        {
            _shouldNotifyDependents = false;
            NotifyClients((ProxyWidget)Widget);
        }

        return base.Build();
    }

    public override void Unmount()
    {
        _delegateState.Dispose();
        base.Unmount();
    }

    public void MarkNeedsNotifyDependents()
    {
        if (!IsNotifyDependentsEnabled)
        {
            return;
        }

        MarkNeedsBuild();
        _shouldNotifyDependents = true;
    }

    /// <summary>Notifies in the build that is running, for a value replaced by <c>update</c>.</summary>
    public void NotifyDependentsInThisBuild() => _shouldNotifyDependents = true;

    public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
    {
        base.DebugFillProperties(properties);
        _delegateState.DebugFillProperties(properties);
    }
}
