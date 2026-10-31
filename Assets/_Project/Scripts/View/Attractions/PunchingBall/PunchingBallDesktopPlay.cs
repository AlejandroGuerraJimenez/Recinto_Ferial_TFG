using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View.Attractions.PunchingBall
{
    /// <summary>
    /// Editor punch: E or a click on the start cap arms the bag. Hold play to charge, release to hit.
    /// </summary>
    public static class PunchingBallDesktopPlay
    {
        const float ChargePerSecond = 1.4f;
        const float MaxImpactSpeed = 8f;

        public static DesktopPlayProfile Profile(PunchPadView pad, PunchStartButtonView start)
        {
            var charge = new Charge(pad, start);
            return new DesktopPlayProfile
            {
                FallbackSky = PunchingBallBoothLayout.Sky,
                EyePosition = new Vector3(0f, 1.5f, 0.4f),
                OnFrame = (camera, input) => charge.Tick(camera, input),
            };
        }

        sealed class Charge
        {
            readonly PunchPadView _pad;
            readonly PunchStartButtonView _start;
            float _charge;
            bool _charging;

            public Charge(PunchPadView pad, PunchStartButtonView start)
            {
                _pad = pad;
                _start = start;
            }

            public void Tick(Transform camera, AttractionInput input)
            {
                if (input == null)
                    return;

                bool aimedClick = input.PlayPressed && AimsAt(camera, _start);
                if (_start != null && (StartKey() || aimedClick))
                    _start.Press();

                if (aimedClick)
                    return;

                if (input.PlayHeld)
                {
                    _charging = true;
                    _charge = Mathf.Clamp01(_charge + ChargePerSecond * Time.deltaTime);
                    return;
                }

                if (!_charging)
                    return;

                float impact = Mathf.Lerp(1.5f, MaxImpactSpeed, _charge);
                _pad?.TryApplyImpact(impact);
                _charge = 0f;
                _charging = false;
            }

            static bool StartKey()
            {
                return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            }

            static bool AimsAt(Transform camera, PunchStartButtonView start)
            {
                if (camera == null || start == null)
                    return false;

                var ray = new Ray(camera.position, camera.forward);
                if (!Physics.Raycast(ray, out RaycastHit hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                    return false;

                return hit.transform == start.transform || hit.transform.IsChildOf(start.transform);
            }
        }
    }
}
