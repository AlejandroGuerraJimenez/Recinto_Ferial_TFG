using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View.Attractions.BasketballHoop
{
    /// <summary>
    /// Editor shot: reset the ball in front of the camera and launch it with an upward arc.
    /// </summary>
    public static class BasketballHoopDesktopPlay
    {
        const float ThrowSpeed = 9f;
        const float ArcBoost = 2.4f;

        public static DesktopPlayProfile Profile(IBallSource spawner, BasketballHoopAttractionHost host)
        {
            return new DesktopPlayProfile
            {
                FallbackSky = BasketballHoopBoothLayout.Sky,
                EyePosition = new Vector3(0f, 1.5f, 0f),
                OnFrame = (camera, input) => Frame(camera, input, spawner, host),
            };
        }

        static void Frame(Transform camera, AttractionInput input, IBallSource spawner, BasketballHoopAttractionHost host)
        {
            if (camera == null || input == null)
                return;

            // E, or a click aimed at the START cap, presses it. Any other click throws.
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

            BasketballBallView ball = spawner != null ? spawner.CurrentBall as BasketballBallView : null;
            if (ball != null)
            {
                Vector3 origin = camera.position + camera.forward * 0.45f;
                var body = ball.GetComponent<Rigidbody>();
                if (body != null)
                {
                    body.position = origin;
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }

                ball.transform.position = origin;
            }

            Vector3 velocity = camera.forward * ThrowSpeed + Vector3.up * ArcBoost;
            spawner?.LaunchCurrentBall(velocity);
        }
    }
}
