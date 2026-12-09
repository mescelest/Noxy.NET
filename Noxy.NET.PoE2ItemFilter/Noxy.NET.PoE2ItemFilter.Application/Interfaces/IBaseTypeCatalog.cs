namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

// The base types the picker offers, in groups. Where they come from is not the concern of the screens: today a list in code, later a database.
public interface IBaseTypeCatalog
{
    // The names of the base types of each group, by the name of the group as the picker shows it.
    IReadOnlyDictionary<string, IReadOnlyList<string>> BaseTypes { get; }
}
