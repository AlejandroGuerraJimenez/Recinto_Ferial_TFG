using UnityEngine;

namespace Fairground.View.Attractions.BasketballHoop
{
    /// <summary>
    /// Makes the net move. A ball going through stretches it down and narrows it, then it springs back in a few
    /// shrinking bounces while swinging a little in the ball's direction. A ball that only touches the ring's mouth
    /// gives a smaller shake. The net mesh pivots at the ring, so scaling Y pulls the bottom down and the rotation swings it.
    /// </summary>
    public sealed class BasketNetView : MonoBehaviour
    {
        const float StretchHertz = 3.2f;
        const float SwayHertz = 2.1f;
        const float Damping = 3.2f;

        const float StretchAmount = 0.24f;
        const float NarrowAmount = 0.5f;
        const float SwayDegrees = 11f;

        /// <summary>Below this the motion is not visible any more and the net is snapped back to rest.</summary>
        const float RestBelow = 0.005f;

        BasketDetectorView _detector;
        Vector3 _restScale = Vector3.one;
        Quaternion _restRotation = Quaternion.identity;
        Vector3 _swayAxis = Vector3.right;
        float _strength;
        float _time;

        public bool IsMoving => _strength > RestBelow;

        public void Attach(BasketDetectorView detector)
        {
            Detach();
            _restScale = transform.localScale;
            _restRotation = transform.localRotation;
            _detector = detector;
            if (_detector == null)
                return;

            _detector.BallEntered += OnBallEntered;
            _detector.Scored += OnScored;
        }

        /// <summary>
        /// Starts a shake. strength 1 is a clean swish; direction is the way the ball is heading, in world space.
        /// A shake that is already running is replaced only if the new one is stronger than what is left of it.
        /// </summary>
        public void Kick(float strength, Vector3 worldDirection)
        {
            float left = _strength * Mathf.Exp(-Damping * _time);
            if (strength < left)
                return;

            _strength = strength;
            _time = 0f;

            Vector3 flat = new Vector3(worldDirection.x, 0f, worldDirection.z);
            if (flat.sqrMagnitude > 0.0001f)
            {
                // Swing about the axis at a right angle to the travel, so the bottom of the net goes the way the ball went.
                Transform space = transform.parent != null ? transform.parent : transform;
                Vector3 local = space.InverseTransformDirection(flat.normalized);
                _swayAxis = Vector3.Cross(Vector3.up, local).normalized;
            }
        }

        void OnDestroy() => Detach();

        void Detach()
        {
            if (_detector == null)
                return;

            _detector.BallEntered -= OnBallEntered;
            _detector.Scored -= OnScored;
            _detector = null;
        }

        void OnBallEntered(BasketballBallView ball) => Kick(0.35f, VelocityOf(ball));

        void OnScored(BasketballBallView ball)
        {
            Vector3 velocity = VelocityOf(ball);
            Kick(Mathf.Clamp(0.65f + velocity.magnitude * 0.1f, 0.65f, 1.3f), velocity);
        }

        static Vector3 VelocityOf(BasketballBallView ball)
        {
            var body = ball != null ? ball.GetComponent<Rigidbody>() : null;
            return body != null ? body.linearVelocity : Vector3.zero;
        }

        void Update()
        {
            if (_strength <= RestBelow)
                return;

            _time += Time.deltaTime;
            float decay = _strength * Mathf.Exp(-Damping * _time);
            if (decay <= RestBelow)
            {
                _strength = 0f;
                transform.localScale = _restScale;
                transform.localRotation = _restRotation;
                return;
            }

            float stretch = decay * Mathf.Sin(2f * Mathf.PI * StretchHertz * _time);
            float sway = decay * Mathf.Sin(2f * Mathf.PI * SwayHertz * _time);

            float height = 1f + StretchAmount * stretch;
            float width = 1f - NarrowAmount * (height - 1f);
            transform.localScale = new Vector3(_restScale.x * width, _restScale.y * height, _restScale.z * width);
            transform.localRotation = _restRotation * Quaternion.AngleAxis(SwayDegrees * sway, _swayAxis);
        }
    }
}
