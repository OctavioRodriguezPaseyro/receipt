using System.Security.Cryptography;

namespace Receipt.EntityFrameworkCore;

public sealed class Sha256FingerprintHasher : IFingerprintHasher
{
    public RequestFingerprint Hash(byte[] canonicalBytes)
    {
        var hash = SHA256.HashData(canonicalBytes);
        return new RequestFingerprint(Convert.ToHexString(hash).ToLowerInvariant());
    }
}
