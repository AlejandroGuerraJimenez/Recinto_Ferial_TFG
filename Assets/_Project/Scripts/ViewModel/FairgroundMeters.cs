using Fairground.Core.Attractions;
using Fairground.Model;

namespace Fairground.ViewModel
{
    /// <summary>
    /// The two bars on the map frame. Each one moves by its own ratio.
    /// </summary>
    public readonly struct FairgroundMeters
    {
        public FairgroundMeters(int explored, int destinations, int points, int pointsMax)
        {
            Explored = explored;
            Destinations = destinations;
            Points = points;
            PointsMax = pointsMax;
        }

        public int Explored { get; }
        public int Destinations { get; }
        public int Points { get; }
        public int PointsMax { get; }

        public float ExplorationFill
        {
            get
            {
                if (Destinations <= 0)
                    return 0f;
                float fill = Explored / (float)Destinations;
                return fill > 1f ? 1f : fill;
            }
        }

        public float CompetitionFill
        {
            get
            {
                if (PointsMax <= 0)
                    return 0f;
                float fill = Points / (float)PointsMax;
                return fill > 1f ? 1f : fill;
            }
        }

        public static FairgroundMeters From(FairgroundProgress progress)
        {
            if (progress == null)
                return new FairgroundMeters(0, AttractionCatalog.Playable.Length, 0, FairScore.MaxPoints);

            return new FairgroundMeters(
                progress.ExploredCount,
                progress.DestinationCount,
                progress.FairPoints,
                FairScore.MaxPoints);
        }
    }
}
