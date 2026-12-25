using System;
using Fairground.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Shared attraction input: restart, one play button, and mouse look.
    /// Leaving is the sign behind the spawn, not a controller button.
    /// Booths enable play. Duck fishing also binds the headset triggers. The wheel omits restart and play.
    /// </summary>
    public sealed class AttractionInput : IDisposable
    {
        readonly InputAction _restart;
        readonly InputAction _play;
        readonly InputAction _look;
        readonly bool _headsetTriggers;

        public AttractionInput(bool restart = true, bool play = true, bool headsetTriggers = false)
        {
            _headsetTriggers = headsetTriggers;
            if (restart)
            {
                _restart = Button("RestartAttraction");
                _restart.AddBinding("<Keyboard>/r");
            }

            if (play)
            {
                _play = Button("DesktopPlay");
                _play.AddBinding("<Keyboard>/space");
                _play.AddBinding("<Mouse>/leftButton");
                if (headsetTriggers)
                    QuestSelect.AddTriggerBindings(_play);
            }

            _look = new InputAction("DesktopLook", InputActionType.Value, "<Mouse>/delta");
        }

        public bool RestartPressed => _restart != null && !ExitPrompt.BlocksPlay && _restart.WasPressedThisFrame();

        public bool PlayPressed => _play != null && !ExitPrompt.BlocksPlay
            && (_headsetTriggers ? QuestSelect.WasPressed(_play) : _play.WasPressedThisFrame());

        public bool PlayHeld => _play != null && !ExitPrompt.BlocksPlay
            && (_play.IsPressed()
                || (_headsetTriggers && (QuestSelect.TriggerHeld(true) || QuestSelect.TriggerHeld(false))));

        public Vector2 LookDelta => _look.ReadValue<Vector2>();

        public void Enable()
        {
            _restart?.Enable();
            _play?.Enable();
            _look.Enable();
        }

        public void Disable()
        {
            _restart?.Disable();
            _play?.Disable();
            _look.Disable();
        }

        public void Dispose()
        {
            _restart?.Dispose();
            _play?.Dispose();
            _look.Dispose();
        }

        static InputAction Button(string name) => new InputAction(name, InputActionType.Button);
    }
}
