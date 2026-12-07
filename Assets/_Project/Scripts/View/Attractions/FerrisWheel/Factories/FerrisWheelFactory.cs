using UnityEngine;

namespace Fairground.View.Attractions.FerrisWheel.Factories
{
    /// <summary>
    /// Builds the wheel from the Blender meshes: the standing frame and deck, the turning wheel, and the pods hung
    /// on its hinge pins. Moving parts have no colliders so the spin does not fight physics.
    /// </summary>
    public sealed class FerrisWheelFactory
    {
        public const string RootName = "FerrisWheel";

        public FerrisWheelRigView Create()
        {
            var root = new GameObject(RootName);
            var paint = new FerrisWheelPaint();

            FerrisWheelParts.Spawn(root.transform, FerrisWheelLayout.ModelFolder, "Frame", "Frame", Vector3.zero, paint);

            var wheel = new GameObject("Wheel");
            wheel.transform.SetParent(root.transform, false);
            FerrisWheelParts.Spawn(wheel.transform, FerrisWheelLayout.ModelFolder, "Wheel", "WheelModel", Vector3.zero, paint);
            Transform[] cabins = CreateCabins(wheel.transform, paint);

            root.AddComponent<FerrisWheelNeonView>().Configure(paint);
            var rig = root.AddComponent<FerrisWheelRigView>();
            rig.Configure(wheel.transform, cabins);
            return rig;
        }

        public void EnsureLighting()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.86f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.42f, 0.4f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.16f, 0.12f, 1f);
            RenderSettings.ambientIntensity = 1f;

            if (Object.FindAnyObjectByType<Light>() != null)
                return;

            var lightGo = new GameObject("Sun");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.96f, 0.88f, 1f);
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
        }

        /// <summary>
        /// One pivot per pod, on its hinge pin. The pod hangs from the pivot and the rider's feet are at the seat.
        /// </summary>
        static Transform[] CreateCabins(Transform wheel, FerrisWheelPaint paint)
        {
            int count = FerrisWheelLayout.PodCount;
            var cabins = new Transform[count];
            float step = Mathf.PI * 2f / count;
            for (int i = 0; i < count; i++)
            {
                float angle = step * i;
                var pivot = new GameObject("Cabin" + i);
                pivot.transform.SetParent(wheel, false);
                pivot.transform.localPosition = new Vector3(
                    Mathf.Cos(angle) * FerrisWheelLayout.HingeRadius,
                    Mathf.Sin(angle) * FerrisWheelLayout.HingeRadius,
                    FerrisWheelLayout.PodPlaneZ);

                FerrisWheelParts.Spawn(pivot.transform, FerrisWheelLayout.ModelFolder, "Pod", "Pod", Vector3.zero, paint);

                var seat = new GameObject(FerrisWheelTicketBooth.SeatName);
                seat.transform.SetParent(pivot.transform, false);
                seat.transform.localPosition = FerrisWheelLayout.PodSeatLocal;
                cabins[i] = pivot.transform;
            }

            return cabins;
        }
    }
}
