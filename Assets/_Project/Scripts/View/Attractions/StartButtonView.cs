using System;
using UnityEngine;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// START cap on the console. A hand poke, the desktop key or an aimed click presses it; the cap dips and
    /// <see cref="Pressed"/> fires. The machine decides what a press means.
    /// </summary>
    public sealed class StartButtonView : MonoBehaviour
    {
        const float Dip = 0.014f;
        const float DebounceSeconds = 0.4f;

        Vector3 _rest;
        float _releaseAt;
        float _lockedUntil;
        bool _restKnown;

        public event Action Pressed;

        public void Press()
        {
            if (ExitPrompt.BlocksPlay || Time.time < _lockedUntil)
                return;

            _lockedUntil = Time.time + DebounceSeconds;
            _releaseAt = Time.time + 0.18f;
            Pressed?.Invoke();
        }

        void Awake() => RememberRest();

        void Update()
        {
            RememberRest();
            Vector3 target = Time.time < _releaseAt ? _rest + new Vector3(0f, -Dip, 0f) : _rest;
            transform.localPosition = Vector3.Lerp(transform.localPosition, target, Time.deltaTime * 18f);
        }

        void OnTriggerEnter(Collider other)
        {
            if (other != null && other.GetComponentInParent<StartPokeTip>() != null)
                Press();
        }

        void RememberRest()
        {
            if (_restKnown)
                return;

            _rest = transform.localPosition;
            _restKnown = true;
        }
    }
}
