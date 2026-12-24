// Dart parity source (reference): pub.dev/packages/in_app_purchase_android 0.5.5, lib/src/types/*.dart (approximate)

using System.Globalization;

namespace Plumix.InAppPurchase;

/// <summary>
/// A Google Play product. A subscription comes once per offer (base plan and its offers), each with its
/// <see cref="OfferToken"/>; the price is the offer's first pricing phase. Equivalent to
/// <c>GooglePlayProductDetails</c>.
/// </summary>
public sealed class GooglePlayProductDetails : ProductDetails
{
    private readonly SubscriptionOfferDetailsWrapper? _offer;

    private GooglePlayProductDetails(ProductDetailsWrapper product, int? subscriptionIndex, string formattedPrice,
        long priceAmountMicros, string currencyCode)
        : base(product.ProductId, product.Title, product.Description, formattedPrice, priceAmountMicros / 1_000_000.0,
            currencyCode, CurrencySymbolOf(formattedPrice) ?? currencyCode)
    {
        ProductDetails = product;
        SubscriptionIndex = subscriptionIndex;
        _offer = subscriptionIndex is { } index ? product.SubscriptionOfferDetails![index] : null;
    }

    /// <summary>
    /// The products of a Play Billing answer: one for a one-time product, one per base plan and offer for a
    /// subscription. A product without an offer to buy gives none (Dart fails on it).
    /// </summary>
    public static IReadOnlyList<GooglePlayProductDetails> FromProductDetails(ProductDetailsWrapper productDetails)
    {
        if (productDetails.ProductType == ProductType.InApp)
            return productDetails.OneTimePurchaseOfferDetails is { } oneTime
                ? [new GooglePlayProductDetails(productDetails, null, oneTime.FormattedPrice, oneTime.PriceAmountMicros,
                    oneTime.PriceCurrencyCode)]
                : [];

        var products = new List<GooglePlayProductDetails>();
        var offers = productDetails.SubscriptionOfferDetails ?? [];
        for (var index = 0; index < offers.Count; index++)
            if (offers[index].PricingPhases is [var first, ..])
                products.Add(new GooglePlayProductDetails(productDetails, index, first.FormattedPrice,
                    first.PriceAmountMicros, first.PriceCurrencyCode));
        return products;
    }

    /// <summary>The product as Play Billing describes it.</summary>
    public ProductDetailsWrapper ProductDetails { get; }

    /// <summary>
    /// The index of the offer in <see cref="ProductDetailsWrapper.SubscriptionOfferDetails"/>; null for a one-time
    /// product.
    /// </summary>
    public int? SubscriptionIndex { get; }

    /// <summary>The token that buys this offer; null for a one-time product, as in Dart.</summary>
    public string? OfferToken => _offer?.OfferIdToken;

    /// <summary>One-time product or subscription. (Not in Dart, a shortcut to <see cref="ProductDetails"/>.)</summary>
    public ProductType ProductType => ProductDetails.ProductType;

    /// <summary>The subscription's base plan. (Not in Dart, a shortcut to <see cref="ProductDetails"/>.)</summary>
    public string? BasePlanId => _offer?.BasePlanId;

    /// <summary>
    /// The offer on the base plan, when this is one (a trial, an introductory price). (Not in Dart, a shortcut to
    /// <see cref="ProductDetails"/>.)
    /// </summary>
    public string? OfferId => _offer?.OfferId;

    /// <summary>The billing period of the offer's last (recurring) pricing phase. (Not in Dart.)</summary>
    public SubscriptionPeriod? SubscriptionPeriod => BillingPeriods.Parse(_offer?.PricingPhases[^1].BillingPeriod);

    /// <summary>
    /// The characters before the first digit or space of a price, else those after the last one. (Dart's expression
    /// means the same, but its first half always matches: it returns an empty symbol for "4,99 €".)
    /// </summary>
    private static string? CurrencySymbolOf(string price)
    {
        static bool IsSymbol(char c) => !char.IsDigit(c) && !char.IsWhiteSpace(c);

        var start = 0;
        while (start < price.Length && IsSymbol(price[start]))
            start++;
        if (start > 0)
            return price[..start];

        var end = price.Length;
        while (end > 0 && IsSymbol(price[end - 1]))
            end--;
        return end < price.Length ? price[end..] : null;
    }
}

/// <summary>A Google Play purchase. Equivalent to <c>GooglePlayPurchaseDetails</c>.</summary>
public sealed class GooglePlayPurchaseDetails : PurchaseDetails
{
    internal const string Source = "google_play";
    internal const string PurchaseErrorCode = "purchase_error";

    /// <summary>Creates the details.</summary>
    public GooglePlayPurchaseDetails(string? purchaseID, string productID, PurchaseVerificationData verificationData,
        string? transactionDate, PurchaseWrapper billingClientPurchase, PurchaseStatus status)
        : base(purchaseID, productID, verificationData, transactionDate, status)
    {
        BillingClientPurchase = billingClientPurchase;
        PendingCompletePurchase = !billingClientPurchase.IsAcknowledged && status != PurchaseStatus.Pending;
    }

    /// <summary>The purchases of a Play Billing purchase: one per product.</summary>
    public static IReadOnlyList<GooglePlayPurchaseDetails> FromPurchase(PurchaseWrapper purchase)
    {
        var status = purchase.PurchaseState switch
        {
            PurchaseStateWrapper.Purchased => PurchaseStatus.Purchased,
            PurchaseStateWrapper.Pending => PurchaseStatus.Pending,
            _ => PurchaseStatus.Error
        };

        return
        [
            .. purchase.Products.Select(productId => new GooglePlayPurchaseDetails(purchase.OrderId, productId,
                new PurchaseVerificationData(purchase.OriginalJson, purchase.PurchaseToken, Source),
                purchase.PurchaseTime.ToString(CultureInfo.InvariantCulture), purchase, status)
            {
                Error = status == PurchaseStatus.Error ? new IAPError(Source, PurchaseErrorCode, "") : null
            })
        ];
    }

    /// <summary>The purchase as Play Billing describes it.</summary>
    public PurchaseWrapper BillingClientPurchase { get; }

    /// <summary>
    /// The token the Play Developer API knows the purchase by. (Not in Dart, as the properties below: shortcuts to
    /// <see cref="BillingClientPurchase"/>.)
    /// </summary>
    public string PurchaseToken => BillingClientPurchase.PurchaseToken;

    /// <summary>Whether it was acknowledged (by the app or the server).</summary>
    public bool IsAcknowledged => BillingClientPurchase.IsAcknowledged;

    /// <summary>Whether a subscription renews.</summary>
    public bool IsAutoRenewing => BillingClientPurchase.IsAutoRenewing;

    /// <summary>The account id the purchase was made with (<see cref="PurchaseParam.ApplicationUserName"/>).</summary>
    public string? ObfuscatedAccountId => BillingClientPurchase.ObfuscatedAccountId;

    /// <summary>The purchase as Play's JSON.</summary>
    public string OriginalJson => BillingClientPurchase.OriginalJson;

    /// <summary>The signature of <see cref="OriginalJson"/> with the app's license key.</summary>
    public string Signature => BillingClientPurchase.Signature;

    /// <summary>Consumed by the plugin: nothing is left to acknowledge.</summary>
    internal bool IsConsumed { get; set; }
}

/// <summary>
/// A Google Play purchase with Play's own options. Equivalent to <c>GooglePlayPurchaseParam</c>.
/// </summary>
public sealed class GooglePlayPurchaseParam(ProductDetails productDetails, string? applicationUserName = null,
    string? offerToken = null, ChangeSubscriptionParam? changeSubscriptionParam = null,
    string? obfuscatedProfileId = null) : PurchaseParam(productDetails, applicationUserName)
{
    /// <summary>
    /// The subscription offer to buy; defaults to the <see cref="GooglePlayProductDetails.OfferToken"/>. Leave it null
    /// for a one-time product.
    /// </summary>
    public string? OfferToken { get; } = offerToken;

    /// <summary>The subscription this one replaces, for an upgrade or a downgrade.</summary>
    public ChangeSubscriptionParam? ChangeSubscriptionParam { get; } = changeSubscriptionParam;

    /// <summary>
    /// The app's id of the user's profile, for apps with several profiles in an account; Play uses it to detect
    /// irregular activity. Set <see cref="PurchaseParam.ApplicationUserName"/> (the account) too.
    /// </summary>
    public string? ObfuscatedProfileId { get; } = obfuscatedProfileId;
}

/// <summary>
/// Which subscription a purchase replaces, and how. Equivalent to <c>ChangeSubscriptionParam</c>.
/// </summary>
public sealed class ChangeSubscriptionParam(GooglePlayPurchaseDetails oldPurchaseDetails,
    ReplacementMode? replacementMode = null)
{
    /// <summary>
    /// The user's purchase of the old subscription, from the purchase stream or
    /// <see cref="InAppPurchaseAndroidPlatformAddition.QueryPastPurchasesAsync"/>. Its product must have been queried
    /// with <see cref="InAppPurchase.QueryProductDetailsAsync"/> too.
    /// </summary>
    public GooglePlayPurchaseDetails OldPurchaseDetails { get; } = oldPurchaseDetails;

    /// <summary>When the new subscription starts and what the user pays; null leaves it to Play.</summary>
    public ReplacementMode? ReplacementMode { get; } = replacementMode;
}

/// <summary>
/// The user's past Play purchases. Equivalent to <c>QueryPurchaseDetailsResponse</c>.
/// </summary>
/// <param name="PastPurchases">The purchases; empty when there are none or the query failed.</param>
/// <param name="Error">The error, when the query failed.</param>
public sealed record QueryPurchaseDetailsResponse(IReadOnlyList<GooglePlayPurchaseDetails> PastPurchases,
    IAPError? Error = null);

/// <summary>
/// The purchase of a user who chose the app's own billing. Equivalent to <c>GooglePlayUserChoiceDetails</c>.
/// </summary>
/// <param name="OriginalExternalTransactionId">The external transaction of the subscription being replaced; empty
/// otherwise.</param>
/// <param name="ExternalTransactionToken">The token to report the transaction to Google with.</param>
/// <param name="Products">The products to sell.</param>
public sealed record GooglePlayUserChoiceDetails(string OriginalExternalTransactionId, string ExternalTransactionToken,
    IReadOnlyList<GooglePlayUserChoiceDetailsProduct> Products)
{
    /// <summary>Compares by value, the list too.</summary>
    public bool Equals(GooglePlayUserChoiceDetails? other) =>
        ReferenceEquals(this, other) || (other is not null
            && OriginalExternalTransactionId == other.OriginalExternalTransactionId
            && ExternalTransactionToken == other.ExternalTransactionToken
            && ValueEquality.ListEquals(Products, other.Products));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(OriginalExternalTransactionId, ExternalTransactionToken,
        ValueEquality.ListHash(Products));
}

/// <summary>
/// A product of <see cref="GooglePlayUserChoiceDetails"/>. Equivalent to <c>GooglePlayUserChoiceDetailsProduct</c>.
/// </summary>
/// <param name="Id">The product's id.</param>
/// <param name="OfferToken">The offer the user picked; empty for a one-time product.</param>
/// <param name="ProductType">One-time product or subscription.</param>
public sealed record GooglePlayUserChoiceDetailsProduct(string Id, string OfferToken, GooglePlayProductType ProductType);

/// <summary>The kind of a product the user chose. Equivalent to <c>GooglePlayProductType</c>.</summary>
public enum GooglePlayProductType
{
    /// <summary>A one-time product.</summary>
    InApp,

    /// <summary>A subscription.</summary>
    Subs
}
