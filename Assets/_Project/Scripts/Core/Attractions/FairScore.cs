using System;

namespace Fairground.Core.Attractions
{
    /// <summary>
    /// Fair points from the best local mark. Each scored game gives 40 on easy and 60 on hard.
    /// The ratio is the record divided by that mode's reference, clamped to 0..1, then rounded.
    /// Rides add none. A locked or unplayed mode adds none.
    /// Both modes currently share the base rules. The reference is read from those rules,
    /// so a later change to one mode changes only its share.
    /// </summary>
    public static class FairScore
    {
        public const int EasyWeight = 40;
        public const int HardWeight = 60;
        public const int MaxPoints = 400;

        public static int Weight(AttractionDifficulty difficulty)
        {
            if (difficulty == AttractionDifficulty.Easy)
                return EasyWeight;
            if (difficulty == AttractionDifficulty.Hard)
                return HardWeight;
            return 0;
        }

        /// <summary>
        /// Local units that fill this mode. Darts: balloons times points per balloon.
        /// Ducks: ducks in the pond. Punch: the configured maximum. Basketball: a reachable
        /// round, because throws are not capped. The local record may pass that target.
        /// </summary>
        public static int Reference(AttractionId attractionId, AttractionDifficulty difficulty)
        {
            if (Weight(difficulty) == 0 || !AttractionPlaces.KeepsScore(attractionId))
                return 0;

            switch (attractionId)
            {
                case AttractionId.BalloonThrow:
                    return BalloonThrowBalance.BalloonCount * BalloonThrowBalance.PointsPerBalloon;
                case AttractionId.DuckFishing:
                    return DuckFishingBalance.DuckCount;
                case AttractionId.PunchingBall:
                    return PunchingBallBalance.MaxScore;
                case AttractionId.BasketballHoop:
                    return BasketballHoopBalance.FairTargetScore;
                default:
                    return 0;
            }
        }

        public static int Contribution(int record, int reference, int weight)
        {
            if (reference <= 0 || weight <= 0 || record <= 0)
                return 0;

            double ratio = record / (double)reference;
            if (ratio > 1d)
                ratio = 1d;

            return (int)Math.Round(ratio * weight, MidpointRounding.AwayFromZero);
        }
    }
}
