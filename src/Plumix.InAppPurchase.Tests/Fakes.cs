// Dart parity source (reference): in_app_purchase_storekit 0.4.16, test/fakes/fake_storekit_platform.dart,
// test/store_kit_wrappers/sk_test_stub_objects.dart; in_app_purchase_android 0.5.5, test/billing_client_wrappers/*
// (approximate)

namespace Plumix.InAppPurchase.Tests;

/// <summary>Collects what a stream sends.</summary>
internal sealed class Recorder<T> : IObserver<T>
{
    public List<T> Events { get; } = [];

    public Action<T>? Next { get; init; }

    public void OnNext(T value)
    {
        Events.Add(value);
        Next?.Invoke(value);
    }

    public void OnError(Exception error)
    {
    }

    public void OnCompleted()
    {
    }
}

/// <summary>Play Billing with answers set by the test.</summary>
internal sealed class FakeBillingClient : IBillingClient
{
    public static readonly BillingResultWrapper Ok = new(BillingResponse.Ok, DebugMessage: "dummy message");

    public event Action<PurchasesResult>? PurchasesUpdated;

    public event Action<GooglePlayUserChoiceDetails>? UserChoiceSelected;

    public event Action? Disconnected;

    public List<BillingChoiceMode> Connections { get; } = [];

    public int EndedConnections { get; private set; }

    public List<BillingFlowRequest> Flows { get; } = [];

    public List<string> Consumed { get; } = [];

    public List<string> Acknowledged { get; } = [];

    public Func<Task<BillingResultWrapper>> Connect { get; set; } = () => Task.FromResult(Ok);

    public Func<ProductType, ProductDetailsResult> Products { get; set; } = _ => new ProductDetailsResult(Ok, []);

    public Func<ProductType, PurchasesResult> Purchases { get; set; } = _ => new PurchasesResult(Ok, []);

    public Func<BillingFlowRequest, BillingResultWrapper> Launch { get; set; } = _ => Ok;

    public Func<string, Task<BillingResultWrapper>> Consume { get; set; } = _ => Task.FromResult(Ok);

    public BillingResultWrapper Acknowledge { get; set; } = Ok;

    public BillingConfigResult Config { get; set; } = new(Ok, "US");

    public HashSet<BillingClientFeature> Features { get; } = [];

    public InAppMessageResultWrapper Message { get; set; } = new(InAppMessageResponse.NoActionNeeded);

    public bool IsReady { get; set; } = true;

    public void Update(BillingResultWrapper result, params PurchaseWrapper[] purchases) =>
        PurchasesUpdated?.Invoke(new PurchasesResult(result, purchases));

    public void SelectUserChoice(GooglePlayUserChoiceDetails details) => UserChoiceSelected?.Invoke(details);

    public void Disconnect() => Disconnected?.Invoke();

    public Task<BillingResultWrapper> StartConnectionAsync(BillingChoiceMode mode)
    {
        Connections.Add(mode);
        return Connect();
    }

    public void EndConnection() => EndedConnections++;

    public Task<ProductDetailsResult> QueryProductDetailsAsync(IReadOnlyList<string> productIds, ProductType type) =>
        Run(() => Products(type));

    public Task<BillingResultWrapper> LaunchBillingFlowAsync(BillingFlowRequest request)
    {
        Flows.Add(request);
        return Run(() => Launch(request));
    }

    public Task<PurchasesResult> QueryPurchasesAsync(ProductType type) => Run(() => Purchases(type));

    public Task<BillingResultWrapper> ConsumeAsync(string purchaseToken)
    {
        Consumed.Add(purchaseToken);
        return Consume(purchaseToken);
    }

    public Task<BillingResultWrapper> AcknowledgePurchaseAsync(string purchaseToken)
    {
        Acknowledged.Add(purchaseToken);
        return Task.FromResult(Acknowledge);
    }

    public bool IsFeatureSupported(BillingClientFeature feature) => Features.Contains(feature);

    public Task<BillingConfigResult> GetBillingConfigAsync() => Task.FromResult(Config);

    public Task<BillingResultWrapper> IsAlternativeBillingOnlyAvailableAsync() => Task.FromResult(Ok);

    public Task<BillingResultWrapper> ShowAlternativeBillingOnlyInformationDialogAsync() =>
        Task.FromResult(new BillingResultWrapper(BillingResponse.UserCanceled));

    public Task<AlternativeBillingOnlyReportingDetailsWrapper> CreateAlternativeBillingOnlyReportingDetailsAsync() =>
        Task.FromResult(new AlternativeBillingOnlyReportingDetailsWrapper(BillingResponse.Ok, "debug", "abc123"));

    public Task<InAppMessageResultWrapper> ShowInAppMessagesAsync() => Task.FromResult(Message);

    private static async Task<T> Run<T>(Func<T> answer)
    {
        await Task.CompletedTask;
        return answer();
    }
}

/// <summary>Play products and purchases of Dart's tests.</summary>
internal static class Play
{
    public static readonly ProductDetailsWrapper OneTimeProduct = new("productId", ProductType.InApp, "title", "name",
        "description", new OneTimePurchaseOfferDetailsWrapper("$100", 100_000_000, "USD"));

    public static readonly ProductDetailsWrapper Subscription = new("productId", ProductType.Subs, "title", "name",
        "description", SubscriptionOfferDetails:
        [
            new SubscriptionOfferDetailsWrapper("basePlanId", "offerId", ["offerTags"], "offerToken",
                [
                    new PricingPhaseWrapper(1, "P1W", "Free", 0, "USD", RecurrenceMode.FiniteRecurring),
                    new PricingPhaseWrapper(0, "P1Y", "$29.99", 29_990_000, "USD", RecurrenceMode.InfiniteRecurring)
                ], new InstallmentPlanDetailsWrapper(1, 2)),
            new SubscriptionOfferDetailsWrapper("basePlanId", null, [], "baseToken",
                [new PricingPhaseWrapper(0, "P1Y", "$29.99", 29_990_000, "USD", RecurrenceMode.InfiniteRecurring)])
        ]);

    public static readonly PurchaseWrapper Purchase = new("orderId", "packageName", 0, "purchaseToken", "signature",
        ["productId"], false, "json", true, PurchaseStateWrapper.Purchased, "dummy payload", "Account101", "Profile103");

    public static readonly PurchaseWrapper Unacknowledged = Purchase with { IsAcknowledged = false };

    public static GooglePlayProductDetails OneTime => GooglePlayProductDetails.FromProductDetails(OneTimeProduct)[0];
}

/// <summary>StoreKit that sells three products and answers payments at once.</summary>
internal sealed class FakeStoreKitApi : IStoreKitApi
{
    public static readonly SKPriceLocaleWrapper DollarLocale = new("$", "USD", "US");

    public static readonly SKProductDiscountWrapper Discount = new("1.0", DollarLocale, 1,
        SKProductDiscountPaymentMode.PayUpFront, new SKProductSubscriptionPeriodWrapper(1, SKSubscriptionPeriodUnit.Month),
        "id", SKProductDiscountType.Subscription);

    public static readonly SKProductWrapper Product = new("123", "title", "description", DollarLocale, "1.0",
        "com.group", new SKProductSubscriptionPeriodWrapper(1, SKSubscriptionPeriodUnit.Month), Discount, [Discount]);

    public static readonly SKPaymentDiscountWrapper PaymentDiscount = new("dummy-discount-identifier",
        "KEYIDTEST1", "00000000-0000-0000-0000-000000000000", "dummy-signature-string", 1231231231);

    public event Action<IReadOnlyList<SKPaymentTransactionWrapper>>? TransactionsUpdated;

    public event Action? RestoreFinished;

    public event Action<SKError, string>? RestoreFailed;

    public Dictionary<string, SKProductWrapper> ValidProducts { get; } = new()
    {
        ["123"] = Product,
        ["456"] = Product with { ProductIdentifier = "456", PriceLocale = new SKPriceLocaleWrapper("", "EUR", "FR") },
        ["789"] = Product with { ProductIdentifier = "789", LocalizedDescription = "" }
    };

    public List<SKPaymentTransactionWrapper> Queue { get; } = [];

    public List<SKPaymentTransactionWrapper> Finished { get; } = [];

    public List<SKPaymentWrapper> Payments { get; } = [];

    public string? Receipt { get; set; } = "dummy base64data";

    /// <summary>The error a payment fails with.</summary>
    public SKError? PaymentError { get; set; }

    public SKError? RestoreError { get; set; }

    public bool HoldRestore { get; set; }

    public int Restores { get; private set; }

    public InAppPurchaseException? ProductsException { get; set; }

    public InAppPurchaseException? RefreshException { get; set; }

    public List<string> Sheets { get; } = [];

    public SKPaymentQueueDelegateWrapper? Delegate { get; private set; }

    public bool Observed { get; private set; }

    public bool CanMakePayments => true;

    public SKStorefrontWrapper? Storefront { get; set; } = new("USA", "LL");

    public IReadOnlyList<SKPaymentTransactionWrapper> Transactions => Queue;

    public static SKPaymentTransactionWrapper Transaction(string product, SKPaymentTransactionStateWrapper state,
        string? id = null, SKError? error = null) => new(new SKPaymentWrapper(product), state,
        TransactionTimeStamp: 123123.121, TransactionIdentifier: id, Error: error);

    public void Update(params SKPaymentTransactionWrapper[] transactions) => TransactionsUpdated?.Invoke(transactions);

    public void FinishRestore() => RestoreFinished?.Invoke();

    public void ObserveTransactions() => Observed = true;

    public string? RetrieveReceipt() => Receipt;

    public Task RefreshReceiptAsync()
    {
        if (RefreshException is not null)
            return Task.FromException(RefreshException);
        Receipt = "refreshed receipt data";
        return Task.CompletedTask;
    }

    public Task<SKProductsResult> RequestProductsAsync(IReadOnlyList<string> identifiers) => ProductsException is null
        ? Task.FromResult(new SKProductsResult(
            [.. identifiers.Where(ValidProducts.ContainsKey).Select(id => ValidProducts[id])],
            [.. identifiers.Where(id => !ValidProducts.ContainsKey(id))]))
        : Task.FromException<SKProductsResult>(ProductsException);

    public bool IsProductKnown(string productIdentifier) => ValidProducts.ContainsKey(productIdentifier);

    public void AddPayment(SKPaymentWrapper payment)
    {
        Payments.Add(payment);
        var pending = new SKPaymentTransactionWrapper(payment, SKPaymentTransactionStateWrapper.Purchasing);
        Update(pending);

        var done = PaymentError is null
            ? pending with
            {
                TransactionState = SKPaymentTransactionStateWrapper.Purchased, TransactionIdentifier = "T1",
                TransactionTimeStamp = 123123.121
            }
            : pending with { TransactionState = SKPaymentTransactionStateWrapper.Failed, Error = PaymentError };
        Queue.Add(done);
        Update(done);
    }

    public void FinishTransactions(Func<SKPaymentTransactionWrapper, bool> matches)
    {
        foreach (var transaction in Queue.Where(matches).ToList())
        {
            Queue.Remove(transaction);
            Finished.Add(transaction);
        }
    }

    public void RestoreTransactions(string? applicationUserName)
    {
        Restores++;
        if (HoldRestore)
            return;

        if (RestoreError is not null)
        {
            RestoreFailed?.Invoke(RestoreError, "restore failed");
            return;
        }

        if (Queue.Count > 0)
            Update([.. Queue]);
        FinishRestore();
    }

    public void PresentCodeRedemptionSheet() => Sheets.Add("code redemption");

    public void ShowPriceConsentIfNeeded() => Sheets.Add("price consent");

    public void SetDelegate(SKPaymentQueueDelegateWrapper? value) => Delegate = value;
}
