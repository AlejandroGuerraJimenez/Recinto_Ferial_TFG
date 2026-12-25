using System;
using Fairground.View.Attractions.Rendering;
using UnityEngine;

namespace Fairground.View.Attractions.PunchingBall
{
    /// <summary>
    /// Start cap on the arm. A press arms the bag; until then punches are ignored.
    /// </summary>
    public sealed class PunchStartButtonView : MonoBehaviour
    {
        // Same cyan as the machine's frame (a Blender colour), so it needs the same encoding.
        static readonly Color Idle = BlenderLook.Encode(new Color(0.35f, 0.86f, 1f, 1f));
        static readonly Color Armed = new Color(0.18f, 0.55f, 0.28f, 1f);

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
            if (ExitPrompt.BlocksPlay) return;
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
