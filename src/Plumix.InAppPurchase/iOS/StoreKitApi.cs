// Dart parity source (reference): pub.dev/packages/in_app_purchase_storekit 0.4.16 — the StoreKit 1 host:
// darwin/.../InAppPurchasePlugin.swift, FIAPaymentQueueHandler.m, FIAPRequestHandler.m, FIAPReceiptManager.m,
// FIAPPaymentQueueDelegate.m, FIAObjectTranslator.m (approximate)

#pragma warning disable CA1422 // StoreKit 1 is deprecated from iOS 18 yet supported; StoreKit 2 is Swift-only API

using Foundation;
using StoreKit;

namespace Plumix.InAppPurchase;

/// <summary>
/// StoreKit 1: <c>SKProductsRequest</c> for products, <c>SKPaymentQueue</c> for payments, one transaction observer.
/// </summary>
#pragma warning disable CA1001 // the observer lives as long as the process: the platform instance is never disposed
internal sealed class StoreKitApi : IStoreKitApi
#pragma warning restore CA1001
{
    private const string Source = AppStorePurchaseDetails.Source;
    private const double ReferenceDateToUnixEpoch = 978_307_200;

    private readonly Lock _gate = new();
    private readonly Dictionary<string, SKProduct> _products = [];

    /// <summary>Keeps the requests' delegates alive: StoreKit holds them weakly.</summary>
    private readonly HashSet<NSObject> _requests = [];

    private readonly TransactionObserver _observer;
    private QueueDelegate? _delegate;

    public StoreKitApi() => _observer = new TransactionObserver(this);

    public event Action<IReadOnlyList<SKPaymentTransactionWrapper>>? TransactionsUpdated;

    public event Action? RestoreFinished;

    public event Action<SKError, string>? RestoreFailed;

    public bool CanMakePayments => SKPaymentQueue.CanMakePayments;

    public SKStorefrontWrapper? Storefront =>
        SKPaymentQueue.DefaultQueue.Storefront is { } storefront ? ToStorefront(storefront) : null;

    public IReadOnlyList<SKPaymentTransactionWrapper> Transactions =>
        [.. SKPaymentQueue.DefaultQueue.Transactions.Select(ToTransaction)];

    public void ObserveTransactions() => SKPaymentQueue.DefaultQueue.AddTransactionObserver(_observer);

    public string? RetrieveReceipt()
    {
        // Null in a fresh sandbox or simulator install: there is no receipt yet
        var url = NSBundle.MainBundle.AppStoreReceiptUrl;
        using var data = url is null ? null : NSData.FromUrl(url);
        return data?.GetBase64EncodedString(NSDataBase64EncodingOptions.None);
    }

    public Task RefreshReceiptAsync()
    {
        var request = new SKReceiptRefreshRequest();
        var handler = new ReceiptHandler(this);
        request.Delegate = handler;
        Start(request, handler);
        return handler.Task;
    }

    public Task<SKProductsResult> RequestProductsAsync(IReadOnlyList<string> identifiers)
    {
        var request = new SKProductsRequest(new NSSet<NSString>(identifiers.Select(id => new NSString(id)).ToArray()));
        var handler = new ProductsHandler(this);
        request.Delegate = handler;
        Start(request, handler);
        return handler.Task;
    }

    public bool IsProductKnown(string productIdentifier)
    {
        lock (_gate)
            return _products.ContainsKey(productIdentifier);
    }

    public void AddPayment(SKPaymentWrapper payment)
    {
        SKProduct product;
        lock (_gate)
            product = _products[payment.ProductIdentifier];

        var native = SKMutablePayment.PaymentWithProduct(product);
        native.ApplicationUsername = payment.ApplicationUsername;
        native.Quantity = payment.Quantity;
        native.SimulatesAskToBuyInSandbox = payment.SimulatesAskToBuyInSandbox;
        if (payment.PaymentDiscount is { } discount)
            native.PaymentDiscount = new SKPaymentDiscount(discount.Identifier, discount.KeyIdentifier,
                new NSUuid(discount.Nonce), discount.Signature, NSNumber.FromInt64(discount.Timestamp));

        SKPaymentQueue.DefaultQueue.AddPayment(native);
    }

    public void FinishTransactions(Func<SKPaymentTransactionWrapper, bool> matches)
    {
        // Finishing a transaction that is still purchasing throws
        foreach (var transaction in SKPaymentQueue.DefaultQueue.Transactions)
            if (transaction.TransactionState != SKPaymentTransactionState.Purchasing && matches(ToTransaction(transaction)))
                SKPaymentQueue.DefaultQueue.FinishTransaction(transaction);
    }

    public void RestoreTransactions(string? applicationUserName)
    {
        if (applicationUserName is null)
            SKPaymentQueue.DefaultQueue.RestoreCompletedTransactions();
        else
            SKPaymentQueue.DefaultQueue.RestoreCompletedTransactions(applicationUserName);
    }

#pragma warning disable CA1416 // missing on Mac Catalyst, which has its own TFM: a net-ios build never runs there
    public void PresentCodeRedemptionSheet() =>
        NSRunLoop.Main.BeginInvokeOnMainThread(() => SKPaymentQueue.DefaultQueue.PresentCodeRedemptionSheet());

    public void ShowPriceConsentIfNeeded() =>
        NSRunLoop.Main.BeginInvokeOnMainThread(() => SKPaymentQueue.DefaultQueue.ShowPriceConsentIfNeeded());
#pragma warning restore CA1416

    public void SetDelegate(SKPaymentQueueDelegateWrapper? value)
    {
        // The queue holds its delegate weakly
        _delegate = value is null ? null : new QueueDelegate(value);
        SKPaymentQueue.DefaultQueue.Delegate = _delegate;
    }

    private void Start(SKRequest request, NSObject handler)
    {
        lock (_gate)
            _requests.Add(handler);
        request.Start();
    }

    private void Finished(NSObject handler)
    {
        lock (_gate)
            _requests.Remove(handler);
    }

    private static InAppPurchaseException Failure(string code, NSError error) =>
        new(Source, code, error.LocalizedDescription, ToError(error));

    private static SKStorefrontWrapper ToStorefront(SKStorefront storefront) =>
        new(storefront.CountryCode, storefront.Identifier);

    private static SKPaymentTransactionWrapper ToTransaction(SKPaymentTransaction transaction) => new(
        ToPayment(transaction.Payment), transaction.TransactionState switch
        {
            SKPaymentTransactionState.Purchasing => SKPaymentTransactionStateWrapper.Purchasing,
            SKPaymentTransactionState.Purchased => SKPaymentTransactionStateWrapper.Purchased,
            SKPaymentTransactionState.Failed => SKPaymentTransactionStateWrapper.Failed,
            SKPaymentTransactionState.Restored => SKPaymentTransactionStateWrapper.Restored,
            SKPaymentTransactionState.Deferred => SKPaymentTransactionStateWrapper.Deferred,
            _ => SKPaymentTransactionStateWrapper.Unspecified
        },
        transaction.OriginalTransaction is { } original ? ToTransaction(original) : null,
        transaction.TransactionDate is { } date ? date.SecondsSinceReferenceDate + ReferenceDateToUnixEpoch : null,
        transaction.TransactionIdentifier,
        transaction.Error is { } error ? ToError(error) : null);

    private static SKPaymentWrapper ToPayment(SKPayment payment) => new(payment.ProductIdentifier,
        payment.ApplicationUsername, payment.RequestData?.ToString(NSStringEncoding.UTF8), (int) payment.Quantity,
        payment.SimulatesAskToBuyInSandbox, payment.PaymentDiscount is { } discount
            ? new SKPaymentDiscountWrapper(discount.Identifier, discount.KeyIdentifier,
                discount.Nonce.AsString().ToLowerInvariant(), discount.Signature, discount.Timestamp.Int64Value)
            : null);

    private static SKError ToError(NSError error) => new((int) error.Code, error.Domain, ToDictionary(error.UserInfo));

    private static Dictionary<string, object?> ToDictionary(NSDictionary? dictionary)
    {
        var values = new Dictionary<string, object?>();
        if (dictionary is not null)
            foreach (var (key, value) in dictionary)
                values[key.Description] = ToValue(value);
        return values;
    }

    private static object? ToValue(NSObject? value) => value switch
    {
        null => null,
        NSError error => ToError(error),
        NSUrl url => url.AbsoluteString,
        NSNumber number => number.ObjCType switch
        {
            "d" or "f" => number.DoubleValue,
            _ => number.Int64Value
        },
        NSString text => text.ToString(),
        NSArray array => ToList(array),
        NSDictionary dictionary => ToDictionary(dictionary),
        _ => value.Description
    };

    private static List<object?> ToList(NSArray array)
    {
        var values = new List<object?>();
        for (nuint index = 0; index < array.Count; index++)
            values.Add(ToValue(array.GetItem<NSObject>(index)));
        return values;
    }

    private static SKProductWrapper ToProduct(SKProduct product)
    {
        using var formatter = new NSNumberFormatter
        {
            NumberStyle = NSNumberFormatterStyle.Currency,
            Locale = product.PriceLocale
        };

        return new SKProductWrapper(product.ProductIdentifier, product.LocalizedTitle ?? "",
            product.LocalizedDescription ?? "", ToLocale(product.PriceLocale), product.Price.Description,
            product.SubscriptionGroupIdentifier,
            product.SubscriptionPeriod is { } period ? ToPeriod(period) : null,
            product.IntroductoryPrice is { } introductory ? ToDiscount(introductory) : null,
            [.. (product.Discounts ?? []).Select(ToDiscount)])
        {
            FormattedPrice = formatter.StringFromNumber(product.Price)
        };
    }

    private static SKPriceLocaleWrapper ToLocale(NSLocale locale) =>
        new(locale.CurrencySymbol ?? "", locale.CurrencyCode ?? "", locale.CountryCode ?? "");

    private static SKProductSubscriptionPeriodWrapper ToPeriod(SKProductSubscriptionPeriod period) =>
        new((int) period.NumberOfUnits, period.Unit switch
        {
            SKProductPeriodUnit.Day => SKSubscriptionPeriodUnit.Day,
            SKProductPeriodUnit.Week => SKSubscriptionPeriodUnit.Week,
            SKProductPeriodUnit.Month => SKSubscriptionPeriodUnit.Month,
            _ => SKSubscriptionPeriodUnit.Year
        });

    private static SKProductDiscountWrapper ToDiscount(SKProductDiscount discount) => new(discount.Price.Description,
        ToLocale(discount.PriceLocale), (int) discount.NumberOfPeriods, discount.PaymentMode switch
        {
            StoreKit.SKProductDiscountPaymentMode.PayUpFront => SKProductDiscountPaymentMode.PayUpFront,
            StoreKit.SKProductDiscountPaymentMode.FreeTrial => SKProductDiscountPaymentMode.FreeTrial,
            _ => SKProductDiscountPaymentMode.PayAsYouGo
        }, ToPeriod(discount.SubscriptionPeriod), discount.Identifier,
        discount.Type == StoreKit.SKProductDiscountType.Subscription
            ? SKProductDiscountType.Subscription
            : SKProductDiscountType.Introductory);

    private sealed class ProductsHandler(StoreKitApi owner) : SKProductsRequestDelegate
    {
        private readonly TaskCompletionSource<SKProductsResult> _done =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<SKProductsResult> Task => _done.Task;

        public override void ReceivedResponse(SKProductsRequest request, SKProductsResponse response)
        {
            var products = response.Products ?? [];
            lock (owner._gate)
                foreach (var product in products)
                    owner._products[product.ProductIdentifier] = product;

            _done.TrySetResult(new SKProductsResult([.. products.Select(ToProduct)], response.InvalidProducts ?? []));
        }

        public override void RequestFailed(SKRequest request, NSError error)
        {
            _done.TrySetException(Failure("storekit_getproductrequest_platform_error", error));
            owner.Finished(this);
        }

        public override void RequestFinished(SKRequest request) => owner.Finished(this);
    }

    private sealed class ReceiptHandler(StoreKitApi owner) : SKRequestDelegate
    {
        private readonly TaskCompletionSource _done = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Task => _done.Task;

        public override void RequestFailed(SKRequest request, NSError error)
        {
            _done.TrySetException(Failure("storekit_refreshreceiptrequest_platform_error", error));
            owner.Finished(this);
        }

        public override void RequestFinished(SKRequest request)
        {
            _done.TrySetResult();
            owner.Finished(this);
        }
    }

    private sealed class TransactionObserver(StoreKitApi owner) : SKPaymentTransactionObserver
    {
        public override void UpdatedTransactions(SKPaymentQueue queue, SKPaymentTransaction[] transactions) =>
            owner.TransactionsUpdated?.Invoke([.. transactions.Select(ToTransaction)]);

        public override void RestoreCompletedTransactionsFinished(SKPaymentQueue queue) =>
            owner.RestoreFinished?.Invoke();

        public override void RestoreCompletedTransactionsFailedWithError(SKPaymentQueue queue, NSError error) =>
            owner.RestoreFailed?.Invoke(ToError(error), error.LocalizedDescription);

        // A purchase the user started on the App Store page goes on, as in the Dart plugin
        public override bool ShouldAddStorePayment(SKPaymentQueue queue, SKPayment payment, SKProduct product)
        {
            lock (owner._gate)
                owner._products[product.ProductIdentifier] = product;
            return true;
        }
    }

    private sealed class QueueDelegate(SKPaymentQueueDelegateWrapper wrapper) : SKPaymentQueueDelegate
    {
        public override bool ShouldContinueTransaction(SKPaymentQueue paymentQueue, SKPaymentTransaction transaction,
            SKStorefront newStorefront) =>
            wrapper.ShouldContinueTransaction(ToTransaction(transaction), ToStorefront(newStorefront));

        public override bool ShouldShowPriceConsent(SKPaymentQueue paymentQueue) => wrapper.ShouldShowPriceConsent();
    }
}
