using Fairground.View.Attractions.FerrisWheel.Factories;
using Fairground.View.Attractions.Rendering;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View.Attractions.FerrisWheel
{
    /// <summary>
    /// Ticket booth on the spawn side of the platform (<c>Blender/TicketBooth</c>). Yes seats the player in the pod that is at the bottom.
    /// </summary>
    public sealed class FerrisWheelTicketBooth : MonoBehaviour
    {
        public const string RiderAnchorName = "RiderAnchor";

        /// <summary>Child of every pod: where a rider's feet go.</summary>
        public const string SeatName = "Seat";

        const float ReachMeters = FerrisWheelSiteLayout.TicketReachMeters;

        FerrisWheelRigView _rig;
        GameObject _xrOrigin;
        Transform _yes;
        Transform _no;
        TextMeshPro _question;
        bool _boarded;
        bool _prevA, _prevLeft;
        InputAction _select;

        public static void Place(Transform axis, FerrisWheelRigView rig, GameObject xrOrigin)
        {
            if (axis == null || rig == null)
                return;

            float floorY = -FerrisWheelSiteLayout.FootBelowHubMeters;
            var root = new GameObject("TicketBooth");
            root.transform.SetParent(axis, false);
            root.transform.localPosition = new Vector3(0f, floorY, FerrisWheelSiteLayout.PlayerLocalZ + TicketBoothLayout.DistanceFromSpawn);
            root.transform.localRotation = Quaternion.identity;
            BlenderLighting.AddStageLamps(root.transform, BlenderLighting.TicketBooth);

            var paint = new FerrisWheelPaint();
            FerrisWheelParts.Spawn(root.transform, TicketBoothLayout.ModelFolder, "Taquilla", "Booth", Vector3.zero, paint);
            Transform hologram = FerrisWheelParts.Spawn(
                root.transform, TicketBoothLayout.ModelFolder, "Hologram", "Hologram", TicketBoothLayout.HologramLocal, paint);
            if (hologram != null)
                hologram.gameObject.AddComponent<HologramSpinView>();

            Transform yes = BuildPad(root.transform, "TicketYes", TicketBoothLayout.PadYesLocal, new Color(0.18f, 0.62f, 0.30f, 1f));
            Transform no = BuildPad(root.transform, "TicketNo", TicketBoothLayout.PadNoLocal, new Color(0.78f, 0.16f, 0.16f, 1f));
            Vector3 label = new Vector3(0f, 0f, -0.045f);
            BuildLabel(root.transform, "YesLabel", TicketBoothLayout.PadYesLocal + label, new Vector2(0.5f, 0.26f), "Sí", Color.white);
            BuildLabel(root.transform, "NoLabel", TicketBoothLayout.PadNoLocal + label, new Vector2(0.5f, 0.26f), "No", Color.white);
            TextMeshPro question = BuildLabel(
                root.transform, "Question", TicketBoothLayout.MarqueeLocal, TicketBoothLayout.MarqueeSize, "¿Subir a la noria?", new Color(0.6f, 0.95f, 1f, 1f));
            BuildLabel(
                root.transform, "Hint", TicketBoothLayout.HintLocal, TicketBoothLayout.HintSize,
                Application.isMobilePlatform || AttractionDesktopPlay.IsLiveHeadset() ? "Apunta a Sí y pulsa el gatillo o A" : "Teclado: Y / N",
                new Color(1f, 0.82f, 0.45f, 1f));

            root.AddComponent<FerrisWheelNeonView>().Configure(paint);
            var booth = root.AddComponent<FerrisWheelTicketBooth>();
            booth.Configure(rig, xrOrigin, yes, no, question);
        }
        void Configure(FerrisWheelRigView rig, GameObject xrOrigin, Transform yes, Transform no, TextMeshPro question)
        {
            _rig = rig;
            _xrOrigin = xrOrigin;
            _yes = yes;
            _no = no;
            _question = question;
        }

        void OnEnable()
        {
            if (_select != null)
            {
                _select.Enable();
                return;
            }
            _select = Button("TicketSelect");
            QuestSelect.AddTriggerBindings(_select, false);
            _select.AddBinding("<XRController>{RightHand}/primaryButton");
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
            if (_boarded || _rig == null || ExitPrompt.BlocksPlay)
                return;

            Camera camera = HeadsetCamera();
            if (camera == null)
                return;

            if (Vector3.Distance(camera.transform.position, transform.position) > ReachMeters)
                return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.yKey.wasPressedThisFrame)
            {
                Board();
                return;
            }

            if (keyboard != null && keyboard.nKey.wasPressedThisFrame)
            {
                Decline();
                return;
            }

            bool a = QuestSelect.PrimaryHeld(true);
            bool left = QuestSelect.TriggerHeld(false);
            bool rightPressed = QuestSelect.WasPressed(_select, false);
            bool leftPressed = left && !_prevLeft;
            bool primaryPressed = a && !_prevA;
            _prevLeft = left;
            _prevA = a;
            if (!rightPressed && !leftPressed && !primaryPressed)
                return;

            bool yes = QuestUiAim.Hits(_yes, ReachMeters);
            bool no = !yes && QuestUiAim.Hits(_no, ReachMeters);
            if (!primaryPressed && !(RightControllerAim.UsingRight ? rightPressed : leftPressed)) return;
            if (primaryPressed && !yes && !no)
                return;

            if (yes)
                Board();
            else if (no)
                Decline();
        }

        void Board()
        {
            Transform cabin = LowestCabinNow();
            if (cabin == null || _xrOrigin == null)
            {
                Debug.LogError("[FerrisWheel] No cabin is available to board.");
                return;
            }

            Transform seat = cabin.Find(SeatName);
            float inverse = 1f;
            if (cabin.lossyScale.x > 0.001f)
                inverse = 1f / cabin.lossyScale.x;

            var anchor = new GameObject(RiderAnchorName);
            anchor.transform.SetParent(cabin, false);
            anchor.transform.localPosition = seat != null ? seat.localPosition : FerrisWheelLayout.PodSeatLocal;
            anchor.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            anchor.transform.localScale = Vector3.one * inverse;

            Transform origin = _xrOrigin.transform;
            origin.SetParent(anchor.transform, false);
            origin.localPosition = Vector3.zero;
            origin.localRotation = Quaternion.identity;
            origin.localScale = Vector3.one;

            AttractionStickMove move = _xrOrigin.GetComponent<AttractionStickMove>();
            if (move != null)
            {
                move.enabled = true;
                // Floor disc is 3 m; benches sit near the rim, so the walk stays in the open middle.
                move.ConfineTo(anchor.transform, FerrisWheelLayout.PodWalkRadius, 1.15f);
            }

            _boarded = true;
            _rig.PassengerOnBoard = true;
            FairFeedback.Play(FairCue.Bell, 0.12f);
            LondonLandmarkGuide.FollowCabin(anchor.transform);
            AttractionExitButton.FollowCabin(anchor.transform);
            if (_question != null)
                _question.text = "¡Buen viaje!";
            Hide(_yes);
            Hide(_no);
            Hide(transform.Find("YesLabel"));
            Hide(transform.Find("NoLabel"));
            Hide(transform.Find("Hint"));
        }

        void Decline()
        {
            if (_question != null)
                _question.text = "Cuando quieras.";
        }

        Transform LowestCabinNow()
        {
            Transform lowest = _rig.GetCabin(0);
            for (int i = 1; i < _rig.CabinCount; i++)
            {
                Transform cabin = _rig.GetCabin(i);
                if (cabin.position.y < lowest.position.y)
                    lowest = cabin;
            }

            return lowest;
        }

        Camera HeadsetCamera()
        {
            if (_xrOrigin != null)
            {
                Camera camera = _xrOrigin.GetComponentInChildren<Camera>();
                if (camera != null)
                    return camera;
            }

            return Camera.main;
        }

        static void Hide(Transform button)
        {
            if (button == null)
                return;

            button.gameObject.SetActive(false);
        }

        /// <summary>A pad on its dock: the mesh for the look, a box on the root for the gaze ray.</summary>
        static Transform BuildPad(Transform parent, string name, Vector3 localPosition, Color cap)
        {
            var pad = new GameObject(name);
            pad.transform.SetParent(parent, false);
            pad.transform.localPosition = localPosition;

            var box = pad.AddComponent<BoxCollider>();
            box.size = TicketBoothLayout.PadColliderSize;

            var paint = new FerrisWheelPaint { PadCap = cap };
            FerrisWheelParts.Spawn(pad.transform, TicketBoothLayout.ModelFolder, "TicketButton", "Visual", Vector3.zero, paint);
            return pad.transform;
        }

        static TextMeshPro BuildLabel(Transform parent, string name, Vector3 localPosition, Vector2 size, string value, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var text = go.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.text = value;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.rectTransform.sizeDelta = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.15f;
            text.fontSizeMax = 3f;
            return text;
        }
        static InputAction Button(string name) => new InputAction(name, InputActionType.Button);
    }
}
