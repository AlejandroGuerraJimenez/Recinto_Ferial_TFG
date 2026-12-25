using System;

namespace Fairground.Model.Attractions.FerrisWheel
{
    /// <summary>
    /// Mutable ride state. The wheel starts when <see cref="Start"/> is called and then only spins.
    /// </summary>
    public sealed class FerrisWheelRide
    {
        readonly FerrisWheelRules _rules;

        public FerrisWheelRide(FerrisWheelRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        public FerrisWheelRules Rules => _rules;
        public FerrisWheelPhase Phase { get; private set; } = FerrisWheelPhase.NotStarted;
        public float AngleDegrees { get; private set; }

        /// <summary>True after the cabin has travelled a full turn. Leaving before that is not a visit.</summary>
        public bool CircuitComplete { get; private set; }

        float _travelDegrees;

        public void Start()
        {
            AngleDegrees = 0f;
            _travelDegrees = 0f;
            CircuitComplete = false;
            Phase = FerrisWheelPhase.Riding;
        }

        public void Advance(float deltaSeconds, bool passengerOnBoard = true)
        {
            if (Phase != FerrisWheelPhase.Riding)
                return;

            AngleDegrees = FerrisWheelMotion.Advance(
                AngleDegrees,
                _rules.DegreesPerSecond,
                deltaSeconds);

            if (!passengerOnBoard || deltaSeconds <= 0f || CircuitComplete)
                return;

            float step = _rules.DegreesPerSecond * deltaSeconds;
            if (step < 0f)
                step = -step;
            _travelDegrees += step;
            if (_travelDegrees >= FerrisWheelMotion.FullCircleDegrees)
                CircuitComplete = true;
        }
    }
}
