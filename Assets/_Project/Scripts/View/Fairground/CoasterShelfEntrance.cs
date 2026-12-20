using Fairground.Core.Planes;
using Fairground.View.Attractions.Rendering;
using TMPro;
using UnityEngine;

namespace Fairground.View
{
    /// <summary>
    /// Upright plane and bookshelf on the far edge of the world map.
    /// Aiming Entrar and confirming the trigger opens the roller-coaster workshop.
    /// </summary>
    sealed class CoasterShelfEntrance
    {
        static readonly Color PlaneFill = new Color(0.12f, 0.28f, 0.34f, 0.55f);
        static readonly Color Wood = new Color(0.42f, 0.28f, 0.16f, 1f);
        static readonly Color WoodDark = new Color(0.28f, 0.18f, 0.10f, 1f);
        static readonly Color Accent = new Color(0.20f, 0.86f, 0.95f, 1f);
        static readonly Color EnterColor = new Color(0.18f, 0.45f, 0.72f, 1f);
        static readonly Color EnterAimed = new Color(0.25f, 0.92f, 1f, 1f);

        Transform _root;
        Transform _enter;
        Transform _parent;
        Material _planeMaterial;
        Material _labelMaterial;
        float _boardWidth;
        float _boardDepth;
        bool _aimed;
        bool _confirmAimed;

        public bool Visible => _root != null;

        public void Attach(Transform parcelsRoot, float boardWidth, float boardDepth)
        {
            if (parcelsRoot == null || boardWidth < 0.05f || boardDepth < 0.05f)
            {
                Hide();
                return;
            }

            if (_root == null || _parent != parcelsRoot)
                Build(parcelsRoot);

            if (_root == null)
                return;

            if (Mathf.Abs(_boardWidth - boardWidth) > 0.001f || Mathf.Abs(_boardDepth - boardDepth) > 0.001f
                || _root.parent != parcelsRoot)
                Place(boardWidth, boardDepth);
        }

        public void Present(Ray? aim)
        {
            bool aimed = false;
            bool confirmed = false;
            if (aim.HasValue)
                TryPick(aim.Value, out aimed, out confirmed);

            if (_aimed == aimed && _confirmAimed == confirmed)
                return;

            _aimed = aimed;
            _confirmAimed = confirmed;
            PaintEnter();
            if (_root != null)
                _root.localScale = aimed ? Vector3.one * 1.04f : Vector3.one;
        }

        public bool TryPick(Ray ray, out bool aimed, out bool confirmed)
        {
            aimed = false;
            confirmed = false;
            if (_root == null)
                return false;

            if (!Physics.Raycast(ray, out var hit, 16f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;

            if (hit.collider.GetComponentInParent<CoasterShelfMarker>() == null)
                return false;

            aimed = true;
            confirmed = hit.collider.GetComponentInParent<EntryButton>() != null;
            return true;
        }

        public void Hide()
        {
            if (_root != null)
                Object.Destroy(_root.gameObject);

            Release(_planeMaterial);
            Release(_labelMaterial);
            _root = null;
            _enter = null;
            _parent = null;
            _planeMaterial = null;
            _labelMaterial = null;
            _boardWidth = 0f;
            _boardDepth = 0f;
            _aimed = false;
            _confirmAimed = false;
        }

        void Build(Transform parcelsRoot)
        {
            Hide();
            _parent = parcelsRoot;
            var root = new GameObject("CoasterShelf");
            root.transform.SetParent(parcelsRoot, false);
            root.AddComponent<CoasterShelfMarker>();
            _root = root.transform;

            BuildPlane(_root);
            BuildBookshelf(_root);
            BuildLabel(_root);
            BuildEnter(_root);
            FitCollider(_root);
        }

        void Place(float boardWidth, float boardDepth)
        {
            _boardWidth = boardWidth;
            _boardDepth = boardDepth;
            CoasterShelfLayout.Fit(boardWidth, boardDepth, out float width, out float height, out float depth);
            CoasterShelfLayout.Origin(boardWidth, boardDepth, depth, out float x, out float y, out float z, out float yaw);
            _root.localPosition = new Vector3(x, y, z);
            _root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            _root.localScale = Vector3.one;

            var plane = _root.Find("UprightPlane");
            if (plane != null)
            {
                plane.localPosition = new Vector3(0f, height * 0.5f, -depth * 0.55f);
                plane.localRotation = Quaternion.identity;
                plane.localScale = new Vector3(width * 1.15f, height * 1.12f, 1f);
            }

            var shelf = _root.Find("Bookshelf");
            if (shelf != null)
            {
                shelf.localPosition = Vector3.zero;
                shelf.localRotation = Quaternion.identity;
                shelf.localScale = new Vector3(width, height, depth);
            }

            var label = _root.Find("Label");
            if (label != null)
                label.localPosition = new Vector3(0f, height + 0.06f, 0f);

            if (_enter != null)
                _enter.localPosition = new Vector3(0f, height * 0.18f, depth * 0.95f);

            var box = _root.GetComponent<BoxCollider>();
            if (box != null)
            {
                box.center = new Vector3(0f, height * 0.52f, 0f);
                box.size = new Vector3(width * 1.2f, height * 1.2f, depth * 1.1f);
            }
        }

        void BuildPlane(Transform parent)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "UprightPlane";
            quad.transform.SetParent(parent, false);
            Object.Destroy(quad.GetComponent<Collider>());
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _planeMaterial = PlaneMaterial();
            if (_planeMaterial != null)
                renderer.sharedMaterial = _planeMaterial;
        }

        static void BuildBookshelf(Transform parent)
        {
            var shelf = new GameObject("Bookshelf");
            shelf.transform.SetParent(parent, false);

            Part(shelf.transform, "Back", new Vector3(0f, 0.5f, -0.42f), new Vector3(1f, 1f, 0.08f), WoodDark);
            Part(shelf.transform, "Left", new Vector3(-0.48f, 0.5f, 0f), new Vector3(0.06f, 1f, 1f), Wood);
            Part(shelf.transform, "Right", new Vector3(0.48f, 0.5f, 0f), new Vector3(0.06f, 1f, 1f), Wood);
            Part(shelf.transform, "Top", new Vector3(0f, 0.98f, 0f), new Vector3(1f, 0.06f, 1f), Wood);
            Part(shelf.transform, "Bottom", new Vector3(0f, 0.04f, 0f), new Vector3(1f, 0.08f, 1f), WoodDark);
            Part(shelf.transform, "ShelfLow", new Vector3(0f, 0.36f, 0f), new Vector3(0.9f, 0.04f, 0.92f), Wood);
            Part(shelf.transform, "ShelfHigh", new Vector3(0f, 0.66f, 0f), new Vector3(0.9f, 0.04f, 0.92f), Wood);
            Part(shelf.transform, "Car", new Vector3(0f, 0.46f, 0.08f), new Vector3(0.28f, 0.12f, 0.18f), Accent);
        }

        void BuildLabel(Transform parent)
        {
            var label = new GameObject("Label");
            label.transform.SetParent(parent, false);
            label.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var text = label.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.text = "Montaña rusa";
            text.fontSize = 0.18f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.outlineWidth = 0.2f;
            text.outlineColor = new Color32(0, 0, 0, 255);
            text.rectTransform.sizeDelta = new Vector2(0.7f, 0.12f);
            _labelMaterial = text.fontMaterial;
        }

        void BuildEnter(Transform parent)
        {
            var button = GameObject.CreatePrimitive(PrimitiveType.Cube);
            button.name = "Enter";
            button.transform.SetParent(parent, false);
            button.transform.localScale = new Vector3(0.22f, 0.07f, 0.03f);
            button.AddComponent<EntryButton>();
            _enter = button.transform;
            PaintEnter();

            var caption = new GameObject("EnterLabel");
            caption.transform.SetParent(button.transform, false);
            caption.transform.localPosition = new Vector3(0f, 0f, 0.6f);
            caption.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            caption.transform.localScale = new Vector3(
                1f / button.transform.localScale.x,
                1f / button.transform.localScale.y,
                1f / button.transform.localScale.z);
            var text = caption.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.text = "Entrar";
            text.fontSize = 0.045f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.rectTransform.sizeDelta = new Vector2(0.2f, 0.06f);
        }

        void PaintEnter()
        {
            if (_enter == null)
                return;

            PrimitiveMaterialApplier.Apply(_enter.gameObject, _confirmAimed || _aimed ? EnterAimed : EnterColor);
        }

        static void FitCollider(Transform root)
        {
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.28f, 0f);
            box.size = new Vector3(0.8f, 0.7f, 0.28f);
        }

        static void Part(Transform parent, string name, Vector3 position, Vector3 scale, Color color)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = name;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = position;
            piece.transform.localScale = scale;
            Object.Destroy(piece.GetComponent<Collider>());
            PrimitiveMaterialApplier.Apply(piece, color);
        }

        static Material PlaneMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (shader == null)
                return null;

            var material = new Material(shader);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", PlaneFill);
            material.color = PlaneFill;
            if (material.HasProperty("_Cull"))
                material.SetFloat("_Cull", 0f);
            if (material.HasProperty("_Surface"))
                material.SetFloat("_Surface", 1f);
            return material;
        }

        static void Release(Object asset)
        {
            if (asset == null)
                return;

            if (Application.isPlaying)
                Object.Destroy(asset);
            else
                Object.DestroyImmediate(asset);
        }
    }

    /// <summary>
    /// Marks the upright coaster shelf so a map parcel is not picked by mistake.
    /// </summary>
    sealed class CoasterShelfMarker : MonoBehaviour
    {
    }
}
