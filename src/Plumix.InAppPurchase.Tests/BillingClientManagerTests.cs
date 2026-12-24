// Dart parity source (reference): in_app_purchase_android 0.5.5,
// test/billing_client_wrappers/billing_client_manager_test.dart (approximate)

using Xunit;
namespace Plumix.InAppPurchase.Tests;

public class BillingClientManagerTests
{
    private readonly FakeBillingClient _client = new();

    [Fact]
    public void ConnectsOnCreation()
    {
        _ = new BillingClientManager(_client);

        Assert.Equal([BillingChoiceMode.PlayBillingOnly], _client.Connections);
    }

    [Fact]
    public async Task CallsWaitForTheConnection()
    {
        var connected = new TaskCompletionSource<BillingResultWrapper>();
        _client.Connect = () => connected.Task;
        var manager = new BillingClientManager(_client);
        var calls = 0;

        var first = manager.RunWithClientAsync(_ =>
        {
            Interlocked.Increment(ref calls);
            return Task.FromResult(FakeBillingClient.Ok);
        });
        var second = manager.RunWithClientNonRetryableAsync(_ => Task.FromResult(Interlocked.Increment(ref calls)));
        Assert.Equal(0, calls);

        connected.SetResult(FakeBillingClient.Ok);
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(2, calls);
        Assert.Single(_client.Connections);
    }

    [Fact]
    public async Task ReconnectsWhenTheServiceDisconnects()
    {
        var manager = new BillingClientManager(_client);
        await manager.RunWithClientNonRetryableAsync(_ => Task.FromResult(true));

        _client.Disconnect();

        Assert.Equal(2, _client.Connections.Count);
    }

    [Fact]
    public async Task ReconnectsInANewBillingChoiceModeAndKeepsIt()
    {
        var manager = new BillingClientManager(_client);

        await manager.ReconnectWithBillingChoiceModeAsync(BillingChoiceMode.AlternativeBillingOnly);
        Assert.Equal(1, _client.EndedConnections);
        _client.Disconnect();

        Assert.Equal(
        [
            BillingChoiceMode.PlayBillingOnly, BillingChoiceMode.AlternativeBillingOnly,
            BillingChoiceMode.AlternativeBillingOnly
        ], _client.Connections);
    }

    [Fact]
    public async Task ReconnectsAndRetriesACallThatFindsTheServiceDisconnected()
    {
        var manager = new BillingClientManager(_client);
        var calls = 0;

        var result = await manager.RunWithClientAsync(_ => Task.FromResult(new BillingResultWrapper(
            ++calls == 1 ? BillingResponse.ServiceDisconnected : BillingResponse.Ok)));

        Assert.Equal(BillingResponse.Ok, result.ResponseCode);
        Assert.Equal((2, 2), (calls, _client.Connections.Count));
    }

    [Fact]
    public async Task GivesUpWhenItCannotConnect()
    {
        _client.Connect = () => Task.FromResult(new BillingResultWrapper(BillingResponse.BillingUnavailable));
        var manager = new BillingClientManager(_client);

        var result = await manager.RunWithClientAsync(_ =>
            Task.FromResult(new BillingResultWrapper(BillingResponse.ServiceDisconnected)));

        Assert.Equal(BillingResponse.ServiceDisconnected, result.ResponseCode);
        Assert.Equal(2, _client.Connections.Count);
    }

    [Fact]
    public async Task GivesUpWhenTheServiceKeepsDisconnecting()
    {
        var manager = new BillingClientManager(_client);
        var calls = 0;

        var result = await manager.RunWithClientAsync(_ =>
        {
            calls++;
            return Task.FromResult(new BillingResultWrapper(BillingResponse.ServiceDisconnected));
        });

        Assert.Equal(BillingResponse.ServiceDisconnected, result.ResponseCode);
        Assert.Equal(4, calls);
    }

    [Fact]
    public async Task AConnectionThatThrowsDoesNotBlockTheCalls()
    {
        _client.Connect = () => throw new InvalidOperationException();
        var manager = new BillingClientManager(_client);

        Assert.True(await manager.RunWithClientNonRetryableAsync(_ => Task.FromResult(true)));
    }
}
