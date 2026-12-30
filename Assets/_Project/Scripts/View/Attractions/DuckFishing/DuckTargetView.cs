using System;
using Fairground.Model.Attractions.DuckFishing;
using UnityEngine;

namespace Fairground.View.Attractions.DuckFishing
{
    /// <summary>
    /// Floating duck. The ring on its back is what the hook can catch.
    /// </summary>
    public sealed class DuckTargetView : MonoBehaviour
    {
        [SerializeField] float pathRadius = 1.35f;
        [SerializeField] float pathSpeed = 0.55f;
        [SerializeField] float bobAmplitude = 0.04f;
        [SerializeField] float bobSpeed = 2.4f;

        int _index;
        float _slotAngle;
        float _swayPhase;
        float _orbitTime;
        float _angle;
        float _radialAmplitude;
        float _swaySpeed;
        bool _caught;
        bool _cruise;
        Vector3 _restScale;
        Transform _ring;
        Collider _collider;
        Renderer[] _renderers;

        public event Action<DuckTargetView> Caught;
        public bool IsCaught => _caught;
        public int SlotIndex => _index;
        public float OrbitTime => _orbitTime;
        public float OrbitAngle => _angle;
        public float RadialAmplitude => _radialAmplitude;
        public Vector3 RingPosition => _ring != null ? _ring.position : transform.position;

        public void AssignRing(Transform ring)
        {
            _ring = ring;
            var ringCollider = ring != null ? ring.GetComponent<Collider>() : null;
            if (ringCollider != null)
                _collider = ringCollider;
        }

        public void AssignSlot(int index, int count)
        {
            _index = index;
            int safeCount = count < 1 ? 1 : count;
            _slotAngle = DuckOrbit.SlotAngle(_index, safeCount);
            _swayPhase = DuckOrbit.SwayPhase(_index);
        }

        public void Configure(int index, int count, float radius, float speed)
        {
            AssignSlot(index, count);
            pathRadius = radius;
            pathSpeed = speed;
            _radialAmplitude = 0f;
            _swaySpeed = 0f;
            Rearm();
        }

        /// <summary>The pond only moves while the match clock is running, at that mode's speed.</summary>
        public void SetCruise(bool moving, float speed, float radialAmplitude = 0f, float swaySpeed = 0f)
        {
            _cruise = moving;
            if (speed > 0f)
                pathSpeed = speed;

            _radialAmplitude = radialAmplitude > 0f ? radialAmplitude : 0f;
            _swaySpeed = _radialAmplitude > 0f ? swaySpeed : 0f;
        }

        void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _restScale = transform.localScale;
            _collider = GetComponent<Collider>();
        }

        void Update()
        {
            if (_caught || !_cruise)
                return;

            ApplyOrbitPose(Time.deltaTime);
        }

        public bool TryCatch()
        {
            if (_caught)
                return false;

            _caught = true;
            Caught?.Invoke(this);
            if (_collider != null)
                _collider.enabled = false;

            return true;
        }

        public void Ride(Vector3 worldPosition) => transform.position = worldPosition;

        public void Park(Vector3 worldPosition, Quaternion worldRotation)
        {
            transform.localScale = _restScale;
            transform.SetPositionAndRotation(worldPosition, worldRotation);
            SetRenderersEnabled(true);
            ClearTint();
        }

        public void Rearm()
        {
            _caught = false;
            _orbitTime = 0f;
            _angle = _slotAngle;
            ApplyOrbitPose(0f);
            transform.localScale = _restScale;
            if (_collider != null)
                _collider.enabled = true;

            SetRenderersEnabled(true);
            ClearTint();
        }

        /// <summary>
        /// Circles the parent, which sits on the pond, so the ducks stay in the water
        /// when the booth turns toward the square.
        /// </summary>
        void ApplyOrbitPose(float deltaTime)
        {
            _orbitTime += deltaTime;
            DuckOrbit.Evaluate(
                _slotAngle,
                _orbitTime,
                pathSpeed,
                pathRadius,
                _radialAmplitude,
                _swaySpeed,
                _swayPhase,
                out float x,
                out float z,
                out float tangentX,
                out float tangentZ,
                out _angle,
                out _);

            float y = Mathf.Sin((Time.time + _angle) * bobSpeed) * bobAmplitude;
            transform.localPosition = new Vector3(x, y, z);

            Vector3 tangent = new Vector3(tangentX, 0f, tangentZ);
            if (tangent.sqrMagnitude > 0.001f)
                transform.localRotation = Quaternion.LookRotation(tangent, Vector3.up);
        }

        void SetRenderersEnabled(bool enabled)
        {
            if (_renderers == null)
                return;

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                    _renderers[i].enabled = enabled;
            }
        }

        void ClearTint()
        {
            if (_renderers == null)
                return;

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                    _renderers[i].SetPropertyBlock(null);
            }
        }
    }
}
