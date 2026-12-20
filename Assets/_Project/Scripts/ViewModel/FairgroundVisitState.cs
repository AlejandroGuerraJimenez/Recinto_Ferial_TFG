using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using Fairground.Model;

namespace Fairground.ViewModel
{
    /// <summary>
    /// One visit: the floor the player confirmed, the attraction they are entering,
    /// and the records that follow them from scene to scene.
    /// The floor is not part of the saved progress.
    /// </summary>
    public sealed class FairgroundVisitState
    {
        public FairgroundProgress Progress { get; } = new FairgroundProgress();

        public DetectedPlane? SelectedPlane { get; private set; }
        public System.Guid AnchorId { get; set; }
        public PlanePose AnchorOffset { get; set; }
        public bool ReturningFromWorkshop { get; set; }

        public AttractionId PendingAttraction { get; private set; } = AttractionId.None;

        public AttractionDifficulty PendingDifficulty { get; private set; } = AttractionDifficulty.None;

        /// <summary>True from the moment a round starts until it is won or lost.</summary>
        public bool RoundOpen { get; private set; }

        /// <summary>Mode captured when the round opened. Later panel changes do not move it.</summary>
        public AttractionDifficulty LockedDifficulty { get; private set; } = AttractionDifficulty.None;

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
            if (RoundOpen)
                return;

            if (difficulty != AttractionDifficulty.Easy && difficulty != AttractionDifficulty.Hard)
                return;

            PendingDifficulty = difficulty;
        }

        /// <summary>
        /// Freezes the mode selected on the panel. Hard falls back to easy while that city is locked.
        /// </summary>
        public void BeginRound()
        {
            if (RoundOpen)
                return;

            AttractionDifficulty mode = PendingDifficulty == AttractionDifficulty.Hard
                ? AttractionDifficulty.Hard
                : AttractionDifficulty.Easy;
            if (mode == AttractionDifficulty.Hard && !Progress.IsHardUnlocked(PendingAttraction))
                mode = AttractionDifficulty.Easy;

            LockedDifficulty = mode;
            RoundOpen = true;
        }

        /// <summary>The panel may change again. The floor and the pending selection stay.</summary>
        public void EndRound()
        {
            RoundOpen = false;
        }

        /// <summary>
        /// Drops the attraction that was entered and keeps the chosen floor,
        /// so the fairground can show the parcel menu again.
        /// </summary>
        public void LeaveAttraction()
        {
            PendingAttraction = AttractionId.None;
            PendingDifficulty = AttractionDifficulty.None;
            RoundOpen = false;
            LockedDifficulty = AttractionDifficulty.None;
        }

        public void Clear()
        {
            SelectedPlane = null;
            AnchorId = System.Guid.Empty;
            ReturningFromWorkshop = false;
            PendingAttraction = AttractionId.None;
            PendingDifficulty = AttractionDifficulty.None;
            RoundOpen = false;
            LockedDifficulty = AttractionDifficulty.None;
        }
    }
}
