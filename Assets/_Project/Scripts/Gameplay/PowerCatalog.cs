using System;

namespace PereNoelDash
{
    /// <summary>Effets gameplay portés par une entrée du catalogue V4.
    /// Sert à prouver la couverture du cahier des charges (tests) et à
    /// filtrer la boutique par famille d'effet.</summary>
    [Flags]
    public enum PowerEffect
    {
        None = 0,
        Acceleration = 1,   // propulsion soutenue (fusée)
        Turbo = 2,          // rafale courte + invincibilité brève
        Shield = 4,         // absorbe un choc
        Magnet = 8,         // attire pièces/cadeaux
        DoubleJump = 16,    // second saut en l'air
        Flight = 32,        // vol au-dessus des obstacles
        SlowTime = 64,      // ralenti du temps (réaction)
        Resurrection = 128, // annule une capture (charge)
        Protection = 256,   // invincibilité temporaire (cassables)
        Multiplier = 512,   // score x2
        SuperJump = 1024,   // sauts plus hauts
        AbsorbCrash = 2048  // véhicule qui encaisse un crash
    }

    /// <summary>
    /// Une entrée du catalogue véhicules / super-pouvoirs V4.
    /// Id = clé stable boutique + PlayerPrefs "pnd_upgrade_&lt;id&gt;"
    /// (les 4 ids historiques magnet/shield/boots/score_x2 sont conservés :
    /// les niveaux déjà achetés par les joueurs restent valides).
    /// FrostType = (int)FrostPowerUpType du pickup correspondant
    /// (PowerUpManager fait la conversion vérifiée par le compilateur).
    /// </summary>
    public struct PowerCatalogEntry
    {
        public string Id;
        public bool IsVehicle;
        public string NameFr;
        public string NameEn;
        public string DescFr;
        public string DescEn;
        public PowerEffect Effects;
        public float BaseDuration;      // s au niveau 0 (0 = charge instantanée)
        public int BaseUses;            // charges par activation / par course
        public int ExtraUseAtLevel1;    // niveau donnant +1 charge (0 = jamais)
        public int ExtraUseAtLevel2;    // niveau donnant encore +1 charge
        public float CostScale;         // multiplicateur de la grille de prix
        public float UnlockDistance;    // meilleure distance conseillée (affichage boutique)
        public int SpawnWeight;         // poids relatif d'apparition en course (gratuit)
        public int FrostType;           // (int)FrostPowerUpType
        public bool EffectWired;        // effet réel branché en jeu (jamais décoratif)
    }

    /// <summary>
    /// CATALOGUE VÉHICULES / SUPER-POUVOIRS V4 (données pures, testées).
    ///
    /// Véhicules : trottinette, hoverboard, skate, moto, véhicule volant,
    /// mini-avion, jetpack. Pouvoirs : accélération, turbo, bouclier,
    /// aimant, double saut, vol (véhicules volants), ralenti du temps,
    /// résurrection, protection, multiplicateur, super saut.
    ///
    /// ÉQUILIBRE GRATUIT :
    ///  - Chaque entrée apparaît gratuitement en course (SpawnWeight &gt; 0,
    ///    TrackManager.PlacePowerUp) et son effet est COMPLET au niveau 0.
    ///  - Les améliorations (5 niveaux, étoiles du jeu uniquement, grille
    ///    historique 300/600/1000/1600/2500 x CostScale) n'ajoutent que
    ///    +15 % de durée par niveau (plafond +75 %) et, pour la moto et la
    ///    résurrection, une charge supplémentaire aux niveaux 3 et 5.
    ///    Aucun contenu de gameplay n'est verrouillé derrière un paiement.
    ///  - Aucun achat automatique : le catalogue ne débite rien. La
    ///    boutique (UI) confirme, débite EconomyManager, puis écrit le
    ///    niveau via UiIntegration.SetUpgradeLevel(id, niveau) existant.
    ///
    /// API boutique/HUD : All, Count, Get(id), TryGet(id, out entry),
    /// DurationAt(entry, level), UsesAt(entry, level),
    /// CostToNext(entry, level), IsMaxed(entry, level), MaxLevel.
    /// Le niveau possédé se lit via PlayerPrefs "pnd_upgrade_&lt;id&gt;"
    /// (PowerUpManager.UpgradeLevelOf, côté Unity).
    /// </summary>
    public static class PowerCatalog
    {
        public const int MaxLevel = 5;
        /// <summary>Durée de base de TOUS les véhicules (trottinette,
        /// hoverboard, skate, moto, véhicule volant, mini-avion,
        /// jetpack) : 15 s, countdown HUD 15..0 (demande Mustapha,
        /// corrective DEV super-pouvoirs). Les améliorations boutique
        /// ajoutent ensuite +15 %/niveau comme le reste du catalogue.</summary>
        public const float VehicleDurationSeconds = 15f;
        /// <summary>+15 % de durée par niveau (règle historique boutique).</summary>
        public const float DurationBonusPerLevel = 0.15f;
        /// <summary>Grille de prix historique (étoiles), niveaux 0-&gt;1 .. 4-&gt;5.</summary>
        private static readonly int[] BaseUpgradeCosts =
            { 300, 600, 1000, 1600, 2500 };

        // Valeurs (int)FrostPowerUpType — synchronisées par
        // PowerUpManager.CatalogIdOf (switch vérifié à la compilation).
        private const int FrostMagnet = 1;
        private const int FrostIceShield = 2;
        private const int FrostSuperJump = 3;
        private const int FrostChristmasRocket = 4;
        private const int FrostScoreX2 = 5;
        private const int FrostInvincibility = 7;
        private const int FrostHoverboard = 8;
        private const int FrostJetpackPlane = 9;
        private const int FrostScooter = 10;
        private const int FrostSkate = 11;
        private const int FrostMoto = 12;
        private const int FrostFlyingVehicle = 13;
        private const int FrostJetpack = 14;
        private const int FrostDoubleJump = 15;
        private const int FrostSlowTime = 16;
        private const int FrostResurrection = 17;
        private const int FrostTurbo = 18;

        private static readonly PowerCatalogEntry[] Entries =
        {
            // ================= Véhicules =================
            new PowerCatalogEntry
            {
                Id = "scooter", IsVehicle = true,
                NameFr = "Trottinette turbo", NameEn = "Turbo Scooter",
                DescFr = "Vitesse + protection contre un crash. Saut et glissade libres, changements de voie plus vifs.",
                DescEn = "Speed + one-crash protection. Jump and slide freely, snappier lane changes.",
                Effects = PowerEffect.Acceleration | PowerEffect.AbsorbCrash,
                BaseDuration = VehicleDurationSeconds, BaseUses = 1, CostScale = 1.2f,
                UnlockDistance = 0f, SpawnWeight = 6,
                FrostType = FrostScooter, EffectWired = true,
            },
            new PowerCatalogEntry
            {
                Id = "hoverboard", IsVehicle = true,
                NameFr = "Hoverboard turbo", NameEn = "Turbo Hoverboard",
                DescFr = "Planche volante : vitesse et protection contre un crash.",
                DescEn = "Flying board: speed and one-crash protection.",
                Effects = PowerEffect.Acceleration | PowerEffect.AbsorbCrash,
                BaseDuration = VehicleDurationSeconds, BaseUses = 1, CostScale = 1.2f,
                UnlockDistance = 0f, SpawnWeight = 7,
                FrostType = FrostHoverboard, EffectWired = true,
            },
            new PowerCatalogEntry
            {
                Id = "skate", IsVehicle = true,
                NameFr = "Skate de glace", NameEn = "Ice Skateboard",
                DescFr = "Vitesse, protection contre un crash et double saut tant que tu rides.",
                DescEn = "Speed, one-crash protection and double jump while riding.",
                Effects = PowerEffect.Acceleration | PowerEffect.AbsorbCrash |
                    PowerEffect.DoubleJump,
                BaseDuration = VehicleDurationSeconds, BaseUses = 1, CostScale = 1.2f,
                UnlockDistance = 300f, SpawnWeight = 5,
                FrostType = FrostSkate, EffectWired = true,
            },
            new PowerCatalogEntry
            {
                Id = "moto", IsVehicle = true,
                NameFr = "Moto des neiges", NameEn = "Snow Moto",
                DescFr = "La plus rapide des protections : encaisse un crash (deux dès le niveau 3).",
                DescEn = "Fastest protection: absorbs one crash (two from level 3).",
                Effects = PowerEffect.Acceleration | PowerEffect.AbsorbCrash,
                BaseDuration = VehicleDurationSeconds, BaseUses = 1, ExtraUseAtLevel1 = 3,
                CostScale = 1.5f, UnlockDistance = 800f, SpawnWeight = 4,
                FrostType = FrostMoto, EffectWired = true,
            },
            new PowerCatalogEntry
            {
                Id = "flying_vehicle", IsVehicle = true,
                NameFr = "Véhicule volant", NameEn = "Flying Vehicle",
                DescFr = "Vol bas et long au-dessus des obstacles, pièces en hauteur.",
                DescEn = "Long low flight above obstacles, coins up high.",
                Effects = PowerEffect.Flight | PowerEffect.Acceleration,
                BaseDuration = VehicleDurationSeconds, BaseUses = 1, CostScale = 1.5f,
                UnlockDistance = 1200f, SpawnWeight = 4,
                FrostType = FrostFlyingVehicle, EffectWired = true,
            },
            new PowerCatalogEntry
            {
                Id = "mini_plane", IsVehicle = true,
                NameFr = "Mini-avion", NameEn = "Mini Plane",
                DescFr = "Vol au-dessus de la piste et des trains, lignes de pièces en hauteur.",
                DescEn = "Fly above the track and trains, coin lines up high.",
                Effects = PowerEffect.Flight | PowerEffect.Acceleration,
                BaseDuration = VehicleDurationSeconds, BaseUses = 1, CostScale = 1.2f,
                UnlockDistance = 0f, SpawnWeight = 5,
                FrostType = FrostJetpackPlane, EffectWired = true,
            },
            new PowerCatalogEntry
            {
                Id = "jetpack", IsVehicle = true,
                NameFr = "Jetpack", NameEn = "Jetpack",
                DescFr = "Propulsion dorsale : vol haut et précis entre les voies.",
                DescEn = "Backpack thrust: high, precise flight between lanes.",
                Effects = PowerEffect.Flight | PowerEffect.Acceleration,
                BaseDuration = VehicleDurationSeconds, BaseUses = 1, CostScale = 1.2f,
                UnlockDistance = 600f, SpawnWeight = 4,
                FrostType = FrostJetpack, EffectWired = true,
            },

            // ================= Super-pouvoirs =================
            new PowerCatalogEntry
            {
                Id = "rocket", IsVehicle = false,
                NameFr = "Accélération fusée", NameEn = "Rocket Acceleration",
                DescFr = "Propulsion qui traverse les obstacles cassables (jamais les trains).",
                DescEn = "Propulsion that smashes breakable obstacles (never trains).",
                Effects = PowerEffect.Acceleration | PowerEffect.Protection,
                BaseDuration = 3.2f, BaseUses = 1, CostScale = 1f,
                UnlockDistance = 0f, SpawnWeight = 6,
                FrostType = FrostChristmasRocket, EffectWired = true,
            },
            new PowerCatalogEntry
            {
                Id = "turbo", IsVehicle = false,
                NameFr = "Turbo", NameEn = "Turbo",
                DescFr = "Rafale de vitesse courte avec invincibilité brève.",
                DescEn = "Short speed burst with brief invincibility.",
                Effects = PowerEffect.Turbo | PowerEffect.Protection,
                BaseDuration = 1.6f, BaseUses = 1, CostScale = 1f,
                UnlockDistance = 0f, SpawnWeight = 5,
                FrostType = FrostTurbo, EffectWired = true,
            },
            new PowerCatalogEntry
            {
                Id = "shield", IsVehicle = false,
                NameFr = "Bouclier de glace", NameEn = "Ice Shield",
                DescFr = "Absorbe un choc, même contre un train (éjection latérale).",
                DescEn = "Absorbs one hit, even against a train (side ejection).",
                Effects = PowerEffect.Shield | PowerEffect.AbsorbCrash,
                BaseDuration = 14f, BaseUses = 1, CostScale = 1f,
                UnlockDistance = 0f, SpawnWeight = 10,
                FrostType = FrostIceShield, EffectWired = true,
            },
            new PowerCatalogEntry
            {
                Id = "magnet", IsVehicle = false,
                NameFr = "Aimant magnétique", NameEn = "Magnet",
                DescFr = "Attire pièces étoile et cadeaux autour de toi.",
                DescEn = "Pulls star coins and gifts toward you.",
                Effects = PowerEffect.Magnet,
                BaseDuration = 9f, BaseUses = 1, CostScale = 1f,
                UnlockDistance = 0f, SpawnWeight = 11,
                FrostType = FrostMagnet, EffectWired = true,
            },
            new PowerCatalogEntry
            {
                Id = "double_jump", IsVehicle = false,
                NameFr = "Double saut", NameEn = "Double Jump",
                DescFr = "Un second saut en plein air pour corriger ta trajectoire.",
                DescEn = "A second mid-air jump to correct your trajectory.",
                Effects = PowerEffect.DoubleJump,
                BaseDuration = 10f, BaseUses = 1, CostScale = 1f,
                UnlockDistance = 200f, SpawnWeight = 6,
                FrostType = FrostDoubleJump, EffectWired = true,
            },
            new PowerCatalogEntry
            {
                Id = "slow_time", IsVehicle = false,
                NameFr = "Ralenti du temps", NameEn = "Slow Time",
                DescFr = "Le monde ralentit, ton temps de réaction augmente.",
                DescEn = "The world slows down, your reaction time grows.",
                Effects = PowerEffect.SlowTime,
                BaseDuration = 5f, BaseUses = 1, CostScale = 1f,
                UnlockDistance = 400f, SpawnWeight = 4,
                FrostType = FrostSlowTime, EffectWired = true,
            },
            new PowerCatalogEntry
            {
                Id = "resurrection", IsVehicle = false,
                NameFr = "Résurrection", NameEn = "Resurrection",
                DescFr = "Annule une capture et repart avec une grâce. Charges par course : 1 (2 au niveau 3, 3 au niveau 5).",
                DescEn = "Cancels one capture and restarts with grace. Charges per run: 1 (2 at level 3, 3 at level 5).",
                Effects = PowerEffect.Resurrection,
                BaseDuration = 0f, BaseUses = 1,
                ExtraUseAtLevel1 = 3, ExtraUseAtLevel2 = 5,
                CostScale = 1.5f, UnlockDistance = 500f, SpawnWeight = 3,
                FrostType = FrostResurrection, EffectWired = true,
            },
            new PowerCatalogEntry
            {
                Id = "protection", IsVehicle = false,
                NameFr = "Protection", NameEn = "Protection",
                DescFr = "Invincibilité temporaire : traverse les obstacles cassables.",
                DescEn = "Temporary invincibility: smash through breakable obstacles.",
                Effects = PowerEffect.Protection,
                BaseDuration = 6f, BaseUses = 1, CostScale = 1f,
                UnlockDistance = 0f, SpawnWeight = 6,
                FrostType = FrostInvincibility, EffectWired = true,
            },
            new PowerCatalogEntry
            {
                Id = "score_x2", IsVehicle = false,
                NameFr = "Multiplicateur x2", NameEn = "Score Multiplier x2",
                DescFr = "Score doublé tant que l'effet est actif.",
                DescEn = "Double score while active.",
                Effects = PowerEffect.Multiplier,
                BaseDuration = 12f, BaseUses = 1, CostScale = 1f,
                UnlockDistance = 0f, SpawnWeight = 9,
                FrostType = FrostScoreX2, EffectWired = true,
            },
            new PowerCatalogEntry
            {
                Id = "boots", IsVehicle = false,
                NameFr = "Super saut", NameEn = "Super Jump",
                DescFr = "Sauts beaucoup plus hauts, par-dessus les wagons.",
                DescEn = "Much higher jumps, over the wagons.",
                Effects = PowerEffect.SuperJump,
                BaseDuration = 9f, BaseUses = 1, CostScale = 1f,
                UnlockDistance = 0f, SpawnWeight = 9,
                FrostType = FrostSuperJump, EffectWired = true,
            },
        };

        public static PowerCatalogEntry[] All { get { return Entries; } }
        public static int Count { get { return Entries.Length; } }

        public static bool TryGet(string id, out PowerCatalogEntry entry)
        {
            for (int i = 0; i < Entries.Length; i++)
            {
                if (Entries[i].Id == id)
                {
                    entry = Entries[i];
                    return true;
                }
            }
            entry = default(PowerCatalogEntry);
            return false;
        }

        /// <summary>Entrée par id ; lève si inconnu (erreur de programmation,
        /// pas un cas joueur : utiliser TryGet côté UI).</summary>
        public static PowerCatalogEntry Get(string id)
        {
            PowerCatalogEntry entry;
            if (!TryGet(id, out entry))
                throw new ArgumentException("PowerCatalog id inconnu : " + id);
            return entry;
        }

        public static bool TryGetByFrostType(int frostType,
            out PowerCatalogEntry entry)
        {
            for (int i = 0; i < Entries.Length; i++)
            {
                if (Entries[i].FrostType == frostType)
                {
                    entry = Entries[i];
                    return true;
                }
            }
            entry = default(PowerCatalogEntry);
            return false;
        }

        public static int ClampLevel(int level)
        {
            if (level < 0) return 0;
            if (level > MaxLevel) return MaxLevel;
            return level;
        }

        /// <summary>Durée effective au niveau donné (+15 %/niveau, plafond +75 %).</summary>
        public static float DurationAt(PowerCatalogEntry entry, int level)
        {
            return entry.BaseDuration *
                (1f + DurationBonusPerLevel * ClampLevel(level));
        }

        /// <summary>Charges au niveau donné (moto, résurrection).</summary>
        public static int UsesAt(PowerCatalogEntry entry, int level)
        {
            int lvl = ClampLevel(level);
            int uses = entry.BaseUses;
            if (entry.ExtraUseAtLevel1 > 0 && lvl >= entry.ExtraUseAtLevel1)
                uses++;
            if (entry.ExtraUseAtLevel2 > 0 && lvl >= entry.ExtraUseAtLevel2)
                uses++;
            return uses;
        }

        public static bool IsMaxed(int level)
        {
            return ClampLevel(level) >= MaxLevel;
        }

        /// <summary>Prix en étoiles du prochain niveau ; 0 si niveau max.
        /// Informatif : le débit est fait par la boutique après confirmation.</summary>
        public static int CostToNext(PowerCatalogEntry entry, int level)
        {
            int lvl = ClampLevel(level);
            if (lvl >= MaxLevel) return 0;
            float cost = BaseUpgradeCosts[lvl] * entry.CostScale;
            // Arrondi à la dizaine pour des prix lisibles en boutique.
            return (int)Math.Round(cost / 10.0) * 10;
        }

        // ================= Timers (logique pure, testée) =================
        // Source unique du countdown : PowerUpManager (Unity) délègue
        // ici pour que activation / refresh / expiration / affichage
        // entier soient prouvés par tools/logic-tests sans Unity.

        /// <summary>Secondes entières affichées au HUD : ceil, jamais
        /// négatif, NaN/infini = 0. 15,0 -> 15 ; 14,2 -> 15 ; 0,2 -> 1 ;
        /// 0 -> 0. Le countdown descend donc 15..1 puis disparaît à 0.</summary>
        public static int CountdownSeconds(float remaining)
        {
            if (!(remaining > 0f) || float.IsInfinity(remaining))
                return 0;
            return (int)Math.Ceiling(remaining);
        }

        /// <summary>Re-ramassage pendant l'effet : on garde le plus
        /// long des deux, jamais d'écrasement à la baisse, NaN ignoré.</summary>
        public static float RefreshedRemaining(float current, float granted)
        {
            float cur = current > 0f && !float.IsInfinity(current)
                ? current : 0f;
            float add = granted > 0f && !float.IsInfinity(granted)
                ? granted : 0f;
            return cur > add ? cur : add;
        }

        /// <summary>Un pas de timer : descend de dt (borné >= 0),
        /// clampé à 0 exactement (fin propre, jamais négatif).</summary>
        public static float TickRemaining(float remaining, float dt)
        {
            if (!(remaining > 0f) || float.IsInfinity(remaining))
                return 0f;
            float step = dt > 0f && !float.IsInfinity(dt) ? dt : 0f;
            float next = remaining - step;
            return next > 0f ? next : 0f;
        }

        /// <summary>Ratio jauge HUD 0..1, sûr si durée absente.</summary>
        public static float Ratio01(float remaining, float duration)
        {
            if (!(remaining > 0f) || !(duration > 0f)) return 0f;
            float ratio = remaining / duration;
            return ratio > 1f ? 1f : ratio;
        }

        /// <summary>Coût total 0 -&gt; niveau max (transparence boutique).</summary>
        public static int TotalUpgradeCost(PowerCatalogEntry entry)
        {
            int total = 0;
            for (int lvl = 0; lvl < MaxLevel; lvl++)
                total += CostToNext(entry, lvl);
            return total;
        }
    }
}
