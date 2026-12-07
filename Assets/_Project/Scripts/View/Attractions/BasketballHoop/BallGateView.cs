using UnityEngine;

namespace Fairground.View.Attractions.BasketballHoop
{
    /// <summary>
    /// Steel mesh gate across the ramp. Closed, it keeps the balls behind it; open, it sits sunk in its slot
    /// and the collider is off. The mesh pivot is the ramp surface, so opening is a drop along local -Y.
    /// </summary>
    public sealed class BallGateView : MonoBehaviour
    {
        const float MoveSeconds = 0.6f;
        const float OpenThreshold = 0.75f;

        float _travel = BasketballHoopLayout.GateTravel;
        float _closedY;
        float _amount;
        bool _open;
        Collider[] _colliders = new Collider[0];

        public bool IsOpen => _open;

        /// <summary>0 = closed, 1 = fully sunk.</summary>
        public float Amount => _amount;

        public void Configure(float travel)
        {
            _travel = travel;
            _closedY = transform.localPosition.y;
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

        void Awake() => _closedY = transform.localPosition.y;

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
            Vector3 position = transform.localPosition;
            position.y = _closedY - _travel * _amount;
            transform.localPosition = position;

            // The panel blocks until it has sunk below the balls' centres.
            bool blocking = _amount < OpenThreshold;
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                    _colliders[i].enabled = blocking;
            }
        }
    }
}
