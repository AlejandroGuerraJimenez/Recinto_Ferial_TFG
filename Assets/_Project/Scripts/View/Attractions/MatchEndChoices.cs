using System;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// What the result card can do. The booth on screen fills these in; only one booth is loaded.
    /// </summary>
    public static class MatchEndChoices
    {
        public static Action Retry;
        public static Action Leave;
        public static Action PlayHard;

        public static void Clear()
        {
            Retry = null;
            Leave = null;
            PlayHard = null;
        }
    }
}
