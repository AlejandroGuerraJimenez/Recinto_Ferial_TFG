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
        int _count = DuckPondLimits.DuckCount;
        float _slotAngle;
        float _orbitTime;
        float _angle;
        DuckMotionProfile _profile = DuckMotionBalance.Easy;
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
        public float RadialAmplitude => DuckOrbit.RadialAmplitude(_index, _profile);
        public DuckMotionProfile Motion => _profile;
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
            _count = count < 1 ? 1 : count;
            _slotAngle = DuckOrbit.SlotAngle(_index, _count);
        }

        public void Configure(int index, int count, float radius, float speed)
        {
            AssignSlot(index, count);
            pathRadius = radius;
            pathSpeed = speed;
            _profile = DuckMotionBalance.Easy;
            Rearm();
        }

        /// <summary>The pond only moves while the match clock is running, on that mode's profile.</summary>
        public void SetCruise(bool moving, DuckMotionProfile profile)
        {
            _cruise = moving;
            _profile = profile;
            if (profile.SpeedScale > 0f)
                pathSpeed = DuckPondLimits.PathSpeed * profile.SpeedScale;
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

        /// <summary>Keeps the ring and body on the corrected pond pose after a separation pass.</summary>
        public void ApplyPlanarCorrection(float localX, float localZ)
        {
            if (_caught)
                return;

            Vector3 local = transform.localPosition;
            transform.localPosition = new Vector3(localX, local.y, localZ);
        }

        /// <summary>
        /// Circles the parent, which sits on the pond, so the ducks stay in the water
        /// when the booth turns toward the square.
        /// </summary>
        void ApplyOrbitPose(float deltaTime)
        {
            _orbitTime += deltaTime;
            DuckOrbit.Evaluate(
                _index,
                _count,
                _orbitTime,
                _profile,
                out float x,
                out float z,
                out float tangentX,
                out float tangentZ,
                out _angle,
                out _);

            float y = Mathf.Sin((_orbitTime + _slotAngle) * bobSpeed) * bobAmplitude;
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
