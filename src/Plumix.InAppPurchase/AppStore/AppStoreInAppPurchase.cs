// Dart parity source (reference): pub.dev/packages/in_app_purchase_storekit 0.4.16 — the StoreKit 1 path:
// lib/src/in_app_purchase_storekit_platform.dart (_TransactionObserver), darwin/.../InAppPurchasePlugin.swift,
// darwin/.../FIAPaymentQueueHandler.m (approximate)

namespace Plumix.InAppPurchase;

/// <summary>
/// The App Store on StoreKit 1: everything but the calls to StoreKit, which <see cref="IStoreKitApi"/> does. The
/// verification data is the app receipt; the purchase id is the transaction id.
/// </summary>
internal sealed class AppStoreInAppPurchase : InAppPurchasePlatform
{
    private const string Source = AppStorePurchaseDetails.Source;

    private readonly IStoreKitApi _api;
    private readonly Broadcast<IReadOnlyList<PurchaseDetails>> _stream;
    private readonly Lock _gate = new();
    private readonly List<SKPaymentTransactionWrapper> _cache = [];
    private bool _observing;
    private TaskCompletionSource? _restoring;
    private bool _restoredAny;

    public AppStoreInAppPurchase(IStoreKitApi api)
    {
        _api = api;
        _stream = new Broadcast<IReadOnlyList<PurchaseDetails>>(StartObserving, StopObserving);
        api.TransactionsUpdated += OnTransactionsUpdated;
        api.RestoreFinished += OnRestoreFinished;
        api.RestoreFailed += OnRestoreFailed;
        api.ObserveTransactions();
    }

    public override IObservable<IReadOnlyList<PurchaseDetails>> PurchaseStream => _stream;

    public override Task<bool> IsAvailableAsync() => Task.FromResult(_api.CanMakePayments);

    public override async Task<ProductDetailsResponse> QueryProductDetailsAsync(ISet<string> identifiers)
    {
        string[] ids = [.. identifiers];
        SKProductsResult result;
        IAPError? error = null;
        try
        {
            result = await _api.RequestProductsAsync(ids).ConfigureAwait(false);
        }
        catch (InAppPurchaseException e)
        {
            result = new SKProductsResult([], ids);
            error = e.ToError();
        }

        return new ProductDetailsResponse([.. result.Products.Select(AppStoreProductDetails.FromSKProduct)],
            result.Products.Count == 0 ? ids : result.InvalidProductIdentifiers, error);
    }

    public override Task<bool> BuyNonConsumableAsync(PurchaseParam purchaseParam)
    {
        try
        {
            var appStore = purchaseParam as AppStorePurchaseParam;
            AddPayment(new SKPaymentWrapper(purchaseParam.ProductDetails.Id, purchaseParam.ApplicationUserName,
                Quantity: appStore?.Quantity ?? 1,
                SimulatesAskToBuyInSandbox: appStore?.SimulatesAskToBuyInSandbox ?? false,
                PaymentDiscount: appStore?.Discount));
            return Task.FromResult(true);
        }
        catch (InAppPurchaseException e)
        {
            return Task.FromException<bool>(e);
        }
    }

    // StoreKit has no consume step: a consumable is finished like any purchase
    public override Task<bool> BuyConsumableAsync(PurchaseParam purchaseParam, bool autoConsume = true) =>
        BuyNonConsumableAsync(purchaseParam);

    public override Task CompletePurchaseAsync(PurchaseDetails purchase)
    {
        if (purchase is not AppStorePurchaseDetails { SKPaymentTransaction: { } finished })
            throw new ArgumentException("Not an App Store purchase.", nameof(purchase));

        // A cancelled transaction has no id: the product tells it then
        _api.FinishTransactions(transaction => transaction.TransactionIdentifier == finished.TransactionIdentifier
            && (finished.TransactionIdentifier is not null
                || transaction.Payment.ProductIdentifier == finished.Payment.ProductIdentifier));

        purchase.PendingCompletePurchase = false;
        return Task.CompletedTask;
    }

    public override Task RestorePurchasesAsync(string? applicationUserName = null)
    {
        TaskCompletionSource restoring;
        lock (_gate)
        {
            // StoreKit does not say which restore finished: a second one waits for the first
            if (_restoring is not null)
                return _restoring.Task;

            restoring = _restoring = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _restoredAny = false;
        }

        _api.RestoreTransactions(applicationUserName);
        return restoring.Task;
    }

    public override Task<string> CountryCodeAsync() => Task.FromResult(_api.Storefront?.CountryCode ?? "");

    private void AddPayment(SKPaymentWrapper payment)
    {
        if (!_api.IsProductKnown(payment.ProductIdentifier))
            throw new InAppPurchaseException(Source, "storekit_invalid_payment_object", "You have requested a payment for "
                + "an invalid product. Either the product id is not valid or the product has not been queried before.",
                payment);

        if (payment.PaymentDiscount?.InvalidField() is { } field)
            throw new InAppPurchaseException(Source, "storekit_invalid_payment_discount_object", "You have requested a "
                + "payment and specified a payment discount with invalid properties. When specifying a payment discount "
                + $"the '{field}' field is mandatory.", payment);

        if (_api.Transactions.Any(transaction => transaction.Payment.ProductIdentifier == payment.ProductIdentifier))
            throw new InAppPurchaseException(Source, "storekit_duplicate_product_object", "There is a pending transaction "
                + "for the same product. Either wait for it to finish or finish it with CompletePurchaseAsync.", payment);

        _api.AddPayment(payment);
    }

    /// <summary>
    /// The transactions that came while nobody listened go to the first listener. StoreKit itself is observed all the
    /// time: it delivers the unfinished transactions once, right after the app starts.
    /// </summary>
    private void StartObserving()
    {
        SKPaymentTransactionWrapper[] cached;
        lock (_gate)
        {
            _observing = true;
            cached = [.. _cache];
            _cache.Clear();
        }

        if (cached.Length > 0)
            Report(cached);
    }

    private void StopObserving()
    {
        lock (_gate)
            _observing = false;
    }

    private void OnTransactionsUpdated(IReadOnlyList<SKPaymentTransactionWrapper> transactions)
    {
        lock (_gate)
        {
            if (!_observing)
            {
                _cache.AddRange(transactions);
                return;
            }
        }

        Report(transactions);
    }

    private void Report(IReadOnlyList<SKPaymentTransactionWrapper> transactions)
    {
        lock (_gate)
            _restoredAny |= transactions.Any(transaction =>
                transaction.TransactionState == SKPaymentTransactionStateWrapper.Restored);

        var receipt = _api.RetrieveReceipt() ?? "";
        _stream.Add([.. transactions.Select(transaction =>
            AppStorePurchaseDetails.FromSKTransaction(transaction, receipt))]);
    }

    private void OnRestoreFinished()
    {
        TaskCompletionSource? restoring;
        bool nothing;
        lock (_gate)
        {
            restoring = _restoring;
            _restoring = null;
            nothing = restoring is not null && !_restoredAny;
        }

        // An empty list tells the listeners that the restore found nothing
        if (nothing)
            _stream.Add([]);
        restoring?.TrySetResult();
    }

    private void OnRestoreFailed(SKError error, string message)
    {
        TaskCompletionSource? restoring;
        lock (_gate)
        {
            restoring = _restoring;
            _restoring = null;
        }

        restoring?.TrySetException(new InAppPurchaseException(Source, $"{error.Domain}#{error.Code}", message, error));
    }
}
