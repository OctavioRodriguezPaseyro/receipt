namespace Receipt;

public sealed record IdempotencyKey(string Value)
{
    public override string ToString() => Value;
}
