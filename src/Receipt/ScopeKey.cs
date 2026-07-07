namespace Receipt;

public sealed record ScopeKey(string Value)
{
    public static readonly ScopeKey Global = new("");

    public override string ToString() => Value;
}
