using Noxy.NET.Extensions;

namespace Noxy.NET.Test.Shared;

public class DoubleExtensionsTest
{
    [Fact]
    public void Equals_WithinTheTolerance_IsTrue()
    {
        Assert.True(0.1.Equals(0.1 + 1e-12, 1e-9));
        Assert.True(0.30000000000000004.Equals(0.3, 1e-9));
    }

    [Fact]
    public void Equals_IsTrueAtTheEdgeOfTheTolerance_AndFalseBeyondIt()
    {
        Assert.True(1.0.Equals(1.5, 0.5));
        Assert.False(1.0.Equals(1.5001, 0.5));
    }

    [Fact]
    public void Equals_WorksInBothDirections()
    {
        Assert.True(2.0.Equals(2.0005, 0.001));
        Assert.True(2.0005.Equals(2.0, 0.001));
    }

    [Fact]
    public void Equals_OfNaN_IsFalse()
    {
        Assert.False(double.NaN.Equals(double.NaN, 1));
        Assert.False(1.0.Equals(double.NaN, 1));
    }

    [Fact]
    public void Equals_OfNullable_TwoNulls_AreEqual_AndOneNullIsNot()
    {
        double? none = null;
        double? some = 0.5;

        Assert.True(none.Equals(null, 0.001));
        Assert.False(none.Equals(0.5, 0.001));
        Assert.False(some.Equals(null, 0.001));
    }

    [Fact]
    public void Equals_OfNullable_ComparesTheValuesWithTheTolerance()
    {
        double? some = 0.5;

        Assert.True(some.Equals(0.5004, 0.001));
        Assert.False(some.Equals(0.502, 0.001));
    }
}
