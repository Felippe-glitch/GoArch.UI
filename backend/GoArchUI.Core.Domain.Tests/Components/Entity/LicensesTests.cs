using GoArchUI.Core.Domain.Components.Entity;

namespace GoArchUI.Core.Domain.Tests.Components.Entity;

public class LicensesTests
{
    [Theory]
    [InlineData("mit", "MIT")]
    [InlineData(" apache-2.0 ", "Apache-2.0")]
    [InlineData("Unlicense", "Unlicense")]
    public void Normalize_ReturnsCanonicalIdentifier(string license, string expected)
    {
        Assert.Equal(expected, Licenses.Normalize(license));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("GPL-3.0")]
    [InlineData("proprietary")]
    public void Normalize_RejectsUnsupportedLicense(string? license)
    {
        Assert.Throws<ArgumentException>(() => Licenses.Normalize(license));
    }
}
