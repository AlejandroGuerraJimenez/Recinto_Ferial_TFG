using Fairground.Model;
using Fairground.View.Attractions;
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
            FaceCard();
        }

        void LateUpdate()
        {
            if (_asking)
                FaceCard();
        }

        void FaceCard()
        {
            if (_card == null)
                return;

            Camera camera = QuestUiAim.MainCamera;
            Vector3 origin = transform.position + Vector3.up * 0.28f;
            _card.transform.position = origin;
            if (camera == null)
            {
                _card.transform.rotation = Quaternion.identity;
                return;
            }

            Vector3 away = _card.transform.position - camera.transform.position;
            if (away.sqrMagnitude < 0.0001f)
                return;

            _card.transform.rotation = Quaternion.LookRotation(away, Vector3.up);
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
            bool tabAimed = QuestUiAim.Hits(_tab, Reach);
            bool cancelAimed = _asking && QuestUiAim.Hits(_cancel, Reach);
            bool confirmAimed = _asking && QuestUiAim.Hits(_confirm, Reach);
            HudSignPanel.SetAimed(_tab, tabAimed);
            HudSignPanel.SetAimed(_cancel, cancelAimed);
            HudSignPanel.SetAimed(_confirm, confirmAimed);

            if (!QuestSelect.WasPressed(_select))
                return;

            if (!_asking)
            {
                if (tabAimed)
                    Ask();

                return;
            }

            if (cancelAimed)
                Close();
            else if (confirmAimed)
                Confirm();
        }

        void Ask()
        {
            _active = this;
            _asking = true;
            if (_card != null)
            {
                _card.SetActive(true);
                FaceCard();
            }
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
