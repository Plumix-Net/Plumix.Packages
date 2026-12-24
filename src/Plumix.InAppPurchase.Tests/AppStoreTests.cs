// Dart parity source (reference): in_app_purchase_storekit 0.4.16, test/in_app_purchase_storekit_platform_test.dart,
// test/in_app_purchase_storekit_platform_addtion_test.dart, test/store_kit_wrappers/sk_product_test.dart,
// test/store_kit_wrappers/sk_payment_queue_delegate_api_test.dart (approximate)

using Xunit;
namespace Plumix.InAppPurchase.Tests;

public class AppStoreTests
{
    private readonly FakeStoreKitApi _api = new();
    private readonly AppStoreInAppPurchase _platform;
    private readonly InAppPurchaseStoreKitPlatformAddition _addition;
    private readonly Recorder<IReadOnlyList<PurchaseDetails>> _updates = new();
    private readonly AppStoreProductDetails _product = AppStoreProductDetails.FromSKProduct(FakeStoreKitApi.Product);

    public AppStoreTests()
    {
        _platform = new AppStoreInAppPurchase(_api);
        _addition = new InAppPurchaseStoreKitPlatformAddition(_api);
    }

    [Fact]
    public async Task IsAvailable_IsWhetherPaymentsAreAllowed() => Assert.True(await _platform.IsAvailableAsync());

    // Products

    [Fact]
    public async Task QueryProductDetails_ReturnsProductsAndInvalidIdentifiers()
    {
        var response = await Query("123", "456", "789", "999");

        Assert.Equal(["123", "456", "789"], response.ProductDetails.Select(product => product.Id));
        Assert.Equal(["999"], response.NotFoundIDs);
        Assert.Null(response.Error);
        Assert.Equal(["$", "EUR", "$"], response.ProductDetails.Select(product => product.CurrencySymbol));
        Assert.Equal("", response.ProductDetails[2].Description);
    }

    [Fact]
    public async Task QueryProductDetails_ReportsAnException()
    {
        var info = new Dictionary<string, object?> { ["info"] = "error_info" };
        _api.ProductsException = new InAppPurchaseException("app_store", "error_code", "error_message", info);

        var response = await Query("123", "456", "789");

        Assert.Empty(response.ProductDetails);
        Assert.Equal(["123", "456", "789"], response.NotFoundIDs);
        Assert.Equal(("app_store", "error_code", "error_message"),
            (response.Error!.Source, response.Error.Code, response.Error.Message));
        Assert.Same(info, response.Error.Details);
    }

    [Fact]
    public void FromSKProduct_MapsTheProduct()
    {
        Assert.Equal(("123", "title", "description", "$1.0", 1.0, "USD", "$"), (_product.Id, _product.Title,
            _product.Description, _product.Price, _product.RawPrice, _product.CurrencyCode, _product.CurrencySymbol));
        Assert.Same(FakeStoreKitApi.Product, _product.SKProduct);
        Assert.Equal(new SubscriptionPeriod(1, SubscriptionPeriodUnit.Month), _product.SubscriptionPeriod);

        // The price as the store formats it, when it is known
        Assert.Equal("1,00 $", AppStoreProductDetails.FromSKProduct(
            FakeStoreKitApi.Product with { FormattedPrice = "1,00 $" }).Price);
    }

    [Fact]
    public void Wrappers_CompareByValue()
    {
        static SKError Error(string text) => new(1, "domain", new Dictionary<string, object?>
        {
            ["list"] = new List<object?> { 1L, new Dictionary<string, object?> { ["key"] = text } }
        });

        Assert.Equal(Error("a"), Error("a"));
        Assert.NotEqual(Error("a"), Error("b"));
        Assert.Equal(FakeStoreKitApi.Product, FakeStoreKitApi.Product with { Discounts = [FakeStoreKitApi.Discount] });
        Assert.NotEqual(FakeStoreKitApi.Product, FakeStoreKitApi.Product with { Discounts = [] });
        Assert.Equal(new SKPriceLocaleWrapper("$", "USD", "US"), new SKPriceLocaleWrapper("$", "USD", "CA"));
        Assert.Equal(new SKPaymentWrapper("id"),
            new SKPaymentWrapper("id", PaymentDiscount: FakeStoreKitApi.PaymentDiscount));
    }

    // Transactions

    [Fact]
    public void FromSKTransaction_MapsTheTransaction()
    {
        var original = Restored("T0");
        var transaction = Restored("T1") with
        {
            OriginalTransaction = original, Payment = new SKPaymentWrapper("foo", "user")
        };

        var purchase = AppStorePurchaseDetails.FromSKTransaction(transaction, "receipt data");

        Assert.Equal(("T1", "foo", "123123121", PurchaseStatus.Restored),
            (purchase.PurchaseID, purchase.ProductID, purchase.TransactionDate, purchase.Status));
        Assert.Equal(("receipt data", "receipt data", "app_store"), (purchase.VerificationData.LocalVerificationData,
            purchase.VerificationData.ServerVerificationData, purchase.VerificationData.Source));
        Assert.Equal(("T0", "user"), (purchase.OriginalTransactionId, purchase.ApplicationUsername));
        Assert.Same(transaction, purchase.SKPaymentTransaction);
        Assert.Null(purchase.Error);
    }

    [Fact]
    public void Status_SetsPendingCompletePurchase()
    {
        var purchase = AppStorePurchaseDetails.FromSKTransaction(Restored("T1"), "");
        Assert.True(purchase.PendingCompletePurchase);

        purchase.Status = PurchaseStatus.Pending;
        Assert.False(purchase.PendingCompletePurchase);

        purchase.Status = PurchaseStatus.Error;
        Assert.True(purchase.PendingCompletePurchase);
    }

    [Theory]
    [InlineData(SKPaymentTransactionStateWrapper.Purchasing, PurchaseStatus.Pending)]
    [InlineData(SKPaymentTransactionStateWrapper.Deferred, PurchaseStatus.Pending)]
    [InlineData(SKPaymentTransactionStateWrapper.Purchased, PurchaseStatus.Purchased)]
    [InlineData(SKPaymentTransactionStateWrapper.Restored, PurchaseStatus.Restored)]
    [InlineData(SKPaymentTransactionStateWrapper.Failed, PurchaseStatus.Error)]
    [InlineData(SKPaymentTransactionStateWrapper.Unspecified, PurchaseStatus.Error)]
    public void FromSKTransaction_MapsTheState(SKPaymentTransactionStateWrapper state, PurchaseStatus status) =>
        Assert.Equal(status,
            AppStorePurchaseDetails.FromSKTransaction(FakeStoreKitApi.Transaction("foo", state), "").Status);

    // Restoring

    [Fact]
    public async Task RestorePurchases_SendsTheTransactions()
    {
        _api.Queue.AddRange(
            [Restored("RT1"), FakeStoreKitApi.Transaction("foo", SKPaymentTransactionStateWrapper.Purchased, "bar"), Restored("RT2")]);
        using var _ = _platform.PurchaseStream.Subscribe(_updates);

        await _platform.RestorePurchasesAsync();

        var purchases = Assert.Single(_updates.Events);
        Assert.Equal(["RT1", "bar", "RT2"], purchases.Select(purchase => purchase.PurchaseID));
        Assert.Equal([PurchaseStatus.Restored, PurchaseStatus.Purchased, PurchaseStatus.Restored],
            purchases.Select(purchase => purchase.Status));
        Assert.All(purchases, purchase =>
        {
            Assert.Equal("dummy base64data", purchase.VerificationData.ServerVerificationData);
            Assert.True(purchase.PendingCompletePurchase);
        });
    }

    [Fact]
    public async Task RestorePurchases_SendsAnEmptyListWhenThereIsNothing()
    {
        using var _ = _platform.PurchaseStream.Subscribe(_updates);

        await _platform.RestorePurchasesAsync();
        Assert.Empty(Assert.Single(_updates.Events));

        // Purchased transactions are not restored ones. (Dart reads the receipt in between: its empty list is first)
        _updates.Events.Clear();
        _api.Queue.Add(FakeStoreKitApi.Transaction("foo", SKPaymentTransactionStateWrapper.Purchased, "bar"));
        await _platform.RestorePurchasesAsync();
        Assert.Equal([1, 0], _updates.Events.Select(purchases => purchases.Count));
    }

    [Fact]
    public async Task AMissingReceiptIsEmptyData()
    {
        _api.Queue.Add(Restored("RT1"));
        _api.Receipt = null;
        using var _ = _platform.PurchaseStream.Subscribe(_updates);

        await _platform.RestorePurchasesAsync();

        var data = _updates.Events[0][0].VerificationData;
        Assert.Equal(("", ""), (data.LocalVerificationData, data.ServerVerificationData));
    }

    [Fact]
    public async Task RestorePurchases_ThrowsTheStoreKitError()
    {
        _api.RestoreError = new SKError(123, "error_test", new Dictionary<string, object?> { ["message"] = "text" });
        using var _ = _platform.PurchaseStream.Subscribe(_updates);

        var exception = await Assert.ThrowsAsync<InAppPurchaseException>(() => _platform.RestorePurchasesAsync());

        Assert.Equal("error_test#123", exception.Code);
        Assert.Equal(_api.RestoreError, exception.Details);
        Assert.Empty(_updates.Events);

        // The next one starts anew
        _api.RestoreError = null;
        await _platform.RestorePurchasesAsync();
    }

    [Fact]
    public async Task RestorePurchases_ASecondCallWaitsForTheFirst()
    {
        _api.HoldRestore = true;
        var first = _platform.RestorePurchasesAsync();
        var second = _platform.RestorePurchasesAsync();
        Assert.False(second.IsCompleted);

        _api.FinishRestore();
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(1, _api.Restores);
    }

    // Buying

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Buying_SendsThePurchase(bool consumable)
    {
        using var _ = _platform.PurchaseStream.Subscribe(_updates);
        var param = new AppStorePurchaseParam(_product, "appName", 5, true, FakeStoreKitApi.PaymentDiscount);

        Assert.True(consumable
            ? await _platform.BuyConsumableAsync(param)
            : await _platform.BuyNonConsumableAsync(param));

        Assert.Equal([PurchaseStatus.Pending, PurchaseStatus.Purchased],
            _updates.Events.Select(purchases => Assert.Single(purchases).Status));
        Assert.Equal("123", _updates.Events[0][0].ProductID);
        var payment = Assert.Single(_api.Payments);
        Assert.Equal(new SKPaymentWrapper("123", "appName", null, 5, true), payment);
        Assert.Equal(FakeStoreKitApi.PaymentDiscount, payment.PaymentDiscount);
    }

    [Theory]
    [InlineData(0, PurchaseStatus.Error)]
    [InlineData(2, PurchaseStatus.Canceled)]
    [InlineData(15, PurchaseStatus.Canceled)]
    public async Task AFailedPaymentIsAnErrorOrACancellation(int code, PurchaseStatus status)
    {
        _api.PaymentError = new SKError(code, "ios_domain",
            new Dictionary<string, object?> { ["message"] = "an error message" });
        using var _ = _platform.PurchaseStream.Subscribe(_updates);

        await _platform.BuyNonConsumableAsync(new PurchaseParam(_product));

        var purchase = _updates.Events[1][0];
        Assert.Equal(status, purchase.Status);
        Assert.Equal(("app_store", "purchase_error", "ios_domain"),
            (purchase.Error!.Source, purchase.Error.Code, purchase.Error.Message));
        Assert.Same(_api.PaymentError.UserInfo, purchase.Error.Details);

        // It has no transaction id and has to be finished all the same
        Assert.True(purchase.PendingCompletePurchase);
        await _platform.CompletePurchaseAsync(purchase);
        Assert.Single(_api.Finished);
    }

    [Fact]
    public async Task Buying_AnUnknownProductFails()
    {
        var exception = await Assert.ThrowsAsync<InAppPurchaseException>(() => _platform.BuyNonConsumableAsync(
            new PurchaseParam(new ProductDetails("999", "", "", "", 0, "USD"))));

        Assert.Equal("storekit_invalid_payment_object", exception.Code);
    }

    [Fact]
    public async Task Buying_AProductWithAnUnfinishedTransactionFails()
    {
        using var _ = _platform.PurchaseStream.Subscribe(_updates);
        await _platform.BuyConsumableAsync(new PurchaseParam(_product));

        var exception = await Assert.ThrowsAsync<InAppPurchaseException>(() =>
            _platform.BuyConsumableAsync(new PurchaseParam(_product)));
        Assert.Equal("storekit_duplicate_product_object", exception.Code);

        var purchase = _updates.Events[1][0];
        await _platform.CompletePurchaseAsync(purchase);
        Assert.False(purchase.PendingCompletePurchase);
        Assert.True(await _platform.BuyConsumableAsync(new PurchaseParam(_product)));
    }

    [Theory]
    [InlineData("identifier")]
    [InlineData("keyIdentifier")]
    [InlineData("nonce")]
    [InlineData("signature")]
    [InlineData("timestamp")]
    public async Task Buying_WithAnInvalidDiscountFails(string field)
    {
        var valid = FakeStoreKitApi.PaymentDiscount;
        var discount = field switch
        {
            "identifier" => valid with { Identifier = "" },
            "keyIdentifier" => valid with { KeyIdentifier = "" },
            "nonce" => valid with { Nonce = "not a uuid" },
            "signature" => valid with { Signature = "" },
            _ => valid with { Timestamp = 0 }
        };

        var exception = await Assert.ThrowsAsync<InAppPurchaseException>(() =>
            _platform.BuyNonConsumableAsync(new AppStorePurchaseParam(_product, discount: discount)));

        Assert.Equal("storekit_invalid_payment_discount_object", exception.Code);
        Assert.Contains($"'{field}'", exception.Message, StringComparison.Ordinal);
        Assert.Empty(_api.Payments);
    }

    // The stream

    [Fact]
    public void TransactionsWaitForAListener()
    {
        Assert.True(_api.Observed);
        _api.Update(Restored("T1"));

        var first = _platform.PurchaseStream.Subscribe(_updates);
        var second = _platform.PurchaseStream.Subscribe(new Recorder<IReadOnlyList<PurchaseDetails>>());
        Assert.Equal("T1", Assert.Single(Assert.Single(_updates.Events)).PurchaseID);

        first.Dispose();
        second.Dispose();
        _api.Update(Restored("T2"));
        _api.Update(Restored("T3"));
        Assert.Single(_updates.Events);

        using var third = _platform.PurchaseStream.Subscribe(_updates);
        Assert.Equal(["T2", "T3"], _updates.Events[1].Select(purchase => purchase.PurchaseID));
    }

    [Fact]
    public async Task CountryCode_IsTheStorefronts()
    {
        _api.Storefront = new SKStorefrontWrapper("CAN", "ABC");
        Assert.Equal("CAN", await _platform.CountryCodeAsync());

        _api.Storefront = null;
        Assert.Equal("", await _platform.CountryCodeAsync());
    }

    // The addition

    [Fact]
    public async Task Addition_ShowsTheSheets()
    {
        await _addition.PresentCodeRedemptionSheetAsync();
        await _addition.ShowPriceConsentIfNeededAsync();

        Assert.Equal(["code redemption", "price consent"], _api.Sheets);
    }

    [Fact]
    public async Task RefreshPurchaseVerificationData_ReturnsTheNewReceipt()
    {
        var data = await _addition.RefreshPurchaseVerificationDataAsync();
        Assert.Equal(("app_store", "refreshed receipt data", "refreshed receipt data"),
            (data!.Source, data.LocalVerificationData, data.ServerVerificationData));

        _api.RefreshException = new InAppPurchaseException("app_store", "storekit_refreshreceiptrequest_platform_error");
        await Assert.ThrowsAsync<InAppPurchaseException>(() => _addition.RefreshPurchaseVerificationDataAsync());
    }

    [Fact]
    public async Task SetDelegate_SetsAndRemovesIt()
    {
        var value = new QueueDelegate();
        await _addition.SetDelegateAsync(value);
        Assert.Same(value, _api.Delegate);
        Assert.True(value.ShouldShowPriceConsent());
        Assert.True(value.ShouldContinueTransaction(Restored("T1"), new SKStorefrontWrapper("USA", "LL")));

        await _addition.SetDelegateAsync(null);
        Assert.Null(_api.Delegate);
    }

    private static SKPaymentTransactionWrapper Restored(string id) =>
        FakeStoreKitApi.Transaction("foo", SKPaymentTransactionStateWrapper.Restored, id);

    private Task<ProductDetailsResponse> Query(params string[] ids) =>
        _platform.QueryProductDetailsAsync(new HashSet<string>(ids));

    private sealed class QueueDelegate : SKPaymentQueueDelegateWrapper;
}
