// Dart parity source (reference): pub.dev/packages/in_app_purchase_android 0.5.5,
// lib/src/in_app_purchase_android_platform.dart (approximate)

namespace Plumix.InAppPurchase;

/// <summary>
/// Google Play: everything but the calls to the Play Billing Library, which <see cref="IBillingClient"/> does.
/// </summary>
internal sealed class GooglePlayInAppPurchase : InAppPurchasePlatform
{
    private const string Source = GooglePlayPurchaseDetails.Source;

    private readonly BillingClientManager _manager;
    private readonly InAppPurchaseAndroidPlatformAddition _addition;
    private readonly Broadcast<IReadOnlyList<PurchaseDetails>> _stream = new();
    private readonly Lock _gate = new();
    private readonly HashSet<string> _toConsume = [];
    private Task _lastUpdate = Task.CompletedTask;

    public GooglePlayInAppPurchase(BillingClientManager manager, InAppPurchaseAndroidPlatformAddition addition)
    {
        _manager = manager;
        _addition = addition;
        manager.PurchasesUpdated += OnPurchasesUpdated;
    }

    public override IObservable<IReadOnlyList<PurchaseDetails>> PurchaseStream => _stream;

    public override Task<bool> IsAvailableAsync() =>
        _manager.RunWithClientNonRetryableAsync(client => Task.FromResult(client.IsReady));

    public override async Task<ProductDetailsResponse> QueryProductDetailsAsync(ISet<string> identifiers)
    {
        string[] ids = [.. identifiers];
        ProductDetailsResult[] results;
        IAPError? error = null;
        try
        {
            // One query per type: Play does not take a mixed list
            results = await Task.WhenAll(
                _manager.RunWithClientAsync(client => client.QueryProductDetailsAsync(ids, ProductType.InApp)),
                _manager.RunWithClientAsync(client => client.QueryProductDetailsAsync(ids, ProductType.Subs)))
                .ConfigureAwait(false);
        }
        catch (InAppPurchaseException e)
        {
            results = [];
            error = e.ToError();
        }

        ProductDetails[] found =
            [.. results.SelectMany(result => result.Products).SelectMany(GooglePlayProductDetails.FromProductDetails)];

        // Dart drops the billing response here: the app would see an outage as "no such products"
        if (found.Length == 0)
            error ??= results.Where(result => result.ResponseCode != BillingResponse.Ok)
                .Select(result => new IAPError(Source, result.ResponseCode.DartName(),
                    result.BillingResult.DebugMessage ?? "")).FirstOrDefault();

        return new ProductDetailsResponse(found, [.. ids.Except(found.Select(product => product.Id))], error);
    }

    public override async Task<bool> BuyNonConsumableAsync(PurchaseParam purchaseParam)
    {
        var play = purchaseParam as GooglePlayPurchaseParam;
        var change = play?.ChangeSubscriptionParam;
        var request = new BillingFlowRequest(purchaseParam.ProductDetails.Id,
            play?.OfferToken ?? (purchaseParam.ProductDetails as GooglePlayProductDetails)?.OfferToken,
            purchaseParam.ApplicationUserName, play?.ObfuscatedProfileId, change?.OldPurchaseDetails.ProductID,
            change?.OldPurchaseDetails.VerificationData.ServerVerificationData, change?.ReplacementMode);

        var result = await _manager.RunWithClientAsync(client => client.LaunchBillingFlowAsync(request))
            .ConfigureAwait(false);
        return result.ResponseCode == BillingResponse.Ok;
    }

    public override Task<bool> BuyConsumableAsync(PurchaseParam purchaseParam, bool autoConsume = true)
    {
        // Dart never takes an id out here: after a cancelled auto-consume purchase it would consume the next one too
        lock (_gate)
            if (autoConsume)
                _toConsume.Add(purchaseParam.ProductDetails.Id);
            else
                _toConsume.Remove(purchaseParam.ProductDetails.Id);

        return BuyNonConsumableAsync(purchaseParam);
    }

    public override async Task CompletePurchaseAsync(PurchaseDetails purchase)
    {
        if (purchase is not GooglePlayPurchaseDetails play)
            throw new ArgumentException("Not a Google Play purchase.", nameof(purchase));

        if (play.IsAcknowledged || play.IsConsumed)
            return;

        var result = await _manager
            .RunWithClientAsync(client => client.AcknowledgePurchaseAsync(play.VerificationData.ServerVerificationData))
            .ConfigureAwait(false);
        if (result.ResponseCode != BillingResponse.Ok)
            throw new InAppPurchaseException(Source, result.ResponseCode.DartName(), result.DebugMessage);

        purchase.PendingCompletePurchase = false;
    }

    public override async Task RestorePurchasesAsync(string? applicationUserName = null)
    {
        var (purchases, errors) = await _addition.QueryOwnedAsync().ConfigureAwait(false);
        if (errors is not null)
            throw new InAppPurchaseException(Source, InAppPurchaseAndroidPlatformAddition.RestoreErrorCode, errors);

        // Dart marks all of them restored; one that is not paid for yet must not look like an entitlement
        foreach (var purchase in purchases)
            if (purchase.Status == PurchaseStatus.Purchased)
                purchase.Status = PurchaseStatus.Restored;

        _stream.Add(purchases);
    }

    public override Task<string> CountryCodeAsync() => _addition.CountryCodeAsync();

    /// <summary>
    /// Reports Play's updates in their order: one that waits for its consumption holds back the next (Dart's
    /// <c>asyncMap</c>). Async void, and awaits without ConfigureAwait, on purpose: observers run on the thread Play
    /// calls back on, and their exceptions surface there.
    /// </summary>
    private async void OnPurchasesUpdated(PurchasesResult result)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task previous;
        lock (_gate)
        {
            previous = _lastUpdate;
            _lastUpdate = done.Task;
        }

        try
        {
            await previous;
            _stream.Add(await ToPurchaseDetailsAsync(result));
        }
        finally
        {
            done.SetResult();
        }
    }

    private async Task<IReadOnlyList<PurchaseDetails>> ToPurchaseDetailsAsync(PurchasesResult result)
    {
        var error = result.ResponseCode == BillingResponse.Ok
            ? null
            : new IAPError(Source, GooglePlayPurchaseDetails.PurchaseErrorCode, result.ResponseCode.DartName(),
                result.BillingResult.DebugMessage);

        GooglePlayPurchaseDetails[] purchases = [.. result.Purchases.SelectMany(GooglePlayPurchaseDetails.FromPurchase)];
        if (purchases.Length == 0)
        {
            // Cancelled, failed or a deferred replacement: one update without a product
            var status = result.ResponseCode switch
            {
                BillingResponse.UserCanceled => PurchaseStatus.Canceled,
                BillingResponse.Ok => PurchaseStatus.Purchased,
                _ => PurchaseStatus.Error
            };
            return [new PurchaseDetails("", "", new PurchaseVerificationData("", "", Source), null, status) { Error = error }];
        }

        foreach (var purchase in purchases)
        {
            purchase.Error = error ?? purchase.Error;
            if (result.ResponseCode == BillingResponse.UserCanceled)
                purchase.Status = PurchaseStatus.Canceled;
        }

        await Task.WhenAll(purchases.Select(MaybeAutoConsumeAsync));
        return purchases;
    }

    private async Task MaybeAutoConsumeAsync(GooglePlayPurchaseDetails purchase)
    {
        lock (_gate)
            if (purchase.Status != PurchaseStatus.Purchased || !_toConsume.Contains(purchase.ProductID))
                return;

        BillingResultWrapper result;
        try
        {
            result = await _addition.ConsumePurchaseAsync(purchase);
        }
        catch (InAppPurchaseException e)
        {
            result = new BillingResultWrapper(BillingResponse.Error, DebugMessage: e.Reason);
        }

        if (result.ResponseCode != BillingResponse.Ok)
        {
            purchase.Status = PurchaseStatus.Error;
            purchase.Error = new IAPError(Source, "consume_purchase_failed", result.ResponseCode.DartName(),
                result.DebugMessage);
        }

        lock (_gate)
            _toConsume.Remove(purchase.ProductID);
    }
}
