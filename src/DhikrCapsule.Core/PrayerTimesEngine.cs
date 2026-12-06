namespace DhikrCapsule.Core;

public sealed record PrayerTime(string Name, DateTime LocalTime);

/// <summary>
/// Offline solar-time approximation using the Umm al-Qura-style convention
/// documented in the app: Fajr 18.5 degrees, Isha 90 minutes after Maghrib,
/// Shafi'i Asr shadow factor (1), and Dhuhr two minutes after solar noon.
/// Solar event instants are calculated in UTC and converted individually into the caller's time zone.
/// </summary>
public static class PrayerTimesEngine
{
    public const string MethodName = "Umm al-Qura (18.5° Fajr / 90m Isha) · Shafi'i Asr";
    private const double FajrDepressionDegrees = 18.5;
    private const double SunriseSunsetAltitudeDegrees = -0.833;
    private const double IshaMinutesAfterMaghrib = 90.0;
    private const double DhuhrSafetyMinutes = 2.0;

    public static IReadOnlyList<PrayerTime> Calculate(DateTime date, double latitude, double longitude, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        if (latitude is < -90 or > 90) throw new ArgumentOutOfRangeException(nameof(latitude));
        if (longitude is < -180 or > 180) throw new ArgumentOutOfRangeException(nameof(longitude));

        var localDate = date.Date;
        var dayOfYear = localDate.DayOfYear;
        var gamma = 2.0 * Math.PI / 365.0 * (dayOfYear - 1.0);
        var eqTime = EquationOfTimeMinutes(gamma);
        var declination = SolarDeclinationRadians(gamma);
        var latRad = ToRadians(latitude);
        var solarNoonUtcMinutes = 720.0 - 4.0 * longitude - eqTime;

        var sunriseHourAngle = HourAngleRadians(SunriseSunsetAltitudeDegrees, latRad, declination);
        var fajrHourAngle = HourAngleRadians(-FajrDepressionDegrees, latRad, declination);
        var asrAltitude = Math.Atan(1.0 / (1.0 + Math.Tan(Math.Abs(latRad - declination))));
        var asrHourAngle = HourAngleRadians(ToDegrees(asrAltitude), latRad, declination);

        // At extreme latitudes an angle may never be reached. Use a stable
        // conventional fallback rather than emitting NaN or an invalid clock time.
        var sunriseOffset = sunriseHourAngle is null ? 360.0 : ToDegrees(sunriseHourAngle.Value) * 4.0;
        var fajrOffset = fajrHourAngle is null ? Math.Min(sunriseOffset, 90.0) + 60.0 : ToDegrees(fajrHourAngle.Value) * 4.0;
        var asrOffset = asrHourAngle is null ? 180.0 : ToDegrees(asrHourAngle.Value) * 4.0;

        var fajrUtc = AtUtcMinutes(localDate, solarNoonUtcMinutes - fajrOffset);
        var dhuhrUtc = AtUtcMinutes(localDate, solarNoonUtcMinutes + DhuhrSafetyMinutes);
        var asrUtc = AtUtcMinutes(localDate, solarNoonUtcMinutes + asrOffset);
        var maghribUtc = AtUtcMinutes(localDate, solarNoonUtcMinutes + sunriseOffset);
        var ishaUtc = maghribUtc.AddMinutes(IshaMinutesAfterMaghrib);

        return new[]
        {
            new PrayerTime("Fajr", ToLocalTime(fajrUtc, timeZone)),
            new PrayerTime("Dhuhr", ToLocalTime(dhuhrUtc, timeZone)),
            new PrayerTime("Asr", ToLocalTime(asrUtc, timeZone)),
            new PrayerTime("Maghrib", ToLocalTime(maghribUtc, timeZone)),
            new PrayerTime("Isha", ToLocalTime(ishaUtc, timeZone)),
        };
    }

    /// <summary>
    /// Sunrise for the same date and location. Displayed as a sixth tile because it
    /// marks the end of the Fajr window; it is not part of the five check-in prayers.
    /// </summary>
    public static DateTime CalculateSunrise(DateTime date, double latitude, double longitude, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        if (latitude is < -90 or > 90) throw new ArgumentOutOfRangeException(nameof(latitude));
        if (longitude is < -180 or > 180) throw new ArgumentOutOfRangeException(nameof(longitude));

        var localDate = date.Date;
        var gamma = 2.0 * Math.PI / 365.0 * (localDate.DayOfYear - 1.0);
        var eqTime = EquationOfTimeMinutes(gamma);
        var declination = SolarDeclinationRadians(gamma);
        var latRad = ToRadians(latitude);
        var solarNoonUtcMinutes = 720.0 - 4.0 * longitude - eqTime;
        var sunriseHourAngle = HourAngleRadians(SunriseSunsetAltitudeDegrees, latRad, declination);
        var sunriseOffset = sunriseHourAngle is null ? 360.0 : ToDegrees(sunriseHourAngle.Value) * 4.0;
        return ToLocalTime(AtUtcMinutes(localDate, solarNoonUtcMinutes - sunriseOffset), timeZone);
    }

    private static DateTime AtUtcMinutes(DateTime date, double minutes) =>
        DateTime.SpecifyKind(date.Date.AddMinutes(minutes), DateTimeKind.Utc);

    private static DateTime ToLocalTime(DateTime utcTime, TimeZoneInfo timeZone) =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcTime, DateTimeKind.Utc), timeZone), DateTimeKind.Unspecified);

    private static double EquationOfTimeMinutes(double gamma) => 229.18 * (
        0.000075 + 0.001868 * Math.Cos(gamma) - 0.032077 * Math.Sin(gamma)
        - 0.014615 * Math.Cos(2 * gamma) - 0.040849 * Math.Sin(2 * gamma));

    private static double SolarDeclinationRadians(double gamma) =>
        0.006918 - 0.399912 * Math.Cos(gamma) + 0.070257 * Math.Sin(gamma)
        - 0.006758 * Math.Cos(2 * gamma) + 0.000907 * Math.Sin(2 * gamma)
        - 0.002697 * Math.Cos(3 * gamma) + 0.00148 * Math.Sin(3 * gamma);

    private static double? HourAngleRadians(double altitudeDegrees, double latitudeRadians, double declinationRadians)
    {
        var altitudeRadians = ToRadians(altitudeDegrees);
        var denominator = Math.Cos(latitudeRadians) * Math.Cos(declinationRadians);
        if (Math.Abs(denominator) < 1e-12) return null;
        var cosine = (Math.Sin(altitudeRadians) - Math.Sin(latitudeRadians) * Math.Sin(declinationRadians)) / denominator;
        if (cosine is < -1.0 or > 1.0) return null;
        return Math.Acos(Math.Clamp(cosine, -1.0, 1.0));
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
    private static double ToDegrees(double radians) => radians * 180.0 / Math.PI;
}
