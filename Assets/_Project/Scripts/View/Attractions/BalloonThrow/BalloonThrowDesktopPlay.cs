using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View.Attractions.BalloonThrow
{
    /// <summary>
    /// Editor throw: place the ball in front of the camera and launch it along the look direction.
    /// The darts stay in the rack until the player grabs one. E, or a click aimed at the START cap, presses it.
    /// </summary>
    public static class BalloonThrowDesktopPlay
    {
        const float ThrowSpeed = 7.5f;

        public static DesktopPlayProfile Profile(IBallSource spawner, BalloonThrowAttractionHost host)
        {
            return new DesktopPlayProfile
            {
                FallbackSky = BalloonThrowBoothLayout.Sky,
                EyePosition = new Vector3(0f, 1.5f, 0f),
                OnFrame = (camera, input) => Frame(camera, input, spawner, host),
            };
        }

        static void Frame(Transform camera, AttractionInput input, IBallSource spawner, BalloonThrowAttractionHost host)
        {
            if (camera == null || input == null)
                return;

            StartButtonView start = host != null ? host.StartButton : null;
            bool aimedClick = input.PlayPressed && AimsAt(camera, start);
            if (start != null && (StartKey() || aimedClick))
                start.Press();

            if (aimedClick)
                return;

            Throw(camera, input, spawner);
        }

        static bool StartKey()
        {
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        }

        static bool AimsAt(Transform camera, StartButtonView start)
        {
            if (camera == null || start == null)
                return false;

            var ray = new Ray(camera.position, camera.forward);
            if (!Physics.Raycast(ray, out RaycastHit hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                return false;

            return hit.transform == start.transform || hit.transform.IsChildOf(start.transform);
        }

        static void Throw(Transform camera, AttractionInput input, IBallSource spawner)
        {
            if (!input.PlayPressed)
                return;

            if (spawner?.CurrentBall != null)
            {
                Vector3 origin = camera.position + camera.forward * 0.4f;
                spawner.CurrentBall.transform.position = origin;
            }

            spawner?.LaunchCurrentBall(camera.forward * ThrowSpeed);
        }
    }
}
