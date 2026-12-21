using System;
using Fairground.Core.Attractions;
using Fairground.Model;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Result, the record that stood before this round, the fair share, and what to do next.
    /// «¡Nuevo récord!» appears only when the mark went up. The next round hides the card.
    /// </summary>
    public sealed class MatchResultBanner : MonoBehaviour
    {
        const float ReachMeters = 3f;

        static MatchResultBanner _active;

        TextMeshPro _label;
        Transform _retry;
        Transform _leave;
        Transform _playHard;
        InputAction _select;
        Action _onRetry;
        Action _onLeave;
        Action _onPlayHard;

        /// <summary>
        /// The booth on screen fills these in. Only one booth is loaded.
        /// </summary>
        public static void BindChoices(Action retry, Action leave, Action playHard)
        {
            if (_active == null)
                _active = Create();

            _active._onRetry = retry;
            _active._onLeave = leave;
            _active._onPlayHard = playHard;
            _active.gameObject.SetActive(false);
        }

        public static void Show(AttractionId attraction, ProgressNotice notice, bool won)
        {
            if (!notice.Announce || !notice.HasRecord)
                return;

            Camera camera = Camera.main;
            if (camera == null)
                return;

            if (_active == null)
                _active = Create();

            string previous = notice.HadPrevious
                ? "Récord anterior " + notice.PreviousRecord
                : "Sin récord anterior";
            string fresh = notice.NewRecord ? "\n¡Nuevo récord!" : "";
            string unlock = notice.UnlockedHard ? "\nDifícil desbloqueado" : "";
            _active._label.text = AttractionCatalog.DisplayName(attraction)
                + "\n" + (won ? "Victoria" : "Derrota")
                + "\n" + notice.Score
                + "\n" + previous
                + "\nRécord " + notice.Record
                + fresh
                + "\nFeria " + notice.FairShare
                + unlock;

            if (_active._playHard != null)
                _active._playHard.gameObject.SetActive(notice.UnlockedHard);

            Transform eyes = camera.transform;
            Vector3 forward = eyes.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.forward;
            forward.Normalize();
            Vector3 position = eyes.position + forward * 1.15f - Vector3.up * 0.05f;
            _active.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
            _active.gameObject.SetActive(true);
        }

        public static void Hide()
        {
            if (_active != null)
                _active.gameObject.SetActive(false);
        }

        static MatchResultBanner Create()
        {
            var root = new GameObject("MatchResult");
            var banner = root.AddComponent<MatchResultBanner>();
            var textObject = new GameObject("Text");
            textObject.transform.SetParent(root.transform, false);
            textObject.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            banner._label = textObject.AddComponent<TextMeshPro>();
            banner._label.font = TmpFontResolver.Font();
            banner._label.alignment = TextAlignmentOptions.Center;
            banner._label.color = Color.white;
            banner._label.fontSize = 0.28f;
            banner._label.rectTransform.sizeDelta = new Vector2(1.1f, 0.7f);

            banner._retry = Choice(root.transform, "Reintentar", new Vector3(-0.28f, -0.28f, 0f));
            banner._leave = Choice(root.transform, "Salir", new Vector3(0.28f, -0.28f, 0f));
            banner._playHard = Choice(root.transform, "Jugar en difícil", new Vector3(0f, -0.48f, 0f));
            banner._playHard.gameObject.SetActive(false);
            return banner;
        }

        static Transform Choice(Transform parent, string caption, Vector3 local)
        {
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = caption;
            plate.transform.SetParent(parent, false);
            plate.transform.localPosition = local;
            plate.transform.localScale = new Vector3(0.42f, 0.1f, 0.02f);
            var textObject = new GameObject("Caption");
            textObject.transform.SetParent(plate.transform, false);
            textObject.transform.localPosition = new Vector3(0f, 0f, -0.6f);
            var text = textObject.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.fontSize = 2.2f;
            text.text = caption;
            text.rectTransform.sizeDelta = new Vector2(1f, 1f);
            return plate.transform;
        }

        void OnEnable()
        {
            _select = new InputAction("MatchResult", InputActionType.Button);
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
            if (ReferenceEquals(_active, this))
                _active = null;
        }

        void Update()
        {
            if (!QuestSelect.WasPressed(_select))
                return;

            if (QuestUiAim.Hits(_retry, ReachMeters, QueryTriggerInteraction.Collide))
                _onRetry?.Invoke();
            else if (QuestUiAim.Hits(_leave, ReachMeters, QueryTriggerInteraction.Collide))
                _onLeave?.Invoke();
            else if (_playHard != null && _playHard.gameObject.activeSelf
                && QuestUiAim.Hits(_playHard, ReachMeters, QueryTriggerInteraction.Collide))
                _onPlayHard?.Invoke();
        }
    }
}
