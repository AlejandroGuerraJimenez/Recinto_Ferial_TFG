using Fairground.Core.Attractions;

namespace Fairground.ViewModel
{
    /// <summary>
    /// Whether a locked floor and an aimed parcel are enough to enter.
    /// The wheel has no entry card, so aiming it is enough.
    /// Every other parcel stays closed until the pointer is on Entrar.
    /// A miss does not choose a fallback attraction.
    /// </summary>
    public static class ParcelEntry
    {
        public static bool TryChoose(
            bool planeLockedAndHit,
            AttractionId aimed,
            bool confirmed,
            out AttractionId chosen)
        {
            if (!planeLockedAndHit || aimed == AttractionId.None)
            {
                chosen = AttractionId.None;
                return false;
            }

            if (aimed != AttractionId.FerrisWheel && !confirmed)
            {
                chosen = AttractionId.None;
                return false;
            }

            chosen = aimed;
            return true;
        }
    }
}
