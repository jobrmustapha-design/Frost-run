using System;

namespace PereNoelDash
{
    /// <summary>Effet compagnon d'un pouvoir MYTHIQUE ELARUSH, accordé en
    /// plus du pouvoir actif legacy (proxy) au moment de l'activation :
    /// Elaphe = aimant simultané au dash étoilé, Arsalan = 2e charge de
    /// bouclier comète. None pour les 5 autres héros.</summary>
    public enum MythicCompanion
    {
        None = 0,
        Magnet = 1, // Elaphe (StarDash)
        Shield = 2  // Arsalan (CometShield)
    }

    /// <summary>
    /// Logique PURE des pouvoirs héros (aucune dépendance UnityEngine,
    /// testable par tools/logic-tests comme CollisionLogic) : traduit les
    /// CharacterPowerModifiers du CharacterCatalog — source unique de
    /// vérité — en valeurs gameplay bornées anti-abus.
    ///
    /// Règles :
    ///  - le catalogue prime ; la valeur legacy (GameCatalog.Hero) ne sert
    ///    que de repli si le modificateur est absent (0 / NaN) ;
    ///  - tout multiplicateur absent vaut 1, jamais 0 (un struct par
    ///    défaut ne doit ni figer ni booster le héros) ;
    ///  - bornes dures : un réglage catalogue/OWNER aberrant ne peut ni
    ///    supprimer le cooldown (spam de pouvoir), ni rendre le dash
    ///    quasi permanent, ni empiler les charges de bouclier.
    /// PlayerController applique ces valeurs ; EffectsManager lit
    /// TrailBlend01 pour les traînées mythiques.
    /// </summary>
    public static class HeroPowerLogic
    {
        // Bornes anti-abus (valeurs catalogue actuelles largement dedans :
        // durées 0,1..8 s, cooldowns 4..8 s, bouclier 8..14 s).
        public const float MinAbilityDuration = 0.1f;
        public const float MaxAbilityDuration = 12f;
        public const float MinAbilityCooldown = 1f;
        public const float MaxAbilityCooldown = 30f;
        public const float MaxShieldTimer = 20f;
        public const float MinMagnetRadius = 3f;
        public const float MaxMagnetRadius = 14f;
        public const int MaxShieldChargesCap = 3;
        public const int MaxExtraJumpsCap = 3;

        private static bool Usable(float value)
        {
            return value > 0f && !float.IsNaN(value)
                && !float.IsInfinity(value);
        }

        private static float Clamp(float value, float min, float max)
        {
            if (float.IsNaN(value)) return min;
            return value < min ? min : (value > max ? max : value);
        }

        /// <summary>Multiplicateur sûr : absent (0/NaN) = 1, borné.</summary>
        public static float Multiplier(float value, float min, float max)
        {
            return Usable(value) ? Clamp(value, min, max) : 1f;
        }

        /// <summary>Durée du pouvoir actif : catalogue, repli legacy.</summary>
        public static float AbilityDuration(
            CharacterPowerModifiers mods, float legacyDuration)
        {
            float value = Usable(mods.AbilityDuration)
                ? mods.AbilityDuration : legacyDuration;
            return Clamp(value, MinAbilityDuration, MaxAbilityDuration);
        }

        /// <summary>Cooldown du pouvoir actif : catalogue, repli legacy,
        /// jamais sous 1 s (anti-spam même si le catalogue dit 0).</summary>
        public static float AbilityCooldown(
            CharacterPowerModifiers mods, float legacyCooldown)
        {
            float value = Usable(mods.AbilityCooldown)
                ? mods.AbilityCooldown : legacyCooldown;
            return Clamp(value, MinAbilityCooldown, MaxAbilityCooldown);
        }

        /// <summary>
        /// Timer d'une charge de bouclier de capacité : le plus long de
        /// la durée d'activation et de ShieldDuration catalogue
        /// (Arsalan : activation 8 s, bouclier comète 14 s ; Niko :
        /// 8 s / 8 s, inchangé). La recharge de la jauge reste pilotée
        /// par AbilityDuration côté PlayerController.
        /// </summary>
        public static float ShieldTimer(
            CharacterPowerModifiers mods, float legacyDuration)
        {
            float value = AbilityDuration(mods, legacyDuration);
            if (Usable(mods.ShieldDuration))
                value = Math.Max(value, mods.ShieldDuration);
            return Clamp(value, MinAbilityDuration, MaxShieldTimer);
        }

        /// <summary>Charges de bouclier promises par le catalogue,
        /// bornées (Niko 1, Arsalan 2).</summary>
        public static int MaxShieldCharges(CharacterPowerModifiers mods)
        {
            int charges = mods.ShieldCharges;
            if (charges < 0) charges = 0;
            return charges > MaxShieldChargesCap
                ? MaxShieldChargesCap : charges;
        }

        /// <summary>
        /// Charges de bouclier réellement actives : une par source
        /// (timer de capacité + timer power-up compagnon/ramassé).
        /// ConsumeShield n'en consomme qu'une par choc, donc Arsalan
        /// absorbe bien 2 chocs distincts, jamais 3 par réactivation :
        /// réactiver rafraîchit les mêmes sources (max), sans empiler.
        /// </summary>
        public static int ActiveShieldCharges(
            bool abilityShieldActive, bool powerUpShieldActive)
        {
            return (abilityShieldActive ? 1 : 0)
                + (powerUpShieldActive ? 1 : 0);
        }

        /// <summary>Rayon d'aimant catalogue (Elaphe 9, Zia 10, Santa 8),
        /// repli power-up générique si le héros n'a pas d'aimant.</summary>
        public static float MagnetRadius(
            CharacterPowerModifiers mods, float fallbackRadius)
        {
            float value = Usable(mods.MagnetRadius)
                ? mods.MagnetRadius : fallbackRadius;
            return Clamp(value, MinMagnetRadius, MaxMagnetRadius);
        }

        /// <summary>Durée d'aimant catalogue (Elaphe 9 s), repli sinon.</summary>
        public static float MagnetDuration(
            CharacterPowerModifiers mods, float fallbackDuration)
        {
            float value = Usable(mods.MagnetDuration)
                ? mods.MagnetDuration : fallbackDuration;
            return Clamp(value, MinAbilityDuration, MaxShieldTimer);
        }

        /// <summary>Vélocité de saut réelle : base (ou bottes) ×
        /// JumpVelocityMultiplier catalogue borné (Elaphe 1,04,
        /// Arsalan 1,08, Kai 1,06, Santa 0,97).</summary>
        public static float JumpVelocity(
            float baseVelocity, CharacterPowerModifiers mods)
        {
            return baseVelocity
                * Multiplier(mods.JumpVelocityMultiplier, 0.8f, 1.25f);
        }

        /// <summary>Sauts en l'air disponibles : passif personnage
        /// (Kai/Arsalan ExtraJumps = 1) + power-up double saut + skate,
        /// bornés. Le compteur d'utilisation vit dans PlayerController
        /// et se réinitialise à l'atterrissage / départ / reprise.</summary>
        public static int ExtraJumps(CharacterPowerModifiers mods,
            bool doubleJumpPowerUp, bool skate)
        {
            int extra = mods.ExtraJumps;
            if (extra < 0) extra = 0;
            if (doubleJumpPowerUp) extra += 1;
            if (skate) extra += 1;
            return extra > MaxExtraJumpsCap ? MaxExtraJumpsCap : extra;
        }

        /// <summary>Facteur de vitesse de base du personnage
        /// (Elaphe 1,08, Arsalan 1,03, Amira 1,06, Santa 0,97).
        /// À multiplier à la vitesse de progression (GameManager).</summary>
        public static float BaseSpeedFactor(CharacterPowerModifiers mods)
        {
            return Multiplier(mods.SpeedMultiplier, 0.85f, 1.20f);
        }

        /// <summary>
        /// Ratio à appliquer EN PLUS du facteur sprint historique de
        /// GameManager (1,4) pendant le sprint/dash du héros :
        /// Elaphe 1,45/1,4 ≈ 1,036, Amira 1,40/1,4 = 1 (inchangée).
        /// Hors sprint héros (fusée, véhicule, turbo) : 1, aucun effet.
        /// </summary>
        public static float HeroSprintRatio(
            CharacterPowerModifiers mods, bool heroSprinting,
            float legacySprintFactor)
        {
            if (!heroSprinting || !Usable(legacySprintFactor)) return 1f;
            float sprint = Multiplier(mods.SprintSpeedMultiplier, 1f, 1.60f);
            return Clamp(sprint / legacySprintFactor, 0.9f, 1.15f);
        }

        /// <summary>Facteur de score du personnage (Elaphe 1,15,
        /// Arsalan 1,10, Amira 1,25), borné anti-inflation.</summary>
        public static float ScoreFactor(CharacterPowerModifiers mods)
        {
            return Multiplier(mods.ScoreMultiplier, 0.8f, 1.5f);
        }

        /// <summary>Effet compagnon du héros sélectionné.</summary>
        public static MythicCompanion CompanionFor(CharacterId id)
        {
            switch (id)
            {
                case CharacterId.Elaphe: return MythicCompanion.Magnet;
                case CharacterId.Arsalan: return MythicCompanion.Shield;
                default: return MythicCompanion.None;
            }
        }

        /// <summary>True si ce grant (aimant/bouclier) est l'effet
        /// compagnon du héros mythique, pas un ramassage ordinaire :
        /// il doit alors suivre les durées catalogue, sans phrase ni
        /// son de power-up ramassé.</summary>
        public static bool IsCompanionGrant(
            CharacterId id, MythicCompanion grant)
        {
            return grant != MythicCompanion.None
                && CompanionFor(id) == grant;
        }

        /// <summary>Durée catalogue de l'effet compagnon :
        /// aimant d'Elaphe = MagnetDuration (9 s), 2e charge
        /// d'Arsalan = ShieldDuration (14 s).</summary>
        public static float CompanionDuration(
            CharacterPowerModifiers mods, MythicCompanion companion)
        {
            switch (companion)
            {
                case MythicCompanion.Magnet:
                    return MagnetDuration(mods, 9f);
                case MythicCompanion.Shield:
                    return Clamp(
                        Usable(mods.ShieldDuration)
                            ? mods.ShieldDuration : 14f,
                        MinAbilityDuration, MaxShieldTimer);
                default:
                    return 0f;
            }
        }

        /// <summary>
        /// Phase 0..1 d'alternance des traînées mythiques (rose ↔
        /// turquoise Elaphe, bleu ↔ orange Arsalan) : sinusoïde douce
        /// ~1,4 Hz, déterministe, bornée.
        /// </summary>
        public static float TrailBlend01(float timeSeconds)
        {
            double phase = Math.Sin(timeSeconds * 8.8) * 0.5 + 0.5;
            if (double.IsNaN(phase)) return 0f;
            return phase < 0.0 ? 0f : (phase > 1.0 ? 1f : (float)phase);
        }
    }
}
