namespace Noxy.NET.PoE2ItemFilter.Presentation.Text;

// A count with its noun, as the cards and rows of the filter say it: "1 rule", "3 rules".
public static class CountText
{
    public static string Of(int count, string singular)
    {
        return count == 1 ? $"{count} {singular}" : $"{count} {singular}s";
    }
}
