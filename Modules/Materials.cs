using UnityEngine;

namespace TerminusSurvivor.Modules
{
    internal static class Materials
    {
        static Shader hopooShader;

        static Shader HopooShader
        {
            get
            {
                if (!hopooShader)
                    hopooShader = RoR2.LegacyResourcesAPI.Load<Shader>("Shaders/Deferred/HGStandard");
                return hopooShader;
            }
        }

        internal static Material SetHopooMaterial(this Material material)
        {
            if (!material || !HopooShader)
                return material;
            string shaderName = material.shader ? material.shader.name.ToLowerInvariant() : string.Empty;
            if (!shaderName.StartsWith("standard") && !shaderName.StartsWith("autodesk"))
                return material;

            bool hasNormal = material.IsKeywordEnabled("_NORMALMAP");
            float bumpScale = hasNormal ? material.GetFloat("_BumpScale") : 1f;
            bool hasEmission = material.IsKeywordEnabled("_EMISSION");
            Color emissionColor = hasEmission ? material.GetColor("_EmissionColor") : Color.black;

            material.shader = HopooShader;
            material.EnableKeyword("DITHER");

            if (hasNormal)
            {
                material.SetFloat("_NormalStrength", bumpScale);
                material.SetTexture("_NormalTex", material.GetTexture("_BumpMap"));
            }
            if (hasEmission)
            {
                material.SetColor("_EmColor", emissionColor);
                material.SetFloat("_EmPower", 1f);
            }
            return material;
        }

        /// <summary>
        /// The look Drogoz and Mal'Damba apply after the shader swap. Terminus's
        /// textures are very dark, so the brightness lift matters.
        /// </summary>
        internal static Material ApplyCharacterLook(this Material material, float brightness = 1.35f)
        {
            if (!material)
                return material;
            if (material.HasProperty("_NormalStrength"))
                material.SetFloat("_NormalStrength", 0.55f);
            if (material.HasProperty("_SpecularStrength"))
                material.SetFloat("_SpecularStrength", 0.08f);
            if (material.HasProperty("SpecularExponent"))
                material.SetFloat("SpecularExponent", 12f);
            if (material.HasProperty("_Color"))
            {
                Color color = material.GetColor("_Color");
                color.r = Mathf.Clamp01(color.r * brightness);
                color.g = Mathf.Clamp01(color.g * brightness);
                color.b = Mathf.Clamp01(color.b * brightness);
                material.SetColor("_Color", color);
            }
            return material;
        }
    }
}
