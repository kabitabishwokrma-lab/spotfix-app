using System.Security.Cryptography;
using System.Text;
using SpotFix.Mobile.Core.Abstractions;

namespace SpotFix.Mobile.Core.Security;

/// <summary>Creates and reads separate random keys for each account and purpose.</summary>
public sealed class AccountKeys(ISecureStore store)
{
    private const int KeyBytes = 32;

    /// <summary>A stable name for an account that does not reveal its identifier.</summary>
    public static string FolderName(string accountId) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(accountId)));

    public async Task<byte[]> GetOrCreateAsync(string accountId, string purpose)
    {
        var name = $"spotfix.{purpose}.{FolderName(accountId)}";
        if (await store.GetAsync(name) is { } saved) return Convert.FromHexString(saved);

        var key = RandomNumberGenerator.GetBytes(KeyBytes);
        await store.SetAsync(name, Convert.ToHexString(key));
        return key;
    }
}
