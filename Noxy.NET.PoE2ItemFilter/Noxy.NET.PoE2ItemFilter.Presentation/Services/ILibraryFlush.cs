namespace Noxy.NET.PoE2ItemFilter.Presentation.Services;

public interface ILibraryFlush
{
    // Writes what is still waiting to be written.
    Task Flush();
}
