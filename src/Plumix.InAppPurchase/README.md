# Plumix.InAppPurchase

[![NuGet](https://img.shields.io/nuget/v/Plumix.InAppPurchase)](https://www.nuget.org/packages/Plumix.InAppPurchase)

In-app purchases for [Plumix](https://github.com/Plumix-Net/Plumix) and other .NET Android / iOS apps — a port of
Flutter's [in_app_purchase](https://pub.dev/packages/in_app_purchase): one API over the **App Store** (StoreKit) and
**Google Play Billing** (Play Billing Library 9).

## Installation

```bash
dotnet add package Plumix.InAppPurchase --prerelease
```

## Usage

```csharp
using Plumix.InAppPurchase;

var store = InAppPurchase.Instance;

// 1. Listen from the start of the app
store.PurchaseStream.Subscribe(new PurchaseObserver(async purchases =>
{
    foreach (var purchase in purchases)
    {
        if (purchase.Status is PurchaseStatus.Purchased or PurchaseStatus.Restored)
            await backend.VerifyAndGrantAsync(purchase);          // verify on your server
        if (purchase.PendingCompletePurchase)
            await store.CompletePurchaseAsync(purchase);          // finish / acknowledge
    }
}));

// 2. Products
if (!await store.IsAvailableAsync()) return;
var response = await store.QueryProductDetailsAsync(new HashSet<string> { "pro.month", "pro.year" });

// 3. Buy (subscriptions are bought as non-consumables)
await store.BuyNonConsumableAsync(new PurchaseParam(response.ProductDetails[0], applicationUserName: userId));
```

`ApplicationUserName` ties the purchase to your user: on the App Store a UUID string becomes the transaction's
`appAccountToken`, on Play the obfuscated account id. Verify on the server:

| Store | What to send | Server API |
|---|---|---|
| App Store | `PurchaseID` (the transaction id) | App Store Server API `GET /inApps/v1/transactions/{id}`, Server Notifications V2 |
| Google Play | `VerificationData.ServerVerificationData` (the purchase token) | Play Developer API `purchases.subscriptionsv2` / `purchases.products`, Real-time developer notifications |

Purchases made while the app was closed: the App Store sends its unfinished transactions to the first listener; Play
does not — call `RestorePurchasesAsync()` (they come as `Restored`) or `QueryPastPurchasesAsync()` at start.

On Play a subscription comes once per offer (`GooglePlayProductDetails.BasePlanId`, `OfferId`, `OfferToken`); the
price is the offer's first pricing phase, `SubscriptionPeriod` the recurring one. Unacknowledged Play purchases are
refunded after three days — complete them (or acknowledge on the server).

Consumables: `BuyConsumableAsync` consumes the purchase on Play as soon as it is paid, before the stream reports it; if
that fails, the purchase comes with the error `consume_purchase_failed`. To consume only after delivery, pass
`autoConsume: false` and call `ConsumePurchaseAsync` of the Play addition.

### Google Play features

```csharp
if (OperatingSystem.IsAndroid())
{
    var play = store.GetPlatformAddition<InAppPurchaseAndroidPlatformAddition>()!;

    // What the user owns now
    var past = await play.QueryPastPurchasesAsync();

    // Upgrade a subscription: the old purchase and how to replace it
    await store.BuyNonConsumableAsync(new GooglePlayPurchaseParam(newProduct, userId,
        changeSubscriptionParam: new ChangeSubscriptionParam(past.PastPurchases[0], ReplacementMode.WithTimeProration)));

    // "Your payment was declined" messages of Google Play
    if (await play.IsFeatureSupportedAsync(BillingClientFeature.InAppMessaging))
        await play.ShowInAppMessagesAsync();
}
```

Also there: alternative billing (`SetBillingChoiceAsync`, `IsAlternativeBillingOnlyAvailableAsync`,
`ShowAlternativeBillingOnlyInformationDialogAsync`, `CreateAlternativeBillingOnlyReportingDetailsAsync`,
`UserChoiceDetailsStream`).

### App Store features

```csharp
if (OperatingSystem.IsIOS())
{
    var appStore = store.GetPlatformAddition<InAppPurchaseStoreKitPlatformAddition>()!;

    await appStore.PresentCodeRedemptionSheetAsync();                            // offer codes
    var receipt = await appStore.RefreshPurchaseVerificationDataAsync();         // a new app receipt
    await appStore.SetDelegateAsync(new QueueDelegate());                        // storefront changes, price consent

    // Quantity, Ask to Buy in the sandbox, a promotional offer signed by your server
    await store.BuyNonConsumableAsync(new AppStorePurchaseParam(product, userId, discount:
        new SKPaymentDiscountWrapper(offerId, keyId, nonce, signature, timestamp)));
}
```

## API

| Plumix.InAppPurchase | in_app_purchase |
|---|---|
| `InAppPurchase.Instance` | `InAppPurchase.instance` |
| `PurchaseStream` (`IObservable`) | `purchaseStream` |
| `IsAvailableAsync()`, `QueryProductDetailsAsync(ids)` | `isAvailable()`, `queryProductDetails(ids)` |
| `BuyNonConsumableAsync(param)`, `BuyConsumableAsync(param, autoConsume)` | `buyNonConsumable`, `buyConsumable` |
| `CompletePurchaseAsync(purchase)`, `RestorePurchasesAsync(userName)` | `completePurchase`, `restorePurchases` |
| `CountryCodeAsync()` | `countryCode()` |
| `GetPlatformAddition<T>()`, `InAppPurchasePlatformAddition`, `InAppPurchasePlatformAdditionProvider` | same |
| `InAppPurchaseAndroidPlatformAddition`, `InAppPurchaseStoreKitPlatformAddition` | same, methods with `Async` |
| `ProductDetails`, `AppStoreProductDetails.SKProduct`, `GooglePlayProductDetails.ProductDetails` | same |
| `PurchaseDetails`, `AppStorePurchaseDetails.SKPaymentTransaction`, `GooglePlayPurchaseDetails.BillingClientPurchase` | same |
| `PurchaseVerificationData`, `PurchaseStatus`, `IAPError`, `InAppPurchaseException` | same |
| `PurchaseParam`, `GooglePlayPurchaseParam`, `ChangeSubscriptionParam`, `ReplacementMode`, `AppStorePurchaseParam` | same |
| `ProductDetailsWrapper`, `PurchaseWrapper`, `SKProductWrapper`, `SKPaymentTransactionWrapper` and what they contain | same |
| `InAppPurchasePlatform.Instance` (replace in tests) | `InAppPurchasePlatform.instance` |

## Deviations

**iOS runs on StoreKit 1.** The Dart package uses StoreKit 2 from iOS 15; that is Swift-only API, which .NET cannot
bind. `PurchaseID` is the same transaction id StoreKit 2 and the App Store Server API use;
`ServerVerificationData` is the app receipt instead of a signed transaction. The StoreKit 2 members:

| in_app_purchase_storekit (StoreKit 2) | Here |
|---|---|
| `Sk2PurchaseParam.quantity` | `AppStorePurchaseParam.Quantity` |
| `Sk2PurchaseParam.promotionalOffer`, `SK2PromotionalOffer`, `SK2SubscriptionOfferSignature` | `AppStorePurchaseParam.Discount` |
| `AppStoreProduct2Details.sk2Product` | `AppStoreProductDetails.SKProduct` |
| `SK2PurchaseDetails.appAccountToken` | `AppStorePurchaseDetails.ApplicationUsername` |
| `sync()` | no equivalent; `RestorePurchasesAsync()` or `RefreshPurchaseVerificationDataAsync()` do part of it |
| `showManageSubscriptions()` | none; open `https://apps.apple.com/account/subscriptions` |
| `isIntroductoryOfferEligible()`, `Sk2PurchaseParam.introductoryOfferEligibilityCompactJWS` | none; the server can tell from the receipt |
| `isWinBackOfferEligible()`, `Sk2PurchaseParam.winBackOfferId` | none |
| `SK2PurchaseDetails.expirationDate`, the signed (JWS) transaction | none; ask the App Store Server API by `PurchaseID` |
| `enableStoreKit1()`, `enableStoreKit2()` | not needed |

**Not ported:** the raw wrapper libraries (`billing_client_wrappers.dart`, `store_kit_wrappers.dart`) as APIs of their
own — only their types that the API above exposes; with them `enablePendingPurchases` for prepaid plans, which Dart
offers only on the raw `BillingClientManager`.

**Behavior that differs on purpose:**

- Errors are `InAppPurchaseException` everywhere (Dart: `PlatformException`, `SKError`, `InAppPurchaseException`). A
  failed App Store restore has the `SKError` in `Details`.
- Play refusals that Dart drops are reported: `QueryProductDetailsAsync` sets `Error` when nothing was found,
  `RestorePurchasesAsync` throws and `QueryPastPurchasesAsync` sets `Error` (`restore_transactions_failed`),
  `CompletePurchaseAsync`, `CountryCodeAsync` and `ShowInAppMessagesAsync` throw.
- `RestorePurchasesAsync` on Play leaves a purchase that is not paid yet `Pending`; Dart marks it restored.
- A Play call that finds the service disconnected is retried three times; Dart retries without end.
- `BuyConsumableAsync(autoConsume: false)` stops an earlier auto-consume of the same product on Play, and is accepted on
  iOS, where Dart asserts.
- `CurrencySymbol` on Play finds the symbol after the number too (`4,99 €`); Dart returns an empty one.
- `ProductDetails.Price` on the App Store is formatted for the store's locale; Dart on StoreKit 1 puts the symbol before
  the number.
- Purchases the user starts on the App Store page continue in the app through StoreKit itself; Dart adds the payment
  anew.
- Other platforms (macOS too, which the Dart package supports) report the store as unavailable and have no addition.
