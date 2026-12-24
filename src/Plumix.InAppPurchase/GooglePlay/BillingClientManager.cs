// Dart parity source (reference): pub.dev/packages/in_app_purchase_android 0.5.5,
// lib/src/billing_client_wrappers/billing_client_manager.dart (approximate)

namespace Plumix.InAppPurchase;

/// <summary>
/// Keeps the connection to Play Billing: connects on creation and after every disconnect, makes calls wait for the
/// connection, and retries a call that finds it lost. Dart's <c>BillingClientManager</c>, without <c>dispose</c> (the
/// platform lives as long as the process) and without the pending-purchase parameters, which only its raw wrapper
/// library exposes.
/// </summary>
internal sealed class BillingClientManager
{
    /// <summary>
    /// Dart retries without end, and hangs on a device without Google Play, where every call answers "disconnected".
    /// </summary>
    private const int MaxRetries = 3;

    private readonly IBillingClient _client;
    private readonly Lock _gate = new();
    private BillingChoiceMode _mode = BillingChoiceMode.PlayBillingOnly;
    private Task<BillingResultWrapper>? _ready;

    public BillingClientManager(IBillingClient client)
    {
        _client = client;
        client.PurchasesUpdated += result => PurchasesUpdated?.Invoke(result);
        client.UserChoiceSelected += UserChoiceDetails.Add;
        client.Disconnected += () => _ = ConnectAsync();
        _ = ConnectAsync();
    }

    public event Action<PurchasesResult>? PurchasesUpdated;

    public Broadcast<GooglePlayUserChoiceDetails> UserChoiceDetails { get; } = new();

    /// <summary>Runs a call; when Play answers "disconnected", reconnects and runs it again.</summary>
    public async Task<T> RunWithClientAsync<T>(Func<IBillingClient, Task<T>> action) where T : IHasBillingResponse
    {
        await ReadyAsync().ConfigureAwait(false);

        for (var retry = 0;; retry++)
        {
            var result = await action(_client).ConfigureAwait(false);
            if (result.ResponseCode != BillingResponse.ServiceDisconnected || retry == MaxRetries)
                return result;

            var connected = await ConnectAsync().ConfigureAwait(false);
            if (connected.ResponseCode != BillingResponse.Ok)
                return result;
        }
    }

    /// <summary>Runs a call whose answer has no billing response, once.</summary>
    public async Task<T> RunWithClientNonRetryableAsync<T>(Func<IBillingClient, Task<T>> action)
    {
        await ReadyAsync().ConfigureAwait(false);
        return await action(_client).ConfigureAwait(false);
    }

    /// <summary>Ends the connection and connects again in the new mode.</summary>
    public async Task ReconnectWithBillingChoiceModeAsync(BillingChoiceMode mode)
    {
        Task running;
        lock (_gate)
        {
            _mode = mode;
            running = _ready ?? Task.CompletedTask;
        }

        // A connection still starting has the old mode: ending it completes it, then the next one starts
        _client.EndConnection();
        await running.ConfigureAwait(false);
        await ConnectAsync().ConfigureAwait(false);
    }

    private Task<BillingResultWrapper> ReadyAsync()
    {
        lock (_gate)
            if (_ready is not null)
                return _ready;

        return ConnectAsync();
    }

    private Task<BillingResultWrapper> ConnectAsync()
    {
        TaskCompletionSource<BillingResultWrapper> ready;
        BillingChoiceMode mode;
        lock (_gate)
        {
            if (_ready is { IsCompleted: false } connecting)
                return connecting;

            ready = new TaskCompletionSource<BillingResultWrapper>(TaskCreationOptions.RunContinuationsAsynchronously);
            _ready = ready.Task;
            mode = _mode;
        }

        _ = StartAsync(ready, mode);
        return ready.Task;
    }

    private async Task StartAsync(TaskCompletionSource<BillingResultWrapper> ready, BillingChoiceMode mode)
    {
        BillingResultWrapper result;
        try
        {
            result = await _client.StartConnectionAsync(mode).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // whatever failed, the calls waiting for the connection must go on
        catch (Exception e)
#pragma warning restore CA1031
        {
            result = new BillingResultWrapper(BillingResponse.Error, DebugMessage: e.Message);
        }

        ready.TrySetResult(result);
    }
}
