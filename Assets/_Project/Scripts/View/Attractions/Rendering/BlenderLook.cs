using UnityEngine;

namespace Fairground.View.Attractions.Rendering
{
    /// <summary>
    /// Builds Unity materials from the numbers the Blender scripts use, so a model looks the way it does in the
    /// Blender previews.
    /// <para>
    /// Blender stores colours as linear values. Unity treats every colour property as sRGB and converts it to
    /// linear on upload (the project is in linear colour space), so a Blender colour has to be encoded with
    /// <see cref="Encode"/> first or it comes out far too dark.
    /// </para>
    /// <para>
    /// Emission is the exception: <c>_EmissionColor</c> is an HDR property and Unity hands it to the shader as it is,
    /// without any gamma conversion (measured in this project: 0.25 set, 0.54 rendered when encoded). So emission is
    /// stored as the plain linear Blender value, and animating it is just scaling that value.
    /// </para>
    /// <para>
    /// Blender roughness becomes Unity smoothness as <c>1 - roughness</c>.
    /// </para>
    /// </summary>
    public static class BlenderLook
    {
        const string BaseColorProperty = "_BaseColor";
        static readonly int EmissionColorProperty = Shader.PropertyToID("_EmissionColor");
        const string SmoothnessProperty = "_Smoothness";
        const string MetallicProperty = "_Metallic";

        /// <summary>A Blender (linear) colour as the value a Unity colour property expects.</summary>
        public static Color Encode(Color linear) => linear.gamma;

        /// <summary>The Blender (linear) colour behind a value read back from a Unity colour property.</summary>
        public static Color Decode(Color property) => property.linear;

        /// <summary>
        /// Opaque (or already configured) lit material: base colour, roughness, metallic and an emission strength
        /// that multiplies the colour, like the Principled BSDF in the Blender scripts.
        /// </summary>
        public static Material Create(Color blenderColor, float roughness, float metallic = 0f, float emission = 0f)
        {
            Material shared = PrimitiveMaterialApplier.Shared(Encode(blenderColor));
            if (shared == null)
                return null;

            var material = new Material(shared);
            SetFloat(material, SmoothnessProperty, 1f - roughness);
            SetFloat(material, MetallicProperty, metallic);
            if (emission > 0f && material.HasProperty(EmissionColorProperty))
            {
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                SetEmission(material, Scale(blenderColor, emission));
            }

            return material;
        }

        /// <summary>Sets the emission of a material from a Blender (linear) colour, already multiplied by its strength. Stored as is.</summary>
        public static void SetEmission(Material material, Color linear)
        {
            if (PrepareEmission(material)) UpdateEmission(material, linear);
        }

        internal static bool PrepareEmission(Material material)
        {
            if (material == null || !material.HasProperty(EmissionColorProperty)) return false;
            material.EnableKeyword("_EMISSION");
            return true;
        }

        internal static void UpdateEmission(Material material, Color linear)
        {
            material.SetColor(EmissionColorProperty, new Color(linear.r, linear.g, linear.b, 1f));
        }

        /// <summary>The emission of a material (linear, as stored).</summary>
        public static Color GetEmission(Material material)
        {
            return material != null && material.HasProperty(EmissionColorProperty)
                ? material.GetColor(EmissionColorProperty)
                : Color.black;
        }

        /// <summary>The base colour of a material, back in linear space.</summary>
        public static Color GetBase(Material material)
        {
            if (material == null)
                return Color.white;

            return Decode(material.HasProperty(BaseColorProperty) ? material.GetColor(BaseColorProperty) : material.color);
        }

        /// <summary>
        /// Logs a material slot that fell through to the default (Body) paint. "body" itself is the default, so it is fine.
        /// A new Blender material that nobody mapped would otherwise silently come out as the cabinet colour.
        /// </summary>
        public static void WarnIfUnmapped(string paint, string materialName)
        {
            if (string.IsNullOrEmpty(materialName) || materialName.StartsWith("body"))
                return;

            Debug.LogWarning("[BlenderLook] " + paint + " has no paint for material '" + materialName + "'. Using Body.");
        }

        /// <summary><paramref name="color"/> times <paramref name="strength"/> on the RGB channels.</summary>
        public static Color Scale(Color color, float strength)
        {
            return new Color(color.r * strength, color.g * strength, color.b * strength, 1f);
        }

        static void SetFloat(Material material, string property, float value)
        {
            if (material.HasProperty(property))
                material.SetFloat(property, value);
        }
    }
}
