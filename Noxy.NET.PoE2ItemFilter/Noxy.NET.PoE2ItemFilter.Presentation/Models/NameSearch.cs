namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// What the name box over a list of the library lets through: names that contain the text, whatever its case. Spaces round the text are no part of it, and no text lets everything through.
public sealed record NameSearch(string Text)
{
    private string Trimmed => Text.Trim();

    public bool IsEmpty => Trimmed.Length == 0;

    public bool Matches(string name) => IsEmpty || name.Contains(Trimmed, StringComparison.OrdinalIgnoreCase);

    // The items whose name matches, in the order they came.
    public IEnumerable<T> Apply<T>(IEnumerable<T> list, Func<T, string> nameOf) => IsEmpty ? list : list.Where(x => Matches(nameOf(x)));
}
