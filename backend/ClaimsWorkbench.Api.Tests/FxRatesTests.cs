using ClaimsWorkbench.Api.Services;
using Xunit;

namespace ClaimsWorkbench.Api.Tests;

public class FxRatesTests
{
    [Fact]
    public void ToUsd_ConvertsKnownCurrencies()
    {
        Assert.Equal(125m, FxRates.ToUsd(100m, "GBP"));
        Assert.Equal(1.2m, FxRates.ToUsd(100m, "INR"));
        Assert.Equal(27m, FxRates.ToUsd(100m, "AED"));
        Assert.Equal(74m, FxRates.ToUsd(100m, "SGD"));
        Assert.Equal(112m, FxRates.ToUsd(100m, "CHF"));
        Assert.Equal(100m, FxRates.ToUsd(100m, "USD"));
    }

    [Fact]
    public void ToUsd_IsCaseInsensitive()
    {
        Assert.Equal(FxRates.ToUsd(100m, "USD"), FxRates.ToUsd(100m, "usd"));
    }

    [Fact]
    public void ToUsd_UnknownCurrency_ReturnsAmountUnchanged()
    {
        Assert.Equal(500m, FxRates.ToUsd(500m, "XXX"));
    }

    [Fact]
    public void BaseCurrency_IsUsd()
    {
        Assert.Equal("USD", FxRates.BaseCurrency);
    }
}
