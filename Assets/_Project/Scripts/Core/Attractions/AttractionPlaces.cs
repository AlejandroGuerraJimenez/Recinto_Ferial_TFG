using System;

namespace Fairground.Core.Attractions
{
    /// <summary>
    /// City shown on the map card. One city per attraction. Rides keep no score.
    /// </summary>
    public static class AttractionPlaces
    {
        public static bool IsRide(AttractionId attractionId)
        {
            return attractionId == AttractionId.FerrisWheel;
        }

        public static bool KeepsScore(AttractionId attractionId)
        {
            switch (attractionId)
            {
                case AttractionId.BalloonThrow:
                case AttractionId.DuckFishing:
                case AttractionId.PunchingBall:
                case AttractionId.BasketballHoop:
                    return true;
                default:
                    return false;
            }
        }

        public static string City(AttractionId attractionId)
        {
            switch (attractionId)
            {
                case AttractionId.BalloonThrow:
                    return "Río de Janeiro";
                case AttractionId.DuckFishing:
                    return "Sídney";
                case AttractionId.PunchingBall:
                    return "Nueva York";
                case AttractionId.BasketballHoop:
                    return "Chicago";
                case AttractionId.FerrisWheel:
                    return "Londres";
                default:
                    throw new ArgumentOutOfRangeException(nameof(attractionId), attractionId, "Unknown attraction.");
            }
        }
    }
}
