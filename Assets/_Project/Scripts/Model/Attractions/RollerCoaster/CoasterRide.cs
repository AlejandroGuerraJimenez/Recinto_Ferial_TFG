using System;

namespace Fairground.Model.Attractions.RollerCoaster
{
    // Analytic integration avoids frame-rate drift when changing playback speed or pausing.
    public sealed class CoasterRide
    {
        readonly TrackGeometry _track;
        readonly double _peak, _acceleration, _braking, _launchTime, _brakeTime, _duration;
        double _elapsed;

        public TrackSample Sample => _track.At(Distance);
        public float Distance { get; private set; }
        public float Speed { get; private set; }
        public bool Finished => _elapsed >= _duration;
        public int Revision => _track.Revision;

        public CoasterRide(TrackGeometry track, float speed = 8, float acceleration = 2, float braking = 3)
        {
            _track = track ?? throw new ArgumentNullException(nameof(track));
            if (!track.Valid) throw new ArgumentException("Corrige el trazado antes de simular.", nameof(track));
            if (!(speed > 0 && acceleration > 0 && braking > 0) ||
                float.IsInfinity(speed + acceleration + braking))
                throw new ArgumentOutOfRangeException(nameof(speed));
            if ((double)speed * speed / (2 * braking) > track.Length - track.EditableLength)
                throw new ArgumentException("La distancia de frenado supera la estación.", nameof(braking));

            _acceleration = acceleration;
            _braking = braking;
            _peak = Math.Min(speed, Math.Sqrt(2 * track.Length / (1d / acceleration + 1d / braking)));
            _launchTime = _peak / acceleration;
            _brakeTime = _launchTime + Math.Max(0, track.Length / _peak - (_launchTime + _peak / braking) / 2);
            _duration = _brakeTime + _peak / braking;
        }

        public void Reset()
        {
            _elapsed = 0;
            Speed = Distance = 0;
        }

        public void Advance(float seconds)
        {
            if (!(seconds >= 0) || float.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
            _elapsed = Math.Min(_duration, _elapsed + seconds);
            if (_elapsed < _launchTime)
            {
                Speed = (float)(_acceleration * _elapsed);
                Distance = (float)(.5 * _acceleration * _elapsed * _elapsed);
            }
            else if (_elapsed < _brakeTime)
            {
                Speed = (float)_peak;
                Distance = (float)(_peak * (_elapsed - .5 * _launchTime));
            }
            else
            {
                double remaining = _duration - _elapsed;
                Speed = (float)(_braking * remaining);
                Distance = (float)(_track.Length - .5 * _braking * remaining * remaining);
            }
        }
    }
}
