namespace DhikrCapsule.Core;

public static class Qibla
{
    private const double KaabaLatitude = 21.422487;
    private const double KaabaLongitude = 39.826206;

    /// <summary>Initial great-circle bearing from (latitude, longitude) to the Kaaba, degrees clockwise from true north, 0..360.</summary>
    public static double BearingFrom(double latitude, double longitude)
    {
        var lat = DegreesToRadians(latitude);
        var deltaLongitude = DegreesToRadians(KaabaLongitude - longitude);
        var kaabaLat = DegreesToRadians(KaabaLatitude);
        var y = Math.Sin(deltaLongitude);
        var x = Math.Cos(lat) * Math.Tan(kaabaLat) - Math.Sin(lat) * Math.Cos(deltaLongitude);
        var bearing = RadiansToDegrees(Math.Atan2(y, x));
        return (bearing + 360.0) % 360.0;
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;
    private static double RadiansToDegrees(double radians) => radians * 180.0 / Math.PI;
}
