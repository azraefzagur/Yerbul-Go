namespace Yerbul.Domain;

public static class TurkeyClock
{
    public static TimeZoneInfo TimeZone { get; } = FindTimeZone();

    public static DateTime Today() => DateAt(DateTimeOffset.UtcNow);

    public static DateTime DateAt(DateTimeOffset instant) =>
        TimeZoneInfo.ConvertTime(instant, TimeZone).Date;

    private static TimeZoneInfo FindTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time"); }
    }
}
