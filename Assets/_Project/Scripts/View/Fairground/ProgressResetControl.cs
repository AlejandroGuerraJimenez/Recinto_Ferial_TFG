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
            _select = new InputAction("ResetProgress", InputActionType.Button);
            _select.AddBinding("<XRController>{RightHand}/triggerPressed");
            _select.AddBinding("<XRController>{LeftHand}/triggerPressed");
            _select.AddBinding("<Mouse>/leftButton");
            _select.Enable();
        }

        void OnDisable()
        {
            _select?.Disable();
        }

        void OnDestroy()
        {
            _select?.Dispose();
            _select = null;
        }

        void Update()
        {
            if (_select == null || !_select.WasPressedThisFrame())
                return;

            Camera camera = Camera.main;
            if (camera == null)
                return;

            Ray ray = new Ray(camera.transform.position, camera.transform.forward);
            if (!Physics.Raycast(ray, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return;

            if (!_asking)
            {
                if (Hits(hit, _tab))
                    Ask();

                return;
            }

            if (Hits(hit, _cancel))
                Close();
            else if (Hits(hit, _confirm))
                Confirm();
        }

        void Ask()
        {
            _asking = true;
            if (_card != null)
                _card.SetActive(true);
        }

        void Close()
        {
            _asking = false;
            if (_card != null)
                _card.SetActive(false);
        }

        void Confirm()
        {
            FairgroundProgressStore.Erase(_progress);
            Close();
        }

        static bool Hits(RaycastHit hit, Transform plate)
        {
            return plate != null && (hit.transform == plate || hit.transform.IsChildOf(plate));
        }
    }
}
