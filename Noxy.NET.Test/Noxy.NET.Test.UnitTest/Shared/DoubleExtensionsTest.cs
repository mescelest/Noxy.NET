using Noxy.NET.Extensions;

namespace Noxy.NET.Test.Shared;

public class DoubleExtensionsTest
{
    // The default tolerance only forgives rounding: sums and parsing of decimal text, not a real difference.
    [Fact]
    public void EqualsWithin_WithoutATolerance_ForgivesRoundingOnly()
    {
        Assert.True((0.1 + 0.2).EqualsWithin(0.3));
        Assert.False(0.3.EqualsWithin(0.3001));
        double? none = null;
        Assert.True(((double?)0.30000000000000004).EqualsWithin(0.3));
        Assert.True(none.EqualsWithin(null));
        Assert.Equal(1e-9, DoubleExtensions.RoundingTolerance);
    }

    [Fact]
    public void Equals_WithinTheTolerance_IsTrue()
    {
        Assert.True(0.1.EqualsWithin(0.1 + 1e-12, 1e-9));
        Assert.True(0.30000000000000004.EqualsWithin(0.3, 1e-9));
    }

    [Fact]
    public void Equals_IsTrueAtTheEdgeOfTheTolerance_AndFalseBeyondIt()
    {
        Assert.True(1.0.EqualsWithin(1.5, 0.5));
        Assert.False(1.0.EqualsWithin(1.5001, 0.5));
    }

    [Fact]
    public void Equals_WorksInBothDirections()
    {
        Assert.True(2.0.EqualsWithin(2.0005, 0.001));
        Assert.True(2.0005.EqualsWithin(2.0, 0.001));
    }

    [Fact]
    public void Equals_OfNaN_IsFalse()
    {
        Assert.False(double.NaN.EqualsWithin(double.NaN, 1));
        Assert.False(1.0.EqualsWithin(double.NaN, 1));
    }

    [Fact]
    public void Equals_OfNullable_TwoNulls_AreEqual_AndOneNullIsNot()
    {
        double? none = null;
        double? some = 0.5;

        Assert.True(none.EqualsWithin(null, 0.001));
        Assert.False(none.EqualsWithin(0.5, 0.001));
        Assert.False(some.EqualsWithin(null, 0.001));
    }

    [Fact]
    public void Equals_OfNullable_ComparesTheValuesWithTheTolerance()
    {
        double? some = 0.5;

        Assert.True(some.EqualsWithin(0.5004, 0.001));
        Assert.False(some.EqualsWithin(0.502, 0.001));
    }
}
