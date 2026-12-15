using System;
using UnityEngine;

namespace PereNoelDash
{
    public enum HeroId { Niko = 0, Zia = 1, Kai = 2, Amira = 3 }
    // 11 circuits sélectionnables (9 V2.0 + 2 VIP ELARUSH). Les indices
    // existants sont historiques (sauvegardes / surcharges OWNER) : ne
    // jamais les renuméroter, ajouter uniquement en fin d'enum.
    public enum TrackId
    {
        IceKingdom = 0,       // Royaume de glace (neige)
        NeonCity = 1,         // Ville futuriste (pluie néons)
        Jungle = 2,           // Jungle tropicale (pluie)
        GoldenDesert = 3,     // Désert doré (soleil / vent de sable)
        ChristmasVillage = 4, // Village de Noël (neige occasionnelle)
        EnchantedForest = 5,  // Forêt enchantée (brume / feuilles)
        TropicalIsland = 6,   // Île tropicale (soleil / averses)
        VolcanoKingdom = 7,   // Royaume volcanique (cendres / fumée)
        FantasyMountains = 8, // Montagnes fantastiques (brouillard / vent)
        Paris = 9,            // Paris VIP (ELAPHE, crépuscule doré, sans neige)
        NewYork = 10,         // New York VIP (ARSALAN, jour bleuté, sans neige)
    }
    public enum AbilityType { IceShield, Magnet, Grapple, Sprint }
    public enum ObstacleAction { Jump, Slide, Dodge, Ramp }
    // CircuitSelect ajouté en fin d'enum (V2.0) pour ne pas décaler les
    // valeurs existantes.
    public enum GameState { Boot, Home, CharacterSelect, Shop, Missions, Settings, Help, Countdown, Playing, Paused, GameOver, CircuitSelect }
    public enum CollectibleType { Gift, Star, GoldenGift, PowerUp }
    public enum PowerUpType { None, Boots, ScoreX2, Shield, Magnet }

    public static class DesignSystem
    {
        public static readonly Color MidnightNavy = Hex(0x101A38);
        public static readonly Color DeepBlue = Hex(0x192B54);
        public static readonly Color ElectricCyan = Hex(0x43C8FF);
        public static readonly Color PremiumGold = Hex(0xFFC247);
        public static readonly Color CoralRed = Hex(0xFF4655);
        public static readonly Color SuccessGreen = Hex(0x37D995);
        public static readonly Color SoftWhite = Hex(0xFFF8EC);
        public static readonly Color MutedBlue = Hex(0x8297BE);
        public static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }
        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }
    }

    [Serializable]
    public class HeroDefinition
    {
        public HeroId Id; public string DisplayName; public string Archetype;
        public string PersonalityFr; public string PersonalityEn;
        public TrackId Track; public AbilityType Ability;
        public string AbilityNameFr; public string AbilityNameEn;
        public string AbilityDescriptionFr; public string AbilityDescriptionEn;
        public float AbilityDuration = 6f; public float AbilityCooldown = 4f;
        public Color PrimaryColor; public Color SecondaryColor; public Color AccentColor;
        public string[] PhrasesFr; public string[] PhrasesEn;
    }

    [Serializable]
    public class TrackDefinition
    {
        public TrackId Id; public string DisplayNameFr; public string DisplayNameEn;
        public string MechanicFr; public string MechanicEn;
        public Color SkyColor; public Color FogColor; public Color GroundColor;
        public Color LaneColor; public Color AccentColor; public Color SunColor;
        public float BaseSpeed = 11f; public float MaxSpeed = 26f;
        /// <summary>0 = nuit, 1 = plein jour (revue visuelle P1 : les
        /// circuits diurnes ne doivent pas être rendus avec
        /// l'atmosphère nuit). Pilote soleil/ambiance/brouillard.</summary>
        public float DayFactor;
    }

    public static class GameCatalog
    {
        public static readonly HeroDefinition[] Heroes =
        {
            new HeroDefinition { Id = HeroId.Niko, DisplayName = "Niko", Archetype = "Le téméraire",
                PersonalityFr = "Courageux, drôle et impulsif : il fonce avant de réfléchir !",
                PersonalityEn = "Brave, funny and impulsive: he dashes first, thinks later!",
                Track = TrackId.IceKingdom, Ability = AbilityType.IceShield,
                AbilityNameFr = "Bouclier de glace", AbilityNameEn = "Ice Shield",
                AbilityDescriptionFr = "Te protège d'une collision.", AbilityDescriptionEn = "Protects you from one crash.",
                AbilityDuration = 8f, PrimaryColor = DesignSystem.Hex(0xD62839), SecondaryColor = DesignSystem.Hex(0x2B6CB0), AccentColor = DesignSystem.PremiumGold,
                PhrasesFr = new[]{"C'est parti pour la tournée !","Ho ho ho, quel frôlement !","Un cadeau de plus !","Aïe… la neige amortit !"},
                PhrasesEn = new[]{"Time for the gift run!","Ho ho ho, close one!","One more gift!","Ouch… snow breaks the fall!"} },
            new HeroDefinition { Id = HeroId.Zia, DisplayName = "Zia", Archetype = "La rebelle",
                PersonalityFr = "Indépendante, audacieuse et sarcastique. Elle adore les défis.",
                PersonalityEn = "Independent, bold and sarcastic. She loves a challenge.",
                Track = TrackId.NeonCity, Ability = AbilityType.Magnet,
                AbilityNameFr = "Aimant magnétique", AbilityNameEn = "Magnetic Pull",
                AbilityDescriptionFr = "Attire cadeaux et étoiles proches.", AbilityDescriptionEn = "Pulls nearby gifts and stars to you.",
                AbilityDuration = 7f, PrimaryColor = DesignSystem.Hex(0x7C3AED), SecondaryColor = DesignSystem.ElectricCyan, AccentColor = DesignSystem.Hex(0xFF4FD8),
                PhrasesFr = new[]{"La ville est à moi.","Trop facile.","Joli butin, non ?","Ok, celui-là je l'ai pas vu."},
                PhrasesEn = new[]{"This city is mine.","Too easy.","Nice loot, right?","Okay, didn't see that one."} },
            new HeroDefinition { Id = HeroId.Kai, DisplayName = "Kai", Archetype = "L'explorateur",
                PersonalityFr = "Curieux, calme et observateur. Il connaît tous les secrets.",
                PersonalityEn = "Curious, calm and observant. He knows every secret.",
                Track = TrackId.Jungle, Ability = AbilityType.Grapple,
                AbilityNameFr = "Grappin", AbilityNameEn = "Grapple",
                AbilityDescriptionFr = "Récupère tous les trésors visibles.", AbilityDescriptionEn = "Collects every visible treasure.",
                AbilityDuration = 0.1f, PrimaryColor = DesignSystem.Hex(0x1F9D66), SecondaryColor = DesignSystem.Hex(0x8B5E34), AccentColor = DesignSystem.PremiumGold,
                PhrasesFr = new[]{"La jungle garde ses trésors…","Je l'avais repéré.","Grappin, à moi les cadeaux !","La nature gagne cette manche."},
                PhrasesEn = new[]{"The jungle hides its treasures…","I spotted that.","Grapple, gifts are mine!","Nature wins this round."} },
            new HeroDefinition { Id = HeroId.Amira, DisplayName = "Amira", Archetype = "La championne",
                PersonalityFr = "Ambitieuse, disciplinée et optimiste. Elle n'abandonne jamais.",
                PersonalityEn = "Ambitious, disciplined and optimistic. She never gives up.",
                Track = TrackId.GoldenDesert, Ability = AbilityType.Sprint,
                AbilityNameFr = "Sprint doré", AbilityNameEn = "Golden Sprint",
                AbilityDescriptionFr = "Fonce à travers les obstacles.", AbilityDescriptionEn = "Blast through obstacles.",
                AbilityDuration = 4f, PrimaryColor = DesignSystem.Hex(0xF97316), SecondaryColor = DesignSystem.PremiumGold, AccentColor = DesignSystem.Hex(0x14B8A6),
                PhrasesFr = new[]{"Personne ne me rattrape !","Le désert est ma piste.","Encore un trésor !","Je reviendrai plus vite."},
                PhrasesEn = new[]{"Nobody catches me!","The desert is my track.","Another treasure!","I'll be back faster."} },
        };

        public static readonly TrackDefinition[] Tracks =
        {
            new TrackDefinition { Id = TrackId.IceKingdom, DisplayNameFr = "Royaume de glace", DisplayNameEn = "Ice Kingdom",
                MechanicFr = "Plaques de glace annoncées : la voie glisse légèrement.", MechanicEn = "Announced ice patches make lane changes slide.",
                SkyColor = DesignSystem.Hex(0x0B1E4B), FogColor = DesignSystem.Hex(0x274B7A), GroundColor = DesignSystem.Hex(0xB9D4F2),
                LaneColor = DesignSystem.Hex(0x9FD8FF), AccentColor = DesignSystem.CoralRed, SunColor = DesignSystem.Hex(0xFFE3B3), BaseSpeed = 11f, MaxSpeed = 25f },
            new TrackDefinition { Id = TrackId.NeonCity, DisplayNameFr = "Ville futuriste", DisplayNameEn = "Future City",
                MechanicFr = "Zones d'accélération lumineuses : boost et bonus.", MechanicEn = "Glowing speed zones grant boost and bonus points.",
                SkyColor = DesignSystem.Hex(0x12082E), FogColor = DesignSystem.Hex(0x2A1454), GroundColor = DesignSystem.Hex(0x1B2340),
                LaneColor = DesignSystem.ElectricCyan, AccentColor = DesignSystem.Hex(0xFF4FD8), SunColor = DesignSystem.Hex(0xBFE9FF), BaseSpeed = 12f, MaxSpeed = 27f },
            new TrackDefinition { Id = TrackId.Jungle, DisplayNameFr = "Jungle tropicale", DisplayNameEn = "Tropical Jungle",
                MechanicFr = "Trésors dorés cachés, très précieux.", MechanicEn = "Hidden golden treasures worth a fortune.",
                SkyColor = DesignSystem.Hex(0x073B2A), FogColor = DesignSystem.Hex(0x14532D), GroundColor = DesignSystem.Hex(0x2F6B3A),
                LaneColor = DesignSystem.Hex(0xD9B36A), AccentColor = DesignSystem.PremiumGold, SunColor = DesignSystem.Hex(0xFFF0B3), BaseSpeed = 11.5f, MaxSpeed = 26f, DayFactor = 0.55f },
            new TrackDefinition { Id = TrackId.GoldenDesert, DisplayNameFr = "Désert doré", DisplayNameEn = "Golden Desert",
                MechanicFr = "Rafales de vent annoncées par une flèche.", MechanicEn = "Wind gusts are announced by an arrow.",
                SkyColor = DesignSystem.Hex(0x3E7CB1), FogColor = DesignSystem.Hex(0xD9903F), GroundColor = DesignSystem.Hex(0xE7B958),
                LaneColor = DesignSystem.Hex(0xFFF3C4), AccentColor = DesignSystem.Hex(0x14B8A6), SunColor = DesignSystem.Hex(0xFFD9A0), BaseSpeed = 12f, MaxSpeed = 27f, DayFactor = 1f },
            new TrackDefinition { Id = TrackId.ChristmasVillage, DisplayNameFr = "Village de Noël", DisplayNameEn = "Christmas Village",
                MechanicFr = "Marché de Noël : cadeaux bonus et neige occasionnelle.", MechanicEn = "Christmas market: bonus gifts and occasional snow.",
                SkyColor = DesignSystem.Hex(0x16264F), FogColor = DesignSystem.Hex(0x2A4470), GroundColor = DesignSystem.Hex(0xC7DDF2),
                LaneColor = DesignSystem.Hex(0xF2C063), AccentColor = DesignSystem.CoralRed, SunColor = DesignSystem.Hex(0xFFE3B3), BaseSpeed = 10.5f, MaxSpeed = 24f },
            new TrackDefinition { Id = TrackId.EnchantedForest, DisplayNameFr = "Forêt enchantée", DisplayNameEn = "Enchanted Forest",
                MechanicFr = "Brume magique : les champignons lumineux guident la voie.", MechanicEn = "Magic mist: glowing mushrooms light the way.",
                SkyColor = DesignSystem.Hex(0x0A2E33), FogColor = DesignSystem.Hex(0x1C4A44), GroundColor = DesignSystem.Hex(0x1E4D33),
                LaneColor = DesignSystem.Hex(0x7CF2C8), AccentColor = DesignSystem.Hex(0xB388FF), SunColor = DesignSystem.Hex(0xCFFFE8), BaseSpeed = 11f, MaxSpeed = 25.5f },
            new TrackDefinition { Id = TrackId.TropicalIsland, DisplayNameFr = "Île tropicale", DisplayNameEn = "Tropical Island",
                MechanicFr = "Plages et port : zones d'élan le long de l'océan.", MechanicEn = "Beaches and harbour: boost zones along the ocean.",
                SkyColor = DesignSystem.Hex(0x1B6FA8), FogColor = DesignSystem.Hex(0x7FC4DE), GroundColor = DesignSystem.Hex(0xF0D9A0),
                LaneColor = DesignSystem.Hex(0xFFF3C4), AccentColor = DesignSystem.Hex(0xFF7A59), SunColor = DesignSystem.Hex(0xFFF2C4), BaseSpeed = 11.5f, MaxSpeed = 26.5f, DayFactor = 1f },
            new TrackDefinition { Id = TrackId.VolcanoKingdom, DisplayNameFr = "Royaume volcanique", DisplayNameEn = "Volcano Kingdom",
                MechanicFr = "Ponts de lave : boost brûlant, cendres dans l'air.", MechanicEn = "Lava bridges: fiery boost, ash in the air.",
                SkyColor = DesignSystem.Hex(0x2B0F14), FogColor = DesignSystem.Hex(0x4A1E1E), GroundColor = DesignSystem.Hex(0x33262B),
                LaneColor = DesignSystem.Hex(0xFFB347), AccentColor = DesignSystem.Hex(0xFF5A2A), SunColor = DesignSystem.Hex(0xFF9A5C), BaseSpeed = 12.5f, MaxSpeed = 28.5f },
            new TrackDefinition { Id = TrackId.FantasyMountains, DisplayNameFr = "Montagnes fantastiques", DisplayNameEn = "Fantasy Mountains",
                MechanicFr = "Sommets et grottes : rafales de vent annoncées.", MechanicEn = "Peaks and caves: announced wind gusts.",
                SkyColor = DesignSystem.Hex(0x2A3E6E), FogColor = DesignSystem.Hex(0x5A74A8), GroundColor = DesignSystem.Hex(0x6E7F5E),
                LaneColor = DesignSystem.Hex(0xFFE9A8), AccentColor = DesignSystem.Hex(0x8FE3FF), SunColor = DesignSystem.Hex(0xFFE8C4), BaseSpeed = 12f, MaxSpeed = 28f, DayFactor = 0.45f },
            // Circuits VIP ELARUSH (Club/Lifetime, voir CircuitCatalog) :
            // Paris = crépuscule doré (DayFactor bas mais ciel chaud,
            // jamais de neige), New York = plein jour bleuté.
            new TrackDefinition { Id = TrackId.Paris, DisplayNameFr = "Paris", DisplayNameEn = "Paris",
                MechanicFr = "Circuit VIP d'ELAPHE : quais de Seine, ponts et avenues haussmanniennes au crépuscule doré.", MechanicEn = "ELAPHE's VIP track: Seine quays, bridges and Haussmann avenues at golden dusk.",
                SkyColor = DesignSystem.Hex(0x3A2A5E), FogColor = DesignSystem.Hex(0x8A5A6E), GroundColor = DesignSystem.Hex(0x6E5A52),
                LaneColor = DesignSystem.Hex(0xFFE3B3), AccentColor = DesignSystem.PremiumGold, SunColor = DesignSystem.Hex(0xFFB36B), BaseSpeed = 12f, MaxSpeed = 27.5f, DayFactor = 0.35f },
            new TrackDefinition { Id = TrackId.NewYork, DisplayNameFr = "New York", DisplayNameEn = "New York",
                MechanicFr = "Circuit VIP d'ARSALAN : avenues, taxis jaunes et pont suspendu sous un jour bleuté.", MechanicEn = "ARSALAN's VIP track: avenues, yellow cabs and a suspension bridge in blue daylight.",
                SkyColor = DesignSystem.Hex(0x2E6FB8), FogColor = DesignSystem.Hex(0x8FB8D8), GroundColor = DesignSystem.Hex(0x5A6470),
                LaneColor = DesignSystem.Hex(0xFFF3C4), AccentColor = DesignSystem.Hex(0xFFC61A), SunColor = DesignSystem.Hex(0xFFF6E0), BaseSpeed = 12.5f, MaxSpeed = 28.5f, DayFactor = 0.9f },
        };

        public static HeroDefinition Hero(HeroId id) { return Heroes[(int)id]; }
        public static TrackDefinition Track(TrackId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Tracks.Length) index = 0;
            return Tracks[index];
        }
    }
}
