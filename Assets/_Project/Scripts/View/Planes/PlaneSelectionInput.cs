using System;
using UnityEngine.InputSystem;

namespace Fairground.View
{
    public sealed class PlaneSelectionInput
    {
        readonly InputAction _confirm;
        readonly InputAction _restart;
        readonly Action _onConfirm;
        readonly Action _onRestart;
        readonly Func<EditorInputContext> _editorContext;
        bool _prevTrigger, _prevLeftTrigger;
        bool _prevRestart;

        public PlaneSelectionInput(Action onConfirm, Action onRestart, Func<EditorInputContext> editorContext)
        {
            _onConfirm = onConfirm;
            _onRestart = onRestart;
            _editorContext = editorContext;
            _confirm = ConfirmAction();
            _restart = RestartAction();
        }

        public void Enable()
        {
            _confirm.Enable();
            _restart.Enable();
        }

        public void Disable()
        {
            _confirm.Disable();
            _restart.Disable();
        }

        public void Dispose()
        {
            _confirm.Dispose();
            _restart.Dispose();
        }

        public void Read(bool blocked = false)
        {
            if (!blocked) ReadEditor();
            bool trigger = QuestSelect.TriggerHeld(true);
            bool leftTrigger = QuestSelect.TriggerHeld(false);
            bool restart = QuestSelect.SecondaryHeld(true) || QuestSelect.MenuHeld(false);
            bool triggerPressed = RightControllerAim.HasTracking && (RightControllerAim.UsingRight
                ? _confirm.WasPressedThisFrame() || (trigger && !_prevTrigger)
                : leftTrigger && !_prevLeftTrigger);
            _prevLeftTrigger = leftTrigger;
            bool restartPressed = _restart.WasPressedThisFrame() || (restart && !_prevRestart);
            _prevTrigger = trigger;
            _prevRestart = restart;
            // Consume held buttons even when a modal owns the press.
            if (blocked) return;
            if (triggerPressed)
                _onConfirm();
            if (restartPressed)
                _onRestart();
        }

        void ReadEditor()
        {
#if UNITY_EDITOR
            EditorSelectionInput.Read(_editorContext());
#endif
        }

        static InputAction ConfirmAction()
        {
            var action = Button("ConfirmPlane");
            QuestSelect.AddTriggerBindings(action, false);
            return action;
        }

        static InputAction RestartAction()
        {
            var action = Button("RestartPlaneSelection");
            action.AddBinding("<XRController>{RightHand}/secondaryButton");
            return action;
        }

        static InputAction Button(string name) => new InputAction(name, InputActionType.Button);
    }
}
