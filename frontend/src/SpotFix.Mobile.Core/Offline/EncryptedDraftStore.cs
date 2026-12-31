using System.Globalization;
using Microsoft.Data.Sqlite;
using SpotFix.Mobile.Core.Security;

namespace SpotFix.Mobile.Core.Offline;

/// <summary>Keeps one account's drafts in an encrypted database with encrypted photo files.</summary>
public sealed class EncryptedDraftStore : IDraftStore
{
    private readonly string _folder;
    private readonly string _connection;
    private readonly byte[] _photoKey;

    static EncryptedDraftStore() => SQLitePCL.Batteries_V2.Init();

    private EncryptedDraftStore(string folder, byte[] databaseKey, byte[] photoKey)
    {
        _folder = folder;
        _photoKey = photoKey;
        _connection = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(folder, "drafts.db"),
            Password = Convert.ToHexString(databaseKey),
            Pooling = false,
        }.ToString();
    }

    public static async Task<EncryptedDraftStore> OpenAsync(string root, string accountId, AccountKeys keys)
    {
        var folder = Path.Combine(root, AccountKeys.FolderName(accountId));
        Directory.CreateDirectory(folder);
        var store = new EncryptedDraftStore(
            folder,
            await keys.GetOrCreateAsync(accountId, "database"),
            await keys.GetOrCreateAsync(accountId, "photos"));
        await store.CreateSchemaAsync();
        return store;
    }

    public async Task SaveAsync(Draft draft, byte[]? photo)
    {
        var path = PhotoPath(draft.Id);
        if (photo is not null)
        {
            // Write beside the target, then rename, so a crash never leaves half a photo.
            var temporary = path + ".tmp";
            await File.WriteAllBytesAsync(temporary, PhotoCipher.Encrypt(_photoKey, photo, draft.Id.ToByteArray()));
            File.Move(temporary, path, overwrite: true);
        }

        await using var db = await ConnectAsync();
        await using var command = db.CreateCommand();
        command.CommandText = """
            INSERT INTO drafts (id, title, description, latitude, longitude, has_photo, saved_at)
            VALUES ($id, $title, $description, $latitude, $longitude, $photo, $saved)
            ON CONFLICT (id) DO UPDATE SET
              title = excluded.title, description = excluded.description,
              latitude = excluded.latitude, longitude = excluded.longitude,
              has_photo = excluded.has_photo, saved_at = excluded.saved_at
            """;
        command.Parameters.AddWithValue("$id", draft.Id.ToString());
        command.Parameters.AddWithValue("$title", draft.Title);
        command.Parameters.AddWithValue("$description", draft.Description);
        command.Parameters.AddWithValue("$latitude", (object?)draft.Latitude ?? DBNull.Value);
        command.Parameters.AddWithValue("$longitude", (object?)draft.Longitude ?? DBNull.Value);
        command.Parameters.AddWithValue("$photo", photo is not null);
        command.Parameters.AddWithValue("$saved", draft.SavedAt.UtcDateTime.ToString("O", CultureInfo.InvariantCulture));
        await command.ExecuteNonQueryAsync();
        if (photo is null) File.Delete(path);
    }

    public async Task<IReadOnlyList<Draft>> ListAsync()
    {
        await using var db = await ConnectAsync();
        await using var command = db.CreateCommand();
        command.CommandText =
            "SELECT id, title, description, latitude, longitude, has_photo, saved_at FROM drafts ORDER BY saved_at DESC";
        await using var reader = await command.ExecuteReaderAsync();
        var drafts = new List<Draft>();
        while (await reader.ReadAsync())
        {
            drafts.Add(new Draft(
                Guid.Parse(reader.GetString(0)),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetDouble(3),
                reader.IsDBNull(4) ? null : reader.GetDouble(4),
                reader.GetBoolean(5),
                DateTimeOffset.Parse(reader.GetString(6), CultureInfo.InvariantCulture)));
        }
        return drafts;
    }

    public async Task<byte[]?> GetPhotoAsync(Guid draftId)
    {
        var path = PhotoPath(draftId);
        if (!File.Exists(path)) return null;
        return PhotoCipher.Decrypt(_photoKey, await File.ReadAllBytesAsync(path), draftId.ToByteArray());
    }

    public async Task DeleteAsync(Guid draftId)
    {
        await using var db = await ConnectAsync();
        await using var command = db.CreateCommand();
        command.CommandText = "DELETE FROM drafts WHERE id = $id";
        command.Parameters.AddWithValue("$id", draftId.ToString());
        await command.ExecuteNonQueryAsync();
        File.Delete(PhotoPath(draftId));
    }

    private string PhotoPath(Guid draftId) => Path.Combine(_folder, $"{draftId:N}.photo");

    private async Task<SqliteConnection> ConnectAsync()
    {
        var db = new SqliteConnection(_connection);
        try
        {
            await db.OpenAsync();
            return db;
        }
        catch
        {
            await db.DisposeAsync();
            throw;
        }
    }

    private async Task CreateSchemaAsync()
    {
        await using var db = await ConnectAsync();
        await using var command = db.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS drafts (
              id TEXT PRIMARY KEY,
              title TEXT NOT NULL,
              description TEXT NOT NULL,
              latitude REAL,
              longitude REAL,
              has_photo INTEGER NOT NULL,
              saved_at TEXT NOT NULL
            )
            """;
        await command.ExecuteNonQueryAsync();
    }
}
