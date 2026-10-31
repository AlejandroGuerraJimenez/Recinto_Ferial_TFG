using Fairground.View.Attractions.PunchingBall;
using Fairground.View.Attractions.Rendering;
using UnityEngine;

namespace Fairground.View.Attractions.PunchingBall.Factories
{
    /// <summary>
    /// Score column on the front of the boxer. The puck still rises with the punch.
    /// </summary>
    public sealed class PunchPowerMeterFactory
    {
        const float MinY = 0.72f;
        const float MaxY = 1.85f;

        public PunchPowerMeterView Create()
        {
            var root = new GameObject("PowerMeter");
            root.transform.position = new Vector3(-0.72f, 0f, 2.7f);

            CreateBase(root.transform);
            CreateTower(root.transform);
            Transform puck = CreatePuck(root.transform);
            CreateBell(root.transform);

            var meter = root.AddComponent<PunchPowerMeterView>();
            meter.Configure(puck, MinY, MaxY);
            return meter;
        }

        static void CreateBase(Transform parent)
        {
            var baseGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseGo.name = "MeterBase";
            baseGo.transform.SetParent(parent, false);
            baseGo.transform.localPosition = new Vector3(0f, 0.58f, 0f);
            baseGo.transform.localScale = new Vector3(0.28f, 0.08f, 0.06f);
            PrimitiveMaterialApplier.Apply(baseGo, new Color(0.1f, 0.1f, 0.12f, 1f));
            DestroyCollider(baseGo);
        }

        static void CreateTower(Transform parent)
        {
            var tower = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tower.name = "Tower";
            tower.transform.SetParent(parent, false);
            tower.transform.localPosition = new Vector3(0f, 1.28f, 0f);
            tower.transform.localScale = new Vector3(0.16f, 1.35f, 0.05f);
            PrimitiveMaterialApplier.Apply(tower, new Color(0.12f, 0.12f, 0.16f, 1f));
            DestroyCollider(tower);
        }

        static Transform CreatePuck(Transform parent)
        {
            var puck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            puck.name = "Puck";
            puck.transform.SetParent(parent, false);
            puck.transform.localPosition = new Vector3(0f, MinY, 0f);
            puck.transform.localScale = new Vector3(0.2f, 0.035f, 0.035f);
            PrimitiveMaterialApplier.Apply(puck, new Color(0.95f, 0.78f, 0.12f, 1f));
            DestroyCollider(puck);
            return puck.transform;
        }

        static void CreateBell(Transform parent)
        {
            var bell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bell.name = "Bell";
            bell.transform.SetParent(parent, false);
            bell.transform.localPosition = new Vector3(0f, MaxY + 0.08f, 0f);
            bell.transform.localScale = Vector3.one * 0.1f;
            PrimitiveMaterialApplier.Apply(bell, new Color(0.9f, 0.85f, 0.25f, 1f));
            DestroyCollider(bell);
        }

        static void DestroyCollider(GameObject target)
        {
            var collider = target.GetComponent<Collider>();
            if (collider != null)
                Object.Destroy(collider);
        }
    }
}
