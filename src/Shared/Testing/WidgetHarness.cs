// C#-only: the part of flutter_test's WidgetTester the packages need, on Plumix's public API. It inflates a widget
// under a RootWidget and rebuilds it; there is no view, so nothing is laid out or painted and leaves must be
// render-free (Probe, Leaf).

using System.Reflection;
using System.Runtime.CompilerServices;
using Plumix.Foundation;
using Plumix.Widgets;
using Xunit;

// The microtask queue and the error handlers are process-wide.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Plumix.Packages.Testing;

internal sealed class WidgetHarness : IDisposable
{
    private readonly BuildOwner _owner = new(focusManager: new FocusManager());
    private readonly List<Exception> _errors = [];
    private readonly FlutterExceptionHandler? _previousOnError = FlutterError.OnError;
    private readonly ErrorWidgetBuilder _previousErrorBuilder = ErrorWidget.Builder;
    private RootElement? _root;

    public WidgetHarness()
    {
        FlutterError.OnError = details => _errors.Add(
            details.Exception as Exception ?? new InvalidOperationException(details.ToString()));
        ErrorWidget.Builder = static _ => new Leaf();
    }

    /// <summary>Whether something asked for a new frame since the last pump.</summary>
    public bool HasScheduledBuild { get; private set; }

    /// <summary>Inflates or updates the tree, then lets microtasks and the rebuilds they ask for run.</summary>
    public void PumpWidget(Widget widget)
    {
        // xunit sets its own context for the test method; it would run continuations on worker threads.
        SynchronizationContext.SetSynchronizationContext(null);
        _owner.OnBuildScheduled = () => HasScheduledBuild = true;
        _root = new RootWidget(widget).Attach(_owner, _root);
        Pump();
    }

    /// <summary>One frame: microtasks, then dirty elements, then the unmounting of what left the tree.</summary>
    public void Pump()
    {
        EventLoop.FlushMicrotasks();
        HasScheduledBuild = false;
        _owner.BuildScope(_root!);
        _owner.FinalizeTree();
        EventLoop.FlushMicrotasks();
        if (_errors.Count > 0)
        {
            Exception error = _errors[0];
            _errors.Clear();
            throw error;
        }
    }

    /// <summary>Returns the errors reported since the last pump and forgets them.</summary>
    public IReadOnlyList<Exception> TakeErrors()
    {
        Exception[] errors = [.. _errors];
        _errors.Clear();
        return errors;
    }

    /// <summary>Pumps until <paramref name="condition"/> holds, for work that finishes on other threads.</summary>
    public void PumpUntil(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "The condition was not met in five seconds.");
            Thread.Sleep(1);
            Pump();
        }
    }

    public void Dispose()
    {
        if (_root is not null)
        {
            _ = new RootWidget(new Leaf()).Attach(_owner, _root);
            _owner.BuildScope(_root);
            _owner.FinalizeTree();
        }

        EventLoop.FlushMicrotasks();
        FlutterError.OnError = _previousOnError;
        ErrorWidget.Builder = _previousErrorBuilder;
    }

    /// <summary>
    /// Plumix refuses to queue a microtask before a host is installed, and the seam is internal. The harness is the
    /// host here: it drains the queue itself, so posting does nothing.
    /// </summary>
    [ModuleInitializer]
    internal static void InstallHost()
    {
        Assembly plumix = typeof(Widget).Assembly;
        Type contract = plumix.GetType("Plumix.IPlatformThread", throwOnError: true)!;
        plumix.GetType("Plumix.PlatformThread", throwOnError: true)!
            .GetProperty("Current", BindingFlags.Static | BindingFlags.NonPublic)!
            .SetValue(null, DispatchProxy.Create(contract, typeof(IdleHost)));
    }
}

/// <summary>Implements <c>IPlatformThread</c> at run time; public because the proxy type derives from it.</summary>
public class IdleHost : DispatchProxy
{
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => null;
}

/// <summary>A widget with nothing below it and nothing to render.</summary>
internal sealed class Leaf(Key? key = null) : Widget(key)
{
    public override Element CreateElement() => new LeafElement(this);

    private sealed class LeafElement(Leaf widget) : Element(widget);
}

/// <summary>Runs a callback on every build and counts the builds.</summary>
internal sealed class Probe(Action<BuildContext>? onBuild = null, Widget? child = null, Key? key = null)
    : StatelessWidget(key)
{
    public int Builds { get; private set; }

    /// <summary>The context of the last build, for reads outside of it.</summary>
    public BuildContext Context { get; private set; } = null!;

    public override Widget Build(BuildContext context)
    {
        Builds++;
        Context = context;
        onBuild?.Invoke(context);
        return child ?? new Leaf();
    }
}
