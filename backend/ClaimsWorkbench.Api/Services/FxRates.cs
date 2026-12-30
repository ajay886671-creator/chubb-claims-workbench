namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// Static FX rates used to normalise claim amounts into the group reporting
/// currency (INR) for dashboard totals. These are fixed demo rates — in
/// production they would come from a daily treasury FX feed, and each claim
/// would store the rate applied at transaction time for auditability.
/// Claims themselves always keep their local settlement currency.
/// </summary>
public static class FxRates
{
    public const string BaseCurrency = "INR";

    private static readonly IReadOnlyDictionary<string, decimal> RatesToInr =
        new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            ["INR"] = 1m,
            ["GBP"] = 105m,
            ["USD"] = 84m,
            ["AED"] = 22.8m,
            ["SGD"] = 62m,
        };

    public static decimal ToInr(decimal amount, string currency) =>
        amount * (RatesToInr.TryGetValue(currency, out var rate) ? rate : 1m);
}
