namespace LibraryApp.Service;

public static class ReadingPaceCalculator
{
    public static double Calculate(int pageCount, DateTime borrowedAt, DateTime returnedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageCount);
        var days = (returnedAt - borrowedAt).TotalDays;
        if (days <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(returnedAt), "Return time must be after borrow time.");
        }
        return pageCount / days;
    }
}
