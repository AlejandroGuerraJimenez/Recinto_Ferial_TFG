using Fairground.Model;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View
{
    /// <summary>
    /// Asks before wiping records, unlocks and visits. Cancel leaves them. Confirm clears memory and the local save.
    /// The map that is already on the floor stays where it is.
    /// </summary>
    public sealed class ProgressResetControl : MonoBehaviour
    {
        const float Reach = 16f;

        FairgroundProgress _progress;
        Transform _tab;
        GameObject _card;
        Transform _cancel;
        Transform _confirm;
        bool _asking;
        static ProgressResetControl _active;
        static int _closedFrame = -1;
        internal static bool BlocksMap => _active != null || Time.frameCount == _closedFrame;
        InputAction _select;

        public void Bind(FairgroundProgress progress) => _progress = progress;

        public void Assign(Transform tab, GameObject card, Transform cancel, Transform confirm)
        {
            _tab = tab;
            _card = card;
            _cancel = cancel;
            _confirm = confirm;
        }

        public void Place(Vector3 local)
        {
            transform.localPosition = local;
            if (_card != null)
                _card.transform.localPosition = local + new Vector3(0f, 0.12f, 0.12f);
        }

        void OnEnable()
        {
            if (_select != null)
            {
                _select.Enable();
                return;
            }
            _select = new InputAction("ResetProgress", InputActionType.Button);
            QuestSelect.AddTriggerBindings(_select);
            _select.AddBinding("<Mouse>/leftButton");
            _select.Enable();
        }

        void OnDisable()
        {
            if (_active == this) Close();
            _select?.Disable();
        }

        void OnDestroy()
        {
            _select?.Dispose();
            _select = null;
        }

        void Update()
        {
            if (ExitPrompt.BlocksPlay) return;
            if (_asking && (QuestSelect.SecondaryHeld(true) || QuestSelect.MenuHeld(false)
                || Keyboard.current?.escapeKey.wasPressedThisFrame == true))
            {
                Close();
                return;
            }
            if (!QuestSelect.WasPressed(_select))
                return;

            if (!_asking)
            {
                if (QuestUiAim.Hits(_tab, Reach))
                    Ask();

                return;
            }

            if (QuestUiAim.Hits(_cancel, Reach))
                Close();
            else if (QuestUiAim.Hits(_confirm, Reach))
                Confirm();
        }

        void Ask()
        {
            _active = this;
            _asking = true;
            if (_card != null)
                _card.SetActive(true);
        }

        void Close()
        {
            _active = null;
            _closedFrame = Time.frameCount;
            _asking = false;
            if (_card != null)
                _card.SetActive(false);
        }

        void Confirm()
        {
            FairgroundProgressStore.Erase(_progress);
            Close();
        }
    }
}
