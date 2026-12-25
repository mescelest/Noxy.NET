using Microsoft.EntityFrameworkCore;
using Noxy.NET.MediaPlayer.Application.Interfaces.Repositories;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Persistence.Interfaces.Mappers;
using Noxy.NET.MediaPlayer.Persistence.Tables.Setting;

namespace Noxy.NET.MediaPlayer.Persistence.Repositories;

public class AdminRepository(DataContext context, ITableToEntityMapper mapperT2E) : IAdminRepository
{
    public async Task<EntityServerSetting> GetServerSetting(CancellationToken cancellationToken = default)
    {
        TableServerSetting? table = await context.ServerSetting.AsNoTracking().FirstOrDefaultAsync(x => x.ID == TableServerSetting.SingleID, cancellationToken);
        return table is null ? new() : mapperT2E.Map(table);
    }

    public async Task SetGenreSuggestionsEnabled(bool isEnabled, CancellationToken cancellationToken = default)
    {
        await EnsureServerSetting(cancellationToken);
        await context.ServerSetting
            .Where(x => x.ID == TableServerSetting.SingleID)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.GenreSuggestionsEnabled, isEnabled), cancellationToken);
    }

    // The row is made on first use, so reading before anything was saved needs no row.
    private async Task EnsureServerSetting(CancellationToken cancellationToken)
    {
        if (await context.ServerSetting.AnyAsync(x => x.ID == TableServerSetting.SingleID, cancellationToken)) return;

        context.ServerSetting.Add(new() { ID = TableServerSetting.SingleID, TimeCreated = DateTime.UtcNow });
        await context.SaveChangesAsync(cancellationToken);
    }
}
