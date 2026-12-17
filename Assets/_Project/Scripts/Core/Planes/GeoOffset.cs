using System;

namespace Fairground.Core.Planes
{
    /// <summary>
    /// Local east, north and up from a Cesium origin. X is east, Y is up, Z is north.
    /// </summary>
    public static class GeoOffset
    {
        public const double MetersPerDegreeLatitude = 111320.0;

        public static void LocalEnu(
            double originLongitude,
            double originLatitude,
            double originHeight,
            double longitude,
            double latitude,
            double height,
            out double east,
            out double north,
            out double up)
        {
            double latRad = originLatitude * Math.PI / 180.0;
            double metersPerLongitude = MetersPerDegreeLatitude * Math.Cos(latRad);
            east = (longitude - originLongitude) * metersPerLongitude;
            north = (latitude - originLatitude) * MetersPerDegreeLatitude;
            up = height - originHeight;
        }
    }
}
