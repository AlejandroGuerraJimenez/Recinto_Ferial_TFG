using Fairground.View.Attractions;
using Fairground.ViewModel;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View
{
    /// <summary>
    /// Asks before leaving an attraction or closing the app. Salir confirms. No dismisses.
    /// </summary>
    public sealed class ExitPrompt : MonoBehaviour
    {
        const float Distance = 1.25f;
        const float Reach = 3f;

        enum Kind
        {
            None,
            Leave,
            Quit,
        }

        static ExitPrompt _instance;

        Kind _kind = Kind.None;
        FairgroundVisitState _visit;
        TextMeshPro _question;
        Transform _confirm;
        Transform _cancel;
        Vector3 _confirmScale;
        Vector3 _cancelScale;
        InputAction _select;
        Vector3 _offset;
        int _shownFrame;
        bool _cancelHeld;

        public static bool IsOpen => _instance != null && _instance.isActiveAndEnabled;
        static int _closedFrame = -1;
        static bool _rearm;
        public static bool BlocksPlay
        {
            get
            {
                if (IsOpen || AttractionExitButton.IsAsking || Time.frameCount == _closedFrame) return true;
                if (_rearm) _rearm = ButtonHeld();
                return _rearm;
            }
        }

        static bool ButtonHeld() => QuestSelect.TriggerHeld(true) || QuestSelect.TriggerHeld(false)
            || QuestSelect.SecondaryHeld(true) || QuestSelect.MenuHeld(false);

        public static void ToggleLeave(FairgroundVisitState visit)
        {
            ExitPrompt prompt = Ensure();
            if (prompt.isActiveAndEnabled && prompt._kind == Kind.Leave)
            {
                prompt.Close();
                return;
            }

            if (!prompt.isActiveAndEnabled)
                prompt.Show(Kind.Leave, visit);
        }

        public static void ToggleQuit()
        {
            ExitPrompt prompt = Ensure();
            if (prompt.isActiveAndEnabled && prompt._kind == Kind.Quit)
            {
                prompt.Close();
                return;
            }

            if (prompt.isActiveAndEnabled && prompt._kind == Kind.Leave)
                return;

            prompt.Show(Kind.Quit, null);
        }

        static ExitPrompt Ensure()
        {
            if (_instance != null)
                return _instance;

            var root = new GameObject(nameof(ExitPrompt));
            DontDestroyOnLoad(root);
            _instance = root.AddComponent<ExitPrompt>();
            return _instance;
        }

        void Awake()
        {
            Build();
            _select = new InputAction("ExitPromptSelect", InputActionType.Button);
            QuestSelect.AddTriggerBindings(_select);
            _select.AddBinding("<Mouse>/leftButton");
            _select.AddBinding("<Keyboard>/enter");
            _select.Enable();
            gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            _select?.Dispose();
            if (_instance == this)
                _instance = null;
        }

        void Update()
        {
            Camera camera = Camera.main;
            if (camera == null)
                return;

            // Follow cabin translation, but keep the opening orientation so gaze can reach both buttons.
            if (_offset == Vector3.zero)
                Place(camera);
            transform.position = camera.transform.position + _offset;
            bool cancel = QuestSelect.SecondaryHeld(true) || QuestSelect.MenuHeld(false);
            if ((cancel && !_cancelHeld) || Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                Close();
                return;
            }
            _cancelHeld = cancel;
            bool confirmAimed = QuestUiAim.HitsAny(_confirm, Reach);
            bool cancelAimed = QuestUiAim.HitsAny(_cancel, Reach);
            Paint(_confirm, _confirmScale, confirmAimed);
            Paint(_cancel, _cancelScale, cancelAimed);

            if (_shownFrame == Time.frameCount || !QuestSelect.WasPressed(_select))
                return;

            if (cancelAimed)
                Close();
            else if (confirmAimed || KeyboardConfirmed())
                Confirm();
        }

        void Show(Kind kind, FairgroundVisitState visit)
        {
            _kind = kind;
            _visit = visit;
            if (_question != null)
            {
                _question.text = kind == Kind.Quit
                    ? "¿Salir del juego?"
                    : "¿Salir de la atracción?";
            }

            _shownFrame = Time.frameCount;
            _cancelHeld = QuestSelect.SecondaryHeld(true) || QuestSelect.MenuHeld(false);
            _offset = Vector3.zero;
            if (Camera.main != null)
                Place(Camera.main);
            gameObject.SetActive(true);
        }

        void Close()
        {
            _closedFrame = Time.frameCount;
            _rearm = ButtonHeld();
            _kind = Kind.None;
            _visit = null;
            gameObject.SetActive(false);
        }

        void Confirm()
        {
            Kind kind = _kind;
            FairgroundVisitState visit = _visit;
            Close();
            if (kind == Kind.Leave)
                AttractionExit.ReturnToFairground(visit);
            else if (kind == Kind.Quit)
                HeadsetQuit.Quit();
        }

        static bool KeyboardConfirmed()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.enterKey.wasPressedThisFrame;
        }

        void Place(Camera camera)
        {
            Transform eyes = camera.transform;
            Vector3 forward = eyes.forward;
            if (forward.sqrMagnitude < 0.0001f)
                return;

            _offset = forward * Distance;
            transform.SetPositionAndRotation(
                eyes.position + _offset,
                Quaternion.LookRotation(forward, eyes.up));
        }

        void Build()
        {
            HudSignPanel.Create(transform, HudSignPanel.ConfirmSize, "Board", false);
            _question = HudSignPanel.Caption(
                transform,
                "¿Salir?",
                new Vector2(1.05f, 0.22f),
                0.06f,
                0.16f,
                Color.white,
                new Vector3(0f, 0.16f, 0f));
            _confirm = Button("Confirm", new Vector3(-0.28f, -0.14f, 0f), "Salir");
            _cancel = Button("Cancel", new Vector3(0.28f, -0.14f, 0f), "No");
            _confirmScale = _confirm.localScale;
            _cancelScale = _cancel.localScale;
        }

        static Transform Button(Transform parent, string name, Vector3 localPosition, string caption)
        {
            Transform button = HudSignPanel.CreateButton(parent, HudSignPanel.ButtonSize, name);
            button.localPosition = localPosition;
            HudSignPanel.CaptionOnSign(button, caption, 0.055f, 0.12f);
            return button;
        }

        Transform Button(string name, Vector3 localPosition, string caption)
        {
            return Button(transform, name, localPosition, caption);
        }

        static void Paint(Transform button, Vector3 rest, bool aimed)
        {
            if (button == null)
                return;

            button.localScale = aimed ? rest * 1.08f : rest;
            HudSignPanel.SetAimed(button, aimed);
        }
    }
}
