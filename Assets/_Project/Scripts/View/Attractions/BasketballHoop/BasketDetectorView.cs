using System;
using UnityEngine;

namespace Fairground.View.Attractions.BasketballHoop
{
    /// <summary>
    /// Rim trigger. Scores only downward entries and only once per ball.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class BasketDetectorView : MonoBehaviour
    {
        // Inner radius .230 m minus a .105 m ball (Blender/Basketball/build_machine.py).
        const float Clearance = .230f - BasketballHoopLayout.RampBallRadius;

        internal struct Passage
        {
            bool _enteredAbove, _crossed, _reverse;
            Vector3 _previous;

            public void Begin(Vector3 position, Vector3 velocity)
            {
                _enteredAbove = _crossed = false;
                _previous = position - velocity * Time.fixedDeltaTime;
                _enteredAbove = _previous.y >= BasketballHoopLayout.RampBallRadius;
            }

            public bool Advance(Vector3 position)
            {
                var before = _previous;
                _previous = position;
                if (before.y < 0 && position.y >= 0 && Inside(before, position))
                    _reverse = true;
                if (_reverse || !_enteredAbove) return false;
                if (before.y > 0 && position.y <= 0)
                    _crossed = Inside(before, position);
                if (!_crossed) return false;
                if (position.y > before.y) _crossed = false;
                if (!_crossed || position.y > -BasketballHoopLayout.RampBallRadius) return false;
                _crossed = false;
                return true;
            }

            static bool Inside(Vector3 a, Vector3 b)
            {
                var center = Vector3.Lerp(a, b, a.y / (a.y - b.y));
                return center.x * center.x + center.z * center.z <= Clearance * Clearance;
            }
        }

        public event Action<BasketballBallView> Scored;

        /// <summary>Any thrown ball reaching the mouth of the ring, scoring or not. Drives the net's shake.</summary>
        public event Action<BasketballBallView> BallEntered;

        void OnTriggerEnter(Collider other)
        {
            Check(other, true);
        }

        void OnTriggerStay(Collider other) => Check(other, false);
        void OnTriggerExit(Collider other) => Check(other, false);

        void Check(Collider other, bool entering)
        {
            var body = other.attachedRigidbody;
            if (!body || !body.TryGetComponent<BasketballBallView>(out var ball)
                || !ball.IsThrown || ball.AlreadyScored) return;
            Vector3 relative = body.position - transform.position;
            if (entering)
            {
                BallEntered?.Invoke(ball);
                ball.Path.Begin(relative, body.linearVelocity);
            }
            if (ball.Path.Advance(relative)) TryRegisterScoreFrom(ball);
        }

        /// <summary>
        /// Registers a basket from an already-thrown ball (PlayMode/tests and forced contacts).
        /// </summary>
        public bool TryRegisterScoreFrom(BasketballBallView ball)
        {
            if (ball == null || !ball.IsThrown)
                return false;

            if (!ball.TryMarkScored())
                return false;

            Scored?.Invoke(ball);
            return true;
        }
    }
}
