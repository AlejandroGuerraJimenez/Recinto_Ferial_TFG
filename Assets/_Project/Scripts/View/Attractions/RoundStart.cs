using Fairground.Core.Attractions;
using Fairground.ViewModel;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Reads the panel once when a round opens, and previews the selection while the booth is idle.
    /// </summary>
    public static class RoundStart
    {
        public static AttractionDifficulty Lock()
        {
            if (!FairgroundVisit.TryReceive(out FairgroundVisitState visit) || visit == null)
                return AttractionDifficulty.Easy;

            visit.BeginRound();
            if (!visit.RoundOpen)
                return AttractionDifficulty.Easy;

            return visit.LockedDifficulty == AttractionDifficulty.Hard
                ? AttractionDifficulty.Hard
                : AttractionDifficulty.Easy;
        }

        public static bool TryPreview(out AttractionDifficulty mode)
        {
            mode = AttractionDifficulty.Easy;
            if (!FairgroundVisit.TryReceive(out FairgroundVisitState visit) || visit == null || visit.RoundOpen)
                return false;

            if (visit.PendingDifficulty == AttractionDifficulty.Hard
                && visit.Progress.IsHardUnlocked(visit.PendingAttraction))
                mode = AttractionDifficulty.Hard;

            return true;
        }
    }
}
