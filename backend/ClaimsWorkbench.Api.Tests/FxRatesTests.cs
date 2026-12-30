using ClaimsWorkbench.Api.Services;
using Xunit;

namespace ClaimsWorkbench.Api.Tests;

public class FxRatesTests
{
    [Fact]
    public void ToInr_ConvertsKnownCurrencies()
    {
        Assert.Equal(10500m, FxRates.ToInr(100m, "GBP"));
        Assert.Equal(8400m, FxRates.ToInr(100m, "USD"));
        Assert.Equal(2280m, FxRates.ToInr(100m, "AED"));
        Assert.Equal(6200m, FxRates.ToInr(100m, "SGD"));
        Assert.Equal(100m, FxRates.ToInr(100m, "INR"));
    }

    [Fact]
    public void ToInr_IsCaseInsensitive()
    {
        Assert.Equal(FxRates.ToInr(100m, "USD"), FxRates.ToInr(100m, "usd"));
    }

    [Fact]
    public void ToInr_UnknownCurrency_ReturnsAmountUnchanged()
    {
        Assert.Equal(500m, FxRates.ToInr(500m, "XXX"));
    }

    [Fact]
    public void BaseCurrency_IsInr()
    {
        Assert.Equal("INR", FxRates.BaseCurrency);
    }
}
