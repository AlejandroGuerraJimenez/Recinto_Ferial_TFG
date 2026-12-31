using System;

namespace Fairground.Model.Attractions
{
    /// <summary>
    /// Play-area checks shared by the scoring booths. Coordinates are local to the machine.
    /// A throw that started in a valid pose keeps its right to score while the prop is in flight.
    /// </summary>
    public sealed class PlayAreaRules
    {
        readonly PlayAreaBox _validPlayer;
        readonly PlayAreaBox[] _restricted;
        readonly PlayAreaBox[] _actionRestricted;
        readonly float _tolerance;
        readonly float _hysteresis;

        public PlayAreaRules(
            PlayAreaBox validPlayer,
            PlayAreaBox[] restricted,
            float tolerance,
            float hysteresis,
            PlayAreaBox[] actionRestricted = null)
        {
            _validPlayer = validPlayer;
            _restricted = restricted ?? Array.Empty<PlayAreaBox>();
            _actionRestricted = actionRestricted ?? _restricted;
            _tolerance = tolerance < 0f ? 0f : tolerance;
            _hysteresis = hysteresis < 0f ? 0f : hysteresis;
        }

        public float Tolerance => _tolerance;
        public float Hysteresis => _hysteresis;

        /// <summary>
        /// True while the head stays in the standing zone and outside restricted volumes.
        /// Once invading, the head must return past the hysteresis band before scoring resumes.
        /// </summary>
        public bool IsPlayerAllowed(float x, float y, float z, bool previouslyAllowed)
        {
            if (previouslyAllowed)
            {
                if (!_validPlayer.Contains(x, y, z, _tolerance))
                    return false;

                return !InsideRestricted(x, y, z, -_hysteresis);
            }

            if (!_validPlayer.Contains(x, y, z, -_hysteresis))
                return false;

            return !InsideRestricted(x, y, z, _tolerance);
        }

        /// <summary>The gesture origin must sit outside every restricted volume.</summary>
        public bool IsActionOriginAllowed(float x, float y, float z)
        {
            return !Inside(_actionRestricted, x, y, z, _tolerance);
        }

        /// <summary>
        /// A new scoring action needs both a legal stance and a legal origin.
        /// </summary>
        public bool CanStartAction(bool playerAllowed, float originX, float originY, float originZ)
        {
            return playerAllowed && IsActionOriginAllowed(originX, originY, originZ);
        }

        /// <summary>
        /// Flight resolution uses the flag captured at release, not the current head pose.
        /// </summary>
        public static bool CanResolveReleasedAction(bool releasedFromValidPose) => releasedFromValidPose;

        bool InsideRestricted(float x, float y, float z, float expand)
        {
            return Inside(_restricted, x, y, z, expand);
        }

        static bool Inside(PlayAreaBox[] boxes, float x, float y, float z, float expand)
        {
            for (int i = 0; i < boxes.Length; i++)
            {
                if (boxes[i].Contains(x, y, z, expand))
                    return true;
            }

            return false;
        }
    }
}
