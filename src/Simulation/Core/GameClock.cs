using System.Text.Json.Serialization;

namespace HollowArmistice.Simulation.Core;

public enum Season { Winter, Spring, Summer, Autumn }

/// <summary>Fixed one hour steps from the start date. Handles leap years through the proleptic Gregorian calendar.</summary>
public sealed class GameClock
{
    public DateTime Start = new(1937, 7, 1);
    public long Hour;

    public GameClock() { }
    public GameClock(DateTime start) => Start = start;

    [JsonIgnore] public DateTime Now => Start.AddHours(Hour);
    [JsonIgnore] public int HourOfDay => (int)((Hour + Start.Hour) % 24);
    [JsonIgnore] public long Day => (Hour + Start.Hour) / 24;
    public DateTime At(long hour) => Start.AddHours(hour);
    public long HourOf(DateTime t) => (long)(t - Start).TotalHours;

    public static Season SeasonAt(DateTime d, bool southern)
    {
        int s = d.Month switch { 12 or 1 or 2 => 0, 3 or 4 or 5 => 1, 6 or 7 or 8 => 2, _ => 3 };
        return (Season)(southern ? (s + 2) % 4 : s);
    }

    /// <summary>
    /// Day length in minutes for a latitude (degrees) and day of year. Piecewise approximation using integers only:
    /// declination is a triangle/parabola wave with amplitude 23.44 degrees; length grows with latitude.
    /// </summary>
    public static int DaylightMinutes(int latDeg, int dayOfYear)
    {
        int d = ((dayOfYear + 10) % 365 + 365) % 365;               // 0 = winter solstice (north)
        // parabola approximation of -cos(2*pi*d/365), scaled by 1000
        int half = d < 183 ? d : 365 - d;                             // 0..182
        long t = half * 2000L / 182 - 1000;                          // -1000..1000 linear
        long c = t >= 0 ? 2 * t - t * t / 1000 : 2 * t + t * t / 1000;   // smooth curve through -1000,0,1000
        c = (c + t) / 2;
        int a = Math.Min(Math.Abs(latDeg), 89);
        // extra minutes at solstice per latitude, table each 10 degrees
        int[] tab = [0, 35, 73, 117, 171, 245, 385, 720, 720, 720];
        int i = a / 10, f = a % 10;
        int amp = i >= 9 ? 720 : tab[i] + (tab[i + 1] - tab[i]) * f / 10;
        long v = 720 + (latDeg >= 0 ? 1 : -1) * amp * c / 1000;
        return (int)Math.Clamp(v, 0, 1440);
    }

    /// <summary>True when the sun is up. Longitude shifts local solar time from UTC.</summary>
    public static bool IsDay(DateTime utc, int latDeg, int lonDeg)
    {
        int len = DaylightMinutes(latDeg, utc.DayOfYear);
        int local = ((utc.Hour * 60 + utc.Minute + lonDeg * 4) % 1440 + 1440) % 1440;
        return Math.Abs(local - 720) * 2 < len;
    }
}
