namespace Receipt;

public interface IFingerprintHasher
{
    public RequestFingerprint Hash(byte[] canonicalBytes);
}
