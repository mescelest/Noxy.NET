namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The comparer of a row by one value of it, for TableSort.Apply.
public static class SortKey
{
    public static IComparer<T> Of<T, TKey>(Func<T, TKey> key, IComparer<TKey> comparer)
    {
        return Comparer<T>.Create((a, b) => comparer.Compare(key(a), key(b)));
    }

    public static IComparer<T> Of<T>(Func<T, string> key)
    {
        return Of(key, StringComparer.OrdinalIgnoreCase);
    }
}
