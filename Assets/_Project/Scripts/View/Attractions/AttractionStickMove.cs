using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Thumbstick walk and turn on the rig root. The starter locomotion stack is off
    /// so room-scale head tracking is not pinned to the character controller.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AttractionStickMove : MonoBehaviour
    {
        const float MoveSpeed = 2.2f;
        const float TurnSpeed = 80f;
        const float StickThresholdSqr = 0.04f;
        static bool _snapTurn;
        bool _clicked, _latched;

        Transform _head;
        Transform _confine;
        float _confineRadius;
        float _moveSpeed = MoveSpeed;
        InputAction _move;
        InputAction _turn;

        /// <summary>Keeps stick walking inside a cabin floor, in <paramref name="space"/> local XZ.</summary>
        public void ConfineTo(Transform space, float radius, float speed)
        {
            _confine = space;
            _confineRadius = Mathf.Max(0.2f, radius);
            _moveSpeed = Mathf.Max(0.2f, speed);
        }

        public void ReleaseConfine()
        {
            _confine = null;
            _confineRadius = 0f;
            _moveSpeed = MoveSpeed;
        }

        void Awake()
        {
            Camera camera = GetComponentInChildren<Camera>();
            _head = camera != null ? camera.transform : null;
        }

        void OnEnable()
        {
            _move = new InputAction("AttractionMove", InputActionType.Value);
            _move.AddBinding("<XRController>{LeftHand}/thumbstick");
            _move.Enable();

            _turn = new InputAction("AttractionTurn", InputActionType.Value);
            _turn.AddBinding("<XRController>{RightHand}/thumbstick");
            _turn.Enable();
        }

        void Start()
        {
            // The fairground rig disables this asset on unload. Enable it again after that.
            GetComponent<InputActionManager>()?.EnableInput();
        }

        void OnDisable()
        {
            _move?.Disable();
            _turn?.Disable();
        }

        void OnDestroy()
        {
            _move?.Dispose();
            _turn?.Dispose();
            _move = null;
            _turn = null;
        }

        void Update()
        {
            if (ExitPrompt.BlocksPlay)
                return;
#if UNITY_EDITOR
            if (!AttractionDesktopPlay.IsLiveHeadset())
                return;
#endif
            if (_head == null || _move == null || _turn == null)
                return;

            ApplyMove(_move.ReadValue<Vector2>());
            bool clicked = QuestSelect.StickClicked(false);
            if (clicked && !_clicked) _snapTurn = !_snapTurn;
            _clicked = clicked;
            ApplyTurn(_turn.ReadValue<Vector2>().x);
        }

        void ApplyMove(Vector2 stick)
        {
            if (stick.sqrMagnitude < StickThresholdSqr)
                return;

            Vector3 planar = new Vector3(stick.x, 0f, stick.y);
            if (planar.sqrMagnitude > 1f)
                planar.Normalize();

            Vector3 world = Quaternion.Euler(0f, _head.eulerAngles.y, 0f) * planar;
            Vector3 delta = world * _moveSpeed * Time.deltaTime;
            Vector3 allowed = AttractionLocomotion.Resolve(_head.position, delta, AttractionPhysicsLayers.LocomotionMask);
            transform.position += allowed;
            ClampToConfine();
        }

        void LateUpdate()
        {
            ClampToConfine();
        }

        void ClampToConfine()
        {
            if (_confine == null || _confineRadius <= 0f)
                return;

            Vector3 local = _confine.InverseTransformPoint(transform.position);
            Vector2 planar = new Vector2(local.x, local.z);
            if (planar.sqrMagnitude > _confineRadius * _confineRadius)
                planar = planar.normalized * _confineRadius;

            local.x = planar.x;
            local.z = planar.y;
            local.y = 0f;
            transform.position = _confine.TransformPoint(local);
        }

        internal static float SnapAngle(float x, ref bool latched)
        {
            if (Mathf.Abs(x) < 0.25f) latched = false;
            if (latched || Mathf.Abs(x) < 0.7f) return 0f;
            latched = true;
            return 30f * Mathf.Sign(x);
        }

        void ApplyTurn(float x)
        {
            if (_snapTurn)
            {
                float angle = SnapAngle(x, ref _latched);
                if (angle != 0f) transform.RotateAround(_head.position, Vector3.up, angle);
                return;
            }
            if (x * x < StickThresholdSqr)
                return;

            transform.RotateAround(_head.position, Vector3.up, x * TurnSpeed * Time.deltaTime);
        }
    }
}
