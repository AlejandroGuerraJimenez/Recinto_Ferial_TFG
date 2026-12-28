using Fairground.ViewModel;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Exit panel that floats one meter to the player's left, like a Meta window.
    /// The player can grab it (see <see cref="MovablePanel"/>) and carry it around the stage.
    /// Aiming it and pressing the trigger (or clicking it) asks before leaving.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AttractionExitButton : MonoBehaviour
    {
        const float ReachMeters = 24f;
        const float LeftSide = -1f;

        Transform _rig;
        Transform _sign;
        Vector3 _signScale;
        MovablePanel _mover;
        bool _placed;
        InputAction _select;

        public static void Attach(GameObject xrOrigin)
        {
            if (xrOrigin == null)
                return;

            var root = new GameObject("ExitButton");
            root.transform.SetParent(xrOrigin.transform, false);
            var button = root.AddComponent<AttractionExitButton>();
            button._rig = xrOrigin.transform;
        }

        /// <summary>Keeps Salir inside the cabin after the rider boards.</summary>
        public static void FollowCabin(Transform cabin)
        {
            if (cabin == null)
                return;

            AttractionExitButton exit = Object.FindAnyObjectByType<AttractionExitButton>();
            if (exit == null)
                return;

            Camera camera = Camera.main;
            if (camera == null)
                return;

            exit._rig = cabin;
            exit._mover = MovablePanel.PlaceBeside(exit.gameObject, cabin, camera, LeftSide, 0.55f);
            if (exit._sign != null)
                exit._mover.Bind(exit._sign);
            exit.transform.SetParent(cabin, true);
            exit._mover.Recenter(camera);
            exit._placed = true;
        }

        void OnEnable()
        {
            if (_select != null)
            {
                _select.Enable();
                return;
            }
            _select = new InputAction("ExitSign", InputActionType.Button);
            QuestSelect.AddTriggerBindings(_select);
            _select.AddBinding("<Mouse>/leftButton");
            _select.AddBinding("<Keyboard>/enter");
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

        void LateUpdate()
        {
            if (!_placed && !TryPlace())
                return;

            Camera camera = Headset();
            if (camera == null || _sign == null)
                return;

            bool dragging = _mover != null && _mover.Dragging;
            bool aimed = dragging || QuestUiAim.Hits(_sign, ReachMeters);
            _sign.localScale = aimed ? _signScale * 1.08f : _signScale;
            HudSignPanel.SetAimed(_sign, aimed);
            if (dragging || !aimed || ExitPrompt.BlocksPlay || !QuestSelect.WasPressed(_select))
                return;

            FairgroundVisit.TryReceive(out FairgroundVisitState visit);
            ExitPrompt.ToggleLeave(visit);
            FairFeedback.Play(FairCue.Click, 0.1f);
        }

        bool TryPlace()
        {
            AttractionSpawnAlign align = _rig != null ? _rig.GetComponent<AttractionSpawnAlign>() : null;
            if (align != null && align.enabled)
                return false;

            Camera camera = Headset();
            if (camera == null || _rig == null)
                return false;

            _mover = MovablePanel.PlaceBeside(gameObject, _rig, camera, LeftSide);
            Build();
            _mover.Bind(_sign);
            _placed = true;
            return true;
        }

        void Build()
        {
            _sign = HudSignPanel.Create(transform, new Vector2(0.78f, 0.42f));
            _signScale = _sign.localScale;

            var label = new GameObject("Label");
            label.transform.SetParent(transform, false);
            label.transform.localPosition = new Vector3(0f, 0f, -0.04f);
            var text = label.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.text = "Salir";
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.rectTransform.sizeDelta = new Vector2(0.56f, 0.26f);
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.08f;
            text.fontSizeMax = 1.6f;
        }

        static Camera Headset()
        {
            return Camera.main;
        }
    }
}
