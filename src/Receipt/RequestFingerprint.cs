namespace Receipt;

public sealed record RequestFingerprint(string Hash)
{
    public override string ToString() => Hash;
}
