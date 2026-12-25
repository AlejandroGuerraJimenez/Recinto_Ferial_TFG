using System;
using UnityEngine;

namespace Fairground.View.Attractions.PunchingBall
{
    /// <summary>
    /// Punch target. Observer: <see cref="Punched"/> with impact speed.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class PunchPadView : MonoBehaviour
    {
        [SerializeField] float minImpactSpeed = 1.2f;
        [SerializeField] float cooldownSeconds = 0.45f;
        [SerializeField] float hitSquash = 0.9f;
        [SerializeField] float recoverSpeed = 8f;
        [SerializeField] float swingStiffness = 34f;
        [SerializeField] float swingDamping = 4.2f;
        [SerializeField] float swingKick = 32f;
        [SerializeField] Renderer padRenderer;
        [SerializeField] Color hitColor = new Color(1f, 0.35f, 0.2f, 1f);

        Color _baseColor = new Color(0.75f, 0.12f, 0.12f, 1f);
        Vector3 _restScale;
        Quaternion _restRotation;
        Vector3 _swingAngle;
        Vector3 _swingVelocity;
        float _nextPunchAt;
        bool _accepting = true;
        MaterialPropertyBlock _tint;

        public event Action<PunchPadView, float> Punched;
        public bool CanAcceptPunch => _accepting && !ExitPrompt.BlocksPlay && Time.time >= _nextPunchAt;

        void Awake()
        {
            if (padRenderer == null)
                padRenderer = GetComponentInChildren<Renderer>();
            _restScale = transform.localScale;
            _restRotation = transform.localRotation;
            CaptureBaseColor();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _swingVelocity += (-_swingAngle * swingStiffness - _swingVelocity * swingDamping) * dt;
            _swingAngle += _swingVelocity * dt;
            transform.localRotation = _restRotation * Quaternion.Euler(_swingAngle.x, 0f, _swingAngle.z);

            if ((transform.localScale - _restScale).sqrMagnitude < 0.000001f)
                return;

            var next = Vector3.Lerp(transform.localScale, _restScale, Time.deltaTime * recoverSpeed);
            if ((next - _restScale).sqrMagnitude < 0.000001f)
                next = _restScale;

            transform.localScale = next;
        }

        public void SetAcceptingPunches(bool enabled) => _accepting = enabled;

        public void ResetVisual()
        {
            _swingAngle = Vector3.zero;
            _swingVelocity = Vector3.zero;
            transform.localRotation = _restRotation;
            transform.localScale = _restScale;
            ApplyTint(_baseColor);
        }

        public bool TryApplyImpact(float impactSpeed) => TryApplyImpact(impactSpeed, Vector3.zero);

        public bool TryApplyImpact(float impactSpeed, Vector3 hitDirection)
        {
            if (!CanAcceptPunch || impactSpeed < minImpactSpeed)
                return false;

            _nextPunchAt = Time.time + cooldownSeconds;
            ApplyHitFeedback(impactSpeed, hitDirection);
            Punched?.Invoke(this, impactSpeed);
            return true;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (collision == null)
                return;

            TryApplyImpact(ResolveImpactSpeed(collision.collider, collision.relativeVelocity.magnitude), HitDirection(collision.collider));
        }

        void OnTriggerEnter(Collider other)
        {
            if (other == null)
                return;

            TryApplyImpact(ResolveImpactSpeed(other, 0f), HitDirection(other));
        }

        static float ResolveImpactSpeed(Collider other, float fallback)
        {
            var tracker = other.GetComponentInParent<FistVelocityTracker>();
            if (tracker != null && tracker.Speed > fallback)
                return tracker.Speed;

            var body = other.attachedRigidbody;
            if (body != null && !body.isKinematic)
                return Mathf.Max(fallback, body.linearVelocity.magnitude);

            return fallback;
        }

        static Vector3 HitDirection(Collider other)
        {
            var tracker = other != null ? other.GetComponentInParent<FistVelocityTracker>() : null;
            if (tracker != null && tracker.Velocity.sqrMagnitude > 0.01f)
                return tracker.Velocity;

            var body = other != null ? other.attachedRigidbody : null;
            if (body != null && body.linearVelocity.sqrMagnitude > 0.01f)
                return body.linearVelocity;

            return Vector3.zero;
        }

        void ApplyHitFeedback(float impactSpeed, Vector3 hitDirection)
        {
            transform.localScale = new Vector3(_restScale.x * hitSquash, _restScale.y, _restScale.z * hitSquash);
            ApplyTint(hitColor);
            Kick(impactSpeed, hitDirection);
        }

        void Kick(float impactSpeed, Vector3 worldDirection)
        {
            Vector3 direction = worldDirection.sqrMagnitude > 0.01f ? worldDirection : RestForward();
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
                direction = RestForward();

            Transform space = transform.parent != null ? transform.parent : transform;
            Vector3 local = space.InverseTransformDirection(direction.normalized);
            float kick = Mathf.Clamp(impactSpeed * swingKick, 0f, 220f);
            _swingVelocity.x -= local.z * kick;
            _swingVelocity.z += local.x * kick;
        }

        Vector3 RestForward()
        {
            Transform space = transform.parent != null ? transform.parent : transform;
            return space.forward;
        }

        void CaptureBaseColor()
        {
            if (padRenderer == null || padRenderer.sharedMaterial == null)
                return;

            var mat = padRenderer.sharedMaterial;
            if (mat.HasProperty("_BaseColor"))
                _baseColor = mat.GetColor("_BaseColor");
            else
                _baseColor = mat.color;
        }

        void ApplyTint(Color color)
        {
            if (padRenderer == null)
                return;

            _tint ??= new MaterialPropertyBlock();
            padRenderer.GetPropertyBlock(_tint);
            _tint.SetColor("_BaseColor", color);
            _tint.SetColor("_Color", color);
            padRenderer.SetPropertyBlock(_tint);
        }
    }
}
