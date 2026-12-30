namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// Static FX rates used to normalise claim amounts into the group reporting
/// currency (USD) for dashboard totals. These are fixed demo rates — in
/// production they would come from a daily treasury FX feed, and each claim
/// would store the rate applied at transaction time for auditability.
/// Claims themselves always keep their local settlement currency.
/// </summary>
public static class FxRates
{
    public const string BaseCurrency = "USD";

    private static readonly IReadOnlyDictionary<string, decimal> RatesToUsd =
        new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            ["USD"] = 1m,
            ["GBP"] = 1.25m,
            ["INR"] = 0.012m,
            ["AED"] = 0.27m,
            ["SGD"] = 0.74m,
            ["CHF"] = 1.12m,
        };

    public static decimal ToUsd(decimal amount, string currency) =>
        amount * (RatesToUsd.TryGetValue(currency, out var rate) ? rate : 1m);
}
