namespace Plumix.InAppPurchase;

/// <summary>ISO 8601 durations of store billing periods (<c>P1M</c>, <c>P1Y</c>, <c>P1W</c>, <c>P3D</c>).</summary>
internal static class BillingPeriods
{
    public static SubscriptionPeriod? Parse(string? iso)
    {
        if (string.IsNullOrEmpty(iso) || iso[0] != 'P' || iso.Length < 3)
            return null;

        var unit = iso[^1] switch
        {
            'D' => SubscriptionPeriodUnit.Day,
            'W' => SubscriptionPeriodUnit.Week,
            'M' => SubscriptionPeriodUnit.Month,
            'Y' => SubscriptionPeriodUnit.Year,
            _ => (SubscriptionPeriodUnit?) null
        };

        return unit is { } u && int.TryParse(iso.AsSpan(1, iso.Length - 2), out var count) && count > 0
            ? new SubscriptionPeriod(count, u)
            : null;
    }
}
