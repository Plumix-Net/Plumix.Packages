// Ported from provider 6.1.5: test/null_safe/{stream_provider,future_provider}_test.dart

using Plumix.Foundation;
using Plumix.Packages.Testing;
using Plumix.Widgets;
using Xunit;

namespace Plumix.Provider.Tests;

public sealed class AsyncProviderTests : IDisposable
{
    private readonly WidgetHarness _tester = new();
    private readonly Reader<int> _reader = new();

    public void Dispose() => _tester.Dispose();

    private void PumpStream(IObservable<int>? stream, Func<BuildContext, Exception, int>? catchError = null)
        => _tester.PumpWidget(new StreamProvider<int>(
            value: stream,
            initialData: 0,
            catchError: catchError,
            child: _reader.Widget));

    private void PumpFuture(Task<int>? task, int initialData = 0, Func<BuildContext, Exception, int>? catchError = null)
        => _tester.PumpWidget(new FutureProvider<int>(
            value: task,
            initialData: initialData,
            catchError: catchError,
            child: _reader.Widget));

    [Fact]
    public void AChangeOfStreamKeepsTheLastValue()
    {
        var first = new Subject<int>();
        var second = new Subject<int>();
        PumpStream(first);
        first.Add(1);
        _tester.Pump();
        PumpStream(second);
        Assert.Equal((0, 1), (first.Listeners, second.Listeners));
        Assert.Equal(1, _reader.Last);
        second.Add(2);
        _tester.Pump();
        Assert.Equal(2, _reader.Last);
    }

    [Fact]
    public void AStreamIsCreatedLazilyAndCancelled()
    {
        var stream = new Subject<int>();
        int creations = 0;
        Widget Tree(Widget child) => new StreamProvider<int>(
            create: _ =>
            {
                creations++;
                return stream;
            },
            initialData: -1,
            child: child);
        _tester.PumpWidget(Tree(new Leaf()));
        Assert.Equal(0, creations);
        _tester.PumpWidget(Tree(_reader.Widget));
        Assert.Equal((1, 1, -1), (creations, stream.Listeners, _reader.Last));
        _tester.PumpWidget(new Leaf());
        Assert.Equal(0, stream.Listeners);
    }

    [Fact]
    public void AStreamMayEmitOnAnotherThread()
    {
        var stream = new Subject<int>();
        PumpStream(stream);
        var thread = new Thread(() => stream.Add(5));
        thread.Start();
        thread.Join();
        Assert.False(_tester.HasScheduledBuild);
        _tester.Pump();
        Assert.Equal(5, _reader.Last);
    }

    [Fact]
    public void AStreamErrorIsReportedOrCaught()
    {
        var stream = new Subject<int>();
        PumpStream(stream);
        stream.AddError(new FormatException("bad"));
        Exception error = Assert.IsType<FlutterError>(Assert.Single(_tester.TakeErrors()));
        Assert.StartsWith("An exception was thrown by Subject`1 listened by", error.Message);

        // The callback of the first subscription stays with it, as in Dart.
        _tester.PumpWidget(new Leaf());
        PumpStream(stream, (_, exception) => exception.Message.Length);
        stream.AddError(new FormatException("four"));
        _tester.Pump();
        Assert.Equal(4, _reader.Last);
    }

    [Fact]
    public void NullSourcesKeepTheInitialData()
    {
        PumpStream(null);
        _tester.PumpWidget(new Leaf());
        PumpFuture(null, 42);
        Assert.Equal([0, 42], _reader.Values);
    }

    [Fact]
    public void ACompletedTaskStillAnswersAsynchronously()
    {
        PumpFuture(Task.FromResult(42));
        Assert.Equal(0, _reader.Values[0]);
        _tester.PumpUntil(() => _reader.Last == 42);
        Assert.Equal([0, 42], _reader.Values);
    }

    [Fact]
    public void AReplacedTaskIsIgnored()
    {
        var first = new TaskCompletionSource<int>();
        var second = new TaskCompletionSource<int>();
        PumpFuture(first.Task);
        PumpFuture(second.Task, 1);
        Assert.Equal(0, _reader.Last);
        first.SetResult(1);
        _tester.Pump();
        Assert.Equal(0, _reader.Last);
        second.SetResult(2);
        _tester.PumpUntil(() => _reader.Last == 2);
    }

    [Fact]
    public void AChangeOfTaskKeepsTheLastValue()
    {
        PumpFuture(Task.FromResult(1));
        _tester.PumpUntil(() => _reader.Last == 1);
        var second = new TaskCompletionSource<int>();
        PumpFuture(second.Task);
        Assert.Equal(1, _reader.Last);
        second.SetResult(2);
        _tester.PumpUntil(() => _reader.Last == 2);
    }

    [Fact]
    public void ATaskFailureIsReportedOrCaught()
    {
        var failing = new TaskCompletionSource<int>();
        PumpFuture(failing.Task);
        failing.SetException(new FormatException("bad"));
        Exception error = Assert.Throws<FlutterError>(_tester.Pump);
        Assert.StartsWith("An exception was thrown by Task`1 listened by", error.Message);

        PumpFuture(Task.FromException<int>(new FormatException("four")), 0, (_, e) => e.Message.Length);
        _tester.PumpUntil(() => _reader.Last == 4);
    }

    [Fact]
    public void ATaskIsStartedLazily()
    {
        int starts = 0;
        Widget Tree(Widget child) => new FutureProvider<int>(
            create: _ =>
            {
                starts++;
                return Task.FromResult(24);
            },
            initialData: 42,
            child: child);
        _tester.PumpWidget(Tree(new Leaf()));
        Assert.Equal(0, starts);
        _tester.PumpWidget(Tree(_reader.Widget));
        _tester.PumpUntil(() => _reader.Last == 24);
        Assert.Equal(1, starts);
    }
}
