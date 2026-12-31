using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Makes a stage sign behave like a Meta system window. It appears about a meter to one
    /// side of the player, and the player can grab it and carry it anywhere on the stage.
    /// Hold the grip of a controller while pointing at the sign, or hold the right mouse
    /// button while looking at it. The sign keeps its distance, stays upright and turns its
    /// face toward the player. Trigger clicks still belong to the sign's own script.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MovablePanel : MonoBehaviour
    {
        public const float SideMeters = 1f;

        const float ReachMeters = 24f;
        const float MinHeadDistanceMeters = 0.35f;
        const float MinHeightAboveFloorMeters = 0.3f;
        const float DropBelowEyesMeters = 0.1f;

        enum Source
        {
            None,
            LeftHand,
            RightHand,
            Gaze,
        }

        Transform _rig;
        Transform _sign;
        Transform _leftHand;
        Transform _rightHand;
        bool _handsSearched;
        InputAction _gripLeft;
        InputAction _gripRight;
        InputAction _gripGaze;
        bool _prevGripLeft;
        bool _prevGripRight;
        float _side, _distance;
        internal float VerticalOffset { get; set; }
        bool _recenterHeld;

        Source _source = Source.None;
        float _grabDistance;
        Vector3 _grabOffset;

        /// <summary>True while the player carries the sign. Clicks should be ignored then.</summary>
        public bool Dragging => _source != Source.None;

        /// <summary>
        /// Adds the mover to <paramref name="root"/>, puts the root <see cref="SideMeters"/> beside the
        /// head (side -1 is the player's left, +1 the right) and turns it toward the player.
        /// </summary>
        public static MovablePanel PlaceBeside(GameObject root, Transform rig, Camera head, float side)
        {
            return PlaceBeside(root, rig, head, side, SideMeters);
        }

        public static MovablePanel PlaceBeside(GameObject root, Transform rig, Camera head, float side, float distance)
        {
            MovablePanel panel = root.GetComponent<MovablePanel>();
            if (panel == null)
                panel = root.AddComponent<MovablePanel>();

            panel._rig = rig;
            panel._side = side;
            panel._distance = distance;
            panel.transform.SetParent(null, true);

            Vector3 forward = Flat(head.transform.forward);
            if (forward.sqrMagnitude < 0.0001f)
                forward = rig != null ? Flat(rig.forward) : Vector3.forward;
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.forward;
            forward.Normalize();

            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 sideDirection = right * Mathf.Sign(side);
            Vector3 position = head.transform.position + sideDirection * Mathf.Max(0.25f, distance);
            position.y = head.transform.position.y - DropBelowEyesMeters;

            // The sign reads from its -Z side, so +Z points away from the player.
            panel.transform.SetPositionAndRotation(position, Quaternion.LookRotation(sideDirection, Vector3.up));
            return panel;
        }

        /// <summary>The sign object that carries the collider the player points at.</summary>
        public void Bind(Transform sign)
        {
            _sign = sign;
        }

        void OnEnable()
        {
            _gripLeft = Grip("PanelGripLeft", "<XRController>{LeftHand}/gripPressed");
            _gripRight = Grip("PanelGripRight", "<XRController>{RightHand}/gripPressed");
            _gripGaze = Grip("PanelGripGaze", "<Mouse>/rightButton");
        }

        void OnDisable()
        {
            _source = Source.None;
            Dispose(ref _gripLeft);
            Dispose(ref _gripRight);
            Dispose(ref _gripGaze);
        }

        void LateUpdate()
        {
            if (_sign == null)
                return;

            Camera head = Camera.main;
            if (head == null)
            {
                _source = Source.None;
                return;
            }

            bool recenter = QuestSelect.StickClicked(true);
            bool pressed = recenter && !_recenterHeld;
            _recenterHeld = recenter;
            if (ExitPrompt.BlocksPlay)
            {
                _source = Source.None;
                return;
            }

            if (pressed)
            {
                _source = Source.None;
                Recenter(head);
                return;
            }

            if (_source == Source.None)
            {
                TryGrab(head);
                return;
            }

            if (!Held(_source))
            {
                _source = Source.None;
                return;
            }

            Follow(head);
        }

        internal void Recenter(Camera head)
        {
            // Preserve a moving parent, such as a Ferris wheel cabin.
            Vector3 forward = Flat(head.transform.forward);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            Vector3 direction = Quaternion.AngleAxis(38f * Mathf.Sign(_side), Vector3.up) * forward.normalized;
            transform.SetPositionAndRotation(head.transform.position + direction * _distance
                + Vector3.up * (VerticalOffset - DropBelowEyesMeters), Quaternion.LookRotation(direction, Vector3.up));
        }

        void TryGrab(Camera head)
        {
            bool left = QuestSelect.GripHeld(false);
            bool right = QuestSelect.GripHeld(true);
            bool leftPressed = (_gripLeft != null && _gripLeft.WasPressedThisFrame()) || (left && !_prevGripLeft);
            bool rightPressed = (_gripRight != null && _gripRight.WasPressedThisFrame()) || (right && !_prevGripRight);
            _prevGripLeft = left;
            _prevGripRight = right;
            if (leftPressed && TryGrabWith(Source.LeftHand, head))
                return;
            if (rightPressed && TryGrabWith(Source.RightHand, head))
                return;
            if (_gripGaze.WasPressedThisFrame())
                TryGrabWith(Source.Gaze, head);
        }

        bool TryGrabWith(Source source, Camera head)
        {
            Ray ray = RayFor(source, head);
            if (!Physics.Raycast(ray, out RaycastHit hit, ReachMeters, AttractionPhysicsLayers.PanelRayMask, QueryTriggerInteraction.Ignore))
                return false;

            if (hit.transform != _sign && !hit.transform.IsChildOf(_sign))
                return false;

            _source = source;
            _grabDistance = hit.distance;
            _grabOffset = transform.position - ray.GetPoint(_grabDistance);
            return true;
        }

        void Follow(Camera head)
        {
            Ray ray = RayFor(_source, head);
            Vector3 target = ray.GetPoint(_grabDistance) + _grabOffset;

            Vector3 headPosition = head.transform.position;
            Vector3 away = Flat(target - headPosition);
            if (away.sqrMagnitude < MinHeadDistanceMeters * MinHeadDistanceMeters)
            {
                Vector3 push = away.sqrMagnitude > 0.0001f ? away.normalized : Flat(head.transform.forward).normalized;
                if (push.sqrMagnitude < 0.0001f)
                    push = Vector3.forward;
                away = push * MinHeadDistanceMeters;
                target.x = headPosition.x + away.x;
                target.z = headPosition.z + away.z;
            }

            float floor = (_rig != null ? _rig.position.y : 0f) + MinHeightAboveFloorMeters;
            if (target.y < floor)
                target.y = floor;

            transform.SetPositionAndRotation(target, Quaternion.LookRotation(away.normalized, Vector3.up));
        }

        Ray RayFor(Source source, Camera head)
        {
            Transform hand = null;
            if (source == Source.LeftHand)
                hand = Hand(true);
            else if (source == Source.RightHand)
                hand = Hand(false);

            return hand != null
                ? new Ray(hand.position, hand.forward)
                : new Ray(head.transform.position, head.transform.forward);
        }

        InputAction ActionFor(Source source)
        {
            switch (source)
            {
                case Source.LeftHand:
                    return _gripLeft;
                case Source.RightHand:
                    return _gripRight;
                default:
                    return _gripGaze;
            }
        }

        bool Held(Source source)
        {
            if (source == Source.LeftHand)
                return QuestSelect.GripHeld(false) || (_gripLeft != null && _gripLeft.IsPressed());
            if (source == Source.RightHand)
                return QuestSelect.GripHeld(true) || (_gripRight != null && _gripRight.IsPressed());

            InputAction action = ActionFor(source);
            return action != null && action.IsPressed();
        }

        Transform Hand(bool left)
        {
            if (!_handsSearched && _rig != null)
            {
                _handsSearched = true;
                // Parents come first, so nested pieces ("Left Controller Visual") are skipped.
                foreach (Transform t in _rig.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name;
                    if (_leftHand == null && (n.Contains("Left Controller") || n.Contains("LeftHand") || n.Contains("Left Hand")))
                        _leftHand = t;
                    else if (_rightHand == null && (n.Contains("Right Controller") || n.Contains("RightHand") || n.Contains("Right Hand")))
                        _rightHand = t;
                }
            }

            return left ? _leftHand : _rightHand;
        }

        static InputAction Grip(string name, string binding)
        {
            var action = new InputAction(name, InputActionType.Button);
            action.AddBinding(binding);
            action.Enable();
            return action;
        }

        static void Dispose(ref InputAction action)
        {
            if (action == null)
                return;

            action.Disable();
            action.Dispose();
            action = null;
        }

        static Vector3 Flat(Vector3 direction)
        {
            direction.y = 0f;
            return direction;
        }
    }
}
