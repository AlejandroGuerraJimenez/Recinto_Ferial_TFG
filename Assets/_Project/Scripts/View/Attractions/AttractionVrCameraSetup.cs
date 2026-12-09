using Fairground.View.Attractions.Rendering;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Forces opaque VR camera clear (skybox or solid). No passthrough.
    /// The default solid colour is the Blender preview sky, so the models sit against the same backdrop as the PNGs.
    /// </summary>
    public sealed class AttractionVrCameraSetup : MonoBehaviour
    {
        const float MinNearClip = 0.05f;

        [SerializeField] Camera targetCamera;
        [SerializeField] bool useSkybox;
        [SerializeField] Color solidBackground = new Color(0.73f, 0.88f, 1f, 1f);

        void Awake() => Apply();

        public void Configure(Camera camera, bool skybox)
        {
            targetCamera = camera;
            useSkybox = skybox;
            Apply();
        }

        public void Apply()
        {
            if (!ResolveCamera())
                return;

            if (useSkybox)
                ApplySkybox();
            else
                ApplySolidColor();

            ForceOpaqueRender();
        }

        bool ResolveCamera()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;

            return targetCamera != null;
        }

        void ApplySkybox()
        {
            targetCamera.clearFlags = CameraClearFlags.Skybox;
        }

        void ApplySolidColor()
        {
            targetCamera.clearFlags = CameraClearFlags.SolidColor;
            // Prefer the live Blender sky so a stale inspector colour cannot drift from the previews.
            var color = BlenderLighting.SkyBackground;
            color.a = 1f;
            solidBackground = color;
            targetCamera.backgroundColor = color;
        }

        void ForceOpaqueRender()
        {
            var color = targetCamera.backgroundColor;
            color.a = 1f;
            targetCamera.backgroundColor = color;
            targetCamera.opaqueSortMode = UnityEngine.Rendering.OpaqueSortMode.Default;

            // The Blender previews clip at 0.05. A 0.01 near plane costs depth precision, and the thin neon outlines and
            // lettering on the models (a few millimetres off the surface) start to flicker.
            if (targetCamera.nearClipPlane < MinNearClip)
                targetCamera.nearClipPlane = MinNearClip;
            // The URP asset has HDR off, like the Blender previews (Standard view transform, no bloom).
            targetCamera.allowHDR = false;

            if (targetCamera.GetUniversalAdditionalCameraData() is { } urp)
            {
                urp.renderType = CameraRenderType.Base;
                urp.requiresColorOption = CameraOverrideOption.Off;
                urp.requiresDepthOption = CameraOverrideOption.Off;
            }
        }
    }
}
