// Dart parity source (reference): pub.dev/packages/in_app_purchase_storekit 0.4.16,
// lib/src/store_kit_wrappers/*.dart — the types the platform types and the addition expose (approximate)

namespace Plumix.InAppPurchase;

/// <summary>A product as StoreKit describes it. Equivalent to <c>SKProductWrapper</c>.</summary>
/// <param name="ProductIdentifier">The product's id.</param>
/// <param name="LocalizedTitle">The title; empty when App Store Connect has none for the locale.</param>
/// <param name="LocalizedDescription">The description; empty when there is none.</param>
/// <param name="PriceLocale">The currency of the price.</param>
/// <param name="Price">The price, a plain decimal number (<c>4.99</c>).</param>
/// <param name="SubscriptionGroupIdentifier">The subscription group; null for other products.</param>
/// <param name="SubscriptionPeriod">The renewal period; null for other products.</param>
/// <param name="IntroductoryPrice">The introductory offer, if there is one (StoreKit does not say whether this user may
/// still have it).</param>
/// <param name="Discounts">The promotional offers.</param>
public sealed record SKProductWrapper(string ProductIdentifier, string LocalizedTitle, string LocalizedDescription,
    SKPriceLocaleWrapper PriceLocale, string Price, string? SubscriptionGroupIdentifier = null,
    SKProductSubscriptionPeriodWrapper? SubscriptionPeriod = null, SKProductDiscountWrapper? IntroductoryPrice = null,
    IReadOnlyList<SKProductDiscountWrapper>? Discounts = null)
{
    /// <summary>The promotional offers; empty when there are none.</summary>
    public IReadOnlyList<SKProductDiscountWrapper> Discounts { get; init; } = Discounts ?? [];

    /// <summary>The price formatted for its locale, which only the platform can do.</summary>
    internal string? FormattedPrice { get; init; }

    /// <summary>Compares by value, the list too.</summary>
    public bool Equals(SKProductWrapper? other) =>
        ReferenceEquals(this, other) || (other is not null && ProductIdentifier == other.ProductIdentifier
            && LocalizedTitle == other.LocalizedTitle && LocalizedDescription == other.LocalizedDescription
            && PriceLocale == other.PriceLocale && Price == other.Price
            && SubscriptionGroupIdentifier == other.SubscriptionGroupIdentifier
            && SubscriptionPeriod == other.SubscriptionPeriod && IntroductoryPrice == other.IntroductoryPrice
            && ValueEquality.ListEquals(Discounts, other.Discounts));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(ProductIdentifier, LocalizedTitle, LocalizedDescription,
        PriceLocale, Price, SubscriptionGroupIdentifier, SubscriptionPeriod, ValueEquality.ListHash(Discounts));
}

/// <summary>The currency of a price. Equivalent to <c>SKPriceLocaleWrapper</c>.</summary>
/// <param name="CurrencySymbol">The symbol (<c>$</c>); may be empty.</param>
/// <param name="CurrencyCode">The ISO 4217 code.</param>
/// <param name="CountryCode">The locale's country, ISO 3166-1 alpha-2.</param>
public sealed record SKPriceLocaleWrapper(string CurrencySymbol, string CurrencyCode, string CountryCode)
{
    /// <summary>Compares the currency; the country does not count, as in Dart.</summary>
    public bool Equals(SKPriceLocaleWrapper? other) =>
        other is not null && CurrencySymbol == other.CurrencySymbol && CurrencyCode == other.CurrencyCode;

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(CurrencySymbol, CurrencyCode);
}

/// <summary>A length of time. Equivalent to <c>SKProductSubscriptionPeriodWrapper</c>.</summary>
/// <param name="NumberOfUnits">How many units.</param>
/// <param name="Unit">The unit.</param>
public sealed record SKProductSubscriptionPeriodWrapper(int NumberOfUnits, SKSubscriptionPeriodUnit Unit);

/// <summary>
/// The unit of a <see cref="SKProductSubscriptionPeriodWrapper"/>. Equivalent to <c>SKSubscriptionPeriodUnit</c>.
/// </summary>
public enum SKSubscriptionPeriodUnit
{
    /// <summary>Days.</summary>
    Day,

    /// <summary>Weeks.</summary>
    Week,

    /// <summary>Months.</summary>
    Month,

    /// <summary>Years.</summary>
    Year
}

/// <summary>
/// An introductory or promotional offer of a subscription. Equivalent to <c>SKProductDiscountWrapper</c>.
/// </summary>
/// <param name="Price">The price, a plain decimal number.</param>
/// <param name="PriceLocale">Its currency.</param>
/// <param name="NumberOfPeriods">How many <paramref name="SubscriptionPeriod"/>s the offer lasts.</param>
/// <param name="PaymentMode">How the user pays.</param>
/// <param name="SubscriptionPeriod">The period of the offer.</param>
/// <param name="Identifier">The offer's id, for <see cref="SKPaymentDiscountWrapper"/>; null for an introductory
/// one.</param>
/// <param name="Type">Introductory or promotional.</param>
public sealed record SKProductDiscountWrapper(string Price, SKPriceLocaleWrapper PriceLocale, int NumberOfPeriods,
    SKProductDiscountPaymentMode PaymentMode, SKProductSubscriptionPeriodWrapper SubscriptionPeriod, string? Identifier,
    SKProductDiscountType Type);

/// <summary>How the user pays for an offer. Equivalent to <c>SKProductDiscountPaymentMode</c>.</summary>
public enum SKProductDiscountPaymentMode
{
    /// <summary>The reduced price each period.</summary>
    PayAsYouGo,

    /// <summary>The whole offer at once.</summary>
    PayUpFront,

    /// <summary>Nothing. (Dart: <c>freeTrail</c>.)</summary>
    FreeTrial
}

/// <summary>The kind of an offer. Equivalent to <c>SKProductDiscountType</c>.</summary>
public enum SKProductDiscountType
{
    /// <summary>For new subscribers.</summary>
    Introductory,

    /// <summary>A promotional offer, for current and former subscribers; the app signs it.</summary>
    Subscription
}

/// <summary>A payment sent to the App Store. Equivalent to <c>SKPaymentWrapper</c>.</summary>
/// <param name="ProductIdentifier">The product.</param>
/// <param name="ApplicationUsername">The app's id of the user (<see cref="PurchaseParam.ApplicationUserName"/>).</param>
/// <param name="RequestData">Reserved by Apple, as UTF-8 text.</param>
/// <param name="Quantity">How many.</param>
/// <param name="SimulatesAskToBuyInSandbox">Whether the sandbox plays Ask to Buy.</param>
/// <param name="PaymentDiscount">The promotional offer applied.</param>
public sealed record SKPaymentWrapper(string ProductIdentifier, string? ApplicationUsername = null,
    string? RequestData = null, int Quantity = 1, bool SimulatesAskToBuyInSandbox = false,
    SKPaymentDiscountWrapper? PaymentDiscount = null)
{
    /// <summary>Compares by value; the discount does not count, as in Dart.</summary>
    public bool Equals(SKPaymentWrapper? other) =>
        other is not null && ProductIdentifier == other.ProductIdentifier
        && ApplicationUsername == other.ApplicationUsername && RequestData == other.RequestData
        && Quantity == other.Quantity && SimulatesAskToBuyInSandbox == other.SimulatesAskToBuyInSandbox;

    /// <inheritdoc/>
    public override int GetHashCode() =>
        HashCode.Combine(ProductIdentifier, ApplicationUsername, RequestData, Quantity, SimulatesAskToBuyInSandbox);
}

/// <summary>
/// A signed promotional offer to buy a subscription with. The server makes the signature; see Apple's
/// <see href="https://developer.apple.com/documentation/storekit/generating-a-signature-for-promotional-offers">Generating
/// a signature for promotional offers</see>. Equivalent to <c>SKPaymentDiscountWrapper</c>.
/// </summary>
/// <param name="Identifier">The offer (<see cref="SKProductDiscountWrapper.Identifier"/>).</param>
/// <param name="KeyIdentifier">The key the signature was made with.</param>
/// <param name="Nonce">The UUID in the signature.</param>
/// <param name="Signature">The signature.</param>
/// <param name="Timestamp">When it was made, in milliseconds since the Unix epoch; valid for 24 hours.</param>
public sealed record SKPaymentDiscountWrapper(string Identifier, string KeyIdentifier, string Nonce, string Signature,
    long Timestamp)
{
    /// <summary>
    /// The mandatory field that is missing or malformed, or null: StoreKit's initializer would fail on it.
    /// </summary>
    internal string? InvalidField() => this switch
    {
        { Identifier: null or "" } => "identifier",
        { KeyIdentifier: null or "" } => "keyIdentifier",
        _ when !Guid.TryParse(Nonce, out _) => "nonce",
        { Signature: null or "" } => "signature",
        { Timestamp: <= 0 } => "timestamp",
        _ => null
    };
}

/// <summary>A transaction of the payment queue. Equivalent to <c>SKPaymentTransactionWrapper</c>.</summary>
/// <param name="Payment">What was bought.</param>
/// <param name="TransactionState">Where the transaction stands.</param>
/// <param name="OriginalTransaction">The first transaction, for a restored one or a renewal.</param>
/// <param name="TransactionTimeStamp">When, in seconds since the Unix epoch; null unless purchased or restored.</param>
/// <param name="TransactionIdentifier">The transaction's id; null unless purchased or restored.</param>
/// <param name="Error">Why it failed.</param>
public sealed record SKPaymentTransactionWrapper(SKPaymentWrapper Payment,
    SKPaymentTransactionStateWrapper TransactionState, SKPaymentTransactionWrapper? OriginalTransaction = null,
    double? TransactionTimeStamp = null, string? TransactionIdentifier = null, SKError? Error = null);

/// <summary>
/// The state of a <see cref="SKPaymentTransactionWrapper"/>. Equivalent to <c>SKPaymentTransactionStateWrapper</c>.
/// </summary>
public enum SKPaymentTransactionStateWrapper
{
    /// <summary>Being processed.</summary>
    Purchasing,

    /// <summary>Paid.</summary>
    Purchased,

    /// <summary>Failed or cancelled; see <see cref="SKPaymentTransactionWrapper.Error"/>.</summary>
    Failed,

    /// <summary>Bought before.</summary>
    Restored,

    /// <summary>Waiting for someone else (Ask to Buy).</summary>
    Deferred,

    /// <summary>Unknown.</summary>
    Unspecified
}

/// <summary>
/// An error of StoreKit. Equivalent to <c>SKError</c>. Dart also throws it when a restore fails; here it is then the
/// <see cref="InAppPurchaseException.Details"/> of the exception.
/// </summary>
/// <param name="Code">The code; in the domain <c>SKErrorDomain</c> one of Apple's <c>SKError.Code</c> (2 — the user
/// cancelled).</param>
/// <param name="Domain">The error domain.</param>
/// <param name="UserInfo">More; the values are strings, numbers, lists, dictionaries and nested errors.</param>
public sealed record SKError(int Code, string Domain, IReadOnlyDictionary<string, object?>? UserInfo)
{
    /// <summary>Compares by value, <see cref="UserInfo"/> at any depth.</summary>
    public bool Equals(SKError? other) =>
        other is not null && Code == other.Code && Domain == other.Domain
        && ValueEquality.DeepEquals(UserInfo, other.UserInfo);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Code, Domain, UserInfo?.Count);
}

/// <summary>The App Store of a country. Equivalent to <c>SKStorefrontWrapper</c>.</summary>
/// <param name="CountryCode">The country, ISO 3166-1 alpha-3.</param>
/// <param name="Identifier">Apple's id of the storefront.</param>
public sealed record SKStorefrontWrapper(string CountryCode, string Identifier);

/// <summary>
/// Answers the payment queue's questions; set it with
/// <see cref="InAppPurchaseStoreKitPlatformAddition.SetDelegateAsync"/>. StoreKit calls it on its own thread and waits
/// for the answer. Equivalent to <c>SKPaymentQueueDelegateWrapper</c>.
/// </summary>
public abstract class SKPaymentQueueDelegateWrapper
{
    /// <summary>
    /// Whether a transaction continues after the App Store's country changed during it. When false, it fails with
    /// <c>SKErrorStoreProductNotAvailable</c>. True by default.
    /// </summary>
    public virtual bool ShouldContinueTransaction(SKPaymentTransactionWrapper transaction,
        SKStorefrontWrapper storefront) => true;

    /// <summary>
    /// Whether the system shows the price consent sheet now, after a subscription's price went up. When false, show it
    /// later with <see cref="InAppPurchaseStoreKitPlatformAddition.ShowPriceConsentIfNeededAsync"/>. True by default.
    /// </summary>
    public virtual bool ShouldShowPriceConsent() => true;
}
