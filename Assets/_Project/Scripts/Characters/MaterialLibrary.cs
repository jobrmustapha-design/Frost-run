using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Cache de matériaux partagés : une couleur (+ émission) = un seul Material
    /// pour tout le jeu. Évite les fuites et maximise le batching SRP.
    /// URP OBLIGATOIRE : "Universal Render Pipeline/Lit" en priorité absolue.
    /// Le fallback Standard/Unlit n'existe que comme filet documenté si le
    /// package URP est absent du projet — jamais comme pipeline silencieux.
    /// </summary>
    public static class MaterialLibrary
    {
        private static readonly Dictionary<long, Material> Cache = new Dictionary<long, Material>();
        private static Shader _litShader;
        private static bool _shaderSearched;
        private static Material _particleMaterial;

        private static Shader LitShader
        {
            get
            {
                if (!_shaderSearched)
                {
                    _shaderSearched = true;
                    _litShader = Shader.Find("Universal Render Pipeline/Lit");
                    if (_litShader == null) _litShader = Shader.Find("Standard");
                    if (_litShader == null) _litShader = Shader.Find("Unlit/Color");
                }
                return _litShader;
            }
        }

        /// <summary>Matériau opaque partagé. emission &gt; 0 = halo lumineux (néon, or, fenêtres).</summary>
        public static Material Get(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.22f, false);
        }

        /// <summary>Variante métal/or : boucle de ceinture, étoile, couronne.</summary>
        public static Material GetMetallic(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0.85f, 0.5f, false);
        }

        /// <summary>Matériau transparent partagé (ombre au sol, halo, glace, cascade).</summary>
        public static Material GetTransparent(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.35f, true);
        }

        /// <summary>Matériau particules unique (blanc, teinté par startColor du système).</summary>
        public static Material GetParticle()
        {
            if (_particleMaterial != null) return _particleMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = LitShader;
            _particleMaterial = new Material(shader) { name = "PND_Particles" };
            _particleMaterial.hideFlags = HideFlags.DontSave;
            if (_particleMaterial.HasProperty("_BaseColor"))
                _particleMaterial.SetColor("_BaseColor", Color.white);
            if (_particleMaterial.HasProperty("_Color"))
                _particleMaterial.SetColor("_Color", Color.white);
            if (_particleMaterial.HasProperty("_TintColor"))
                _particleMaterial.SetColor("_TintColor", Color.white);
            return _particleMaterial;
        }

        private static Material GetInternal(Color color, float emission, float metallic, float smoothness, bool transparent)
        {
            if (!transparent) color.a = 1f;
            Color32 c = color;
            int emissionBucket = Mathf.Clamp(Mathf.RoundToInt(emission * 10f), 0, 63);
            int metallicBucket = Mathf.Clamp(Mathf.RoundToInt(metallic * 10f), 0, 15);
            int smoothBucket = Mathf.Clamp(Mathf.RoundToInt(smoothness * 10f), 0, 15);
            long key = ((long)c.r << 40) | ((long)c.g << 32) | ((long)c.b << 24) | ((long)c.a << 16)
                       | ((long)emissionBucket << 9) | ((long)metallicBucket << 5)
                       | ((long)smoothBucket << 1) | (transparent ? 1L : 0L);

            Material mat;
            if (Cache.TryGetValue(key, out mat) && mat != null) return mat;

            mat = new Material(LitShader)
            {
                name = "PND_" + c.r + "_" + c.g + "_" + c.b + (transparent ? "_T" : "") + (emission > 0f ? "_E" : ""),
                hideFlags = HideFlags.DontSave
            };

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (emission > 0f && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                Color e = color;
                e.a = 1f;
                mat.SetColor("_EmissionColor", e * emission);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            if (transparent)
            {
                // URP : surface transparente. Standard : mode Fade.
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 3f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }

            Cache[key] = mat;
            return mat;
        }
    }
}
