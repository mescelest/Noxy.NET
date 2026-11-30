namespace Noxy.NET.Extensions;

public static class DoubleExtensions
{
    extension(double value)
    {
        // Whether the two numbers are no further apart than the tolerance. Floating-point numbers are never compared with ==, since rounding makes an exact match unreliable. A number that is not a number matches nothing.
        public bool Equals(double other, double tolerance)
        {
            return Math.Abs(value - other) <= tolerance;
        }
    }

    extension(double? value)
    {
        // As for a double, and two missing numbers match each other.
        public bool Equals(double? other, double tolerance)
        {
            if (value is null || other is null) return value is null && other is null;

            return value.Value.Equals(other.Value, tolerance);
        }
    }
}
