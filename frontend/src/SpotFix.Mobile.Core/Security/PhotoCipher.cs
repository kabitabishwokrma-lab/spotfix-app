using System.Security.Cryptography;

namespace SpotFix.Mobile.Core.Security;

/// <summary>AES-256-GCM. Output layout: nonce, tag, encrypted bytes.</summary>
public static class PhotoCipher
{
    private const int NonceBytes = 12;
    private const int TagBytes = 16;

    /// <param name="context">Bound to the result; decryption fails if it differs.</param>
    public static byte[] Encrypt(byte[] key, byte[] plain, byte[] context)
    {
        var output = new byte[NonceBytes + TagBytes + plain.Length];
        var nonce = output.AsSpan(0, NonceBytes);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(key, TagBytes);
        aes.Encrypt(nonce, plain, output.AsSpan(NonceBytes + TagBytes), output.AsSpan(NonceBytes, TagBytes), context);
        return output;
    }

    public static byte[] Decrypt(byte[] key, byte[] sealedBytes, byte[] context)
    {
        if (sealedBytes.Length < NonceBytes + TagBytes) throw new CryptographicException("Photo file is incomplete.");
        var plain = new byte[sealedBytes.Length - NonceBytes - TagBytes];
        using var aes = new AesGcm(key, TagBytes);
        aes.Decrypt(
            sealedBytes.AsSpan(0, NonceBytes),
            sealedBytes.AsSpan(NonceBytes + TagBytes),
            sealedBytes.AsSpan(NonceBytes, TagBytes),
            plain,
            context);
        return plain;
    }
}
