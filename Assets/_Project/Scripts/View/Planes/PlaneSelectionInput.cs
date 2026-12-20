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
        bool _prevTrigger;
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

        public void Read()
        {
            ReadEditor();
            bool trigger = QuestSelect.TriggerHeld(true);
            bool restart = QuestSelect.SecondaryHeld(true);
            bool triggerPressed = _confirm.WasPressedThisFrame() || (trigger && !_prevTrigger);
            bool restartPressed = _restart.WasPressedThisFrame() || (restart && !_prevRestart);
            _prevTrigger = trigger;
            _prevRestart = restart;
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
