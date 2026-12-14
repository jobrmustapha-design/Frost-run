using System;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Identité des 5 personnages jouables de FROST RUN.
    ///
    /// IMPORTANT compatibilité : les valeurs 0..3 correspondent EXACTEMENT à
    /// l'ancien enum HeroId (GameContracts, hors périmètre personnages) pour
    /// que les sauvegardes existantes (SaveData.SelectedHero) restent valides.
    /// Santa est AJOUTÉ en valeur 4 : il n'existe pas dans HeroId, donc tout
    /// code legacy qui reçoit un HeroId doit passer par
    /// CharacterCatalog.ToLegacyHero() (Santa -> Niko, même circuit glace et
    /// même famille de pouvoir défensif) et ne JAMAIS caster (HeroId)4, ce qui
    /// ferait planter GameCatalog.Hero().
    /// L'ordre d'affichage sélection (panneaux diagonaux) est DisplayOrder :
    /// Niko, Santa, Zia, Kai, Amira.
    /// </summary>
    public enum CharacterId
    {
        Niko = 0,
        Zia = 1,
        Kai = 2,
        Amira = 3,
        Santa = 4
    }

    /// <summary>Pouvoir signature de chaque personnage (fiches Mustapha).</summary>
    public enum CharacterPower
    {
        /// <summary>Niko : bouclier de glace, absorbe une collision.</summary>
        IceShield,
        /// <summary>Zia : aimant magnétique, attire pièces/cadeaux et bonus proches.</summary>
        MagneticPull,
        /// <summary>Kai : grappin, récupère les récompenses à courte distance (+ double saut passif).</summary>
        Grapple,
        /// <summary>Amira : accélération qui traverse les obstacles quelques secondes.</summary>
        GoldenSprint,
        /// <summary>Santa : cadeau mystère + magnétisme cadeaux renforcé.</summary>
        MysteryGift
    }

    /// <summary>Rareté boutique d'un héros : pilote le prix et l'affichage
    /// (boutique, sélection, accueil lisent la même source).</summary>
    public enum HeroRarity { Starter, Rare, Epic, Champion, Legendary }

    /// <summary>Monnaie de déblocage proposée à l'UI (choix du joueur).</summary>
    public enum UnlockCurrency
    {
        Stars,
        Gifts
    }

    /// <summary>
    /// Modificateurs gameplay d'un personnage. Source unique de vérité pour
    /// PlayerController / TrackManager / GameManager : ils lisent ces valeurs
    /// via CharacterManager.CurrentModifiers au lieu de coder les pouvoirs en
    /// dur. Toutes les valeurs neutres valent 1 (multiplicateurs) ou 0.
    /// </summary>
    [Serializable]
    public struct CharacterPowerModifiers
    {
        /// <summary>Multiplicateur de vitesse de course de base.</summary>
        public float SpeedMultiplier;
        /// <summary>Multiplicateur de vélocité de saut.</summary>
        public float JumpVelocityMultiplier;
        /// <summary>Multiplicateur de score (Amira pendant le sprint, Santa sur cadeaux).</summary>
        public float ScoreMultiplier;
        /// <summary>Durée d'effet du pouvoir actif (secondes).</summary>
        public float AbilityDuration;
        /// <summary>Temps de recharge du pouvoir actif (secondes).</summary>
        public float AbilityCooldown;
        /// <summary>Charges de bouclier accordées par activation (Niko : 1).</summary>
        public int ShieldCharges;
        /// <summary>Durée max du bouclier avant expiration (secondes).</summary>
        public float ShieldDuration;
        /// <summary>Rayon d'attraction de l'aimant (unités monde, 0 = pas d'aimant).</summary>
        public float MagnetRadius;
        /// <summary>Durée de l'aimant (secondes).</summary>
        public float MagnetDuration;
        /// <summary>Rayon du grappin de Kai (courte distance, unités monde).</summary>
        public float GrappleRadius;
        /// <summary>Sauts supplémentaires en l'air (Kai : 1, double saut passif).</summary>
        public int ExtraJumps;
        /// <summary>Durée du sprint d'Amira (secondes).</summary>
        public float SprintDuration;
        /// <summary>Multiplicateur de vitesse pendant le sprint.</summary>
        public float SprintSpeedMultiplier;
        /// <summary>True si le sprint traverse les obstacles sans crash (Amira).</summary>
        public bool SprintInvincible;
        /// <summary>Probabilité (0..1) qu'une collecte déclenche un cadeau mystère (Santa).</summary>
        public float MysteryGiftChance;
        /// <summary>Valeur en cadeaux du cadeau mystère de Santa.</summary>
        public int MysteryGiftValue;
    }

    /// <summary>
    /// Paramètres d'animation procédurale propres à chaque personnage :
    /// même rig, mais démarche, rebond et énergie distincts.
    /// </summary>
    [Serializable]
    public struct CharacterAnimProfile
    {
        /// <summary>Fréquence du cycle de course (rad/s à SpeedFactor 1).</summary>
        public float RunFrequency;
        /// <summary>Amplitude du rebond vertical en course.</summary>
        public float Bounce;
        /// <summary>Amplitude de balancement des bras (degrés).</summary>
        public float ArmSwing;
        /// <summary>Amplitude de balancement des jambes (degrés).</summary>
        public float LegSwing;
        /// <summary>Inclinaison avant du buste en course (degrés).</summary>
        public float ForwardLean;
        /// <summary>Intensité squash &amp; stretch (1 = référence).</summary>
        public float SquashAmount;
        /// <summary>Énergie de l'idle / présentation (1 = référence).</summary>
        public float IdleEnergy;
        /// <summary>Hauteur des petits sauts de victoire.</summary>
        public float CelebrateHop;
        /// <summary>Théâtralité de la glissade (Niko : spectaculaire).</summary>
        public float SlideDrama;
        /// <summary>Balancement latéral de la tête en course.</summary>
        public float HeadBob;
    }

    /// <summary>
    /// Fiche complète d'un personnage pour l'UI de sélection (panneaux
    /// diagonaux colorés), la boutique de déblocage et le gameplay.
    /// Phrases : [0] signature/sélection, [1] frôlement, [2] collecte,
    /// [3] crash/capture, [4] victoire.
    /// </summary>
    [Serializable]
    public class CharacterDefinition
    {
        public CharacterId Id;
        public string DisplayName;
        public string TitleFr;
        public string TitleEn;
        public string PersonalityFr;
        public string PersonalityEn;
        public string SignatureFr;
        public string SignatureEn;
        public TrackId Track;
        public string TrackNameFr;
        public string TrackNameEn;
        public CharacterPower Power;
        public string PowerNameFr;
        public string PowerNameEn;
        public string PowerDescriptionFr;
        public string PowerDescriptionEn;
        /// <summary>Rareté boutique (différencie les prix, voir grille 3.1).</summary>
        public HeroRarity Rarity;
        /// <summary>Prix de déblocage en étoiles (0 = gratuit/débloqué d'office).
        /// Grille 3.1 (demande Mustapha, vrais objectifs de progression) :
        /// Zia Rare 750, Kai Épique 1 500, Amira Championne 2 500,
        /// Santa Légendaire 5 000 — tous gagnables gratuitement en jouant
        /// (étoiles de course + missions relevées, voir docs/BOUTIQUE_ECONOMIE_3_1.md).</summary>
        public int UnlockCostStars;
        /// <summary>Prix alternatif en cadeaux : ~1 cadeau = 4 étoiles,
        /// aligné sur le taux d'échange boutique (50 cadeaux = 200 étoiles),
        /// donc ni raccourci caché ni piège. 0 = gratuit.</summary>
        public int UnlockCostGifts;

        public string RarityFr
        {
            get
            {
                switch (Rarity)
                {
                    case HeroRarity.Rare: return "RARE";
                    case HeroRarity.Epic: return "ÉPIQUE";
                    case HeroRarity.Champion: return "CHAMPIONNE";
                    case HeroRarity.Legendary: return "LÉGENDAIRE";
                    default: return "DÉPART";
                }
            }
        }
        public string RarityEn
        {
            get
            {
                switch (Rarity)
                {
                    case HeroRarity.Rare: return "RARE";
                    case HeroRarity.Epic: return "EPIC";
                    case HeroRarity.Champion: return "CHAMPION";
                    case HeroRarity.Legendary: return "LEGENDARY";
                    default: return "STARTER";
                }
            }
        }
        /// <summary>Jauges UI 0..1.</summary>
        public float SpeedStat;
        public float JumpStat;
        public float PowerStat;
        public Color PrimaryColor;
        public Color SecondaryColor;
        public Color AccentColor;
        /// <summary>Couleur du panneau diagonal de sélection.</summary>
        public Color PanelColor;
        public CharacterPowerModifiers Modifiers;
        public CharacterAnimProfile Anim;
        public string[] PhrasesFr;
        public string[] PhrasesEn;

        /// <summary>Gratuit au catalogue (identité Starter) : une
        /// surcharge OWNER ne verrouille jamais le héros de départ.</summary>
        public bool IsFree { get { return UnlockCostStars <= 0 && UnlockCostGifts <= 0; } }

        /// <summary>Prix effectif : surcharge OWNER (dashboard, branchée
        /// par AdminStore) si réglée, sinon prix catalogue. C'est CE
        /// prix qui est affiché (adaptateur roster) et débité
        /// (CharacterManager.TryUnlock) — réglages OWNER consommés.</summary>
        public int UnlockCost(UnlockCurrency currency)
        {
            if (CharacterCatalog.OwnerUnlockPriceOverride != null)
            {
                int over = CharacterCatalog.OwnerUnlockPriceOverride(Id, currency);
                if (over >= 0) return over;
            }
            return currency == UnlockCurrency.Gifts ? UnlockCostGifts : UnlockCostStars;
        }
    }

    /// <summary>
    /// Catalogue des 5 personnages. Ne remplace pas GameCatalog (legacy,
    /// 4 héros) : il le complète avec Santa, les prix, les jauges, les
    /// modificateurs et les profils d'animation.
    /// </summary>
    public static class CharacterCatalog
    {
        public const int Count = 5;

        /// <summary>Surcharge prix héros OWNER (dashboard Personnages),
        /// branchée par AdminStore : (héros, monnaie) -> prix, -1 =
        /// catalogue. Délégué pattern CircuitCatalog.</summary>
        public static Func<CharacterId, UnlockCurrency, int>
            OwnerUnlockPriceOverride;

        /// <summary>Ordre des panneaux de sélection.</summary>
        public static readonly CharacterId[] DisplayOrder =
        {
            CharacterId.Niko, CharacterId.Santa, CharacterId.Zia,
            CharacterId.Kai, CharacterId.Amira
        };

        // Indexé par (int)CharacterId : Niko, Zia, Kai, Amira, Santa.
        private static readonly CharacterDefinition[] ById =
        {
            // ---------------- NIKO, le téméraire ----------------
            new CharacterDefinition
            {
                Id = CharacterId.Niko, DisplayName = "Niko",
                TitleFr = "Le téméraire", TitleEn = "The Daredevil",
                PersonalityFr = "Courageux, énergétique, drôle et impulsif : il fonce avant de réfléchir !",
                PersonalityEn = "Brave, energetic, funny and impulsive: he dashes first, thinks later!",
                SignatureFr = "Rien ne peut m'arrêter !",
                SignatureEn = "Nothing can stop me!",
                Track = TrackId.IceKingdom,
                TrackNameFr = "Royaume de glace", TrackNameEn = "Ice Kingdom",
                Power = CharacterPower.IceShield,
                PowerNameFr = "Bouclier de glace", PowerNameEn = "Ice Shield",
                PowerDescriptionFr = "Un bouclier de glace qui te protège temporairement des collisions.",
                PowerDescriptionEn = "An ice shield that temporarily protects you from crashes.",
                Rarity = HeroRarity.Starter, UnlockCostStars = 0, UnlockCostGifts = 0,
                SpeedStat = 0.62f, JumpStat = 0.70f, PowerStat = 0.75f,
                PrimaryColor = DesignSystem.Hex(0x12A5B4),   // parka turquoise
                SecondaryColor = DesignSystem.Hex(0xD62839), // écharpe rouge signature
                AccentColor = DesignSystem.Hex(0xF97316),    // touches orange (fiche)
                PanelColor = DesignSystem.Hex(0x0E7C9B),
                Modifiers = new CharacterPowerModifiers
                {
                    SpeedMultiplier = 1.00f, JumpVelocityMultiplier = 1.00f,
                    ScoreMultiplier = 1.00f, AbilityDuration = 8f, AbilityCooldown = 4f,
                    ShieldCharges = 1, ShieldDuration = 8f,
                    MagnetRadius = 0f, MagnetDuration = 0f, GrappleRadius = 0f,
                    ExtraJumps = 0, SprintDuration = 0f, SprintSpeedMultiplier = 1f,
                    SprintInvincible = false, MysteryGiftChance = 0f, MysteryGiftValue = 0
                },
                Anim = new CharacterAnimProfile
                {
                    RunFrequency = 9.6f, Bounce = 1.10f, ArmSwing = 1.05f, LegSwing = 1.05f,
                    ForwardLean = 1.00f, SquashAmount = 1.15f, IdleEnergy = 1.20f,
                    CelebrateHop = 1.15f, SlideDrama = 1.45f, HeadBob = 1.10f
                },
                PhrasesFr = new[]
                {
                    "Rien ne peut m'arrêter !", "Ho, quel frôlement !",
                    "Un cadeau de plus !", "Aïe… la neige amortit !",
                    "Petit saut de victoire !"
                },
                PhrasesEn = new[]
                {
                    "Nothing can stop me!", "Whoa, close one!",
                    "One more gift!", "Ouch… snow breaks the fall!",
                    "Victory hop!"
                }
            },

            // ---------------- ZIA, la rebelle ----------------
            new CharacterDefinition
            {
                Id = CharacterId.Zia, DisplayName = "Zia",
                TitleFr = "La rebelle", TitleEn = "The Rebel",
                PersonalityFr = "Indépendante, audacieuse, sarcastique et confiante : elle adore les défis.",
                PersonalityEn = "Independent, bold, sarcastic and confident: she loves a challenge.",
                SignatureFr = "Essaie donc de me suivre !",
                SignatureEn = "Just try to keep up with me!",
                Track = TrackId.NeonCity,
                TrackNameFr = "Métropole néon", TrackNameEn = "Neon City",
                Power = CharacterPower.MagneticPull,
                PowerNameFr = "Aimant magnétique", PowerNameEn = "Magnetic Pull",
                PowerDescriptionFr = "Un aimant magnétique qui attire les pièces et bonus proches.",
                PowerDescriptionEn = "A magnetic pull that attracts nearby coins and bonuses.",
                Rarity = HeroRarity.Rare, UnlockCostStars = 750, UnlockCostGifts = 190,
                SpeedStat = 0.82f, JumpStat = 0.78f, PowerStat = 0.72f,
                PrimaryColor = DesignSystem.Hex(0x7C3AED),   // violet néon
                SecondaryColor = DesignSystem.Hex(0x43C8FF), // cyan
                AccentColor = DesignSystem.Hex(0xFF4FD8),    // magenta
                PanelColor = DesignSystem.Hex(0x5B21B6),
                Modifiers = new CharacterPowerModifiers
                {
                    SpeedMultiplier = 1.04f, JumpVelocityMultiplier = 1.02f,
                    ScoreMultiplier = 1.00f, AbilityDuration = 7f, AbilityCooldown = 5f,
                    ShieldCharges = 0, ShieldDuration = 0f,
                    MagnetRadius = 10f, MagnetDuration = 7f, GrappleRadius = 0f,
                    ExtraJumps = 0, SprintDuration = 0f, SprintSpeedMultiplier = 1f,
                    SprintInvincible = false, MysteryGiftChance = 0f, MysteryGiftValue = 0
                },
                Anim = new CharacterAnimProfile
                {
                    RunFrequency = 10.6f, Bounce = 0.95f, ArmSwing = 1.20f, LegSwing = 1.15f,
                    ForwardLean = 1.15f, SquashAmount = 1.05f, IdleEnergy = 1.35f,
                    CelebrateHop = 1.25f, SlideDrama = 1.10f, HeadBob = 1.25f
                },
                PhrasesFr = new[]
                {
                    "Essaie donc de me suivre !", "Trop facile.",
                    "Joli butin, non ?", "Ok, celui-là je l'ai pas vu.",
                    "La ville est à moi !"
                },
                PhrasesEn = new[]
                {
                    "Just try to keep up with me!", "Too easy.",
                    "Nice loot, right?", "Okay, didn't see that one.",
                    "This city is mine!"
                }
            },

            // ---------------- KAI, l'explorateur ----------------
            new CharacterDefinition
            {
                Id = CharacterId.Kai, DisplayName = "Kai",
                TitleFr = "L'explorateur", TitleEn = "The Explorer",
                PersonalityFr = "Curieux, intelligent, calme et observateur : il aime découvrir des secrets.",
                PersonalityEn = "Curious, smart, calm and observant: he loves uncovering secrets.",
                SignatureFr = "Chaque chemin cache un secret.",
                SignatureEn = "Every path hides a secret.",
                Track = TrackId.Jungle,
                TrackNameFr = "Jungle mystérieuse", TrackNameEn = "Mystic Jungle",
                Power = CharacterPower.Grapple,
                PowerNameFr = "Grappin", PowerNameEn = "Grapple",
                PowerDescriptionFr = "Un grappin qui récupère les récompenses à courte distance. Double saut passif.",
                PowerDescriptionEn = "A grapple that collects rewards at short range. Passive double jump.",
                Rarity = HeroRarity.Epic, UnlockCostStars = 1500, UnlockCostGifts = 380,
                SpeedStat = 0.68f, JumpStat = 0.90f, PowerStat = 0.80f,
                PrimaryColor = DesignSystem.Hex(0x1F9D66),   // vert jungle
                SecondaryColor = DesignSystem.Hex(0xC9B18C), // safari beige
                AccentColor = DesignSystem.Hex(0xF97316),    // orange
                PanelColor = DesignSystem.Hex(0x166534),
                Modifiers = new CharacterPowerModifiers
                {
                    SpeedMultiplier = 0.99f, JumpVelocityMultiplier = 1.06f,
                    ScoreMultiplier = 1.00f, AbilityDuration = 0.1f, AbilityCooldown = 6f,
                    ShieldCharges = 0, ShieldDuration = 0f,
                    MagnetRadius = 0f, MagnetDuration = 0f, GrappleRadius = 9f,
                    ExtraJumps = 1, SprintDuration = 0f, SprintSpeedMultiplier = 1f,
                    SprintInvincible = false, MysteryGiftChance = 0f, MysteryGiftValue = 0
                },
                Anim = new CharacterAnimProfile
                {
                    RunFrequency = 9.0f, Bounce = 0.90f, ArmSwing = 0.90f, LegSwing = 1.10f,
                    ForwardLean = 0.90f, SquashAmount = 0.95f, IdleEnergy = 0.80f,
                    CelebrateHop = 0.95f, SlideDrama = 0.95f, HeadBob = 0.85f
                },
                PhrasesFr = new[]
                {
                    "Chaque chemin cache un secret.", "Je l'avais repéré.",
                    "Grappin, à moi les cadeaux !", "La nature gagne cette manche.",
                    "Un secret de plus découvert !"
                },
                PhrasesEn = new[]
                {
                    "Every path hides a secret.", "I spotted that.",
                    "Grapple, gifts are mine!", "Nature wins this round.",
                    "Another secret uncovered!"
                }
            },

            // ---------------- AMIRA, la championne ----------------
            new CharacterDefinition
            {
                Id = CharacterId.Amira, DisplayName = "Amira",
                TitleFr = "La championne", TitleEn = "The Champion",
                PersonalityFr = "Ambitieuse, stratégique, disciplinée et optimiste : elle déteste abandonner.",
                PersonalityEn = "Ambitious, strategic, disciplined and optimistic: she hates giving up.",
                SignatureFr = "La ligne d'arrivée m'appartient !",
                SignatureEn = "The finish line is mine!",
                Track = TrackId.GoldenDesert,
                TrackNameFr = "Désert doré", TrackNameEn = "Golden Desert",
                Power = CharacterPower.GoldenSprint,
                PowerNameFr = "Sprint doré", PowerNameEn = "Golden Sprint",
                PowerDescriptionFr = "Une accélération qui traverse certains obstacles pendant quelques secondes.",
                PowerDescriptionEn = "A burst of speed that blasts through obstacles for a few seconds.",
                Rarity = HeroRarity.Champion, UnlockCostStars = 2500, UnlockCostGifts = 630,
                SpeedStat = 0.95f, JumpStat = 0.74f, PowerStat = 0.84f,
                PrimaryColor = DesignSystem.Hex(0xF97316),   // orange
                SecondaryColor = DesignSystem.Hex(0x14B8A6), // turquoise
                AccentColor = DesignSystem.Hex(0xFFC247),    // doré
                PanelColor = DesignSystem.Hex(0xC2410C),
                Modifiers = new CharacterPowerModifiers
                {
                    SpeedMultiplier = 1.06f, JumpVelocityMultiplier = 1.00f,
                    ScoreMultiplier = 1.25f, AbilityDuration = 4f, AbilityCooldown = 7f,
                    ShieldCharges = 0, ShieldDuration = 0f,
                    MagnetRadius = 0f, MagnetDuration = 0f, GrappleRadius = 0f,
                    ExtraJumps = 0, SprintDuration = 4f, SprintSpeedMultiplier = 1.40f,
                    SprintInvincible = true, MysteryGiftChance = 0f, MysteryGiftValue = 0
                },
                Anim = new CharacterAnimProfile
                {
                    RunFrequency = 11.0f, Bounce = 0.85f, ArmSwing = 1.25f, LegSwing = 1.25f,
                    ForwardLean = 1.30f, SquashAmount = 0.90f, IdleEnergy = 1.05f,
                    CelebrateHop = 1.10f, SlideDrama = 1.05f, HeadBob = 0.80f
                },
                PhrasesFr = new[]
                {
                    "La ligne d'arrivée m'appartient !", "Personne ne me rattrape !",
                    "Encore un trésor !", "Je reviendrai plus vite.",
                    "Championne, comme toujours !"
                },
                PhrasesEn = new[]
                {
                    "The finish line is mine!", "Nobody catches me!",
                    "Another treasure!", "I'll be back faster.",
                    "Champion, as always!"
                }
            },

            // ---------------- SANTA, le livreur de cadeaux ----------------
            new CharacterDefinition
            {
                Id = CharacterId.Santa, DisplayName = "Santa",
                TitleFr = "Le livreur de cadeaux", TitleEn = "The Gift Bringer",
                PersonalityFr = "Joyeux, généreux et malicieux : il distribue des cadeaux en courant, hotte pleine et rire contagieux.",
                PersonalityEn = "Jolly, generous and playful: he delivers gifts on the run, sack full and laughter contagious.",
                SignatureFr = "Ho ho ho, en route pour la tournée !",
                SignatureEn = "Ho ho ho, off on the gift run!",
                Track = TrackId.IceKingdom,
                TrackNameFr = "Royaume de glace", TrackNameEn = "Ice Kingdom",
                Power = CharacterPower.MysteryGift,
                PowerNameFr = "Cadeau mystère", PowerNameEn = "Mystery Gift",
                PowerDescriptionFr = "Attire les cadeaux proches et fait parfois jaillir un cadeau mystère de sa hotte.",
                PowerDescriptionEn = "Pulls nearby gifts in and sometimes pops a mystery gift out of his sack.",
                Rarity = HeroRarity.Legendary, UnlockCostStars = 5000, UnlockCostGifts = 1250,
                SpeedStat = 0.55f, JumpStat = 0.58f, PowerStat = 0.92f,
                PrimaryColor = DesignSystem.Hex(0xC81E2B),   // rouge premium
                SecondaryColor = DesignSystem.Hex(0xFFF8EC), // fourrure crème
                AccentColor = DesignSystem.Hex(0xFFC247),    // or
                PanelColor = DesignSystem.Hex(0x991B1B),
                Modifiers = new CharacterPowerModifiers
                {
                    SpeedMultiplier = 0.97f, JumpVelocityMultiplier = 0.97f,
                    ScoreMultiplier = 1.10f, AbilityDuration = 8f, AbilityCooldown = 8f,
                    ShieldCharges = 0, ShieldDuration = 0f,
                    MagnetRadius = 8f, MagnetDuration = 8f, GrappleRadius = 0f,
                    ExtraJumps = 0, SprintDuration = 0f, SprintSpeedMultiplier = 1f,
                    SprintInvincible = false, MysteryGiftChance = 0.18f, MysteryGiftValue = 5
                },
                Anim = new CharacterAnimProfile
                {
                    RunFrequency = 8.4f, Bounce = 1.20f, ArmSwing = 0.95f, LegSwing = 0.90f,
                    ForwardLean = 0.80f, SquashAmount = 1.30f, IdleEnergy = 0.95f,
                    CelebrateHop = 0.90f, SlideDrama = 1.20f, HeadBob = 1.05f
                },
                PhrasesFr = new[]
                {
                    "Ho ho ho, en route pour la tournée !", "Ho ho, quel frôlement !",
                    "Un cadeau de plus dans la hotte !", "Ho… la neige est douce, heureusement !",
                    "Ho ho ho, tournée réussie !"
                },
                PhrasesEn = new[]
                {
                    "Ho ho ho, off on the gift run!", "Ho ho, close one!",
                    "One more gift in the sack!", "Ho… good thing the snow is soft!",
                    "Ho ho ho, delivery complete!"
                }
            }
        };

        /// <summary>Les 5 définitions dans l'ordre d'affichage sélection.</summary>
        public static CharacterDefinition[] All
        {
            get
            {
                CharacterDefinition[] all = new CharacterDefinition[Count];
                for (int i = 0; i < Count; i++) all[i] = ById[(int)DisplayOrder[i]];
                return all;
            }
        }

        public static bool IsValid(CharacterId id)
        {
            int i = (int)id;
            return i >= 0 && i < Count;
        }

        /// <summary>Définition d'un personnage (repli Niko si id invalide).</summary>
        public static CharacterDefinition Get(CharacterId id)
        {
            return IsValid(id) ? ById[(int)id] : ById[0];
        }

        /// <summary>
        /// Pont legacy : HeroId équivalent pour GameManager/PlayerController/
        /// UIManager actuels. Santa n'existe pas dans HeroId : il emprunte
        /// Niko (même circuit Royaume de glace). Ne jamais caster Santa en
        /// HeroId directement.
        /// </summary>
        public static HeroId ToLegacyHero(CharacterId id)
        {
            switch (id)
            {
                case CharacterId.Zia: return HeroId.Zia;
                case CharacterId.Kai: return HeroId.Kai;
                case CharacterId.Amira: return HeroId.Amira;
                default: return HeroId.Niko; // Niko et Santa
            }
        }

        public static CharacterId FromLegacyHero(HeroId hero)
        {
            switch (hero)
            {
                case HeroId.Zia: return CharacterId.Zia;
                case HeroId.Kai: return CharacterId.Kai;
                case HeroId.Amira: return CharacterId.Amira;
                default: return CharacterId.Niko;
            }
        }

        /// <summary>True si ce personnage a un équivalent HeroId direct (tous sauf Santa).</summary>
        public static bool HasLegacyHero(CharacterId id)
        {
            return id != CharacterId.Santa && IsValid(id);
        }

        /// <summary>Id texte stable pour UI/sauvegarde : "niko", "santa", "zia", "kai", "amira".</summary>
        public static string IdString(CharacterId id)
        {
            return Get(id).DisplayName.ToLowerInvariant();
        }

        /// <summary>Parse un id texte (insensible à la casse). False si inconnu.</summary>
        public static bool TryParseId(string text, out CharacterId id)
        {
            id = CharacterId.Niko;
            if (string.IsNullOrEmpty(text)) return false;
            switch (text.Trim().ToLowerInvariant())
            {
                case "niko": id = CharacterId.Niko; return true;
                case "zia": id = CharacterId.Zia; return true;
                case "kai": id = CharacterId.Kai; return true;
                case "amira": id = CharacterId.Amira; return true;
                case "santa": id = CharacterId.Santa; return true;
                default: return false;
            }
        }
    }
}
