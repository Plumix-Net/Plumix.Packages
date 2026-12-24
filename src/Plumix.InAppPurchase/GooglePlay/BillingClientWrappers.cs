// Dart parity source (reference): pub.dev/packages/in_app_purchase_android 0.5.5,
// lib/src/billing_client_wrappers/*.dart — the types the platform types and the addition expose (approximate)

namespace Plumix.InAppPurchase;

/// <summary>An answer of Play Billing with a status, which <see cref="BillingClientManager"/> retries on.</summary>
internal interface IHasBillingResponse
{
    BillingResponse ResponseCode { get; }
}

/// <summary>The status codes of Play Billing. Equivalent to <c>BillingResponse</c>.</summary>
public enum BillingResponse
{
    /// <summary>The request timed out before Google Play responded.</summary>
    ServiceTimeout,

    /// <summary>The Play Store on the device does not support the feature.</summary>
    FeatureNotSupported,

    /// <summary>The app is not connected to the Play Store service; the plugin reconnects and retries.</summary>
    ServiceDisconnected,

    /// <summary>Success.</summary>
    Ok,

    /// <summary>The user cancelled.</summary>
    UserCanceled,

    /// <summary>The service is down for the moment (no network, for example).</summary>
    ServiceUnavailable,

    /// <summary>Billing is not available on the device or for the user.</summary>
    BillingUnavailable,

    /// <summary>The product cannot be bought.</summary>
    ItemUnavailable,

    /// <summary>The app used the API wrongly, or is not set up for billing in Play Console.</summary>
    DeveloperError,

    /// <summary>A fatal error, or a code this version does not know.</summary>
    Error,

    /// <summary>The user already owns the product.</summary>
    ItemAlreadyOwned,

    /// <summary>The user does not own the product.</summary>
    ItemNotOwned,

    /// <summary>A network error between the device and Play.</summary>
    NetworkError
}

/// <summary>Names of <see cref="BillingResponse"/> as Dart prints them: the error codes and messages contain them.</summary>
internal static class BillingResponses
{
    public static string DartName(this BillingResponse response)
    {
        var name = response.ToString();
        return "BillingResponse." + char.ToLowerInvariant(name[0]) + name[1..];
    }
}

/// <summary>The result of a Play Billing call. Equivalent to <c>BillingResultWrapper</c>.</summary>
/// <param name="ResponseCode">The status.</param>
/// <param name="SubResponseCode">More about the status: 0 — nothing, 1 — payment declined due to insufficient funds,
/// 2 — the user is not eligible for the offer.</param>
/// <param name="DebugMessage">Play's message, in English; not for users.</param>
public sealed record BillingResultWrapper(BillingResponse ResponseCode, int SubResponseCode = 0,
    string? DebugMessage = null) : IHasBillingResponse;

/// <summary>
/// Whether the app sells with Google Play's billing, with its own, or lets the user choose. Equivalent to
/// <c>BillingChoiceMode</c>.
/// </summary>
public enum BillingChoiceMode
{
    /// <summary>Google Play's billing; the default.</summary>
    PlayBillingOnly,

    /// <summary>The app's own billing, in countries where Play allows it.</summary>
    AlternativeBillingOnly,

    /// <summary>The user chooses between Play's billing and the app's; the choice of the app's comes to
    /// <see cref="InAppPurchaseAndroidPlatformAddition.UserChoiceDetailsStream"/>.</summary>
    UserChoiceBilling
}

/// <summary>What a Play Store may or may not support. Equivalent to <c>BillingClientFeature</c>.</summary>
public enum BillingClientFeature
{
    /// <summary>Alternative billing only.</summary>
    AlternativeBillingOnly,

    /// <summary>The billing config (the store's country).</summary>
    BillingConfig,

    /// <summary>External offers.</summary>
    ExternalOffer,

    /// <summary>In-app messages.</summary>
    InAppMessaging,

    /// <summary>Launching a price confirmation flow.</summary>
    PriceChangeConfirmation,

    /// <summary>Product details (subscriptions with offers).</summary>
    ProductDetails,

    /// <summary>Subscriptions.</summary>
    Subscriptions,

    /// <summary>Replacing subscriptions.</summary>
    SubscriptionsUpdate
}

/// <summary>
/// How a new subscription replaces the old one. Equivalent to <c>ReplacementMode</c>; see Google's
/// <see href="https://developer.android.com/google/play/billing/subscriptions#replacement-modes">replacement
/// modes</see>.
/// </summary>
public enum ReplacementMode
{
    /// <summary>Not set: Play decides.</summary>
    UnknownReplacementMode,

    /// <summary>At once; the remaining time of the old one is prorated and credited. Play's default.</summary>
    WithTimeProration,

    /// <summary>At once, the billing cycle unchanged; the user pays the price difference for the rest of the period.
    /// Upgrades only.</summary>
    ChargeProratedPrice,

    /// <summary>At once; the new price is charged at the next renewal.</summary>
    WithoutProration,

    /// <summary>When the old one expires; the new price is charged then. The purchase stream reports it at once, without
    /// a product: an update with an empty <see cref="PurchaseDetails.ProductID"/> and
    /// <see cref="PurchaseStatus.Purchased"/>.</summary>
    Deferred,

    /// <summary>At once, at the full price; the remaining value of the old one is carried over or prorated.</summary>
    ChargeFullPrice
}

/// <summary>The kind of a Google Play product.</summary>
public enum ProductType
{
    /// <summary>A one-time product (<c>inapp</c>).</summary>
    InApp,

    /// <summary>A subscription (<c>subs</c>).</summary>
    Subs
}

/// <summary>A product as Play Billing describes it. Equivalent to <c>ProductDetailsWrapper</c>.</summary>
/// <param name="ProductId">The product's id.</param>
/// <param name="ProductType">One-time product or subscription.</param>
/// <param name="Title">The title with the app's name: <c>100 Gold Coins (Coin selling app)</c>.</param>
/// <param name="Name">The title without the app's name.</param>
/// <param name="Description">The description.</param>
/// <param name="OneTimePurchaseOfferDetails">The offer of a one-time product; null for a subscription.</param>
/// <param name="OneTimePurchaseOfferDetailsList">All offers of a one-time product; null for a subscription.</param>
/// <param name="SubscriptionOfferDetails">The base plans and offers of a subscription; null for a one-time
/// product.</param>
public sealed record ProductDetailsWrapper(string ProductId, ProductType ProductType, string Title, string Name,
    string Description, OneTimePurchaseOfferDetailsWrapper? OneTimePurchaseOfferDetails = null,
    IReadOnlyList<OneTimePurchaseOfferDetailsWrapper>? OneTimePurchaseOfferDetailsList = null,
    IReadOnlyList<SubscriptionOfferDetailsWrapper>? SubscriptionOfferDetails = null)
{
    /// <summary>Compares by value, the lists too.</summary>
    public bool Equals(ProductDetailsWrapper? other) =>
        ReferenceEquals(this, other) || (other is not null && ProductId == other.ProductId
            && ProductType == other.ProductType && Title == other.Title && Name == other.Name
            && Description == other.Description && OneTimePurchaseOfferDetails == other.OneTimePurchaseOfferDetails
            && ValueEquality.ListEquals(OneTimePurchaseOfferDetailsList, other.OneTimePurchaseOfferDetailsList)
            && ValueEquality.ListEquals(SubscriptionOfferDetails, other.SubscriptionOfferDetails));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(ProductId, ProductType, Title, Name, Description,
        OneTimePurchaseOfferDetails, ValueEquality.ListHash(OneTimePurchaseOfferDetailsList),
        ValueEquality.ListHash(SubscriptionOfferDetails));
}

/// <summary>
/// The offer of a one-time product. Equivalent to <c>OneTimePurchaseOfferDetailsWrapper</c>.
/// </summary>
/// <param name="FormattedPrice">The price with its currency sign.</param>
/// <param name="PriceAmountMicros">The price in millionths of the currency's unit.</param>
/// <param name="PriceCurrencyCode">The ISO 4217 currency code.</param>
public sealed record OneTimePurchaseOfferDetailsWrapper(string FormattedPrice, long PriceAmountMicros,
    string PriceCurrencyCode);

/// <summary>
/// A base plan of a subscription, or an offer on one. Equivalent to <c>SubscriptionOfferDetailsWrapper</c>.
/// </summary>
/// <param name="BasePlanId">The base plan.</param>
/// <param name="OfferId">The offer; null for the base plan itself.</param>
/// <param name="OfferTags">The tags set in Play Console.</param>
/// <param name="OfferIdToken">The token that buys it.</param>
/// <param name="PricingPhases">What the user pays, phase by phase (a trial, an introductory price, the regular
/// price).</param>
/// <param name="InstallmentPlanDetails">The commitment of an installment plan; null for other plans.</param>
public sealed record SubscriptionOfferDetailsWrapper(string BasePlanId, string? OfferId,
    IReadOnlyList<string> OfferTags, string OfferIdToken, IReadOnlyList<PricingPhaseWrapper> PricingPhases,
    InstallmentPlanDetailsWrapper? InstallmentPlanDetails = null)
{
    /// <summary>Compares by value, the lists too.</summary>
    public bool Equals(SubscriptionOfferDetailsWrapper? other) =>
        ReferenceEquals(this, other) || (other is not null && BasePlanId == other.BasePlanId
            && OfferId == other.OfferId && ValueEquality.ListEquals(OfferTags, other.OfferTags)
            && OfferIdToken == other.OfferIdToken && ValueEquality.ListEquals(PricingPhases, other.PricingPhases)
            && InstallmentPlanDetails == other.InstallmentPlanDetails);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(BasePlanId, OfferId, ValueEquality.ListHash(OfferTags),
        OfferIdToken, ValueEquality.ListHash(PricingPhases), InstallmentPlanDetails);
}

/// <summary>
/// What a subscriber pays, and for how long. Equivalent to <c>PricingPhaseWrapper</c>.
/// </summary>
/// <param name="BillingCycleCount">How many billing periods the phase lasts, for
/// <see cref="RecurrenceMode.FiniteRecurring"/>.</param>
/// <param name="BillingPeriod">The billing period, ISO 8601 (<c>P1M</c>).</param>
/// <param name="FormattedPrice">The price of a period with its currency sign.</param>
/// <param name="PriceAmountMicros">The price in millionths of the currency's unit.</param>
/// <param name="PriceCurrencyCode">The ISO 4217 currency code.</param>
/// <param name="RecurrenceMode">Whether the phase repeats.</param>
public sealed record PricingPhaseWrapper(int BillingCycleCount, string BillingPeriod, string FormattedPrice,
    long PriceAmountMicros, string PriceCurrencyCode, RecurrenceMode RecurrenceMode);

/// <summary>Whether a <see cref="PricingPhaseWrapper"/> repeats. Equivalent to <c>RecurrenceMode</c>.</summary>
public enum RecurrenceMode
{
    /// <summary>For <see cref="PricingPhaseWrapper.BillingCycleCount"/> billing periods.</summary>
    FiniteRecurring,

    /// <summary>Until cancelled.</summary>
    InfiniteRecurring,

    /// <summary>One charge.</summary>
    NonRecurring
}

/// <summary>
/// The commitment of an installment subscription. Equivalent to <c>InstallmentPlanDetailsWrapper</c>.
/// </summary>
/// <param name="CommitmentPaymentsCount">How many payments the user commits to on signing up.</param>
/// <param name="SubsequentCommitmentPaymentsCount">How many on each renewal of the plan; 0 when it renews without a
/// commitment.</param>
public sealed record InstallmentPlanDetailsWrapper(int CommitmentPaymentsCount, int SubsequentCommitmentPaymentsCount);

/// <summary>A purchase as Play Billing describes it. Equivalent to <c>PurchaseWrapper</c>.</summary>
/// <param name="OrderId">The order id; empty while the purchase is pending.</param>
/// <param name="PackageName">The app it was made in.</param>
/// <param name="PurchaseTime">When, in milliseconds since the Unix epoch.</param>
/// <param name="PurchaseToken">The token the Play Developer API knows the purchase by.</param>
/// <param name="Signature">The signature of <paramref name="OriginalJson"/> with the app's license key.</param>
/// <param name="Products">The products bought.</param>
/// <param name="IsAutoRenewing">Whether a subscription renews; false for a cancelled one and for one-time
/// products.</param>
/// <param name="OriginalJson">The purchase as Play's JSON.</param>
/// <param name="IsAcknowledged">Whether it was acknowledged.</param>
/// <param name="PurchaseState">Paid or pending.</param>
/// <param name="DeveloperPayload">The payload of purchases made with old versions of Play Billing.</param>
/// <param name="ObfuscatedAccountId">The account it was made with (<see cref="PurchaseParam.ApplicationUserName"/>).</param>
/// <param name="ObfuscatedProfileId">The profile it was made with
/// (<see cref="GooglePlayPurchaseParam.ObfuscatedProfileId"/>).</param>
/// <param name="PendingPurchaseUpdate">A change of the subscription that waits for its payment.</param>
public sealed record PurchaseWrapper(string OrderId, string PackageName, long PurchaseTime, string PurchaseToken,
    string Signature, IReadOnlyList<string> Products, bool IsAutoRenewing, string OriginalJson, bool IsAcknowledged,
    PurchaseStateWrapper PurchaseState, string? DeveloperPayload = null, string? ObfuscatedAccountId = null,
    string? ObfuscatedProfileId = null, PendingPurchaseUpdateWrapper? PendingPurchaseUpdate = null)
{
    /// <summary>
    /// Compares by value; the payload and the obfuscated ids do not count, as in Dart (the JSON contains them).
    /// </summary>
    public bool Equals(PurchaseWrapper? other) =>
        ReferenceEquals(this, other) || (other is not null && OrderId == other.OrderId
            && PackageName == other.PackageName && PurchaseTime == other.PurchaseTime
            && PurchaseToken == other.PurchaseToken && Signature == other.Signature
            && ValueEquality.ListEquals(Products, other.Products) && IsAutoRenewing == other.IsAutoRenewing
            && OriginalJson == other.OriginalJson && IsAcknowledged == other.IsAcknowledged
            && PurchaseState == other.PurchaseState && PendingPurchaseUpdate == other.PendingPurchaseUpdate);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(OrderId, PackageName, PurchaseTime, PurchaseToken,
        ValueEquality.ListHash(Products), IsAcknowledged, PurchaseState, PendingPurchaseUpdate);
}

/// <summary>
/// A change of an owned subscription that waits for its payment. Equivalent to <c>PendingPurchaseUpdateWrapper</c>.
/// </summary>
/// <param name="PurchaseToken">The token of the pending transaction.</param>
/// <param name="Products">Its products.</param>
public sealed record PendingPurchaseUpdateWrapper(string PurchaseToken, IReadOnlyList<string> Products)
{
    /// <summary>Compares by value, the list too.</summary>
    public bool Equals(PendingPurchaseUpdateWrapper? other) =>
        ReferenceEquals(this, other) || (other is not null && PurchaseToken == other.PurchaseToken
            && ValueEquality.ListEquals(Products, other.Products));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(PurchaseToken, ValueEquality.ListHash(Products));
}

/// <summary>The state of a <see cref="PurchaseWrapper"/>. Equivalent to <c>PurchaseStateWrapper</c>.</summary>
public enum PurchaseStateWrapper
{
    /// <summary>Unknown; do nothing with such a purchase.</summary>
    UnspecifiedState,

    /// <summary>Paid.</summary>
    Purchased,

    /// <summary>The user started the purchase and has yet to pay (cash at a store, for example).</summary>
    Pending
}

/// <summary>
/// The token to report a transaction made with alternative billing. Equivalent to
/// <c>AlternativeBillingOnlyReportingDetailsWrapper</c>.
/// </summary>
/// <param name="ResponseCode">The status of the call.</param>
/// <param name="DebugMessage">Play's message, in English; not for users.</param>
/// <param name="ExternalTransactionToken">The token for the Play Developer API; empty when the call failed.</param>
public sealed record AlternativeBillingOnlyReportingDetailsWrapper(BillingResponse ResponseCode,
    string? DebugMessage = null, string ExternalTransactionToken = "") : IHasBillingResponse;

/// <summary>What became of an in-app message. Equivalent to <c>InAppMessageResponse</c>.</summary>
public enum InAppMessageResponse
{
    /// <summary>Nothing to do: the user dismissed the message, or there was none.</summary>
    NoActionNeeded,

    /// <summary>The user fixed the subscription's payment; look the purchase token up on the server.</summary>
    SubscriptionStatusUpdated
}

/// <summary>The result of showing in-app messages. Equivalent to <c>InAppMessageResultWrapper</c>.</summary>
/// <param name="ResponseCode">What became of the message.</param>
/// <param name="PurchaseToken">The purchase whose status changed.</param>
public sealed record InAppMessageResultWrapper(InAppMessageResponse ResponseCode, string? PurchaseToken = null);
