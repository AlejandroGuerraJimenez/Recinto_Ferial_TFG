using Fairground.ViewModel;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Exit panel that floats one meter to the player's left, like a Meta window.
    /// The player can grab it (see <see cref="MovablePanel"/>) and carry it around the stage.
    /// Aiming Salir asks on the same panel: Salir confirms, Cancelar dismisses.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AttractionExitButton : MonoBehaviour
    {
        const float ReachMeters = 24f;
        const float LeftSide = -1f;
        static readonly Vector2 IdleSize = new Vector2(0.50f, 0.24f);
        static readonly Vector2 AskSize = new Vector2(0.72f, 0.40f);

        static AttractionExitButton _live;

        Transform _rig;
        Transform _sign;
        Vector3 _signScale;
        MovablePanel _mover;
        bool _placed;
        bool _asking;
        InputAction _select;
        TextMeshPro _idleLabel;
        TextMeshPro _hint;
        TextMeshPro _question;
        Transform _confirm;
        Transform _cancel;
        Vector3 _confirmScale;
        Vector3 _cancelScale;
        FairgroundVisitState _visit;
        bool _cancelHeld;

        public static bool IsAsking => _live != null && _live._asking;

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
            _live = this;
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
            if (_live == this)
                _live = null;
            _select?.Disable();
        }

        void OnDestroy()
        {
            if (_live == this)
                _live = null;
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
            if (_asking)
            {
                TickAsk(dragging);
                return;
            }

            bool aimed = dragging || QuestUiAim.Hits(_sign, ReachMeters);
            _sign.localScale = aimed ? _signScale * 1.08f : _signScale;
            HudSignPanel.SetAimed(_sign, aimed);
            if (dragging || !aimed || ExitPrompt.BlocksPlay || !QuestSelect.WasPressed(_select))
                return;

            FairgroundVisit.TryReceive(out _visit);
            Ask();
            FairFeedback.Play(FairCue.Click, 0.1f);
        }

        void TickAsk(bool dragging)
        {
            bool cancel = QuestSelect.SecondaryHeld(true) || QuestSelect.MenuHeld(false);
            if ((cancel && !_cancelHeld) || Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                Dismiss();
                return;
            }

            _cancelHeld = cancel;
            bool confirmAimed = QuestUiAim.HitsAny(_confirm, ReachMeters);
            bool cancelAimed = QuestUiAim.HitsAny(_cancel, ReachMeters);
            Paint(_confirm, _confirmScale, confirmAimed);
            Paint(_cancel, _cancelScale, cancelAimed);
            if (dragging || !QuestSelect.WasPressed(_select))
                return;

            if (cancelAimed)
            {
                Dismiss();
                FairFeedback.Play(FairCue.Click, 0.1f);
                return;
            }

            if (!confirmAimed)
                return;

            FairgroundVisitState visit = _visit;
            Dismiss();
            AttractionExit.ReturnToFairground(visit);
            FairFeedback.Play(FairCue.Click, 0.1f);
        }

        void Ask()
        {
            _asking = true;
            _cancelHeld = QuestSelect.SecondaryHeld(true) || QuestSelect.MenuHeld(false);
            SetIdleVisible(false);
            SetAskVisible(true);
            Resize(AskSize);
        }

        void Dismiss()
        {
            _asking = false;
            _visit = null;
            SetAskVisible(false);
            SetIdleVisible(true);
            Resize(IdleSize);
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
            _sign = HudSignPanel.Create(transform, IdleSize);
            _signScale = _sign.localScale;
            _idleLabel = HudSignPanel.Caption(
                transform,
                "Salir",
                new Vector2(IdleSize.x * 0.78f, IdleSize.y * 0.62f),
                0.08f,
                0.16f);
            _hint = HudSignPanel.Caption(
                transform,
                "Grip para mover",
                new Vector2(IdleSize.x * 0.82f, 0.07f),
                0.028f,
                0.05f,
                new Color(0.75f, 0.88f, 0.95f, 1f),
                new Vector3(0f, -0.07f, 0f));
            _question = HudSignPanel.Caption(
                transform,
                "¿Salir de la atracción?",
                new Vector2(AskSize.x * 0.86f, 0.12f),
                0.05f,
                0.10f,
                Color.white,
                new Vector3(0f, 0.10f, 0f));
            _confirm = Button("Confirm", new Vector3(-0.16f, -0.10f, 0f), "Salir");
            _cancel = Button("Cancel", new Vector3(0.16f, -0.10f, 0f), "Cancelar");
            _confirmScale = _confirm.localScale;
            _cancelScale = _cancel.localScale;
            SetAskVisible(false);
        }

        Transform Button(string name, Vector3 localPosition, string caption)
        {
            Transform button = HudSignPanel.CreateButton(transform, new Vector2(0.26f, 0.11f), name);
            button.localPosition = localPosition;
            HudSignPanel.CaptionOnSign(button, caption, 0.045f, 0.085f);
            return button;
        }

        void Resize(Vector2 size)
        {
            if (_sign == null)
                return;

            _sign.localScale = new Vector3(size.x, size.y, 1f);
            _signScale = _sign.localScale;
        }

        void SetIdleVisible(bool visible)
        {
            if (_idleLabel != null)
                _idleLabel.gameObject.SetActive(visible);
            if (_hint != null)
                _hint.gameObject.SetActive(visible);
        }

        void SetAskVisible(bool visible)
        {
            if (_question != null)
                _question.gameObject.SetActive(visible);
            if (_confirm != null)
                _confirm.gameObject.SetActive(visible);
            if (_cancel != null)
                _cancel.gameObject.SetActive(visible);
        }

        static void Paint(Transform button, Vector3 rest, bool aimed)
        {
            if (button == null)
                return;

            button.localScale = aimed ? rest * 1.08f : rest;
            HudSignPanel.SetAimed(button, aimed);
        }

        static Camera Headset()
        {
            return Camera.main;
        }
    }
}
