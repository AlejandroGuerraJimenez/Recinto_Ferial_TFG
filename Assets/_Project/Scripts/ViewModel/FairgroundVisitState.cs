using Fairground.Core.Attractions;
using Fairground.Core.Planes;

namespace Fairground.ViewModel
{
    /// <summary>
    /// One visit: the floor the player confirmed and the attraction they are entering.
    /// The fairground creates it and the attraction installer receives that same instance.
    /// </summary>
    public sealed class FairgroundVisitState
    {
        public DetectedPlane? SelectedPlane { get; private set; }

        public AttractionId PendingAttraction { get; private set; } = AttractionId.None;

        public AttractionDifficulty PendingDifficulty { get; private set; } = AttractionDifficulty.None;

        public void Remember(DetectedPlane plane) => Remember(plane, AttractionId.None);

        public void Remember(DetectedPlane plane, AttractionId attractionId)
            => Remember(plane, attractionId, AttractionDifficulty.None);

        public void Remember(DetectedPlane plane, AttractionId attractionId, AttractionDifficulty difficulty)
        {
            SelectedPlane = plane;
            PendingAttraction = attractionId;
            PendingDifficulty = difficulty;
        }

        /// <summary>
        /// Stores the booth mode chosen on the stage panel. Only easy and hard stick.
        /// </summary>
        public void SetDifficulty(AttractionDifficulty difficulty)
        {
            if (difficulty != AttractionDifficulty.Easy && difficulty != AttractionDifficulty.Hard)
                return;

            PendingDifficulty = difficulty;
        }

        /// <summary>
        /// Drops the attraction that was entered and keeps the chosen floor,
        /// so the fairground can show the parcel menu again.
        /// </summary>
        public void LeaveAttraction()
        {
            PendingAttraction = AttractionId.None;
            PendingDifficulty = AttractionDifficulty.None;
        }

        public void Clear()
        {
            SelectedPlane = null;
            PendingAttraction = AttractionId.None;
            PendingDifficulty = AttractionDifficulty.None;
        }
    }
}
