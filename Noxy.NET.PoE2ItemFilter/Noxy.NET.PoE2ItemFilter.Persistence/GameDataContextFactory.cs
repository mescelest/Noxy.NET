using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Noxy.NET.PoE2ItemFilter.Persistence;

// For the dotnet ef tool only: it needs a context to compare the model with, never a real database.
public class GameDataContextFactory : IDesignTimeDbContextFactory<GameDataContext>
{
    public GameDataContext CreateDbContext(string[] args)
    {
        return new(new DbContextOptionsBuilder<GameDataContext>().UseSqlite("Data Source=design.db").Options);
    }
}
