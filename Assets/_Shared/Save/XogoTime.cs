using System;
using System.Globalization;

/// <summary>UTC timestamps for PlayerSave, Session, and GameplayEvent.</summary>
public static class XogoTime
{
    public const string IsoFormat = "o";

    public static string ToIso(DateTime utc)
    {
        return utc.ToUniversalTime().ToString(IsoFormat, CultureInfo.InvariantCulture);
    }

    public static bool TryParseIso(string value, out DateTime utc)
    {
        utc = DateTime.MinValue;
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        if (DateTime.TryParse(value, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out DateTime parsed))
        {
            utc = parsed.Kind == DateTimeKind.Utc ? parsed : parsed.ToUniversalTime();
            return true;
        }

        return false;
    }
}

/// <summary>
/// Issues strictly increasing UTC timestamps so events recorded in the same
/// frame still sort as (timestamp, eventId) in insertion order.
/// </summary>
public sealed class MonotonicUtcClock
{
    private DateTime _last = DateTime.MinValue;

    public DateTime UtcNow()
    {
        DateTime now = DateTime.UtcNow;
        if (now.Kind != DateTimeKind.Utc)
        {
            now = now.ToUniversalTime();
        }

        if (now <= _last)
        {
            now = _last.AddTicks(1);
        }

        _last = now;
        return now;
    }
}
