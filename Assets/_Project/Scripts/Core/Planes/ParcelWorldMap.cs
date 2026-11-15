namespace Fairground.Core.Planes
{
    /// <summary>
    /// Equirectangular map on a flat plane. Width is longitude, depth is latitude, origin is the map centre.
    /// </summary>
    public static class ParcelWorldMap
    {
        /// <summary>
        /// Covers the whole contour. Longitude runs along the longer side.
        /// </summary>
        public static bool TryFit(
            double spanX,
            double spanZ,
            out double longitudeSpan,
            out double latitudeSpan,
            out bool alongX)
        {
            longitudeSpan = 0d;
            latitudeSpan = 0d;
            alongX = true;
            if (spanX <= 0.05d || spanZ <= 0.05d)
                return false;

            alongX = spanX >= spanZ;
            longitudeSpan = alongX ? spanX : spanZ;
            latitudeSpan = alongX ? spanZ : spanX;
            return true;
        }

        /// <summary>
        /// Map position in plane space. When <paramref name="alongX"/> is false, east runs along +Z and north along -X.
        /// </summary>
        public static void Place(
            double longitude,
            double latitude,
            double longitudeSpan,
            double latitudeSpan,
            bool alongX,
            out double x,
            out double z)
        {
            Project(longitude, latitude, longitudeSpan, latitudeSpan, out double east, out double north);
            if (alongX)
            {
                x = east;
                z = north;
                return;
            }

            x = -north;
            z = east;
        }

        public static void Project(
            double longitude,
            double latitude,
            double width,
            double depth,
            out double x,
            out double z)
        {
            x = (longitude + 180d) / 360d * width - width * 0.5d;
            z = (latitude + 90d) / 180d * depth - depth * 0.5d;
        }
    }
}
