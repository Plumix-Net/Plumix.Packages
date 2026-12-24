// Dart parity source (reference): in_app_purchase_android 0.5.5, test/in_app_purchase_android_platform_test.dart,
// test/in_app_purchase_android_platform_addition_test.dart, test/billing_client_wrappers/product_details_wrapper_test.dart,
// test/billing_client_wrappers/purchase_wrapper_test.dart (approximate)

using Xunit;
namespace Plumix.InAppPurchase.Tests;

public class GooglePlayTests
{
    private static readonly Dictionary<string, object?> Info = new() { ["info"] = "error_info" };

    private static readonly InAppPurchaseException PlatformException =
        new("google_play", "error_code", "error_message", Info);

    private readonly FakeBillingClient _client = new();
    private readonly InAppPurchaseAndroidPlatformAddition _addition;
    private readonly GooglePlayInAppPurchase _platform;
    private readonly Recorder<IReadOnlyList<PurchaseDetails>> _updates = new();

    public GooglePlayTests()
    {
        var manager = new BillingClientManager(_client);
        _addition = new InAppPurchaseAndroidPlatformAddition(manager);
        _platform = new GooglePlayInAppPurchase(manager, _addition);
        _platform.PurchaseStream.Subscribe(_updates);
    }

    // Connection and availability

    [Fact]
    public async Task IsAvailable_IsTheClientsReadiness()
    {
        Assert.True(await _platform.IsAvailableAsync());
        _client.IsReady = false;
        Assert.False(await _platform.IsAvailableAsync());
    }

    // Products

    [Fact]
    public async Task QueryProductDetails_HandlesAnEmptyAnswer()
    {
        _client.Products = _ => new ProductDetailsResult(new BillingResultWrapper(BillingResponse.DeveloperError), []);

        var response = await Query("");

        Assert.Empty(response.ProductDetails);
        Assert.Equal("BillingResponse.developerError", response.Error!.Code);
    }

    [Fact]
    public async Task QueryProductDetails_ReturnsTheProducts()
    {
        _client.Products = type =>
            new ProductDetailsResult(FakeBillingClient.Ok, type == ProductType.InApp ? [Play.OneTimeProduct] : []);

        var response = await Query("productId", "invalid");

        var product = Assert.Single(response.ProductDetails);
        Assert.Equal(("title", "description", "$100", 100, "USD", "$"), (product.Title, product.Description,
            product.Price, product.RawPrice, product.CurrencyCode, product.CurrencySymbol));
        Assert.Equal(["invalid"], response.NotFoundIDs);
        Assert.Null(response.Error);
    }

    [Fact]
    public async Task QueryProductDetails_ReportsAnException()
    {
        _client.Products = _ => throw PlatformException;

        var response = await Query("invalid");

        Assert.Equal(["invalid"], response.NotFoundIDs);
        Assert.Empty(response.ProductDetails);
        AssertPlatformError(response.Error);
    }

    [Fact]
    public void FromProductDetails_MapsAOneTimeProduct()
    {
        var product = Assert.Single(GooglePlayProductDetails.FromProductDetails(Play.OneTimeProduct));

        Assert.Equal(("productId", "title", "description", "$100"),
            (product.Id, product.Title, product.Description, product.Price));
        Assert.Same(Play.OneTimeProduct, product.ProductDetails);
        Assert.Null(product.SubscriptionIndex);
        Assert.Null(product.OfferToken);
    }

    [Fact]
    public void FromProductDetails_MapsASubscriptionPerOffer()
    {
        var products = GooglePlayProductDetails.FromProductDetails(Play.Subscription);

        Assert.Equal([0, 1], products.Select(product => product.SubscriptionIndex));
        Assert.Equal(["offerToken", "baseToken"], products.Select(product => product.OfferToken));
        Assert.Equal(["offerId", null], products.Select(product => product.OfferId));
        Assert.Equal(["Free", "$29.99"], products.Select(product => product.Price));
        Assert.Equal([0, 29.99], products.Select(product => product.RawPrice));
        Assert.All(products, product =>
            Assert.Equal(new SubscriptionPeriod(1, SubscriptionPeriodUnit.Year), product.SubscriptionPeriod));
    }

    [Theory]
    [InlineData("$100", "$")]
    [InlineData("4,99 €", "€")]
    [InlineData("4,99\u00a0€", "€")]
    [InlineData("US$4.99", "US$")]
    [InlineData("100", "EUR")]
    public void FromProductDetails_FindsTheCurrencySymbol(string price, string symbol)
    {
        var details = Play.OneTimeProduct with
        {
            OneTimePurchaseOfferDetails = new OneTimePurchaseOfferDetailsWrapper(price, 1, "EUR")
        };

        Assert.Equal(symbol, GooglePlayProductDetails.FromProductDetails(details)[0].CurrencySymbol);
    }

    [Fact]
    public void Wrappers_CompareByValue()
    {
        static ProductDetailsWrapper Copy(string tag) => new("productId", ProductType.InApp, "title", "name", "description",
            new OneTimePurchaseOfferDetailsWrapper("price", 10, "USD"),
            [new OneTimePurchaseOfferDetailsWrapper("price", 10, "USD")],
            [
                new SubscriptionOfferDetailsWrapper("basePlanId", null, [tag], "offerToken",
                    [new PricingPhaseWrapper(4, "P1M", "price", 10, "USD", RecurrenceMode.FiniteRecurring)],
                    new InstallmentPlanDetailsWrapper(1, 2))
            ]);

        Assert.Equal(Copy("a"), Copy("a"));
        Assert.Equal(Copy("a").GetHashCode(), Copy("a").GetHashCode());
        Assert.NotEqual(Copy("a"), Copy("b"));
        Assert.Equal(new BillingResultWrapper(BillingResponse.Ok, 123, "m"),
            new BillingResultWrapper(BillingResponse.Ok, 123, "m"));
        Assert.Equal(Play.Purchase, Play.Purchase with { Products = ["productId"], ObfuscatedAccountId = null });
        Assert.NotEqual(Play.Purchase, Play.Unacknowledged);
    }

    // Purchases

    [Fact]
    public void FromPurchase_GivesOnePurchasePerProduct()
    {
        var purchases = GooglePlayPurchaseDetails.FromPurchase(Play.Purchase with { Products = ["product", "product2"] });

        Assert.Equal(["product", "product2"], purchases.Select(purchase => purchase.ProductID));
        Assert.All(purchases, purchase =>
        {
            Assert.Equal(("orderId", "0", "google_play", "json", "purchaseToken"), (purchase.PurchaseID,
                purchase.TransactionDate, purchase.VerificationData.Source,
                purchase.VerificationData.LocalVerificationData, purchase.VerificationData.ServerVerificationData));
            Assert.Equal(PurchaseStatus.Purchased, purchase.Status);
            Assert.False(purchase.PendingCompletePurchase);
        });
    }

    [Fact]
    public void FromPurchase_AnUnacknowledgedPurchaseIsPendingCompletion()
    {
        var purchase = GooglePlayPurchaseDetails.FromPurchase(Play.Unacknowledged)[0];

        Assert.True(purchase.PendingCompletePurchase);
        Assert.Same(Play.Unacknowledged, purchase.BillingClientPurchase);
        Assert.False(GooglePlayPurchaseDetails.FromPurchase(
            Play.Unacknowledged with { PurchaseState = PurchaseStateWrapper.Pending })[0].PendingCompletePurchase);
    }

    [Fact]
    public async Task RestorePurchases_ThrowsThePlatformException()
    {
        _client.Purchases = _ => throw PlatformException;

        var exception = await Assert.ThrowsAsync<InAppPurchaseException>(() => _platform.RestorePurchasesAsync());

        AssertPlatformError(exception.ToError());
    }

    [Fact]
    public async Task RestorePurchases_ThrowsWhenPlayRefuses()
    {
        _client.Purchases = type => new PurchasesResult(new BillingResultWrapper(type == ProductType.Subs
            ? BillingResponse.ServiceUnavailable
            : BillingResponse.Ok), []);

        var exception = await Assert.ThrowsAsync<InAppPurchaseException>(() => _platform.RestorePurchasesAsync());

        Assert.Equal("restore_transactions_failed", exception.Code);
        Assert.Equal("BillingResponse.serviceUnavailable", exception.ToError().Message);
        Assert.Empty(_updates.Events);
    }

    [Fact]
    public async Task RestorePurchases_SendsThePurchasesAsRestored()
    {
        _client.Purchases = _ => new PurchasesResult(FakeBillingClient.Ok, [Play.Purchase]);

        await _platform.RestorePurchasesAsync();

        // One query per product type
        var restored = Assert.Single(_updates.Events);
        Assert.Equal(2, restored.Count);
        Assert.All(restored, purchase =>
        {
            Assert.Equal(PurchaseStatus.Restored, purchase.Status);
            Assert.Equal(Play.Purchase, Assert.IsType<GooglePlayPurchaseDetails>(purchase).BillingClientPurchase);
        });
    }

    [Fact]
    public async Task RestorePurchases_LeavesAPendingPurchasePendingAndSendsAnEmptyList()
    {
        await _platform.RestorePurchasesAsync();
        Assert.Empty(Assert.Single(_updates.Events));

        _client.Purchases = type => new PurchasesResult(FakeBillingClient.Ok, type == ProductType.InApp
            ? [Play.Unacknowledged with { PurchaseState = PurchaseStateWrapper.Pending }]
            : []);
        await _platform.RestorePurchasesAsync();
        Assert.Equal(PurchaseStatus.Pending, Assert.Single(_updates.Events[1]).Status);
    }

    // Buying

    [Fact]
    public async Task BuyNonConsumable_ReportsThePurchase()
    {
        LaunchAnswers(FakeBillingClient.Ok, Play.Purchase);
        var offer = GooglePlayProductDetails.FromProductDetails(Play.Subscription)[0];

        Assert.True(await _platform.BuyNonConsumableAsync(
            new GooglePlayPurchaseParam(offer, "hashedAccountId", obfuscatedProfileId: "hashedProfileId")));

        var purchase = Assert.Single(Assert.Single(_updates.Events));
        Assert.Equal(("orderId", "productId", PurchaseStatus.Purchased),
            (purchase.PurchaseID, purchase.ProductID, purchase.Status));
        Assert.Equal(new BillingFlowRequest("productId", "offerToken", "hashedAccountId", "hashedProfileId", null, null,
            null), Assert.Single(_client.Flows));
    }

    [Fact]
    public async Task BuyNonConsumable_ReplacesASubscription()
    {
        // A deferred replacement: Play answers "ok" without a purchase
        LaunchAnswers(FakeBillingClient.Ok);
        var old = GooglePlayPurchaseDetails.FromPurchase(Play.Unacknowledged)[0];

        await _platform.BuyNonConsumableAsync(new GooglePlayPurchaseParam(Play.OneTime, offerToken: "token",
            changeSubscriptionParam: new ChangeSubscriptionParam(old, ReplacementMode.Deferred)));

        Assert.Equal(PurchaseStatus.Purchased, Assert.Single(Assert.Single(_updates.Events)).Status);
        Assert.Equal(new BillingFlowRequest("productId", "token", null, null, "productId", "purchaseToken",
            ReplacementMode.Deferred), Assert.Single(_client.Flows));
    }

    [Theory]
    [InlineData(BillingResponse.Error, PurchaseStatus.Error)]
    [InlineData(BillingResponse.UserCanceled, PurchaseStatus.Canceled)]
    public async Task AFailedUpdateWithoutPurchasesHasNoProduct(BillingResponse response, PurchaseStatus status)
    {
        var result = new BillingResultWrapper(response, DebugMessage: "dummy message");
        LaunchAnswers(result);

        Assert.False(await _platform.BuyNonConsumableAsync(new PurchaseParam(Play.OneTime)));

        var purchase = Assert.Single(Assert.Single(_updates.Events));
        Assert.Equal(("", "", status), (purchase.PurchaseID, purchase.ProductID, purchase.Status));
        Assert.Equal(("google_play", "purchase_error", response.DartName(), "dummy message"), (purchase.Error!.Source,
            purchase.Error.Code, purchase.Error.Message, purchase.Error.Details));
    }

    [Fact]
    public async Task ACanceledUpdateMarksItsPurchases()
    {
        LaunchAnswers(new BillingResultWrapper(BillingResponse.UserCanceled), Play.Purchase);

        await _platform.BuyConsumableAsync(new PurchaseParam(Play.OneTime));

        Assert.Equal(PurchaseStatus.Canceled, Assert.Single(Assert.Single(_updates.Events)).Status);
        Assert.Empty(_client.Consumed);
    }

    [Fact]
    public async Task BuyConsumable_ConsumesBeforeReporting()
    {
        LaunchAnswers(FakeBillingClient.Ok, Play.Unacknowledged);

        Assert.True(await _platform.BuyConsumableAsync(new PurchaseParam(Play.OneTime)));

        var purchase = Assert.Single(Assert.Single(_updates.Events));
        Assert.Equal(["purchaseToken"], _client.Consumed);
        Assert.Equal(PurchaseStatus.Purchased, purchase.Status);
        Assert.Null(purchase.Error);
        Assert.False(purchase.PendingCompletePurchase);

        // Consuming acknowledged it already; the next purchase of the product is not consumed by itself
        await _platform.CompletePurchaseAsync(purchase);
        Assert.Empty(_client.Acknowledged);
        _client.Update(FakeBillingClient.Ok, Play.Unacknowledged);
        Assert.Single(_client.Consumed);
    }

    [Fact]
    public async Task BuyConsumable_ReportsAFailedConsumption()
    {
        LaunchAnswers(FakeBillingClient.Ok, Play.Unacknowledged);
        _client.Consume = _ => Task.FromResult(new BillingResultWrapper(BillingResponse.Error, DebugMessage: "why"));

        await _platform.BuyConsumableAsync(new PurchaseParam(Play.OneTime));

        var purchase = Assert.Single(Assert.Single(_updates.Events));
        Assert.Equal(PurchaseStatus.Error, purchase.Status);
        Assert.Equal(("consume_purchase_failed", "BillingResponse.error", "why"),
            (purchase.Error!.Code, purchase.Error.Message, purchase.Error.Details));
    }

    [Fact]
    public async Task BuyConsumable_WithoutAutoConsumeDoesNotConsume()
    {
        // Not consumed even when an auto-consume purchase of the product was started and dropped before
        await _platform.BuyConsumableAsync(new PurchaseParam(Play.OneTime));
        LaunchAnswers(FakeBillingClient.Ok, Play.Unacknowledged);

        await _platform.BuyConsumableAsync(new PurchaseParam(Play.OneTime), autoConsume: false);

        Assert.True(Assert.Single(Assert.Single(_updates.Events)).PendingCompletePurchase);
        Assert.Empty(_client.Consumed);
    }

    [Fact]
    public async Task APendingPurchaseIsConsumedOnlyOncePaid()
    {
        LaunchAnswers(FakeBillingClient.Ok, Play.Unacknowledged with { PurchaseState = PurchaseStateWrapper.Pending });

        await _platform.BuyConsumableAsync(new PurchaseParam(Play.OneTime));
        Assert.Equal(PurchaseStatus.Pending, _updates.Events[0][0].Status);
        Assert.Empty(_client.Consumed);

        _client.Update(FakeBillingClient.Ok, Play.Unacknowledged);
        Assert.Single(_client.Consumed);
    }

    [Fact]
    public async Task UpdatesKeepTheirOrderWhileOneIsConsumed()
    {
        var consumed = new TaskCompletionSource<BillingResultWrapper>();
        var both = new TaskCompletionSource();
        using var _ = _platform.PurchaseStream.Subscribe(new Recorder<IReadOnlyList<PurchaseDetails>>
        {
            Next = purchases =>
            {
                if (purchases[0].ProductID == "other")
                    both.TrySetResult();
            }
        });
        _client.Consume = _ => consumed.Task;
        await _platform.BuyConsumableAsync(new PurchaseParam(Play.OneTime));

        _client.Update(FakeBillingClient.Ok, Play.Unacknowledged);
        _client.Update(FakeBillingClient.Ok, Play.Unacknowledged with { Products = ["other"] });
        Assert.Empty(_updates.Events);

        consumed.SetResult(FakeBillingClient.Ok);
        await both.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(["productId", "other"], _updates.Events.Select(purchases => purchases[0].ProductID));
    }

    // Completing

    [Fact]
    public async Task CompletePurchase_AcknowledgesOnce()
    {
        var purchase = GooglePlayPurchaseDetails.FromPurchase(Play.Unacknowledged)[0];

        await _platform.CompletePurchaseAsync(purchase);

        Assert.Equal(["purchaseToken"], _client.Acknowledged);
        Assert.False(purchase.PendingCompletePurchase);

        await _platform.CompletePurchaseAsync(GooglePlayPurchaseDetails.FromPurchase(Play.Purchase)[0]);
        Assert.Single(_client.Acknowledged);
    }

    [Fact]
    public async Task CompletePurchase_ThrowsWhenPlayRefuses()
    {
        _client.Acknowledge = new BillingResultWrapper(BillingResponse.ItemNotOwned);
        var purchase = GooglePlayPurchaseDetails.FromPurchase(Play.Unacknowledged)[0];

        var exception =
            await Assert.ThrowsAsync<InAppPurchaseException>(() => _platform.CompletePurchaseAsync(purchase));

        Assert.Equal("BillingResponse.itemNotOwned", exception.Code);
        Assert.True(purchase.PendingCompletePurchase);
    }

    [Fact]
    public async Task CountryCode_ComesFromTheBillingConfig()
    {
        Assert.Equal("US", await _platform.CountryCodeAsync());
#pragma warning disable CS0618
        Assert.Equal("US", await _addition.GetCountryCodeAsync());
#pragma warning restore CS0618

        _client.Config = new BillingConfigResult(new BillingResultWrapper(BillingResponse.NetworkError), "");
        await Assert.ThrowsAsync<InAppPurchaseException>(() => _platform.CountryCodeAsync());
    }

    // The addition

    [Fact]
    public async Task ConsumePurchase_ReturnsTheResult()
    {
        var purchase = GooglePlayPurchaseDetails.FromPurchase(Play.Unacknowledged)[0];

        Assert.Equal(FakeBillingClient.Ok, await _addition.ConsumePurchaseAsync(purchase));
        Assert.False(purchase.PendingCompletePurchase);
    }

    [Theory]
    [InlineData(BillingChoiceMode.AlternativeBillingOnly)]
    [InlineData(BillingChoiceMode.UserChoiceBilling)]
    [InlineData(BillingChoiceMode.PlayBillingOnly)]
    public async Task SetBillingChoice_Reconnects(BillingChoiceMode mode)
    {
        await _addition.SetBillingChoiceAsync(mode);
        _client.Disconnect();

        Assert.Equal([BillingChoiceMode.PlayBillingOnly, mode, mode], _client.Connections);
        Assert.Equal(1, _client.EndedConnections);
    }

    [Fact]
    public async Task AlternativeBilling_ReturnsPlaysAnswers()
    {
        Assert.Equal(FakeBillingClient.Ok, await _addition.IsAlternativeBillingOnlyAvailableAsync());
        Assert.Equal(BillingResponse.UserCanceled,
            (await _addition.ShowAlternativeBillingOnlyInformationDialogAsync()).ResponseCode);
        Assert.Equal(new AlternativeBillingOnlyReportingDetailsWrapper(BillingResponse.Ok, "debug", "abc123"),
            await _addition.CreateAlternativeBillingOnlyReportingDetailsAsync());
    }

    [Fact]
    public async Task ShowInAppMessages_ReturnsTheResult()
    {
        _client.Message = new InAppMessageResultWrapper(InAppMessageResponse.SubscriptionStatusUpdated, "token");

        Assert.Equal(new InAppMessageResultWrapper(InAppMessageResponse.SubscriptionStatusUpdated, "token"),
            await _addition.ShowInAppMessagesAsync());
    }

    [Fact]
    public async Task QueryPastPurchases_ReturnsThePurchasesUnchanged()
    {
        _client.Purchases = type =>
            new PurchasesResult(FakeBillingClient.Ok, type == ProductType.Subs ? [Play.Purchase] : []);

        var response = await _addition.QueryPastPurchasesAsync();

        Assert.Null(response.Error);
        var purchase = Assert.Single(response.PastPurchases);
        Assert.Equal(("orderId", PurchaseStatus.Purchased), (purchase.PurchaseID, purchase.Status));
        Assert.Empty(_updates.Events);
    }

    [Fact]
    public async Task QueryPastPurchases_ReportsErrors()
    {
        _client.Purchases = _ => throw PlatformException;
        var response = await _addition.QueryPastPurchasesAsync();
        Assert.Empty(response.PastPurchases);
        AssertPlatformError(response.Error);

        _client.Purchases = _ => new PurchasesResult(new BillingResultWrapper(BillingResponse.NetworkError), []);
        response = await _addition.QueryPastPurchasesAsync();
        Assert.Equal(("restore_transactions_failed", "BillingResponse.networkError"),
            (response.Error!.Code, response.Error.Message));
    }

    [Fact]
    public async Task IsFeatureSupported_AsksTheClient()
    {
        Assert.False(await _addition.IsFeatureSupportedAsync(BillingClientFeature.Subscriptions));
        _client.Features.Add(BillingClientFeature.Subscriptions);
        Assert.True(await _addition.IsFeatureSupportedAsync(BillingClientFeature.Subscriptions));
    }

    [Fact]
    public void UserChoiceDetailsStream_SendsTheChoice()
    {
        var recorder = new Recorder<GooglePlayUserChoiceDetails>();
        using var _ = _addition.UserChoiceDetailsStream.Subscribe(recorder);

        static GooglePlayUserChoiceDetails Details() => new("TransactionId", "TransactionToken",
        [
            new GooglePlayUserChoiceDetailsProduct("id1", "offerToken1", GooglePlayProductType.InApp),
            new GooglePlayUserChoiceDetailsProduct("id2", "offerToken2", GooglePlayProductType.Subs)
        ]);
        _client.SelectUserChoice(Details());

        Assert.Equal(Details(), Assert.Single(recorder.Events));
    }

    // The host's checks before the purchase flow (MethodCallHandlerTest.java)

    [Theory]
    [InlineData("unknown", null, null, null, true, "NOT_FOUND")]
    [InlineData("subs", null, null, null, true, "INVALID_OFFER_TOKEN")]
    [InlineData("subs", "wrong", null, null, true, "INVALID_OFFER_TOKEN")]
    [InlineData("subs", "offerToken", null, ReplacementMode.WithTimeProration, true,
        "IN_APP_PURCHASE_REQUIRE_OLD_PRODUCT")]
    [InlineData("subs", "offerToken", "unknown", null, true, "IN_APP_PURCHASE_INVALID_OLD_PRODUCT")]
    [InlineData("subs", "offerToken", null, null, false, "ACTIVITY_UNAVAILABLE")]
    [InlineData("subs", "offerToken", null, ReplacementMode.UnknownReplacementMode, true, null)]
    [InlineData("subs", "baseToken", "inapp", ReplacementMode.Deferred, true, null)]
    [InlineData("inapp", null, null, null, true, null)]
    public void BillingFlowRequest_IsChecked(string product, string? offerToken, string? oldProduct,
        ReplacementMode? mode, bool hasActivity, string? code)
    {
        var request = new BillingFlowRequest(product, offerToken, null, null, oldProduct, "token", mode);

        var exception = Record.Exception(() => request.Validate(id => id switch
        {
            "subs" => Play.Subscription,
            "inapp" => Play.OneTimeProduct,
            _ => null
        }, hasActivity));

        Assert.Equal(code, (exception as InAppPurchaseException)?.Code);
        Assert.Equal(code is null, exception is null);
    }

    private Task<ProductDetailsResponse> Query(params string[] ids) =>
        _platform.QueryProductDetailsAsync(new HashSet<string>(ids));

    private void LaunchAnswers(BillingResultWrapper result, params PurchaseWrapper[] purchases) => _client.Launch = _ =>
    {
        _client.Update(result, purchases);
        return result;
    };

    private static void AssertPlatformError(IAPError? error)
    {
        Assert.NotNull(error);
        Assert.Equal(("google_play", "error_code", "error_message"), (error.Source, error.Code, error.Message));
        Assert.Same(Info, error.Details);
    }
}
