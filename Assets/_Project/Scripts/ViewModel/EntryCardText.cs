using Fairground.Core.Attractions;
using Fairground.Model;

namespace Fairground.ViewModel
{
    /// <summary>
    /// Words on the map card. Scored booths show both records. A ride shows only whether
    /// the circuit was finished, and the way in.
    /// </summary>
    public static class EntryCardText
    {
        public const string NotPlayed = "Sin jugar";
        public const string HardLocked = "Candado · Gana en fácil";
        public const string RideDone = "Recorrido hecho";
        public const string RidePending = "Sin recorrer";

        public static string Title(AttractionId attractionId)
        {
            return AttractionPlaces.City(attractionId);
        }

        public static string Body(AttractionId attractionId, FairgroundProgress progress)
        {
            string name = AttractionCatalog.DisplayName(attractionId);
            if (AttractionPlaces.IsRide(attractionId))
            {
                string state = progress != null && progress.IsExplored(attractionId)
                    ? RideDone
                    : RidePending;
                return name + "\n" + state;
            }

            return name + "\n" + ModeLine("Fácil", attractionId, AttractionDifficulty.Easy, progress, locked: false)
                + "\n" + ModeLine("Difícil", attractionId, AttractionDifficulty.Hard, progress, locked: progress == null || !progress.IsHardUnlocked(attractionId));
        }

        public static bool ShowsScore(AttractionId attractionId)
        {
            return AttractionPlaces.KeepsScore(attractionId);
        }

        static string ModeLine(
            string label,
            AttractionId attractionId,
            AttractionDifficulty difficulty,
            FairgroundProgress progress,
            bool locked)
        {
            if (locked)
                return label + "  " + HardLocked;

            if (progress != null && progress.TryGetRecord(attractionId, difficulty, out int score))
                return label + "  " + score.ToString();

            return label + "  " + NotPlayed;
        }
    }
}
