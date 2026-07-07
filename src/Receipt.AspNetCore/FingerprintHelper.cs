namespace Receipt.AspNetCore;

public static class FingerprintHelper
{
    public static RequestFingerprint Compute<TRequest>(
        TRequest request,
        Func<object?, object?>? projection,
        IFingerprintHasher hasher
    )
    {
        var projected = projection?.Invoke(request) ?? request;
        var canonicalBytes = CanonicalJson.SerializeCanonical(projected);
        return hasher.Hash(canonicalBytes);
    }
}
