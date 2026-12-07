using UnityEngine;

namespace Fairground.View.Attractions.BasketballHoop
{
    /// <summary>
    /// Steel mesh gate across the ramp. Closed, it hangs from its hinge and keeps the balls behind it. Open, it has
    /// turned a quarter turn about the hinge (along local X) and lies flat on the rest pads on top of the rails,
    /// clear of the balls, with its collider off. Closing is the same turn the other way.
    /// The mesh pivot is the hinge, so opening is a plain rotation of the transform.
    /// </summary>
    public sealed class BallGateView : MonoBehaviour
    {
        const float MoveSeconds = 0.8f;

        /// <summary>The collider is off from this opening on; the panel is then above the balls.</summary>
        const float OpenThreshold = 0.75f;

        float _openDegrees = BasketballHoopLayout.GateOpenDegrees;
        float _amount;
        bool _open;
        Collider[] _colliders = new Collider[0];

        public bool IsOpen => _open;

        /// <summary>0 = closed, 1 = lying flat on the rails.</summary>
        public float Amount => _amount;

        public void Configure(float openDegrees)
        {
            _openDegrees = openDegrees;
            _colliders = GetComponentsInChildren<Collider>(true);
            Apply();
        }

        /// <summary>Opens or closes the gate. snap skips the motion.</summary>
        public void SetOpen(bool open, bool snap = false)
        {
            _open = open;
            if (snap)
                _amount = open ? 1f : 0f;

            Apply();
        }

        void Update()
        {
            float target = _open ? 1f : 0f;
            if (Mathf.Approximately(_amount, target))
                return;

            _amount = Mathf.MoveTowards(_amount, target, Time.deltaTime / MoveSeconds);
            Apply();
        }

        void Apply()
        {
            // Smooth start and stop, so the panel settles onto the rails instead of slamming.
            float eased = _amount * _amount * (3f - 2f * _amount);
            transform.localRotation = Quaternion.AngleAxis(_openDegrees * eased, Vector3.right);

            // The panel blocks until it has swung clear of the balls.
            bool blocking = _amount < OpenThreshold;
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                    _colliders[i].enabled = blocking;
            }
        }
    }
}
