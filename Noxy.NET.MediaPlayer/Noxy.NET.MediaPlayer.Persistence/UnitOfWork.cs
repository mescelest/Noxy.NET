using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Repositories;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Persistence.Interfaces.Mappers;
using Noxy.NET.MediaPlayer.Persistence.Repositories;
using Noxy.NET.MediaPlayer.Persistence.Tables.Authentication;
using Noxy.NET.MediaPlayer.Persistence.Tables.Setting;
using Noxy.NET.Shared.Server.Persistence;
using Noxy.NET.Shared.Server.Interfaces;

namespace Noxy.NET.MediaPlayer.Persistence;

public sealed class UnitOfWork(DataContext context, IEntityToTableMapper mapperE2T, ITableToEntityMapper mapperT2E) : IUnitOfWork
{
    private const int SqliteConstraintErrorCode = 19;
    private const string ForeignKeyMessage = "FOREIGN KEY";

    public IAuthenticationRepository Authentication { get; } = new AuthenticationRepository(context);
    public IAdminRepository Admin { get; } = new AdminRepository(context, mapperE2T, mapperT2E);
    public IInviteRepository Invites => Admin;
    public IMediaRepository Media { get; } = new MediaRepository(context, mapperE2T, mapperT2E);
    public IPlaylistRepository Playlist { get; } = new PlaylistRepository(context, mapperE2T, mapperT2E);
    public ILyricsRepository Lyrics { get; } = new LyricsRepository(context, mapperE2T, mapperT2E);
    public IMetadataRepository Metadata { get; } = new MetadataRepository(context, mapperE2T, mapperT2E);
    public ISettingRepository Setting { get; } = new SettingRepository(context, mapperE2T, mapperT2E);

    public async Task Commit(CancellationToken cancellationToken = default)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsRoleNameConflict(exception))
        {
            throw new RoleNameInUseException();
        }
        catch (DbUpdateException exception) when (IsMetadataKeyConflict(exception))
        {
            throw new MetadataKeyConflictException(exception);
        }
        catch (DbUpdateException exception) when (IsMissingReference(exception))
        {
            throw new ItemChangedException(exception);
        }
    }

    public ValueTask DisposeAsync()
    {
        return context.DisposeAsync();
    }

    // A row points at one that is not there: what it referred to was deleted by another request after it was read.
    private static bool IsMissingReference(DbUpdateException exception)
    {
        return exception.InnerException is SqliteException { SqliteErrorCode: SqliteConstraintErrorCode } inner && inner.Message.Contains(ForeignKeyMessage, StringComparison.OrdinalIgnoreCase);
    }

    // The unique index on the role name was hit: another request made a role with that name first. Checked before the metadata keys, which share the column name NameKey.
    private static bool IsRoleNameConflict(DbUpdateException exception)
    {
        return exception.InnerException is SqliteException { SqliteErrorCode: SqliteConstraintErrorCode } inner && inner.Message.Contains($"{TableRole.TableName}.{nameof(TableRole.NameKey)}", StringComparison.Ordinal);
    }

    // A unique index on an item's per-user key was hit: another request created the same item first.
    private static bool IsMetadataKeyConflict(DbUpdateException exception)
    {
        if (exception.InnerException is not SqliteException { SqliteErrorCode: SqliteConstraintErrorCode } inner) return false;

        return inner.Message.Contains(nameof(EntityArtist.NameKey), StringComparison.Ordinal) ||
               inner.Message.Contains(nameof(EntityAlbum.IdentityKey), StringComparison.Ordinal) ||
               inner.Message.Contains(nameof(EntityLyrics.MatchKey), StringComparison.Ordinal) ||
               inner.Message.Contains($"{TableUserSetting.TableName}.{nameof(TableUserSetting.Key)}", StringComparison.Ordinal);
    }
}
