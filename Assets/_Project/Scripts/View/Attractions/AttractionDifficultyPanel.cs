using Fairground.Core.Attractions;
using Fairground.View.Attractions.Rendering;
using Fairground.ViewModel;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Mode sign on the right edge of the stage.
    /// Aiming it and pressing the trigger flips easy and hard.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AttractionDifficultyPanel : MonoBehaviour
    {
        const float SignHeightMeters = 1.2f;
        const float EdgeInsetMeters = 0.55f;
        const float ReachMeters = 24f;

        static readonly Color EasyColor = new Color(0.18f, 0.55f, 0.28f, 1f);
        static readonly Color HardColor = new Color(0.62f, 0.18f, 0.18f, 1f);

        Transform _rig;
        Transform _sign;
        Vector3 _signScale;
        TextMeshPro _label;
        FairgroundVisitState _visit;
        AttractionDifficulty _mode = AttractionDifficulty.Easy;
        bool _placed;
        InputAction _select;

        public static void Attach(GameObject xrOrigin)
        {
            if (xrOrigin == null)
                return;

            var root = new GameObject("DifficultyPanel");
            root.transform.SetParent(xrOrigin.transform, false);
            var panel = root.AddComponent<AttractionDifficultyPanel>();
            panel._rig = xrOrigin.transform;
        }

        void OnEnable()
        {
            _select = new InputAction("DifficultySign", InputActionType.Button);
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

            _mode = _mode == AttractionDifficulty.Hard
                ? AttractionDifficulty.Easy
                : AttractionDifficulty.Hard;
            _visit?.SetDifficulty(_mode);
            Paint();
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
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            Transform stage = null;
            if (!TryStageEdge(right, out Vector3 edge, out float floorY, out stage))
            {
                edge = camera.transform.position + right * 2f;
                floorY = _rig.position.y;
            }

            Transform anchor = stage != null && stage.parent != null ? stage.parent : _rig;
            transform.SetParent(anchor, false);

            Vector3 world = edge - right * EdgeInsetMeters;
            world.y = floorY + SignHeightMeters;
            transform.SetPositionAndRotation(world, Quaternion.LookRotation(right, Vector3.up));
            ReadMode();
            Build();
            _placed = true;
            return true;
        }

        void ReadMode()
        {
            _mode = AttractionDifficulty.Easy;
            if (!FairgroundVisit.TryReceive(out _visit) || _visit == null)
                return;

            if (_visit.PendingDifficulty == AttractionDifficulty.Hard)
                _mode = AttractionDifficulty.Hard;
        }

        static Vector3 Flat(Vector3 direction)
        {
            direction.y = 0f;
            return direction;
        }

        /// <summary>
        /// Right rim of the booth pad, on the player's right.
        /// </summary>
        static bool TryStageEdge(Vector3 right, out Vector3 edge, out float floorY, out Transform stage)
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
            Vector3 extent = stage.TransformVector(new Vector3(mesh.extents.x, 0f, 0f));
            if (Vector3.Dot(extent, right) < 0f)
                extent = -extent;

            edge = center + extent;
            Renderer renderer = stage.GetComponent<Renderer>();
            floorY = renderer != null ? renderer.bounds.max.y : center.y;
            return true;
        }

        static Transform FindStage()
        {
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
            sign.transform.localScale = new Vector3(0.72f, 0.36f, 0.06f);
            _sign = sign.transform;
            _signScale = _sign.localScale;

            var label = new GameObject("Label");
            label.transform.SetParent(transform, false);
            label.transform.localPosition = new Vector3(0f, 0f, -0.04f);
            _label = label.AddComponent<TextMeshPro>();
            _label.font = TmpFontResolver.Font();
            _label.alignment = TextAlignmentOptions.Center;
            _label.color = Color.white;
            _label.rectTransform.sizeDelta = new Vector2(0.66f, 0.3f);
            _label.enableAutoSizing = true;
            _label.fontSizeMin = 0.08f;
            _label.fontSizeMax = 1.4f;
            Paint();
        }

        void Paint()
        {
            bool hard = _mode == AttractionDifficulty.Hard;
            PrimitiveMaterialApplier.Apply(_sign.gameObject, hard ? HardColor : EasyColor);
            if (_label != null)
                _label.text = hard ? "Difícil" : "Fácil";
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
