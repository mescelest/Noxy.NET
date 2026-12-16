namespace Noxy.NET.Shared.Extensions;

public static class DoubleExtensions
{
    // For numbers that are equal apart from rounding (sums of steps, text parsed to a number). A tolerance for a real difference, such as a pixel or a hundredth of a second, is chosen where it is used.
    public const double RoundingTolerance = 1e-9;

    extension(double value)
    {
        // Whether the two numbers are no further apart than the tolerance. Floating-point numbers are never compared with ==, since rounding makes an exact match unreliable. Without a tolerance, only rounding is forgiven. A number that is not a number matches nothing. Not named Equals: a double has its own Equals, which wins over an extension for a call without a tolerance and would compare exactly.
        public bool EqualsWithin(double other, double tolerance = RoundingTolerance)
        {
            return Math.Abs(value - other) <= tolerance;
        }
    }

    extension(double? value)
    {
        // As for a double, and two missing numbers match each other.
        public bool EqualsWithin(double? other, double tolerance = RoundingTolerance)
        {
            if (value is null || other is null) return value is null && other is null;

            return value.Value.EqualsWithin(other.Value, tolerance);
        }
    }
}
