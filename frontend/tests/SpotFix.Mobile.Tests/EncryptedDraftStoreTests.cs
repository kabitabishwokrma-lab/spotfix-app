using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;
using SpotFix.Mobile.Core.Offline;
using SpotFix.Mobile.Core.Security;
using Xunit;

namespace SpotFix.Mobile.Tests;

public sealed class EncryptedDraftStoreTests : IDisposable
{
    private const string Secret = "Broken streetlight on Mill Road";
    private static readonly byte[] Photo = Encoding.UTF8.GetBytes("recognisable photo bytes");
    private readonly string _root = Directory.CreateTempSubdirectory("spotfix-tests").FullName;
    private readonly MemorySecureStore _secrets = new();

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public async Task Draft_and_photo_survive_reopening()
    {
        var draft = NewDraft();
        await (await OpenAsync("alice")).SaveAsync(draft, Photo);

        var reopened = await OpenAsync("alice");

        Assert.Equal(draft, Assert.Single(await reopened.ListAsync()));
        Assert.Equal(Photo, await reopened.GetPhotoAsync(draft.Id));
    }

    [Fact]
    public async Task Files_contain_no_readable_content()
    {
        await (await OpenAsync("alice")).SaveAsync(NewDraft(), Photo);

        foreach (var file in Directory.GetFiles(_root, "*", SearchOption.AllDirectories))
        {
            var bytes = await File.ReadAllBytesAsync(file, TestContext.Current.CancellationToken);
            Assert.True(bytes.AsSpan().IndexOf("SQLite format 3"u8) < 0);
            Assert.True(bytes.AsSpan().IndexOf(Encoding.UTF8.GetBytes(Secret)) < 0);
            Assert.True(bytes.AsSpan().IndexOf(Photo) < 0);
        }
    }

    [Fact]
    public async Task Another_account_sees_nothing()
    {
        var draft = NewDraft();
        await (await OpenAsync("alice")).SaveAsync(draft, Photo);

        var bob = await OpenAsync("bob");

        Assert.Empty(await bob.ListAsync());
        Assert.Null(await bob.GetPhotoAsync(draft.Id));
    }

    [Fact]
    public async Task Another_accounts_key_cannot_open_copied_files()
    {
        var draft = NewDraft();
        await (await OpenAsync("alice")).SaveAsync(draft, Photo);
        var bob = await OpenAsync("bob");
        foreach (var file in Directory.GetFiles(FolderOf("alice")))
            File.Copy(file, Path.Combine(FolderOf("bob"), Path.GetFileName(file)), overwrite: true);

        await Assert.ThrowsAsync<SqliteException>(() => bob.ListAsync());
        await Assert.ThrowsAnyAsync<CryptographicException>(() => bob.GetPhotoAsync(draft.Id));
    }

    [Fact]
    public async Task Lost_keys_fail_instead_of_exposing_or_replacing_data()
    {
        await (await OpenAsync("alice")).SaveAsync(NewDraft(), Photo);

        await Assert.ThrowsAsync<SqliteException>(
            () => EncryptedDraftStore.OpenAsync(_root, "alice", new AccountKeys(new MemorySecureStore())));

        Assert.Single(await (await OpenAsync("alice")).ListAsync());
    }

    [Fact]
    public async Task Changed_photo_is_rejected()
    {
        var store = await OpenAsync("alice");
        var draft = NewDraft();
        await store.SaveAsync(draft, Photo);
        var file = Directory.GetFiles(_root, "*.photo", SearchOption.AllDirectories).Single();
        var bytes = await File.ReadAllBytesAsync(file, TestContext.Current.CancellationToken);
        bytes[^1] ^= 1;
        await File.WriteAllBytesAsync(file, bytes, TestContext.Current.CancellationToken);

        await Assert.ThrowsAnyAsync<CryptographicException>(() => store.GetPhotoAsync(draft.Id));
    }

    [Fact]
    public async Task Delete_removes_the_draft_and_photo()
    {
        var store = await OpenAsync("alice");
        var draft = NewDraft();
        await store.SaveAsync(draft, Photo);

        await store.DeleteAsync(draft.Id);

        Assert.Empty(await store.ListAsync());
        Assert.Empty(Directory.GetFiles(_root, "*.photo", SearchOption.AllDirectories));
    }

    private Task<EncryptedDraftStore> OpenAsync(string account) =>
        EncryptedDraftStore.OpenAsync(_root, account, new AccountKeys(_secrets));

    private string FolderOf(string account) => Path.Combine(_root, AccountKeys.FolderName(account));

    private static Draft NewDraft() =>
        new(Guid.NewGuid(), Secret, "It has been dark for a week.", 51.5, -0.12, true, DateTimeOffset.UtcNow);
}
