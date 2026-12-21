using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Fairground.View.Attractions.Rendering
{
    /// <summary>
    /// Studio lighting that matches Blender Solid / Material Preview: dark cool ambient, a key from upper-left,
    /// a weak fill, soft shadows, and a gradient reflection cubemap. Pair with URP SSAO for the cavity look.
    /// <para>
    /// This replaced the earlier EEVEE preview rig (flat sky × 1.1 + sun + cyan/warm area spots), which washed the
    /// cabinets out compared to the viewport look.
    /// </para>
    /// </summary>
    public static class BlenderLighting
    {
        const string HubSceneName = "Fairground";
        const string FillLightName = "StudioFill";

        // Blender Solid viewport grey (~theme background), as an sRGB camera clear colour.
        static readonly Color ViewportGreySrgb = new Color(0.22f, 0.22f, 0.24f, 1f);

        // Linear ambient: cool and low so navy body stays dark and orange/cyan pop.
        static readonly Color AmbientLinear = new Color(0.10f, 0.11f, 0.14f, 1f);

        // Studio key: upper-left-front. Pitch/yaw in the same Blender-light convention as before.
        const float KeyPitchDegrees = 50f;
        const float KeyYawDegrees = -35f;
        const float KeyIntensity = 1.15f;

        // Soft fill from the opposite side, no shadows.
        const float FillPitchDegrees = 70f;
        const float FillYawDegrees = 140f;
        const float FillIntensity = 0.28f;

        // Gradient cubemap (linear). Top brighter than sides; bottom darker — like a studio HDRI.
        static readonly Color ReflectionTop = new Color(0.55f, 0.58f, 0.65f, 1f);
        static readonly Color ReflectionEquator = new Color(0.22f, 0.24f, 0.28f, 1f);
        static readonly Color ReflectionBottom = new Color(0.06f, 0.06f, 0.07f, 1f);

        static Cubemap _reflection;

        /// <summary>Kept so factories can still call the old API; Studio look does not use EEVEE stage spots.</summary>
        public readonly struct Lamp
        {
            public readonly Vector3 Position;
            public readonly float PitchDegrees;
            public readonly float YawDegrees;
            public readonly float Watts;
            public readonly Color Color;

            public Lamp(Vector3 position, float pitchDegrees, float yawDegrees, float watts, Color color)
            {
                Position = position;
                PitchDegrees = pitchDegrees;
                YawDegrees = yawDegrees;
                Watts = watts;
                Color = color;
            }
        }

        /// <summary>Kept for factory call sites; <see cref="AddStageLamps"/> is a no-op under Studio lighting.</summary>
        public readonly struct StageLamps
        {
            public readonly Lamp Kicker;
            public readonly Lamp Fill;

            public StageLamps(Lamp kicker, Lamp fill)
            {
                Kicker = kicker;
                Fill = fill;
            }
        }

        public static readonly StageLamps Balloon = default;
        public static readonly StageLamps Arcade = default;
        public static readonly StageLamps DuckBooth = default;
        public static readonly StageLamps TicketBooth = default;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == HubSceneName)
                ApplyEnvironment(shadows: false);
        }

        /// <summary>Studio ambient, reflections, key and fill — the Solid / Material Preview look.</summary>
        public static void ApplyEnvironment(bool shadows = true)
        {
            ApplySky();
            ConfigureKey(shadows);
            ConfigureFill();
        }

        /// <summary>Dark cool ambient and the studio gradient cubemap.</summary>
        public static void ApplySky()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = BlenderLook.Encode(AmbientLinear);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = StudioReflection();
            RenderSettings.reflectionIntensity = 0.85f;
        }

        /// <summary>
        /// Former EEVEE kicker/fill spots. Unused in Studio mode; kept so machine factories need no edits.
        /// </summary>
        public static void AddStageLamps(Transform model, StageLamps lamps)
        {
            // Studio Solid / Material Preview does not use the cyan/warm area lights of the EEVEE preview rig.
        }

        /// <summary>Solid viewport grey as a camera clear colour (sRGB).</summary>
        public static Color SkyBackground => ViewportGreySrgb;

        /// <summary>
        /// Direction a Blender light with this X and Z Euler rotation shines in, in Unity space. Blender lights shine
        /// along their local -Z; Blender (x, y, z) is Unity (-x, z, -y).
        /// </summary>
        public static Vector3 BlenderDirection(float pitchDegrees, float yawDegrees)
        {
            float pitch = pitchDegrees * Mathf.Deg2Rad;
            float yaw = yawDegrees * Mathf.Deg2Rad;
            return new Vector3(
                Mathf.Sin(pitch) * Mathf.Sin(yaw),
                -Mathf.Cos(pitch),
                -Mathf.Sin(pitch) * Mathf.Cos(yaw));
        }

        static void ConfigureKey(bool shadows)
        {
            Light key = RenderSettings.sun;
            if (key == null || key.type != LightType.Directional)
                key = FindDirectionalLight(excludeName: FillLightName);

            if (key == null)
            {
                var go = new GameObject("StudioKey");
                key = go.AddComponent<Light>();
                key.type = LightType.Directional;
            }

            key.color = Color.white;
            key.intensity = KeyIntensity;
            key.shadows = KeyShadows(shadows);
            key.shadowStrength = 0.75f;
            key.shadowBias = 0.05f;
            key.shadowNormalBias = 0.4f;
            key.transform.rotation = Quaternion.LookRotation(BlenderDirection(KeyPitchDegrees, KeyYawDegrees));
            RenderSettings.sun = key;
        }

        /// <summary>
        /// Quest uses hard shadows so booths stay playable without the soft-shadow cost.
        /// The hub still passes <c>shadows: false</c> and keeps the key unshadowed.
        /// </summary>
        static LightShadows KeyShadows(bool shadows)
        {
            if (!shadows)
                return LightShadows.None;

            if (Application.platform == RuntimePlatform.Android)
                return LightShadows.Hard;

            return LightShadows.Soft;
        }

        static void ConfigureFill()
        {
            Light fill = FindNamedDirectional(FillLightName);
            if (fill == null)
            {
                var go = new GameObject(FillLightName);
                fill = go.AddComponent<Light>();
                fill.type = LightType.Directional;
            }

            fill.color = new Color(0.75f, 0.82f, 1f, 1f);
            fill.intensity = FillIntensity;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.LookRotation(BlenderDirection(FillPitchDegrees, FillYawDegrees));
        }

        static Light FindNamedDirectional(string name)
        {
            Light[] lights = Object.FindObjectsByType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                Light light = lights[i];
                if (light != null && light.type == LightType.Directional && light.gameObject.name == name)
                    return light;
            }

            return null;
        }

        static Light FindDirectionalLight(string excludeName)
        {
            Light[] lights = Object.FindObjectsByType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                Light light = lights[i];
                if (light == null || light.type != LightType.Directional)
                    continue;
                if (!string.IsNullOrEmpty(excludeName) && light.gameObject.name == excludeName)
                    continue;
                return light;
            }

            return null;
        }

        static Cubemap StudioReflection()
        {
            if (_reflection != null)
                return _reflection;

            const int size = 32;
            var cubemap = new Cubemap(size, TextureFormat.RGBAHalf, true) { name = "StudioReflection" };
            for (int face = 0; face < 6; face++)
            {
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Vector3 direction = DirectionOf((CubemapFace)face, x, y, size);
                        float t = direction.y * 0.5f + 0.5f;
                        Color colour = t > 0.5f
                            ? Color.Lerp(ReflectionEquator, ReflectionTop, (t - 0.5f) * 2f)
                            : Color.Lerp(ReflectionBottom, ReflectionEquator, t * 2f);
                        pixels[y * size + x] = colour;
                    }
                }

                cubemap.SetPixels(pixels, (CubemapFace)face);
            }

            cubemap.Apply(true, true);
            _reflection = cubemap;
            return _reflection;
        }

        static Vector3 DirectionOf(CubemapFace face, int x, int y, int size)
        {
            float u = (x + 0.5f) / size * 2f - 1f;
            float v = (y + 0.5f) / size * 2f - 1f;
            switch (face)
            {
                case CubemapFace.PositiveX: return new Vector3(1f, -v, -u).normalized;
                case CubemapFace.NegativeX: return new Vector3(-1f, -v, u).normalized;
                case CubemapFace.PositiveY: return new Vector3(u, 1f, v).normalized;
                case CubemapFace.NegativeY: return new Vector3(u, -1f, -v).normalized;
                case CubemapFace.PositiveZ: return new Vector3(u, -v, 1f).normalized;
                default: return new Vector3(-u, -v, -1f).normalized;
            }
        }
    }
}
