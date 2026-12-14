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
    }
}
