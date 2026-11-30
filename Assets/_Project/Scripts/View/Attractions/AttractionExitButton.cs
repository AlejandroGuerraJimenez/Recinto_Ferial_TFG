using Fairground.View.Attractions.Rendering;
using Fairground.ViewModel;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Exit sign on the rear edge of the stage, behind the spawn.
    /// Turning around and pressing the trigger (or clicking it) asks before leaving.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AttractionExitButton : MonoBehaviour
    {
        const float SignHeightMeters = 1.2f;
        const float EdgeInsetMeters = 0.55f;
        const float ReachMeters = 24f;

        Transform _rig;
        Transform _sign;
        Vector3 _signScale;
        bool _placed;
        InputAction _select;

        public static void Attach(GameObject xrOrigin)
        {
            if (xrOrigin == null)
                return;

            var root = new GameObject("ExitButton");
            root.transform.SetParent(xrOrigin.transform, false);
            var button = root.AddComponent<AttractionExitButton>();
            button._rig = xrOrigin.transform;
        }

        void OnEnable()
        {
            _select = new InputAction("ExitSign", InputActionType.Button);
            _select.AddBinding("<XRController>{RightHand}/triggerPressed");
            _select.AddBinding("<XRController>{LeftHand}/triggerPressed");
            _select.AddBinding("<Mouse>/leftButton");
            _select.AddBinding("<Keyboard>/enter");
            _select.Enable();
        }

        void OnDisable()
        {
            _select?.Disable();
        }

        void OnDestroy()
        {
            _select?.Dispose();
            _select = null;
        }

        void LateUpdate()
        {
            if (!_placed && !TryPlace())
                return;

            Camera camera = Headset();
            if (camera == null || _sign == null)
                return;

            bool aimed = LooksAt(camera, _sign);
            _sign.localScale = aimed ? _signScale * 1.08f : _signScale;
            if (!aimed || ExitPrompt.IsOpen || _select == null || !_select.WasPressedThisFrame())
                return;

            FairgroundVisit.TryReceive(out FairgroundVisitState visit);
            ExitPrompt.ToggleLeave(visit);
        }

        bool TryPlace()
        {
            AttractionSpawnAlign align = _rig != null ? _rig.GetComponent<AttractionSpawnAlign>() : null;
            if (align != null && align.enabled)
                return false;

            Camera camera = Headset();
            if (camera == null || _rig == null)
                return false;

            Vector3 forward = Flat(camera.transform.forward);
            if (forward.sqrMagnitude < 0.0001f)
                forward = Flat(_rig.forward);
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.forward;
            forward.Normalize();

            Transform stage = null;
            if (!TryStageEdge(-forward, out Vector3 edge, out float floorY, out stage))
            {
                edge = camera.transform.position - forward * 6f;
                floorY = _rig.position.y;
            }

            Transform anchor = stage != null && stage.parent != null ? stage.parent : _rig;
            transform.SetParent(anchor, false);

            Vector3 world = edge + forward * EdgeInsetMeters;
            world.y = floorY + SignHeightMeters;
            // Spawn looks along +forward, so the reader who turns around looks along -forward.
            // TextMeshPro's readable side was the back face when +Z pointed at that reader.
            transform.SetPositionAndRotation(world, Quaternion.LookRotation(-forward, Vector3.up));
            Build();
            _placed = true;
            return true;
        }

        static Vector3 Flat(Vector3 direction)
        {
            direction.y = 0f;
            return direction;
        }

        /// <summary>
        /// Rear rim of the booth pad or the wheel platform, opposite the way the player faces.
        /// </summary>
        static bool TryStageEdge(Vector3 backward, out Vector3 edge, out float floorY, out Transform stage)
        {
            edge = default;
            floorY = 0f;
            stage = FindStage();
            if (stage == null)
                return false;

            MeshFilter filter = stage.GetComponent<MeshFilter>();
            Bounds mesh = filter != null && filter.sharedMesh != null
                ? filter.sharedMesh.bounds
                : new Bounds(Vector3.zero, Vector3.one);
            Vector3 center = stage.TransformPoint(mesh.center);
            Vector3 extent = stage.TransformVector(new Vector3(0f, 0f, mesh.extents.z));
            if (Vector3.Dot(extent, backward) < 0f)
                extent = -extent;

            edge = center + extent;
            Renderer renderer = stage.GetComponent<Renderer>();
            floorY = renderer != null ? renderer.bounds.max.y : center.y;
            return true;
        }

        static Transform FindStage()
        {
            GameObject floor = GameObject.Find("WalkFloor");
            if (floor != null)
                return floor.transform;

            GameObject ground = GameObject.Find("Ground");
            return ground != null ? ground.transform : null;
        }

        void Build()
        {
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Post";
            post.transform.SetParent(transform, false);
            post.transform.localPosition = new Vector3(0f, -0.6f, 0f);
            post.transform.localScale = new Vector3(0.08f, 1.2f, 0.08f);
            StripCollider(post);
            PrimitiveMaterialApplier.Apply(post, new Color(0.28f, 0.2f, 0.14f, 1f));

            var sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sign.name = "Sign";
            sign.transform.SetParent(transform, false);
            sign.transform.localScale = new Vector3(0.62f, 0.32f, 0.06f);
            PrimitiveMaterialApplier.Apply(sign, new Color(0.62f, 0.16f, 0.16f, 1f));
            _sign = sign.transform;
            _signScale = _sign.localScale;

            var label = new GameObject("Label");
            label.transform.SetParent(transform, false);
            label.transform.localPosition = new Vector3(0f, 0f, -0.04f);
            var text = label.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.text = "Salir";
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.rectTransform.sizeDelta = new Vector2(0.56f, 0.26f);
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.08f;
            text.fontSizeMax = 1.6f;
        }

        static Camera Headset()
        {
            return Camera.main;
        }

        static bool LooksAt(Camera camera, Transform sign)
        {
            Ray ray = new Ray(camera.transform.position, camera.transform.forward);
            if (!Physics.Raycast(ray, out RaycastHit hit, ReachMeters, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;

            return hit.transform == sign || hit.transform.IsChildOf(sign);
        }

        static void StripCollider(GameObject target)
        {
            Collider collider = target.GetComponent<Collider>();
            if (collider == null)
                return;

            if (Application.isPlaying)
                Destroy(collider);
            else
                DestroyImmediate(collider);
        }
    }
}
