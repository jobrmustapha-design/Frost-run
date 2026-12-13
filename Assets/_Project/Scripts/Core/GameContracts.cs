using System;
using UnityEngine;

namespace PereNoelDash
{
    public enum HeroId { Niko = 0, Zia = 1, Kai = 2, Amira = 3 }
    public enum TrackId { IceKingdom = 0, NeonCity = 1, Jungle = 2, GoldenDesert = 3 }
    public enum AbilityType { IceShield, Magnet, Grapple, Sprint }
    public enum ObstacleAction { Jump, Slide, Dodge, Ramp }
    public enum GameState { Boot, Home, CharacterSelect, Shop, Missions, Settings, Help, Countdown, Playing, Paused, GameOver }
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
                SkyColor = DesignSystem.Hex(0x0B1E4B), FogColor = DesignSystem.Hex(0x274B7A), GroundColor = DesignSystem.Hex(0xDCEFFF),
                LaneColor = DesignSystem.Hex(0x9FD8FF), AccentColor = DesignSystem.CoralRed, SunColor = DesignSystem.Hex(0xFFE3B3), BaseSpeed = 11f, MaxSpeed = 25f },
            new TrackDefinition { Id = TrackId.NeonCity, DisplayNameFr = "Métropole néon", DisplayNameEn = "Neon City",
                MechanicFr = "Zones d'accélération lumineuses : boost et bonus.", MechanicEn = "Glowing speed zones grant boost and bonus points.",
                SkyColor = DesignSystem.Hex(0x12082E), FogColor = DesignSystem.Hex(0x2A1454), GroundColor = DesignSystem.Hex(0x1B2340),
                LaneColor = DesignSystem.ElectricCyan, AccentColor = DesignSystem.Hex(0xFF4FD8), SunColor = DesignSystem.Hex(0xBFE9FF), BaseSpeed = 12f, MaxSpeed = 27f },
            new TrackDefinition { Id = TrackId.Jungle, DisplayNameFr = "Jungle mystérieuse", DisplayNameEn = "Mystic Jungle",
                MechanicFr = "Trésors dorés cachés, très précieux.", MechanicEn = "Hidden golden treasures worth a fortune.",
                SkyColor = DesignSystem.Hex(0x073B2A), FogColor = DesignSystem.Hex(0x14532D), GroundColor = DesignSystem.Hex(0x2F6B3A),
                LaneColor = DesignSystem.Hex(0xD9B36A), AccentColor = DesignSystem.PremiumGold, SunColor = DesignSystem.Hex(0xFFF0B3), BaseSpeed = 11.5f, MaxSpeed = 26f },
            new TrackDefinition { Id = TrackId.GoldenDesert, DisplayNameFr = "Désert doré", DisplayNameEn = "Golden Desert",
                MechanicFr = "Rafales de vent annoncées par une flèche.", MechanicEn = "Wind gusts are announced by an arrow.",
                SkyColor = DesignSystem.Hex(0x3B1D5E), FogColor = DesignSystem.Hex(0xB45309), GroundColor = DesignSystem.Hex(0xE7B958),
                LaneColor = DesignSystem.Hex(0xFFF3C4), AccentColor = DesignSystem.Hex(0x14B8A6), SunColor = DesignSystem.Hex(0xFFD9A0), BaseSpeed = 12f, MaxSpeed = 27f },
        };

        public static HeroDefinition Hero(HeroId id) { return Heroes[(int)id]; }
        public static TrackDefinition Track(TrackId id) { return Tracks[(int)id]; }
    }
}
