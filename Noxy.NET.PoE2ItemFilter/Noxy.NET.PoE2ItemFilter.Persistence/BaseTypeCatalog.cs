using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Persistence.Tables;

namespace Noxy.NET.PoE2ItemFilter.Persistence;

// The base types from the database file, which is created or brought up to date on first use and then read once.
public class BaseTypeCatalog(string pathDatabase) : IBaseTypeCatalog
{
    private readonly Lazy<GameData> _data = new(() => Load(pathDatabase));

    public GameData Data => _data.Value;

    // The file holds nothing of the user's, so one that cannot be read is thrown away and built again.
    private static GameData Load(string path)
    {
        try
        {
            return Read(path);
        }
        catch (SqliteException)
        {
            File.Delete(path);
            return Read(path);
        }
    }

    private static GameData Read(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);

        // No pooling: the file is let go of as soon as it is read.
        string connection = new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString();
        using GameDataContext context = new(new DbContextOptionsBuilder<GameDataContext>().UseSqlite(connection).Options);

        // The lock EF takes while it migrates stays behind if the app is closed in the middle, and the next start would wait for it for ever. Only this app uses the file.
        context.Database.ExecuteSqlRaw("""DROP TABLE IF EXISTS "__EFMigrationsLock";""");
        context.Database.Migrate();

        List<TableTerm> termList = [.. context.Terms.AsNoTracking()];
        ILookup<string, Guid> termIDByCategory = context.CategoryTerms.AsNoTracking().OrderBy(x => x.Position).ToLookup(x => x.CategoryName, x => x.TermID);
        List<TableCategory> categoryList = [.. context.Categories.AsNoTracking().OrderBy(x => x.Position)];

        return new(
            termList.Select(x => new GameTerm(x.ID, x.Kind, x.Name, x.RemovedInPatch, x.ReplacedByID, x.IsDroppable)),
            [.. categoryList.Select(x => new GameCategory(x.Name, [.. termIDByCategory[x.Name]]))]);
    }
}
