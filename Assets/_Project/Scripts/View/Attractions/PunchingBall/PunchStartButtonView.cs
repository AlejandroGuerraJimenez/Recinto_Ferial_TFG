using System;
using UnityEngine;

namespace Fairground.View.Attractions.PunchingBall
{
    /// <summary>
    /// Start cap on the arm. A press arms the bag; until then punches are ignored.
    /// </summary>
    public sealed class PunchStartButtonView : MonoBehaviour
    {
        static readonly Color Idle = new Color(0.75f, 0.12f, 0.1f, 1f);
        static readonly Color Armed = new Color(0.2f, 0.75f, 0.28f, 1f);

        [SerializeField] Renderer capRenderer;

        Vector3 _rest;
        float _releaseAt;
        MaterialPropertyBlock _tint;

        public event Action Pressed;

        public void Assign(Renderer renderer)
        {
            capRenderer = renderer;
            Paint(Idle);
        }

        public void SetArmed(bool armed) => Paint(armed ? Armed : Idle);

        public void Press()
        {
            if (Time.time < _releaseAt)
                return;

            _releaseAt = Time.time + 0.18f;
            Pressed?.Invoke();
        }

        void Awake()
        {
            _rest = transform.localPosition;
            if (capRenderer == null)
                capRenderer = GetComponent<Renderer>();
        }

        void Update()
        {
            Vector3 target = Time.time < _releaseAt ? _rest + new Vector3(0f, -0.02f, 0f) : _rest;
            transform.localPosition = Vector3.Lerp(transform.localPosition, target, Time.deltaTime * 18f);
        }

        void OnTriggerEnter(Collider other)
        {
            if (other != null && other.GetComponentInParent<FistVelocityTracker>() != null)
                Press();
        }

        void Paint(Color color)
        {
            if (capRenderer == null)
                return;

            _tint ??= new MaterialPropertyBlock();
            capRenderer.GetPropertyBlock(_tint);
            _tint.SetColor("_BaseColor", color);
            _tint.SetColor("_Color", color);
            capRenderer.SetPropertyBlock(_tint);
        }
    }
}
