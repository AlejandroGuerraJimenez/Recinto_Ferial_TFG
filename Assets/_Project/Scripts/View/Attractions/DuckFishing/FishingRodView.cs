using UnityEngine;

namespace Fairground.View.Attractions.DuckFishing
{
    /// <summary>
    /// Each attempt lowers the line. A successful catch reels it back to the grip.
    /// </summary>
    public sealed class FishingRodView : MonoBehaviour
    {
        [SerializeField] Transform hook;
        [SerializeField] Transform lineOrigin;
        [SerializeField] LineRenderer line;
        [SerializeField] Vector3 castLocalPosition = new Vector3(0f, -0.2f, 1f);
        [SerializeField] Vector3 caughtLocalPosition = new Vector3(0f, 0.22f, 0.35f);
        [SerializeField] float moveSpeed = 7f;

        FishingHookView _hookView;
        Vector3 _targetLocal;
        readonly RightControllerAim _aim = new RightControllerAim(null);

        public FishingHookView Hook => _hookView;

        public void Configure(
            Transform hookTransform,
            FishingHookView hookView,
            Transform origin,
            LineRenderer lineRenderer)
        {
            hook = hookTransform;
            _hookView = hookView;
            lineOrigin = origin;
            line = lineRenderer;
            _targetLocal = castLocalPosition;
            if (hook != null)
                hook.localPosition = castLocalPosition;

            DrawLine();
        }

        void Update()
        {
            if (hook == null)
                return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_aim.TryGetRay(out _) && _aim.ActiveHand != transform.parent)
            {
                transform.SetParent(_aim.ActiveHand, false);
                transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
#endif

            bool reeling = _hookView != null && _hookView.IsReeling;
            _targetLocal = Vector3.Lerp(_targetLocal, reeling ? caughtLocalPosition : castLocalPosition,
                Time.deltaTime * moveSpeed);
            hook.localPosition = _targetLocal + transform.InverseTransformVector(Vector3.down)
                * (_hookView != null ? _hookView.DipDepth : 0f);
            DrawLine();
        }

        void DrawLine()
        {
            if (line == null || lineOrigin == null || hook == null)
                return;

            line.SetPosition(0, lineOrigin.position);
            line.SetPosition(1, hook.position);
        }
    }
}
