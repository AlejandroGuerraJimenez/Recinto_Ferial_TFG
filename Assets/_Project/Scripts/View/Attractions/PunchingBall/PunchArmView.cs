using System;
using UnityEngine;

namespace Fairground.View.Attractions.PunchingBall
{
    /// <summary>
    /// Robot arm of the punch machine. It hangs from a housing on the middle of the header, in front of the screen; only the pad moves.
    /// Idle, the forearm holds the pad raised. START lowers it to the hitting position (HangPoint).
    /// When the match ends it sags for a beat (power-down), lifts the pad back up and settles with a
    /// small bob. Two-bone IK from the shoulder pivot to a wrist target, so the upper link, forearm,
    /// wrist head and pad stay joined the whole way. The meshes are authored in the lowered pose.
    /// The constants mirror Blender/PunchingBall/build_machine.py (SHOULDER_PIVOT, ELBOW_REST,
    /// WRIST_REST, WRIST_RAISED). Change them in both places.
    /// </summary>
    public sealed class PunchArmView : MonoBehaviour
    {
        public static readonly Vector3 Shoulder = new Vector3(0.12f, 2.40f, -0.66f);
        public static readonly Vector3 ElbowRest = new Vector3(0.12f, 2.36f, -1.08f);

        /// <summary>Wrist when lowered: the authored pose, pad at HangPoint.</summary>
        public static readonly Vector3 WristRest = new Vector3(0.12f, 1.80f, -1.10f);

        /// <summary>Wrist when raised (idle).</summary>
        public static readonly Vector3 WristRaised = new Vector3(0.12f, 2.10f, -1.10f);

        /// <summary>Pad top (hang point) relative to the wrist.</summary>
        public static readonly Vector3 HangFromWrist = new Vector3(-0.04f, -0.06f, 0f);

        /// <summary>Degrees about Y between the extended arm (out to -Z) and the stowed one (out to +X).</summary>
        const float StowYaw = 90f;

        const float DroopDrop = 0.07f;
        const float DroopSeconds = 0.6f;
        const float SettleSeconds = 0.5f;

        [SerializeField] float swingSeconds = 0.8f;
        [SerializeField] float deploySeconds = 0.9f;
        [SerializeField] float retractSeconds = 1.1f;

        Transform _upper;
        Transform _fore;
        Transform _head;
        Transform _pad;

        float _l1;
        float _l2;
        Vector3 _bend0;
        Vector3 _n0;
        Quaternion _upperRestInverse;
        Quaternion _foreRestInverse;

        float _progress;
        float _swing;
        float _target;
        float _droop;
        float _droopTarget;
        float _retractAt = -1f;
        float _settleStart = -1f;
        bool _announced;

        /// <summary>Raised once the pad is fully lowered and ready to be hit.</summary>
        public event Action Extended;

        /// <summary>Raised once the pad is back up.</summary>
        public event Action Retracted;

        public bool IsExtended => _announced && _target >= 1f && _progress >= 1f;

        public void Configure(Transform upper, Transform fore, Transform head, Transform pad)
        {
            _upper = upper;
            _fore = fore;
            _head = head;
            _pad = pad;

            Vector3 e0 = ElbowRest - Shoulder;
            Vector3 w0 = WristRest - Shoulder;
            _l1 = e0.magnitude;
            _l2 = (WristRest - ElbowRest).magnitude;
            Vector3 a0 = w0.normalized;
            _bend0 = (e0 - a0 * Vector3.Dot(e0, a0)).normalized;
            _n0 = Vector3.Cross(a0, _bend0).normalized;
            _upperRestInverse = Quaternion.Inverse(Quaternion.LookRotation(e0.normalized, _n0));
            _foreRestInverse = Quaternion.Inverse(Quaternion.LookRotation((WristRest - ElbowRest).normalized, _n0));

            // Idle: pad raised.
            _progress = 0f;
            _target = 0f;
            _droop = 0f;
            _droopTarget = 0f;
            _announced = false;
            _swing = 0f;
            Apply(0f, 0f, 0f);
        }

        public void Deploy()
        {
            _retractAt = -1f;
            _settleStart = -1f;
            _droopTarget = 0f;
            _target = 1f;
        }

        /// <summary>
        /// Match over: sag for <paramref name="delay"/> seconds so the result sinks in, then fold back.
        /// Zero folds back right away.
        /// </summary>
        public void Retract(float delay = 0f)
        {
            _announced = false;
            if (delay > 0f && _progress > 0f)
            {
                _retractAt = Time.time + delay;
                _droopTarget = 1f;
                return;
            }

            BeginFold();
        }

        void BeginFold()
        {
            _retractAt = -1f;
            _droopTarget = 0f;
            _target = 0f;
        }

        void Update()
        {
            if (_upper == null)
                return;

            float dt = Time.deltaTime;
            if (_retractAt >= 0f && Time.time >= _retractAt)
                BeginFold();

            bool changed = false;
            float droop = Mathf.MoveTowards(_droop, _droopTarget, dt / DroopSeconds);
            if (!Mathf.Approximately(droop, _droop))
            {
                _droop = droop;
                changed = true;
            }

            // Deploy: swing the arm round to the front, then lower the pad. Retract: the reverse.
            bool lowerWanted = _target >= 1f;
            float swingGoal = lowerWanted || _progress > 0f ? 1f : 0f;
            if (!Mathf.Approximately(_swing, swingGoal))
            {
                _swing = Mathf.MoveTowards(_swing, swingGoal, dt / Mathf.Max(0.05f, swingSeconds));
                changed = true;
                if (swingGoal <= 0f && _swing <= 0f)
                {
                    _settleStart = Time.time;
                    Retracted?.Invoke();
                }
            }

            float progressGoal = lowerWanted ? (_swing >= 1f ? 1f : _progress) : 0f;
            if (!Mathf.Approximately(_progress, progressGoal))
            {
                float seconds = progressGoal > _progress ? deploySeconds : retractSeconds;
                _progress = Mathf.MoveTowards(_progress, progressGoal, dt / Mathf.Max(0.05f, seconds));
                changed = true;
            }
            // A delayed retraction still holds the arm down, but is not a new deployment.
            else if (_retractAt < 0f && lowerWanted && _progress >= 1f && !_announced)
            {
                _announced = true;
                Extended?.Invoke();
            }

            float shown = _progress;
            if (_settleStart >= 0f)
            {
                float s = Time.time - _settleStart;
                if (s < SettleSeconds)
                    shown += 0.025f * Mathf.Exp(-6f * s) * Mathf.Abs(Mathf.Sin(14f * s));
                else
                    _settleStart = -1f;
                changed = true;
            }

            if (changed)
                Apply(shown, _droop, _swing);
        }

        void Apply(float t, float droop, float swing)
        {
            float e = t * t * (3f - 2f * t);
            float s = swing * swing * (3f - 2f * swing);
            // The authored pose is the extended one (arm out to the front). Stowed, the whole arm is
            // yawed to the right and the pad hangs right under the shoulder.
            Quaternion yaw = Quaternion.Euler(0f, -StowYaw * (1f - s), 0f);
            Vector3 wrist = Vector3.Lerp(WristRaised, WristRest, e) - new Vector3(0f, DroopDrop * droop * e, 0f);

            Vector3 reach = wrist - Shoulder;
            reach.z *= s;
            float dist = Mathf.Clamp(reach.magnitude, Mathf.Abs(_l1 - _l2) + 0.01f, _l1 + _l2 - 0.01f);
            Vector3 a = reach.normalized;
            Vector3 pole = (_bend0 - a * Vector3.Dot(_bend0, a)).normalized;
            float along = (_l1 * _l1 - _l2 * _l2 + dist * dist) / (2f * dist);
            float height = Mathf.Sqrt(Mathf.Max(_l1 * _l1 - along * along, 0f));
            Vector3 elbow = Shoulder + a * along + pole * height;
            wrist = Shoulder + a * dist;
            Vector3 n = Vector3.Cross(a, pole).normalized;

            _upper.localPosition = Shoulder;
            _upper.localRotation = yaw * Quaternion.LookRotation((elbow - Shoulder).normalized, n) * _upperRestInverse;

            _fore.localPosition = Shoulder + yaw * (elbow - Shoulder);
            _fore.localRotation = yaw * Quaternion.LookRotation((wrist - elbow).normalized, n) * _foreRestInverse;

            Vector3 hang = Shoulder + yaw * (wrist - Shoulder) + HangFromWrist;
            if (_head != null)
                _head.localPosition = hang;
            if (_pad != null)
                _pad.localPosition = hang;
        }
    }
}
