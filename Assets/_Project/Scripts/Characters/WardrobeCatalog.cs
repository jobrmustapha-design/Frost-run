using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>Rareté vestiaire V4 (bibliothèque personnages/tenues).
    /// Chaque rareté a une voie d'obtention RÉELLE et vérifiable :
    /// Free = possédée d'office, Premium = incluse Club Frost OU achetable
    /// en étoiles (jamais un paywall simulé), Rare/Legendary = étoiles ou
    /// cadeaux via EconomyManager, Seasonal = achetable pendant la fenêtre
    /// de saison (possédée ensuite pour toujours), Mission = débloquée
    /// quand la mission réelle correspondante est réclamée
    /// (SaveData.MissionsClaimed, ids de MissionManager).</summary>
    public enum WardrobeRarity { Free, Premium, Rare, Legendary, Seasonal, Mission }

    /// <summary>Thèmes de tenues. Chaque thème a une SILHOUETTE 3D propre
    /// (WardrobeGeometry) : aucun thème n'est un simple recoloriage.</summary>
    public enum OutfitTheme
    {
        Classic, Futuristic, Sport, Winter, Christmas, Tropical, Legendary
    }

    /// <summary>Emplacements d'accessoires (un équipé par emplacement).</summary>
    public enum AccessorySlot { Head, Face, Neck, Back }

    /// <summary>Pourquoi un déblocage/équipement est refusé (UI honnête).</summary>
    public enum WardrobeBlock
    {
        None, UnknownItem, AlreadyOwned, NotOwned, SeasonClosed,
        MissionIncomplete, InsufficientFunds, SubscriptionRequired
    }

    /// <summary>Une tenue d'un personnage précis. Id stable persistant :
    /// "outfit:&lt;héros&gt;:&lt;thème&gt;" (ex. "outfit:zia:futuristic").</summary>
    [Serializable]
    public class OutfitDefinition
    {
        public string Id;
        public CharacterId Character;
        public OutfitTheme Theme;
        public WardrobeRarity Rarity;
        public string NameFr;
        public string NameEn;
        public string DescriptionFr;
        public string DescriptionEn;
        /// <summary>Pièces 3D réellement construites (preuve anti-recoloriage,
        /// affichable dans la fiche).</summary>
        public string PiecesFr;
        public string PiecesEn;
        public int PriceStars;
        public int PriceGifts;
        /// <summary>Id MissionManager réel (rareté Mission uniquement).</summary>
        public string MissionId;
        public string MissionLabelFr;
        public string MissionLabelEn;
        /// <summary>Fenêtre de saison inclusive (rareté Seasonal), mois/jour UTC.</summary>
        public int SeasonStartMonth, SeasonStartDay, SeasonEndMonth, SeasonEndDay;
        public Color PrimaryColor;
        public Color SecondaryColor;
        public Color AccentColor;

        public string RarityFr { get { return WardrobeCatalog.RarityLabelFr(Rarity); } }
        public string RarityEn { get { return WardrobeCatalog.RarityLabelEn(Rarity); } }
        public string ThemeFr { get { return WardrobeCatalog.ThemeLabelFr(Theme); } }
        public string ThemeEn { get { return WardrobeCatalog.ThemeLabelEn(Theme); } }
    }

    /// <summary>Un accessoire compatible avec les 5 héros (géométrie
    /// attachée au rig, couleurs adaptées au héros). Id stable :
    /// "acc:&lt;clé&gt;".</summary>
    [Serializable]
    public class AccessoryDefinition
    {
        public string Id;
        public AccessorySlot Slot;
        public WardrobeRarity Rarity;
        public string NameFr;
        public string NameEn;
        public string DescriptionFr;
        public string DescriptionEn;
        public int PriceStars;
        public int PriceGifts;
        public string MissionId;
        public string MissionLabelFr;
        public string MissionLabelEn;
        public int SeasonStartMonth, SeasonStartDay, SeasonEndMonth, SeasonEndDay;
        public Color PrimaryColor;
        public Color AccentColor;

        public string RarityFr { get { return WardrobeCatalog.RarityLabelFr(Rarity); } }
        public string RarityEn { get { return WardrobeCatalog.RarityLabelEn(Rarity); } }
    }

    /// <summary>
    /// Bibliothèque vestiaire V4 : catalogue évolutif (ajouter un thème =
    /// une ligne dans Themes + un builder géométrie ; ajouter un héros =
    /// automatique via CharacterCatalog), état joueur et économie.
    ///
    /// PERSISTANCE via les APIs existantes, sans toucher SaveManager
    /// (hors périmètre) : clés préfixées "v4:" dans SaveData.OwnedSkins
    /// (même pattern que les clés "frost:" de CharacterManager, aucune
    /// collision avec "hero:skin" d'EconomyManager) + SaveManager.Save().
    /// Achats débités par EconomyManager.SpendStars/SpendGifts (prix
    /// affiché == prix débité). Équipement immédiat : le modèle vivant
    /// est reconstruit via CharacterManager.RefreshModel() et tout futur
    /// HeroFactory.Create applique tenue + accessoires effectifs.
    ///
    /// ESSAYAGE : BeginTryOn pose un état de SESSION (jamais persisté,
    /// aucun achat) lu par HeroFactory avant l'équipement sauvegardé ;
    /// EndTryOn restaure l'équipement réel. L'essayage d'une tenue non
    /// possédée est autorisé (c'est son but), l'équipement non.
    /// </summary>
    public static class WardrobeCatalog
    {
        /// <summary>Émis après achat/équipement/favori/essayage (rafraîchir l'UI).</summary>
        public static event Action OnChanged;

        private const string Prefix = "v4:";

        // ---------- gabarits de thèmes (source évolutive) ----------
        private class ThemeTemplate
        {
            public OutfitTheme Theme;
            public WardrobeRarity Rarity;
            public int PriceStars;
            public string NameFr, NameEn, DescFr, DescEn, PiecesFr, PiecesEn;
            public int Primary, Secondary, Accent;
        }

        private static readonly ThemeTemplate[] Themes =
        {
            new ThemeTemplate
            {
                Theme = OutfitTheme.Classic, Rarity = WardrobeRarity.Free, PriceStars = 0,
                NameFr = "Classique", NameEn = "Classic",
                DescFr = "La tenue signature du héros, telle qu'en course.",
                DescEn = "The hero's signature outfit, exactly as raced.",
                PiecesFr = "Tenue signature d'origine du héros",
                PiecesEn = "The hero's original signature outfit",
                Primary = 0x12A5B4, Secondary = 0xD62839, Accent = 0xFFC247,
            },
            new ThemeTemplate
            {
                Theme = OutfitTheme.Sport, Rarity = WardrobeRarity.Rare, PriceStars = 400,
                NameFr = "Sport", NameEn = "Sport",
                DescFr = "Bandeau, dossard et manchettes de champion du sprint.",
                DescEn = "Headband, race bib and sprint champion wristbands.",
                PiecesFr = "Bandeau, dossard numéroté, manchettes, genouillères, mini-sac dorsal",
                PiecesEn = "Headband, numbered bib, wristbands, knee bands, mini back pack",
                Primary = 0xFF4655, Secondary = 0xFFF8EC, Accent = 0x43C8FF,
            },
            new ThemeTemplate
            {
                Theme = OutfitTheme.Winter, Rarity = WardrobeRarity.Rare, PriceStars = 550,
                NameFr = "Hiver polaire", NameEn = "Polar Winter",
                DescFr = "Col de fourrure, cache-oreilles et revers de bottes douillets.",
                DescEn = "Fur collar, earmuffs and cosy boot cuffs.",
                PiecesFr = "Col fourrure, cache-oreilles, écharpe dorsale, revers de bottes, manchettes fourrure",
                PiecesEn = "Fur collar, earmuffs, back scarf tail, boot cuffs, fur wrist cuffs",
                Primary = 0x1D5FA8, Secondary = 0xFFF8EC, Accent = 0xD62839,
            },
            new ThemeTemplate
            {
                Theme = OutfitTheme.Tropical, Rarity = WardrobeRarity.Premium, PriceStars = 600,
                NameFr = "Tropical", NameEn = "Tropical",
                DescFr = "Chapeau de paille, collier de fleurs et chemise ouverte. Inclus Club ELARUSH ou 600 étoiles.",
                DescEn = "Straw hat, flower lei and open shirt. Included with ELARUSH Club or 600 stars.",
                PiecesFr = "Chapeau de paille, collier de fleurs, pans de chemise, bracelets de cheville",
                PiecesEn = "Straw hat, flower lei, open shirt panels, ankle bands",
                Primary = 0xFF7A59, Secondary = 0x14B8A6, Accent = 0xFFD93D,
            },
            new ThemeTemplate
            {
                Theme = OutfitTheme.Christmas, Rarity = WardrobeRarity.Seasonal, PriceStars = 700,
                NameFr = "Noël", NameEn = "Christmas",
                DescFr = "Bonnet de fête, guirlande à grelots et hotte cadeau. En vente du 15 novembre au 6 janvier.",
                DescEn = "Party Santa hat, jingle garland and gift sack. On sale Nov 15 to Jan 6.",
                PiecesFr = "Bonnet à pompon, guirlande à grelots, hotte cadeau dorsale, canne en sucre",
                PiecesEn = "Pompon hat, jingle garland, gift sack on the back, candy cane",
                Primary = 0xC81E2B, Secondary = 0x14532D, Accent = 0xFFC247,
            },
            new ThemeTemplate
            {
                Theme = OutfitTheme.Futuristic, Rarity = WardrobeRarity.Mission, PriceStars = 0,
                NameFr = "Futuriste", NameEn = "Futuristic",
                DescFr = "Armure néon à cœur énergétique, gagnée en mission — pas à vendre.",
                DescEn = "Neon armour with an energy core, earned in a mission — not for sale.",
                PiecesFr = "Visière frontale, cœur énergétique, épaulières angulaires, propulseurs dorsaux, jambières",
                PiecesEn = "Forehead visor, energy core, angular pauldrons, back thrusters, shin guards",
                Primary = 0x232946, Secondary = 0x43C8FF, Accent = 0xFF4FD8,
            },
            new ThemeTemplate
            {
                Theme = OutfitTheme.Legendary, Rarity = WardrobeRarity.Legendary, PriceStars = 2500,
                NameFr = "Légendaire", NameEn = "Legendary",
                DescFr = "Halo doré, cape de héros et gemme étoile : la tenue des légendes.",
                DescEn = "Golden halo, hero cape and star gem: the outfit of legends.",
                PiecesFr = "Halo doré, cape dorsale, gemme étoile, épaulières dorées, anneau d'aura au sol",
                PiecesEn = "Golden halo, back cape, star gem, golden pauldrons, ground aura ring",
                Primary = 0x5B21B6, Secondary = 0xFFC247, Accent = 0xFFF3D6,
            },
        };

        // Mission réelle par héros pour la tenue Futuriste (ids MissionManager).
        // Indexé par (int)CharacterId (7 héros, Elaphe/Arsalan inclus).
        private static readonly string[] HeroMissionIds =
            { "run_500", "nearmiss_75", "jumps_100", "ability_25", "gifts_400",
              "ability_25", "nearmiss_75" };
        private static readonly string[] HeroMissionFr =
        {
            "Courir 500 m sans crash", "Réussir 75 frôlements",
            "Sauter 100 fois", "Utiliser le pouvoir 25 fois",
            "Ramasser 400 cadeaux",
            "Utiliser le dash étoilé 25 fois", "Réussir 75 frôlements",
        };
        private static readonly string[] HeroMissionEn =
        {
            "Run 500 m without crashing", "Pull off 75 near misses",
            "Jump 100 times", "Use your ability 25 times",
            "Collect 400 gifts",
            "Use the Star Dash 25 times", "Pull off 75 near misses",
        };

        private static readonly AccessoryDefinition[] Accessories =
        {
            new AccessoryDefinition
            {
                Id = "acc:star-glasses", Slot = AccessorySlot.Face,
                Rarity = WardrobeRarity.Rare, PriceStars = 300, PriceGifts = 75,
                NameFr = "Lunettes étoile", NameEn = "Star Glasses",
                DescriptionFr = "Monture étoile dorée, verres cyan.",
                DescriptionEn = "Golden star frames, cyan lenses.",
                PrimaryColor = DesignSystem.Hex(0xFFC247),
                AccentColor = DesignSystem.Hex(0x43C8FF),
            },
            new AccessoryDefinition
            {
                Id = "acc:neon-visor", Slot = AccessorySlot.Face,
                Rarity = WardrobeRarity.Premium, PriceStars = 450, PriceGifts = 115,
                NameFr = "Visière néon", NameEn = "Neon Visor",
                DescriptionFr = "Bandeau lumineux cyan sur le front. Inclus Club ELARUSH ou 450 étoiles.",
                DescriptionEn = "Glowing cyan forehead band. Included with ELARUSH Club or 450 stars.",
                PrimaryColor = DesignSystem.Hex(0x232946),
                AccentColor = DesignSystem.Hex(0x43C8FF),
            },
            new AccessoryDefinition
            {
                Id = "acc:gold-crown", Slot = AccessorySlot.Head,
                Rarity = WardrobeRarity.Legendary, PriceStars = 1800, PriceGifts = 450,
                NameFr = "Couronne dorée", NameEn = "Golden Crown",
                DescriptionFr = "Couronne à pointes et gemmes du Royaume de glace.",
                DescriptionEn = "Spiked, gemmed crown of the Ice Kingdom.",
                PrimaryColor = DesignSystem.Hex(0xFFC247),
                AccentColor = DesignSystem.Hex(0xD62839),
            },
            new AccessoryDefinition
            {
                Id = "acc:explorer-hat", Slot = AccessorySlot.Head,
                Rarity = WardrobeRarity.Free, PriceStars = 0, PriceGifts = 0,
                NameFr = "Chapeau d'explorateur", NameEn = "Explorer Hat",
                DescriptionFr = "Chapeau safari offert à tous les héros.",
                DescriptionEn = "Safari hat, free for every hero.",
                PrimaryColor = DesignSystem.Hex(0xC9B18C),
                AccentColor = DesignSystem.Hex(0x8B5E34),
            },
            new AccessoryDefinition
            {
                Id = "acc:gem-necklace", Slot = AccessorySlot.Neck,
                Rarity = WardrobeRarity.Rare, PriceStars = 350, PriceGifts = 90,
                NameFr = "Collier gemme", NameEn = "Gem Necklace",
                DescriptionFr = "Chaîne dorée et gemme de glace taillée.",
                DescriptionEn = "Golden chain with a cut ice gem.",
                PrimaryColor = DesignSystem.Hex(0xFFC247),
                AccentColor = DesignSystem.Hex(0x8FE3FF),
            },
            new AccessoryDefinition
            {
                Id = "acc:hero-scarf", Slot = AccessorySlot.Neck,
                Rarity = WardrobeRarity.Mission, PriceStars = 0, PriceGifts = 0,
                MissionId = "distance_10000",
                MissionLabelFr = "Courir 10 000 m au total",
                MissionLabelEn = "Run 10,000 m in total",
                NameFr = "Écharpe de héros", NameEn = "Hero Scarf",
                DescriptionFr = "Longue écharpe dorée gagnée à la distance — pas à vendre.",
                DescriptionEn = "Long golden scarf earned by distance — not for sale.",
                PrimaryColor = DesignSystem.Hex(0xF97316),
                AccentColor = DesignSystem.Hex(0xFFC247),
            },
            new AccessoryDefinition
            {
                Id = "acc:angel-wings", Slot = AccessorySlot.Back,
                Rarity = WardrobeRarity.Legendary, PriceStars = 2200, PriceGifts = 550,
                NameFr = "Ailes d'ange", NameEn = "Angel Wings",
                DescriptionFr = "Deux ailes de plumes blanches déployées dans le dos.",
                DescriptionEn = "Two white feathered wings spread on the back.",
                PrimaryColor = DesignSystem.Hex(0xFFF8EC),
                AccentColor = DesignSystem.Hex(0xFFC247),
            },
            new AccessoryDefinition
            {
                Id = "acc:gift-jetpack", Slot = AccessorySlot.Back,
                Rarity = WardrobeRarity.Seasonal, PriceStars = 800, PriceGifts = 200,
                SeasonStartMonth = 11, SeasonStartDay = 15,
                SeasonEndMonth = 1, SeasonEndDay = 6,
                NameFr = "Jetpack cadeau", NameEn = "Gift Jetpack",
                DescriptionFr = "Propulseurs en forme de cadeaux. En vente du 15 novembre au 6 janvier.",
                DescriptionEn = "Gift-shaped thrusters. On sale Nov 15 to Jan 6.",
                PrimaryColor = DesignSystem.Hex(0xC81E2B),
                AccentColor = DesignSystem.Hex(0xFFC247),
            },
        };

        private static List<OutfitDefinition> _outfits;

        /// <summary>Toutes les tenues (7 héros x 7 thèmes = 49), ordre héros
        /// d'affichage puis ordre des thèmes. Généré depuis les gabarits :
        /// un nouveau héros/thème étend la bibliothèque sans code d'état.</summary>
        public static IReadOnlyList<OutfitDefinition> AllOutfits
        {
            get
            {
                if (_outfits != null) return _outfits;
                _outfits = new List<OutfitDefinition>();
                foreach (CharacterId character in CharacterCatalog.DisplayOrder)
                {
                    CharacterDefinition hero = CharacterCatalog.Get(character);
                    foreach (ThemeTemplate theme in Themes)
                    {
                        var def = new OutfitDefinition
                        {
                            Id = OutfitId(character, theme.Theme),
                            Character = character,
                            Theme = theme.Theme,
                            Rarity = theme.Rarity,
                            NameFr = hero.DisplayName + " " + theme.NameFr,
                            NameEn = hero.DisplayName + " " + theme.NameEn,
                            DescriptionFr = theme.DescFr,
                            DescriptionEn = theme.DescEn,
                            PiecesFr = theme.PiecesFr,
                            PiecesEn = theme.PiecesEn,
                            PriceStars = theme.PriceStars,
                            // ~1 cadeau = 4 étoiles, aligné boutique héros.
                            PriceGifts = theme.PriceStars > 0
                                ? Mathf.CeilToInt(theme.PriceStars / 4f) : 0,
                            PrimaryColor = theme.Theme == OutfitTheme.Classic
                                ? hero.PrimaryColor : DesignSystem.Hex(theme.Primary),
                            SecondaryColor = theme.Theme == OutfitTheme.Classic
                                ? hero.SecondaryColor : DesignSystem.Hex(theme.Secondary),
                            AccentColor = theme.Theme == OutfitTheme.Classic
                                ? hero.AccentColor : DesignSystem.Hex(theme.Accent),
                        };
                        if (theme.Rarity == WardrobeRarity.Mission)
                        {
                            int i = (int)character;
                            def.MissionId = HeroMissionIds[i];
                            def.MissionLabelFr = HeroMissionFr[i];
                            def.MissionLabelEn = HeroMissionEn[i];
                        }
                        if (theme.Rarity == WardrobeRarity.Seasonal)
                        {
                            def.SeasonStartMonth = 11; def.SeasonStartDay = 15;
                            def.SeasonEndMonth = 1; def.SeasonEndDay = 6;
                        }
                        _outfits.Add(def);
                    }
                }
                return _outfits;
            }
        }

        public static IReadOnlyList<AccessoryDefinition> AllAccessories
        {
            get { return Accessories; }
        }

        public static string OutfitId(CharacterId character, OutfitTheme theme)
        {
            return "outfit:" + CharacterCatalog.IdString(character) + ":"
                + theme.ToString().ToLowerInvariant();
        }

        public static OutfitDefinition GetOutfit(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (OutfitDefinition def in AllOutfits)
                if (def.Id == id) return def;
            return null;
        }

        public static OutfitDefinition GetOutfit(CharacterId character, OutfitTheme theme)
        {
            return GetOutfit(OutfitId(character, theme));
        }

        public static AccessoryDefinition GetAccessory(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (AccessoryDefinition def in Accessories)
                if (def.Id == id) return def;
            return null;
        }

        /// <summary>Tenues d'un héros, filtrables (thème/rareté/favoris) :
        /// la grille UI lit exactement ces définitions, rien d'inventé.</summary>
        public static List<OutfitDefinition> OutfitsFor(CharacterId character,
            OutfitTheme? theme = null, WardrobeRarity? rarity = null,
            bool favoritesOnly = false)
        {
            var list = new List<OutfitDefinition>();
            foreach (OutfitDefinition def in AllOutfits)
            {
                if (def.Character != character) continue;
                if (theme.HasValue && def.Theme != theme.Value) continue;
                if (rarity.HasValue && def.Rarity != rarity.Value) continue;
                if (favoritesOnly && !IsFavorite(def.Id)) continue;
                list.Add(def);
            }
            return list;
        }

        public static List<AccessoryDefinition> AccessoriesFor(AccessorySlot? slot = null,
            bool favoritesOnly = false)
        {
            var list = new List<AccessoryDefinition>();
            foreach (AccessoryDefinition def in Accessories)
            {
                if (slot.HasValue && def.Slot != slot.Value) continue;
                if (favoritesOnly && !IsFavorite(def.Id)) continue;
                list.Add(def);
            }
            return list;
        }

        // ---------- libellés ----------
        public static string RarityLabelFr(WardrobeRarity rarity)
        {
            switch (rarity)
            {
                case WardrobeRarity.Premium: return "PREMIUM";
                case WardrobeRarity.Rare: return "RARE";
                case WardrobeRarity.Legendary: return "LÉGENDAIRE";
                case WardrobeRarity.Seasonal: return "SAISONNIER";
                case WardrobeRarity.Mission: return "MISSION";
                default: return "GRATUIT";
            }
        }

        public static string RarityLabelEn(WardrobeRarity rarity)
        {
            switch (rarity)
            {
                case WardrobeRarity.Premium: return "PREMIUM";
                case WardrobeRarity.Rare: return "RARE";
                case WardrobeRarity.Legendary: return "LEGENDARY";
                case WardrobeRarity.Seasonal: return "SEASONAL";
                case WardrobeRarity.Mission: return "MISSION";
                default: return "FREE";
            }
        }

        public static string ThemeLabelFr(OutfitTheme theme)
        {
            foreach (ThemeTemplate t in Themes)
                if (t.Theme == theme) return t.NameFr;
            return theme.ToString();
        }

        public static string ThemeLabelEn(OutfitTheme theme)
        {
            foreach (ThemeTemplate t in Themes)
                if (t.Theme == theme) return t.NameEn;
            return theme.ToString();
        }

        // ---------- saison / mission (données réelles) ----------
        /// <summary>Fenêtre de saison inclusive, gère le passage d'année
        /// (15 nov -> 6 jan). Date UTC, comme les missions quotidiennes.</summary>
        public static bool IsSeasonOpen(int startMonth, int startDay,
            int endMonth, int endDay, DateTime utcNow)
        {
            int today = utcNow.Month * 100 + utcNow.Day;
            int start = startMonth * 100 + startDay;
            int end = endMonth * 100 + endDay;
            return start <= end
                ? today >= start && today <= end
                : today >= start || today <= end;
        }

        private static bool MissionClaimed(string missionId)
        {
            return !string.IsNullOrEmpty(missionId)
                && SaveManager.Data.MissionsClaimed.Contains(missionId);
        }

        // ---------- possession ----------
        private static List<string> Keys { get { return SaveManager.Data.OwnedSkins; } }

        private static bool HasKey(string key) { return Keys.Contains(Prefix + key); }

        private static void AddKey(string key)
        {
            if (!HasKey(key)) Keys.Add(Prefix + key);
        }

        private static void RemoveKeysStartingWith(string keyPrefix)
        {
            string full = Prefix + keyPrefix;
            for (int i = Keys.Count - 1; i >= 0; i--)
                if (Keys[i] != null && Keys[i].StartsWith(full))
                    Keys.RemoveAt(i);
        }

        public static bool IsOwned(OutfitDefinition def)
        {
            if (def == null) return false;
            switch (def.Rarity)
            {
                case WardrobeRarity.Free: return true;
                // Premium : droit Club lu en direct (jamais persisté : à
                // l'expiration, seuls les achats étoiles restent).
                case WardrobeRarity.Premium:
                    return PremiumAccess.IsClub || HasKey("own:" + def.Id);
                case WardrobeRarity.Mission:
                    return MissionClaimed(def.MissionId) || HasKey("own:" + def.Id);
                default:
                    return HasKey("own:" + def.Id);
            }
        }

        public static bool IsOwned(AccessoryDefinition def)
        {
            if (def == null) return false;
            switch (def.Rarity)
            {
                case WardrobeRarity.Free: return true;
                case WardrobeRarity.Premium:
                    return PremiumAccess.IsClub || HasKey("own:" + def.Id);
                case WardrobeRarity.Mission:
                    return MissionClaimed(def.MissionId) || HasKey("own:" + def.Id);
                default:
                    return HasKey("own:" + def.Id);
            }
        }

        /// <summary>Pourquoi l'achat est impossible (None = achetable ou
        /// déjà possédé via Club/mission/gratuit).</summary>
        public static WardrobeBlock UnlockBlock(OutfitDefinition def,
            UnlockCurrency currency, DateTime? utcNow = null)
        {
            if (def == null) return WardrobeBlock.UnknownItem;
            if (IsOwned(def)) return WardrobeBlock.AlreadyOwned;
            // Tenue d'un héros MYTHIQUE (Elaphe/Arsalan) : achetable
            // seulement pendant un droit d'abonnement actif, conservée
            // après expiration (même règle qu'EconomyManager.TryBuySkin).
            if (CharacterCatalog.RequiresSubscription(def.Character)
                && !PremiumAccess.HasMythicHeroes)
                return WardrobeBlock.SubscriptionRequired;
            if (def.Rarity == WardrobeRarity.Mission)
                return WardrobeBlock.MissionIncomplete;
            if (def.Rarity == WardrobeRarity.Seasonal && !IsSeasonOpen(
                    def.SeasonStartMonth, def.SeasonStartDay,
                    def.SeasonEndMonth, def.SeasonEndDay,
                    utcNow ?? DateTime.UtcNow))
                return WardrobeBlock.SeasonClosed;
            int price = currency == UnlockCurrency.Gifts
                ? def.PriceGifts : def.PriceStars;
            int balance = currency == UnlockCurrency.Gifts
                ? EconomyManager.Instance.Gifts : EconomyManager.Instance.Stars;
            return balance >= price ? WardrobeBlock.None
                : WardrobeBlock.InsufficientFunds;
        }

        public static WardrobeBlock UnlockBlock(AccessoryDefinition def,
            UnlockCurrency currency, DateTime? utcNow = null)
        {
            if (def == null) return WardrobeBlock.UnknownItem;
            if (IsOwned(def)) return WardrobeBlock.AlreadyOwned;
            if (def.Rarity == WardrobeRarity.Mission)
                return WardrobeBlock.MissionIncomplete;
            if (def.Rarity == WardrobeRarity.Seasonal && !IsSeasonOpen(
                    def.SeasonStartMonth, def.SeasonStartDay,
                    def.SeasonEndMonth, def.SeasonEndDay,
                    utcNow ?? DateTime.UtcNow))
                return WardrobeBlock.SeasonClosed;
            int price = currency == UnlockCurrency.Gifts
                ? def.PriceGifts : def.PriceStars;
            int balance = currency == UnlockCurrency.Gifts
                ? EconomyManager.Instance.Gifts : EconomyManager.Instance.Stars;
            return balance >= price ? WardrobeBlock.None
                : WardrobeBlock.InsufficientFunds;
        }

        /// <summary>Achète une tenue (débit réel EconomyManager, possession
        /// persistée). N'équipe pas : l'UI enchaîne TryEquipOutfit pour
        /// l'équipement immédiat après confirmation du joueur.</summary>
        public static bool TryUnlockOutfit(string id, UnlockCurrency currency)
        {
            OutfitDefinition def = GetOutfit(id);
            if (UnlockBlock(def, currency) != WardrobeBlock.None) return false;
            if (!Pay(def.PriceStars, def.PriceGifts, currency)) return false;
            AddKey("own:" + def.Id);
            SaveManager.Save();
            Notify();
            return true;
        }

        public static bool TryUnlockAccessory(string id, UnlockCurrency currency)
        {
            AccessoryDefinition def = GetAccessory(id);
            if (UnlockBlock(def, currency) != WardrobeBlock.None) return false;
            if (!Pay(def.PriceStars, def.PriceGifts, currency)) return false;
            AddKey("own:" + def.Id);
            SaveManager.Save();
            Notify();
            return true;
        }

        private static bool Pay(int stars, int gifts, UnlockCurrency currency)
        {
            return currency == UnlockCurrency.Gifts
                ? EconomyManager.Instance.SpendGifts(gifts)
                : EconomyManager.Instance.SpendStars(stars);
        }

        // ---------- équipement (persisté, immédiat) ----------
        public static OutfitDefinition EquippedOutfit(CharacterId character)
        {
            string prefix = "equip:" + CharacterCatalog.IdString(character) + ":";
            foreach (string key in Keys)
            {
                if (key != null && key.StartsWith(Prefix + prefix))
                {
                    OutfitDefinition def = GetOutfit(key.Substring(Prefix.Length + prefix.Length));
                    // Droit expiré (Club) : repli Classique sans effacer le
                    // choix, il redevient actif si le droit revient.
                    if (def != null && def.Character == character && IsOwned(def))
                        return def;
                }
            }
            return GetOutfit(character, OutfitTheme.Classic);
        }

        public static bool IsEquipped(OutfitDefinition def)
        {
            return def != null && EquippedOutfit(def.Character).Id == def.Id;
        }

        /// <summary>Équipe une tenue possédée : sauvegarde immédiate +
        /// modèle vivant reconstruit (visible sans quitter l'écran).</summary>
        public static bool TryEquipOutfit(string id)
        {
            OutfitDefinition def = GetOutfit(id);
            if (def == null || !IsOwned(def)) return false;
            RemoveKeysStartingWith("equip:" + CharacterCatalog.IdString(def.Character) + ":");
            AddKey("equip:" + CharacterCatalog.IdString(def.Character) + ":" + def.Id);
            SaveManager.Save();
            EndTryOn(silent: true);
            RefreshLiveModel(def.Character);
            Notify();
            return true;
        }

        public static AccessoryDefinition EquippedAccessory(
            CharacterId character, AccessorySlot slot)
        {
            string prefix = "equipacc:" + CharacterCatalog.IdString(character)
                + ":" + slot.ToString().ToLowerInvariant() + ":";
            foreach (string key in Keys)
            {
                if (key != null && key.StartsWith(Prefix + prefix))
                {
                    AccessoryDefinition def = GetAccessory(
                        key.Substring(Prefix.Length + prefix.Length));
                    if (def != null && def.Slot == slot && IsOwned(def)) return def;
                }
            }
            return null;
        }

        public static bool IsEquipped(CharacterId character, AccessoryDefinition def)
        {
            if (def == null) return false;
            AccessoryDefinition equipped = EquippedAccessory(character, def.Slot);
            return equipped != null && equipped.Id == def.Id;
        }

        public static bool TryEquipAccessory(CharacterId character, string id)
        {
            AccessoryDefinition def = GetAccessory(id);
            if (def == null || !IsOwned(def)) return false;
            RemoveKeysStartingWith("equipacc:" + CharacterCatalog.IdString(character)
                + ":" + def.Slot.ToString().ToLowerInvariant() + ":");
            AddKey("equipacc:" + CharacterCatalog.IdString(character)
                + ":" + def.Slot.ToString().ToLowerInvariant() + ":" + def.Id);
            SaveManager.Save();
            RefreshLiveModel(character);
            Notify();
            return true;
        }

        public static void UnequipAccessory(CharacterId character, AccessorySlot slot)
        {
            RemoveKeysStartingWith("equipacc:" + CharacterCatalog.IdString(character)
                + ":" + slot.ToString().ToLowerInvariant() + ":");
            SaveManager.Save();
            RefreshLiveModel(character);
            Notify();
        }

        // ---------- favoris (persistés) ----------
        public static bool IsFavorite(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && HasKey("fav:" + itemId);
        }

        public static bool ToggleFavorite(string itemId)
        {
            if (GetOutfit(itemId) == null && GetAccessory(itemId) == null)
                return false;
            if (IsFavorite(itemId)) Keys.Remove(Prefix + "fav:" + itemId);
            else AddKey("fav:" + itemId);
            SaveManager.Save();
            Notify();
            return IsFavorite(itemId);
        }

        // ---------- essayage (session, jamais persisté) ----------
        private static CharacterId? _tryOnCharacter;
        private static string _tryOnOutfitId;
        private static readonly Dictionary<AccessorySlot, string> _tryOnAccessories =
            new Dictionary<AccessorySlot, string>();

        public static bool IsTryingOn { get { return _tryOnCharacter.HasValue; } }

        /// <summary>Essaie une tenue (possédée ou non) et/ou des accessoires
        /// sur le modèle vivant, sans achat ni sauvegarde. accessoryIds
        /// null = accessoires équipés conservés ; liste (même vide) =
        /// ensemble essayé exact.</summary>
        public static bool BeginTryOn(CharacterId character, string outfitId,
            IEnumerable<string> accessoryIds = null)
        {
            OutfitDefinition def = GetOutfit(outfitId);
            if (def == null || def.Character != character) return false;
            _tryOnCharacter = character;
            _tryOnOutfitId = outfitId;
            _tryOnAccessories.Clear();
            if (accessoryIds != null)
            {
                foreach (string accId in accessoryIds)
                {
                    AccessoryDefinition acc = GetAccessory(accId);
                    if (acc != null) _tryOnAccessories[acc.Slot] = acc.Id;
                }
            }
            else
            {
                foreach (AccessorySlot slot in Enum.GetValues(typeof(AccessorySlot)))
                {
                    AccessoryDefinition equipped = EquippedAccessory(character, slot);
                    if (equipped != null) _tryOnAccessories[slot] = equipped.Id;
                }
            }
            RefreshLiveModel(character);
            Notify();
            return true;
        }

        public static void EndTryOn(bool silent = false)
        {
            if (!_tryOnCharacter.HasValue) return;
            CharacterId character = _tryOnCharacter.Value;
            _tryOnCharacter = null;
            _tryOnOutfitId = null;
            _tryOnAccessories.Clear();
            if (!silent)
            {
                RefreshLiveModel(character);
                Notify();
            }
        }

        /// <summary>Tenue réellement portée à la construction du modèle :
        /// essayage en cours > équipée sauvegardée > Classique.</summary>
        public static OutfitDefinition EffectiveOutfit(CharacterId character)
        {
            if (_tryOnCharacter.HasValue && _tryOnCharacter.Value == character)
            {
                OutfitDefinition tried = GetOutfit(_tryOnOutfitId);
                if (tried != null) return tried;
            }
            return EquippedOutfit(character);
        }

        /// <summary>Accessoires réellement portés (même priorité que la tenue).</summary>
        public static List<AccessoryDefinition> EffectiveAccessories(CharacterId character)
        {
            var list = new List<AccessoryDefinition>();
            bool trying = _tryOnCharacter.HasValue
                && _tryOnCharacter.Value == character;
            foreach (AccessorySlot slot in Enum.GetValues(typeof(AccessorySlot)))
            {
                AccessoryDefinition def;
                if (trying)
                {
                    string id;
                    def = _tryOnAccessories.TryGetValue(slot, out id)
                        ? GetAccessory(id) : null;
                }
                else def = EquippedAccessory(character, slot);
                if (def != null) list.Add(def);
            }
            return list;
        }

        /// <summary>Reconstruit le modèle affiché si c'est ce héros
        /// (équipement/essayage visible immédiatement, accueil + course).</summary>
        public static void RefreshLiveModel(CharacterId character)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Characters == null) return;
            int shown = gm.Characters.PreviewCharacterId >= 0
                ? gm.Characters.PreviewCharacterId
                : (int)gm.Characters.SelectedCharacter;
            if (shown == (int)character) gm.Characters.RefreshModel();
        }

        private static void Notify()
        {
            if (OnChanged != null) OnChanged.Invoke();
        }
    }
}
