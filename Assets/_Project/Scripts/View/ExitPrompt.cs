using Fairground.View.Attractions;
using Fairground.View.Attractions.Rendering;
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
                if (IsOpen || Time.frameCount == _closedFrame) return true;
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
            if (_confirm != null)
                _confirm.localScale = confirmAimed ? _confirmScale * 1.08f : _confirmScale;
            if (_cancel != null)
                _cancel.localScale = cancelAimed ? _cancelScale * 1.08f : _cancelScale;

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
                Quaternion.LookRotation(-forward, eyes.up));
        }

        void Build()
        {
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Board";
            board.transform.SetParent(transform, false);
            board.transform.localPosition = new Vector3(0f, 0.02f, -0.02f);
            board.transform.localScale = new Vector3(1.35f, 0.72f, 0.03f);
            RemoveCollider(board);
            PrimitiveMaterialApplier.Apply(board, new Color(0.08f, 0.1f, 0.16f, 1f));

            _question = Label("Question", new Vector3(0f, 0.18f, 0.02f), new Vector2(1.2f, 0.28f), "¿Salir?");
            _confirm = Button(transform, "Confirm", new Vector3(-0.32f, -0.12f, 0.02f), new Color(0.18f, 0.55f, 0.28f, 1f));
            _cancel = Button(transform, "Cancel", new Vector3(0.32f, -0.12f, 0.02f), new Color(0.62f, 0.18f, 0.18f, 1f));
            _confirmScale = _confirm.localScale;
            _cancelScale = _cancel.localScale;
            Label("ConfirmLabel", new Vector3(-0.32f, -0.12f, 0.06f), new Vector2(0.46f, 0.2f), "Salir");
            Label("CancelLabel", new Vector3(0.32f, -0.12f, 0.06f), new Vector2(0.46f, 0.2f), "No");
        }

        static Transform Button(Transform parent, string name, Vector3 localPosition, Color color)
        {
            var button = GameObject.CreatePrimitive(PrimitiveType.Cube);
            button.name = name;
            button.transform.SetParent(parent, false);
            button.transform.localPosition = localPosition;
            button.transform.localScale = new Vector3(0.48f, 0.2f, 0.04f);
            PrimitiveMaterialApplier.Apply(button, color);
            return button.transform;
        }

        TextMeshPro Label(string name, Vector3 localPosition, Vector2 size, string value)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPosition;
            // The panel's +Z points at the headset. Glyphs on that face read mirrored, so yaw them.
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var text = go.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.text = value;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.rectTransform.sizeDelta = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.4f;
            text.fontSizeMax = 2.4f;
            return text;
        }

        static void RemoveCollider(GameObject target)
        {
            Collider collider = target.GetComponent<Collider>();
            if (collider == null)
                return;

            if (Application.isPlaying)
                Destroy(collider);
            else
                DestroyImmediate(collider);
        }
    }
}
