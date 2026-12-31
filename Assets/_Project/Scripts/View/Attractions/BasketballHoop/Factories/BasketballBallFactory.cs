using Fairground.View.Attractions;
using Fairground.View.Attractions.Rendering;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fairground.View.Attractions.BasketballHoop.Factories
{
    /// <summary>
    /// Factory: builds inactive throwable basketball templates.
    /// </summary>
    public sealed class BasketballBallFactory
    {
        static readonly Color BallColor = new Color(0.92f, 0.42f, 0.08f, 1f);

        public BasketballBallView CreateTemplate()
        {
            var root = CreateSphere();
            ConfigureCollider(root.GetComponent<SphereCollider>());
            ConfigureBody(root.AddComponent<Rigidbody>());
            ConfigureGrab(root.AddComponent<XRGrabInteractable>());
            // Rim is ~3 m ahead and above the hand. Scale keeps a hard shot faster
            // than a soft one; the arc fills in a flat swing so it can reach the rim.
            root.AddComponent<HeldThrowRelease>().Configure(3f, 12f, 0.38f);
            return root.AddComponent<BasketballBallView>();
        }

        static GameObject CreateSphere()
        {
            // Same ball the machine's ramp is stocked with (RampBall.fbx), so the one you grab looks like the others.
            GameObject source = Resources.Load<GameObject>("Models/BasketballMachine/RampBall");
            MeshFilter sourceMesh = source != null ? source.GetComponentInChildren<MeshFilter>() : null;
            if (sourceMesh == null || sourceMesh.sharedMesh == null)
                return CreatePrimitiveBall();

            var root = new GameObject("BasketballTemplate");
            GameObject visual = Object.Instantiate(source, root.transform, false);
            visual.name = "Ball";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            Collider[] colliders = visual.GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
                Object.Destroy(colliders[i]);

            var shell = root.AddComponent<SphereCollider>();
            shell.radius = BasketballHoopLayout.RampBallRadius;
            AttractionPhysicsLayers.MarkThrowable(root);
            BasketballMachineFactory.PaintBall(visual);
            root.SetActive(false);
            return root;
        }

        static GameObject CreatePrimitiveBall()
        {
            var root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            root.name = "BasketballTemplate";
            root.transform.localScale = Vector3.one * 0.22f;
            AttractionPhysicsLayers.MarkThrowable(root);
            root.SetActive(false);
            PrimitiveMaterialApplier.Apply(root, BallColor);
            AddSeam(root.transform, new Vector3(0f, 0f, 90f));
            AddSeam(root.transform, new Vector3(90f, 0f, 0f));
            AddSeam(root.transform, new Vector3(0f, 0f, 40f));
            return root;
        }

        static void AddSeam(Transform ball, Vector3 euler)
        {
            var seam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            seam.name = "Seam";
            seam.transform.SetParent(ball, false);
            seam.transform.localRotation = Quaternion.Euler(euler);
            seam.transform.localScale = new Vector3(0.035f, 0.52f, 0.035f);
            PrimitiveMaterialApplier.Apply(seam, new Color(0.08f, 0.07f, 0.06f, 1f));
            var collider = seam.GetComponent<Collider>();
            if (collider != null)
                Object.Destroy(collider);
        }

        static void ConfigureCollider(SphereCollider collider)
        {
            var material = new PhysicsMaterial("Basketball")
            {
                // Average, not Maximum: the machine's ramp and the ground have no bounce of their own, so a ball
                // that drops out of the net settles on the ramp instead of hopping over the rails.
                bounciness = 0.5f,
                dynamicFriction = 0.45f,
                staticFriction = 0.45f,
                bounceCombine = PhysicsMaterialCombine.Average,
                frictionCombine = PhysicsMaterialCombine.Average,
            };
            collider.material = material;
        }

        static void ConfigureBody(Rigidbody body)
        {
            body.mass = 0.62f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        static void ConfigureGrab(XRGrabInteractable grab) => HeldThrowGrab.Apply(grab);
    }
}
