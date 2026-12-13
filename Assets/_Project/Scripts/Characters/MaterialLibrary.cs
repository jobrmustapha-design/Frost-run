using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Cache de matériaux partagés : une combinaison (couleur, surface,
    /// émission) = un seul Material pour tout le jeu. Évite les fuites et
    /// maximise le batching SRP.
    /// URP OBLIGATOIRE : "Universal Render Pipeline/Lit" en priorité absolue.
    /// Le fallback Standard/Unlit n'existe que comme filet documenté si le
    /// package URP est absent du projet — jamais comme pipeline silencieux.
    ///
    /// Nuances « cartoon premium » (rugosité = 1 - smoothness) :
    ///  fourrure très mate, tissu mat, peau douce satinée, cuir semi-brillant,
    ///  métal/or poli, glace quasi miroir. L'émission est bornée pour ne
    ///  jamais brûler l'image (halo contrôlé, pas de néon agressif par défaut).
    /// </summary>
    public static class MaterialLibrary
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static Shader _litShader;
        private static bool _shaderSearched;
        private static Material _particleMaterial;

        /// <summary>Borne haute d'émission : au-delà, le bloom écrase les détails.</summary>
        public const float MaxEmission = 2.5f;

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

        /// <summary>Matériau opaque partagé, fini tissu mat. emission &gt; 0 = halo contrôlé.</summary>
        public static Material Get(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.28f, false);
        }

        /// <summary>Fourrure / peluche : quasi aucune spéculaire, blanc qui reste doux.</summary>
        public static Material GetFur(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.07f, false);
        }

        /// <summary>Tissu (manteau, écharpe, hotte) : mat avec un léger reflet de bord.</summary>
        public static Material GetFabric(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.20f, false);
        }

        /// <summary>Peau cartoon : satinée, jamais plastique brillant.</summary>
        public static Material GetSkin(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.38f, false);
        }

        /// <summary>Cuir (ceinture, bottes, bretelles) : semi-brillant, reflets doux.</summary>
        public static Material GetLeather(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0.05f, 0.46f, false);
        }

        /// <summary>Surface laquée / plastique premium (jouets, cadeaux, yeux).</summary>
        public static Material GetGlossy(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.68f, false);
        }

        /// <summary>Variante métal/or poli : boucle de ceinture, étoile, grelots.</summary>
        public static Material GetMetallic(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0.90f, 0.62f, false);
        }

        /// <summary>Or chaud : métal poli + pointe d'émission pour rester lisible de dos.</summary>
        public static Material GetGold(Color color, float emission = 0.18f)
        {
            return GetInternal(color, emission, 0.92f, 0.66f, false);
        }

        /// <summary>Glace opaque : très lisse, reflet froid, émission faible optionnelle.</summary>
        public static Material GetIce(Color color, float emission = 0.10f)
        {
            return GetInternal(color, emission, 0.10f, 0.88f, false);
        }

        /// <summary>
        /// Surface libre pour les cas particuliers. smoothness/metallic bornés
        /// [0..1], émission bornée [0..MaxEmission], le tout quantifié pour le cache.
        /// </summary>
        public static Material GetSurface(Color color, float smoothness, float metallic = 0f,
            float emission = 0f, bool transparent = false)
        {
            return GetInternal(color, emission, metallic, smoothness, transparent);
        }

        /// <summary>Matériau transparent partagé (ombre au sol, halo, glace, cascade).</summary>
        public static Material GetTransparent(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.42f, true);
        }

        /// <summary>Glace transparente : alpha conservé, reflet quasi miroir.</summary>
        public static Material GetIceTransparent(Color color, float emission = 0.12f)
        {
            return GetInternal(color, emission, 0.10f, 0.92f, true);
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

        private static Material GetInternal(Color color, float emission, float metallic,
            float smoothness, bool transparent)
        {
            if (!transparent) color.a = 1f;
            emission = Mathf.Clamp(emission, 0f, MaxEmission);
            metallic = Mathf.Clamp01(metallic);
            smoothness = Mathf.Clamp01(smoothness);

            Color32 c = color;
            // Quantification fine (pas de 0,05) : deux finis proches partagent
            // le même matériau, deux finis distincts ne collisionnent jamais.
            int eBucket = Mathf.RoundToInt(emission * 20f);
            int mBucket = Mathf.RoundToInt(metallic * 20f);
            int sBucket = Mathf.RoundToInt(smoothness * 20f);
            string key = c.r + "," + c.g + "," + c.b + "," + c.a
                       + "|" + eBucket + "|" + mBucket + "|" + sBucket
                       + (transparent ? "|T" : "|O");

            Material mat;
            if (Cache.TryGetValue(key, out mat) && mat != null) return mat;

            mat = new Material(LitShader)
            {
                name = "PND_" + c.r + "_" + c.g + "_" + c.b
                     + "_S" + sBucket + "_M" + mBucket
                     + (transparent ? "_T" : "") + (emission > 0f ? "_E" + eBucket : ""),
                hideFlags = HideFlags.DontSave
            };

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            // Reflets d'environnement pleins : l'or et la glace en dépendent.
            if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 1f);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 1f);
            if (mat.HasProperty("_OcclusionStrength")) mat.SetFloat("_OcclusionStrength", 1f);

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
                if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }

            Cache[key] = mat;
            return mat;
        }
    }
}
