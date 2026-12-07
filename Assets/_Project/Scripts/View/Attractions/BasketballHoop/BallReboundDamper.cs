using UnityEngine;

namespace Fairground.View.Attractions.BasketballHoop
{
    /// <summary>
    /// Soaks up part of a thrown ball's speed when it hits the surface this sits on (backboard, hood, cheeks, rim).
    /// With nothing bringing balls back during a round, a hard rebound that flies out of the machine costs the player
    /// a ball; with the speed cut the ball drops back onto the ramp, which rolls it to the stop bar again.
    /// </summary>
    public sealed class BallReboundDamper : MonoBehaviour
    {
        [SerializeField] [Range(0.1f, 1f)] float keepSpeed = 0.55f;

        /// <summary>Fraction of the speed kept after the impact: 1 = no damping, 0.5 = half.</summary>
        public float KeepSpeed => keepSpeed;

        public void Configure(float keep) => keepSpeed = Mathf.Clamp(keep, 0.1f, 1f);

        void OnCollisionEnter(Collision collision)
        {
            Rigidbody body = collision.rigidbody;
            if (body == null)
                return;

            var ball = body.GetComponent<BasketballBallView>();
            if (ball == null || !ball.IsThrown)
                return;

            body.linearVelocity *= keepSpeed;
            body.angularVelocity *= keepSpeed;
        }
    }
}
