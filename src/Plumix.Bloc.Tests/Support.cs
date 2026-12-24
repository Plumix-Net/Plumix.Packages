using Plumix.Packages.Testing;
using Plumix.Widgets;

namespace Plumix.Bloc.Tests;

internal sealed class CounterCubit(int seed = 0) : Cubit<int>(seed)
{
    public void Increment() => Emit(State + 1);
}

internal sealed class NameCubit() : Cubit<string>("a")
{
    public void Rename(string name) => Emit(name);
}

/// <summary>
/// Widgets subscribe on Plumix's synchronization context, so they hear of a state in a microtask after it was emitted,
/// as in Flutter.
/// </summary>
public abstract class WidgetTest : IDisposable
{
    private protected WidgetHarness Tester { get; } = new();

    public void Dispose()
    {
        Tester.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>Changes a cubit and runs one frame.</summary>
    private protected void Act(Action action)
    {
        action();
        Tester.Pump();
    }

    private protected static Widget Provide(CounterCubit cubit, Widget child)
        => new BlocProvider<CounterCubit>(value: cubit, child: child);
}
