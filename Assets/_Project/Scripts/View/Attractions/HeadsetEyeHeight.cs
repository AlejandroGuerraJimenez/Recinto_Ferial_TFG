using UnityEngine;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Floor tracking should put the eyes near standing height. If the pose stays on the
    /// floor, the booths read as if the player were too short.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HeadsetEyeHeight : MonoBehaviour
    {
        const float FloorEyeMeters = 0.5f;
        const float StandingEyeMeters = 1.7f;
        const int WaitFrames = 45;

        Camera _camera;
        int _frames;

        void Awake()
        {
            _camera = GetComponentInChildren<Camera>();
        }

        void LateUpdate()
        {
            if (_camera == null)
            {
                enabled = false;
                return;
            }

            if (_camera.transform.localPosition.y >= FloorEyeMeters)
            {
                enabled = false;
                return;
            }

            _frames++;
            if (_frames < WaitFrames)
                return;

            Vector3 local = _camera.transform.localPosition;
            local.y = StandingEyeMeters;
            _camera.transform.localPosition = local;
            enabled = false;
        }
    }
}
