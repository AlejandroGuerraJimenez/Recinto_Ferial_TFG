using UnityEngine;

namespace Fairground.View.Attractions.BalloonThrow
{
    /// <summary>
    /// Slow drift inside one target cell. Off, the balloon sits on its home spot.
    /// The amplitude is small enough that two cells do not meet.
    /// </summary>
    public sealed class BalloonDrift : MonoBehaviour
    {
        Vector3 _home;
        float _phase;
        float _amplitude;
        bool _homeSet;
        bool _moving;

        public void Configure(bool moving, float amplitudeMeters, int phaseSlot)
        {
            if (!_homeSet)
            {
                _home = transform.position;
                _phase = phaseSlot * 1.3f;
                _homeSet = true;
            }

            _amplitude = amplitudeMeters < 0f ? 0f : amplitudeMeters;
            _moving = moving;
            if (!_moving)
                transform.position = _home;
        }

        void Update()
        {
            if (!_moving || !_homeSet)
                return;

            _phase += Time.deltaTime * 0.7f;
            float x = Mathf.Sin(_phase) * _amplitude;
            float y = Mathf.Cos(_phase * 0.8f) * _amplitude;
            transform.position = _home + new Vector3(x, y, 0f);
        }
    }
}
