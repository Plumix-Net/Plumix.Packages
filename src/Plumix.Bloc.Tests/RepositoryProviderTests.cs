// Ported from flutter_bloc 9.1.1: test/repository_provider_test.dart, test/multi_repository_provider_test.dart

using Plumix.Foundation;
using Plumix.Packages.Testing;
using Plumix.Widgets;
using Xunit;

namespace Plumix.Bloc.Tests;

public sealed class RepositoryProviderTests : WidgetTest
{
    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    public void Lazy_DecidesWhenTheRepositoryIsCreated(bool? lazy)
    {
        bool isCreated = false;
        Tester.PumpWidget(new RepositoryProvider<Repository>(
            create: _ =>
            {
                isCreated = true;
                return new Repository(0);
            },
            lazy: lazy,
            child: new Leaf()));

        Assert.Equal(lazy == false, isCreated);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheRepositoryIsProvided(bool isGiven)
    {
        var repository = new Repository(0);
        var probe = new Probe(context =>
        {
            Assert.Same(repository, RepositoryProvider<Repository>.Of(context));
            Assert.Same(repository, context.Read<Repository>());
        });
        Tester.PumpWidget(isGiven
            ? new RepositoryProvider<Repository>(value: repository, child: probe)
            : new RepositoryProvider<Repository>(create: _ => repository, child: probe));

        Assert.Equal(1, probe.Builds);
    }

    [Fact]
    public void Of_ThrowsAFlutterErrorWithoutAProvider()
    {
        var error = Assert.Throws<FlutterError>(
            () => Tester.PumpWidget(new Probe(context => RepositoryProvider<Repository>.Of(context))));

        Assert.StartsWith(
            "RepositoryProvider.Of() called with a context that does not contain a repository of type Repository.",
            error.Message);
    }

    [Theory]
    [InlineData("Of", new[] { 0 })]
    [InlineData("OfListen", new[] { 0, 1 })]
    [InlineData("Watch", new[] { 0, 1 })]
    public void OnlyListeningReadersRebuildForAnotherRepository(string reader, int[] expected)
    {
        List<int> seen = [];
        var probe = new Probe(context => seen.Add((reader switch
        {
            "Of" => RepositoryProvider<Repository>.Of(context),
            "OfListen" => RepositoryProvider<Repository>.Of(context, listen: true),
            _ => context.Watch<Repository>(),
        }).Data));

        Tester.PumpWidget(new RepositoryProvider<Repository>(value: new Repository(0), child: probe));
        Tester.PumpWidget(new RepositoryProvider<Repository>(value: new Repository(1), child: probe));

        Assert.Equal(expected, seen);
    }

    [Fact]
    public void Dispose_IsCalledWithTheRepository()
    {
        var repository = new Repository(0);
        List<Repository> disposed = [];
        Tester.PumpWidget(new RepositoryProvider<Repository>(
            create: _ => repository,
            dispose: disposed.Add,
            child: new Probe(context => context.Read<Repository>())));
        Assert.Empty(disposed);

        Tester.PumpWidget(new Leaf());

        Assert.Equal([repository], disposed);
    }

    [Fact]
    public void MultiRepositoryProvider_ProvidesEveryRepository()
    {
        string? seen = null;
        Tester.PumpWidget(new MultiRepositoryProvider(
            providers:
            [
                new RepositoryProvider<Repository>(create: _ => new Repository(7)),
                new RepositoryProvider<string>(create: context => $"after {context.Read<Repository>().Data}"),
            ],
            child: new Probe(context => seen = context.Read<string>())));

        Assert.Equal("after 7", seen);
    }

    private sealed class Repository(int data)
    {
        public int Data { get; } = data;
    }
}
