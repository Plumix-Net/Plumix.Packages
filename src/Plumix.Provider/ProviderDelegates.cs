// Dart parity source (reference): pub.dev/packages/provider 6.1.5 (src/inherited_provider.dart,
// src/deferred_inherited_provider.dart): the delegates that own the value

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Provider;

/// <summary>What a provider was configured with. Dart's <c>_Delegate</c>.</summary>
internal abstract class ProviderDelegate<T>
{
    public abstract ProviderDelegateState<T> CreateState(InheritedProviderScopeElement<T> element);

    public virtual void DebugFillProperties(DiagnosticPropertiesBuilder properties)
    {
    }
}

/// <summary>The value and its subscription while the provider is in the tree. Dart's <c>_DelegateState</c>.</summary>
internal abstract class ProviderDelegateState<T>(InheritedProviderScopeElement<T> element)
{
    protected InheritedProviderScopeElement<T> Element { get; } = element;

    protected Action? RemoveListener { get; set; }

    public abstract T Value { get; }

    public abstract bool HasValue { get; }

    /// <summary>Called before the provider's widget is replaced; returns whether the readers must rebuild.</summary>
    public virtual bool WillUpdateDelegate(ProviderDelegate<T> newDelegate) => false;

    public virtual void Build(bool isBuildFromExternalSources)
    {
    }

    public virtual void Dispose() => StopListening();

    public virtual void DebugFillProperties(DiagnosticPropertiesBuilder properties)
    {
    }

    protected void StopListening()
    {
        Action? removeListener = RemoveListener;
        RemoveListener = null;
        removeListener?.Invoke();
    }

    /// <summary>
    /// Subscribes unless already subscribed. A value that notifies while the listener is being attached marks
    /// nothing: whoever is reading gets the latest value anyway.
    /// </summary>
    protected void EnsureListening(Func<Action>? startListening)
    {
        if (RemoveListener is not null || startListening is null)
        {
            return;
        }

        Element.IsNotifyDependentsEnabled = false;
        try
        {
            RemoveListener = startListening()
                             ?? throw new InvalidOperationException("startListening must return an unsubscriber.");
        }
        finally
        {
            Element.IsNotifyDependentsEnabled = true;
        }
    }

    /// <summary>Runs a <c>create</c> callback, in which listening to other providers is an error.</summary>
    protected TValue RunCreate<TValue>(Func<BuildContext, TValue> create)
    {
        Element.IsInheritLocked = true;
        try
        {
            using (ProviderDebugState.EnterUpdate(isUpdate: false))
            {
                return create(Element);
            }
        }
        finally
        {
            Element.IsInheritLocked = false;
        }
    }

    protected static void AddNotLoaded(DiagnosticPropertiesBuilder properties, string name)
        => properties.Add(new FlagProperty(name, value: true, ifTrue: "<not yet loaded>", showName: true));

    protected void AddListening(DiagnosticPropertiesBuilder properties)
        => properties.Add(new FlagProperty(
            "",
            value: RemoveListener is not null,
            ifTrue: "listening to value",
            defaultValue: false));
}

/// <summary>Creates and updates the value. Dart's <c>_CreateInheritedProvider</c>.</summary>
internal sealed class CreateDelegate<T> : ProviderDelegate<T>
{
    public CreateDelegate(
        Func<BuildContext, T>? create,
        Func<BuildContext, T?, T>? update,
        Func<T, T, bool>? updateShouldNotify,
        Action<T>? checkValueType,
        Func<IInheritedContext<T>, T, Action>? startListening,
        Action<BuildContext, T>? dispose)
    {
        if (create is null && update is null)
        {
            throw new ArgumentException("Either `create` or `update` is required.", nameof(create));
        }

        Create = create;
        Update = update;
        UpdateShouldNotify = updateShouldNotify;
        CheckValueType = checkValueType;
        StartListening = startListening;
        Dispose = dispose;
    }

    public Func<BuildContext, T>? Create { get; }

    public Func<BuildContext, T?, T>? Update { get; }

    public Func<T, T, bool>? UpdateShouldNotify { get; }

    public Action<T>? CheckValueType { get; }

    public Func<IInheritedContext<T>, T, Action>? StartListening { get; }

    public Action<BuildContext, T>? Dispose { get; }

    public override ProviderDelegateState<T> CreateState(InheritedProviderScopeElement<T> element)
        => new State(element);

    private sealed class State(InheritedProviderScopeElement<T> element) : ProviderDelegateState<T>(element)
    {
        private bool _didInitValue;
        private T? _value;
        private Exception? _initError;
        private CreateDelegate<T>? _previousDelegate;

        private CreateDelegate<T> Delegate => (CreateDelegate<T>)Element.Provider.Delegate;

        public override bool HasValue => _didInitValue;

        public override T Value
        {
            get
            {
                if (_initError is not null)
                {
                    throw new InvalidOperationException(
                        "Tried to read a provider that threw during the creation of its value.\n"
                        + $"The exception occurred during the creation of type {typeof(T)}.\n\n{_initError}",
                        _initError);
                }

                if (!_didInitValue)
                {
                    _didInitValue = true;
                    InitValue();
                }

                CreateDelegate<T> current = Delegate;
                EnsureListening(
                    current.StartListening is { } startListening ? () => startListening(Element, _value!) : null);
                return _value!;
            }
        }

        public override void Build(bool isBuildFromExternalSources)
        {
            CreateDelegate<T> current = Delegate;

            // `update` runs only when the provider was rebuilt or something it watches changed: a mere
            // MarkNeedsNotifyDependents rebuilds the element too and must not call it.
            if (isBuildFromExternalSources && _didInitValue && _initError is null && current.Update is { } update)
            {
                T previous = _value!;
                using (ProviderDebugState.EnterUpdate(isUpdate: true))
                {
                    _value = update(Element, previous);
                }

                bool shouldNotify = current.UpdateShouldNotify?.Invoke(previous, _value)
                                    ?? !EqualityComparer<T>.Default.Equals(previous, _value);
                if (shouldNotify)
                {
                    current.CheckValueType?.Invoke(_value);
                    StopListening();
                    _previousDelegate?.Dispose?.Invoke(Element, previous);
                    Element.NotifyDependentsInThisBuild();
                }
            }

            _previousDelegate = current;
        }

        public override void Dispose()
        {
            base.Dispose();
            if (_didInitValue && _initError is null)
            {
                Delegate.Dispose?.Invoke(Element, _value!);
            }
        }

        public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
        {
            if (_didInitValue && _initError is null)
            {
                properties.Add(new DiagnosticsProperty<T>("value", _value));
                AddListening(properties);
            }
            else
            {
                AddNotLoaded(properties, "value");
            }
        }

        private void InitValue()
        {
            CreateDelegate<T> current = Delegate;
            if (current.Create is { } create)
            {
                try
                {
                    _value = RunCreate(create);
                }
                catch (Exception error)
                {
                    _initError = error;
                    throw;
                }

                current.CheckValueType?.Invoke(_value);
            }

            if (current.Update is { } update)
            {
                using (ProviderDebugState.EnterUpdate(isUpdate: true))
                {
                    _value = update(Element, _value);
                }

                current.CheckValueType?.Invoke(_value);
            }
        }
    }
}

/// <summary>Exposes a value that belongs to someone else. Dart's <c>_ValueInheritedProvider</c>.</summary>
internal sealed class ValueDelegate<T>(
    T value,
    Func<T, T, bool>? updateShouldNotify,
    Func<IInheritedContext<T>, T, Action>? startListening) : ProviderDelegate<T>
{
    public T Value { get; } = value;

    public Func<T, T, bool>? UpdateShouldNotify { get; } = updateShouldNotify;

    public Func<IInheritedContext<T>, T, Action>? StartListening { get; } = startListening;

    public override ProviderDelegateState<T> CreateState(InheritedProviderScopeElement<T> element)
        => new State(element);

    public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
        => properties.Add(new DiagnosticsProperty<T>("value", Value));

    private sealed class State(InheritedProviderScopeElement<T> element) : ProviderDelegateState<T>(element)
    {
        private ValueDelegate<T> Delegate => (ValueDelegate<T>)Element.Provider.Delegate;

        public override bool HasValue => true;

        public override T Value
        {
            get
            {
                ValueDelegate<T> current = Delegate;
                EnsureListening(
                    current.StartListening is { } startListening ? () => startListening(Element, current.Value) : null);
                return current.Value;
            }
        }

        public override bool WillUpdateDelegate(ProviderDelegate<T> newDelegate)
        {
            ValueDelegate<T> current = Delegate;
            T newValue = ((ValueDelegate<T>)newDelegate).Value;
            bool shouldNotify = current.UpdateShouldNotify?.Invoke(current.Value, newValue)
                                ?? !EqualityComparer<T>.Default.Equals(newValue, current.Value);
            if (shouldNotify)
            {
                StopListening();
            }

            return shouldNotify;
        }

        public override void DebugFillProperties(DiagnosticPropertiesBuilder properties) => AddListening(properties);
    }
}

/// <summary>
/// A provider that listens to one object and exposes another. Dart's <c>_DeferredDelegate</c>; one class covers both
/// of its subclasses, told apart by whether <c>create</c> is set.
/// </summary>
internal abstract class DeferredDelegate<TController, TResult>(
    Func<TResult, TResult, bool>? updateShouldNotify,
    DeferredStartListening<TController, TResult> startListening) : ProviderDelegate<TResult>
{
    public Func<TResult, TResult, bool>? UpdateShouldNotify { get; } = updateShouldNotify;

    public DeferredStartListening<TController, TResult> StartListening { get; } = startListening;
}

internal abstract class DeferredDelegateState<TController, TResult>(InheritedProviderScopeElement<TResult> element)
    : ProviderDelegateState<TResult>(element)
{
    private TResult? _value;
    private bool _hasValue;

    protected abstract TController Controller { get; }

    protected TResult? LoadedValue => _value;

    public override bool HasValue => _hasValue;

    public override TResult Value
    {
        get
        {
            var current = (DeferredDelegate<TController, TResult>)Element.Provider.Delegate;
            EnsureListening(() => current.StartListening(Element, SetState, Controller, _value));
            if (!_hasValue)
            {
                throw new InvalidOperationException(
                    "The callback `startListening` was called, but it left "
                    + $"DeferredInheritedProvider<{typeof(TController)}, {typeof(TResult)}> without a value.\n"
                    + "It must call `setState` at least once the very first time the value is requested:\n"
                    + "if (!context.HasValue) setState(myInitialValue);");
            }

            return _value!;
        }
    }

    private void SetState(TResult value)
    {
        if (_hasValue)
        {
            var current = (DeferredDelegate<TController, TResult>)Element.Provider.Delegate;
            bool shouldNotify = current.UpdateShouldNotify?.Invoke(_value!, value)
                                ?? !EqualityComparer<TResult>.Default.Equals(_value, value);
            if (shouldNotify)
            {
                Element.MarkNeedsNotifyDependents();
            }
        }

        _hasValue = true;
        _value = value;
    }
}

/// <summary>Dart's <c>_CreateDeferredInheritedProvider</c>.</summary>
internal sealed class CreateDeferredDelegate<TController, TResult>(
    Func<BuildContext, TController> create,
    Action<BuildContext, TController>? dispose,
    Func<TResult, TResult, bool>? updateShouldNotify,
    DeferredStartListening<TController, TResult> startListening)
    : DeferredDelegate<TController, TResult>(updateShouldNotify, startListening)
{
    public Func<BuildContext, TController> Create { get; } = create;

    public Action<BuildContext, TController>? Dispose { get; } = dispose;

    public override ProviderDelegateState<TResult> CreateState(InheritedProviderScopeElement<TResult> element)
        => new State(element);

    private sealed class State(InheritedProviderScopeElement<TResult> element)
        : DeferredDelegateState<TController, TResult>(element)
    {
        private bool _didCreate;
        private TController? _controller;

        private CreateDeferredDelegate<TController, TResult> Delegate
            => (CreateDeferredDelegate<TController, TResult>)Element.Provider.Delegate;

        protected override TController Controller
        {
            get
            {
                if (!_didCreate)
                {
                    _controller = RunCreate(Delegate.Create);
                    _didCreate = true;
                }

                return _controller!;
            }
        }

        public override void Dispose()
        {
            base.Dispose();
            if (_didCreate)
            {
                Delegate.Dispose?.Invoke(Element, _controller!);
            }
        }

        public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
        {
            if (RemoveListener is not null)
            {
                properties.Add(new DiagnosticsProperty<TController>("controller", _controller));
                properties.Add(new DiagnosticsProperty<TResult>("value", LoadedValue));
            }
            else
            {
                AddNotLoaded(properties, "controller");
                AddNotLoaded(properties, "value");
            }
        }
    }
}

/// <summary>Dart's <c>_ValueDeferredInheritedProvider</c>.</summary>
internal sealed class ValueDeferredDelegate<TController, TResult>(
    TController value,
    Func<TResult, TResult, bool>? updateShouldNotify,
    DeferredStartListening<TController, TResult> startListening)
    : DeferredDelegate<TController, TResult>(updateShouldNotify, startListening)
{
    public TController Value { get; } = value;

    public override ProviderDelegateState<TResult> CreateState(InheritedProviderScopeElement<TResult> element)
        => new State(element);

    public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
        => properties.Add(new DiagnosticsProperty<TController>("controller", Value));

    private sealed class State(InheritedProviderScopeElement<TResult> element)
        : DeferredDelegateState<TController, TResult>(element)
    {
        protected override TController Controller
            => ((ValueDeferredDelegate<TController, TResult>)Element.Provider.Delegate).Value;

        public override bool WillUpdateDelegate(ProviderDelegate<TResult> newDelegate)
        {
            TController newValue = ((ValueDeferredDelegate<TController, TResult>)newDelegate).Value;
            if (EqualityComparer<TController>.Default.Equals(Controller, newValue))
            {
                return false;
            }

            StopListening();
            return true;
        }

        public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
        {
            if (RemoveListener is not null)
            {
                properties.Add(new DiagnosticsProperty<TResult>("value", LoadedValue));
            }
            else
            {
                AddNotLoaded(properties, "value");
            }
        }
    }
}

/// <summary>
/// Dart's debug globals (<c>_debugIsSelecting</c>, <c>debugIsInInheritedProviderUpdate</c>), per thread: only the
/// framework thread builds, but tests run trees on several.
/// </summary>
internal static class ProviderDebugState
{
    [ThreadStatic]
    private static bool _isSelecting;

    [ThreadStatic]
    private static bool _isInUpdate;

    public static bool IsSelecting => _isSelecting;

    public static bool IsInUpdate => _isInUpdate;

    public static Scope EnterSelector()
    {
        var scope = new Scope(_isSelecting, _isInUpdate);
        _isSelecting = true;
        return scope;
    }

    public static Scope EnterUpdate(bool isUpdate)
    {
        var scope = new Scope(_isSelecting, _isInUpdate);
        _isInUpdate = isUpdate;
        return scope;
    }

    internal readonly struct Scope(bool wasSelecting, bool wasInUpdate) : IDisposable
    {
        public void Dispose()
        {
            _isSelecting = wasSelecting;
            _isInUpdate = wasInUpdate;
        }
    }
}
