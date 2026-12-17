using System.Globalization;

namespace MotoGrid.Web.Infrastructure;

public static class DateTimeExtensions
{
    private static readonly CultureInfo Bulgarian = new("bg-BG");
    private static readonly TimeZoneInfo BulgarianTime = TimeZoneInfo.FindSystemTimeZoneById("Europe/Sofia");

    /// <summary>Converts a UTC date from the database to Bulgarian time, e.g. "16 декември 2026, 09:15".</summary>
    public static string ToDisplayDate(this DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), BulgarianTime)
            .ToString("d MMMM yyyy, HH:mm", Bulgarian);

    /// <summary>Short relative time: "преди 5 мин.", "преди 3 ч." or the date.</summary>
    public static string ToRelativeTime(this DateTime utc)
    {
        var elapsed = DateTime.UtcNow - utc;
        return elapsed.TotalMinutes switch
        {
            < 1 => "току-що",
            < 60 => $"преди {(int)elapsed.TotalMinutes} мин.",
            < 60 * 24 => $"преди {(int)elapsed.TotalHours} ч.",
            < 60 * 24 * 2 => "вчера",
            < 60 * 24 * 7 => $"преди {(int)elapsed.TotalDays} дни",
            _ => utc.ToDisplayDate(),
        };
    }
}
