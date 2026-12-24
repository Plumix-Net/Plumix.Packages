// Dart parity source (reference): pub.dev/packages/in_app_purchase_android 0.5.5,
// lib/src/billing_client_wrappers/billing_client_wrapper.dart, android/.../MethodCallHandlerImpl.java (approximate)

namespace Plumix.InAppPurchase;

/// <summary>
/// Play Billing as the plugin uses it (Dart's <c>BillingClient</c>): <c>AndroidBillingClient</c> on Android, a fake in
/// tests. A call Play cannot answer with a billing result throws <see cref="InAppPurchaseException"/>, as the Dart
/// plugin's host throws a <c>PlatformException</c>.
/// </summary>
internal interface IBillingClient
{
    /// <summary>Play's purchase updates.</summary>
    event Action<PurchasesResult>? PurchasesUpdated;

    /// <summary>The user chose the app's own billing.</summary>
    event Action<GooglePlayUserChoiceDetails>? UserChoiceSelected;

    /// <summary>The connection was lost.</summary>
    event Action? Disconnected;

    bool IsReady { get; }

    /// <summary>Connects; <paramref name="mode"/> applies to a client created now, after a disconnect.</summary>
    Task<BillingResultWrapper> StartConnectionAsync(BillingChoiceMode mode);

    /// <summary>Ends the connection and drops the client; a connection still starting completes as disconnected.</summary>
    void EndConnection();

    Task<ProductDetailsResult> QueryProductDetailsAsync(IReadOnlyList<string> productIds, ProductType type);

    Task<BillingResultWrapper> LaunchBillingFlowAsync(BillingFlowRequest request);

    Task<PurchasesResult> QueryPurchasesAsync(ProductType type);

    Task<BillingResultWrapper> ConsumeAsync(string purchaseToken);

    Task<BillingResultWrapper> AcknowledgePurchaseAsync(string purchaseToken);

    bool IsFeatureSupported(BillingClientFeature feature);

    Task<BillingConfigResult> GetBillingConfigAsync();

    Task<BillingResultWrapper> IsAlternativeBillingOnlyAvailableAsync();

    Task<BillingResultWrapper> ShowAlternativeBillingOnlyInformationDialogAsync();

    Task<AlternativeBillingOnlyReportingDetailsWrapper> CreateAlternativeBillingOnlyReportingDetailsAsync();

    Task<InAppMessageResultWrapper> ShowInAppMessagesAsync();
}

/// <summary>The answer of a product query (Dart's <c>ProductDetailsResponseWrapper</c>).</summary>
internal sealed record ProductDetailsResult(BillingResultWrapper BillingResult,
    IReadOnlyList<ProductDetailsWrapper> Products) : IHasBillingResponse
{
    public BillingResponse ResponseCode => BillingResult.ResponseCode;
}

/// <summary>Purchases, from a query or an update (Dart's <c>PurchasesResultWrapper</c>).</summary>
internal sealed record PurchasesResult(BillingResultWrapper BillingResult, IReadOnlyList<PurchaseWrapper> Purchases)
    : IHasBillingResponse
{
    public BillingResponse ResponseCode => BillingResult.ResponseCode;
}

/// <summary>The billing config (Dart's <c>BillingConfigWrapper</c>).</summary>
internal sealed record BillingConfigResult(BillingResultWrapper BillingResult, string CountryCode) : IHasBillingResponse
{
    public BillingResponse ResponseCode => BillingResult.ResponseCode;
}

/// <summary>The arguments of the purchase flow (Dart's <c>launchBillingFlow</c>).</summary>
internal sealed record BillingFlowRequest(string Product, string? OfferToken, string? AccountId,
    string? ObfuscatedProfileId, string? OldProduct, string? PurchaseToken, ReplacementMode? ReplacementMode)
{
    /// <summary>
    /// The checks the Dart plugin's host does before it launches the flow, with its error codes.
    /// </summary>
    /// <param name="cachedProduct">A product queried before, by id.</param>
    /// <param name="hasActivity">Whether there is an activity to launch over.</param>
    public void Validate(Func<string, ProductDetailsWrapper?> cachedProduct, bool hasActivity)
    {
        var product = cachedProduct(Product) ?? throw Failure("NOT_FOUND", NotQueried(Product));

        if (product.SubscriptionOfferDetails is { } offers
            && (OfferToken is null || offers.All(offer => offer.OfferIdToken != OfferToken)))
            throw Failure("INVALID_OFFER_TOKEN", $"Offer token {OfferToken ?? "null"} for product {Product} is not valid. "
                + "Make sure to only pass offer tokens that belong to the product.");

        if (OldProduct is null
            && (ReplacementMode ?? Plumix.InAppPurchase.ReplacementMode.UnknownReplacementMode)
            != Plumix.InAppPurchase.ReplacementMode.UnknownReplacementMode)
            throw Failure("IN_APP_PURCHASE_REQUIRE_OLD_PRODUCT", "The old product is null. A replacement mode needs the "
                + "subscription it replaces.");

        if (OldProduct is not null && cachedProduct(OldProduct) is null)
            throw Failure("IN_APP_PURCHASE_INVALID_OLD_PRODUCT", NotQueried(OldProduct));

        if (!hasActivity)
            throw Failure("ACTIVITY_UNAVAILABLE", "No activity is available to show the purchase over. Buy with the app "
                + "in the foreground.");
    }

    private static string NotQueried(string product) =>
        $"Details for product {product} are not available: query the product before the purchase.";

    private static InAppPurchaseException Failure(string code, string message) =>
        new(GooglePlayPurchaseDetails.Source, code, message);
}
