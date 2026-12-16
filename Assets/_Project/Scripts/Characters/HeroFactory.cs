using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Les 5 personnages jouables de FROST RUN, 100 % procéduraux
    /// (meshes lissés lathe/blob/tube/ruban de PrimitiveBuilder, aucun asset
    /// externe, aucune primitive brute pour les pièces maîtresses).
    ///
    /// Direction artistique (références Mustapha) : chibi adorable niveau
    /// Subway Surfers — grosse tête ronde, grands yeux brillants ENFONCÉS
    /// (jamais globuleux : c'est ce qui rendait l'ancien Père Noël effrayant),
    /// joues rosées, petit nez, sourire doux, silhouette lisible de dos
    /// (capuche/écharpe, hotte, couettes, sac à dos, queue de cheval).
    ///   Niko  : enfant, parka turquoise fourrure blanche, écharpe rouge à
    ///           flocon, lunettes orange sur la capuche, bottes rouges.
    ///   Santa : Père Noël mignon refait — barbe nuage ronde (pas pointue),
    ///           joues roses visibles, sourire sous la moustache, bonnet
    ///           retombant, hotte pleine de cadeaux. Ne doit PAS faire peur.
    ///   Zia   : rebelle néon, couettes lilas, casquette à l'envers,
    ///           lunettes cyan, casque autour du cou, mini sac étoile néon.
    ///   Kai   : explorateur safari beige/vert/orange, jumelles au cou,
    ///           grappin à la ceinture, gros sac + lanterne.
    ///   Amira : championne rousse, lunettes sur la tête, combinaison
    ///           orange/turquoise/doré, bottes lacées, queue de cheval.
    ///   Elaphe : héroïne TOP premium du logo ELARUSH — queue de cheval
    ///           brune haute centrée, bandeau cyan à flocons étoile rose, hoodie
    ///           turquoise bordures roses manches courtes, sac rose à poche avant,
    ///           short rose, bracelets roses, baskets blanches/orange.
    ///   Arsalan : héros TOP premium du logo ELARUSH — cheveux bruns
    ///           ébouriffés en pointes, bandeau bleu à étoile orange,
    ///           hoodie bleu capuche/bordures orange manches courtes,
    ///           sac bleu poche zip orange, short bleu, bracelets bleus doubles, baskets
    ///           bleues/orange. Silhouettes propres (pas de recoloriage :
    ///           coiffures, proportions, sacs et tenues sont distincts).
    ///
    /// Convention : origine au sol, face +Z (caméra derrière), hauteur
    /// ~1,70 unité. Hiérarchie animée par HeroAnimator :
    /// Hips &gt; Head, ArmL/R &gt; ForearmL/R, LegL/R &gt; ShinL/R, plus les
    /// nœuds follow-through optionnels Scarf / Beard / Hat (&gt; Pompon) /
    /// HairTail / Hotte / Backpack / Accessory.
    /// Skins 0..2 par personnage (bouclés, tout index accepté).
    /// REFONTE 5.0.0 (retour Mustapha « très jolie 3D, pas des robots
    /// faits à la main », captures 4.1.0) : tête sculptée en volumes
    /// ronds fusionnés (crâne + joues pomme + menton fin, fini la
    /// mâchoire carrée), yeux plus grands, membres effilés en tubes
    /// (épaule/coude/mollet), mains aux doigts courts et épais,
    /// chaussures en blobs coussinés (fini les semelles-boîtes),
    /// panneaux/sacs/poches en volumes bombés plutôt qu'en dalles
    /// RoundedBox, chevelures plus volumineuses à mèches épaisses.
    /// Pivots et noms de nœuds inchangés (HeroAnimator intact).
    /// </summary>
    public static class HeroFactory
    {
        private struct Palette
        {
            public Color Primary, Secondary, Accent, Hair, Pants, Shoes, Skin, Shirt, Iris;
        }

        private enum LegStyle { BootFur, Sneaker, LacedBoot, ShortsBoot, ShortsSneaker }

        // ELARUSH : ids défensifs. Le catalogue (autre chantier) ajoute
        // CharacterId.Elaphe = 5 / Arsalan = 6 ; on ne référence pas ces
        // membres d'enum ici pour compiler avant/après son arrivée.
        private const int ElapheId = 5;
        private const int ArsalanId = 6;
        private static bool IsElaphe(CharacterId id) { return (int)id == ElapheId; }
        private static bool IsArsalan(CharacterId id) { return (int)id == ArsalanId; }
        private static bool IsElarushHero(CharacterId id)
        {
            return IsElaphe(id) || IsArsalan(id);
        }
        private enum MouthStyle { OpenSmile, Grin, Smirk, Determined, Jolly }

        private struct BodySpec
        {
            public Color Torso;
            public float TorsoScaleX, TorsoScaleZ;
            public Vector3 HeadSize;
            public float ShoulderX, ArmThick, LegThick;
            public Color Cuff;
            public bool CuffFur;
            public Color Hand;
            public bool Mitten;
            public LegStyle Legs;
            public Color Sole;
            /// <summary>Hoodie manches courtes ELARUSH : avant-bras peau,
            /// ourlet de manche coloré au coude (bracelet ajouté en déco).</summary>
            public bool ShortSleeve;
            public Color Sock;
            public Color ShortsHem;
        }

        private struct FaceSpec
        {
            public float EyeX, EyeW, EyeH;
            public Color Brow;
            public float BrowThick, BrowTilt;
            public bool Lashes;
            public Color Cheek;
            public float CheekSize;
            public Vector3 NoseSize;
            public Color Nose;
            public MouthStyle Mouth;
            public bool Freckles;
        }

        private struct Rig
        {
            public Transform Root, Hips, Head, ArmL, ArmR, ForearmL, ForearmR, LegL, LegR, ShinL, ShinR;
        }

        // ---------- API publique ----------

        /// <summary>Crée le modèle d'un des 5 personnages (skin 0..2, bouclé),
        /// avec la tenue et les accessoires EFFECTIFS du vestiaire V4
        /// (essayage en cours &gt; équipement sauvegardé &gt; Classique,
        /// voir WardrobeCatalog). C'est le chemin course/accueil/sélection.</summary>
        public static GameObject Create(CharacterId character, int skinIndex)
        {
            return CreateInternal(character, skinIndex,
                WardrobeCatalog.EffectiveOutfit(character),
                WardrobeCatalog.EffectiveAccessories(character));
        }

        /// <summary>Crée le modèle avec une tenue/accessoires EXPLICITES
        /// (aperçu rotatif HeroPreviewRig, fiches boutique) sans lire ni
        /// modifier l'équipement sauvegardé ni l'essayage en cours.
        /// outfitId null/inconnu = tenue Classique du héros.</summary>
        public static GameObject Create(CharacterId character, int skinIndex,
            string outfitId, System.Collections.Generic.IEnumerable<string> accessoryIds)
        {
            OutfitDefinition outfit = WardrobeCatalog.GetOutfit(outfitId);
            if (outfit == null || outfit.Character != character)
                outfit = WardrobeCatalog.GetOutfit(character, OutfitTheme.Classic);
            var accessories = new System.Collections.Generic.List<AccessoryDefinition>();
            if (accessoryIds != null)
                foreach (string id in accessoryIds)
                {
                    AccessoryDefinition acc = WardrobeCatalog.GetAccessory(id);
                    if (acc != null) accessories.Add(acc);
                }
            return CreateInternal(character, skinIndex, outfit, accessories);
        }

        private static GameObject CreateInternal(CharacterId character, int skinIndex,
            OutfitDefinition outfit,
            System.Collections.Generic.List<AccessoryDefinition> accessories)
        {
            int skin = ((skinIndex % 3) + 3) % 3;
            Palette pal = GetPalette(character, skin);
            BodySpec body;
            FaceSpec face;
            GetStyle(character, pal, out body, out face);

            // Nom défensif : si le catalogue n'a pas encore Elaphe/Arsalan,
            // Get() retomberait sur « Niko » — jamais sur ces deux héros.
            string heroName = IsElaphe(character) ? "Elaphe"
                : IsArsalan(character) ? "Arsalan"
                : CharacterCatalog.Get(character).DisplayName;
            GameObject root = new GameObject("Hero_" + heroName);
            Rig rig = BuildBody(root.transform, character, pal, body, face);

            if (IsElaphe(character)) DecorateElaphe(rig, pal);
            else if (IsArsalan(character)) DecorateArsalan(rig, pal);
            else switch (character)
            {
                case CharacterId.Santa: DecorateSanta(rig, pal); break;
                case CharacterId.Zia: DecorateZia(rig, pal); break;
                case CharacterId.Kai: DecorateKai(rig, pal); break;
                case CharacterId.Amira: DecorateAmira(rig, pal); break;
                default: DecorateNiko(rig, pal); break;
            }

            // Ombre de contact douce au sol : HeroAnimator la plaque au sol
            // (elle rétrécit/s'éclaircit quand le héros saute).
            // 3.1 : plus large et plus dense — sur les captures 3.0.0 le
            // héros « flottait » sur la piste, faute d'ancrage au sol.
            GameObject shadow = PrimitiveBuilder.SoftDisc(root.transform, "ContactShadow",
                new Vector3(0f, 0.02f, -0.02f), 0.62f, new Color(0.03f, 0.06f, 0.16f, 0.55f));
            shadow.transform.localScale = new Vector3(0.62f, 1f, 0.50f);

            // Vestiaire V4 : silhouette de tenue + accessoires sur le rig
            // (avant l'animateur, pour que ses nœuds follow-through
            // Scarf/Hat/Hotte de remplacement soient retrouvés).
            WardrobeGeometry.Apply(root, character, outfit, accessories);
            string attachmentError;
            if (!ValidateAttachmentStructure(root, out attachmentError))
                Debug.LogError("[ELARUSH] Attachement héros invalide (" +
                    heroName + ") : " + attachmentError);
            OptimizeHeroRenderers(root);

            HeroAnimator animator = root.AddComponent<HeroAnimator>();
            animator.SetCharacter(character);
            return root;
        }

        /// <summary>
        /// Validation structurelle d'attachement (appelée à chaque
        /// création, coût = un parcours de hiérarchie) : articulations
        /// présentes avec le bon parent, au plus UN nœud actif par nom
        /// follow-through (un remplacement vestiaire ne doit jamais
        /// coexister actif avec la pièce de base), ancres sous Head/Hips
        /// selon la pièce, échelles unitaires sur articulations et
        /// ancres (aucune déformation par parent non uniforme), positions
        /// finies. Retourne false + première erreur trouvée.
        /// </summary>
        public static bool ValidateAttachmentStructure(GameObject root, out string error)
        {
            error = null;
            if (root == null) { error = "racine null"; return false; }
            Transform[] all = root.GetComponentsInChildren<Transform>(true);

            string[] joints = { "Hips", "Head", "ArmL", "ArmR", "ForearmL",
                "ForearmR", "LegL", "LegR", "ShinL", "ShinR",
                "EyeL", "EyeR", "BrowL", "BrowR", "Mouth" };
            for (int i = 0; i < joints.Length; i++)
            {
                Transform joint = FindActiveNode(all, joints[i]);
                if (joint == null)
                {
                    error = "articulation active manquante : " + joints[i];
                    return false;
                }
                if (!IsUnitScale(joint.localScale))
                {
                    error = "échelle non unitaire sur " + joints[i] + " : " + joint.localScale;
                    return false;
                }
            }
            // Chaînes de parenté : tête/bras/jambes sous Hips, avant-bras
            // sous bras, tibias sous jambes, visage sous Head.
            string[,] chains =
            {
                { "Head", "Hips" }, { "ArmL", "Hips" }, { "ArmR", "Hips" },
                { "LegL", "Hips" }, { "LegR", "Hips" },
                { "ForearmL", "ArmL" }, { "ForearmR", "ArmR" },
                { "ShinL", "LegL" }, { "ShinR", "LegR" },
                { "EyeL", "Head" }, { "EyeR", "Head" },
                { "BrowL", "Head" }, { "BrowR", "Head" }, { "Mouth", "Head" },
            };
            for (int i = 0; i < chains.GetLength(0); i++)
            {
                Transform node = FindActiveNode(all, chains[i, 0]);
                if (node == null || node.parent == null
                    || node.parent.name != chains[i, 1])
                {
                    error = chains[i, 0] + " doit être enfant direct de " + chains[i, 1];
                    return false;
                }
            }

            // Pièces follow-through : 0 ou 1 actif, ancre attendue.
            string[,] follow =
            {
                { "Beard", "Head" }, { "Hat", "Head" }, { "HairTail", "Head" },
                { "Scarf", "Hips" }, { "Accessory", "Hips" },
                { "Hotte", "Hips" }, { "Backpack", "Hips" },
                { "ScarfTailA", "Scarf" }, { "ScarfTailB", "Scarf" },
                { "Pompon", "Hat" },
            };
            for (int i = 0; i < follow.GetLength(0); i++)
            {
                int active = 0;
                Transform node = null;
                for (int j = 0; j < all.Length; j++)
                    if (all[j].name == follow[i, 0]
                        && all[j].gameObject.activeInHierarchy)
                    {
                        active++;
                        node = all[j];
                    }
                if (active > 1)
                {
                    error = active + " nœuds actifs '" + follow[i, 0]
                        + "' (base + remplacement vestiaire ?)";
                    return false;
                }
                if (node == null) continue;
                if (!HasAncestorNamed(node, follow[i, 1]))
                {
                    error = follow[i, 0] + " doit être sous " + follow[i, 1];
                    return false;
                }
                if (!IsUnitScale(node.localScale))
                {
                    error = "échelle non unitaire sur " + follow[i, 0];
                    return false;
                }
                // Aucun ancêtre à échelle non uniforme entre l'ancre et
                // la racine : sinon rotation = cisaillement/déformation.
                for (Transform a = node.parent; a != null; a = a.parent)
                    if (!IsUnitScale(a.localScale))
                    {
                        error = "ancêtre " + a.name + " de " + follow[i, 0]
                            + " à échelle non unitaire " + a.localScale;
                        return false;
                    }
            }

            for (int i = 0; i < all.Length; i++)
            {
                Vector3 pos = all[i].localPosition;
                Vector3 scale = all[i].localScale;
                if (float.IsNaN(pos.x) || float.IsNaN(pos.y) || float.IsNaN(pos.z)
                    || float.IsInfinity(pos.x) || float.IsInfinity(pos.y)
                    || float.IsInfinity(pos.z)
                    || scale.x == 0f || scale.y == 0f || scale.z == 0f)
                {
                    error = "transform invalide : " + all[i].name;
                    return false;
                }
            }
            return true;
        }

        private static Transform FindActiveNode(Transform[] all, string name)
        {
            for (int i = 0; i < all.Length; i++)
                if (all[i].name == name && all[i].gameObject.activeInHierarchy)
                    return all[i];
            return null;
        }

        private static bool HasAncestorNamed(Transform node, string name)
        {
            for (Transform a = node.parent; a != null; a = a.parent)
                if (a.name == name) return true;
            return false;
        }

        private static bool IsUnitScale(Vector3 scale)
        {
            return Mathf.Abs(scale.x - 1f) < 0.001f
                && Mathf.Abs(scale.y - 1f) < 0.001f
                && Mathf.Abs(scale.z - 1f) < 0.001f;
        }

        /// <summary>
        /// Compatibilité legacy (GameManager/CharacterManager historiques).
        /// ATTENTION changement voulu par la refonte : HeroId.Niko crée
        /// désormais l'ENFANT Niko (parka turquoise), plus le Père Noël.
        /// Santa s'obtient via Create(CharacterId.Santa, skin).
        /// </summary>
        public static GameObject Create(HeroId hero, int skinIndex)
        {
            return Create(CharacterCatalog.FromLegacyHero(hero), skinIndex);
        }

        /// <summary>
        /// Passe performance renderers du héros (V4, sans régression
        /// visuelle) : les très petites pièces (reflets d'yeux, grelots,
        /// gemmes &lt; 9 cm) et les matériaux transparents ne projettent
        /// plus d'ombre — invisible à l'écran, mais chaque caster coûte
        /// un draw dans la shadow map 2048. Les pièces maîtresses
        /// (torse, tête, membres, cape, hotte) gardent leurs ombres :
        /// l'ancrage au sol premium est préservé. allowOcclusionWhenDynamic
        /// coupé : le héros animé ne doit jamais être culled par
        /// l'occlusion dynamique (disparition d'une frame en menu).
        /// </summary>
        private static void OptimizeHeroRenderers(GameObject root)
        {
            MeshRenderer[] renderers =
                root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer renderer = renderers[i];
                renderer.allowOcclusionWhenDynamic = false;
                if (renderer.shadowCastingMode
                        == UnityEngine.Rendering.ShadowCastingMode.Off)
                    continue;
                Material mat = renderer.sharedMaterial;
                bool transparent = mat != null && mat.color.a < 0.98f;
                Vector3 size = renderer.bounds.size;
                float maxDim = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                if (transparent || maxDim < 0.09f)
                    renderer.shadowCastingMode =
                        UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // ---------- raccourcis matériaux ----------
        private static Material Fabric(Color c) { return MaterialLibrary.GetFabric(c); }
        private static Material Knit(Color c) { return MaterialLibrary.GetKnit(c); }
        private static Material HairM(Color c) { return MaterialLibrary.GetHair(c); }
        private static Material Quilted(Color c) { return MaterialLibrary.GetQuilted(c); }
        private static Material Fur(Color c) { return MaterialLibrary.GetFur(c); }
        private static Material SkinM(Color c) { return MaterialLibrary.GetSkin(c); }
        private static Material Leather(Color c) { return MaterialLibrary.GetLeather(c); }
        private static Material Glossy(Color c) { return MaterialLibrary.GetGlossy(c); }
        private static Material Gold(Color c, float e = 0.25f) { return MaterialLibrary.GetGold(c, e); }
        private static Material Glow(Color c, float e) { return MaterialLibrary.Get(c, e); }
        private static Color Hex(int rgb) { return DesignSystem.Hex(rgb); }
        private static readonly Color Cream = DesignSystem.SoftWhite;

        // ---------- palettes / skins ----------
        private static Palette GetPalette(CharacterId id, int skin)
        {
            if (IsElaphe(id))
            {
                // Logo ELARUSH : hoodie turquoise, bordures/short/sac roses,
                // cordons et accents orange, cheveux bruns, baskets blanches.
                // Skins 1/2 = variantes premium qui gardent la signature
                // (bandeau bleu, queue de cheval, sac étoilé).
                if (skin == 1) return P(0xF04E8C, 0x14B8C4, 0xFFC247, 0x6B3A22, 0x14B8C4, 0xFFF8EC, 0xFFD9B8, 0xD63D7A, 0x5B3418);
                if (skin == 2) return P(0x7C5CD6, 0xF04E8C, 0x43C8FF, 0x5C3220, 0xF04E8C, 0xFFF8EC, 0xFFD9B8, 0x6448B8, 0x5B3418);
                return P(0x12B5C9, 0xF04E8C, 0xF97316, 0x6B3A22, 0xFF5FA2, 0xFFF8EC, 0xFFD9B8, 0x0E9DB0, 0x5B3418); // short rose éclairci (lisait bordeaux en sélection)
            }
            if (IsArsalan(id))
            {
                // Logo ELARUSH : hoodie bleu, capuche/bordures orange,
                // short et sac bleus, baskets bleues/orange, cheveux bruns.
                if (skin == 1) return P(0xF97316, 0x1E9BD7, 0xFFC247, 0x7A4A28, 0x1E6FB8, 0x1D6FB8, 0xFFD2AE, 0xE06410, 0x4E2E16);
                if (skin == 2) return P(0x1456A0, 0xF04E8C, 0x43C8FF, 0x6E4226, 0x123E73, 0x1456A0, 0xFFD2AE, 0x0F4684, 0x4E2E16);
                return P(0x1E9BD7, 0xF97316, 0xF97316, 0x7A4A28, 0x2E7CC4, 0x2B8FD6, 0xFFD2AE, 0x1783BC, 0x4E2E16); // short/baskets bleus éclaircis (lisaient noirs)
            }
            switch (id)
            {
                case CharacterId.Santa:
                    // 0 rouge classique · 1 bordeaux/or · 2 vert sapin
                    if (skin == 1) return P(0x8E1622, 0xFFF3D6, 0xFFC247, 0xFFFFFF, 0x6E0F1B, 0x2A1D16, 0xFFD2AE, 0x8E1622, 0x3B82F6);
                    if (skin == 2) return P(0x14532D, 0xFFF8EC, 0xFFC247, 0xFFFFFF, 0x0F4023, 0x2A1D16, 0xFFD2AE, 0x14532D, 0x3B82F6);
                    return P(0xC81E2B, 0xFFF8EC, 0xFFC247, 0xFFFFFF, 0x8E1622, 0x241A14, 0xFFD2AE, 0xC81E2B, 0x3B82F6);
                case CharacterId.Zia:
                    // 0 violet/cyan/magenta, cheveux lilas · 1 magenta · 2 cyan
                    if (skin == 1) return P(0xD6336C, 0x43C8FF, 0x7C3AED, 0xC4B5FD, 0x1B2340, 0xFFF8EC, 0xCE8F52, 0xE8EAF2, 0x8B5CF6);
                    if (skin == 2) return P(0x0EA5C6, 0xFF4FD8, 0xFFC247, 0xA5B4FC, 0x141B33, 0x1B2340, 0xCE8F52, 0xE8EAF2, 0x8B5CF6);
                    return P(0x7C3AED, 0x43C8FF, 0xFF4FD8, 0xB79CED, 0x232946, 0xFFF8EC, 0xCE8F52, 0xE8EAF2, 0x8B5CF6);
                case CharacterId.Kai:
                    // 0 safari beige/vert/orange · 1 kaki/orange · 2 pétrole/sable
                    if (skin == 1) return P(0x8A8B4A, 0xF97316, 0x8B5E34, 0x3B2A1E, 0xC9B18C, 0x5C3D24, 0xB57A52, 0xEDE0C8, 0x2E9E5B);
                    if (skin == 2) return P(0x0F766E, 0xE7C98A, 0xFFC247, 0x241A12, 0x8B5E34, 0x3B2A1E, 0xB57A52, 0xEDE0C8, 0x2E9E5B);
                    return P(0x1F9D66, 0xF97316, 0x8B5E34, 0x4A3220, 0xB99B6B, 0x5C3D24, 0xB57A52, 0xE8DCC0, 0x2E9E5B);
                case CharacterId.Amira:
                    // 0 orange/turquoise/or, rousse · 1 turquoise/orange · 2 corail/jaune
                    if (skin == 1) return P(0x14B8A6, 0xF97316, 0xFFC247, 0xD95D26, 0x0F766E, 0x4A3220, 0x9C6236, 0xFFF3D6, 0x22A06B);
                    if (skin == 2) return P(0xFF4655, 0xFFD93D, 0x14B8A6, 0xB84A1B, 0xB91C3A, 0x4A3220, 0x9C6236, 0xFFF3D6, 0x22A06B);
                    return P(0xF97316, 0x14B8A6, 0xFFC247, 0xE86A17, 0x0E7C86, 0x4A3220, 0x9C6236, 0xFFF3D6, 0x22A06B);
                default: // Niko : parka turquoise, écharpe rouge signature, bottes rouges
                    if (skin == 1) return P(0x1D5FA8, 0xD62839, 0x43C8FF, 0x4A3220, 0x334155, 0xC81E2B, 0xFFD2AE, 0x12A5B4, 0x6B4423);
                    if (skin == 2) return P(0x1F7A5C, 0xD62839, 0xFFC247, 0x4A3220, 0x3F3A2E, 0x8E1622, 0xFFD2AE, 0x12A5B4, 0x6B4423);
                    return P(0x12A5B4, 0xD62839, 0xF97316, 0x4A3220, 0x475569, 0xC81E2B, 0xFFD2AE, 0x0E8C9B, 0x6B4423);
            }
        }

        private static Palette P(int primary, int secondary, int accent, int hair, int pants,
            int shoes, int skin, int shirt, int iris)
        {
            return new Palette
            {
                Primary = Hex(primary), Secondary = Hex(secondary), Accent = Hex(accent),
                Hair = Hex(hair), Pants = Hex(pants), Shoes = Hex(shoes),
                Skin = Hex(skin), Shirt = Hex(shirt), Iris = Hex(iris)
            };
        }

        // ---------- proportions + visage par personnage ----------
        private static void GetStyle(CharacterId id, Palette pal, out BodySpec body, out FaceSpec face)
        {
            // Base chibi V2.0 : tête généreuse mais harmonieuse (le visage
            // respire : aucun accessoire ne doit empiéter sur les yeux),
            // torse court et rond, membres épais.
            body = new BodySpec
            {
                Torso = pal.Primary, TorsoScaleX = 1.02f, TorsoScaleZ = 0.82f,
                HeadSize = new Vector3(0.68f, 0.63f, 0.59f),
                ShoulderX = 0.36f, ArmThick = 0.24f, LegThick = 0.275f,
                Cuff = pal.Accent, CuffFur = false, Hand = pal.Skin, Mitten = false,
                Legs = LegStyle.Sneaker, Sole = Cream, Sock = Cream
            };
            face = new FaceSpec
            {
                EyeX = 0.121f, EyeW = 0.162f, EyeH = 0.208f,
                Brow = pal.Hair, BrowThick = 0.013f, BrowTilt = 0f, Lashes = false,
                Cheek = Hex(0xFFAB9E), CheekSize = 1.12f,
                NoseSize = new Vector3(0.058f, 0.050f, 0.048f), Nose = pal.Skin,
                Mouth = MouthStyle.OpenSmile, Freckles = false
            };

            if (IsElaphe(id))
            {
                // Fille du logo : silhouette fine et vive, grande tête,
                // très grands yeux bruns à cils, joues roses marquées,
                // sourire ouvert. Hoodie manches courtes + short + baskets.
                body.TorsoScaleX = 0.96f; body.TorsoScaleZ = 0.80f;
                body.HeadSize = new Vector3(0.67f, 0.62f, 0.58f);
                body.ShoulderX = 0.345f; body.ArmThick = 0.215f; body.LegThick = 0.252f;
                body.Cuff = pal.Secondary; body.ShortSleeve = true;
                body.Legs = LegStyle.ShortsSneaker; body.Sole = Hex(0xE8EEF4);
                body.Sock = Hex(0xFFFFFF); // chaussettes blanches (planche)
                body.ShortsHem = Darken(pal.Pants, 0.88f); // ourlet roulé rose
                face.EyeX = 0.123f; face.EyeW = 0.172f; face.EyeH = 0.222f;
                face.BrowThick = 0.0125f; face.BrowTilt = -0.20f; face.Lashes = true;
                face.Cheek = Hex(0xFF9EAE); face.CheekSize = 1.32f;
                face.NoseSize = new Vector3(0.052f, 0.046f, 0.044f);
                face.Mouth = MouthStyle.OpenSmile;
                return;
            }
            if (IsArsalan(id))
            {
                // Garçon du logo : un peu plus carré/athlétique qu'Elaphe,
                // sourcils bruns plus épais, pas de cils, joues rosées,
                // grand sourire ouvert. Même famille hoodie/short/baskets,
                // proportions et coiffure propres.
                body.TorsoScaleX = 1.00f; body.TorsoScaleZ = 0.82f;
                body.HeadSize = new Vector3(0.66f, 0.61f, 0.57f);
                body.ShoulderX = 0.365f; body.ArmThick = 0.232f; body.LegThick = 0.266f;
                body.Cuff = pal.Secondary; body.ShortSleeve = true;
                body.Legs = LegStyle.ShortsSneaker; body.Sole = Hex(0xE8EEF4);
                body.Sock = Hex(0xBFE3F7); // chaussettes bleu clair (planche)
                body.ShortsHem = Darken(pal.Pants, 0.88f); // ourlet roulé bleu
                face.EyeX = 0.121f; face.EyeW = 0.166f; face.EyeH = 0.212f;
                face.BrowThick = 0.0155f; face.BrowTilt = 0.10f; face.Lashes = false;
                face.Cheek = Hex(0xFFAB9E); face.CheekSize = 1.18f;
                face.NoseSize = new Vector3(0.058f, 0.050f, 0.048f);
                face.Mouth = MouthStyle.OpenSmile;
                return;
            }

            switch (id)
            {
                case CharacterId.Santa:
                    // Rond et doux : ventre large, tête un peu plus petite que
                    // le ventre, joues très roses, nez rond, sourcils blancs.
                    body.TorsoScaleX = 1.20f; body.TorsoScaleZ = 0.92f;
                    body.HeadSize = new Vector3(0.64f, 0.60f, 0.56f);
                    body.ShoulderX = 0.40f; body.ArmThick = 0.25f; body.LegThick = 0.29f;
                    body.Cuff = Cream; body.CuffFur = true;
                    body.Hand = Hex(0x14532D); body.Mitten = true; // gants verts
                    body.Legs = LegStyle.BootFur; body.Sole = Hex(0x17100C);
                    face.EyeX = 0.115f; face.EyeW = 0.150f; face.EyeH = 0.188f;
                    face.Brow = Cream; face.BrowThick = 0.022f;
                    face.Cheek = Hex(0xFF9EAE); face.CheekSize = 1.25f;
                    face.NoseSize = new Vector3(0.078f, 0.070f, 0.066f);
                    face.Nose = Hex(0xF5A08E);
                    face.Mouth = MouthStyle.Jolly;
                    break;
                case CharacterId.Zia:
                    body.Torso = pal.Primary; body.TorsoScaleX = 0.98f;
                    body.ArmThick = 0.212f; body.LegThick = 0.248f;
                    body.Cuff = pal.Secondary;
                    body.Legs = LegStyle.Sneaker;
                    face.BrowTilt = 0.35f; face.Lashes = true;
                    face.Cheek = Hex(0xE87A5F); // corail chaud sur peau mate
                    face.CheekSize = 0.8f; face.Mouth = MouthStyle.Smirk;
                    break;
                case CharacterId.Kai:
                    body.Torso = pal.Shirt; // chemise safari beige, gilet par-dessus
                    body.ArmThick = 0.222f; body.LegThick = 0.258f;
                    body.Cuff = pal.Primary;
                    body.Legs = LegStyle.ShortsBoot; body.Sole = Hex(0x2A1D16);
                    face.Cheek = Hex(0xDE7A52); // terracotta doux, pas de rose cendreux
                    face.CheekSize = 0.7f; face.Mouth = MouthStyle.Grin;
                    face.Freckles = true;
                    break;
                case CharacterId.Amira:
                    body.TorsoScaleX = 1.00f;
                    body.ArmThick = 0.228f; body.LegThick = 0.268f;
                    body.Cuff = pal.Accent;
                    body.Legs = LegStyle.LacedBoot; body.Sole = Hex(0x2A1D16);
                    face.BrowTilt = 0.55f; face.Lashes = true;
                    face.Cheek = Hex(0xE86A4A); face.CheekSize = 0.9f;
                    face.Mouth = MouthStyle.Determined;
                    break;
                default: // Niko, enfant : tête la plus grosse, joues pleines.
                    body.HeadSize = new Vector3(0.70f, 0.65f, 0.60f);
                    body.Cuff = Cream; body.CuffFur = true;
                    body.Hand = Hex(0x5C3D24); body.Mitten = true; // moufles marron
                    body.Legs = LegStyle.BootFur; body.Sole = Hex(0x2B2B33);
                    face.EyeX = 0.125f; face.EyeW = 0.170f; face.EyeH = 0.218f;
                    face.BrowThick = 0.014f;
                    face.CheekSize = 1.28f; face.Freckles = true;
                    break;
            }
        }

        // ---------- corps commun chibi ----------
        // Pivots identiques pour les 5 (hanches 0,78, tête +0,56) : un seul
        // HeroAnimator, des démarches différentes via CharacterAnimProfile.
        private static Rig BuildBody(Transform root, CharacterId id, Palette pal, BodySpec body, FaceSpec face)
        {
            Material skin = SkinM(pal.Skin);
            // Fini textile signature : parka matelassée (Niko), veste néon
            // satinée (Zia), combinaison racing (Amira), tissu sinon.
            Material torso = id == CharacterId.Niko ? Quilted(body.Torso)
                : id == CharacterId.Zia || id == CharacterId.Amira || IsElarushHero(id)
                    ? MaterialLibrary.GetSurface(body.Torso, 0.42f)
                    : Fabric(body.Torso);
            Material sleeve = id == CharacterId.Niko ? Quilted(pal.Primary)
                : IsElarushHero(id) ? MaterialLibrary.GetSurface(pal.Primary, 0.42f)
                : Fabric(pal.Primary);
            Material pants = Fabric(pal.Pants);

            Rig rig = new Rig();
            rig.Root = root;
            rig.Hips = PrimitiveBuilder.Group(root, "Hips", new Vector3(0f, 0.78f, 0f));

            // Bassin rond + torse en lathe (ventre bas, épaules resserrées).
            // ELARUSH (captures sélection 4.0.2) : le torse commun descendait
            // à -0,34, jusqu'à l'ourlet du short — hoodie « robe », short et
            // jambes invisibles. Profil raccourci pour Elaphe/Arsalan seuls :
            // ourlet du hoodie à la taille (-0,08), bassin = haut du short
            // visible, épaules/col inchangés (rig et animations intacts).
            bool elarush = IsElarushHero(id);
            PrimitiveBuilder.Blob(rig.Hips, "Pelvis",
                new Vector3(0f, elarush ? -0.10f : -0.06f, 0f),
                new Vector3(0.54f * body.TorsoScaleX, elarush ? 0.34f : 0.40f, 0.44f), pants,
                Vector3.zero, 0.25f, 0.10f);
            // Profil sculpté 3.1 : ventre bas, taille marquée, poitrine
            // bombée, épaules tombantes — fini le « tube » régulier.
            Vector2[] torsoProfile = elarush
                ? new[]
                {
                    new Vector2(0.00f, -0.08f), new Vector2(0.20f, -0.075f),
                    new Vector2(0.305f, -0.03f), new Vector2(0.332f, 0.06f),
                    new Vector2(0.318f, 0.16f), new Vector2(0.338f, 0.26f),
                    new Vector2(0.308f, 0.36f), new Vector2(0.245f, 0.46f),
                    new Vector2(0.165f, 0.54f), new Vector2(0.00f, 0.58f)
                }
                : new[]
                {
                    new Vector2(0.00f, -0.34f), new Vector2(0.19f, -0.33f),
                    new Vector2(0.29f, -0.26f), new Vector2(0.340f, -0.10f),
                    new Vector2(0.322f, 0.04f), new Vector2(0.338f, 0.20f),
                    new Vector2(0.305f, 0.34f), new Vector2(0.245f, 0.46f),
                    new Vector2(0.165f, 0.54f), new Vector2(0.00f, 0.58f)
                };
            PrimitiveBuilder.Lathe(rig.Hips, "Torso", Vector3.zero, torsoProfile, torso,
                Vector3.zero, 32, true, new Vector3(body.TorsoScaleX, 1f, body.TorsoScaleZ));
            // Volume doux poitrine/ventre par-dessus le lathe : la face
            // avant n'est plus un cylindre régulier mais un ventre rond
            // de peluche qui avance, épaules fondues dans le torse.
            PrimitiveBuilder.Blob(rig.Hips, "Belly", new Vector3(0f, 0.10f, 0.055f),
                new Vector3(0.60f * body.TorsoScaleX, 0.66f, 0.47f * body.TorsoScaleZ / 0.80f),
                torso, Vector3.zero, 0.22f, 0.30f);
            PrimitiveBuilder.Blob(rig.Hips, "Chest", new Vector3(0f, 0.38f, 0.03f),
                new Vector3(0.62f * body.TorsoScaleX, 0.34f, 0.46f * body.TorsoScaleZ / 0.80f),
                torso, Vector3.zero, 0.30f, 0.05f);
            // Trapèzes : pente douce cou -> épaules (fini le cou-tube
            // planté sur un cylindre, cause n°1 de l'effet robot).
            PrimitiveBuilder.Blob(rig.Hips, "Trapezius", new Vector3(0f, 0.50f, -0.01f),
                new Vector3(0.52f * body.TorsoScaleX, 0.26f, 0.40f),
                torso, Vector3.zero, 0.45f, 0.0f);
            PrimitiveBuilder.CapsuleBetween(rig.Hips, "Neck",
                new Vector3(0f, 0.46f, 0f), new Vector3(0f, 0.66f, 0f), 0.23f, skin);

            // Tête V2.0 : crâne rond au front doux, joues pleines sans
            // mâchoire saillante, petit menton, oreilles discrètes.
            // Le bas du visage reste libre : écharpes/cols sont abaissés
            // dans les Decorate* pour ne jamais manger le menton.
            rig.Head = PrimitiveBuilder.Group(rig.Hips, "Head", new Vector3(0f, 0.605f, 0f));
            // 5.0.0 : visage sculpté en volumes qui se fondent — crâne
            // resserré en bas (bottomTaper fort = pas de mâchoire
            // carrée), front bombé, deux joues pomme rondes, petit
            // menton en pointe douce. C'est la silhouette des planches
            // Elaphe/Arsalan, pas un parallélépipède à coins ronds.
            PrimitiveBuilder.Blob(rig.Head, "Skull", new Vector3(0f, 0.085f, -0.01f),
                body.HeadSize, skin, Vector3.zero, 0.16f, 0.30f);
            PrimitiveBuilder.Blob(rig.Head, "Forehead", new Vector3(0f, 0.16f, 0.10f),
                new Vector3(body.HeadSize.x * 0.82f, 0.42f, 0.42f), skin,
                Vector3.zero, 0.28f, 0.10f);
            for (int side = -1; side <= 1; side += 2)
                PrimitiveBuilder.Blob(rig.Head, side < 0 ? "CheekL" : "CheekR",
                    new Vector3(side * body.HeadSize.x * 0.255f, -0.095f, 0.105f),
                    new Vector3(0.315f, 0.30f, 0.31f), skin,
                    Vector3.zero, 0.05f, 0.38f);
            PrimitiveBuilder.Blob(rig.Head, "Jaw", new Vector3(0f, -0.165f, 0.085f),
                new Vector3(0.34f, 0.24f, 0.30f), skin,
                Vector3.zero, 0.10f, 0.45f);
            PrimitiveBuilder.Blob(rig.Head, "Chin", new Vector3(0f, -0.235f, 0.115f),
                new Vector3(0.165f, 0.13f, 0.17f), skin,
                Vector3.zero, 0.05f, 0.35f);
            // Oreilles petites et rentrées contre le crâne (avant :
            // disques saillants façon boulons de robot).
            float earX = body.HeadSize.x * 0.465f;
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Blob(rig.Head, side < 0 ? "EarL" : "EarR",
                    new Vector3(side * earX, -0.015f, -0.015f),
                    new Vector3(0.075f, 0.125f, 0.105f), skin,
                    new Vector3(0f, side * -12f, side * 6f), 0.15f, 0.25f);
                PrimitiveBuilder.Blob(rig.Head, "EarInner",
                    new Vector3(side * (earX + 0.026f), -0.015f, 0.0f),
                    new Vector3(0.030f, 0.065f, 0.055f),
                    SkinM(Color.Lerp(pal.Skin, Hex(0xF2A49B), 0.55f)),
                    Vector3.zero, 0f, 0f, false);
            }

            BuildFace(rig.Head, pal, face);

            rig.ArmL = BuildArm(rig.Hips, -1, sleeve, pal, body, out rig.ForearmL);
            rig.ArmR = BuildArm(rig.Hips, 1, sleeve, pal, body, out rig.ForearmR);
            rig.LegL = BuildLeg(rig.Hips, -1, pants, pal, body, out rig.ShinL);
            rig.LegR = BuildLeg(rig.Hips, 1, pants, pal, body, out rig.ShinR);
            return rig;
        }

        /// <summary>
        /// Visage V2.0 refait de zéro (audit Mustapha : plus aucun visage
        /// déformé/inquiétant/artificiel). Principes chibi premium :
        ///  - yeux GRANDS et bas sur le visage, iris dominant (le blanc ne
        ///    fait qu'un liseré), anneau limbique, pupille, double reflet,
        ///    ligne de cils supérieure sombre au lieu d'une paupière peau
        ///    flottante ; chaque œil est un GROUPE pivoté (EyeL/EyeR) pour
        ///    que clignement/expressions écrasent l'œil entier, reflets
        ///    compris, sans déformation ;
        ///  - sourcils épais effilés dans des groupes pivotés au centre du
        ///    sourcil (BrowL/BrowR) : l'animateur les incline sans les
        ///    projeter à travers le visage ;
        ///  - joues = blush en dégradé radial transparent (SoftDisc),
        ///    jamais un disque rose opaque ni une bille de reflet ;
        ///  - nez bouton minuscule, bouche par défaut FERMÉE en arc doux
        ///    (l'ancien grand sourire ouvert dents+langue faisait clown) ;
        ///    l'ouvert n'existe qu'en joie, en taille mesurée ;
        ///  - expressions interchangeables : base (personnalité), MouthFear
        ///    « O », MouthJoy grand rire, MouthHurt grimace ondulée.
        /// Convention : face +Z, coordonnées locales de la tête.
        /// </summary>
        private static void BuildFace(Transform head, Palette pal, FaceSpec face)
        {
            Material white = MaterialLibrary.GetEyeWhite();
            Material iris = MaterialLibrary.GetIris(pal.Iris);
            Material limbal = MaterialLibrary.GetIris(Darken(pal.Iris, 0.38f));
            Material pupil = MaterialLibrary.GetIris(Hex(0x1B1410));
            Material glint = Glow(Color.white, 0.85f);
            Material lashMat = Fabric(Hex(0x33241C));
            Material browMat = face.Brow == Cream ? Fur(face.Brow) : HairM(face.Brow);
            Material skinShadow = SkinM(Darken(pal.Skin, 0.90f));

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * face.EyeX;
                // --- Œil (groupe pivoté, légèrement tourné pour épouser
                // la courbure du crâne : pas d'yeux collés sur un plan).
                Transform eye = PrimitiveBuilder.Group(head, side < 0 ? "EyeL" : "EyeR",
                    new Vector3(x, 0.045f, 0.255f), new Vector3(-4f, side * 16f, side * -4f));
                PrimitiveBuilder.Blob(eye, "EyeWhite", Vector3.zero,
                    new Vector3(face.EyeW, face.EyeH, 0.088f), white,
                    Vector3.zero, 0.04f, 0f, false);
                // Anneau limbique + iris dominant + pupille.
                PrimitiveBuilder.Blob(eye, "Pupil", new Vector3(0f, -0.004f, 0.024f),
                    new Vector3(face.EyeW * 0.86f, face.EyeH * 0.88f, 0.034f),
                    limbal, Vector3.zero, 0f, 0f, false);
                PrimitiveBuilder.Blob(eye, "Pupil", new Vector3(0f, -0.004f, 0.030f),
                    new Vector3(face.EyeW * 0.78f, face.EyeH * 0.81f, 0.034f),
                    iris, Vector3.zero, 0f, 0f, false);
                PrimitiveBuilder.Blob(eye, "Pupil", new Vector3(0f, -0.004f, 0.044f),
                    new Vector3(face.EyeW * 0.40f, face.EyeH * 0.47f, 0.030f),
                    pupil, Vector3.zero, 0f, 0f, false);
                // Reflets : grand en haut, petit en bas (vie, pas de bille).
                // 3.1 : reflet principal agrandi + croissant de lumière
                // bas d'iris (rebond du sol enneigé) — œil « film
                // d'animation » plutôt que bille de verre.
                PrimitiveBuilder.Sphere(eye, "Glint", new Vector3(0.030f, 0.046f, 0.064f),
                    0.038f, glint, Vector3.zero, false);
                PrimitiveBuilder.Sphere(eye, "Glint", new Vector3(-0.022f, -0.034f, 0.054f),
                    0.017f, Glow(Color.white, 0.5f), Vector3.zero, false);
                PrimitiveBuilder.Blob(eye, "IrisGlow",
                    new Vector3(0f, -face.EyeH * 0.30f, 0.052f),
                    new Vector3(face.EyeW * 0.52f, face.EyeH * 0.20f, 0.020f),
                    Glow(Color.Lerp(pal.Iris, Color.white, 0.55f), 0.55f),
                    Vector3.zero, 0f, 0f, false);
                // Ligne de cils supérieure : arc sombre qui coiffe l'œil,
                // pointe relevée au coin externe (aile pour Zia/Amira).
                float wing = face.Lashes ? 0.030f : 0.010f;
                PrimitiveBuilder.TubeFlat(eye, "LashLine",
                    new[]
                    {
                        new Vector3(-side * face.EyeW * 0.50f, face.EyeH * 0.20f, 0.016f),
                        new Vector3(-side * face.EyeW * 0.26f, face.EyeH * 0.42f, 0.026f),
                        new Vector3(0f, face.EyeH * 0.47f, 0.030f),
                        new Vector3(side * face.EyeW * 0.30f, face.EyeH * 0.41f, 0.024f),
                        new Vector3(side * (face.EyeW * 0.54f + wing), face.EyeH * 0.24f + wing * 0.7f, 0.010f)
                    },
                    face.Lashes ? 0.0165f : 0.0135f, 0.009f, 0.55f, lashMat, 8, false);
                if (face.Lashes)
                {
                    // 3 cils au coin externe, courts et relevés.
                    Vector3[] from = new Vector3[3];
                    Vector3[] to = new Vector3[3];
                    for (int i = 0; i < 3; i++)
                    {
                        float f = i / 2f;
                        from[i] = new Vector3(side * face.EyeW * (0.34f + f * 0.20f),
                            face.EyeH * (0.46f - f * 0.14f), 0.022f);
                        to[i] = from[i] + new Vector3(side * 0.030f, 0.028f - f * 0.010f, 0.010f);
                    }
                    PrimitiveBuilder.MergedCapsules(eye, "Lashes", from, to, 0.011f,
                        lashMat, false);
                }
                // Paupière inférieure : fin arc ombre de peau sous l'œil.
                PrimitiveBuilder.TubeFlat(eye, "LowerLid",
                    new[]
                    {
                        new Vector3(-face.EyeW * 0.34f, -face.EyeH * 0.47f, 0.008f),
                        new Vector3(0f, -face.EyeH * 0.54f, 0.014f),
                        new Vector3(face.EyeW * 0.34f, -face.EyeH * 0.47f, 0.008f)
                    },
                    0.006f, 0.006f, 0.6f, skinShadow, 8, false);
                // Pli de paupière : arc ombre douce au-dessus de l'œil,
                // il creuse l'orbite et casse l'œil « autocollant ».
                PrimitiveBuilder.TubeFlat(eye, "LidCrease",
                    new[]
                    {
                        new Vector3(-side * face.EyeW * 0.42f, face.EyeH * 0.52f, 0.004f),
                        new Vector3(0f, face.EyeH * 0.66f, 0.010f),
                        new Vector3(side * face.EyeW * 0.42f, face.EyeH * 0.52f, 0.004f)
                    },
                    0.0075f, 0.0075f, 0.6f, skinShadow, 8, false);

                // --- Sourcil (groupe pivoté au centre du sourcil).
                Transform brow = PrimitiveBuilder.Group(head, side < 0 ? "BrowL" : "BrowR",
                    new Vector3(x, 0.222f, 0.268f), new Vector3(0f, side * 16f, 0f));
                float innerY = -face.BrowTilt * 0.020f;
                float outerY = face.BrowTilt * 0.008f;
                PrimitiveBuilder.TubeFlat(brow, "BrowMesh",
                    new[]
                    {
                        new Vector3(-side * 0.062f, innerY - 0.008f, -0.012f),
                        new Vector3(-side * 0.028f, 0.016f, 0.004f),
                        new Vector3(side * 0.020f, 0.021f, 0.005f),
                        new Vector3(side * 0.066f, outerY - 0.006f, -0.014f)
                    },
                    face.BrowThick * 1.18f, face.BrowThick * 0.52f, 0.62f, browMat, 8, false);

                // --- Joue : blush NATUREL en double dégradé (V3) : un halo
                // large et pâle qui fond dans la peau + un cœur plus chaud
                // décalé vers le nez, comme une vraie rougeur d'effort/de
                // froid. Jamais un disque rose opaque. Les deux couches
                // s'appellent "Cheek" (masquées en portrait alpha, gonflées
                // en joie par HeroAnimator).
                Transform cheekPivot = PrimitiveBuilder.Group(head, "CheekPivot",
                    new Vector3(side * 0.200f, -0.100f, 0.252f),
                    new Vector3(0f, side * 30f, 0f));
                Color halo = face.Cheek;
                halo.a = 0.32f;
                GameObject cheekHalo = PrimitiveBuilder.SoftDisc(cheekPivot, "Cheek",
                    Vector3.zero, 1f, halo);
                cheekHalo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                cheekHalo.transform.localScale = new Vector3(
                    0.125f * face.CheekSize, 1f, 0.088f * face.CheekSize);
                Color core = face.Cheek;
                core.a = 0.50f;
                GameObject cheek = PrimitiveBuilder.SoftDisc(cheekPivot, "Cheek",
                    new Vector3(-side * 0.018f, -0.008f, 0.004f), 1f, core);
                cheek.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                cheek.transform.localScale = new Vector3(
                    0.082f * face.CheekSize, 1f, 0.056f * face.CheekSize);

                if (face.Freckles)
                {
                    // Rousseur discrète, fusionnée, ton peau assombri.
                    Vector3[] spots = new Vector3[5];
                    Vector3[] spotSizes = new Vector3[5];
                    for (int i = 0; i < 5; i++)
                    {
                        spots[i] = new Vector3(
                            side * (0.042f + i * 0.034f),
                            -0.052f - Mathf.Sin(i / 4f * Mathf.PI) * 0.016f,
                            0.248f - i * 0.014f);
                        float d = 0.012f - i * 0.0012f;
                        spotSizes[i] = new Vector3(d, d * 0.8f, d * 0.45f);
                    }
                    PrimitiveBuilder.MergedBlobs(head, "Freckles", spots, spotSizes,
                        SkinM(Color.Lerp(pal.Skin, Hex(0xB8734A), 0.65f)));
                }
            }

            // --- Nez bouton : petit, ton peau rosé, sans reflet bille.
            Material noseMat = SkinM(Color.Lerp(face.Nose, Hex(0xF2A49B), 0.22f));
            PrimitiveBuilder.Blob(head, "Nose", new Vector3(0f, -0.052f, 0.268f),
                face.NoseSize, noseMat, Vector3.zero, 0.08f, 0f, false);

            // --- Bouche (groupe Mouth : l'animateur bascule les variantes).
            Transform mouth = PrimitiveBuilder.Group(head, "Mouth",
                new Vector3(0f, -0.158f, 0.245f));
            Material lip = MaterialLibrary.GetLip(Hex(0xA34A56));
            Material cavity = MaterialLibrary.GetLip(Hex(0x7C2D3E));
            Material tongueMat = SkinM(Hex(0xFF9EAE));
            switch (face.Mouth)
            {
                case MouthStyle.Smirk:
                    // Sourire en coin rebelle, asymétrique mais doux.
                    SmileArc(mouth, lip, 0.066f, 0.028f, 0.011f);
                    break;
                case MouthStyle.Grin:
                    // Grand sourire fermé + fine bande de dents.
                    SmileArc(mouth, lip, 0.072f, 0.030f, 0f);
                    PrimitiveBuilder.RoundedBox(mouth, "Teeth", new Vector3(0f, -0.010f, 0.004f),
                        new Vector3(0.076f, 0.022f, 0.014f), 0.010f,
                        MaterialLibrary.GetEyeWhite(), Vector3.zero, false);
                    break;
                case MouthStyle.Determined:
                    // Sourire court et franc de championne.
                    SmileArc(mouth, lip, 0.064f, 0.026f, 0f);
                    break;
                case MouthStyle.Jolly:
                    // Petit sourire ouvert sous la moustache.
                    OpenMouth(mouth, cavity, tongueMat, 0.096f, 0.064f, false);
                    break;
                default: // OpenSmile (Niko) : sourire d'enfant mesuré.
                    OpenMouth(mouth, cavity, tongueMat, 0.150f, 0.092f, true); // élargie : à 0,116 elle lisait « tétine » sur Elaphe/Arsalan
                    break;
            }

            // Bouche « O » de peur/surprise (masquée par défaut).
            Transform mouthFear = PrimitiveBuilder.Group(mouth, "MouthFear",
                new Vector3(0f, -0.016f, 0.010f));
            PrimitiveBuilder.Blob(mouthFear, "MouthO", Vector3.zero,
                new Vector3(0.056f, 0.074f, 0.034f), cavity,
                Vector3.zero, 0f, 0f, false);
            PrimitiveBuilder.Blob(mouthFear, "Tongue", new Vector3(0f, -0.022f, 0.010f),
                new Vector3(0.036f, 0.026f, 0.022f), tongueMat,
                Vector3.zero, 0f, 0f, false);
            PrimitiveBuilder.Torus(mouthFear, "LipRing", new Vector3(0f, 0f, 0.012f),
                0.031f, 0.011f, lip, Vector3.zero, false);
            mouthFear.gameObject.SetActive(false);

            // Grand rire de joie/victoire (masqué par défaut).
            Transform mouthJoy = PrimitiveBuilder.Group(mouth, "MouthJoy",
                new Vector3(0f, -0.020f, 0.008f));
            OpenMouth(mouthJoy, cavity, tongueMat, 0.142f, 0.106f, true);
            mouthJoy.gameObject.SetActive(false);

            // Grimace hurt : petite ligne ondulée crispée (masquée).
            Transform mouthHurt = PrimitiveBuilder.Group(mouth, "MouthHurt",
                new Vector3(0f, -0.010f, 0.008f));
            PrimitiveBuilder.Tube(mouthHurt, "MouthLine",
                new[]
                {
                    new Vector3(-0.052f, 0.004f, -0.006f),
                    new Vector3(-0.026f, -0.010f, 0.006f),
                    new Vector3(0f, 0.002f, 0.010f),
                    new Vector3(0.026f, -0.010f, 0.006f),
                    new Vector3(0.052f, 0.004f, -0.006f)
                },
                0.012f, 0.012f, lip, 8, false);
            mouthHurt.gameObject.SetActive(false);
        }

        /// <summary>Sourire fermé en arc doux (halfWidth, profondeur, asymétrie).</summary>
        private static void SmileArc(Transform mouth, Material lip,
            float halfWidth, float depth, float asymmetry)
        {
            PrimitiveBuilder.Tube(mouth, "MouthLine",
                new[]
                {
                    new Vector3(-halfWidth, 0.004f - asymmetry, -0.010f),
                    new Vector3(-halfWidth * 0.55f, -depth * 0.82f, 0.006f),
                    new Vector3(0f, -depth, 0.011f),
                    new Vector3(halfWidth * 0.55f, -depth * 0.82f + asymmetry * 0.5f, 0.006f),
                    new Vector3(halfWidth, 0.004f + asymmetry, -0.010f)
                },
                0.0135f, 0.0135f, lip, 8, false);
            // Lèvre inférieure : minuscule reflet rosé sous l'arc.
            PrimitiveBuilder.Blob(mouth, "LowerLip",
                new Vector3(0f, -depth - 0.014f, 0.002f),
                new Vector3(halfWidth * 0.72f, 0.020f, 0.020f),
                MaterialLibrary.GetLip(Hex(0xD98A94)),
                Vector3.zero, 0f, 0f, false);
        }

        /// <summary>Bouche ouverte mesurée : cavité, langue, dents fines.</summary>
        private static void OpenMouth(Transform mouth, Material cavity,
            Material tongueMat, float width, float height, bool teeth)
        {
            PrimitiveBuilder.Blob(mouth, "MouthOpen", new Vector3(0f, -height * 0.28f, 0f),
                new Vector3(width, height, 0.038f), cavity,
                Vector3.zero, 0f, 0.18f, false);
            if (teeth)
                PrimitiveBuilder.RoundedBox(mouth, "Teeth",
                    new Vector3(0f, -height * 0.04f, 0.012f),
                    new Vector3(width * 0.68f, height * 0.26f, 0.016f), 0.010f,
                    MaterialLibrary.GetEyeWhite(), Vector3.zero, false);
            PrimitiveBuilder.Blob(mouth, "Tongue",
                new Vector3(0f, -height * 0.58f, 0.010f),
                new Vector3(width * 0.46f, height * 0.28f, 0.024f), tongueMat,
                Vector3.zero, 0f, 0f, false);
        }
        /// <summary>Assombrit une couleur (anneau limbique, ombres de mèches).</summary>
        private static Color Darken(Color c, float factor)
        {
            return new Color(c.r * factor, c.g * factor, c.b * factor, c.a);
        }

        /// <summary>Éclaircit une couleur vers le blanc (reflets de cheveux).</summary>
        private static Color Lighten(Color c, float amount)
        {
            return Color.Lerp(c, Color.white, Mathf.Clamp01(amount));
        }

        private static Transform BuildArm(Transform hips, int side, Material sleeve,
            Palette pal, BodySpec body, out Transform forearm)
        {
            string suffix = side < 0 ? "L" : "R";
            Transform arm = PrimitiveBuilder.Group(hips, "Arm" + suffix,
                new Vector3(side * body.ShoulderX, 0.42f, 0f));
            // Épaule en grosse boule douce fondue dans le torse, bras
            // effilé en tube (gros en haut, fin au coude) : fini les
            // cylindres de robot à diamètre constant.
            PrimitiveBuilder.Blob(arm, "Shoulder", new Vector3(side * 0.015f, 0.02f, 0f),
                new Vector3(0.325f, 0.315f, 0.31f), sleeve, Vector3.zero, 0.18f, 0.10f);
            PrimitiveBuilder.Tube(arm, "UpperArm",
                new[]
                {
                    new Vector3(0f, 0.03f, 0f), new Vector3(side * 0.012f, -0.14f, 0f),
                    new Vector3(0f, -0.30f, 0f)
                },
                body.ArmThick * 0.56f, body.ArmThick * 0.44f, sleeve, 12);
            forearm = PrimitiveBuilder.Group(arm, "Forearm" + suffix, new Vector3(0f, -0.32f, 0f));
            if (body.ShortSleeve)
            {
                // Hoodie manches courtes (logo ELARUSH) : ourlet coloré au
                // coude, avant-bras peau plus fin, bracelet ajouté en déco.
                // Ourlet de manche évasé en lathe (bord roulé des
                // planches), pas un anneau fin.
                Vector2[] hemProfile =
                {
                    new Vector2(body.ArmThick * 0.44f, -0.205f),
                    new Vector2(body.ArmThick * 0.55f, -0.255f),
                    new Vector2(body.ArmThick * 0.56f, -0.300f),
                    new Vector2(body.ArmThick * 0.47f, -0.325f)
                };
                PrimitiveBuilder.Lathe(arm, "SleeveHem", Vector3.zero, hemProfile,
                    Fabric(body.Cuff), Vector3.zero, 20);
                PrimitiveBuilder.Tube(forearm, "ForearmMesh",
                    new[]
                    {
                        new Vector3(0f, 0.03f, 0f), new Vector3(0f, -0.12f, 0.008f),
                        new Vector3(0f, -0.27f, 0.01f)
                    },
                    body.ArmThick * 0.42f, body.ArmThick * 0.33f, SkinM(pal.Skin), 12);
            }
            else
            {
                PrimitiveBuilder.Tube(forearm, "ForearmMesh",
                    new[]
                    {
                        new Vector3(0f, 0.03f, 0f), new Vector3(0f, -0.11f, 0.006f),
                        new Vector3(0f, -0.24f, 0.01f)
                    },
                    body.ArmThick * 0.46f, body.ArmThick * 0.40f, sleeve, 12);
                // Manchette évasée en lathe (fourrure Niko/Santa, accent sinon).
                Vector2[] cuffProfile =
                {
                    new Vector2(0.088f, -0.19f), new Vector2(0.116f, -0.25f),
                    new Vector2(0.140f, -0.315f), new Vector2(0.126f, -0.355f)
                };
                PrimitiveBuilder.Lathe(forearm, "Cuff", Vector3.zero, cuffProfile,
                    body.CuffFur ? Fur(body.Cuff) : Fabric(body.Cuff),
                    Vector3.zero, 20);
            }
            if (body.Mitten)
            {
                BuildMitten(forearm, side, Leather(body.Hand),
                    body.CuffFur ? Fur(Cream) : Fabric(body.Cuff));
            }
            else
            {
                // Main potelée d'enfant (planches) : paume bombée,
                // doigts COURTS et épais légèrement recourbés vers
                // l'avant, pouce rond. Avant : pics fins de robot.
                PrimitiveBuilder.Blob(forearm, "Hand", new Vector3(0f, -0.375f, 0.015f),
                    new Vector3(0.180f, 0.195f, 0.170f), SkinM(body.Hand),
                    Vector3.zero, 0.08f, 0.20f);
                PrimitiveBuilder.CapsuleBetween(forearm, "Thumb",
                    new Vector3(-side * 0.060f, -0.350f, 0.055f),
                    new Vector3(-side * 0.118f, -0.420f, 0.090f), 0.082f, SkinM(body.Hand));
                Vector3[] fingerFrom = new Vector3[4];
                Vector3[] fingerTo = new Vector3[4];
                float[] fingerLen = { 0.052f, 0.066f, 0.062f, 0.048f };
                for (int i = 0; i < 4; i++)
                {
                    float gx = (i - 1.5f) * 0.044f;
                    fingerFrom[i] = new Vector3(gx, -0.430f, 0.035f);
                    fingerTo[i] = new Vector3(gx * 1.10f,
                        -0.430f - fingerLen[i], 0.075f);
                }
                PrimitiveBuilder.MergedCapsules(forearm, "Fingers",
                    fingerFrom, fingerTo, 0.058f, SkinM(body.Hand), false);
            }
            return arm;
        }

        private static Transform BuildLeg(Transform hips, int side, Material pants,
            Palette pal, BodySpec body, out Transform shin)
        {
            string suffix = side < 0 ? "L" : "R";
            Material shoes = Leather(pal.Shoes);
            Transform leg = PrimitiveBuilder.Group(hips, "Leg" + suffix,
                new Vector3(side * 0.16f, -0.04f, 0f));
            if (body.Legs == LegStyle.ShortsSneaker)
            {
                // Short ELARUSH : la capsule tissu s'arrête mi-cuisse
                // (bouts ronds compris, bas vers -0,22 local) et le bas de
                // cuisse est peau — avant, le tissu couvrait jusqu'au genou
                // et les jambes lisaient quasi invisibles sous le hoodie.
                PrimitiveBuilder.Tube(leg, "Thigh",
                    new[]
                    {
                        new Vector3(0f, 0.05f, 0f), new Vector3(0f, -0.06f, 0.005f),
                        new Vector3(0f, -0.15f, 0.005f)
                    },
                    body.LegThick * 0.58f, body.LegThick * 0.50f, pants, 12);
                PrimitiveBuilder.Tube(leg, "ThighSkin",
                    new[]
                    {
                        new Vector3(0f, -0.12f, 0.005f), new Vector3(0f, -0.22f, 0.01f),
                        new Vector3(0f, -0.315f, 0.01f)
                    },
                    body.LegThick * 0.46f, body.LegThick * 0.38f, SkinM(pal.Skin), 12);
            }
            else
                PrimitiveBuilder.Tube(leg, "Thigh",
                    new[]
                    {
                        new Vector3(0f, 0.05f, 0f), new Vector3(0f, -0.13f, 0.008f),
                        new Vector3(0f, -0.31f, 0.01f)
                    },
                    body.LegThick * 0.58f, body.LegThick * 0.44f, pants, 12);
            // Genou rond (peau si short, tissu sinon).
            PrimitiveBuilder.Blob(leg, "Knee", new Vector3(0f, -0.335f, 0.035f),
                new Vector3(body.LegThick * 0.72f, body.LegThick * 0.66f, body.LegThick * 0.62f),
                body.Legs == LegStyle.ShortsSneaker || body.Legs == LegStyle.ShortsBoot
                    ? SkinM(pal.Skin) : pants,
                Vector3.zero, 0.1f, 0.2f, false);
            shin = PrimitiveBuilder.Group(leg, "Shin" + suffix, new Vector3(0f, -0.34f, 0f));

            switch (body.Legs)
            {
                case LegStyle.BootFur:
                {
                    // Tige de botte en lathe + revers fourrure festonné.
                    Vector2[] bootProfile =
                    {
                        new Vector2(0.00f, -0.34f), new Vector2(0.10f, -0.33f),
                        new Vector2(0.108f, -0.22f), new Vector2(0.118f, -0.10f),
                        new Vector2(0.142f, -0.02f), new Vector2(0.140f, 0.035f)
                    };
                    PrimitiveBuilder.Lathe(shin, "BootShaft", Vector3.zero, bootProfile, shoes,
                        Vector3.zero, 20, true, new Vector3(1f, 1f, 1.08f));
                    PrimitiveBuilder.ScallopRing(shin, "BootFur", new Vector3(0f, 0.015f, 0f),
                        0.125f, 0.10f, 10, Fur(Cream), 1.08f);
                    // Boucle dorée latérale.
                    PrimitiveBuilder.Torus(shin, "BootBuckle",
                        new Vector3(side * 0.118f, -0.16f, 0.02f), 0.042f, 0.013f,
                        Gold(pal.Accent, 0.4f), new Vector3(0f, 90f, 0f), false);
                    break;
                }
                case LegStyle.LacedBoot:
                {
                    Vector2[] bootProfile =
                    {
                        new Vector2(0.00f, -0.34f), new Vector2(0.092f, -0.33f),
                        new Vector2(0.102f, -0.18f), new Vector2(0.112f, -0.04f),
                        new Vector2(0.118f, 0.02f)
                    };
                    PrimitiveBuilder.Lathe(shin, "BootShaft", Vector3.zero, bootProfile, shoes,
                        Vector3.zero, 20, true, new Vector3(1f, 1f, 1.08f));
                    AddLaces(shin, Fabric(pal.Accent), -0.04f, -0.26f, 0.115f);
                    PrimitiveBuilder.Torus(shin, "BootTopBand", new Vector3(0f, 0.005f, 0f),
                        0.112f, 0.024f, Fabric(pal.Secondary), new Vector3(90f, 0f, 0f), false);
                    break;
                }
                case LegStyle.ShortsBoot:
                {
                    // Short : cuisse pantalon, tibia peau, botte safari lacée.
                    AddCalf(shin, body, SkinM(pal.Skin));
                    Vector2[] bootProfile =
                    {
                        new Vector2(0.00f, -0.34f), new Vector2(0.095f, -0.33f),
                        new Vector2(0.105f, -0.22f), new Vector2(0.115f, -0.13f),
                        new Vector2(0.118f, -0.09f)
                    };
                    PrimitiveBuilder.Lathe(shin, "BootShaft", Vector3.zero, bootProfile, shoes,
                        Vector3.zero, 20, true, new Vector3(1f, 1f, 1.08f));
                    AddLaces(shin, Fabric(Hex(0xD9B36A)), -0.12f, -0.27f, 0.112f);
                    break;
                }
                case LegStyle.ShortsSneaker:
                {
                    // Short (cuisse = tissu du short) + ourlet coloré, tibia
                    // peau, chaussette blanche, basket basse (logo ELARUSH).
                    PrimitiveBuilder.Torus(leg, "ShortsHem", new Vector3(0f, -0.195f, 0f),
                        body.LegThick * 0.50f, 0.046f, Fabric(body.ShortsHem),
                        new Vector3(90f, 0f, 0f), false);
                    AddCalf(shin, body, SkinM(pal.Skin));
                    PrimitiveBuilder.Torus(shin, "Sock", new Vector3(0f, -0.215f, 0f),
                        body.LegThick * 0.36f, 0.048f, Fabric(body.Sock),
                        new Vector3(90f, 0f, 0f), false);
                    break;
                }
                default: // Sneaker
                    AddCalf(shin, body, pants);
                    break;
            }

            // Chaussure/botte commune 5.0.0 : tout en blobs coussinés
            // (semelle épaisse bombée, tige gonflée, bout rond relevé,
            // contrefort talon) — fini les dalles RoundedBox qui
            // lisaient « pieds de robot » sur les captures 4.1.0.
            bool boot = body.Legs != LegStyle.Sneaker
                && body.Legs != LegStyle.ShortsSneaker;
            PrimitiveBuilder.Blob(shin, "Sole", new Vector3(0f, -0.372f, 0.055f),
                new Vector3(0.245f, 0.085f, 0.425f), Leather(body.Sole),
                Vector3.zero, 0.35f, 0.10f);
            // Liseré de semelle intermédiaire (accent), visible de profil.
            PrimitiveBuilder.Blob(shin, "Midsole", new Vector3(0f, -0.345f, 0.055f),
                new Vector3(0.240f, 0.045f, 0.415f), Fabric(pal.Accent),
                Vector3.zero, 0.4f, 0.2f, false);
            if (boot)
                PrimitiveBuilder.Blob(shin, "Heel", new Vector3(0f, -0.375f, -0.095f),
                    new Vector3(0.205f, 0.085f, 0.13f), shoes,
                    Vector3.zero, 0.2f, 0.15f);
            PrimitiveBuilder.Blob(shin, "Shoe", new Vector3(0f, -0.300f, 0.035f),
                new Vector3(0.230f, 0.175f, 0.375f), shoes,
                new Vector3(-6f, 0f, 0f), 0.38f, 0.05f);
            PrimitiveBuilder.Blob(shin, "Toe", new Vector3(0f, -0.315f, 0.205f),
                new Vector3(0.225f, 0.155f, 0.185f), shoes,
                Vector3.zero, 0.30f, 0.10f);
            // Contrefort talon bombé + col rembourré autour de la cheville.
            PrimitiveBuilder.Blob(shin, "HeelCounter", new Vector3(0f, -0.285f, -0.115f),
                new Vector3(0.215f, 0.185f, 0.14f), shoes,
                Vector3.zero, 0.25f, 0.10f, false);
            if (!boot)
            {
                PrimitiveBuilder.Torus(shin, "ShoeCollar", new Vector3(0f, -0.235f, -0.015f),
                    0.092f, 0.038f, shoes, new Vector3(90f, 0f, 0f), false);
                // Languette gonflée sous les lacets.
                PrimitiveBuilder.Blob(shin, "ShoeTongue", new Vector3(0f, -0.245f, 0.075f),
                    new Vector3(0.125f, 0.10f, 0.17f), shoes,
                    new Vector3(-24f, 0f, 0f), 0.3f, 0.1f, false);
            }
            // Crampons de semelle fusionnés (visibles en glissade/saut,
            // signature « chaussure de jeu commercial » de dos).
            Vector3[] treadCenters = new Vector3[5];
            Vector3[] treadSizes = new Vector3[5];
            for (int i = 0; i < 5; i++)
            {
                treadCenters[i] = new Vector3(0f, -0.398f, -0.085f + i * 0.072f);
                treadSizes[i] = new Vector3(0.205f, 0.034f, 0.052f);
            }
            PrimitiveBuilder.MergedBlobs(shin, "SoleTread", treadCenters, treadSizes,
                Leather(Darken(body.Sole, 0.72f)));
            // Couture du bout de chaussure.
            PrimitiveBuilder.StitchLine(shin, "ToeStitch",
                new Vector3(-0.085f, -0.262f, 0.185f), new Vector3(0.085f, -0.262f, 0.185f),
                Fabric(Cream), 5, 0.014f);
            // Réflecteur de talon (V3 dos) : pastille claire au dos de la
            // chaussure, elle clignote au rythme de la foulée vue caméra.
            PrimitiveBuilder.Blob(shin, "HeelReflector",
                new Vector3(0f, -0.305f, -0.168f),
                new Vector3(0.12f, 0.065f, 0.045f),
                Glow(Hex(0xFFE9B8), 0.65f), Vector3.zero, 0f, 0f, false);
            if (!boot)
            {
                AddLaces(shin, Fabric(Cream), -0.215f, -0.305f, 0.155f);
            }
            return leg;
        }

        /// <summary>Tibia effilé + mollet bombé à l'arrière : la jambe
        /// n'est plus un tube droit, elle a un muscle (planches).</summary>
        private static void AddCalf(Transform shin, BodySpec body, Material mat)
        {
            PrimitiveBuilder.Tube(shin, "ShinMesh",
                new[]
                {
                    new Vector3(0f, 0.03f, 0f), new Vector3(0f, -0.12f, -0.005f),
                    new Vector3(0f, -0.27f, 0f)
                },
                body.LegThick * 0.40f, body.LegThick * 0.31f, mat, 12);
            PrimitiveBuilder.Blob(shin, "Calf", new Vector3(0f, -0.10f, -0.045f),
                new Vector3(body.LegThick * 0.74f, 0.24f, body.LegThick * 0.70f), mat,
                Vector3.zero, 0.25f, 0.35f, false);
        }

        /// <summary>Lacets croisés fusionnés (1 renderer) sur le devant d'une botte.</summary>
        private static void AddLaces(Transform shin, Material mat, float topY, float bottomY, float z)
        {
            const int rows = 4;
            Vector3[] from = new Vector3[rows * 2];
            Vector3[] to = new Vector3[rows * 2];
            for (int i = 0; i < rows; i++)
            {
                float y0 = Mathf.Lerp(topY, bottomY, i / (float)rows);
                float y1 = Mathf.Lerp(topY, bottomY, (i + 1) / (float)rows);
                from[i * 2] = new Vector3(-0.055f, y0, z);
                to[i * 2] = new Vector3(0.055f, y1, z + 0.012f);
                from[i * 2 + 1] = new Vector3(0.055f, y0, z);
                to[i * 2 + 1] = new Vector3(-0.055f, y1, z + 0.012f);
            }
            PrimitiveBuilder.MergedCapsules(shin, "Laces", from, to, 0.026f, mat, false);
            // Œillets dorés fusionnés de chaque côté des lacets.
            Vector3[] eyelets = new Vector3[rows * 2];
            Vector3[] eyeletSizes = new Vector3[rows * 2];
            for (int i = 0; i < rows; i++)
            {
                float y = Mathf.Lerp(topY, bottomY, (i + 0.5f) / rows);
                eyelets[i * 2] = new Vector3(-0.068f, y, z - 0.008f);
                eyelets[i * 2 + 1] = new Vector3(0.068f, y, z - 0.008f);
                eyeletSizes[i * 2] = eyeletSizes[i * 2 + 1] =
                    new Vector3(0.026f, 0.026f, 0.020f);
            }
            PrimitiveBuilder.MergedBlobs(shin, "LaceEyelets", eyelets, eyeletSizes,
                Gold(Hex(0xFFC247), 0.35f));
        }

        private static void BuildMitten(Transform forearm, int side, Material main, Material cuff)
        {
            PrimitiveBuilder.Blob(forearm, side < 0 ? "MittenL" : "MittenR",
                new Vector3(0f, -0.395f, 0.015f),
                new Vector3(0.225f, 0.255f, 0.215f), main, Vector3.zero, 0.14f, 0.28f);
            PrimitiveBuilder.CapsuleBetween(forearm, "MittenThumb",
                new Vector3(-side * 0.065f, -0.36f, 0.055f),
                new Vector3(-side * 0.140f, -0.435f, 0.090f), 0.095f, main);
            PrimitiveBuilder.ScallopRing(forearm, "MittenFur", new Vector3(0f, -0.315f, 0.005f),
                0.105f, 0.08f, 9, cuff, 1f, false);
        }

        /// <summary>Ceinture lathe + boucle dorée arrondie.</summary>
        private static void AddBelt(Transform hips, Color beltColor, Color buckleColor, float scaleX)
        {
            Vector2[] beltProfile =
            {
                new Vector2(0.335f, -0.045f), new Vector2(0.360f, 0.0f),
                new Vector2(0.362f, 0.07f), new Vector2(0.340f, 0.115f)
            };
            PrimitiveBuilder.Lathe(hips, "Belt", Vector3.zero, beltProfile, Leather(beltColor),
                Vector3.zero, 28, true, new Vector3(scaleX, 1f, 0.79f));
            float z = 0.282f * (0.79f / 0.80f);
            PrimitiveBuilder.RoundedBox(hips, "Buckle", new Vector3(0f, 0.035f, z),
                new Vector3(0.20f, 0.145f, 0.05f), 0.022f, Gold(buckleColor), Vector3.zero, false);
            PrimitiveBuilder.RoundedBox(hips, "BuckleInner", new Vector3(0f, 0.035f, z + 0.02f),
                new Vector3(0.118f, 0.078f, 0.025f), 0.012f, Leather(beltColor),
                Vector3.zero, false);
            // Clous dorés fusionnés tout autour (lisibles de dos, caméra),
            // en évitant la boucle devant.
            Vector3[] studCenters = new Vector3[9];
            Vector3[] studSizes = new Vector3[9];
            int studIndex = 0;
            for (int i = 0; i < 10 && studIndex < 9; i++)
            {
                float angle = i / 10f * Mathf.PI * 2f;
                float sx = Mathf.Sin(angle) * 0.362f * scaleX;
                float sz = Mathf.Cos(angle) * 0.362f * 0.79f;
                if (sz > 0.20f && Mathf.Abs(sx) < 0.14f) continue; // boucle
                studCenters[studIndex] = new Vector3(sx, 0.035f, sz);
                studSizes[studIndex] = new Vector3(0.038f, 0.038f, 0.038f);
                studIndex++;
            }
            for (int i = studIndex; i < studCenters.Length; i++)
            {
                studCenters[i] = new Vector3(0f, 0.035f, -0.286f);
                studSizes[i] = new Vector3(0.038f, 0.038f, 0.038f);
            }
            PrimitiveBuilder.MergedBlobs(hips, "BeltStuds", studCenters, studSizes,
                Gold(buckleColor, 0.45f));
        }

        /// <summary>Jupe de manteau évasée + ourlet fourrure festonné.</summary>
        private static void AddCoatSkirt(Transform hips, Material coat, float scaleX)
        {
            Vector2[] skirtProfile =
            {
                new Vector2(0.30f, 0.06f), new Vector2(0.345f, -0.08f),
                new Vector2(0.415f, -0.22f), new Vector2(0.45f, -0.32f),
                new Vector2(0.435f, -0.36f)
            };
            PrimitiveBuilder.Lathe(hips, "CoatSkirt", Vector3.zero, skirtProfile, coat,
                Vector3.zero, 28, true, new Vector3(scaleX, 1f, 0.80f));
            PrimitiveBuilder.ScallopRing(hips, "CoatHem", new Vector3(0f, -0.345f, 0f),
                0.435f * scaleX, 0.108f, 18, Fur(Cream), 0.80f / scaleX);
        }

        /// <summary>Patte fourrure devant, suivant le ventre.</summary>
        private static void AddFurFrontTrim(Transform hips, float zScale)
        {
            PrimitiveBuilder.Tube(hips, "FurTrimFront",
                new[]
                {
                    new Vector3(0f, 0.35f, 0.215f * zScale), new Vector3(0f, 0.22f, 0.255f * zScale),
                    new Vector3(0f, 0.06f, 0.27f * zScale), new Vector3(0f, -0.12f, 0.265f * zScale),
                    new Vector3(0f, -0.30f, 0.235f * zScale)
                },
                0.052f, 0.058f, Fur(Cream), 10, false);
        }

        /// <summary>Mini cadeau avec rubans et nœud papillon.</summary>
        private static void GiftMini(Transform parent, Vector3 pos, int boxHex, int ribbonHex,
            float size, float tilt)
        {
            Transform gift = PrimitiveBuilder.Group(parent, "GiftMini", pos,
                new Vector3(0f, tilt * 0.6f, tilt));
            PrimitiveBuilder.RoundedBox(gift, "Box", Vector3.zero,
                new Vector3(size, size, size), size * 0.14f, Glossy(Hex(boxHex)));
            PrimitiveBuilder.RoundedBox(gift, "RibbonA", Vector3.zero,
                new Vector3(size + 0.016f, size + 0.016f, size * 0.34f), size * 0.08f,
                Glossy(Hex(ribbonHex)), Vector3.zero, false);
            PrimitiveBuilder.RoundedBox(gift, "RibbonB", Vector3.zero,
                new Vector3(size * 0.34f, size + 0.016f, size + 0.016f), size * 0.08f,
                Glossy(Hex(ribbonHex)), Vector3.zero, false);
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject loop = PrimitiveBuilder.Torus(gift, "BowLoop",
                    new Vector3(side * size * 0.20f, size * 0.56f, 0f),
                    size * 0.16f, size * 0.055f, Glossy(Hex(ribbonHex)),
                    new Vector3(20f, side * 35f, side * 30f), false);
                loop.transform.localScale = new Vector3(1f, 0.65f, 1f);
            }
        }

        /// <summary>Franges d'écharpe fusionnées en éventail.</summary>
        private static void AddFringe(Transform parent, Vector3 end, float width, Material mat)
        {
            const int strands = 6;
            Vector3[] from = new Vector3[strands];
            Vector3[] to = new Vector3[strands];
            for (int i = 0; i < strands; i++)
            {
                float f = i / (float)(strands - 1) - 0.5f;
                from[i] = end + new Vector3(f * width * 0.85f, 0f, 0f);
                to[i] = from[i] + new Vector3(f * 0.05f, -0.09f, -0.038f);
            }
            PrimitiveBuilder.MergedCapsules(parent, "ScarfFringe", from, to, 0.020f, mat, false);
        }

        /// <summary>Lunettes rondes sur le front (Niko orange, Zia cyan, Amira vertes).</summary>
        private static void AddForeheadGoggles(Transform head, Color frame, Color lens,
            float y, float z, float tiltX)
        {
            Transform goggles = PrimitiveBuilder.Group(head, "Goggles",
                new Vector3(0f, y, z), new Vector3(tiltX, 0f, 0f));
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Torus(goggles, "GoggleFrame",
                    new Vector3(side * 0.115f, 0f, 0f), 0.086f, 0.027f,
                    Glossy(frame), Vector3.zero, false);
                PrimitiveBuilder.Disc(goggles, "GoggleLens",
                    new Vector3(side * 0.115f, 0f, 0.012f), 0.072f, 0.016f,
                    MaterialLibrary.GetIceTransparent(new Color(lens.r, lens.g, lens.b, 0.55f), 0.35f),
                    new Vector3(90f, 0f, 0f));
                PrimitiveBuilder.Sphere(goggles, "GoggleGlint",
                    new Vector3(side * 0.115f + 0.03f, 0.032f, 0.03f), 0.021f,
                    Glow(Color.white, 0.7f), Vector3.zero, false);
            }
            PrimitiveBuilder.CapsuleBetween(goggles, "GoggleBridge",
                new Vector3(-0.035f, 0.01f, 0f), new Vector3(0.035f, 0.01f, 0f),
                0.032f, Glossy(frame), false);
            // Sangle qui passe derrière la tête.
            PrimitiveBuilder.Tube(head, "GoggleStrap",
                new[]
                {
                    new Vector3(-0.225f, y + 0.01f, z - 0.03f),
                    new Vector3(-0.32f, y + 0.03f, -0.05f),
                    new Vector3(0f, y + 0.05f, -0.30f),
                    new Vector3(0.32f, y + 0.03f, -0.05f),
                    new Vector3(0.225f, y + 0.01f, z - 0.03f)
                },
                0.030f, 0.030f, Fabric(Hex(0x2B2118)), 8, false);
        }

        // ---------- NIKO : enfant téméraire, parka turquoise ----------
        // Silhouette de dos : capuche turquoise à bord fourrure, écharpe
        // rouge à flocon qui flotte, jupe de parka festonnée, bottes rouges.
        private static void DecorateNiko(Rig rig, Palette pal)
        {
            Material parka = Quilted(pal.Primary);
            Material scarfMat = Knit(pal.Secondary);
            Material fur = Fur(Cream);
            Material brown = Leather(Hex(0x7C4A2D));

            // --- Parka : jupe, patte fourrure, fermetures orange, poches ---
            AddCoatSkirt(rig.Hips, parka, 1.04f);
            AddFurFrontTrim(rig.Hips, 1f);
            for (int i = 0; i < 3; i++)
            {
                // Brandebourgs orange (fiche veste orange) sur la patte.
                PrimitiveBuilder.CapsuleBetween(rig.Hips, "Toggle",
                    new Vector3(-0.085f, 0.26f - i * 0.19f, 0.268f - i * 0.006f),
                    new Vector3(0.085f, 0.26f - i * 0.19f, 0.268f - i * 0.006f),
                    0.034f, Fabric(pal.Accent), false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Blob(rig.Hips, "ParkaPocket",
                    new Vector3(side * 0.24f, -0.16f, 0.255f),
                    new Vector3(0.205f, 0.185f, 0.11f),
                    Fabric(pal.Accent), new Vector3(-8f, side * -20f, 0f), 0.25f, 0.25f, false);
                PrimitiveBuilder.CapsuleBetween(rig.Hips, "ParkaPocketTrim",
                    new Vector3(side * 0.16f, -0.082f, 0.29f),
                    new Vector3(side * 0.32f, -0.082f, 0.24f), 0.045f, fur, false);
            }
            AddBelt(rig.Hips, Hex(0x5C3D24), pal.Accent, 1.04f);

            // Bandoulière + sacoche marron (référence image), lisible de dos.
            PrimitiveBuilder.Ribbon(rig.Hips, "SatchelStrap",
                new[]
                {
                    new Vector3(-0.20f, 0.52f, -0.24f), new Vector3(-0.26f, 0.40f, 0.05f),
                    new Vector3(-0.05f, 0.22f, 0.28f), new Vector3(0.22f, 0.02f, 0.24f)
                },
                0.075f, 0.028f, brown, Vector3.right, false);
            PrimitiveBuilder.Ribbon(rig.Hips, "SatchelStrapBack",
                new[]
                {
                    new Vector3(0.24f, -0.02f, -0.20f), new Vector3(0.02f, 0.22f, -0.30f),
                    new Vector3(-0.20f, 0.52f, -0.24f)
                },
                0.075f, 0.028f, brown, Vector3.right, false);
            Transform satchel = PrimitiveBuilder.Group(rig.Hips, "Accessory",
                new Vector3(0.36f, -0.10f, -0.10f), new Vector3(0f, -18f, 6f));
            PrimitiveBuilder.Blob(satchel, "Satchel", Vector3.zero,
                new Vector3(0.28f, 0.32f, 0.17f), brown, Vector3.zero, 0.22f, 0.18f);
            PrimitiveBuilder.RoundedBox(satchel, "SatchelFlap", new Vector3(0f, 0.09f, -0.055f),
                new Vector3(0.27f, 0.15f, 0.04f), 0.03f, Leather(Hex(0x5C3D24)),
                Vector3.zero, false);
            PrimitiveBuilder.Sphere(satchel, "SatchelClasp", new Vector3(0f, 0.02f, -0.085f),
                0.055f, Gold(pal.Accent, 0.5f), Vector3.zero, false);

            // --- Capuche (nœud Hat : rebondit) + bord fourrure festonné ---
            Transform hood = PrimitiveBuilder.Group(rig.Head, "Hat", new Vector3(0f, 0.04f, -0.05f));
            PrimitiveBuilder.Blob(hood, "HoodShell", new Vector3(0f, 0.07f, -0.11f),
                new Vector3(0.84f, 0.86f, 0.78f), parka, Vector3.zero, 0.14f, 0.10f);
            // Anneau fourrure autour du visage : tore + festons fusionnés.
            GameObject hoodTrim = PrimitiveBuilder.Torus(hood, "HoodTrim",
                new Vector3(0f, 0.05f, 0.13f), 0.355f, 0.070f, fur);
            hoodTrim.transform.localScale = new Vector3(1f, 1.10f, 1f);
            Transform trimBeads = PrimitiveBuilder.Group(hood, "HoodTrimBeads",
                new Vector3(0f, 0.05f, 0.16f), new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.ScallopRing(trimBeads, "HoodBeads", Vector3.zero,
                0.360f, 0.110f, 16, fur, 1.10f);
            // Petit flocon brodé au dos de la capuche (signature caméra).
            PrimitiveBuilder.Snowflake(hood, "HoodFlake", new Vector3(0f, 0.16f, -0.46f),
                0.24f, Glow(Cream, 0.25f), new Vector3(0f, 180f, 0f));

            // Cheveux bruns : frange en mèches sous la capuche + côtés.
            Material hair = HairM(pal.Hair);
            float[] tuftX = { -0.17f, -0.06f, 0.06f, 0.17f };
            for (int i = 0; i < tuftX.Length; i++)
            {
                PrimitiveBuilder.Teardrop(rig.Head, "HairTuft",
                    new Vector3(tuftX[i], 0.34f, 0.18f - Mathf.Abs(tuftX[i]) * 0.25f),
                    new Vector3(0.165f, 0.24f, 0.14f), hair,
                    new Vector3(168f, 0f, tuftX[i] * 60f));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Teardrop(rig.Head, "HairSide",
                    new Vector3(side * 0.27f, 0.08f, 0.10f),
                    new Vector3(0.15f, 0.34f, 0.19f), hair,
                    new Vector3(180f, 0f, side * 8f));
            }
            // Cordons de capuche à embouts dorés, qui pendent sur la parka.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Tube(rig.Hips, "HoodDrawstring",
                    new[]
                    {
                        new Vector3(side * 0.21f, 0.40f, 0.17f),
                        new Vector3(side * 0.23f, 0.29f, 0.23f),
                        new Vector3(side * 0.22f, 0.19f, 0.25f)
                    },
                    0.016f, 0.014f, Fabric(Cream), 8, false);
                PrimitiveBuilder.Sphere(rig.Hips, "DrawstringTip",
                    new Vector3(side * 0.22f, 0.175f, 0.25f), 0.040f,
                    Gold(pal.Accent, 0.5f), Vector3.zero, false);
                PrimitiveBuilder.StitchLine(rig.Hips, "PocketStitch",
                    new Vector3(side * 0.165f, -0.095f, 0.305f),
                    new Vector3(side * 0.315f, -0.095f, 0.26f), Fabric(Cream), 4, 0.013f);
            }
            // Bande réfléchissante dos de parka (lisible caméra, nuit).
            PrimitiveBuilder.RoundedBox(rig.Hips, "BackReflectStripe",
                new Vector3(0f, 0.34f, -0.255f), new Vector3(0.44f, 0.055f, 0.03f),
                0.012f, Glow(Hex(0xBFEFFF), 0.55f), Vector3.zero, false);
            // Lunettes orange relevées sur la capuche (fiche téméraire).
            AddForeheadGoggles(rig.Head, pal.Accent, Hex(0x2B3A4A), 0.45f, 0.17f, -26f);

            // --- Écharpe rouge à flocon (nœud Scarf : follow-through) ---
            GameObject scarfRing = PrimitiveBuilder.Torus(rig.Hips, "ScarfRing",
                new Vector3(0f, 0.31f, 0.02f), 0.250f, 0.073f, scarfMat,
                new Vector3(90f, 0f, 0f));
            scarfRing.transform.localScale = new Vector3(1f, 0.88f, 1f);
            PrimitiveBuilder.Blob(rig.Hips, "ScarfKnot", new Vector3(0.21f, 0.30f, 0.16f),
                new Vector3(0.17f, 0.15f, 0.15f), scarfMat, new Vector3(0f, 0f, -18f), 0.1f, 0.1f);
            // Pivot au milieu des deux racines de pans, et chaque pan est
            // un GROUPE pivoté à SA racine : avant, ScarfTailB était un
            // mesh dont les sommets partaient à x -0,26 de l'origine du
            // nœud — le ressort de queue le faisait orbiter autour du
            // pivot de l'écharpe et sa racine quittait l'anneau/nœud.
            // Géométrie de repos inchangée (offsets compensés).
            Transform scarf = PrimitiveBuilder.Group(rig.Hips, "Scarf",
                new Vector3(0.01f, 0.37f, -0.195f));
            Transform scarfTailA = PrimitiveBuilder.Group(scarf, "ScarfTailA",
                new Vector3(0.13f, 0.01f, -0.005f));
            Vector3[] tailA =
            {
                new Vector3(0f, 0f, 0f), new Vector3(0.06f, -0.16f, -0.22f),
                new Vector3(0.0f, -0.35f, -0.40f), new Vector3(0.08f, -0.54f, -0.48f)
            };
            PrimitiveBuilder.Ribbon(scarfTailA, "ScarfTailAMesh", tailA, 0.20f, 0.048f, scarfMat);
            // Flocon blanc brodé au bout du grand pan, face caméra.
            PrimitiveBuilder.Snowflake(scarfTailA, "ScarfFlake",
                new Vector3(0.045f, -0.44f, -0.475f), 0.17f,
                Glow(Cream, 0.30f), new Vector3(-14f, 180f, 0f));
            // Rayures crème tricotées près des franges (référence image).
            PrimitiveBuilder.Ribbon(scarfTailA, "ScarfStripeA",
                new[] { new Vector3(0.012f, -0.385f, -0.44f), new Vector3(0.045f, -0.455f, -0.465f) },
                0.205f, 0.052f, Knit(Cream), false);
            AddFringe(scarfTailA, tailA[3], 0.20f, scarfMat);
            Transform scarfTailB = PrimitiveBuilder.Group(scarf, "ScarfTailB",
                new Vector3(-0.13f, -0.01f, 0.005f));
            Vector3[] tailB =
            {
                new Vector3(0f, 0f, 0f), new Vector3(-0.07f, -0.13f, -0.19f),
                new Vector3(-0.01f, -0.29f, -0.34f), new Vector3(-0.08f, -0.42f, -0.42f)
            };
            PrimitiveBuilder.Ribbon(scarfTailB, "ScarfTailBMesh", tailB, 0.165f, 0.045f,
                Fabric(Hex(0xB91C3A)));
            PrimitiveBuilder.Ribbon(scarfTailB, "ScarfStripeB",
                new[] { new Vector3(-0.02f, -0.305f, -0.355f), new Vector3(-0.055f, -0.375f, -0.395f) },
                0.172f, 0.052f, Fabric(Cream), false);
            AddFringe(scarfTailB, tailB[3], 0.165f, scarfMat);
            // --- Dos V3 : ourlet fourrure festonné au bas de la capuche
            // (arc de pompons qui épouse la coque, vu caméra), chevrons
            // réfléchissants sur les omoplates de la parka, couture crème
            // sur le rabat de la sacoche.
            Vector3[] hoodHemCenters = new Vector3[7];
            Vector3[] hoodHemSizes = new Vector3[7];
            for (int i = 0; i < 7; i++)
            {
                float f = i / 6f - 0.5f;
                hoodHemCenters[i] = new Vector3(f * 0.58f,
                    -0.315f + Mathf.Abs(f) * 0.16f, -0.335f + Mathf.Abs(f) * 0.10f);
                float d = 0.115f - Mathf.Abs(f) * 0.03f;
                hoodHemSizes[i] = new Vector3(d, d, d);
            }
            PrimitiveBuilder.MergedBlobs(hood, "HoodBackHem",
                hoodHemCenters, hoodHemSizes, fur);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.RoundedBox(rig.Hips, "BackChevron",
                    new Vector3(side * 0.245f, 0.205f, -0.245f),
                    new Vector3(0.17f, 0.045f, 0.025f), 0.010f,
                    Glow(Hex(0xBFEFFF), 0.5f),
                    new Vector3(0f, side * -18f, side * 28f), false);
            }
            PrimitiveBuilder.StitchLine(satchel, "SatchelStitch",
                new Vector3(-0.10f, 0.025f, -0.082f), new Vector3(0.10f, 0.025f, -0.082f),
                Fabric(Cream), 5, 0.013f);
        }

        // ---------- SANTA : Père Noël mignon, refait de zéro ----------
        // Anti-peur : barbe NUAGE ronde (aucune pointe), joues roses bien
        // visibles au-dessus de la barbe, yeux doux enfoncés, petit sourire
        // sous une moustache tombante, bonnet souple, ventre rond.
        private static void DecorateSanta(Rig rig, Palette pal)
        {
            Material coat = Fabric(pal.Primary);
            Material fur = Fur(Cream);
            Material furShade = Fur(Hex(0xE4EBF6));
            Material brown = Leather(Hex(0x7C4A2D));
            Material sackMat = Fabric(Hex(0x9A3412));

            // --- Manteau premium : jupe, patte fourrure, boutons or, poches ---
            AddCoatSkirt(rig.Hips, coat, 1.20f);
            AddFurFrontTrim(rig.Hips, 1.12f);
            for (int i = 0; i < 3; i++)
            {
                PrimitiveBuilder.Sphere(rig.Hips, "GoldButton",
                    new Vector3(0.16f, 0.28f - i * 0.18f, 0.27f - i * 0.008f),
                    0.058f, Gold(pal.Accent, 0.45f), Vector3.zero, false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Blob(rig.Hips, "CoatPocket",
                    new Vector3(side * 0.28f, -0.17f, 0.275f),
                    new Vector3(0.205f, 0.175f, 0.11f),
                    Fabric(Hex(0xA81624)), new Vector3(-8f, side * -20f, 0f), 0.25f, 0.25f, false);
                PrimitiveBuilder.CapsuleBetween(rig.Hips, "CoatPocketTrim",
                    new Vector3(side * 0.20f, -0.095f, 0.315f),
                    new Vector3(side * 0.36f, -0.095f, 0.26f), 0.045f, fur, false);
            }
            // Col fourrure festonné.
            GameObject collar = PrimitiveBuilder.Torus(rig.Hips, "FurCollar",
                new Vector3(0f, 0.35f, 0f), 0.27f, 0.082f, fur, new Vector3(90f, 0f, 0f));
            collar.transform.localScale = new Vector3(1f, 0.85f, 1f);
            PrimitiveBuilder.ScallopRing(rig.Hips, "FurCollarBeads", new Vector3(0f, 0.365f, 0f),
                0.28f, 0.112f, 14, fur, 0.85f);
            AddBelt(rig.Hips, Hex(0x241A14), pal.Accent, 1.20f);

            // --- Barbe nuage (nœud Beard) : profil lathe ROND, bas festonné ---
            // Reculée et abaissée : joues roses et sourire restent visibles
            // devant la barbe (jamais de visage avalé par la masse blanche).
            // Pivot à la ligne d'attache joues/moustache (y -0,10), pas
            // au menton : la géométrie est décalée en sens inverse dans
            // BeardAnchorOffset, donc le repos est identique, mais le
            // ressort fait pivoter le bas de la barbe sans arracher le
            // haut/moustache du visage (avant : pivot y -0,215, haut à
            // +0,22 du pivot, déplacé en sens opposé au bas).
            Transform beard = PrimitiveBuilder.Group(rig.Head, "Beard",
                new Vector3(0f, -0.10f, 0.0f), new Vector3(-10f, 0f, 0f));
            Transform beardMesh = PrimitiveBuilder.Group(beard, "BeardAnchorOffset",
                new Vector3(0f, -0.113f, -0.020f));
            Vector2[] beardProfile =
            {
                new Vector2(0.00f, -0.46f), new Vector2(0.14f, -0.44f),
                new Vector2(0.22f, -0.34f), new Vector2(0.265f, -0.18f),
                new Vector2(0.275f, -0.02f), new Vector2(0.25f, 0.10f),
                new Vector2(0.19f, 0.18f), new Vector2(0.00f, 0.22f)
            };
            PrimitiveBuilder.Lathe(beardMesh, "BeardMain", Vector3.zero, beardProfile, fur,
                Vector3.zero, 26, true, new Vector3(1.16f, 1f, 0.82f));
            // Lobes duveteux au bas et sur les côtés : silhouette nuage.
            float[] lobeX = { -0.22f, -0.11f, 0f, 0.11f, 0.22f };
            for (int i = 0; i < lobeX.Length; i++)
            {
                PrimitiveBuilder.FluffyBall(beardMesh, "BeardLobe",
                    new Vector3(lobeX[i], -0.40f + Mathf.Abs(lobeX[i]) * 0.35f,
                        0.10f - Mathf.Abs(lobeX[i]) * 0.18f),
                    0.225f, i % 2 == 0 ? fur : furShade, 8);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.FluffyBall(beardMesh, "BeardCheek",
                    new Vector3(side * 0.28f, -0.08f, 0.06f), 0.26f, fur, 8);
                // Moustache tombante qui encadre le sourire sans le cacher.
                PrimitiveBuilder.TubeFlat(beardMesh, side < 0 ? "MustacheL" : "MustacheR",
                    new[]
                    {
                        new Vector3(side * 0.015f, 0.055f, 0.22f),
                        new Vector3(side * 0.10f, 0.055f, 0.24f),
                        new Vector3(side * 0.18f, 0.015f, 0.205f),
                        new Vector3(side * 0.225f, -0.075f, 0.145f)
                    },
                    0.040f, 0.017f, 0.60f, fur, 10, false);
                // Cheveux latéraux + masse arrière sous le bonnet.
                PrimitiveBuilder.Teardrop(rig.Head, side < 0 ? "HairSideL" : "HairSideR",
                    new Vector3(side * 0.27f, -0.08f, -0.05f),
                    new Vector3(0.17f, 0.40f, 0.22f), furShade,
                    new Vector3(180f, 0f, side * 7f));
            }
            PrimitiveBuilder.Blob(rig.Head, "HairBack", new Vector3(0f, -0.02f, -0.22f),
                new Vector3(0.62f, 0.58f, 0.34f), furShade, Vector3.zero, 0.12f, 0.28f);
            // Lunettes rondes dorées de grand-père : le visage devient
            // instantanément « Santa adorable », yeux toujours visibles.
            Transform spectacles = PrimitiveBuilder.Group(rig.Head, "Spectacles",
                new Vector3(0f, 0.050f, 0.302f));
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Torus(spectacles, "SpectacleFrame",
                    new Vector3(side * 0.112f, 0f, 0f), 0.084f, 0.009f,
                    Gold(pal.Accent, 0.55f), Vector3.zero, false);
                PrimitiveBuilder.Tube(spectacles, "SpectacleArm",
                    new[]
                    {
                        new Vector3(side * 0.20f, 0.02f, -0.01f),
                        new Vector3(side * 0.30f, 0.03f, -0.14f),
                        new Vector3(side * 0.31f, 0.0f, -0.26f)
                    },
                    0.011f, 0.011f, Gold(pal.Accent, 0.4f), 8, false);
            }
            PrimitiveBuilder.CapsuleBetween(spectacles, "SpectacleBridge",
                new Vector3(-0.032f, 0.018f, 0f), new Vector3(0.032f, 0.018f, 0f),
                0.024f, Gold(pal.Accent, 0.55f), false);

            // --- Bonnet souple retombant (nœud Hat) + pompon duveteux ---
            Transform hat = PrimitiveBuilder.Group(rig.Head, "Hat",
                new Vector3(0f, 0.24f, -0.015f), new Vector3(-8f, 0f, 8f));
            Vector2[] hatBandProfile =
            {
                new Vector2(0.275f, -0.055f), new Vector2(0.308f, 0.0f),
                new Vector2(0.302f, 0.07f), new Vector2(0.270f, 0.105f)
            };
            PrimitiveBuilder.Lathe(hat, "HatBand", Vector3.zero, hatBandProfile, fur,
                Vector3.zero, 26, true, new Vector3(1f, 1f, 0.94f));
            PrimitiveBuilder.ScallopRing(hat, "HatBandBeads", new Vector3(0f, -0.035f, 0f),
                0.292f, 0.10f, 15, fur, 0.94f);
            PrimitiveBuilder.Tube(hat, "HatCone",
                new[]
                {
                    new Vector3(0f, 0.03f, 0f), new Vector3(0.015f, 0.24f, -0.02f),
                    new Vector3(0.09f, 0.41f, -0.08f), new Vector3(0.23f, 0.50f, -0.17f),
                    new Vector3(0.37f, 0.48f, -0.26f)
                },
                0.278f, 0.068f, coat, 16);
            PrimitiveBuilder.Star(hat, "HatStar", new Vector3(0f, 0.015f, 0.30f), 0.135f,
                Gold(DesignSystem.PremiumGold, 0.35f), Vector3.zero, false);
            PrimitiveBuilder.Star(hat, "HatStarBack", new Vector3(0f, 0.015f, -0.30f), 0.125f,
                Gold(DesignSystem.PremiumGold, 0.5f), new Vector3(0f, 180f, 0f), false);
            PrimitiveBuilder.FluffyBall(hat, "Pompon", new Vector3(0.40f, 0.465f, -0.28f),
                0.27f, fur, 11);
            PrimitiveBuilder.Sphere(hat, "PomponBell", new Vector3(0.335f, 0.41f, -0.235f),
                0.07f, Gold(pal.Accent, 0.7f), Vector3.zero, false);

            // --- Hotte affaissée pleine de cadeaux (nœud Hotte, vue caméra) ---
            Transform hotte = PrimitiveBuilder.Group(rig.Hips, "Hotte",
                new Vector3(0f, 0.27f, -0.40f));
            Vector2[] sackProfile =
            {
                new Vector2(0.00f, -0.44f), new Vector2(0.215f, -0.42f),
                new Vector2(0.325f, -0.28f), new Vector2(0.372f, -0.06f),
                new Vector2(0.355f, 0.15f), new Vector2(0.30f, 0.30f),
                new Vector2(0.255f, 0.385f)
            };
            PrimitiveBuilder.Lathe(hotte, "Sack", Vector3.zero, sackProfile, sackMat,
                Vector3.zero, 26, true, new Vector3(1f, 1f, 0.72f));
            PrimitiveBuilder.Blob(hotte, "SackBulgeL", new Vector3(-0.255f, -0.16f, -0.08f),
                new Vector3(0.31f, 0.37f, 0.30f), sackMat, Vector3.zero, 0.1f, 0.2f);
            PrimitiveBuilder.Blob(hotte, "SackBulgeR", new Vector3(0.265f, 0.02f, -0.06f),
                new Vector3(0.29f, 0.33f, 0.28f), sackMat, Vector3.zero, 0.15f, 0.1f);
            PrimitiveBuilder.Disc(hotte, "SackInside", new Vector3(0f, 0.365f, 0f), 0.235f, 0.03f,
                Fabric(Hex(0x4A1E0C)));
            GameObject rim = PrimitiveBuilder.Torus(hotte, "SackOpening", new Vector3(0f, 0.385f, 0f),
                0.245f, 0.055f, brown, new Vector3(90f, 0f, 0f));
            rim.transform.localScale = new Vector3(1f, 0.72f, 1f);
            GameObject rope = PrimitiveBuilder.Torus(hotte, "SackRope", new Vector3(0f, 0.30f, 0f),
                0.285f, 0.026f, Fabric(Hex(0xD9B36A)), new Vector3(90f, 0f, 0f), false);
            rope.transform.localScale = new Vector3(1f, 0.74f, 1f);
            PrimitiveBuilder.Blob(hotte, "RopeKnot", new Vector3(0f, 0.30f, -0.225f),
                new Vector3(0.11f, 0.09f, 0.07f), Fabric(Hex(0xD9B36A)),
                Vector3.zero, 0f, 0f, false);
            PrimitiveBuilder.RoundedBox(hotte, "SackPatch", new Vector3(0f, -0.06f, -0.245f),
                new Vector3(0.31f, 0.31f, 0.035f), 0.05f, coat, new Vector3(0f, 0f, 45f), false);
            PrimitiveBuilder.Star(hotte, "SackStar", new Vector3(0f, -0.06f, -0.295f), 0.24f,
                Gold(DesignSystem.PremiumGold, 0.55f), new Vector3(0f, 180f, 0f), false);
            GiftMini(hotte, new Vector3(-0.16f, 0.49f, 0.02f), 0x1D5FA8, 0xFFC247, 0.26f, -13f);
            GiftMini(hotte, new Vector3(0.14f, 0.53f, -0.05f), 0x1F9D66, 0xFF4655, 0.22f, 15f);
            GiftMini(hotte, new Vector3(0.02f, 0.44f, 0.10f), 0x7C3AED, 0xFFF8EC, 0.17f, 6f);
            // Canne en sucre qui dépasse.
            Transform cane = PrimitiveBuilder.Group(hotte, "CandyCane",
                new Vector3(0.27f, 0.38f, 0.05f), new Vector3(0f, 0f, -16f));
            PrimitiveBuilder.Tube(cane, "CaneBody",
                new[]
                {
                    new Vector3(0f, -0.05f, 0f), new Vector3(0f, 0.22f, 0f),
                    new Vector3(-0.01f, 0.42f, 0f), new Vector3(-0.08f, 0.54f, 0f),
                    new Vector3(-0.18f, 0.55f, 0f), new Vector3(-0.22f, 0.46f, 0f)
                },
                0.038f, 0.034f, Glossy(Cream), 10, false);
            for (int i = 0; i < 4; i++)
            {
                PrimitiveBuilder.Torus(cane, "CaneStripe", new Vector3(0f, 0.02f + i * 0.11f, 0f),
                    0.039f, 0.015f, Glossy(pal.Primary), new Vector3(90f, 0f, 0f), false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Ribbon(rig.Hips, side < 0 ? "StrapL" : "StrapR",
                    new[]
                    {
                        new Vector3(side * 0.26f, 0.50f, -0.32f),
                        new Vector3(side * 0.32f, 0.52f, -0.05f),
                        new Vector3(side * 0.31f, 0.38f, 0.20f),
                        new Vector3(side * 0.27f, 0.14f, 0.27f)
                    },
                    0.095f, 0.032f, brown, Vector3.right, false);
                PrimitiveBuilder.Sphere(hotte, "Bell", new Vector3(side * 0.335f, 0.16f, -0.12f),
                    0.10f, Gold(pal.Accent, 0.7f), Vector3.zero, false);
            }
            PrimitiveBuilder.Sphere(hotte, "RopeBell", new Vector3(0f, 0.205f, -0.245f),
                0.085f, Gold(pal.Accent, 0.75f), Vector3.zero, false);
            // --- Dos V3 : coutures verticales du sac (panneaux cousus),
            // étiquette cadeau crème pendue à la corde avec étoile dorée,
            // patte fourrure qui dépasse sous la hotte de chaque côté.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.StitchLine(hotte, "SackSeam",
                    new Vector3(side * 0.20f, 0.22f, -0.205f),
                    new Vector3(side * 0.235f, -0.30f, -0.185f),
                    Fabric(Hex(0xD9B36A)), 8, 0.016f);
                PrimitiveBuilder.Tube(rig.Hips, "CoatBackFurTrim",
                    new[]
                    {
                        new Vector3(side * 0.40f, 0.28f, -0.20f),
                        new Vector3(side * 0.46f, 0.02f, -0.22f),
                        new Vector3(side * 0.48f, -0.26f, -0.18f)
                    },
                    0.045f, 0.052f, fur, 8, false);
            }
            Transform giftTag = PrimitiveBuilder.Group(hotte, "GiftTag",
                new Vector3(0.13f, 0.10f, -0.26f), new Vector3(0f, 180f, 14f));
            PrimitiveBuilder.RoundedBox(giftTag, "TagCard", Vector3.zero,
                new Vector3(0.15f, 0.19f, 0.02f), 0.02f, Fabric(Cream),
                Vector3.zero, false);
            PrimitiveBuilder.Star(giftTag, "TagStar", new Vector3(0f, 0.01f, 0.018f),
                0.10f, Gold(pal.Accent, 0.55f), Vector3.zero, false);
            PrimitiveBuilder.Tube(hotte, "TagString",
                new[]
                {
                    new Vector3(0.02f, 0.29f, -0.235f),
                    new Vector3(0.09f, 0.20f, -0.26f),
                    new Vector3(0.12f, 0.185f, -0.26f)
                },
                0.010f, 0.010f, Fabric(Hex(0xD9B36A)), 6, false);
        }

        // ---------- ZIA : rebelle néon, couettes lilas ----------
        // Silhouette de dos : couettes lilas qui balancent, casquette à
        // l'envers, mini sac étoile néon, bandes lumineuses.
        private static void DecorateZia(Rig rig, Palette pal)
        {
            Material hair = HairM(pal.Hair);
            Material hairShade = HairM(Hex(0x9D7BD8));
            Material cyanGlow = Glow(pal.Secondary, 1.5f);
            Material magentaGlow = Glow(pal.Accent, 1.3f);
            Material dark = Fabric(Hex(0x1B2340));

            // Cheveux : masse arrière, frange balayée, mèches latérales.
            PrimitiveBuilder.Blob(rig.Head, "HairBack", new Vector3(0f, 0.14f, -0.13f),
                new Vector3(0.74f, 0.72f, 0.60f), hair, Vector3.zero, 0.14f, 0.12f);
            PrimitiveBuilder.Blob(rig.Head, "HairTop", new Vector3(0f, 0.42f, -0.04f),
                new Vector3(0.56f, 0.28f, 0.48f), hair, new Vector3(0f, 0f, -6f), 0.25f, 0f);
            PrimitiveBuilder.Blob(rig.Head, "Fringe", new Vector3(-0.08f, 0.385f, 0.13f),
                new Vector3(0.48f, 0.17f, 0.24f), hair, new Vector3(14f, 0f, -12f), 0.25f, 0.15f);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Teardrop(rig.Head, "HairSide",
                    new Vector3(side * 0.28f, 0.02f, 0.08f),
                    new Vector3(0.14f, 0.36f, 0.17f), hairShade,
                    new Vector3(180f, 0f, side * 10f));
            }
            // Couettes (nœud HairTail : follow-through acrobatique).
            Transform tails = PrimitiveBuilder.Group(rig.Head, "HairTail", new Vector3(0f, 0.34f, -0.04f));
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Tube(tails, side < 0 ? "PigtailL" : "PigtailR",
                    new[]
                    {
                        new Vector3(side * 0.24f, 0.02f, 0f),
                        new Vector3(side * 0.40f, -0.10f, -0.06f),
                        new Vector3(side * 0.44f, -0.34f, -0.10f),
                        new Vector3(side * 0.38f, -0.56f, -0.08f)
                    },
                    0.125f, 0.052f, hair, 12);
                PrimitiveBuilder.Teardrop(tails, "PigtailTip",
                    new Vector3(side * 0.38f, -0.60f, -0.08f),
                    new Vector3(0.19f, 0.31f, 0.18f), hairShade,
                    new Vector3(180f, 0f, side * -8f));
                PrimitiveBuilder.Torus(tails, "HairTie", new Vector3(side * 0.25f, 0.01f, 0f),
                    0.085f, 0.032f, cyanGlow, new Vector3(20f, 0f, side * 55f), false);
                PrimitiveBuilder.Star(tails, "HairStar", new Vector3(side * 0.30f, -0.06f, 0.07f),
                    0.11f, magentaGlow, Vector3.zero, false);
            }
            // Reflets brillants le long des couettes (mèches lilas claires).
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Tube(tails, "PigtailShine",
                    new[]
                    {
                        new Vector3(side * 0.30f, -0.02f, 0.055f),
                        new Vector3(side * 0.43f, -0.22f, 0.01f),
                        new Vector3(side * 0.42f, -0.44f, -0.01f)
                    },
                    0.026f, 0.016f, HairM(Lighten(pal.Hair, 0.45f)), 8, false);
            }
            // Mèches sculptées sur la frange et la masse arrière.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Tube(rig.Head, "HairStrand",
                    new[]
                    {
                        new Vector3(side * 0.10f, 0.44f, 0.10f),
                        new Vector3(side * 0.26f, 0.34f, 0.06f),
                        new Vector3(side * 0.32f, 0.16f, 0.02f)
                    },
                    0.030f, 0.018f, hairShade, 8, false);
            }
            // Casquette à l'envers : dôme violet, visière cyan dans le dos.
            Transform cap = PrimitiveBuilder.Group(rig.Head, "Hat",
                new Vector3(0f, 0.38f, -0.02f), new Vector3(-10f, 0f, -6f));
            PrimitiveBuilder.Blob(cap, "CapDome", new Vector3(0f, 0.02f, 0f),
                new Vector3(0.60f, 0.34f, 0.56f), Fabric(pal.Primary), Vector3.zero, 0.25f, 0f);
            PrimitiveBuilder.Blob(cap, "CapBrim", new Vector3(0f, -0.03f, -0.38f),
                new Vector3(0.44f, 0.075f, 0.34f), Fabric(pal.Accent),
                new Vector3(-8f, 0f, 0f), 0.35f, 0.35f);
            PrimitiveBuilder.Sphere(cap, "CapButton", new Vector3(0f, 0.19f, 0f), 0.075f,
                cyanGlow, Vector3.zero, false);
            PrimitiveBuilder.Star(cap, "CapStar", new Vector3(0f, 0.05f, 0.275f), 0.14f,
                magentaGlow, Vector3.zero, false);
            // Lunettes cyan relevées sur la casquette.
            AddForeheadGoggles(rig.Head, pal.Secondary, pal.Secondary, 0.47f, 0.15f, -28f);

            // Casque audio autour du cou : arceau + coques néon.
            Transform phones = PrimitiveBuilder.Group(rig.Hips, "Accessory",
                new Vector3(0f, 0.42f, 0.02f));
            PrimitiveBuilder.Tube(phones, "PhoneBand",
                new[]
                {
                    new Vector3(-0.24f, -0.02f, 0.06f), new Vector3(-0.20f, -0.16f, 0.16f),
                    new Vector3(0f, -0.20f, 0.20f), new Vector3(0.20f, -0.16f, 0.16f),
                    new Vector3(0.24f, -0.02f, 0.06f)
                },
                0.032f, 0.032f, dark, 8, false);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Cylinder(phones, "EarCup", new Vector3(side * 0.26f, -0.03f, 0.05f),
                    0.115f, 0.085f, dark, new Vector3(0f, 0f, 90f));
                PrimitiveBuilder.Torus(phones, "EarCupGlow", new Vector3(side * 0.305f, -0.03f, 0.05f),
                    0.082f, 0.026f, side < 0 ? cyanGlow : magentaGlow,
                    new Vector3(0f, 90f, 0f), false);
            }

            // Veste ouverte sur top clair, zip cyan, ceinture + pochette.
            PrimitiveBuilder.Blob(rig.Hips, "Top", new Vector3(0f, 0.19f, 0.20f),
                new Vector3(0.37f, 0.46f, 0.20f), Fabric(pal.Shirt),
                new Vector3(-4f, 0f, 0f), 0.28f, 0.22f, false);
            PrimitiveBuilder.Tube(rig.Hips, "Zip",
                new[]
                {
                    new Vector3(0f, 0.37f, 0.265f), new Vector3(0f, 0.20f, 0.285f),
                    new Vector3(0f, 0.02f, 0.285f)
                },
                0.022f, 0.022f, cyanGlow, 8, false);
            PrimitiveBuilder.Star(rig.Hips, "TopStar", new Vector3(0.10f, 0.28f, 0.285f), 0.12f,
                magentaGlow, Vector3.zero, false);
            for (int side = -1; side <= 1; side += 2)
            {
                // Revers de veste + bande néon sur la manche.
                PrimitiveBuilder.Blob(rig.Hips, "JacketPanel",
                    new Vector3(side * 0.235f, 0.20f, 0.185f),
                    new Vector3(0.23f, 0.48f, 0.17f), Fabric(pal.Primary),
                    new Vector3(-4f, side * -22f, side * 4f), 0.30f, 0.20f, false);
                PrimitiveBuilder.Torus(side < 0 ? rig.ForearmL : rig.ForearmR, "SleeveStripe",
                    new Vector3(0f, -0.10f, 0f), 0.098f, 0.026f,
                    side < 0 ? cyanGlow : magentaGlow, new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Torus(side < 0 ? rig.ForearmL : rig.ForearmR, "Bracelet",
                    new Vector3(0f, -0.26f, 0f), 0.092f, 0.028f,
                    side < 0 ? magentaGlow : cyanGlow, new Vector3(90f, 0f, 0f), false);
            }
            // Micro-casque : perche + capsule néon près de la bouche.
            PrimitiveBuilder.Tube(phones, "MicBoom",
                new[]
                {
                    new Vector3(0.26f, -0.08f, 0.08f), new Vector3(0.24f, -0.18f, 0.20f),
                    new Vector3(0.14f, -0.22f, 0.26f)
                },
                0.016f, 0.016f, dark, 8, false);
            PrimitiveBuilder.Sphere(phones, "MicTip", new Vector3(0.125f, -0.225f, 0.265f),
                0.045f, magentaGlow, Vector3.zero, false);
            // Ourlets de short néon + chaussettes rayées (silhouette jambes).
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Torus(side < 0 ? rig.LegL : rig.LegR, "ShortsHem",
                    new Vector3(0f, -0.27f, 0f), 0.122f, 0.028f,
                    side < 0 ? cyanGlow : magentaGlow, new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Torus(side < 0 ? rig.ShinL : rig.ShinR, "SockStripe",
                    new Vector3(0f, -0.16f, 0f), 0.098f, 0.024f, Fabric(Cream),
                    new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Torus(side < 0 ? rig.ShinL : rig.ShinR, "SockStripe2",
                    new Vector3(0f, -0.215f, 0f), 0.098f, 0.020f,
                    side < 0 ? magentaGlow : cyanGlow, new Vector3(90f, 0f, 0f), false);
            }
            AddBelt(rig.Hips, Hex(0x141B33), pal.Secondary, 0.98f);
            PrimitiveBuilder.Blob(rig.Hips, "HipPouch", new Vector3(0.33f, -0.06f, 0.10f),
                new Vector3(0.19f, 0.24f, 0.15f), dark, new Vector3(0f, -20f, 0f), 0.25f, 0.2f);
            // Bande lumineuse dos + mini sac néon étoile (vue caméra).
            PrimitiveBuilder.RoundedBox(rig.Hips, "BackGlowStripe", new Vector3(0f, 0.50f, -0.235f),
                new Vector3(0.10f, 0.20f, 0.03f), 0.012f, magentaGlow, Vector3.zero, false);
            Transform pack = PrimitiveBuilder.Group(rig.Hips, "Backpack",
                new Vector3(0f, 0.24f, -0.35f));
            PrimitiveBuilder.Blob(pack, "MiniPack", Vector3.zero,
                new Vector3(0.46f, 0.54f, 0.27f), dark, Vector3.zero, 0.28f, 0.18f);
            PrimitiveBuilder.Blob(pack, "PackPocket", new Vector3(0f, -0.10f, -0.125f),
                new Vector3(0.30f, 0.24f, 0.10f), Fabric(pal.Primary),
                Vector3.zero, 0.3f, 0.25f, false);
            PrimitiveBuilder.Star(pack, "PackStar", new Vector3(0f, 0.10f, -0.125f), 0.26f,
                magentaGlow, new Vector3(0f, 180f, 0f), false);
            PrimitiveBuilder.Torus(pack, "PackRing", new Vector3(0f, 0.10f, -0.12f),
                0.17f, 0.020f, cyanGlow, Vector3.zero, false);
            // --- Dos V3 : chevrons néon sur les omoplates (lisibles en
            // course), sangle arrière de casquette à bouton cyan, reflets
            // lilas au dos des couettes, poches arrière du short.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.RoundedBox(rig.Hips, "BackChevron",
                    new Vector3(side * 0.16f, 0.44f, -0.245f),
                    new Vector3(0.24f, 0.045f, 0.025f), 0.010f,
                    side < 0 ? cyanGlow : magentaGlow,
                    new Vector3(0f, side * -14f, side * 30f), false);
                PrimitiveBuilder.RoundedBox(rig.Hips, "ShortsBackPocket",
                    new Vector3(side * 0.15f, -0.15f, -0.235f),
                    new Vector3(0.17f, 0.16f, 0.03f), 0.03f,
                    Fabric(Hex(0x141B33)), new Vector3(0f, side * -10f, 0f), false);
                PrimitiveBuilder.StitchLine(rig.Hips, "ShortsPocketStitch",
                    new Vector3(side * 0.085f, -0.085f, -0.255f),
                    new Vector3(side * 0.215f, -0.085f, -0.245f),
                    side < 0 ? cyanGlow : magentaGlow, 4, 0.012f);
                PrimitiveBuilder.Tube(tails, "PigtailBackShine",
                    new[]
                    {
                        new Vector3(side * 0.30f, -0.02f, -0.085f),
                        new Vector3(side * 0.44f, -0.22f, -0.13f),
                        new Vector3(side * 0.42f, -0.44f, -0.13f)
                    },
                    0.024f, 0.015f, HairM(Lighten(pal.Hair, 0.5f)), 8, false);
            }
            PrimitiveBuilder.RoundedBox(cap, "CapBackStrap",
                new Vector3(0f, -0.01f, -0.285f),
                new Vector3(0.30f, 0.075f, 0.035f), 0.015f,
                Fabric(Hex(0x1B2340)), new Vector3(-6f, 0f, 0f), false);
            PrimitiveBuilder.Sphere(cap, "CapStrapButton",
                new Vector3(0f, -0.01f, -0.31f), 0.045f, cyanGlow,
                Vector3.zero, false);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Ribbon(rig.Hips, side < 0 ? "PackStrapL" : "PackStrapR",
                    new[]
                    {
                        new Vector3(side * 0.16f, 0.52f, -0.28f),
                        new Vector3(side * 0.22f, 0.54f, 0.0f),
                        new Vector3(side * 0.20f, 0.36f, 0.24f)
                    },
                    0.07f, 0.026f, dark, Vector3.right, false);
            }
        }

        // ---------- KAI : explorateur safari, jumelles et grappin ----------
        // Silhouette de dos : gros sac vert/brun, tapis roulé orange,
        // lanterne qui balance, chapeau safari.
        private static void DecorateKai(Rig rig, Palette pal)
        {
            Material hair = HairM(pal.Hair);
            Material vest = Fabric(pal.Primary);
            Material brown = Leather(pal.Accent);
            Material cream = Fabric(pal.Shirt);

            // Cheveux bruns coiffés, mèche latérale.
            PrimitiveBuilder.Blob(rig.Head, "HairBack", new Vector3(0f, 0.16f, -0.11f),
                new Vector3(0.70f, 0.64f, 0.60f), hair, Vector3.zero, 0.18f, 0.08f);
            PrimitiveBuilder.Blob(rig.Head, "Fringe", new Vector3(0.05f, 0.365f, 0.15f),
                new Vector3(0.54f, 0.20f, 0.27f), hair, new Vector3(16f, 0f, 9f), 0.25f, 0.18f);
            // Chapeau explorateur (nœud Hat) : bord large, dôme, bandeau cuir.
            Transform hat = PrimitiveBuilder.Group(rig.Head, "Hat",
                new Vector3(0f, 0.34f, -0.01f), new Vector3(9f, 0f, -5f));
            // Bord de chapeau courbé en lathe (relevé sur les côtés),
            // pas un disque plat de soucoupe.
            Vector2[] brimProfile =
            {
                new Vector2(0.00f, 0.035f), new Vector2(0.20f, 0.02f),
                new Vector2(0.32f, 0.0f), new Vector2(0.40f, 0.035f),
                new Vector2(0.425f, 0.075f)
            };
            PrimitiveBuilder.Lathe(hat, "HatBrim", Vector3.zero, brimProfile,
                Fabric(Hex(0xC9A86A)), Vector3.zero, 28, true, new Vector3(1f, 1f, 0.96f));
            PrimitiveBuilder.Blob(hat, "HatDome", new Vector3(0f, 0.09f, 0f),
                new Vector3(0.50f, 0.38f, 0.50f), Fabric(Hex(0xC9A86A)),
                Vector3.zero, 0.28f, 0.05f);
            PrimitiveBuilder.Cylinder(hat, "HatBand", new Vector3(0f, 0.035f, 0f),
                0.24f, 0.09f, brown);
            PrimitiveBuilder.Star(hat, "HatBadge", new Vector3(0f, 0.05f, 0.245f), 0.12f,
                Gold(DesignSystem.PremiumGold, 0.4f), Vector3.zero, false);

            // Mèches latérales sculptées sous le chapeau.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Teardrop(rig.Head, "HairSide",
                    new Vector3(side * 0.29f, 0.10f, 0.04f),
                    new Vector3(0.12f, 0.28f, 0.15f), hair,
                    new Vector3(180f, 0f, side * 9f));
            }
            // Jugulaire cuir du chapeau safari + perle bois.
            PrimitiveBuilder.Tube(rig.Head, "HatChinStrap",
                new[]
                {
                    new Vector3(-0.30f, 0.28f, 0f), new Vector3(-0.27f, 0.02f, 0.10f),
                    new Vector3(0f, -0.14f, 0.16f), new Vector3(0.27f, 0.02f, 0.10f),
                    new Vector3(0.30f, 0.28f, 0f)
                },
                0.014f, 0.014f, brown, 8, false);
            PrimitiveBuilder.Sphere(rig.Head, "ChinStrapBead", new Vector3(0f, -0.155f, 0.165f),
                0.040f, Leather(Hex(0xC9A86A)), Vector3.zero, false);
            // Manches roulées + montre-bracelet boussole au poignet gauche.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Torus(side < 0 ? rig.ForearmL : rig.ForearmR, "RolledSleeve",
                    new Vector3(0f, -0.06f, 0f), 0.102f, 0.034f, cream,
                    new Vector3(90f, 0f, 0f), false);
            }
            PrimitiveBuilder.Torus(rig.ForearmL, "WatchStrap", new Vector3(0f, -0.27f, 0f),
                0.092f, 0.026f, brown, new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Cylinder(rig.ForearmL, "WatchFace", new Vector3(0f, -0.27f, 0.095f),
                0.052f, 0.028f, Gold(DesignSystem.PremiumGold, 0.4f),
                new Vector3(90f, 0f, 0f));
            // Gilet vert ouvert sur chemise beige, poches, boutons.
            // Short safari kaki par-dessus le bas de chemise (sinon le torse
            // crème donne un effet « couche » de face et de dos).
            PrimitiveBuilder.Blob(rig.Hips, "Shorts", new Vector3(0f, -0.16f, 0f),
                new Vector3(0.80f, 0.40f, 0.62f), Fabric(pal.Pants),
                Vector3.zero, 0.25f, 0.10f);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Blob(rig.Hips, "VestPanel",
                    new Vector3(side * 0.225f, 0.20f, 0.18f),
                    new Vector3(0.25f, 0.48f, 0.18f), vest,
                    new Vector3(-4f, side * -24f, side * 3f), 0.30f, 0.20f, false);
                PrimitiveBuilder.Blob(rig.Hips, "VestPocket",
                    new Vector3(side * 0.21f, 0.12f, 0.245f),
                    new Vector3(0.175f, 0.165f, 0.10f), Fabric(Hex(0x166534)),
                    new Vector3(-4f, side * -18f, 0f), 0.3f, 0.25f, false);
                PrimitiveBuilder.Sphere(rig.Hips, "VestButton",
                    new Vector3(side * 0.13f, 0.32f, 0.265f), 0.04f,
                    Gold(DesignSystem.PremiumGold, 0.3f), Vector3.zero, false);
            }
            PrimitiveBuilder.Blob(rig.Hips, "VestBack", new Vector3(0f, 0.30f, -0.22f),
                new Vector3(0.52f, 0.56f, 0.16f), vest, Vector3.zero, 0.3f, 0.2f, false);
            // Patch explorateur cousu au dos du gilet (sous le sac, bords visibles).
            PrimitiveBuilder.StitchLine(rig.Hips, "VestBackStitch",
                new Vector3(-0.20f, 0.52f, -0.278f), new Vector3(0.20f, 0.52f, -0.278f),
                Fabric(Hex(0xD9B36A)), 7, 0.014f);
            // Foulard orange au cou.
            PrimitiveBuilder.Wedge(rig.Hips, "Neckerchief", new Vector3(0f, 0.33f, 0.20f),
                new Vector3(0.22f, 0.17f, 0.10f), Fabric(pal.Secondary),
                new Vector3(180f, 0f, 0f), false);
            AddBelt(rig.Hips, pal.Accent, DesignSystem.PremiumGold, 1.04f);

            // Jumelles au cou : deux tubes, lentilles cyan, sangle.
            Transform binoc = PrimitiveBuilder.Group(rig.Hips, "Accessory",
                new Vector3(0f, 0.30f, 0.30f), new Vector3(10f, 0f, 0f));
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Cylinder(binoc, "BinocularTube",
                    new Vector3(side * 0.075f, 0f, 0f), 0.062f, 0.17f,
                    Leather(Hex(0x2B2118)), new Vector3(90f, 0f, 0f));
                PrimitiveBuilder.Disc(binoc, "BinocularLens",
                    new Vector3(side * 0.075f, 0f, 0.088f), 0.048f, 0.016f,
                    Glow(DesignSystem.ElectricCyan, 0.8f), new Vector3(90f, 0f, 0f));
                PrimitiveBuilder.Torus(binoc, "BinocularRing",
                    new Vector3(side * 0.075f, 0f, 0.07f), 0.058f, 0.016f,
                    Gold(DesignSystem.PremiumGold, 0.3f), Vector3.zero, false);
            }
            PrimitiveBuilder.RoundedBox(binoc, "BinocularBridge", new Vector3(0f, 0.01f, 0f),
                new Vector3(0.09f, 0.06f, 0.12f), 0.02f, Leather(Hex(0x2B2118)),
                Vector3.zero, false);
            PrimitiveBuilder.Tube(rig.Hips, "BinocularStrap",
                new[]
                {
                    new Vector3(-0.09f, 0.32f, 0.28f), new Vector3(-0.20f, 0.48f, 0.10f),
                    new Vector3(0f, 0.54f, -0.12f), new Vector3(0.20f, 0.48f, 0.10f),
                    new Vector3(0.09f, 0.32f, 0.28f)
                },
                0.020f, 0.020f, brown, 8, false);

            // Grappin à la ceinture : corde enroulée + crochet métal.
            Transform grapple = PrimitiveBuilder.Group(rig.Hips, "Grapple",
                new Vector3(0.36f, -0.02f, 0.06f));
            PrimitiveBuilder.Torus(grapple, "RopeCoil", Vector3.zero, 0.10f, 0.042f,
                Fabric(Hex(0xD9B36A)), new Vector3(0f, 90f, 0f));
            PrimitiveBuilder.Torus(grapple, "RopeCoil2", new Vector3(0.035f, 0f, 0f),
                0.088f, 0.036f, Fabric(Hex(0xC9A86A)), new Vector3(0f, 90f, 0f), false);
            PrimitiveBuilder.Tube(grapple, "Hook",
                new[]
                {
                    new Vector3(0.02f, -0.08f, 0f), new Vector3(0.03f, -0.20f, 0f),
                    new Vector3(-0.03f, -0.27f, 0f), new Vector3(-0.10f, -0.22f, 0f)
                },
                0.026f, 0.018f,
                MaterialLibrary.GetMetallic(Hex(0xC0C8D8), 0.15f), 8, false);
            // Boussole dorée de l'autre côté.
            PrimitiveBuilder.Cylinder(rig.Hips, "Compass", new Vector3(-0.35f, 0.0f, 0.10f),
                0.075f, 0.035f, Gold(DesignSystem.PremiumGold, 0.35f),
                new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Star(rig.Hips, "CompassStar", new Vector3(-0.35f, 0.0f, 0.125f),
                0.09f, Glow(Hex(0xD62839), 0.4f), Vector3.zero, false);

            // Gros sac à dos (nœud Backpack) + tapis roulé + carte + lanterne.
            Transform pack = PrimitiveBuilder.Group(rig.Hips, "Backpack",
                new Vector3(0f, 0.28f, -0.38f));
            PrimitiveBuilder.Blob(pack, "PackBody", Vector3.zero,
                new Vector3(0.56f, 0.66f, 0.38f), Fabric(Hex(0x2F6B3A)),
                Vector3.zero, 0.20f, 0.12f);
            PrimitiveBuilder.Blob(pack, "PackFlap", new Vector3(0f, 0.22f, -0.145f),
                new Vector3(0.49f, 0.29f, 0.15f), brown, Vector3.zero, 0.3f, 0.25f, false);
            PrimitiveBuilder.Blob(pack, "PackPocket", new Vector3(0f, -0.12f, -0.19f),
                new Vector3(0.35f, 0.31f, 0.13f), cream, Vector3.zero, 0.3f, 0.25f, false);
            PrimitiveBuilder.Star(pack, "PackStar", new Vector3(0f, -0.12f, -0.24f), 0.20f,
                Gold(DesignSystem.PremiumGold, 0.5f), new Vector3(0f, 180f, 0f), false);
            PrimitiveBuilder.Cylinder(pack, "Bedroll", new Vector3(0f, 0.42f, 0f),
                0.13f, 0.58f, Fabric(pal.Secondary), new Vector3(0f, 0f, 90f));
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Torus(pack, "BedrollStrap", new Vector3(side * 0.18f, 0.42f, 0f),
                    0.132f, 0.022f, brown, new Vector3(0f, 90f, 0f), false);
                PrimitiveBuilder.Ribbon(rig.Hips, side < 0 ? "PackStrapL" : "PackStrapR",
                    new[]
                    {
                        new Vector3(side * 0.20f, 0.54f, -0.30f),
                        new Vector3(side * 0.26f, 0.56f, -0.02f),
                        new Vector3(side * 0.23f, 0.38f, 0.24f),
                        new Vector3(side * 0.20f, 0.14f, 0.27f)
                    },
                    0.085f, 0.030f, brown, Vector3.right, false);
            }
            PrimitiveBuilder.Cylinder(pack, "MapTube", new Vector3(0.31f, -0.02f, -0.05f),
                0.055f, 0.44f, cream, new Vector3(0f, 0f, 8f));
            Transform lantern = PrimitiveBuilder.Group(pack, "Lantern",
                new Vector3(-0.34f, 0.16f, -0.08f));
            PrimitiveBuilder.Cylinder(lantern, "LanternTop", new Vector3(0f, -0.06f, 0f),
                0.075f, 0.05f, brown);
            PrimitiveBuilder.Cylinder(lantern, "LanternGlass", new Vector3(0f, -0.17f, 0f),
                0.062f, 0.15f, Glow(Hex(0xFFD93D), 1.7f));
            PrimitiveBuilder.Cylinder(lantern, "LanternBase", new Vector3(0f, -0.27f, 0f),
                0.07f, 0.04f, brown);
            PrimitiveBuilder.Torus(lantern, "LanternHandle", new Vector3(0f, 0.0f, 0f),
                0.055f, 0.014f, brown, Vector3.zero, false);
            // --- Dos V3 : poches arrière du short safari cousues, sangles
            // verticales + boucles dorées sur le rabat du sac, embouts du
            // tapis roulé (spirale crème/cuir) lisibles de dos.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.RoundedBox(rig.Hips, "ShortsBackPocket",
                    new Vector3(side * 0.175f, -0.14f, -0.285f),
                    new Vector3(0.19f, 0.18f, 0.035f), 0.035f,
                    Fabric(Hex(0x9A7F52)), new Vector3(0f, side * -10f, 0f), false);
                PrimitiveBuilder.StitchLine(rig.Hips, "ShortsPocketStitch",
                    new Vector3(side * 0.10f, -0.065f, -0.305f),
                    new Vector3(side * 0.25f, -0.065f, -0.295f),
                    Fabric(Hex(0xD9B36A)), 4, 0.013f);
                PrimitiveBuilder.RoundedBox(pack, "PackFlapStrap",
                    new Vector3(side * 0.14f, 0.10f, -0.205f),
                    new Vector3(0.055f, 0.42f, 0.025f), 0.010f, brown,
                    Vector3.zero, false);
                PrimitiveBuilder.RoundedBox(pack, "PackFlapBuckle",
                    new Vector3(side * 0.14f, -0.02f, -0.225f),
                    new Vector3(0.085f, 0.075f, 0.03f), 0.012f,
                    Gold(DesignSystem.PremiumGold, 0.45f), Vector3.zero, false);
                PrimitiveBuilder.Disc(pack, "BedrollEnd",
                    new Vector3(side * 0.295f, 0.42f, 0f), 0.118f, 0.025f,
                    cream, new Vector3(0f, 0f, 90f));
                PrimitiveBuilder.Torus(pack, "BedrollSpiral",
                    new Vector3(side * 0.31f, 0.42f, 0f), 0.062f, 0.018f,
                    Fabric(pal.Secondary), new Vector3(0f, 90f, 0f), false);
            }
        }

        // ---------- AMIRA : championne rousse, orange/turquoise/doré ----------
        // Silhouette de dos : chevelure rousse volumineuse + queue de cheval,
        // sac slim turquoise étoile dorée, bottes lacées.
        private static void DecorateAmira(Rig rig, Palette pal)
        {
            Material hair = HairM(pal.Hair);
            Material hairShade = HairM(Hex(0xC2521B));
            Material gold = Gold(pal.Accent, 0.4f);

            // Chevelure rousse volumineuse : masse, pointes, mèches avant.
            PrimitiveBuilder.Blob(rig.Head, "HairBack", new Vector3(0f, 0.12f, -0.15f),
                new Vector3(0.80f, 0.80f, 0.64f), hair, Vector3.zero, 0.12f, 0.20f);
            PrimitiveBuilder.Blob(rig.Head, "HairTop", new Vector3(0f, 0.43f, -0.05f),
                new Vector3(0.60f, 0.30f, 0.50f), hair, new Vector3(0f, 0f, 5f), 0.28f, 0f);
            float[] spikeX = { -0.26f, -0.13f, 0f, 0.13f, 0.26f };
            for (int i = 0; i < spikeX.Length; i++)
            {
                PrimitiveBuilder.Teardrop(rig.Head, "HairSpike",
                    new Vector3(spikeX[i], 0.36f - Mathf.Abs(spikeX[i]) * 0.22f,
                        -0.10f - Mathf.Abs(spikeX[i]) * 0.30f),
                    new Vector3(0.18f, 0.34f, 0.18f), i % 2 == 0 ? hair : hairShade,
                    new Vector3(-26f, 0f, spikeX[i] * -55f));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Teardrop(rig.Head, "HairSide",
                    new Vector3(side * 0.30f, -0.02f, 0.06f),
                    new Vector3(0.16f, 0.44f, 0.19f), hair,
                    new Vector3(180f, 0f, side * 12f));
                PrimitiveBuilder.Teardrop(rig.Head, "HairFront",
                    new Vector3(side * 0.29f, 0.27f, 0.10f),
                    new Vector3(0.12f, 0.22f, 0.11f), hairShade,
                    new Vector3(168f, 0f, side * 40f));
            }
            // Queue de cheval haute (nœud HairTail) + anneau doré.
            Transform tail = PrimitiveBuilder.Group(rig.Head, "HairTail",
                new Vector3(0f, 0.36f, -0.22f));
            PrimitiveBuilder.Tube(tail, "Ponytail",
                new[]
                {
                    new Vector3(0f, 0f, 0f), new Vector3(0.03f, -0.22f, -0.14f),
                    new Vector3(-0.02f, -0.46f, -0.22f), new Vector3(0.04f, -0.66f, -0.26f)
                },
                0.135f, 0.052f, hair, 12);
            PrimitiveBuilder.Teardrop(tail, "PonytailTip", new Vector3(0.04f, -0.70f, -0.26f),
                new Vector3(0.17f, 0.28f, 0.16f), hairShade, new Vector3(180f, 0f, -6f));
            PrimitiveBuilder.Torus(tail, "HairRing", Vector3.zero, 0.095f, 0.034f,
                gold, new Vector3(35f, 0f, 0f), false);
            // Reflets cuivrés dans la chevelure et la queue de cheval.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Tube(rig.Head, "HairShine",
                    new[]
                    {
                        new Vector3(side * 0.16f, 0.42f, -0.10f),
                        new Vector3(side * 0.30f, 0.24f, -0.16f),
                        new Vector3(side * 0.33f, 0.02f, -0.12f)
                    },
                    0.030f, 0.020f, HairM(Lighten(pal.Hair, 0.42f)), 8, false);
            }
            PrimitiveBuilder.Tube(tail, "PonytailShine",
                new[]
                {
                    new Vector3(0.05f, -0.04f, -0.06f), new Vector3(0.08f, -0.28f, -0.16f),
                    new Vector3(0.03f, -0.52f, -0.22f)
                },
                0.028f, 0.016f, HairM(Lighten(pal.Hair, 0.42f)), 8, false);
            // Lunettes vertes/dorées sur la tête (fiche championne).
            AddForeheadGoggles(rig.Head, Hex(0x1F9D66), Hex(0xFFD93D), 0.46f, 0.16f, -27f);

            // Combinaison : gilet turquoise, zip doré, emblème étoile, numéro.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Blob(rig.Hips, "VestPanel",
                    new Vector3(side * 0.23f, 0.20f, 0.185f),
                    new Vector3(0.24f, 0.48f, 0.17f), Fabric(pal.Secondary),
                    new Vector3(-4f, side * -23f, side * 3f), 0.30f, 0.20f, false);
                PrimitiveBuilder.Torus(side < 0 ? rig.ArmL : rig.ArmR, "Armband",
                    new Vector3(0f, -0.16f, 0f), 0.115f, 0.032f, gold,
                    new Vector3(90f, 0f, 0f), false);
                // Genouillère dorée.
                PrimitiveBuilder.Blob(side < 0 ? rig.ShinL : rig.ShinR, "KneePad",
                    new Vector3(0f, 0.02f, 0.10f), new Vector3(0.17f, 0.17f, 0.10f),
                    gold, Vector3.zero, 0.1f, 0.1f, false);
            }
            PrimitiveBuilder.Tube(rig.Hips, "Zip",
                new[]
                {
                    new Vector3(0f, 0.36f, 0.26f), new Vector3(0f, 0.20f, 0.285f),
                    new Vector3(0f, 0.04f, 0.285f)
                },
                0.023f, 0.023f, gold, 8, false);
            PrimitiveBuilder.Star(rig.Hips, "ChestEmblem", new Vector3(0f, 0.29f, 0.29f),
                0.14f, Gold(pal.Accent, 0.65f), Vector3.zero, false);
            // Bandes racing turquoise le long des jambes + manchettes de
            // gants dorées : la championne se lit en mouvement, de dos.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Tube(side < 0 ? rig.ShinL : rig.ShinR, "LegStripe",
                    new[]
                    {
                        new Vector3(side * 0.105f, -0.02f, -0.03f),
                        new Vector3(side * 0.115f, -0.18f, -0.03f),
                        new Vector3(side * 0.110f, -0.32f, -0.02f)
                    },
                    0.024f, 0.024f, Fabric(pal.Secondary), 8, false);
                PrimitiveBuilder.Torus(side < 0 ? rig.ForearmL : rig.ForearmR, "GloveCuff",
                    new Vector3(0f, -0.28f, 0f), 0.096f, 0.030f, gold,
                    new Vector3(90f, 0f, 0f), false);
            }
            AddBelt(rig.Hips, Hex(0x5C3D24), pal.Accent, 1.00f);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Blob(rig.Hips, "BeltPouch",
                    new Vector3(side * 0.32f, -0.05f, 0.08f),
                    new Vector3(0.18f, 0.22f, 0.15f), Fabric(pal.Secondary),
                    new Vector3(0f, side * -18f, 0f), 0.25f, 0.2f);
                PrimitiveBuilder.Sphere(rig.Hips, "PouchClasp",
                    new Vector3(side * 0.345f, 0.01f, 0.135f), 0.045f, gold,
                    Vector3.zero, false);
            }
            // Écharpe courte turquoise dans le dos (nœud Scarf).
            // Même correction que Niko : pivot au milieu des racines,
            // chaque pan pivoté à sa racine (repos inchangé).
            Transform scarf = PrimitiveBuilder.Group(rig.Hips, "Scarf",
                new Vector3(0.015f, 0.51f, -0.235f));
            Transform scarfTailA = PrimitiveBuilder.Group(scarf, "ScarfTailA",
                new Vector3(-0.075f, 0.01f, -0.005f));
            PrimitiveBuilder.Ribbon(scarfTailA, "ScarfTailAMesh",
                new[]
                {
                    new Vector3(0f, 0f, 0f), new Vector3(0.03f, -0.26f, -0.16f),
                    new Vector3(-0.02f, -0.48f, -0.28f)
                },
                0.19f, 0.045f, Knit(pal.Secondary));
            PrimitiveBuilder.Star(scarfTailA, "ScarfStar", new Vector3(-0.01f, -0.40f, -0.30f),
                0.13f, Gold(pal.Accent, 0.55f), new Vector3(0f, 180f, 0f), false);
            Transform scarfTailB = PrimitiveBuilder.Group(scarf, "ScarfTailB",
                new Vector3(0.075f, -0.01f, 0.005f));
            PrimitiveBuilder.Ribbon(scarfTailB, "ScarfTailBMesh",
                new[]
                {
                    new Vector3(0f, 0f, 0f), new Vector3(0.04f, -0.20f, -0.14f),
                    new Vector3(-0.01f, -0.36f, -0.24f)
                },
                0.15f, 0.042f, Fabric(pal.Primary));

            // Sac slim turquoise + étoile dorée + gourde (vue caméra).
            Transform pack = PrimitiveBuilder.Group(rig.Hips, "Backpack",
                new Vector3(0f, 0.30f, -0.36f));
            PrimitiveBuilder.Blob(pack, "SlimPack", Vector3.zero,
                new Vector3(0.48f, 0.60f, 0.27f), Fabric(pal.Secondary),
                Vector3.zero, 0.30f, 0.18f);
            PrimitiveBuilder.RoundedBox(pack, "PackStripe", new Vector3(0f, 0.16f, -0.11f),
                new Vector3(0.45f, 0.09f, 0.03f), 0.012f, Fabric(pal.Primary),
                Vector3.zero, false);
            PrimitiveBuilder.Star(pack, "PackStar", new Vector3(0f, -0.06f, -0.125f), 0.28f,
                Gold(pal.Accent, 0.6f), new Vector3(0f, 180f, 0f), false);
            // Pas de numéro TextMesh : le shader de police ignore le
            // depth-test et le chiffre traversait la tête de face
            // (vérifié sur capture showcase Amira).
            PrimitiveBuilder.Cylinder(pack, "Bottle", new Vector3(0.27f, -0.06f, 0f),
                0.062f, 0.26f, Glow(DesignSystem.ElectricCyan, 0.45f));
            PrimitiveBuilder.Cylinder(pack, "BottleCap", new Vector3(0.27f, 0.10f, 0f),
                0.04f, 0.06f, gold);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Ribbon(rig.Hips, side < 0 ? "PackStrapL" : "PackStrapR",
                    new[]
                    {
                        new Vector3(side * 0.17f, 0.54f, -0.29f),
                        new Vector3(side * 0.23f, 0.55f, 0.0f),
                        new Vector3(side * 0.21f, 0.37f, 0.24f)
                    },
                    0.075f, 0.028f, Fabric(pal.Primary), Vector3.right, false);
            }

            // --- Dos V3 : mèches cuivrées sculptées sur toute la chevelure
            // arrière (la masse rousse n'est plus un casque plat), pointes
            // basses qui retombent sur le sac, chevrons dorés racing sous
            // l'étoile du sac slim.
            float[] strandX = { -0.22f, -0.11f, 0f, 0.11f, 0.22f };
            for (int i = 0; i < strandX.Length; i++)
            {
                float sx = strandX[i];
                PrimitiveBuilder.Tube(rig.Head, "HairBackStrand",
                    new[]
                    {
                        new Vector3(sx * 0.7f, 0.40f, -0.30f),
                        new Vector3(sx, 0.12f, -0.42f),
                        new Vector3(sx * 1.08f, -0.18f, -0.40f)
                    },
                    0.032f, 0.020f,
                    HairM(Lighten(pal.Hair, i % 2 == 0 ? 0.38f : 0.12f)), 8, false);
                PrimitiveBuilder.Teardrop(rig.Head, "HairBackTip",
                    new Vector3(sx * 1.08f, -0.30f, -0.34f),
                    new Vector3(0.13f, 0.26f, 0.13f),
                    i % 2 == 0 ? hair : hairShade,
                    new Vector3(180f, 0f, sx * -30f));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.RoundedBox(pack, "PackChevron",
                    new Vector3(side * 0.105f, -0.235f, -0.115f),
                    new Vector3(0.20f, 0.045f, 0.025f), 0.010f, gold,
                    new Vector3(0f, 0f, side * 26f), false);
            }
        }

        // ---------- ELARUSH : pièces communes du design validé ----------
        // Planches 4 positions validées par Mustapha (face/profil/dos/saut) :
        // hoodie manches courtes zippé poche kangourou, cordons orange,
        // bandeau étoilé, sac à poche avant, short ourlet, baskets chevron.
        // Chaque héros garde coiffure, proportions et couleurs propres.

        /// <summary>Bandeau signature : cyan à flocons blancs + étoile rose
        /// (Elaphe), bleu uni + étoile orange (Arsalan). Front/sourcils
        /// dégagés. Nœud "Hat" : remplaçable par le vestiaire.</summary>
        private static void AddStarHeadband(Rig rig, Color bandColor,
            Color starColor, float tiltZ, bool snowflakes)
        {
            Transform band = PrimitiveBuilder.Group(rig.Head, "Hat",
                new Vector3(0f, 0.302f, 0.005f), new Vector3(-9f, 0f, tiltZ));
            Material bandMat = MaterialLibrary.GetSurface(bandColor, 0.45f);
            // Bandeau affiné et remonté : il mangeait les sourcils (5.0.0).
            PrimitiveBuilder.Torus(band, "Headband", Vector3.zero, 0.322f, 0.054f,
                bandMat, new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Torus(band, "HeadbandEdge", new Vector3(0f, -0.042f, 0f),
                0.322f, 0.016f, Fabric(Darken(bandColor, 0.72f)),
                new Vector3(90f, 0f, 0f), false);
            // Étoile signature côté gauche du front (planches validées).
            PrimitiveBuilder.Star(band, "HeadbandStar",
                new Vector3(-0.190f, 0.038f, 0.258f), 0.100f,
                Glow(starColor, 0.75f), new Vector3(0f, -34f, 12f), false);
            if (snowflakes)
            {
                // Flocons blancs du bandeau d'Elaphe : front, côté, dos.
                Material flake = Glow(Color.white, 0.55f);
                PrimitiveBuilder.Snowflake(band, "HeadbandFlake",
                    new Vector3(0.135f, 0.040f, 0.295f), 0.105f, flake,
                    new Vector3(0f, 24f, 0f), false);
                PrimitiveBuilder.Snowflake(band, "HeadbandFlake",
                    new Vector3(0.285f, 0.010f, 0.150f), 0.085f, flake,
                    new Vector3(0f, 62f, 0f), false);
                PrimitiveBuilder.Snowflake(band, "HeadbandFlakeBack",
                    new Vector3(-0.10f, 0.030f, -0.330f), 0.095f, flake,
                    new Vector3(0f, 180f, 0f), false);
                PrimitiveBuilder.Star(band, "HeadbandSparkle",
                    new Vector3(0.020f, 0.055f, 0.345f), 0.038f,
                    Glow(Hex(0xFFD1E8), 0.7f), Vector3.zero, false);
            }
        }

        /// <summary>Hoodie manches courtes des planches : épaules/bordures
        /// colorées (rose Elaphe / orange Arsalan), capuche retombée dans le
        /// dos (turquoise Elaphe / orange Arsalan, visible aussi autour du
        /// cou de face), zip, cordons orange à perles, poche kangourou
        /// cousue, ourlet bas ton sur ton, bracelets (magenta épais Elaphe /
        /// doubles bleus Arsalan).</summary>
        private static void AddLogoHoodie(Rig rig, Palette pal, Color trim,
            Color hoodColor, Color wristband, bool doubleWristband,
            float torsoScaleX, float shoulderX)
        {
            // Capuche dans le dos, au-dessus du sac + col qui la prolonge
            // autour du cou (l'orange d'Arsalan se voit de face et de dos).
            PrimitiveBuilder.Blob(rig.Hips, "Hood", new Vector3(0f, 0.52f, -0.24f),
                new Vector3(0.53f, 0.40f, 0.28f),
                MaterialLibrary.GetSurface(hoodColor, 0.42f),
                new Vector3(18f, 0f, 0f), 0.15f, 0.05f);
            PrimitiveBuilder.Blob(rig.Hips, "HoodInner", new Vector3(0f, 0.545f, -0.305f),
                new Vector3(0.34f, 0.26f, 0.10f),
                Fabric(Darken(hoodColor, 0.70f)), new Vector3(18f, 0f, 0f),
                0f, 0f, false);
            GameObject hoodRim = PrimitiveBuilder.Torus(rig.Hips, "HoodRim",
                new Vector3(0f, 0.545f, -0.325f), 0.185f, 0.042f,
                Fabric(Darken(hoodColor, 0.88f)), new Vector3(18f, 0f, 0f), false);
            hoodRim.transform.localScale = new Vector3(1.28f, 1f, 1f);
            // Col abaissé/élargi : à 0,505 il était avalé par les
            // trapèzes, l'orange d'Arsalan invisible de face (5.0.0).
            PrimitiveBuilder.Torus(rig.Hips, "HoodieCollar",
                new Vector3(0f, 0.462f, 0.030f), 0.212f, 0.056f,
                MaterialLibrary.GetSurface(hoodColor, 0.42f),
                new Vector3(90f, 0f, 0f), false);
            // Épaules colorées des planches : panneau sur l'épaule + bande
            // le long du dessus de la manche courte jusqu'à l'ourlet.
            for (int side = -1; side <= 1; side += 2)
            {
                Transform arm = side < 0 ? rig.ArmL : rig.ArmR;
                // Panneau d'épaule enfant du BRAS (avant : enfant Hips,
                // il restait sur le torse pendant que l'épaule/manche
                // tournait — séparation visible bras levés/course).
                // Coordonnées compensées : repos identique.
                PrimitiveBuilder.Blob(arm, "ShoulderPanel",
                    new Vector3(side * (0.30f - shoulderX), 0.045f, 0f),
                    new Vector3(0.28f, 0.16f, 0.34f), Fabric(trim),
                    new Vector3(0f, 0f, side * -16f), 0.35f, 0.2f, false);
                PrimitiveBuilder.Tube(arm, "SleeveTopStripe",
                    new[]
                    {
                        new Vector3(side * 0.075f, 0.055f, 0f),
                        new Vector3(side * 0.098f, -0.12f, 0f),
                        new Vector3(side * 0.092f, -0.25f, 0f)
                    },
                    0.030f, 0.028f, Fabric(trim), 8, false);
            }
            // Zip central ton sur ton + tirette orange.
            PrimitiveBuilder.Tube(rig.Hips, "Zip",
                new[]
                {
                    new Vector3(0f, 0.44f, 0.245f), new Vector3(0f, 0.26f, 0.288f),
                    new Vector3(0f, 0.08f, 0.288f), new Vector3(0f, -0.04f, 0.262f)
                },
                0.018f, 0.018f, Fabric(Darken(pal.Primary, 0.66f)), 8, false);
            PrimitiveBuilder.RoundedBox(rig.Hips, "ZipPull",
                new Vector3(0f, 0.318f, 0.282f), // sous le menton (était à hauteur de bouche)
                new Vector3(0.035f, 0.065f, 0.020f), 0.008f,
                Fabric(Hex(0xF97316)), Vector3.zero, false);
            // Cordons orange à perles (planches : 2 perles par cordon).
            for (int side = -1; side <= 1; side += 2)
            {
                // Cordons abaissés sous le menton : départ à 0,465 =
                // hauteur de bouche, effet « langue » sur les captures.
                PrimitiveBuilder.Tube(rig.Hips, "Drawstring",
                    new[]
                    {
                        new Vector3(side * 0.095f, 0.355f, 0.252f),
                        new Vector3(side * 0.118f, 0.255f, 0.292f),
                        new Vector3(side * 0.102f, 0.165f, 0.295f)
                    },
                    0.017f, 0.015f, Fabric(Hex(0xF97316)), 8, false);
                PrimitiveBuilder.Sphere(rig.Hips, "DrawstringBead",
                    new Vector3(side * 0.110f, 0.212f, 0.296f), 0.042f,
                    Fabric(Hex(0xE06410)), Vector3.zero, false);
                PrimitiveBuilder.Sphere(rig.Hips, "DrawstringBead",
                    new Vector3(side * 0.102f, 0.148f, 0.298f), 0.046f,
                    Fabric(Hex(0xF97316)), Vector3.zero, false);
                // Bracelets : magenta épais (Elaphe) / doubles bleus (Arsalan).
                Transform forearm = side < 0 ? rig.ForearmL : rig.ForearmR;
                if (doubleWristband)
                {
                    PrimitiveBuilder.Torus(forearm, "Wristband",
                        new Vector3(0f, -0.195f, 0f), 0.080f, 0.027f,
                        Fabric(wristband), new Vector3(90f, 0f, 0f), false);
                    PrimitiveBuilder.Torus(forearm, "Wristband2",
                        new Vector3(0f, -0.262f, 0f), 0.080f, 0.027f,
                        Fabric(wristband), new Vector3(90f, 0f, 0f), false);
                }
                else
                {
                    PrimitiveBuilder.Torus(forearm, "Wristband",
                        new Vector3(0f, -0.230f, 0f), 0.082f, 0.046f,
                        Fabric(wristband), new Vector3(90f, 0f, 0f), false);
                }
            }
            // Poche kangourou ton sur ton, ouvertures obliques cousues.
            PrimitiveBuilder.Blob(rig.Hips, "KangarooPocket",
                new Vector3(0f, 0.055f, 0.235f),
                new Vector3(0.39f, 0.25f, 0.15f),
                MaterialLibrary.GetSurface(pal.Primary, 0.42f),
                new Vector3(-6f, 0f, 0f), 0.35f, 0.25f, false);
            for (int side = -1; side <= 1; side += 2)
                PrimitiveBuilder.Tube(rig.Hips, "PocketOpening",
                    new[]
                    {
                        new Vector3(side * 0.175f, 0.125f, 0.272f),
                        new Vector3(side * 0.105f, 0.015f, 0.292f)
                    },
                    0.015f, 0.015f, Fabric(Darken(pal.Primary, 0.68f)), 8, false);
            PrimitiveBuilder.StitchLine(rig.Hips, "PocketStitch",
                new Vector3(-0.16f, -0.045f, 0.288f),
                new Vector3(0.16f, -0.045f, 0.288f),
                Fabric(Darken(pal.Primary, 0.68f)), 7, 0.013f);
            // Ourlet bas côtelé ton sur ton (planches : pas d'ourlet coloré).
            // Ourlet à la taille (torse raccourci) : le short rose/bleu
            // commence juste dessous, comme sur les planches.
            Vector2[] hemProfile =
            {
                new Vector2(0.320f, -0.105f), new Vector2(0.350f, -0.065f),
                new Vector2(0.350f, -0.005f), new Vector2(0.332f, 0.035f)
            };
            PrimitiveBuilder.Lathe(rig.Hips, "HoodieHem", Vector3.zero, hemProfile,
                MaterialLibrary.GetSurface(pal.Shirt, 0.42f),
                Vector3.zero, 28, true, new Vector3(torsoScaleX, 1f, 0.79f));
        }

        /// <summary>Sac à dos des planches, pensé pour la caméra de course :
        /// corps uni bien visible au dos, grande poche avant rectangulaire à
        /// zip (orange Arsalan), poignée, poches latérales, bretelles sur la
        /// poitrine. Nœud "Backpack" : follow-through ressort.</summary>
        private static void AddLogoBackpack(Rig rig, Color main, Color pocket,
            Color zipColor)
        {
            Transform pack = PrimitiveBuilder.Group(rig.Hips, "Backpack",
                new Vector3(0f, 0.23f, -0.365f));
            PrimitiveBuilder.Blob(pack, "PackBody", Vector3.zero,
                new Vector3(0.54f, 0.64f, 0.31f), Fabric(main),
                Vector3.zero, 0.30f, 0.16f);
            // Poche avant bombée (signature dos des planches, en volume
            // coussiné plutôt qu'en dalle).
            PrimitiveBuilder.Blob(pack, "PackPocket",
                new Vector3(0f, -0.125f, -0.150f),
                new Vector3(0.38f, 0.32f, 0.14f), Fabric(pocket),
                Vector3.zero, 0.32f, 0.25f, false);
            PrimitiveBuilder.Tube(pack, "PackPocketZip",
                new[]
                {
                    new Vector3(-0.155f, 0.005f, -0.182f),
                    new Vector3(0f, 0.012f, -0.188f),
                    new Vector3(0.155f, 0.005f, -0.182f)
                },
                0.015f, 0.015f, Fabric(zipColor), 8, false);
            PrimitiveBuilder.RoundedBox(pack, "PackZipPull",
                new Vector3(-0.145f, -0.035f, -0.188f),
                new Vector3(0.032f, 0.060f, 0.018f), 0.008f,
                Fabric(zipColor), Vector3.zero, false);
            PrimitiveBuilder.StitchLine(pack, "PackPocketStitch",
                new Vector3(-0.155f, -0.255f, -0.180f),
                new Vector3(0.155f, -0.255f, -0.180f),
                Fabric(Darken(main, 0.78f)), 7, 0.013f);
            PrimitiveBuilder.Blob(pack, "PackBottomTrim",
                new Vector3(0f, -0.290f, -0.055f),
                new Vector3(0.48f, 0.10f, 0.22f), Fabric(pocket),
                Vector3.zero, 0.3f, 0.3f, false);
            PrimitiveBuilder.Torus(pack, "PackHandle",
                new Vector3(0f, 0.325f, -0.02f), 0.105f, 0.028f,
                Fabric(main), Vector3.zero, false);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Blob(pack, "PackSidePocket",
                    new Vector3(side * 0.28f, -0.12f, 0f),
                    new Vector3(0.13f, 0.27f, 0.19f), Fabric(pocket),
                    Vector3.zero, 0.3f, 0.25f);
                PrimitiveBuilder.Ribbon(rig.Hips, side < 0 ? "PackStrapL" : "PackStrapR",
                    new[]
                    {
                        new Vector3(side * 0.17f, 0.52f, -0.30f),
                        new Vector3(side * 0.24f, 0.54f, 0.0f),
                        new Vector3(side * 0.21f, 0.35f, 0.235f)
                    },
                    0.085f, 0.030f, Fabric(main), Vector3.right, false);
                PrimitiveBuilder.RoundedBox(rig.Hips, "StrapBuckle",
                    new Vector3(side * 0.21f, 0.325f, 0.262f),
                    new Vector3(0.075f, 0.055f, 0.025f), 0.010f,
                    Fabric(Darken(main, 0.78f)),
                    new Vector3(0f, side * -14f, 0f), false);
            }
        }

        /// <summary>Short ourlet des planches : poches avant, fine bande
        /// latérale, basket à chevron orange + languette orange.</summary>
        private static void AddLogoShorts(Rig rig, Palette pal, Color stripe)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Blob(rig.Hips, "ShortsPocket",
                    new Vector3(side * 0.19f, -0.135f, 0.185f),
                    new Vector3(0.175f, 0.155f, 0.09f),
                    Fabric(Darken(pal.Pants, 0.88f)),
                    new Vector3(0f, side * -20f, 0f), 0.3f, 0.25f, false);
                Transform leg = side < 0 ? rig.LegL : rig.LegR;
                PrimitiveBuilder.Tube(leg, "ShortsSideStripe",
                    new[]
                    {
                        new Vector3(side * 0.122f, -0.02f, 0f),
                        new Vector3(side * 0.128f, -0.11f, 0f),
                        new Vector3(side * 0.122f, -0.19f, 0f)
                    },
                    0.016f, 0.016f, Fabric(stripe), 8, false);
                Transform shin = side < 0 ? rig.ShinL : rig.ShinR;
                // Chevron orange latéral de la basket (planches).
                PrimitiveBuilder.RoundedBox(shin, "ShoeChevronA",
                    new Vector3(side * 0.108f, -0.280f, 0.080f),
                    new Vector3(0.018f, 0.046f, 0.145f), 0.008f,
                    Fabric(Hex(0xF97316)), new Vector3(27f, 0f, 0f), false);
                PrimitiveBuilder.RoundedBox(shin, "ShoeChevronB",
                    new Vector3(side * 0.108f, -0.335f, 0.080f),
                    new Vector3(0.018f, 0.046f, 0.145f), 0.008f,
                    Fabric(Hex(0xF97316)), new Vector3(-27f, 0f, 0f), false);
                PrimitiveBuilder.RoundedBox(shin, "ShoeTongueAccent",
                    new Vector3(0f, -0.228f, 0.095f),
                    new Vector3(0.10f, 0.038f, 0.12f), 0.014f,
                    Fabric(Hex(0xF97316)), new Vector3(-18f, 0f, 0f), false);
                PrimitiveBuilder.RoundedBox(shin, "ShoeHeelTab",
                    new Vector3(0f, -0.242f, -0.128f),
                    new Vector3(0.09f, 0.10f, 0.03f), 0.012f,
                    Fabric(Hex(0xF97316)), Vector3.zero, false);
            }
        }

        // ---------- ELAPHE : héroïne TOP premium du logo ELARUSH ----------
        // Planche validée — silhouette de dos : queue de cheval brune haute
        // centrée qui retombe dans le dos (HairTail), bandeau cyan à flocons
        // étoile rose, capuche turquoise, sac rose à poche avant.
        private static void DecorateElaphe(Rig rig, Palette pal)
        {
            Material hair = HairM(pal.Hair);
            Material hairShade = HairM(Darken(pal.Hair, 0.72f));
            Material hairShine = HairM(Lighten(pal.Hair, 0.38f));
            Color pink = Hex(0xF04E8C);

            // Chevelure brune : masse arrière, dessus balayé, frange en
            // mèches sous le bandeau (sourcils/yeux libres), mèches latérales
            // qui encadrent le visage sans le couvrir.
            PrimitiveBuilder.Blob(rig.Head, "HairBack", new Vector3(0f, 0.17f, -0.14f),
                new Vector3(0.76f, 0.74f, 0.62f), hair, Vector3.zero, 0.14f, 0.12f);
            PrimitiveBuilder.Blob(rig.Head, "HairTop", new Vector3(-0.06f, 0.42f, -0.02f),
                new Vector3(0.58f, 0.30f, 0.48f), hair, new Vector3(0f, 0f, 8f), 0.25f, 0f);
            // Mèche balayée sur le front sous le bandeau (planche :
            // frange douce en vague, front dégagé au centre).
            PrimitiveBuilder.Blob(rig.Head, "FringeSwoop", new Vector3(-0.10f, 0.345f, 0.16f),
                new Vector3(0.42f, 0.15f, 0.22f), hair, new Vector3(16f, 0f, 14f), 0.3f, 0.25f);
            // Front dégagé sous le bandeau (planche) : deux petites mèches
            // latérales seulement, pas de frange pleine.
            for (int side = -1; side <= 1; side += 2)
                PrimitiveBuilder.Teardrop(rig.Head, "FringeSide",
                    new Vector3(side * 0.235f, 0.285f, 0.195f),
                    new Vector3(0.15f, 0.20f, 0.12f), hairShade,
                    new Vector3(172f, 0f, side * -28f));
            for (int side = -1; side <= 1; side += 2)
            {
                // Mèche latérale fine devant l'oreille (oreille visible).
                PrimitiveBuilder.Teardrop(rig.Head, "HairSide",
                    new Vector3(side * 0.305f, -0.02f, 0.10f),
                    new Vector3(0.135f, 0.40f, 0.17f), hair,
                    new Vector3(180f, 0f, side * 8f));
                PrimitiveBuilder.Tube(rig.Head, "HairShine",
                    new[]
                    {
                        new Vector3(side * 0.14f, 0.44f, -0.08f),
                        new Vector3(side * 0.28f, 0.26f, -0.14f),
                        new Vector3(side * 0.31f, 0.04f, -0.10f)
                    },
                    0.036f, 0.022f, hairShine, 8, false);
            }
            // Mèches sculptées au dos de la chevelure (vue caméra).
            float[] strandX = { -0.22f, -0.11f, 0f, 0.11f, 0.22f };
            for (int i = 0; i < strandX.Length; i++)
            {
                float sx = strandX[i];
                PrimitiveBuilder.Tube(rig.Head, "HairBackStrand",
                    new[]
                    {
                        new Vector3(sx * 0.7f, 0.42f, -0.30f),
                        new Vector3(sx, 0.14f, -0.43f),
                        new Vector3(sx * 1.08f, -0.16f, -0.41f)
                    },
                    0.038f, 0.024f, i % 2 == 0 ? hairShine : hairShade, 8, false);
                PrimitiveBuilder.Teardrop(rig.Head, "HairBackTip",
                    new Vector3(sx * 1.08f, -0.27f, -0.35f),
                    new Vector3(0.12f, 0.24f, 0.12f),
                    i % 2 == 0 ? hair : hairShade,
                    new Vector3(180f, 0f, sx * -30f));
            }
            // Queue de cheval haute de la planche : grande masse qui monte
            // au-dessus de la tête, bascule sur le côté (+X, côté gauche de
            // l'écran de face) puis retombe dans le dos jusqu'au sac.
            // Captures 4.0.2 : centrée derrière la chevelure, elle ne
            // lisait que comme un petit chignon — décalée et épaissie ici
            // pour dépasser la silhouette de face et de profil. Sommet
            // inchangé (~0,86 au-dessus du pivot tête) : portrait intact.
            // En course le ressort HairTail la projette en arrière.
            Transform tail = PrimitiveBuilder.Group(rig.Head, "HairTail",
                new Vector3(0.10f, 0.46f, -0.12f));
            PrimitiveBuilder.Tube(tail, "Ponytail",
                new[]
                {
                    new Vector3(0f, 0f, 0f), new Vector3(0.12f, 0.18f, -0.03f),
                    new Vector3(0.22f, 0.26f, -0.13f), new Vector3(0.27f, 0.10f, -0.26f),
                    new Vector3(0.24f, -0.18f, -0.36f), new Vector3(0.18f, -0.46f, -0.40f)
                },
                0.195f, 0.088f, hair, 12);
            PrimitiveBuilder.Tube(tail, "PonytailStrand",
                new[]
                {
                    new Vector3(0.10f, -0.02f, -0.06f), new Vector3(0.20f, 0.16f, -0.14f),
                    new Vector3(0.24f, -0.04f, -0.32f), new Vector3(0.19f, -0.36f, -0.40f)
                },
                0.128f, 0.060f, hairShade, 12);
            PrimitiveBuilder.Tube(tail, "PonytailShine",
                new[]
                {
                    new Vector3(0.02f, 0.12f, 0.06f), new Vector3(0.14f, 0.30f, -0.06f),
                    new Vector3(0.20f, 0.10f, -0.22f), new Vector3(0.18f, -0.26f, -0.34f)
                },
                0.034f, 0.019f, hairShine, 8, false);
            PrimitiveBuilder.Teardrop(tail, "PonytailTip",
                new Vector3(0.16f, -0.60f, -0.40f),
                new Vector3(0.28f, 0.46f, 0.24f), hairShade,
                new Vector3(180f, 0f, 8f));
            PrimitiveBuilder.Torus(tail, "HairTie", new Vector3(0.02f, 0.03f, -0.01f),
                0.130f, 0.040f, Fabric(Hex(0x8A4B2A)), new Vector3(30f, 0f, -20f), false);

            AddStarHeadband(rig, Hex(0x14B8D8), pink, -5f, true);
            AddLogoHoodie(rig, pal, pal.Secondary, pal.Primary, Hex(0xD81B7A), false, 0.97f, 0.345f);
            AddLogoBackpack(rig, pal.Pants, Lighten(pal.Pants, 0.10f), Darken(pal.Pants, 0.72f));
            AddLogoShorts(rig, pal, Hex(0xFFD1E8));
        }

        // ---------- ARSALAN : héros TOP premium du logo ELARUSH ----------
        // Planche validée — silhouette de dos : pointes brunes ébouriffées
        // volumineuses, bandeau bleu étoile orange, capuche orange, sac bleu
        // à poche avant zip orange. Aucune queue de cheval.
        private static void DecorateArsalan(Rig rig, Palette pal)
        {
            Material hair = HairM(pal.Hair);
            // Brun moyen de la planche : ombre douce (0,82) — à 0,70 les
            // pointes lisaient noir sur les captures sélection 4.0.2.
            Material hairShade = HairM(Darken(pal.Hair, 0.82f));
            Material hairShine = HairM(Lighten(pal.Hair, 0.34f));
            Color orange = Hex(0xF97316);

            // Chevelure brune ébouriffée : masse arrière + pointes sculptées
            // qui partent dans tous les sens (logo), mèches frontales courtes
            // sous le bandeau, côtés courts au-dessus des oreilles.
            PrimitiveBuilder.Blob(rig.Head, "HairBack", new Vector3(0f, 0.16f, -0.15f),
                new Vector3(0.78f, 0.76f, 0.64f), hair, Vector3.zero, 0.14f, 0.10f);
            PrimitiveBuilder.Blob(rig.Head, "HairTop", new Vector3(0f, 0.42f, -0.05f),
                new Vector3(0.60f, 0.32f, 0.50f), hair, new Vector3(0f, 0f, -5f), 0.3f, 0f);
            // Rangée de pointes arrière (volume dos de la planche).
            float[] backSpikeX = { -0.22f, -0.08f, 0.08f, 0.22f };
            for (int i = 0; i < backSpikeX.Length; i++)
                PrimitiveBuilder.Teardrop(rig.Head, "HairBackSpike",
                    new Vector3(backSpikeX[i], 0.34f, -0.30f),
                    new Vector3(0.19f, 0.38f, 0.19f),
                    i % 2 == 0 ? hairShade : hair,
                    new Vector3(-38f, 0f, backSpikeX[i] * -90f));
            float[] spikeX = { -0.24f, -0.12f, 0.02f, 0.16f, 0.27f };
            float[] spikeY = { 0.38f, 0.46f, 0.50f, 0.46f, 0.36f };
            float[] spikeTilt = { 35f, 18f, -4f, -22f, -42f };
            for (int i = 0; i < spikeX.Length; i++)
                PrimitiveBuilder.Teardrop(rig.Head, "HairSpike",
                    new Vector3(spikeX[i], spikeY[i], -0.05f - Mathf.Abs(spikeX[i]) * 0.18f),
                    new Vector3(0.235f, 0.35f, 0.235f), // moins « couronne », plus masse de cheveux
                    i % 2 == 0 ? hair : hairShade,
                    new Vector3(-14f, 0f, spikeTilt[i]));
            float[] tuftX = { -0.16f, 0.02f, 0.18f };
            for (int i = 0; i < tuftX.Length; i++)
                PrimitiveBuilder.Teardrop(rig.Head, "FringeTuft",
                    new Vector3(tuftX[i], 0.300f, 0.215f),
                    new Vector3(0.19f, 0.26f, 0.15f),
                    i == 1 ? hairShade : hair,
                    new Vector3(170f, 0f, tuftX[i] * -150f));
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Teardrop(rig.Head, "HairSide",
                    new Vector3(side * 0.31f, 0.08f, 0.05f),
                    new Vector3(0.13f, 0.30f, 0.16f), hair,
                    new Vector3(180f, 0f, side * 10f));
                PrimitiveBuilder.Tube(rig.Head, "HairShine",
                    new[]
                    {
                        new Vector3(side * 0.10f, 0.46f, -0.04f),
                        new Vector3(side * 0.24f, 0.32f, -0.10f),
                        new Vector3(side * 0.30f, 0.12f, -0.08f)
                    },
                    0.034f, 0.021f, hairShine, 8, false);
            }
            // Mèches au dos + pointes basses courtes (vue caméra).
            float[] strandX = { -0.20f, -0.10f, 0f, 0.10f, 0.20f };
            for (int i = 0; i < strandX.Length; i++)
            {
                float sx = strandX[i];
                PrimitiveBuilder.Tube(rig.Head, "HairBackStrand",
                    new[]
                    {
                        new Vector3(sx * 0.7f, 0.40f, -0.29f),
                        new Vector3(sx, 0.14f, -0.42f),
                        new Vector3(sx * 1.05f, -0.10f, -0.40f)
                    },
                    0.037f, 0.023f, i % 2 == 0 ? hairShine : hairShade, 8, false);
                PrimitiveBuilder.Teardrop(rig.Head, "HairBackTip",
                    new Vector3(sx * 1.05f, -0.19f, -0.34f),
                    new Vector3(0.11f, 0.20f, 0.11f),
                    i % 2 == 0 ? hair : hairShade,
                    new Vector3(180f, 0f, sx * -35f));
            }
            // Épi rebelle au sommet arrière : nœud HairTail pour le
            // follow-through ressort (il frétille en course/saut).
            Transform cowlick = PrimitiveBuilder.Group(rig.Head, "HairTail",
                new Vector3(-0.05f, 0.48f, -0.16f));
            PrimitiveBuilder.Tube(cowlick, "Cowlick",
                new[]
                {
                    new Vector3(0f, 0f, 0f), new Vector3(-0.06f, 0.12f, -0.10f),
                    new Vector3(-0.02f, 0.20f, -0.22f)
                },
                0.055f, 0.025f, hairShade, 8);

            AddStarHeadband(rig, Hex(0x1293D6), orange, 5f, false);
            AddLogoHoodie(rig, pal, pal.Secondary, orange, Hex(0x1456A0), true, 1.02f, 0.365f);
            AddLogoBackpack(rig, Hex(0x1E7FC4), Hex(0x2B8FD6), orange);
            AddLogoShorts(rig, pal, orange);
        }
    }
}
