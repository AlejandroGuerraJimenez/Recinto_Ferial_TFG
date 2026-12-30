using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Applies release speed from the fastest part of the swing.
    /// The toolkit averages the last frames, which are already slow when the grip opens,
    /// so a real throw falls short of the booth.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(XRGrabInteractable))]
    public sealed class HeldThrowRelease : MonoBehaviour
    {
        const int Capacity = 48;
        const float IgnoreGrabSeconds = 0.12f;
        const float WindowSeconds = 0.2f;
        const float MinSpanSeconds = 0.03f;
        const float MaxSpanSeconds = 0.1f;
        const float PeakReleaseSeconds = 0.16f;
        const float TrackingJumpMeters = 0.45f;

        [SerializeField] float velocityScale = 3.2f;
        [SerializeField] float maxSpeed = 13f;
        [SerializeField] float minGestureSpeed = 0.85f;
        [SerializeField] float arc = 0f;

        readonly Sample[] _samples = new Sample[Capacity];
        XRGrabInteractable _grab;
        Rigidbody _body;
        int _count;
        float _sampleAfter;
        bool _basketball;

        public void Configure(float scale, float speedLimit, float upwardArc)
        {
            velocityScale = Mathf.Max(0.1f, scale);
            maxSpeed = Mathf.Max(1f, speedLimit);
            arc = Mathf.Max(0f, upwardArc);
        }

        void Awake()
        {
            _basketball = TryGetComponent<BasketballHoop.BasketballBallView>(out _);
            _grab = GetComponent<XRGrabInteractable>();
            _body = GetComponent<Rigidbody>();
            _grab.selectEntered.AddListener(OnSelected);
        }

        void OnDestroy()
        {
            if (_grab != null)
                _grab.selectEntered.RemoveListener(OnSelected);
        }

        void Update()
        {
            if (_grab == null || !_grab.isSelected || Time.time < _sampleAfter)
                return;

            // Use the grip rather than the offset ball centre when the wrist rotates.
            // Mixing the ball pose into the buffer looks like a tracking jump and drops the throw.
            if (_basketball)
            {
                Transform hand = _grab.firstInteractorSelecting?.GetAttachTransform(_grab);
                if (hand == null)
                    return;
                Push(hand.position);
                return;
            }

            Push(transform.position);
        }

        /// <summary>
        /// Writes the swing velocity onto the rigidbody. Call from select-exit before reading speed.
        /// </summary>
        public bool TryApply(SelectExitEventArgs args)
        {
            if (args.isCanceled)
            {
                _count = 0;
                return false;
            }

            Vector3 gesture = _basketball ? BasketballVelocity() : PeakVelocity();
            _count = 0;
            if (_body == null)
                return false;

            if (gesture.magnitude < (_basketball ? .4f : minGestureSpeed))
            {
                Drop();
                return false;
            }

            Vector3 velocity = Vector3.ClampMagnitude(gesture * velocityScale, maxSpeed);
            velocity = ApplyArc(velocity);
            _body.isKinematic = false;
            _body.useGravity = true;
            _body.linearVelocity = velocity;
            _body.angularVelocity = Vector3.zero;
            return true;
        }

        void Drop()
        {
            _body.isKinematic = false;
            _body.useGravity = true;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
        }

        void OnSelected(SelectEnterEventArgs args)
        {
            _count = 0;
            _sampleAfter = Time.time + IgnoreGrabSeconds;
        }

        void Push(Vector3 position) => AddSample(Time.time, position);

        internal void AddSample(float time, Vector3 position)
        {
            if (_count == _samples.Length)
            {
                Array.Copy(_samples, 1, _samples, 0, _count - 1);
                _count--;
            }

            _samples[_count++] = new Sample(time, position);

            float cutoff = time - WindowSeconds;
            int drop = 0;
            while (drop < _count && _samples[drop].Time < cutoff)
                drop++;

            if (drop <= 0)
                return;

            Array.Copy(_samples, drop, _samples, 0, _count - drop);
            _count -= drop;
        }

        /// <summary>
        /// Basketball release: keep the final swing direction, but do not drop a real throw
        /// just because the hand already slowed or travelled more than 0.9 m in 100 ms.
        /// </summary>
        internal Vector3 BasketballVelocity()
        {
            if (HasTrackingJump())
                return Vector3.zero;

            Vector3 recent = RecentVelocity();
            if (recent.magnitude >= .4f)
                return recent;

            Vector3 peak = PeakVelocityNearRelease();
            return peak.magnitude >= .4f ? peak : recent;
        }

        // Fit a line over the final 100 ms. A fast backswing earlier in the gesture
        // should not decide the release direction.
        internal Vector3 RecentVelocity()
        {
            if (_count < 2) return Vector3.zero;
            Sample end = _samples[_count - 1];
            float t = 0, tt = 0;
            Vector3 p = Vector3.zero, tp = Vector3.zero;
            int n = 0;
            for (int i = _count - 1; i >= 0; --i)
            {
                float dt = _samples[i].Time - end.Time;
                if (dt < -MaxSpanSeconds) break;
                Vector3 delta = _samples[i].Position - end.Position;
                n++;
                t += dt;
                tt += dt * dt;
                p += delta;
                tp += dt * delta;
            }
            if (end.Time - _samples[_count - n].Time < MinSpanSeconds) return Vector3.zero;
            float denom = n * tt - t * t;
            if (Mathf.Abs(denom) < 1e-8f) return Vector3.zero;
            return (n * tp - t * p) / denom;
        }

        bool HasTrackingJump()
        {
            float limit = TrackingJumpMeters * TrackingJumpMeters;
            for (int i = 1; i < _count; i++)
            {
                if ((_samples[i].Position - _samples[i - 1].Position).sqrMagnitude > limit)
                    return true;
            }

            return false;
        }

        Vector3 PeakVelocityNearRelease()
        {
            if (_count < 2)
                return Vector3.zero;

            float releaseTime = _samples[_count - 1].Time;
            Vector3 best = Vector3.zero;
            float bestSq = 0f;
            for (int i = 0; i < _count; i++)
            {
                for (int j = i + 1; j < _count; j++)
                {
                    if (releaseTime - _samples[j].Time > PeakReleaseSeconds)
                        continue;

                    float dt = _samples[j].Time - _samples[i].Time;
                    if (dt < MinSpanSeconds)
                        continue;
                    if (dt > MaxSpanSeconds)
                        break;

                    Vector3 velocity = (_samples[j].Position - _samples[i].Position) / dt;
                    float sq = velocity.sqrMagnitude;
                    if (sq <= bestSq)
                        continue;

                    bestSq = sq;
                    best = velocity;
                }
            }

            return best;
        }

        Vector3 PeakVelocity()
        {
            Vector3 best = Vector3.zero;
            float bestSq = 0f;
            for (int i = 0; i < _count; i++)
            {
                for (int j = i + 1; j < _count; j++)
                {
                    float dt = _samples[j].Time - _samples[i].Time;
                    if (dt < MinSpanSeconds)
                        continue;
                    if (dt > MaxSpanSeconds)
                        break;

                    Vector3 velocity = (_samples[j].Position - _samples[i].Position) / dt;
                    float sq = velocity.sqrMagnitude;
                    if (sq <= bestSq)
                        continue;

                    bestSq = sq;
                    best = velocity;
                }
            }

            return best;
        }

        Vector3 ApplyArc(Vector3 velocity)
        {
            if (arc <= 0f)
                return velocity;

            float horizontal = new Vector3(velocity.x, 0f, velocity.z).magnitude;
            float targetUp = horizontal * arc;
            if (velocity.y < targetUp)
                velocity.y = Mathf.Lerp(velocity.y, targetUp, 0.8f);

            return Vector3.ClampMagnitude(velocity, maxSpeed);
        }

        readonly struct Sample
        {
            public Sample(float time, Vector3 position)
            {
                Time = time;
                Position = position;
            }

            public float Time { get; }
            public Vector3 Position { get; }
        }
    }
}
