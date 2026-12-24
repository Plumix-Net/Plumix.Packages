// Dart parity source (reference): in_app_purchase 3.3.1, test/in_app_purchase_test.dart;
// in_app_purchase_platform_interface 1.4.1, test/**/*.dart (approximate)

using Xunit;
namespace Plumix.InAppPurchase.Tests;

/// <summary>The cross-platform part. The tests that replace the static instances are all here: a class runs in
/// sequence.</summary>
public class InAppPurchaseTests
{
    private static readonly ProductDetails Product = new("pro.year", "Pro", "", "$29", 29, "USD");

    private static readonly PurchaseDetails Purchase = new("t1", "pro.year",
        new PurchaseVerificationData("l", "s", "app_store"), "0", PurchaseStatus.Purchased);

    [Theory]
    [InlineData("P1M", 1, SubscriptionPeriodUnit.Month)]
    [InlineData("P1Y", 1, SubscriptionPeriodUnit.Year)]
    [InlineData("P1W", 1, SubscriptionPeriodUnit.Week)]
    [InlineData("P3D", 3, SubscriptionPeriodUnit.Day)]
    [InlineData("P6M", 6, SubscriptionPeriodUnit.Month)]
    public void BillingPeriods_ParsesIso8601(string iso, int count, SubscriptionPeriodUnit unit) =>
        Assert.Equal(new SubscriptionPeriod(count, unit), BillingPeriods.Parse(iso));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1M")]
    [InlineData("PM")]
    [InlineData("P0M")]
    [InlineData("P1X")]
    public void BillingPeriods_RejectsTheRest(string? iso) => Assert.Null(BillingPeriods.Parse(iso));

    [Fact]
    public void Broadcast_DeliversToCurrentListenersAndReportsTheFirstAndTheLast()
    {
        var log = new List<string>();
        var broadcast = new Broadcast<int>(() => log.Add("listen"), () => log.Add("cancel"));
        var first = new Recorder<int>();
        var second = new Recorder<int>();

        broadcast.Add(0);
        var a = broadcast.Subscribe(first);
        var b = broadcast.Subscribe(second);
        broadcast.Add(1);
        a.Dispose();
        a.Dispose();
        broadcast.Add(2);
        Assert.Equal(["listen"], log);

        b.Dispose();
        using var c = broadcast.Subscribe(first);

        Assert.Equal(["listen", "cancel", "listen"], log);
        Assert.Equal([1], first.Events);
        Assert.Equal([1, 2], second.Events);
    }

    [Fact]
    public async Task OnPlainDotNet_TheStoreIsUnavailable()
    {
        Assert.False(await InAppPurchase.Instance.IsAvailableAsync());

        var response = await InAppPurchase.Instance.QueryProductDetailsAsync(new HashSet<string> { "pro.year" });
        Assert.Empty(response.ProductDetails);
        Assert.Equal(["pro.year"], response.NotFoundIDs);
        Assert.NotNull(response.Error);

        await Assert.ThrowsAsync<InAppPurchaseException>(() =>
            InAppPurchase.Instance.BuyNonConsumableAsync(new PurchaseParam(Product)));
        Assert.Null(InAppPurchase.Instance.GetPlatformAddition<InAppPurchaseAndroidPlatformAddition>());
    }

    [Fact]
    public async Task InAppPurchase_DelegatesToThePlatform()
    {
        var original = InAppPurchasePlatform.Instance;
        var platform = new FakePlatform();
        InAppPurchasePlatform.Instance = platform;
        try
        {
            var param = new PurchaseParam(Product);
            Assert.True(await InAppPurchase.Instance.IsAvailableAsync());
            Assert.Same(platform.Stream, InAppPurchase.Instance.PurchaseStream);
            await InAppPurchase.Instance.QueryProductDetailsAsync(new HashSet<string>());
            Assert.True(await InAppPurchase.Instance.BuyNonConsumableAsync(param));
            Assert.True(await InAppPurchase.Instance.BuyConsumableAsync(param));
            await InAppPurchase.Instance.CompletePurchaseAsync(Purchase);
            await InAppPurchase.Instance.RestorePurchasesAsync("user");
            Assert.Equal("CA", await InAppPurchase.Instance.CountryCodeAsync());
        }
        finally
        {
            InAppPurchasePlatform.Instance = original;
        }

        Assert.Equal(["isAvailable", "query", "buyNonConsumable", "buyConsumable True", "complete t1", "restore user"],
            platform.Log);
    }

    [Fact]
    public void GetPlatformAddition_ReturnsTheRegisteredAddition()
    {
        Assert.Null(InAppPurchasePlatformAddition.Instance);
        var addition = new FakeAddition();
        InAppPurchasePlatformAddition.Instance = addition;
        try
        {
            Assert.Same(addition, InAppPurchase.Instance.GetPlatformAddition<FakeAddition>());
            Assert.Throws<InvalidCastException>(() =>
                InAppPurchase.Instance.GetPlatformAddition<InAppPurchaseStoreKitPlatformAddition>());
        }
        finally
        {
            InAppPurchasePlatformAddition.Instance = null;
        }
    }

    [Fact]
    public async Task Platform_MembersNotOverriddenThrow()
    {
        var platform = new EmptyPlatform();
        var param = new PurchaseParam(Product);

        Assert.Throws<NotImplementedException>(() => platform.PurchaseStream);
        await Assert.ThrowsAsync<NotImplementedException>(() => platform.IsAvailableAsync());
        await Assert.ThrowsAsync<NotImplementedException>(() => platform.QueryProductDetailsAsync(new HashSet<string>()));
        await Assert.ThrowsAsync<NotImplementedException>(() => platform.BuyNonConsumableAsync(param));
        await Assert.ThrowsAsync<NotImplementedException>(() => platform.BuyConsumableAsync(param));
        await Assert.ThrowsAsync<NotImplementedException>(() => platform.CompletePurchaseAsync(Purchase));
        await Assert.ThrowsAsync<NotImplementedException>(() => platform.RestorePurchasesAsync());
        await Assert.ThrowsAsync<NotImplementedException>(() => platform.CountryCodeAsync());
    }

    [Fact]
    public void Errors_PrintAsInDart()
    {
        Assert.Equal("IAPError(code: error_code, source: source, message: message, details: null)",
            new IAPError("source", "error_code", "message").ToString());

        var exception = new InAppPurchaseException("source", "error_code", "message");
        Assert.Contains("InAppPurchaseException(error_code, message, source)", exception.ToString(),
            StringComparison.Ordinal);
    }

    [Fact]
    public void PurchaseStatus_KeepsItsOrder() => Assert.Equal(
        [
            PurchaseStatus.Pending, PurchaseStatus.Purchased, PurchaseStatus.Error, PurchaseStatus.Restored,
            PurchaseStatus.Canceled
        ], Enum.GetValues<PurchaseStatus>());

    private sealed class FakeAddition : InAppPurchasePlatformAddition;

    private sealed class EmptyPlatform : InAppPurchasePlatform;

    private sealed class FakePlatform : InAppPurchasePlatform
    {
        public List<string> Log { get; } = [];

        public Broadcast<IReadOnlyList<PurchaseDetails>> Stream { get; } = new();

        public override IObservable<IReadOnlyList<PurchaseDetails>> PurchaseStream => Stream;

        public override Task<bool> IsAvailableAsync() => Called("isAvailable");

        public override Task<ProductDetailsResponse> QueryProductDetailsAsync(ISet<string> identifiers)
        {
            Log.Add("query");
            return Task.FromResult(new ProductDetailsResponse([], [], null));
        }

        public override Task<bool> BuyNonConsumableAsync(PurchaseParam purchaseParam) => Called("buyNonConsumable");

        public override Task<bool> BuyConsumableAsync(PurchaseParam purchaseParam, bool autoConsume = true) =>
            Called($"buyConsumable {autoConsume}");

        public override Task CompletePurchaseAsync(PurchaseDetails purchase) => Called($"complete {purchase.PurchaseID}");

        public override Task RestorePurchasesAsync(string? applicationUserName = null) =>
            Called($"restore {applicationUserName}");

        public override Task<string> CountryCodeAsync() => Task.FromResult("CA");

        private Task<bool> Called(string name)
        {
            Log.Add(name);
            return Task.FromResult(true);
        }
    }
}
