using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Portraits fidèles des héros, rendus depuis les modèles 3D refaits
    /// (HeroFactory) — remplace l'ancien avatar générique « Père Noël
    /// recoloré » de l'UI. Chaque portrait montre le vrai personnage :
    /// Niko parka turquoise/écharpe rouge, Santa barbe/bonnet, Zia
    /// couettes lilas/lunettes cyan, Kai safari/jumelles, Amira rousse/
    /// lunettes sur la tête, Elaphe queue de cheval/bandeau étoile rose,
    /// Arsalan pointes ébouriffées/bandeau étoile orange (logo ELARUSH).
    ///
    /// Usage UI (sélection, boutique, HUD, game over, dashboard) :
    ///   image.sprite = HeroPortraitProvider.GetPortraitSprite("zia", skin);
    ///   image.sprite = HeroPortraitProvider.GetPortraitSprite(CharacterId.Zia, 0);
    ///   // icône d'identité (accueil/profil/sélection) : skin ÉQUIPÉ du héros
    ///   image.sprite = HeroPortraitProvider.GetEquippedPortraitSprite("zia");
    /// Fond transparent, cadrage tête + épaules, pose de présentation,
    /// expression sourire. Fonctionne en Play Mode et en Editor (le
    /// showcase DA génère les PNG de contrôle avec cette API).
    ///
    /// CORRECTIF P1 icônes (agent 3/6, base a848708) — causes corrigées :
    /// 1) Un rendu raté (transparent/blanc/silhouette noire, 1er rendu
    ///    URP pas chaud) était mis en cache POUR LA SESSION : icône
    ///    blanche/vide partout ensuite. Désormais chaque rendu est
    ///    VALIDÉ (couverture alpha, ni blanc lavé ni noir uniforme),
    ///    re-rendu jusqu'à 3 fois, et en dernier recours remplacé par
    ///    une icône de repli PROPRE au héros (couleurs catalogue +
    ///    initiale), jamais blanche/vide/autre héros, avec réessai
    ///    automatique du vrai portrait toutes les 10 s.
    /// 2) Texture/sprite du cache sans HideAndDontSave : un
    ///    déchargement pouvait les détruire sous les Image déjà
    ///    affichées (carré blanc). Ils sont désormais protégés.
    /// 3) Tenue/accessoires changés après un premier affichage : le
    ///    cache UiFactory (clé id+skin, hors périmètre) ne re-demande
    ///    jamais le portrait. L'entrée cache est donc STABLE par
    ///    (héros, skin, taille, expression) et ses pixels sont
    ///    ré-écrits EN PLACE quand la signature vestiaire change
    ///    (contrôle 2 Hz + à chaque demande) : toutes les icônes déjà
    ///    à l'écran se mettent à jour immédiatement, sans re-création.
    /// 4) Id invalide (enum hors 0..6 ou texte inconnu) : HeroFactory
    ///    retomberait sur Niko (mauvais héros). Le provider refuse
    ///    (null) au lieu d'illustrer un autre personnage.
    /// 5) Skin/taille normalisés AVANT la clé (avant : clé skin bouclé
    ///    mais rendu skin brut, clé taille non clampée).
    /// </summary>
    public static class HeroPortraitProvider
    {
        private const int PortraitLayer = 31;
        private const float FallbackRetrySeconds = 10f;
        private const int MaxRenderAttempts = 3;

        /// <summary>Entrée stable : même Texture2D/Sprite toute la
        /// session pour (héros, skin, taille, expression) ; seuls les
        /// pixels changent (tenue/accessoires, sortie de repli).</summary>
        private sealed class Entry
        {
            public CharacterId Hero;
            public int Skin;
            public int Size;
            public HeroExpression Expression;
            public string Wardrobe;
            public Texture2D Texture;
            public Sprite Sprite;
            public bool IsFallback;
            public float NextRetryAt;
        }

        private static readonly Dictionary<string, Entry> Entries =
            new Dictionary<string, Entry>();
        private static HeroPortraitRefreshTicker _ticker;

        /// <summary>Convertit l'id texte UI ("niko", "zia", "kai",
        /// "amira", "santa", "elaphe", "arsalan"). Source unique :
        /// CharacterCatalog.TryParseId (avant : copie locale avec casts
        /// (CharacterId)5/6, risque de divergence de mapping).</summary>
        public static bool TryParseId(string id, out CharacterId character)
        {
            return CharacterCatalog.TryParseId(id, out character);
        }

        /// <summary>Skin équipé du héros (0..2), possession vérifiée
        /// (EconomyManager.EquippedSkin : un skin non possédé retombe
        /// sur 0, Santa/Elaphe/Arsalan via clé frost:). C'est CE skin
        /// que les icônes d'identité doivent montrer ; les appelants
        /// qui passent skinIndex=0 en dur affichent la tenue classique
        /// même après équipement d'un skin 1/2.</summary>
        public static int EquippedSkinIndex(CharacterId character)
        {
            if (!CharacterCatalog.IsValid(character)) return 0;
            try
            {
                return NormalizeSkin(EconomyManager.Instance
                    .EquippedSkin(character));
            }
            catch { return 0; }
        }

        public static int EquippedSkinIndex(string id)
        {
            return TryParseId(id, out CharacterId character)
                ? EquippedSkinIndex(character) : 0;
        }

        /// <summary>Portrait d'identité au skin équipé (accueil, profil,
        /// sélection, menus). Null si id inconnu : jamais un autre héros.</summary>
        public static Sprite GetEquippedPortraitSprite(string id, int size = 512)
        {
            return TryParseId(id, out CharacterId character)
                ? GetEquippedPortraitSprite(character, size) : null;
        }

        public static Sprite GetEquippedPortraitSprite(
            CharacterId character, int size = 512)
        {
            return GetPortraitSprite(character,
                EquippedSkinIndex(character), size);
        }

        /// <summary>Signature tenue+accessoires effectifs du héros :
        /// change dès qu'un équipement/essayage change. Exposée pour
        /// les clés de pré-rendu (HeroReactionHud).</summary>
        public static string WardrobeSignature(CharacterId character)
        {
            if (!CharacterCatalog.IsValid(character)) return "invalid";
            try
            {
                OutfitDefinition effective =
                    WardrobeCatalog.EffectiveOutfit(character);
                string signature = effective != null ? effective.Id : "classic";
                foreach (AccessoryDefinition acc in
                         WardrobeCatalog.EffectiveAccessories(character))
                    signature += "+" + acc.Id;
                return signature;
            }
            catch { return "classic"; }
        }

        public static Sprite GetPortraitSprite(string id, int skinIndex = 0, int size = 512)
        {
            return TryParseId(id, out CharacterId character)
                ? GetPortraitSprite(character, skinIndex, size)
                : null;
        }

        public static Sprite GetPortraitSprite(CharacterId character, int skinIndex = 0,
            int size = 512)
        {
            return GetPortraitSprite(character, skinIndex, size, HeroExpression.Smile);
        }

        /// <summary>
        /// Portrait EXPRESSIF (V3 réactions HUD) : même cadrage, expression
        /// forcée (Joy = grand rire, Fear = bouche « O » + sourcils relevés,
        /// Determined = sourcils froncés de champion). Rendu une fois par
        /// (héros, skin, taille, expression) puis caché : les réactions HUD
        /// ne paient le rendu qu'à la première apparition de chaque émotion.
        /// Null uniquement si le héros est invalide ; un échec de rendu
        /// donne l'icône de repli du héros, jamais un sprite blanc/vide.
        /// </summary>
        public static Sprite GetPortraitSprite(CharacterId character, int skinIndex,
            int size, HeroExpression expression)
        {
            Entry entry = GetEntry(character, skinIndex, size, expression);
            return entry != null ? entry.Sprite : null;
        }

        public static Texture2D GetPortrait(string id, int skinIndex = 0, int size = 512)
        {
            return TryParseId(id, out CharacterId character)
                ? GetPortrait(character, skinIndex, size)
                : null;
        }

        public static Texture2D GetPortrait(CharacterId character, int skinIndex = 0,
            int size = 512)
        {
            return GetPortrait(character, skinIndex, size, HeroExpression.Smile);
        }

        /// <summary>Texture stable du portrait : ses pixels peuvent être
        /// ré-écrits en place (changement de tenue, sortie de repli),
        /// ne pas la détruire ni la modifier côté appelant.</summary>
        public static Texture2D GetPortrait(CharacterId character, int skinIndex,
            int size, HeroExpression expression)
        {
            Entry entry = GetEntry(character, skinIndex, size, expression);
            return entry != null ? entry.Texture : null;
        }

        /// <summary>True si l'icône actuellement servie pour ce héros est
        /// le repli dessiné (rendu 3D en échec, réessai programmé) plutôt
        /// que le vrai portrait. Diagnostic/QA.</summary>
        public static bool IsFallbackPortrait(CharacterId character,
            int skinIndex = 0, int size = 512)
        {
            string key = Key(character, NormalizeSkin(skinIndex),
                NormalizeSize(size), HeroExpression.Smile);
            return Entries.TryGetValue(key, out Entry entry)
                && entry.IsFallback;
        }

        /// <summary>Ré-écrit en place les portraits périmés (tenue/
        /// accessoires changés, repli à réessayer), au plus maxRenders
        /// rendus par appel. Appelé par le ticker 2 Hz et utilisable par
        /// les écrans menus avant affichage pour une mise à jour
        /// synchrone. Retourne le nombre d'entrées rafraîchies.</summary>
        public static int RefreshStalePortraits(int maxRenders = 2)
        {
            if (Entries.Count == 0 || maxRenders <= 0) return 0;
            int refreshed = 0;
            // Copie : TryRefreshEntry ne modifie pas le dictionnaire,
            // mais un rendu peut déclencher des demandes imbriquées.
            var snapshot = new List<Entry>(Entries.Values);
            for (int i = 0; i < snapshot.Count && refreshed < maxRenders; i++)
            {
                if (IsStale(snapshot[i]) && TryRefreshEntry(snapshot[i]))
                    refreshed++;
            }
            return refreshed;
        }

        private static int NormalizeSkin(int skinIndex)
        {
            return ((skinIndex % 3) + 3) % 3;
        }

        private static int NormalizeSize(int size)
        {
            return Mathf.Clamp(size, 64, 1024);
        }

        private static string Key(CharacterId character, int skin, int size,
            HeroExpression expression)
        {
            return character + "_" + skin + "_" + size +
                   (expression == HeroExpression.Smile ? "" : "_" + expression);
        }

        private static Entry GetEntry(CharacterId character, int skinIndex,
            int size, HeroExpression expression)
        {
            // Jamais le portrait d'un autre héros : HeroFactory retomberait
            // sur Niko pour un id hors catalogue.
            if (!CharacterCatalog.IsValid(character)) return null;
            int skin = NormalizeSkin(skinIndex);
            int normalizedSize = NormalizeSize(size);
            string key = Key(character, skin, normalizedSize, expression);
            if (Entries.TryGetValue(key, out Entry entry))
            {
                if (entry.Texture == null || entry.Sprite == null)
                {
                    // Texture détruite malgré HideAndDontSave (reset
                    // graphique agressif) : on repart d'une entrée neuve
                    // plutôt que de servir un sprite blanc.
                    Entries.Remove(key);
                }
                else
                {
                    if (IsStale(entry)) TryRefreshEntry(entry);
                    return entry;
                }
            }

            entry = new Entry
            {
                Hero = character,
                Skin = skin,
                Size = normalizedSize,
                Expression = expression,
                Wardrobe = WardrobeSignature(character)
            };
            Texture2D rendered = Render(entry.Hero, entry.Skin, entry.Size,
                entry.Expression);
            if (rendered != null)
            {
                entry.Texture = rendered;
                entry.IsFallback = false;
            }
            else
            {
                entry.Texture = BuildFallbackTexture(entry.Hero, entry.Size);
                entry.IsFallback = true;
                entry.NextRetryAt = Time.realtimeSinceStartup
                    + FallbackRetrySeconds;
                Debug.LogWarning("[HeroPortrait] Rendu invalide pour "
                    + entry.Hero + " skin " + entry.Skin
                    + " : icône de repli du héros, réessai dans "
                    + FallbackRetrySeconds + " s.");
            }
            entry.Texture.hideFlags = HideFlags.HideAndDontSave;
            entry.Sprite = Sprite.Create(entry.Texture,
                new Rect(0f, 0f, entry.Texture.width, entry.Texture.height),
                new Vector2(0.5f, 0.5f), 100f);
            entry.Sprite.name = "Portrait_" + key;
            entry.Sprite.hideFlags = HideFlags.HideAndDontSave;
            Entries[key] = entry;
            EnsureTicker();
            return entry;
        }

        private static bool IsStale(Entry entry)
        {
            if (entry.Texture == null) return false;
            if (entry.IsFallback)
                return Time.realtimeSinceStartup >= entry.NextRetryAt;
            return WardrobeSignature(entry.Hero) != entry.Wardrobe;
        }

        /// <summary>Re-rend l'entrée et ré-écrit ses pixels EN PLACE :
        /// le Sprite déjà distribué (cache UiFactory, Image à l'écran)
        /// montre la nouvelle tenue sans que l'appelant re-demande.
        /// Échec de rendu : on garde l'image actuelle (bon héros, tenue
        /// précédente ou repli) et on réessaiera.</summary>
        private static bool TryRefreshEntry(Entry entry)
        {
            string wardrobe = WardrobeSignature(entry.Hero);
            Texture2D rendered = Render(entry.Hero, entry.Skin, entry.Size,
                entry.Expression);
            if (rendered == null)
            {
                entry.NextRetryAt = Time.realtimeSinceStartup
                    + FallbackRetrySeconds;
                if (!entry.IsFallback)
                {
                    // Tenue changée mais rendu raté : marquer en repli
                    // de réessai sans perdre l'image du bon héros.
                    entry.IsFallback = true;
                }
                return false;
            }
            entry.Texture.SetPixels32(rendered.GetPixels32());
            entry.Texture.Apply(true);
            Object.DestroyImmediate(rendered);
            entry.Wardrobe = wardrobe;
            entry.IsFallback = false;
            return true;
        }

        private static void EnsureTicker()
        {
            if (_ticker != null || !Application.isPlaying) return;
            var go = new GameObject("HeroPortraitRefreshTicker");
            go.hideFlags = HideFlags.HideAndDontSave;
            Object.DontDestroyOnLoad(go);
            _ticker = go.AddComponent<HeroPortraitRefreshTicker>();
        }

        // ------------------------------------------------------------------
        // Validation du rendu + icône de repli propre au héros
        // ------------------------------------------------------------------

        /// <summary>Un portrait valide couvre une part raisonnable du
        /// cadre, n'est ni un fond plein, ni lavé blanc, ni une
        /// silhouette noire, ni une couleur plate. Seuils larges : le
        /// vrai portrait (tête+épaules, marges transparentes) couvre
        /// ~15-45 % du cadre avec des dizaines de teintes.</summary>
        private static bool IsValidPortrait(Color32[] px)
        {
            if (px == null || px.Length == 0) return false;
            int opaque = 0, nearWhite = 0, nearBlack = 0;
            var buckets = new HashSet<int>();
            // Échantillonnage 1/4 : suffisant et rapide même en 1024.
            for (int i = 0; i < px.Length; i += 4)
            {
                Color32 c = px[i];
                if (c.a <= 16) continue;
                opaque++;
                if (c.a > 200)
                {
                    if (c.r > 245 && c.g > 245 && c.b > 245) nearWhite++;
                    if (c.r < 14 && c.g < 14 && c.b < 14) nearBlack++;
                }
                buckets.Add(((c.r >> 5) << 6) | ((c.g >> 5) << 3) | (c.b >> 5));
            }
            int sampled = (px.Length + 3) / 4;
            float coverage = opaque / (float)sampled;
            if (coverage < 0.02f || coverage > 0.98f) return false;
            if (opaque > 0 && (nearWhite > opaque * 0.92f
                    || nearBlack > opaque * 0.92f)) return false;
            return buckets.Count >= 6;
        }

        /// <summary>Icône de repli dessinée : disque aux couleurs
        /// catalogue du héros, anneau accent, étoile secondaire et
        /// initiale blanche. Distincte pour chacun des 7 héros, jamais
        /// blanche ni vide ; remplacée en place par le vrai portrait
        /// dès qu'un rendu réussit.</summary>
        private static Texture2D BuildFallbackTexture(CharacterId character,
            int size)
        {
            CharacterDefinition def = CharacterCatalog.Get(character);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 4,
                name = "PortraitFallback_" + character
            };
            Color32 primary = def.PrimaryColor;
            Color32 secondary = def.SecondaryColor;
            Color32 accent = def.AccentColor;
            var px = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            float radius = size * 0.46f;
            string[] glyph = InitialGlyph(def.DisplayName);
            float glyphScale = size / 96f; // glyphe 5x7 -> ~52x75 en 512
            float glyphW = 5f * glyphScale * 2f;
            float glyphH = 7f * glyphScale * 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - center, dy = y - center;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist > radius) continue; // transparent
                Color32 color = dist > radius * 0.90f ? accent : primary;
                // Étoile secondaire centrée bas (signature ELARUSH et
                // marqueur commun), initiale par-dessus au centre.
                if (InsideStar(dx, dy + size * 0.16f, size * 0.30f))
                    color = secondary;
                float gx = (x - (center - glyphW * 0.5f)) / (glyphW / 5f);
                float gy = ((center + glyphH * 0.42f) - y) / (glyphH / 7f);
                int col = Mathf.FloorToInt(gx), row = Mathf.FloorToInt(gy);
                if (row >= 0 && row < 7 && col >= 0 && col < 5
                    && glyph[row][col] == '#')
                    color = new Color32(255, 255, 255, 255);
                color.a = 255;
                px[y * size + x] = color;
            }
            texture.SetPixels32(px);
            texture.Apply(true);
            return texture;
        }

        private static bool InsideStar(float dx, float dy, float radius)
        {
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            if (dist > radius) return false;
            float angle = Mathf.Atan2(dy, dx);
            // Étoile 5 branches approchée par un rayon modulé.
            float limit = radius * (0.62f
                + 0.38f * Mathf.Cos(angle * 5f - Mathf.PI * 0.5f));
            return dist < limit;
        }

        /// <summary>Glyphes 5x7 des initiales des 7 héros
        /// (N, Z, K, A, S, E ; A couvre Amira et Arsalan, distingués
        /// par leurs couleurs catalogue).</summary>
        private static string[] InitialGlyph(string displayName)
        {
            char initial = string.IsNullOrEmpty(displayName)
                ? '?' : char.ToUpperInvariant(displayName[0]);
            switch (initial)
            {
                case 'N': return new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" };
                case 'Z': return new[] { "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####" };
                case 'K': return new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" };
                case 'A': return new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" };
                case 'S': return new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." };
                case 'E': return new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" };
                default: return new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." };
            }
        }

        // ------------------------------------------------------------------
        // Rendu 3D du portrait (inchangé, + validation/retry)
        // ------------------------------------------------------------------

        private static Texture2D Render(CharacterId character, int skinIndex, int size,
            HeroExpression expression = HeroExpression.Smile)
        {
            GameObject stage = new GameObject("HeroPortraitStage");
            stage.hideFlags = HideFlags.HideAndDontSave;
            // Loin de la scène de jeu : aucun objet du niveau dans le cadre.
            stage.transform.position = new Vector3(0f, -200f, 0f);
            try
            {
                GameObject hero = HeroFactory.Create(character, skinIndex);
                hero.transform.SetParent(stage.transform, false);
                SetLayerRecursive(hero.transform, PortraitLayer);
                foreach (ParticleSystem ps in hero.GetComponentsInChildren<ParticleSystem>(true))
                    ps.gameObject.SetActive(false);
                Transform shadow = hero.transform.Find("ContactShadow");
                if (shadow != null) shadow.gameObject.SetActive(false);
                // Le blush transparent (SoftDisc) rend noir sur fond alpha :
                // on le masque pour le portrait (les joues restent rosées
                // par la lumière chaude).
                foreach (Transform t in hero.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Cheek") t.gameObject.SetActive(false);

                HeroAnimator animator = hero.GetComponent<HeroAnimator>();
                if (animator != null)
                {
                    animator.PlayPresent();
                    animator.SetExpression(expression);
                    // Pose figée à un instant lisible de la présentation.
                    for (int i = 0; i < 42; i++) animator.Simulate(1f / 60f);
                    // Kai balaie l'horizon du regard en présentation :
                    // on le recadre face caméra pour le portrait.
                    if (character == CharacterId.Kai)
                        hero.transform.localRotation = Quaternion.Euler(0f, -26f, 0f);
                }

                // 4.0.1 : clé adoucie (2,6 -> 2,05) — la capuche de Niko
                // et la barbe de Santa sortaient cramées en blanc pur,
                // sans modelé, sur les portraits de contrôle.
                AddLight(stage.transform, new Vector3(2.2f, 3.2f, 3.4f),
                    new Color(1f, 0.94f, 0.86f), 2.05f);
                AddLight(stage.transform, new Vector3(-3f, 1.6f, 2.2f),
                    new Color(0.65f, 0.8f, 1f), 1.0f);
                AddLight(stage.transform, new Vector3(0f, 2.4f, -3f),
                    new Color(0.4f, 0.9f, 1f), 1.25f);

                GameObject camObject = new GameObject("HeroPortraitCamera");
                camObject.hideFlags = HideFlags.HideAndDontSave;
                camObject.transform.SetParent(stage.transform, false);
                // Tête + épaules, léger trois-quarts : accessoires signatures
                // visibles (écharpe, barbe, couettes, jumelles, lunettes).
                // 4.0.1 : caméra reculée (z 2,35 -> 2,95) — avant, l'alpha
                // touchait les 4 bords (lunettes/couettes coupées en haut,
                // bras coupés sur les côtés), encore aggravé par le masque
                // circulaire UI. Marge franche autour de la tête désormais
                // (Zia, la plus haute avec son accessoire, comprise).
                // ELARUSH : caméra un peu plus loin/décalée — la queue de
                // cheval haute centrée d'Elaphe (et les pointes d'Arsalan)
                // doivent tenir dans le cadre avec marge, masque circulaire
                // UI compris.
                bool elarush = character == CharacterId.Elaphe
                    || character == CharacterId.Arsalan;
                camObject.transform.localPosition = elarush
                    ? new Vector3(0.38f, 1.66f, 3.20f)
                    : new Vector3(0.45f, 1.62f, 2.95f);
                Camera camera = camObject.AddComponent<Camera>();
                camera.cullingMask = 1 << PortraitLayer;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
                camera.fieldOfView = 30f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 10f;
                camera.transform.LookAt(stage.transform.position +
                    new Vector3(0f, 1.43f, 0f));

                RenderTexture rt = new RenderTexture(size, size, 24,
                    RenderTextureFormat.ARGB32)
                {
                    antiAliasing = 4
                };
                camera.targetTexture = rt;
                Texture2D texture = null;
                // P1 icônes : validation + retry. Le double rendu 4.0.1
                // (1er portrait de session en silhouette quasi noire,
                // matériaux/éclairage URP pas encore chauds) ne suffit
                // pas toujours sur appareil : on relit les pixels, et
                // un rendu transparent/blanc/noir est re-rendu au lieu
                // d'être mis en cache pour toute la session.
                for (int attempt = 0; attempt < MaxRenderAttempts
                        && texture == null; attempt++)
                {
                    camera.Render();
                    camera.Render();
                    RenderTexture previous = RenderTexture.active;
                    RenderTexture.active = rt;
                    // 4.0.1 : mipmaps activés — le portrait 512 est affiché en
                    // 68 à 200 unités UI (profil, chips, HUD) ; sans mip chain
                    // la minification crénelait/scintillait sur les petites
                    // icônes. Bilinear + Clamp : bords nets, pas de bavure.
                    var candidate = new Texture2D(size, size,
                        TextureFormat.RGBA32, true);
                    candidate.filterMode = FilterMode.Bilinear;
                    candidate.wrapMode = TextureWrapMode.Clamp;
                    candidate.anisoLevel = 4;
                    candidate.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
                    RenderTexture.active = previous;
                    if (IsValidPortrait(candidate.GetPixels32()))
                    {
                        Defringe(candidate, size);
                        candidate.Apply(true);
                        candidate.name = "Portrait_" + character
                            + "_" + skinIndex;
                        texture = candidate;
                    }
                    else
                    {
                        Object.DestroyImmediate(candidate);
                    }
                }
                camera.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
                return texture; // null = échec validé, repli côté appelant
            }
            finally
            {
                Object.DestroyImmediate(stage);
            }
        }

        /// <summary>
        /// 4.0.1 : défrange alpha. Le rendu sur fond transparent noir
        /// produit des bords semi-transparents prémultipliés par le noir
        /// (halo sombre sur les fonds clairs/cercles colorés UI) et des
        /// pixels alpha=0 en RGB noir qui assombrissent les mipmaps.
        /// On dé-prémultiplie (RGB /= alpha) puis on dilate la couleur
        /// des bords dans le transparent (2 passes) pour des mips propres.
        /// L'alpha lui-même n'est jamais modifié.
        /// </summary>
        private static void Defringe(Texture2D texture, int size)
        {
            Color32[] px = texture.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                byte a = px[i].a;
                if (a == 0 || a == 255) continue;
                float inv = 255f / a;
                px[i].r = (byte)Mathf.Min(255f, px[i].r * inv);
                px[i].g = (byte)Mathf.Min(255f, px[i].g * inv);
                px[i].b = (byte)Mathf.Min(255f, px[i].b * inv);
            }
            for (int pass = 0; pass < 2; pass++)
            {
                Color32[] src = (Color32[])px.Clone();
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int i = y * size + x;
                    if (src[i].a != 0) continue; // jamais toucher le héros
                    int r = 0, g = 0, b = 0, n = 0;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= size || ny >= size) continue;
                        Color32 c = src[ny * size + nx];
                        if (c.a == 0 && (c.r | c.g | c.b) == 0) continue;
                        r += c.r; g += c.g; b += c.b; n++;
                    }
                    if (n == 0) continue;
                    px[i].r = (byte)(r / n);
                    px[i].g = (byte)(g / n);
                    px[i].b = (byte)(b / n);
                }
            }
            texture.SetPixels32(px);
        }

        private static void AddLight(Transform parent, Vector3 localPosition,
            Color color, float intensity)
        {
            GameObject go = new GameObject("PortraitLight");
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.cullingMask = 1 << PortraitLayer;
            go.transform.LookAt(parent.position + new Vector3(0f, 1.3f, 0f));
        }

        private static void SetLayerRecursive(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            foreach (Transform child in root)
                SetLayerRecursive(child, layer);
        }
    }

    /// <summary>
    /// Veille portraits (P1 icônes) : contrôle 2 Hz les entrées en
    /// cache et ré-écrit en place celles dont la tenue/accessoires ont
    /// changé ou dont le repli doit être réessayé. Indispensable car
    /// les caches UI en aval (UiFactory.PortraitCache, clé id+skin)
    /// ne re-demandent jamais un portrait déjà servi : sans cette
    /// veille, un changement d'équipement laissait l'ancienne icône
    /// sur l'accueil/les menus jusqu'au redémarrage. Au plus 2 rendus
    /// par contrôle, aucun travail si rien n'a changé.
    /// </summary>
    public class HeroPortraitRefreshTicker : MonoBehaviour
    {
        private float _nextCheck;

        private void Update()
        {
            if (Time.realtimeSinceStartup < _nextCheck) return;
            _nextCheck = Time.realtimeSinceStartup + 0.5f;
            HeroPortraitProvider.RefreshStalePortraits(2);
        }
    }
}
