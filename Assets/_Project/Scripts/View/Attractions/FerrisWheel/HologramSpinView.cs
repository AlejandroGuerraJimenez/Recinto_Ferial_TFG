using UnityEngine;

namespace Fairground.View.Attractions.FerrisWheel
{
    /// <summary>The booth's hologram: turns slowly and bobs over its pedestal.</summary>
    public sealed class HologramSpinView : MonoBehaviour
    {
        const float DegreesPerSecond = 40f;
        const float BobMeters = 0.025f;
        const float BobSecondsPerCycle = 3.2f;

        Vector3 _home;

        void Awake()
        {
            _home = transform.localPosition;
        }

        void Update()
        {
            transform.localRotation = Quaternion.Euler(0f, Time.time * DegreesPerSecond, 0f);
            float bob = Mathf.Sin(Time.time / BobSecondsPerCycle * Mathf.PI * 2f) * BobMeters;
            transform.localPosition = _home + Vector3.up * bob;
        }
    }
}
