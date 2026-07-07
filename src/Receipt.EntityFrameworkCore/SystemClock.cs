namespace Receipt.EntityFrameworkCore;

public sealed class SystemClock : IReceiptClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
