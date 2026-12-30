using UnityEngine;

namespace Fairground.View.Attractions.BasketballHoop
{
    /// <summary>
    /// Throwable basketball. One shot can score at most once (<see cref="AlreadyScored"/>).
    /// Leaving the court resolves the shot.
    /// </summary>
    public sealed class BasketballBallView : ThrownPropView
    {
        bool _alreadyScored;
        internal BasketDetectorView.Passage Path;
        internal int ShotId;

        public bool AlreadyScored => _alreadyScored;

        /// <summary>A ball that comes back from the machine's return is a fresh shot.</summary>
        public void ResetShot()
        {
            _alreadyScored = false;
            Path.Reset();
            ShotId = 0;
        }

        protected override void OnPreparedForThrow() => ResetShot();

        /// <summary>
        /// Marks this ball as having scored. Further calls return false.
        /// </summary>
        public bool TryMarkScored()
        {
            if (_alreadyScored || !IsThrown)
                return false;

            _alreadyScored = true;
            return true;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (!IsThrown || collision.collider == null)
                return;

            if (collision.collider.GetComponent<BallOutOfPlayZone>() == null)
                return;

            LeavePlay();
        }

        /// <summary>The shot is over (it left the court, or a test ends it). The magazine may offer the ball again.</summary>
        public void LeavePlay() => ResolveAndDestroy();
    }
}
