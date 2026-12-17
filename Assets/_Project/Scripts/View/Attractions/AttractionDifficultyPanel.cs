using Fairground.Core.Attractions;
using Fairground.ViewModel;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Mode panel that floats one meter to the player's right, like a Meta window.
    /// The player can grab it (see <see cref="MovablePanel"/>) and carry it around the stage.
    /// Aiming it and pressing the trigger flips easy and hard.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AttractionDifficultyPanel : MonoBehaviour
    {
        const float ReachMeters = 24f;
        const float RightSide = 1f;

        Transform _rig;
        Transform _sign;
        Vector3 _signScale;
        TextMeshPro _label;
        FairgroundVisitState _visit;
        AttractionDifficulty _mode = AttractionDifficulty.Easy;
        MovablePanel _mover;
        bool _placed;
        InputAction _select;

        public static void Attach(GameObject xrOrigin)
        {
            if (xrOrigin == null)
                return;

            var root = new GameObject("DifficultyPanel");
            root.transform.SetParent(xrOrigin.transform, false);
            var panel = root.AddComponent<AttractionDifficultyPanel>();
            panel._rig = xrOrigin.transform;
        }

        void OnEnable()
        {
            _select = new InputAction("DifficultySign", InputActionType.Button);
            _select.AddBinding("<XRController>{RightHand}/triggerPressed");
            _select.AddBinding("<XRController>{LeftHand}/triggerPressed");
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
            bool aimed = dragging || LooksAt(camera, _sign);
            _sign.localScale = aimed ? _signScale * 1.08f : _signScale;
            HudSignPanel.SetAimed(_sign, aimed);
            if (dragging || !aimed || ExitPrompt.IsOpen || _select == null || !_select.WasPressedThisFrame())
                return;

            AttractionDifficulty next = _mode == AttractionDifficulty.Hard
                ? AttractionDifficulty.Easy
                : AttractionDifficulty.Hard;
            if (next == AttractionDifficulty.Hard && !HardOpen())
                return;

            _mode = next;
            _visit?.SetDifficulty(_mode);
            Paint();
        }

        bool HardOpen()
        {
            if (_visit == null || _visit.PendingAttraction == AttractionId.None)
                return false;

            return _visit.Progress.IsHardUnlocked(_visit.PendingAttraction);
        }

        bool TryPlace()
        {
            AttractionSpawnAlign align = _rig != null ? _rig.GetComponent<AttractionSpawnAlign>() : null;
            if (align != null && align.enabled)
                return false;

            Camera camera = Headset();
            if (camera == null || _rig == null)
                return false;

            _mover = MovablePanel.PlaceBeside(gameObject, _rig, camera, RightSide);
            ReadMode();
            Build();
            _mover.Bind(_sign);
            _placed = true;
            return true;
        }

        void ReadMode()
        {
            _mode = AttractionDifficulty.Easy;
            if (!FairgroundVisit.TryReceive(out _visit) || _visit == null)
                return;

            if (_visit.PendingDifficulty == AttractionDifficulty.Hard && HardOpen())
                _mode = AttractionDifficulty.Hard;
        }

        void Build()
        {
            _sign = HudSignPanel.Create(transform, new Vector2(0.9f, 0.52f));
            _signScale = _sign.localScale;

            var label = new GameObject("Label");
            label.transform.SetParent(transform, false);
            label.transform.localPosition = new Vector3(0f, 0f, -0.04f);
            _label = label.AddComponent<TextMeshPro>();
            _label.font = TmpFontResolver.Font();
            _label.alignment = TextAlignmentOptions.Center;
            _label.color = Color.white;
            _label.rectTransform.sizeDelta = new Vector2(0.78f, 0.4f);
            _label.enableAutoSizing = true;
            _label.fontSizeMin = 0.08f;
            _label.fontSizeMax = 1.4f;
            Paint();
        }

        void Paint()
        {
            if (_label == null)
                return;

            if (_mode == AttractionDifficulty.Hard)
            {
                _label.text = "Difícil";
                return;
            }

            _label.text = HardOpen() ? "Fácil" : "Fácil\nGana en fácil";
        }

        static Camera Headset()
        {
            return Camera.main;
        }

        static bool LooksAt(Camera camera, Transform sign)
        {
            Ray ray = new Ray(camera.transform.position, camera.transform.forward);
            if (!Physics.Raycast(ray, out RaycastHit hit, ReachMeters, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;

            return hit.transform == sign || hit.transform.IsChildOf(sign);
        }
    }
}
