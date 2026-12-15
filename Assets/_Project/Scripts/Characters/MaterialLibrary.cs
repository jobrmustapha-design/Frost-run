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
    /// cache : micro-grain, neige, bois, glace, tissu, fourrure, feuillage,
    /// pierre, sable, herbe.
    ///
    /// REFONTE 3.1 « Stylized Cinematic 3D Premium » (retour Mustapha :
    /// rendu 3.0.0 « trop ancien ») — trois couches de surface au lieu
    /// d'une, sans aucun draw call supplémentaire :
    ///  1. albédo procédural à contraste renforcé (la 3.0.0 était
    ///     volontairement faible : à 3 m tout redevenait un aplat) ;
    ///  2. DETAIL MAP haute fréquence partagée (_DETAIL_MULX2 : albédo
    ///     + normales) sur presque toutes les surfaces — le grain fin
    ///     qui fait « matière » en gros plan héros/décor proche ;
    ///  3. PARALLAXE (_PARALLAXMAP) sur les surfaces plates minérales
    ///     (glace, neige, bois, pierre, sable) : profondeur réelle au
    ///     ras du sol, là où la caméra regarde en course.
    /// + CLEAR COAT (shader URP « Complex Lit ») sur les surfaces
    /// laquées du héros (yeux humides, iris, cuir, or, jouets) : un
    /// second reflet net par-dessus la base, signature « premium ».
    /// REFONTE 5.0.0 anti-« robot fait main » : peau satinée à vernis
    /// humide discret (clear coat 0,2), cheveux/fourrure à reflet de
    /// bord renforcé, vrai tissage procédural pour le tissu (avant :
    /// bruit générique), grain plus fin (5e octave fbm bornée),
    /// normales moins « crunchy », bannière/particules en double
    /// résolution. Aucun keyword nouveau : seules des combinaisons
    /// déjà forcées par UrpSetup sont utilisées (vérifié : peau =
    /// _CLEARCOAT+_NORMALMAP+_EMISSION, cheveux/velours =
    /// +_DETAIL_MULX2, céramique/perle/sucre = _CLEARCOAT seul).
    /// PAS de clear coat sur les transparents : la combinaison
    /// _CLEARCOAT+_SURFACE_TYPE_TRANSPARENT n'est pas forcée dans le
    /// build (à ajouter dans UrpSetup si un jour voulu).
    /// Ajouts API : GetVelvet, GetSatin, GetCeramic, GetRubber,
    /// GetPearl, GetNeon, GetGlassIce.
    /// Les variantes shader correspondantes sont forcées dans le build
    /// par les matériaux de référence de UrpSetup (Resources) : sans
    /// eux, le stripping shader_feature les supprimerait et ces couches
    /// seraient invisibles sur appareil.
    /// </summary>
    public static class MaterialLibrary
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static Shader _litShader;
        private static Shader _complexLitShader;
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
        private const int TexFur = 11;
        private const int TexFoliage = 12;
        private const int TexStone = 13;
        private const int TexSand = 14;
        private const int TexGrass = 15;
        private const int TexVariantCount = 16;

        private static Shader LitShader
        {
            get
            {
                if (!_shaderSearched)
                {
                    _shaderSearched = true;
                    _litShader = Shader.Find("Universal Render Pipeline/Lit");
                    _complexLitShader =
                        Shader.Find("Universal Render Pipeline/Complex Lit");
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
            return GetInternal(color, emission, 0f, 0.40f, false, 0.75f, TexMicroGrain);
        }

        /// <summary>Fourrure / peluche : quasi aucune spéculaire, reflets
        /// d'environnement coupés pour rester douce et mate.</summary>
        public static Material GetFur(Color color, float emission = 0f)
        {
            // 3.1 : vraie texture de mèches + bump (avant : aplat mat,
            // les bordures fourrure lisaient comme des boules de plastique).
            return GetInternal(color, emission, 0f, 0.12f, false, 0.50f, TexFur);
        }

        /// <summary>Tissu (manteau, écharpe, hotte) : mat, micro-texture
        /// tissée, léger reflet de bord.</summary>
        public static Material GetFabric(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.24f, false, 0.55f, TexFabric);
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
            float glow = Mathf.Max(emission, 0.032f);
            // 5.0.0 : smoothness 0,36 (satin, pas plastique) + vernis
            // humide très discret (0,2) : le reflet doux d'une joue
            // vivante par-dessus la marbrure subsurface approchée.
            return GetInternal(tinted, glow, 0f, 0.36f, false, 0.45f,
                TexSkin, 0.2f, 0.65f);
        }

        /// <summary>Cuir (ceinture, bottes, bretelles) : semi-brillant
        /// diélectrique, reflets doux.</summary>
        public static Material GetLeather(Color color, float emission = 0f)
        {
            // Clear coat léger : le cuir ciré renvoie un reflet net.
            return GetInternal(color, emission, 0f, 0.52f, false, 0.85f,
                TexMicroGrain, 0.35f, 0.75f);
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
            return GetInternal(color, emission, 0f, 0.52f, false, 0.80f, TexHair, 0.25f, 0.70f);
        }

        /// <summary>Tissu matelassé (parka) : losanges gonflés, coutures en creux.</summary>
        public static Material GetQuilted(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.30f, false, 0.58f, TexQuilt);
        }

        /// <summary>Surface laquée / plastique premium (jouets, cadeaux, yeux).</summary>
        public static Material GetGlossy(Color color, float emission = 0f)
        {
            // Laqué premium = base satinée + vernis clear coat franc.
            return GetInternal(color, emission, 0f, 0.62f, false, 1f,
                TexNone, 0.85f, 0.92f);
        }

        // ---------- matériaux personnages (visages V2.0) ----------
        /// <summary>Blanc de l'œil : quasi miroir humide, pointe d'émission
        /// pour rester lumineux même à l'ombre de la capuche/du chapeau.</summary>
        public static Material GetEyeWhite()
        {
            // Vernis maximal : œil mouillé, reflet de fenêtre net.
            return GetInternal(new Color(0.99f, 0.99f, 1f), 0.05f, 0f, 0.85f,
                false, 1f, TexNone, 1f, 0.97f);
        }

        /// <summary>Iris : laqué profond, émission légère pour la couleur
        /// signature de chaque héros (jamais un disque mat).</summary>
        public static Material GetIris(Color color)
        {
            return GetInternal(color, 0.10f, 0f, 0.80f, false, 1f, TexNone,
                1f, 0.95f);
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
            return GetInternal(color, emission, 1f, 0.80f, false, 1f, TexNone, 0.3f, 0.85f);
        }

        /// <summary>Or brillant V3 : métal franc très poli (reflets nets
        /// de la cubemap) + émission subtile pour rester lisible en course
        /// sans aplatir le métal. Couleur à passer jaune-or saturée.</summary>
        public static Material GetGold(Color color, float emission = 0.18f)
        {
            return GetInternal(color, emission, 0.95f, 0.90f, false, 1f,
                TexNone, 0.55f, 0.95f);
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
            return GetInternal(color, emission, 0f, 0.44f, false, 0.75f, TexSnow);
        }

        /// <summary>Bois rugueux veiné (chalets, traîneaux, panneaux).</summary>
        public static Material GetWood(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.34f, false, 0.60f, TexWood);
        }

        /// <summary>Feuillage stylisé (canopées, sapins, buissons) :
        /// grappes de feuilles procédurales + bump franc. Remplace les
        /// sphères vertes mates qui faisaient « jeu ancien » en 3.0.0.</summary>
        public static Material GetFoliage(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.22f, false, 0.45f, TexFoliage);
        }

        /// <summary>Pierre / roche / basalte : facettes + fissures,
        /// parallaxe au sol. Montagnes, temples, volcans, bordures.</summary>
        public static Material GetStone(Color color, float emission = 0f,
            float smoothness = 0.30f)
        {
            // smoothness élevée = pierre mouillée / rue néon réfléchissante.
            return GetInternal(color, emission, 0f, smoothness, false,
                smoothness > 0.6f ? 0.95f : 0.55f, TexStone);
        }

        /// <summary>Sable : grain fin + ondulations de vent, parallaxe
        /// douce. Désert doré, plages tropicales.</summary>
        public static Material GetSand(Color color, float emission = 0f,
            float smoothness = 0.26f)
        {
            return GetInternal(color, emission, 0f, smoothness, false, 0.60f, TexSand);
        }

        /// <summary>Applique la couche détail partagée (3.1) à un
        /// matériau externe (piste de glace, neige au sol créés par
        /// TrackEnvironmentFactory) : même grain premium, zéro texture
        /// supplémentaire.</summary>
        public static void ApplyDetail(Material mat, float scale, float strength)
        {
            if (mat == null || !mat.HasProperty("_DetailAlbedoMap")) return;
            EnsureDetailTextures();
            Vector2 detailScale = new Vector2(scale, scale);
            mat.SetTexture("_DetailAlbedoMap", _detailAlbedo);
            mat.SetTextureScale("_DetailAlbedoMap", detailScale);
            if (mat.HasProperty("_DetailAlbedoMapScale"))
                mat.SetFloat("_DetailAlbedoMapScale", strength);
            if (mat.HasProperty("_DetailNormalMap"))
            {
                mat.SetTexture("_DetailNormalMap", _detailNormal);
                mat.SetTextureScale("_DetailNormalMap", detailScale);
                if (mat.HasProperty("_DetailNormalMapScale"))
                    mat.SetFloat("_DetailNormalMapScale", strength * 0.85f);
            }
            mat.EnableKeyword("_DETAIL_MULX2");
            RegisterAdaptiveMaterial(mat);
        }

        /// <summary>Herbe / sous-bois : brins directionnels, mat.
        /// Sols jungle et forêt enchantée.</summary>
        public static Material GetGrass(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.16f, false, 0.40f, TexGrass);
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

        // ---------- finis premium 5.0.0 (ajouts, aucun keyword nouveau) ----------
        /// <summary>Velours : tissage fin, quasi mat, reflet de bord
        /// d'environnement renforcé (sheen approché sans shader custom).
        /// Capes, coussins, rideaux, tenues VIP.</summary>
        public static Material GetVelvet(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.14f, false, 0.70f, TexFabric);
        }

        /// <summary>Satin : tissu lisse à reflet large et doux.
        /// Robes, rubans, doublures.</summary>
        public static Material GetSatin(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.48f, false, 0.85f,
                TexFabric, 0.3f, 0.80f);
        }

        /// <summary>Céramique émaillée : base satinée + vernis franc,
        /// aucun grain. Tasses, vases, tuiles vernissées.</summary>
        public static Material GetCeramic(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.55f, false, 0.95f,
                TexNone, 0.9f, 0.95f);
        }

        /// <summary>Caoutchouc mat micro-grainé : pneus, semelles,
        /// poignées. Aucun reflet d'environnement parasite.</summary>
        public static Material GetRubber(Color color, float emission = 0f)
        {
            return GetInternal(color, emission, 0f, 0.16f, false, 0.25f, TexMicroGrain);
        }

        /// <summary>Perle / nacre approchée : diélectrique laqué,
        /// émission plancher minuscule teintée pour le halo nacré.</summary>
        public static Material GetPearl(Color color, float emission = 0f)
        {
            return GetInternal(color, Mathf.Max(emission, 0.04f), 0f, 0.72f,
                false, 1f, TexNone, 1f, 0.92f);
        }

        /// <summary>Néon dosé : émission bornée (défaut 1,6, plafond
        /// MaxEmission via le boost interne) pour accrocher le Bloom
        /// sans brûler. Enseignes, liserés, circuits VIP nuit.</summary>
        public static Material GetNeon(Color color, float emission = 1.6f)
        {
            return GetInternal(color, Mathf.Clamp(emission, 0.2f, 2.2f),
                0f, 0.60f, false, 0.6f, TexNone);
        }

        /// <summary>Glace translucide « verre » : transparent quasi
        /// miroir, micro-facettes, lueur froide contenue. (Pas de
        /// clear coat : variante transparente non forcée au build.)</summary>
        public static Material GetGlassIce(Color color, float emission = 0.12f)
        {
            return GetInternal(color, emission, 0f, 0.96f, true, 1f, TexIce);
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
            // Clé complète : vitesse/amplitude/alpha font partie de
            // l'identité (avant, deux pulsations même couleur/phase
            // mais rythmes différents partageaient la première venue).
            int speedBucket = Mathf.RoundToInt(
                Mathf.Clamp(speed, 0f, 8f) * 10f);
            int ampBucket = Mathf.RoundToInt(
                Mathf.Clamp01(amplitude) * 20f);
            int emissionBucket = Mathf.RoundToInt(baseEmission * 10f);
            Color32 c = color;
            string key = c.r + "," + c.g + "," + c.b + "," + c.a
                       + "|P" + phaseBucket + "|" + emissionBucket
                       + "|S" + speedBucket + "|A" + ampBucket;
            Material mat;
            if (PulseCache.TryGetValue(key, out mat) && mat != null) return mat;
            mat = new Material(GetInternal(color, baseEmission, 0f, 0.45f, false, 0.9f, TexNone))
            {
                // Nom auto-descriptif : EnvironmentMeshMerger y relit
                // phase/émission/rythme sans dépendre de l'émission
                // instantanée (elle varie pendant la pulsation).
                name = "PND_Pulse_" + c.r + "_" + c.g + "_" + c.b + "_"
                     + phaseBucket + "_E" + emissionBucket
                     + "_S" + speedBucket + "_A" + ampBucket,
                hideFlags = HideFlags.DontSave
            };
            PulseCache[key] = mat;
            PulseEntries.Add(new PulseEntry
            {
                Material = mat,
                Color = color,
                BaseEmission = Mathf.Clamp(baseEmission * EmissionBoost, 0f, MaxEmission),
                Phase = phaseBucket / 8f * Mathf.PI * 2f,
                // Valeurs quantifiées = celles de la clé de cache.
                Speed = speedBucket / 10f,
                Amplitude = ampBucket / 20f,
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
            return GetInternal(Color.white, emission, 0f, 0.68f, false, 0.9f, TexCandy, 0.45f, 0.90f);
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
            const int w = 256, h = 384; // 5.0.0 : net en gros plan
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
                    if (x < 10 || x >= w - 10 || y < 10 || y >= h - 10) c = gold;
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
                if (dist > radius + 6f) continue;
                float angle = Mathf.Atan2(dy, dx);
                // Distance au bras le plus proche (6 directions).
                float sector = Mathf.PI / 3f;
                float local = Mathf.Repeat(angle, sector);
                float armDist = Mathf.Abs(Mathf.Sin(local)) * dist;
                bool onArm = armDist < 5.2f && dist < radius;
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
                        if (Mathf.Abs(Mathf.Abs(Mathf.Sin(local)) * dist - expected) < 4.4f)
                            onBranch = true;
                    }
                }
                bool center = dist < 10f;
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
            const int size = 128; // 5.0.0 : étincelles nettes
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
                // 3.1 : cœur dense + croix d'étoile fine — les étincelles
                // de collecte/neige accrochent le bloom comme des
                // paillettes premium au lieu de disques flous.
                float core = Mathf.Pow(Mathf.Clamp01(1f - d * 2.6f), 2f);
                float spikeX = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(dy) / center * 9f), 2f)
                             * Mathf.Clamp01(1f - d);
                float spikeY = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(dx) / center * 9f), 2f)
                             * Mathf.Clamp01(1f - d);
                a = Mathf.Clamp01(a * 0.72f + core * 0.55f
                                  + (spikeX + spikeY) * 0.30f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            _softCircle = tex;
            return tex;
        }

        private static Material GetInternal(Color color, float emission, float metallic,
            float smoothness, bool transparent, float envReflections, int texVariant,
            float clearCoat = 0f, float clearCoatSmoothness = 0.9f)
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
            // Clé COMPLÈTE (revue) : reflets d'environnement et douceur
            // du vernis manquaient — un cuir et un laqué même couleur/
            // smoothness pouvaient hériter du mauvais fini. Les valeurs
            // quantifiées sont celles appliquées au matériau : un hit
            // de cache est donc strictement identique à la demande.
            int eBucket = Mathf.RoundToInt(effectiveEmission * 20f);
            int mBucket = Mathf.RoundToInt(metallic * 20f);
            int sBucket = Mathf.RoundToInt(smoothness * 20f);
            int envBucket = Mathf.RoundToInt(
                Mathf.Clamp01(envReflections) * 20f);
            int ccBucket = Mathf.RoundToInt(Mathf.Clamp01(clearCoat) * 10f);
            int ccsBucket = ccBucket > 0
                ? Mathf.RoundToInt(Mathf.Clamp01(clearCoatSmoothness) * 20f)
                : 0;
            effectiveEmission = eBucket / 20f;
            metallic = mBucket / 20f;
            smoothness = sBucket / 20f;
            envReflections = envBucket / 20f;
            clearCoat = ccBucket / 10f;
            clearCoatSmoothness = ccsBucket / 20f;
            string key = c.r + "," + c.g + "," + c.b + "," + c.a
                       + "|" + eBucket + "|" + mBucket + "|" + sBucket
                       + "|V" + envBucket
                       + "|X" + texVariant
                       + (ccBucket > 0 ? "|CC" + ccBucket + "_" + ccsBucket : "")
                       + (transparent ? "|T" : "|O");

            Material mat;
            if (Cache.TryGetValue(key, out mat) && mat != null) return mat;

            // Clear coat demandé -> shader Complex Lit (sur-ensemble de
            // Lit, mêmes propriétés) ; repli Lit silencieux si le shader
            // est absent du build (le vernis disparaît, rien ne casse).
            Shader shader = LitShader;
            bool useClearCoat = ccBucket > 0 && _complexLitShader != null;
            if (useClearCoat) shader = _complexLitShader;
            mat = new Material(shader)
            {
                name = "PND_" + c.r + "_" + c.g + "_" + c.b
                     + "_S" + sBucket + "_M" + mBucket
                     + (texVariant != TexNone ? "_X" + texVariant : "")
                     + (useClearCoat ? "_CC" + ccBucket : "")
                     + (transparent ? "_T" : "") + (effectiveEmission > 0f ? "_E" + eBucket : ""),
                hideFlags = HideFlags.DontSave
            };
            if (useClearCoat)
            {
                if (mat.HasProperty("_ClearCoat")) mat.SetFloat("_ClearCoat", 1f);
                if (mat.HasProperty("_ClearCoatMask"))
                    mat.SetFloat("_ClearCoatMask", Mathf.Clamp01(clearCoat));
                if (mat.HasProperty("_ClearCoatSmoothness"))
                    mat.SetFloat("_ClearCoatSmoothness",
                        Mathf.Clamp01(clearCoatSmoothness));
                mat.EnableKeyword("_CLEARCOAT");
            }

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
            RegisterAdaptiveMaterial(mat);
            return mat;
        }

        // ================================================================
        // Coût fragment adaptatif (revue perf) : parallaxe et detail
        // sont les couches fragment les plus chères (fetches + ALU sur
        // de grandes surfaces : sol, piste, héros). Paliers :
        //   0 : tout (premium) · 1 : parallaxe coupée, detail 75 %
        //   2 : parallaxe + detail coupés · 3 : + bump /2
        // Les keywords basculent sur les matériaux partagés existants
        // (aucun nouveau matériau, variantes correspondantes forcées
        // dans le build par UrpSetup). Le palier initial
        // d'AdaptiveQuality ne déclenche pas d'événement : on resynchro-
        // nise paresseusement à chaque demande de matériau (comparaison
        // d'entiers, zéro allocation) + abonnement aux changements.
        // ================================================================
        private class AdaptiveEntry
        {
            public Material Material;
            public bool HasDetail;
            public bool HasParallax;
            public float DetailAlbedoScale;
            public float DetailNormalScale;
            public float ParallaxScale;
            public float BumpScale;
        }

        private static readonly Dictionary<int, AdaptiveEntry> AdaptiveRegistry =
            new Dictionary<int, AdaptiveEntry>();
        private static int _appliedTier = -1;
        private static bool _tierSubscribed;

        /// <summary>Enregistre un matériau externe (piste glace, neige,
        /// clones palette du merger) pour la dégradation fragment par
        /// palier. Capture l'état de base puis applique le palier courant.</summary>
        public static void RegisterAdaptiveMaterial(Material mat)
        {
            if (mat == null) return;
            EnsureTierSubscription();
            var entry = new AdaptiveEntry
            {
                Material = mat,
                // Texture présente = couche existante même si le palier
                // courant a coupé le keyword (clone palette créé en
                // course dégradée : il doit pouvoir remonter en qualité).
                HasDetail = mat.IsKeywordEnabled("_DETAIL_MULX2") ||
                    (mat.HasProperty("_DetailAlbedoMap") &&
                     mat.GetTexture("_DetailAlbedoMap") != null),
                HasParallax = mat.IsKeywordEnabled("_PARALLAXMAP") ||
                    (mat.HasProperty("_ParallaxMap") &&
                     mat.GetTexture("_ParallaxMap") != null),
                DetailAlbedoScale = mat.HasProperty("_DetailAlbedoMapScale")
                    ? mat.GetFloat("_DetailAlbedoMapScale") : 0f,
                DetailNormalScale = mat.HasProperty("_DetailNormalMapScale")
                    ? mat.GetFloat("_DetailNormalMapScale") : 0f,
                ParallaxScale = mat.HasProperty("_Parallax")
                    ? mat.GetFloat("_Parallax") : 0f,
                BumpScale = mat.HasProperty("_BumpScale")
                    ? mat.GetFloat("_BumpScale") : 1f,
            };
            if (AdaptiveQuality.Tier == 1 && entry.HasDetail)
            {
                // Échelle capturée déjà réduite à 75 % par le palier 1.
                entry.DetailAlbedoScale /= 0.75f;
                entry.DetailNormalScale /= 0.75f;
            }
            AdaptiveRegistry[mat.GetInstanceID()] = entry;
            SyncAdaptiveTier();
            ApplyTierToEntry(entry, _appliedTier < 0 ? 0 : _appliedTier);
        }

        private static void EnsureTierSubscription()
        {
            if (_tierSubscribed) return;
            _tierSubscribed = true;
            AdaptiveQuality.OnTierChanged += OnAdaptiveTierChanged;
        }

        private static void OnAdaptiveTierChanged(int tier)
        {
            _appliedTier = tier;
            foreach (AdaptiveEntry entry in AdaptiveRegistry.Values)
                if (entry.Material != null) ApplyTierToEntry(entry, tier);
        }

        private static void SyncAdaptiveTier()
        {
            int tier = AdaptiveQuality.Tier;
            if (tier == _appliedTier) return;
            OnAdaptiveTierChanged(tier);
        }

        private static void ApplyTierToEntry(AdaptiveEntry entry, int tier)
        {
            Material mat = entry.Material;
            if (entry.HasParallax)
            {
                if (tier >= 1) mat.DisableKeyword("_PARALLAXMAP");
                else
                {
                    mat.EnableKeyword("_PARALLAXMAP");
                    if (mat.HasProperty("_Parallax"))
                        mat.SetFloat("_Parallax", entry.ParallaxScale);
                }
            }
            if (entry.HasDetail)
            {
                if (tier >= 2) mat.DisableKeyword("_DETAIL_MULX2");
                else
                {
                    mat.EnableKeyword("_DETAIL_MULX2");
                    float k = tier == 1 ? 0.75f : 1f;
                    if (mat.HasProperty("_DetailAlbedoMapScale"))
                        mat.SetFloat("_DetailAlbedoMapScale",
                            entry.DetailAlbedoScale * k);
                    if (mat.HasProperty("_DetailNormalMapScale"))
                        mat.SetFloat("_DetailNormalMapScale",
                            entry.DetailNormalScale * k);
                }
            }
            if (mat.HasProperty("_BumpScale"))
                mat.SetFloat("_BumpScale",
                    entry.BumpScale * (tier >= 3 ? 0.5f : 1f));
        }

        // ================================================================
        // Textures procédurales tuilables (générées une fois, cachées).
        // BaseMap = variation d'albédo faible contraste ; BumpMap =
        // normales tangentes dérivées du même champ de hauteur.
        // ================================================================
        private static Texture2D[] _baseMaps;
        private static Texture2D[] _normalMaps;
        private static Texture2D[] _heightMaps;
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
            new Vector2(3f, 2f),  // Fur (mèches directionnelles)
            new Vector2(3.5f, 3.5f), // Foliage (grappes de feuilles)
            new Vector2(2.5f, 2.5f), // Stone (facettes)
            new Vector2(6f, 6f),  // Sand (grain + ondulations)
            new Vector2(5f, 5f),  // Grass (brins)
        };
        // Bump renforcé 3.1 : les normales doivent se lire à 5-15 m,
        // pas seulement en gros plan éditeur.
        private static readonly float[] BumpScales =
            { 0f, 0.12f, 0.50f, 0.65f, 0.28f, 0.35f, 0f, 0.50f, 0.07f,
              0.55f, 0.08f, 0.42f, 0.70f, 0.75f, 0.38f, 0.45f };
        // Detail map partagée (albédo x2 + normales) : échelle UV propre
        // et force par variante. 0 = pas de détail (sucre d'orge, peau
        // quasi nulle : le visage ne doit jamais grainer).
        private static readonly float[] DetailScales =
            { 0f, 9f, 7f, 6f, 8f, 10f, 0f, 9f, 7f, 8f, 0f, 8f, 6f, 7f, 11f, 9f };
        private static readonly float[] DetailStrengths =
            { 0f, 0.50f, 0.45f, 0.60f, 0.40f, 0.42f, 0f, 0.50f, 0.35f,
              0.50f, 0f, 0.60f, 0.65f, 0.70f, 0.55f, 0.60f };
        // Parallaxe (hauteur = champ procédural de la variante) :
        // surfaces plates/minérales uniquement, échelle URP 0,005-0,08.
        private static readonly float[] ParallaxScales =
            { 0f, 0f, 0.020f, 0.028f, 0.022f, 0f, 0f, 0f, 0f, 0f,
              0f, 0f, 0f, 0.040f, 0.018f, 0f };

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
            // Couche détail haute fréquence (3.1) : une seule paire de
            // textures partagée par tout le jeu, échelle/force par
            // variante. C'est elle qui casse l'aplat en gros plan.
            if (DetailScales[variant] > 0f && mat.HasProperty("_DetailAlbedoMap"))
            {
                EnsureDetailTextures();
                Vector2 detailScale = new Vector2(
                    DetailScales[variant], DetailScales[variant]);
                mat.SetTexture("_DetailAlbedoMap", _detailAlbedo);
                mat.SetTextureScale("_DetailAlbedoMap", detailScale);
                if (mat.HasProperty("_DetailAlbedoMapScale"))
                    mat.SetFloat("_DetailAlbedoMapScale",
                        DetailStrengths[variant]);
                if (mat.HasProperty("_DetailNormalMap"))
                {
                    mat.SetTexture("_DetailNormalMap", _detailNormal);
                    mat.SetTextureScale("_DetailNormalMap", detailScale);
                    if (mat.HasProperty("_DetailNormalMapScale"))
                        mat.SetFloat("_DetailNormalMapScale",
                            DetailStrengths[variant] * 0.85f);
                }
                mat.EnableKeyword("_DETAIL_MULX2");
            }
            // Parallaxe (3.1) : la hauteur est le champ procédural déjà
            // généré pour la variante, réutilisé tel quel.
            if (ParallaxScales[variant] > 0f && mat.HasProperty("_ParallaxMap")
                && _heightMaps != null && _heightMaps[variant] != null)
            {
                mat.SetTexture("_ParallaxMap", _heightMaps[variant]);
                mat.SetTextureScale("_ParallaxMap", TexScales[variant]);
                if (mat.HasProperty("_Parallax"))
                    mat.SetFloat("_Parallax", ParallaxScales[variant]);
                mat.EnableKeyword("_PARALLAXMAP");
            }
        }

        private static Texture2D _detailAlbedo;
        private static Texture2D _detailNormal;
        /// <summary>Detail map 512 partagée : grain multi-échelle centré
        /// sur le gris moyen (mode MULX2 : 0,5 = neutre), normales
        /// dérivées du même champ. Générée une fois, ~1 Mo en mémoire.</summary>
        private static void EnsureDetailTextures()
        {
            if (_detailAlbedo != null) return;
            const int size = 512;
            float[] coarse = Fbm(size, 9, 9, 90210);
            float[] fine = Fbm(size, 42, 42, 1357);
            float[] field = new float[size * size];
            var pixels = new Color32[size * size];
            for (int i = 0; i < field.Length; i++)
            {
                float h = coarse[i] * 0.45f + fine[i] * 0.55f;
                field[i] = h;
                // Amplitude contenue (±16 %) : matière, pas saleté.
                float g = 0.5f + (h - 0.5f) * 0.32f;
                byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(g) * 255f);
                pixels[i] = new Color32(b, b, b, 255);
            }
            _detailAlbedo = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "PND_DetailAlbedo",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            _detailAlbedo.SetPixels32(pixels);
            _detailAlbedo.Apply(true, true);
            _detailNormal = MakeNormalTexture(field, size, false,
                "PND_DetailNormal");
        }

        private static void EnsureTextures(int variant)
        {
            if (_baseMaps == null)
            {
                _baseMaps = new Texture2D[TexVariantCount];
                _normalMaps = new Texture2D[TexVariantCount];
                _heightMaps = new Texture2D[TexVariantCount];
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
            // Contraste d'albédo renforcé (3.1) : chaque matière doit se
            // lire à distance de course, la couleur reste dominante.
            switch (variant)
            {
                case TexSnow:
                    height = Fbm(size, 4, 4, 12345);
                    albedoMin = 0.84f; albedoMax = 1.0f; sparkle = true;
                    break;
                case TexWood:
                    height = WoodField(size);
                    albedoMin = 0.66f; albedoMax = 1.0f;
                    break;
                case TexIce:
                    height = RidgeField(size);
                    albedoMin = 0.86f; albedoMax = 1.0f;
                    break;
                case TexKnit:
                    height = KnitField(size);
                    albedoMin = 0.78f; albedoMax = 1.0f;
                    break;
                case TexHair:
                    height = HairField(size);
                    albedoMin = 0.86f; albedoMax = 1.0f;
                    break;
                case TexQuilt:
                    height = QuiltField(size);
                    albedoMin = 0.82f; albedoMax = 1.0f;
                    break;
                case TexFabric:
                    height = FabricField(size);
                    albedoMin = 0.86f; albedoMax = 1.0f;
                    break;
                case TexFur:
                    height = FurField(size);
                    albedoMin = 0.80f; albedoMax = 1.0f;
                    break;
                case TexFoliage:
                    height = FoliageField(size);
                    albedoMin = 0.58f; albedoMax = 1.0f;
                    break;
                case TexStone:
                    height = StoneField(size);
                    albedoMin = 0.62f; albedoMax = 1.0f;
                    break;
                case TexSand:
                    height = SandField(size);
                    albedoMin = 0.82f; albedoMax = 1.0f;
                    break;
                case TexGrass:
                    height = GrassField(size);
                    albedoMin = 0.66f; albedoMax = 1.0f;
                    break;
                default: // MicroGrain : deux échelles (5.0.0, plus fin)
                    float[] coarseGrain = Fbm(size, 14, 14, 4242);
                    float[] fineGrain = Fbm(size, 52, 52, 4243);
                    height = new float[size * size];
                    for (int i = 0; i < height.Length; i++)
                        height[i] = coarseGrain[i] * 0.55f + fineGrain[i] * 0.45f;
                    albedoMin = 0.92f; albedoMax = 1.0f;
                    break;
            }

            _baseMaps[variant] = MakeAlbedoTexture(height, size, albedoMin, albedoMax,
                "PND_ProcBase" + variant);
            if (BumpScales[variant] > 0f)
                _normalMaps[variant] = MakeNormalTexture(height, size, sparkle,
                    "PND_ProcNormal" + variant);
            if (ParallaxScales[variant] > 0f)
                _heightMaps[variant] = MakeAlbedoTexture(height, size, 0f, 1f,
                    "PND_ProcHeight" + variant);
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
                anisoLevel = 8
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
            const float strength = 1.45f; // 5.0.0 : matière fine, pas crunchy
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
                anisoLevel = 8
            };
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>Bruit de valeur tuilable (réseau périodique), fbm
        /// 5 octaves (5.0.0 : grain plus fin ; octave sautée si sa
        /// période dépasse la moitié de la texture, anti-aliasing).</summary>
        private static float[] Fbm(int size, int periodX, int periodY, int seed)
        {
            var field = new float[size * size];
            float amplitude = 0.5f, total = 0f;
            int px = periodX, py = periodY;
            for (int octave = 0; octave < 5; octave++)
            {
                if (px > size / 2 || py > size / 2) break;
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

        /// <summary>Tissage toile (5.0.0) : fils chaîne/trame alternés
        /// en damier tuilable + micro-bruit — le tissu se lit comme du
        /// tissu en gros plan, plus comme du bruit générique.</summary>
        private static float[] FabricField(int size)
        {
            float[] noise = Fbm(size, 20, 20, 777);
            var field = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                float u = x / (float)size * 32f;
                float v = y / (float)size * 32f;
                float warp = 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 2f);
                float weft = 0.5f + 0.5f * Mathf.Sin(v * Mathf.PI * 2f);
                // Damier : le fil dominant alterne à chaque croisement.
                float checker = ((Mathf.FloorToInt(u) + Mathf.FloorToInt(v)) % 2 == 0)
                    ? warp : weft;
                field[i] = Mathf.Clamp01(checker * 0.62f + noise[i] * 0.38f);
            }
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

        /// <summary>Mèches de fourrure : stries verticales épaisses
        /// déformées, plus grossières que les cheveux (bordures, pompons).</summary>
        private static float[] FurField(int size)
        {
            float[] warp = Fbm(size, 3, 5, 24680);
            float[] fine = Fbm(size, 30, 30, 11223);
            var field = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                float strand = 0.5f + 0.5f * Mathf.Sin(
                    (x / (float)size * 22f + warp[i] * 3.2f) * Mathf.PI * 2f);
                field[i] = Mathf.Clamp01(
                    Mathf.Pow(strand, 1.4f) * 0.72f + fine[i] * 0.38f);
            }
            return field;
        }

        /// <summary>Grappes de feuilles : cellules de bruit seuillées
        /// (amas clairs) sur fond sombre + micro-grain — la canopée
        /// cesse d'être une boule lisse, sans un seul triangle de plus.</summary>
        private static float[] FoliageField(int size)
        {
            float[] clumps = Fbm(size, 7, 7, 60613);
            float[] leaves = Fbm(size, 26, 26, 31415);
            float[] fine = Fbm(size, 52, 52, 2718);
            var field = new float[size * size];
            for (int i = 0; i < field.Length; i++)
            {
                float clump = Mathf.SmoothStep(0.32f, 0.72f, clumps[i]);
                float leaf = Mathf.SmoothStep(0.38f, 0.78f, leaves[i]);
                field[i] = Mathf.Clamp01(
                    clump * 0.42f + leaf * 0.40f + fine[i] * 0.28f);
            }
            return field;
        }

        /// <summary>Pierre : grandes facettes (bruit quantifié) +
        /// fissures en crête inversée + grain.</summary>
        private static float[] StoneField(int size)
        {
            float[] facets = Fbm(size, 5, 5, 161803);
            float[] cracks = Fbm(size, 8, 8, 141421);
            float[] grain = Fbm(size, 34, 34, 57721);
            var field = new float[size * size];
            for (int i = 0; i < field.Length; i++)
            {
                float facet = Mathf.Floor(facets[i] * 5f) / 5f;
                float crack = 1f - Mathf.Abs(cracks[i] * 2f - 1f);
                crack = Mathf.Pow(crack, 6f);
                field[i] = Mathf.Clamp01(
                    facet * 0.55f + grain[i] * 0.35f + 0.18f - crack * 0.55f);
            }
            return field;
        }

        /// <summary>Sable : ondulations de vent diagonales déformées +
        /// grain fin scintillant.</summary>
        private static float[] SandField(int size)
        {
            float[] warp = Fbm(size, 3, 3, 112358);
            float[] grain = Fbm(size, 44, 44, 81321);
            var field = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                float ripple = 0.5f + 0.5f * Mathf.Sin(
                    ((x + y * 0.35f) / (float)size * 9f + warp[i] * 2.2f)
                    * Mathf.PI * 2f);
                field[i] = Mathf.Clamp01(
                    ripple * 0.52f + grain[i] * 0.48f);
            }
            return field;
        }

        /// <summary>Herbe : brins verticaux fins inclinés par le bruit,
        /// touffes claires/sombres en grandes nappes.</summary>
        private static float[] GrassField(int size)
        {
            float[] warp = Fbm(size, 4, 4, 999331);
            float[] patches = Fbm(size, 5, 5, 555777);
            var field = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                float blade = 0.5f + 0.5f * Mathf.Sin(
                    (x / (float)size * 46f + warp[i] * 4.5f
                     + y / (float)size * 3f) * Mathf.PI * 2f);
                field[i] = Mathf.Clamp01(
                    Mathf.Pow(blade, 1.7f) * 0.58f + patches[i] * 0.50f);
            }
            return field;
        }

        private static float Smooth(float t)
        {
            return t * t * (3f - 2f * t);
        }
    }
}
