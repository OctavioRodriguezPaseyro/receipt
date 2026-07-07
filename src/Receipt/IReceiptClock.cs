namespace Receipt;

public interface IReceiptClock
{
    public DateTimeOffset UtcNow { get; }
}
