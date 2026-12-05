using System.Text.Json;
using Microsoft.Data.Sqlite;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Domain.Responses.Metadata;
using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;
using Noxy.NET.MediaPlayer.Domain.Responses.Setting;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Storage.Stores;

public class SqliteMetadataStore : IMetadataStore, IMetadataListStore
{
    // SQLite's result codes for a file that is not a database and for a damaged one.
    private const int SqliteCorrupt = 11;
    private const int SqliteNotADatabase = 26;

    private const string MediaFileTable = "MediaFile";
    private const string PlaylistTable = "Playlist";
    private const string PlaylistDetailTable = "PlaylistDetail";
    private const string FileStateTable = "FileState";
    private const string LibraryETagKey = "LibraryETag";
    private const string OwnerUserIDKey = "OwnerUserID";
    private const string PlaylistListETagKey = "PlaylistListETag";
    private const string UserSettingTable = "UserSetting";
    private const string ArtistTable = "Artist";
    private const string AlbumTable = "Album";
    private const string GenreTable = "Genre";
    private const string SettingListETagKey = "SettingListETag";
    private const string ArtistListETagKey = "ArtistListETag";
    private const string AlbumListETagKey = "AlbumListETag";
    private const string GenreListETagKey = "GenreListETag";

    private readonly SemaphoreSlim _readyLock = new(1, 1);
    private readonly string _databasePath;
    private readonly string _connectionString;
    private bool _ready;

    public SqliteMetadataStore(string databasePath)
    {
        _databasePath = databasePath;
        _connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath, Mode = SqliteOpenMode.ReadWriteCreate, Pooling = true }.ToString();

        Setting = new SqliteListStore<ResponseSetting, string>(this, UserSettingTable, SettingListETagKey, x => x.Key);
        Artist = new SqliteListStore<ResponseArtist, Guid>(this, ArtistTable, ArtistListETagKey, x => x.ID);
        Album = new SqliteListStore<ResponseAlbum, Guid>(this, AlbumTable, AlbumListETagKey, x => x.ID);
        Genre = new SqliteListStore<ResponseGenre, Guid>(this, GenreTable, GenreListETagKey, x => x.ID);
    }

    public IListStore<ResponseSetting, string> Setting { get; }

    public IListStore<ResponseArtist, Guid> Artist { get; }

    public IListStore<ResponseAlbum, Guid> Album { get; }

    public IListStore<ResponseGenre, Guid> Genre { get; }

    public async Task<List<ResponseMediaFile>> GetMediaFileList()
    {
        return await ReadList<ResponseMediaFile>(MediaFileTable);
    }

    public async Task<ResponseMediaFile?> GetMediaFile(Guid id)
    {
        return await ReadOne<ResponseMediaFile>(MediaFileTable, id.ToString());
    }

    public async Task ReplaceMediaFileList(List<ResponseMediaFile> mediaFileList)
    {
        await ReplaceTable(MediaFileTable, mediaFileList, x => x.ID.ToString(), FileStateTable);
    }

    public async Task SaveMediaFile(ResponseMediaFile mediaFile)
    {
        await Upsert(MediaFileTable, mediaFile.ID, mediaFile);
    }

    public async Task DeleteMediaFile(Guid id)
    {
        await DeleteWithDependent(MediaFileTable, FileStateTable, id.ToString());
    }

    public async Task<List<ResponsePlaylist>> GetPlaylistList()
    {
        return await ReadList<ResponsePlaylist>(PlaylistTable);
    }

    public async Task ReplacePlaylistList(List<ResponsePlaylist> playlistList)
    {
        await ReplaceTable(PlaylistTable, playlistList, x => x.ID.ToString(), PlaylistDetailTable);
    }

    public async Task SavePlaylist(ResponsePlaylist playlist)
    {
        await Upsert(PlaylistTable, playlist.ID, playlist);
    }

    public async Task DeletePlaylist(Guid id)
    {
        await DeleteWithDependent(PlaylistTable, PlaylistDetailTable, id.ToString());
    }

    public async Task<ResponsePlaylistDetail?> GetPlaylistDetail(Guid id)
    {
        return await ReadOne<ResponsePlaylistDetail>(PlaylistDetailTable, id.ToString());
    }

    public async Task SavePlaylistDetail(ResponsePlaylistDetail detail)
    {
        await Upsert(PlaylistDetailTable, detail.ID, detail);
    }

    public async Task<List<Guid>> GetHeldPlaylistIDList()
    {
        await using SqliteConnection connection = await Open();
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"SELECT ID FROM {PlaylistDetailTable} ORDER BY RowID";

        List<Guid> idList = [];
        await using SqliteDataReader reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync()) idList.Add(Guid.Parse(reader.GetString(0)));

        return idList;
    }

    public async Task<string?> GetLibraryETag()
    {
        return await GetSetting(LibraryETagKey);
    }

    public async Task SetLibraryETag(string? eTag)
    {
        await SetSetting(LibraryETagKey, eTag);
    }

    public async Task<string?> GetPlaylistListETag()
    {
        return await GetSetting(PlaylistListETagKey);
    }

    public async Task SetPlaylistListETag(string? eTag)
    {
        await SetSetting(PlaylistListETagKey, eTag);
    }

    public async Task<Guid?> GetOwnerUserID()
    {
        return Guid.TryParse(await GetSetting(OwnerUserIDKey), out Guid id) ? id : null;
    }

    public async Task SetOwnerUserID(Guid? id)
    {
        await SetSetting(OwnerUserIDKey, id?.ToString());
    }

    public async Task<List<FileState>> GetFileStateList()
    {
        return await ReadList<FileState>(FileStateTable);
    }

    public async Task SaveFileState(FileState fileState)
    {
        await Upsert(FileStateTable, fileState.MediaFileID, fileState);
    }

    public async Task DeleteFileState(Guid mediaFileID)
    {
        await Delete(FileStateTable, mediaFileID.ToString());
    }

    internal async Task<List<T>> ReadList<T>(string table)
    {
        await using SqliteConnection connection = await Open();
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"SELECT Json FROM {table} ORDER BY RowID";

        List<T> list = [];
        await using SqliteDataReader reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync()) list.Add(Deserialize<T>(reader.GetString(0)));

        return list;
    }

    private async Task<T?> ReadOne<T>(string table, string id) where T : class
    {
        await using SqliteConnection connection = await Open();
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"SELECT Json FROM {table} WHERE ID = $id";
        command.Parameters.AddWithValue("$id", id);

        return await command.ExecuteScalarAsync() is string json ? Deserialize<T>(json) : null;
    }

    // Removes the row and, in the same transaction, the row with the same ID in the table that depends on it.
    private async Task DeleteWithDependent(string table, string dependentTable, string id)
    {
        await using SqliteConnection connection = await Open();
        await using SqliteTransaction transaction = (SqliteTransaction)await connection.BeginTransactionAsync();

        await Execute(connection, transaction, $"DELETE FROM {table} WHERE ID = $id", ("$id", id));
        await Execute(connection, transaction, $"DELETE FROM {dependentTable} WHERE ID = $id", ("$id", id));

        await transaction.CommitAsync();
    }

    // An existing row keeps its place in the order: only a new ID goes last.
    private async Task Upsert<T>(string table, Guid id, T value)
    {
        await Upsert(table, id.ToString(), value);
    }

    internal async Task Upsert<T>(string table, string id, T value)
    {
        await using SqliteConnection connection = await Open();
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"INSERT INTO {table} (ID, Json) VALUES ($id, $json) ON CONFLICT(ID) DO UPDATE SET Json = excluded.Json";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$json", JsonSerializer.Serialize(value, JsonSerializerOptions.Web));

        await command.ExecuteNonQueryAsync();
    }

    internal async Task Delete(string table, string id)
    {
        await using SqliteConnection connection = await Open();
        await Execute(connection, null, $"DELETE FROM {table} WHERE ID = $id", ("$id", id));
    }

    // With a dependent table, its rows whose ID is no longer in the replaced table go too.
    internal async Task ReplaceTable<T>(string table, List<T> valueList, Func<T, string> idOf, string? dependentTable = null)
    {
        await using SqliteConnection connection = await Open();
        await using SqliteTransaction transaction = (SqliteTransaction)await connection.BeginTransactionAsync();

        await Execute(connection, transaction, $"DELETE FROM {table}");
        foreach (T value in valueList) await Insert(connection, transaction, table, idOf(value), value);

        if (dependentTable is not null) await Execute(connection, transaction, $"DELETE FROM {dependentTable} WHERE ID NOT IN (SELECT ID FROM {table})");

        await transaction.CommitAsync();
    }

    internal async Task<string?> GetSetting(string key)
    {
        await using SqliteConnection connection = await Open();
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT Value FROM Setting WHERE Key = $key";
        command.Parameters.AddWithValue("$key", key);

        return await command.ExecuteScalarAsync() as string;
    }

    internal async Task SetSetting(string key, string? value)
    {
        await using SqliteConnection connection = await Open();
        if (value is null)
        {
            await Execute(connection, null, "DELETE FROM Setting WHERE Key = $key", ("$key", key));
            return;
        }

        await Execute(connection, null, "INSERT INTO Setting (Key, Value) VALUES ($key, $value) ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value", ("$key", key), ("$value", value));
    }

    private static async Task Insert<T>(SqliteConnection connection, SqliteTransaction transaction, string table, string id, T value)
    {
        await Execute(connection, transaction, $"INSERT INTO {table} (ID, Json) VALUES ($id, $json)", ("$id", id), ("$json", JsonSerializer.Serialize(value, JsonSerializerOptions.Web)));
    }

    private static async Task Execute(SqliteConnection connection, SqliteTransaction? transaction, string sql, params (string Name, string Value)[] parameterList)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach ((string name, string value) in parameterList) command.Parameters.AddWithValue(name, value);

        await command.ExecuteNonQueryAsync();
    }

    private static T Deserialize<T>(string json)
    {
        return JsonSerializer.Deserialize<T>(json, JsonSerializerOptions.Web) ?? throw new InvalidOperationException($"A stored {typeof(T).Name} is empty.");
    }

    private async Task<SqliteConnection> Open()
    {
        await EnsureReady();

        SqliteConnection connection = new(_connectionString);
        await connection.OpenAsync();
        return connection;
    }

    // Creates the folder, the file and the tables on first use. A file that is not a database, or a damaged one, is deleted and made again: the library on the device is only a copy, and the next sync fills it.
    private async Task EnsureReady()
    {
        if (_ready) return;

        await _readyLock.WaitAsync();
        try
        {
            if (_ready) return;

            string? folder = Path.GetDirectoryName(Path.GetFullPath(_databasePath));
            if (folder is not null) Directory.CreateDirectory(folder);

            try
            {
                await CreateSchema();
            }
            catch (SqliteException exception) when (exception.SqliteErrorCode is SqliteCorrupt or SqliteNotADatabase)
            {
                DeleteDatabaseFiles();
                await CreateSchema();
            }

            _ready = true;
        }
        finally
        {
            _readyLock.Release();
        }
    }

    private async Task CreateSchema()
    {
        await using SqliteConnection connection = new(_connectionString);
        await connection.OpenAsync();

        // Write-ahead logging lets a read go on while a database write happens.
        await Execute(connection, null, "PRAGMA journal_mode = WAL");

        foreach (string table in (string[])[MediaFileTable, PlaylistTable, PlaylistDetailTable, FileStateTable, UserSettingTable, ArtistTable, AlbumTable, GenreTable])
        {
            await Execute(connection, null, $"CREATE TABLE IF NOT EXISTS {table} (RowID INTEGER PRIMARY KEY AUTOINCREMENT, ID TEXT NOT NULL UNIQUE, Json TEXT NOT NULL)");
        }

        await Execute(connection, null, "CREATE TABLE IF NOT EXISTS Setting (Key TEXT PRIMARY KEY, Value TEXT NOT NULL)");
    }

    private void DeleteDatabaseFiles()
    {
        SqliteConnection.ClearAllPools();

        foreach (string path in (string[])[_databasePath, $"{_databasePath}-wal", $"{_databasePath}-shm"])
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
