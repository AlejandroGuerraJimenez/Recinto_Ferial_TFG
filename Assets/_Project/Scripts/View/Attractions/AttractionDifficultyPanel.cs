using Fairground.Core.Attractions;
using Fairground.ViewModel;
using Fairground.ViewModel.Attractions;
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
        (AttractionId, AttractionDifficulty, bool, bool, int, bool)? _painted;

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
            if (_select != null)
            {
                _select.Enable();
                return;
            }
            _select = new InputAction("DifficultySign", InputActionType.Button);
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
            bool roundOpen = _visit != null && _visit.RoundOpen;
            ReadMode();
            Paint();

            if (dragging || !aimed || ExitPrompt.BlocksPlay || roundOpen || !QuestSelect.WasPressed(_select))
                return;

            AttractionDifficulty next = _mode == AttractionDifficulty.Hard
                ? AttractionDifficulty.Easy
                : AttractionDifficulty.Hard;
            if (next == AttractionDifficulty.Hard && !HardOpen())
            {
                FairFeedback.Play(FairCue.Click, 0.08f);
                if (_label != null)
                    _label.text = AttractionBrief.Panel(
                        _visit != null ? _visit.PendingAttraction : AttractionId.None,
                        _mode,
                        false,
                        false,
                        0) + "\nGana en fácil para desbloquear";
                _painted = null;
                return;
            }

            _mode = next;
            FairFeedback.Play(FairCue.Click, 0.1f);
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
            if (_visit == null && !FairgroundVisit.TryReceive(out _visit))
                return;

            if (_visit == null)
                return;

            var selected = _visit.RoundOpen ? _visit.LockedDifficulty : _visit.PendingDifficulty;
            if (selected == AttractionDifficulty.Hard && HardOpen())
                _mode = AttractionDifficulty.Hard;
        }

        void Build()
        {
            _sign = HudSignPanel.Create(transform, HudSignPanel.StageSize);
            _signScale = _sign.localScale;
            _label = HudSignPanel.Caption(
                transform,
                "",
                new Vector2(HudSignPanel.StageSize.x * 0.86f, HudSignPanel.StageSize.y * 0.80f),
                0.06f,
                0.16f);
            Paint();
        }

        void Paint()
        {
            if (_label == null)
                return;

            AttractionId attraction = _visit != null ? _visit.PendingAttraction : AttractionId.None;
            bool hasRecord = false;
            int record = 0;
            if (_visit != null)
                hasRecord = _visit.Progress.TryGetRecord(attraction, _mode, out record);

            bool hard = HardOpen(), playing = _visit != null && _visit.RoundOpen;
            var state = (attraction, _mode, hard, hasRecord, record, playing);
            if (_painted == state) return;
            _painted = state;
            string text = AttractionBrief.Panel(attraction, _mode, hard, hasRecord, record);
            if (attraction == AttractionId.DuckFishing && !playing)
                text += !hard ? "\nPesca los 6 para desbloquear Difícil"
                    : _mode == AttractionDifficulty.Easy ? "\nPulsa aquí para Difícil · 30 s"
                    : "\nDifícil · 30 s · velocidad ×1,5";
            if (playing)
                text += "\nEn juego";
            _label.text = text;
        }

        static Camera Headset()
        {
            return QuestUiAim.MainCamera;
        }
    }
}
