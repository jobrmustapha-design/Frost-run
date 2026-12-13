using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Cache de matériaux partagés : une combinaison (couleur, surface,
    /// émission, texture) = un seul Material pour tout le jeu. Évite les
    /// fuites et maximise le batching SRP.
    /// URP OBLIGATOIRE : "Universal Render Pipeline/Lit" en priorité absolue.
    /// Le fallback Standard/Unlit n'existe que comme filet documenté si le
    /// package URP est absent du projet — jamais comme pipeline silencieux.
    ///
    /// Finis PBR « cartoon premium » (rugosité = 1 - smoothness) :
    ///  fourrure quasi mate sans reflet d'environnement, tissu mat texturé,
    ///  peau satinée, cuir semi-brillant diélectrique, laqué premium,
    ///  or/métal vrais (metallic 1, smoothness 0.75 — ils réfléchissent la
    ///  cubemap nuit générée par GameBootstrap), glace quasi miroir
    ///  diélectrique avec micro-facettes, neige scintillante, bois veiné.
    ///
    /// Émission : renforcée x1.35 (bornée) pour que guirlandes, étoiles et
    /// halos accrochent le Bloom HDR sans brûler l'image sous ACES.
    /// Textures procédurales (bruit tuilable) générées une fois, mises en
    /// cache : micro-grain sur les surfaces génériques, neige, bois, glace,
    /// tissu. Contraste volontairement faible : la couleur reste reine.
    /// </summary>
    public static class MaterialLibrary
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static Shader _litShader;
        private static bool _shaderSearched;
        private static Material _particleMaterial;

        /// <summary>Borne haute d'émission effective : au-delà, le bloom
        /// écrase les détails même sous ACES.</summary>
        public const float MaxEmission = 3.2f;

        /// <summary>Renfort d'émission appliqué aux valeurs demandées par
        /// les factories (calibrées avant le Bloom HDR).</summary>
        private const float EmissionBoost = 1.35f;

        // Variantes de texture procédurale (font partie de la clé de cache).
        private const int TexNone = 0;
        private const int TexMicroGrain = 1;
        private const int TexSnow = 2;
        private const int TexWood = 3;
        private const int TexIce = 4;
        private const int TexFabric = 5;
        private const int TexCandy = 6;
        private const int TexKnit = 7;
        private const int TexHair = 8;
        private const int TexQuilt = 9;
        private const int TexSkin = 10;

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

        /// <summary>Matériau opaque partagé, fini satiné micro-grainé.
        /// emission &gt; 0 = halo contrôlé (renforcé pour le Bloom).</summary>
        public static Material Get(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.32f, false, 0.85f, TexMicroGrain);
        }

        /// <summary>Fourrure / peluche : quasi aucune spéculaire, reflets
        /// d'environnement coupés pour rester douce et mate.</summary>
        public static Material GetFur(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.06f, false, 0.30f, TexNone);
        }

        /// <summary>Tissu (manteau, écharpe, hotte) : mat, micro-texture
        /// tissée, léger reflet de bord.</summary>
        public static Material GetFabric(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.18f, false, 0.50f, TexFabric);
        }

        /// <summary>
        /// Peau cartoon « fluide et jolie » (V3 détails héros) : subsurface
        /// APPROCHÉ sans shader custom (batching SRP préservé) —
        ///  - albédo légèrement réchauffé vers la pêche (ou givré vers le
        ///    bleu pâle pour Givre, dont la « peau » est froide) ;
        ///  - émission plancher très basse teintée peau : elle relève les
        ///    ombres en chaud, comme la lumière qui traverse une joue —
        ///    c'est ce qui tue l'aspect plastique/artificiel du Lit brut ;
        ///  - smoothness basse (0,34) + reflets d'environnement contenus :
        ///    un sheen doux et large, jamais un point spéculaire dur ;
        ///  - texture procédurale marbrée chaude/froide à très faible
        ///    contraste + micro-bump quasi nul : la surface « vit » sans
        ///    grain visible.
        /// Tous les héros + le museau de Givre passent par ici.
        /// </summary>
        public static Material GetSkin(Color color, float emission = 0f)
        {
            bool warm = color.r >= color.b;
            Color tinted = warm
                ? Color.Lerp(color, new Color(1f, 0.72f, 0.58f), 0.06f)
                : Color.Lerp(color, new Color(0.72f, 0.90f, 1f), 0.06f);
            tinted.a = color.a;
            float glow = Mathf.Max(emission, 0.05f);
            return GetInternal(tinted, glow, 0f, 0.34f, false, 0.45f, TexSkin);
        }

        /// <summary>Cuir (ceinture, bottes, bretelles) : semi-brillant
        /// diélectrique, reflets doux.</summary>
        public static Material GetLeather(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.50f, false, 0.85f, TexMicroGrain);
        }

        /// <summary>Maille tricotée (écharpes) : rangs en chevrons, mat et doux.</summary>
        public static Material GetKnit(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.14f, false, 0.42f, TexKnit);
        }

        /// <summary>Cheveux stylisés : mèches directionnelles, reflet satiné
        /// qui suit la masse (jamais plastique).</summary>
        public static Material GetHair(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.46f, false, 0.72f, TexHair);
        }

        /// <summary>Tissu matelassé (parka) : losanges gonflés, coutures en creux.</summary>
        public static Material GetQuilted(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.30f, false, 0.58f, TexQuilt);
        }

        /// <summary>Surface laquée / plastique premium (jouets, cadeaux, yeux).</summary>
        public static Material GetGlossy(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.72f, false, 1f, TexNone);
        }

        // ---------- matériaux personnages (visages V2.0) ----------
        /// <summary>Blanc de l'œil : quasi miroir humide, pointe d'émission
        /// pour rester lumineux même à l'ombre de la capuche/du chapeau.</summary>
        public static Material GetEyeWhite()
        {
            return GetInternal(new Color(0.99f, 0.99f, 1f), 0.06f, 0f, 0.92f,
                false, 1f, TexNone);
        }

        /// <summary>Iris : laqué profond, émission légère pour la couleur
        /// signature de chaque héros (jamais un disque mat).</summary>
        public static Material GetIris(Color color)
        {
            return GetInternal(color, 0.10f, 0f, 0.88f, false, 1f, TexNone);
        }

        /// <summary>Lèvres / bouche : satiné doux, pas de rouge clown.</summary>
        public static Material GetLip(Color color)
        {
            return GetInternal(color, 0f, 0f, 0.55f, false, 0.85f, TexNone);
        }

        /// <summary>Métal vrai : metallic 1, poli mais pas miroir parfait
        /// (les reflets de la cubemap nuit donnent le volume).</summary>
        public static Material GetMetallic(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 1f, 0.78f, false, 1f, TexNone);
        }

        /// <summary>Or brillant V3 : métal franc très poli (reflets nets
        /// de la cubemap) + émission subtile pour rester lisible en course
        /// sans aplatir le métal. Couleur à passer jaune-or saturée.</summary>
        public static Material GetGold(Color color, float emission = 0.18f)
        {
            return GetInternal(color, emission, 0.95f, 0.90f, false, 1f, TexNone);
        }

        /// <summary>Glace opaque : diélectrique quasi miroir, micro-facettes
        /// procédurales, reflets d'environnement pleins.</summary>
        public static Material GetIce(Color color, float emission = 0.08f)
        {
            return GetInternal(color, emission, 0f, 0.92f, false, 1f, TexIce);
        }

        /// <summary>Neige : blanc bleuté à passer en couleur, rugosité
        /// variée + scintillement (facettes aléatoires qui accrochent la
        /// lumière). Idéal sol, congères, toits de chalets.</summary>
        public static Material GetSnow(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.38f, false, 0.65f, TexSnow);
        }

        /// <summary>Bois rugueux veiné (chalets, traîneaux, panneaux).</summary>
        public static Material GetWood(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.30f, false, 0.55f, TexWood);
        }

        /// <summary>
        /// Surface libre pour les cas particuliers. smoothness/metallic bornés
        /// [0..1], émission bornée, le tout quantifié pour le cache.
        /// </summary>
        public static Material GetSurface(Color color, float smoothness, float metallic = 0f,
            float emission = 0f, bool transparent = false)
        {
            return GetInternal(color, emission, metallic, smoothness, transparent, 1f, TexNone);
        }

        /// <summary>Matériau transparent partagé (ombre au sol, halo, glace, cascade).</summary>
        public static Material GetTransparent(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.42f, true, 0.85f, TexNone);
        }

        /// <summary>Glace transparente : alpha conservé, reflet quasi miroir.</summary>
        public static Material GetIceTransparent(Color color, float emission = 0.10f)
        {
            return GetInternal(color, emission, 0f, 0.95f, true, 1f, TexIce);
        }

        // ================================================================
        // Matériaux d'environnement animés / thématiques (zones FROST RUN)
        // ================================================================
        private class PulseEntry
        {
            public Material Material;
            public Color Color;
            public float BaseEmission;
            public float Phase;
            public float Speed;
            public float Amplitude;
        }

        private static readonly Dictionary<string, Material> PulseCache =
            new Dictionary<string, Material>();
        private static readonly List<PulseEntry> PulseEntries = new List<PulseEntry>();

        /// <summary>
        /// Matériau émissif PULSANT partagé (guirlandes, fenêtres chaudes,
        /// cristaux) : l'émission respire en sinusoïde. Matériau dédié
        /// (jamais le cache générique) pour ne pas contaminer les autres
        /// usages de la même couleur. phase 0..1 décale les guirlandes
        /// entre elles. Appeler TickPulsing(Time.time) une fois par frame
        /// (fait par EnvironmentDirector) ; sans appel, émission fixe.
        /// </summary>
        public static Material GetPulsing(Color color, float phase = 0f,
            float baseEmission = 1.8f, float speed = 2.2f, float amplitude = 0.42f)
        {
            int phaseBucket = Mathf.RoundToInt(Mathf.Repeat(phase, 1f) * 8f) % 8;
            Color32 c = color;
            string key = c.r + "," + c.g + "," + c.b + "|P" + phaseBucket
                       + "|" + Mathf.RoundToInt(baseEmission * 10f);
            Material mat;
            if (PulseCache.TryGetValue(key, out mat) && mat != null) return mat;
            mat = new Material(GetInternal(color, baseEmission, 0f, 0.45f, false, 0.9f, TexNone))
            {
                name = "PND_Pulse_" + c.r + "_" + c.g + "_" + c.b + "_" + phaseBucket,
                hideFlags = HideFlags.DontSave
            };
            PulseCache[key] = mat;
            PulseEntries.Add(new PulseEntry
            {
                Material = mat,
                Color = color,
                BaseEmission = Mathf.Clamp(baseEmission * EmissionBoost, 0f, MaxEmission),
                Phase = phaseBucket / 8f * Mathf.PI * 2f,
                Speed = speed,
                Amplitude = Mathf.Clamp01(amplitude),
            });
            return mat;
        }

        /// <summary>Avance toutes les pulsations d'émission. Zéro allocation.</summary>
        public static void TickPulsing(float time)
        {
            for (int i = 0; i < PulseEntries.Count; i++)
            {
                PulseEntry entry = PulseEntries[i];
                if (entry.Material == null) continue;
                float wave = 0.5f + 0.5f * Mathf.Sin(time * entry.Speed + entry.Phase);
                float emission = entry.BaseEmission *
                    (1f - entry.Amplitude + entry.Amplitude * 1.55f * wave);
                Color e = entry.Color;
                e.a = 1f;
                entry.Material.SetColor("_EmissionColor", e * emission);
            }
        }

        /// <summary>Verre givré : transparent satiné, micro-facettes, lueur froide.</summary>
        public static Material GetFrostedGlass(Color color, float emission = 0.22f)
        {
            return GetInternal(color, emission, 0f, 0.38f, true, 1f, TexIce);
        }

        /// <summary>Sucre d'orge : rayures diagonales rouge/blanc procédurales.</summary>
        public static Material GetCandyStripe(float emission = 0f)
        {
            return GetInternal(Color.white, emission, 0f, 0.62f, false, 0.9f, TexCandy);
        }

        private static Material _bannerMaterial;
        /// <summary>
        /// Bannière rouge à flocon blanc et liseré doré (référence
        /// FROST RUN) : texture procédurale unique, tissu mat.
        /// À appliquer sur une boîte fine verticale.
        /// </summary>
        public static Material GetBanner()
        {
            if (_bannerMaterial != null) return _bannerMaterial;
            _bannerMaterial = new Material(LitShader)
            {
                name = "PND_BannerSnowflake",
                hideFlags = HideFlags.DontSave
            };
            Texture2D tex = BannerTexture();
            if (_bannerMaterial.HasProperty("_BaseMap")) _bannerMaterial.SetTexture("_BaseMap", tex);
            if (_bannerMaterial.HasProperty("_MainTex")) _bannerMaterial.SetTexture("_MainTex", tex);
            if (_bannerMaterial.HasProperty("_BaseColor")) _bannerMaterial.SetColor("_BaseColor", Color.white);
            if (_bannerMaterial.HasProperty("_Color")) _bannerMaterial.SetColor("_Color", Color.white);
            if (_bannerMaterial.HasProperty("_Metallic")) _bannerMaterial.SetFloat("_Metallic", 0f);
            if (_bannerMaterial.HasProperty("_Smoothness")) _bannerMaterial.SetFloat("_Smoothness", 0.28f);
            if (_bannerMaterial.HasProperty("_Glossiness")) _bannerMaterial.SetFloat("_Glossiness", 0.28f);
            if (_bannerMaterial.HasProperty("_EnvironmentReflections"))
                _bannerMaterial.SetFloat("_EnvironmentReflections", 0.45f);
            // Légère émission rouge : la bannière reste lisible de nuit.
            _bannerMaterial.EnableKeyword("_EMISSION");
            if (_bannerMaterial.HasProperty("_EmissionColor"))
                _bannerMaterial.SetColor("_EmissionColor", new Color(0.30f, 0.03f, 0.05f));
            return _bannerMaterial;
        }

        private static Texture2D _bannerTexture;
        private static Texture2D BannerTexture()
        {
            if (_bannerTexture != null) return _bannerTexture;
            const int w = 128, h = 192;
            var pixels = new Color32[w * h];
            Color top = new Color(0.72f, 0.08f, 0.14f);
            Color bottom = new Color(0.45f, 0.04f, 0.09f);
            Color gold = new Color(1f, 0.76f, 0.28f);
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                Color row = Color.Lerp(bottom, top, v);
                for (int x = 0; x < w; x++)
                {
                    Color c = row;
                    // Ondulation verticale du tissu (plis doux).
                    float fold = 0.92f + 0.08f * Mathf.Sin(x / (float)w * Mathf.PI * 5f);
                    c.r *= fold; c.g *= fold; c.b *= fold;
                    // Liseré doré.
                    if (x < 5 || x >= w - 5 || y < 5 || y >= h - 5) c = gold;
                    pixels[y * w + x] = c;
                }
            }
            // Flocon blanc central : 6 bras + branches, tracé en distance.
            float cx = w * 0.5f, cy = h * 0.56f, radius = w * 0.34f;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = x - cx, dy = y - cy;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist > radius + 3f) continue;
                float angle = Mathf.Atan2(dy, dx);
                // Distance au bras le plus proche (6 directions).
                float sector = Mathf.PI / 3f;
                float local = Mathf.Repeat(angle, sector);
                float armDist = Mathf.Abs(Mathf.Sin(local)) * dist;
                bool onArm = armDist < 2.6f && dist < radius;
                // Branches en V à deux hauteurs de bras.
                float along = Mathf.Cos(local) * dist;
                bool onBranch = false;
                float[] branchAt = { 0.45f, 0.72f };
                for (int b = 0; b < branchAt.Length; b++)
                {
                    float ba = branchAt[b] * radius;
                    float t = (along - ba) / (radius * 0.30f);
                    if (t > 0f && t < 1f)
                    {
                        float expected = t * radius * 0.30f * 0.72f;
                        if (Mathf.Abs(Mathf.Abs(Mathf.Sin(local)) * dist - expected) < 2.2f)
                            onBranch = true;
                    }
                }
                bool center = dist < 5f;
                if (onArm || onBranch || center)
                    pixels[y * w + x] = new Color32(255, 250, 240, 255);
            }
            _bannerTexture = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = "PND_BannerTex",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            _bannerTexture.SetPixels32(pixels);
            _bannerTexture.Apply(true, true);
            return _bannerTexture;
        }

        /// <summary>
        /// Marbrure de peau tuilable : grandes nappes chaudes (joues,
        /// nez, oreilles « irriguées ») et zones légèrement plus froides,
        /// contraste volontairement minuscule (±3 %) — multipliée par
        /// l'albédo peau, elle donne la fluidité sans taches visibles.
        /// </summary>
        private static Texture2D MakeSkinTexture(int size)
        {
            float[] warm = Fbm(size, 3, 3, 20261213);
            float[] fine = Fbm(size, 18, 18, 13579);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float w = warm[i] * 0.75f + fine[i] * 0.25f; // 0 froid, 1 chaud
                float r = Mathf.Lerp(0.985f, 1.0f, w);
                float g = Mathf.Lerp(0.985f, 0.965f, w);
                float b = Mathf.Lerp(1.0f, 0.935f, w);
                pixels[i] = new Color32(
                    (byte)(r * 255f), (byte)(g * 255f), (byte)(b * 255f), 255);
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "PND_SkinTex",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>Texture sucre d'orge colorée : diagonales rouge/blanc tuilables.</summary>
        private static Texture2D MakeCandyTexture(int size)
        {
            var pixels = new Color32[size * size];
            Color red = new Color(0.84f, 0.10f, 0.16f);
            Color white = new Color(1f, 0.98f, 0.94f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float band = Mathf.Repeat((x + y) / (float)size * 3f, 1f);
                // Bord doux d'un pixel pour éviter l'aliasing dur.
                float edge = Mathf.SmoothStep(0.47f, 0.53f, band);
                pixels[y * size + x] = Color.Lerp(red, white, edge);
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "PND_CandyTex",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>Matériau particules unique (blanc, teinté par startColor du système).</summary>
        public static Material GetParticle()
        {
            if (_particleMaterial != null) return _particleMaterial;
            // Sprites/Default : transparent + vertex color + texture, fiable partout.
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = LitShader;
            _particleMaterial = new Material(shader) { name = "PND_Particles" };
            _particleMaterial.hideFlags = HideFlags.DontSave;
            if (_particleMaterial.HasProperty("_BaseColor"))
                _particleMaterial.SetColor("_BaseColor", Color.white);
            if (_particleMaterial.HasProperty("_Color"))
                _particleMaterial.SetColor("_Color", Color.white);
            if (_particleMaterial.HasProperty("_TintColor"))
                _particleMaterial.SetColor("_TintColor", Color.white);
            // Texture radiale douce : sans elle, les flocons sont des carrés.
            Texture2D soft = SoftCircleTexture();
            if (_particleMaterial.HasProperty("_BaseMap")) _particleMaterial.SetTexture("_BaseMap", soft);
            if (_particleMaterial.HasProperty("_MainTex")) _particleMaterial.SetTexture("_MainTex", soft);
            // URP Particles/Unlit : forcer le mode transparent, sinon
            // l'alpha de la texture est ignoré (flocons carrés opaques).
            if (_particleMaterial.HasProperty("_Surface")) _particleMaterial.SetFloat("_Surface", 1f);
            if (_particleMaterial.HasProperty("_Blend")) _particleMaterial.SetFloat("_Blend", 0f);
            if (_particleMaterial.HasProperty("_SrcBlend")) _particleMaterial.SetFloat("_SrcBlend", 5f);
            if (_particleMaterial.HasProperty("_DstBlend")) _particleMaterial.SetFloat("_DstBlend", 10f);
            if (_particleMaterial.HasProperty("_ZWrite")) _particleMaterial.SetFloat("_ZWrite", 0f);
            if (_particleMaterial.HasProperty("_AlphaClip")) _particleMaterial.SetFloat("_AlphaClip", 0f);
            _particleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _particleMaterial.renderQueue = 3000;
            return _particleMaterial;
        }

        private static Texture2D _softCircle;
        private static Texture2D SoftCircleTexture()
        {
            if (_softCircle != null) return _softCircle;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var pixels = new Color32[size * size];
            float center = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - center, dy = y + 0.5f - center;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / center;
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            _softCircle = tex;
            return tex;
        }

        private static Material GetInternal(Color color, float emission, float metallic,
            float smoothness, bool transparent, float envReflections, int texVariant)
        {
            if (!transparent) color.a = 1f;
            float effectiveEmission = emission <= 0f
                ? 0f
                : Mathf.Clamp(emission * EmissionBoost, 0f, MaxEmission);
            metallic = Mathf.Clamp01(metallic);
            smoothness = Mathf.Clamp01(smoothness);

            Color32 c = color;
            // Quantification fine (pas de 0,05) : deux finis proches partagent
            // le même matériau, deux finis distincts ne collisionnent jamais.
            int eBucket = Mathf.RoundToInt(effectiveEmission * 20f);
            int mBucket = Mathf.RoundToInt(metallic * 20f);
            int sBucket = Mathf.RoundToInt(smoothness * 20f);
            string key = c.r + "," + c.g + "," + c.b + "," + c.a
                       + "|" + eBucket + "|" + mBucket + "|" + sBucket
                       + "|X" + texVariant
                       + (transparent ? "|T" : "|O");

            Material mat;
            if (Cache.TryGetValue(key, out mat) && mat != null) return mat;

            mat = new Material(LitShader)
            {
                name = "PND_" + c.r + "_" + c.g + "_" + c.b
                     + "_S" + sBucket + "_M" + mBucket
                     + (texVariant != TexNone ? "_X" + texVariant : "")
                     + (transparent ? "_T" : "") + (effectiveEmission > 0f ? "_E" + eBucket : ""),
                hideFlags = HideFlags.DontSave
            };

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_EnvironmentReflections"))
                mat.SetFloat("_EnvironmentReflections", envReflections);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 1f);
            if (mat.HasProperty("_OcclusionStrength")) mat.SetFloat("_OcclusionStrength", 1f);

            ApplyProceduralTexture(mat, texVariant);

            if (effectiveEmission > 0f && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                Color e = color;
                e.a = 1f;
                mat.SetColor("_EmissionColor", e * effectiveEmission);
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

        // ================================================================
        // Textures procédurales tuilables (générées une fois, cachées).
        // BaseMap = variation d'albédo faible contraste ; BumpMap =
        // normales tangentes dérivées du même champ de hauteur.
        // ================================================================
        private static Texture2D[] _baseMaps;
        private static Texture2D[] _normalMaps;
        private static readonly Vector2[] TexScales =
        {
            Vector2.one,          // None (inutilisé)
            new Vector2(3f, 3f),  // MicroGrain
            new Vector2(5f, 5f),  // Snow
            new Vector2(2f, 2f),  // Wood
            new Vector2(4f, 4f),  // Ice
            new Vector2(7f, 7f),  // Fabric
            new Vector2(2f, 3f),  // Candy (rayures sucre d'orge)
            new Vector2(6f, 6f),  // Knit (rangs de maille)
            new Vector2(2f, 1.2f),// Hair (mèches douces, pas de rainures)
            new Vector2(3f, 3f),  // Quilt (losanges matelassés)
            new Vector2(2f, 2f),  // Skin (marbrure chaude très douce)
        };
        private static readonly float[] BumpScales =
            { 0f, 0f, 0.35f, 0.5f, 0.18f, 0.22f, 0f, 0.38f, 0.025f, 0.42f, 0.05f };

        private static void ApplyProceduralTexture(Material mat, int variant)
        {
            if (variant == TexNone) return;
            EnsureTextures(variant);

            Texture2D baseMap = _baseMaps[variant];
            if (baseMap != null)
            {
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", baseMap);
                    mat.SetTextureScale("_BaseMap", TexScales[variant]);
                }
                if (mat.HasProperty("_MainTex"))
                {
                    mat.SetTexture("_MainTex", baseMap);
                    mat.SetTextureScale("_MainTex", TexScales[variant]);
                }
            }
            Texture2D normalMap = _normalMaps[variant];
            if (normalMap != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetTextureScale("_BumpMap", TexScales[variant]);
                if (mat.HasProperty("_BumpScale"))
                    mat.SetFloat("_BumpScale", BumpScales[variant]);
                mat.EnableKeyword("_NORMALMAP");
            }
        }

        private static void EnsureTextures(int variant)
        {
            if (_baseMaps == null)
            {
                _baseMaps = new Texture2D[11];
                _normalMaps = new Texture2D[11];
            }
            if (_baseMaps[variant] != null) return;

            const int size = 256;
            if (variant == TexCandy)
            {
                _baseMaps[variant] = MakeCandyTexture(size);
                return;
            }
            if (variant == TexSkin)
            {
                // Albédo coloré (marbrure chaude) + micro-normales quasi
                // invisibles : le bump ne sert qu'à casser le reflet dur.
                _baseMaps[variant] = MakeSkinTexture(size);
                _normalMaps[variant] = MakeNormalTexture(
                    Fbm(size, 28, 28, 60606), size, false, "PND_ProcNormal" + variant);
                return;
            }
            float[] height;
            float albedoMin, albedoMax;
            bool sparkle = false;
            switch (variant)
            {
                case TexSnow:
                    height = Fbm(size, 4, 4, 12345);
                    albedoMin = 0.90f; albedoMax = 1.0f; sparkle = true;
                    break;
                case TexWood:
                    height = WoodField(size);
                    albedoMin = 0.78f; albedoMax = 1.0f;
                    break;
                case TexIce:
                    height = RidgeField(size);
                    albedoMin = 0.93f; albedoMax = 1.0f;
                    break;
                case TexKnit:
                    height = KnitField(size);
                    albedoMin = 0.86f; albedoMax = 1.0f;
                    break;
                case TexHair:
                    height = HairField(size);
                    albedoMin = 0.96f; albedoMax = 1.0f;
                    break;
                case TexQuilt:
                    height = QuiltField(size);
                    albedoMin = 0.90f; albedoMax = 1.0f;
                    break;
                case TexFabric:
                    height = Fbm(size, 24, 24, 777);
                    albedoMin = 0.96f; albedoMax = 1.0f;
                    break;
                default: // MicroGrain : albédo seul, aucun bump
                    height = Fbm(size, 16, 16, 4242);
                    albedoMin = 0.965f; albedoMax = 1.0f;
                    break;
            }

            _baseMaps[variant] = MakeAlbedoTexture(height, size, albedoMin, albedoMax,
                "PND_ProcBase" + variant);
            if (BumpScales[variant] > 0f)
                _normalMaps[variant] = MakeNormalTexture(height, size, sparkle,
                    "PND_ProcNormal" + variant);
        }

        private static Texture2D MakeAlbedoTexture(float[] height, int size,
            float min, float max, string name)
        {
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte g = (byte)(Mathf.Lerp(min, max, Mathf.Clamp01(height[i])) * 255f);
                pixels[i] = new Color32(g, g, g, 255);
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = name,
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        private static Texture2D MakeNormalTexture(float[] height, int size,
            bool sparkle, string name)
        {
            var pixels = new Color32[size * size];
            var rng = new System.Random(987654);
            const float strength = 1.6f;
            for (int y = 0; y < size; y++)
            {
                int yUp = ((y + 1) % size) * size;
                int yDown = ((y - 1 + size) % size) * size;
                int row = y * size;
                for (int x = 0; x < size; x++)
                {
                    float dx = height[row + (x + 1) % size]
                             - height[row + (x - 1 + size) % size];
                    float dy = height[yUp + x] - height[yDown + x];
                    var n = new Vector3(-dx * strength, -dy * strength, 1f);
                    // Scintillement neige : facettes rares et franches qui
                    // accrochent un éclat spéculaire sous la lune dorée.
                    if (sparkle && rng.NextDouble() > 0.9965)
                    {
                        n.x += (float)(rng.NextDouble() * 2.0 - 1.0) * 0.85f;
                        n.y += (float)(rng.NextDouble() * 2.0 - 1.0) * 0.85f;
                    }
                    n.Normalize();
                    pixels[row + x] = new Color32(
                        (byte)((n.x * 0.5f + 0.5f) * 255f),
                        (byte)((n.y * 0.5f + 0.5f) * 255f),
                        (byte)((n.z * 0.5f + 0.5f) * 255f), 255);
                }
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = name,
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>Bruit de valeur tuilable (réseau périodique), fbm 4 octaves.</summary>
        private static float[] Fbm(int size, int periodX, int periodY, int seed)
        {
            var field = new float[size * size];
            float amplitude = 0.5f, total = 0f;
            int px = periodX, py = periodY;
            for (int octave = 0; octave < 4; octave++)
            {
                var rng = new System.Random(seed + octave * 131);
                var lattice = new float[px * py];
                for (int i = 0; i < lattice.Length; i++)
                    lattice[i] = (float)rng.NextDouble();
                for (int y = 0; y < size; y++)
                {
                    float gy = y / (float)size * py;
                    int y0 = Mathf.FloorToInt(gy);
                    float fy = Smooth(gy - y0);
                    int row0 = ((y0 % py) + py) % py * px;
                    int row1 = (((y0 + 1) % py) + py) % py * px;
                    for (int x = 0; x < size; x++)
                    {
                        float gx = x / (float)size * px;
                        int x0 = Mathf.FloorToInt(gx);
                        float fx = Smooth(gx - x0);
                        int cx0 = ((x0 % px) + px) % px;
                        int cx1 = (cx0 + 1) % px;
                        float top = Mathf.Lerp(lattice[row0 + cx0], lattice[row0 + cx1], fx);
                        float bottom = Mathf.Lerp(lattice[row1 + cx0], lattice[row1 + cx1], fx);
                        field[y * size + x] += Mathf.Lerp(top, bottom, fy) * amplitude;
                    }
                }
                total += amplitude;
                amplitude *= 0.5f;
                px *= 2; py *= 2;
            }
            float inv = 1f / total;
            for (int i = 0; i < field.Length; i++) field[i] *= inv;
            return field;
        }

        /// <summary>Veines de bois : bandes sinusoïdales déformées par le
        /// bruit, tuilables (fréquences entières).</summary>
        private static float[] WoodField(int size)
        {
            float[] warp = Fbm(size, 3, 3, 31337);
            var field = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                float bands = 0.5f + 0.5f * Mathf.Sin(
                    (x / (float)size * 7f + warp[i] * 1.6f) * Mathf.PI * 2f);
                field[i] = Mathf.Clamp01(bands * 0.75f + warp[i] * 0.35f);
            }
            return field;
        }

        /// <summary>Micro-facettes de glace : crêtes de bruit inversé
        /// (fissures claires sur fond lisse).</summary>
        private static float[] RidgeField(int size)
        {
            float[] noise = Fbm(size, 6, 6, 27182);
            var field = new float[size * size];
            for (int i = 0; i < field.Length; i++)
            {
                float ridge = 1f - Mathf.Abs(noise[i] * 2f - 1f);
                field[i] = Mathf.Pow(ridge, 3f) * 0.6f + noise[i] * 0.4f;
            }
            return field;
        }

        /// <summary>Rangs de maille : chevrons « V » répétés, tuilables
        /// (fréquences entières sur les deux axes).</summary>
        private static float[] KnitField(int size)
        {
            var field = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size * 8f;
                float v = y / (float)size * 8f;
                float col = Mathf.Abs(Mathf.Repeat(u, 1f) - 0.5f) * 2f; // 0 centre, 1 bord
                float rowPhase = Mathf.Repeat(v + col * 0.5f, 1f);
                float stitch = Mathf.Sin(rowPhase * Mathf.PI);
                float groove = Mathf.Pow(1f - col, 3f);
                field[y * size + x] = Mathf.Clamp01(stitch * 0.72f + groove * 0.38f);
            }
            return field;
        }

        /// <summary>Mèches de cheveux : stries verticales fines déformées
        /// par un bruit tuilable, reflet directionnel doux.</summary>
        private static float[] HairField(int size)
        {
            float[] warp = Fbm(size, 2, 6, 55501);
            var field = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                float strand = 0.5f + 0.5f * Mathf.Sin(
                    (x / (float)size * 36f + warp[i] * 2.4f) * Mathf.PI * 2f);
                field[i] = Mathf.Clamp01(Mathf.Pow(strand, 1.6f) * 0.8f + warp[i] * 0.3f);
            }
            return field;
        }

        /// <summary>Matelassé : losanges gonflés séparés par des coutures
        /// en creux (distance aux diagonales, tuilable).</summary>
        private static float[] QuiltField(int size)
        {
            var field = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size * 4f;
                float v = y / (float)size * 4f;
                float d1 = Mathf.Abs(Mathf.Repeat(u + v, 1f) - 0.5f) * 2f;
                float d2 = Mathf.Abs(Mathf.Repeat(u - v, 1f) - 0.5f) * 2f;
                float seam = Mathf.Min(d1, d2); // 0 sur la couture
                float puff = Mathf.Sin(Mathf.Clamp01(seam) * Mathf.PI * 0.5f);
                field[y * size + x] = Mathf.Clamp01(0.12f + puff * 0.88f);
            }
            return field;
        }

        private static float Smooth(float t)
        {
            return t * t * (3f - 2f * t);
        }
    }
}
