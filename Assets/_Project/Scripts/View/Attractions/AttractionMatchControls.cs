using System;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Restart for a booth. Leaving is the sign behind the spawn. The booth keeps its own play button.
    /// </summary>
    public sealed class AttractionMatchControls : IDisposable
    {
        readonly AttractionInput _input;
        readonly Action _restart;

        public AttractionMatchControls(Action restart, bool headsetTriggers = false)
        {
            _restart = restart ?? throw new ArgumentNullException(nameof(restart));
            _input = new AttractionInput(headsetTriggers: headsetTriggers);
            _input.Enable();
        }

        public AttractionInput Input => _input;

        public void Tick()
        {
            if (_input.RestartPressed)
                _restart();
        }

        public void Dispose() => _input.Dispose();
    }
}
