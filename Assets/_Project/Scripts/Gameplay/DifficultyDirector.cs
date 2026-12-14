using System;

namespace PereNoelDash
{
    /// <summary>
    /// Un palier de difficulté FROST RUN V4 (données documentées, pures).
    /// Les valeurs numériques sont les ANCRES au début du palier :
    /// <see cref="DifficultyDirector.ParamsAt"/> les interpole linéairement
    /// en distance jusqu'au palier suivant, donc aucun saut brutal de
    /// difficulté à la frontière, mais chaque palier a une identité lisible
    /// (vitesse de référence, espacement, densité, mobiles, déblocages).
    /// </summary>
    public struct DifficultyTier
    {
        public int Index;
        public string NameFr;
        public string NameEn;
        public float StartDistance;      // m
        // Ancres interpolées (voir DifficultyParams).
        public float BeatIntervalSeconds;
        public float TrainChance;
        public float WagonChance;
        public float TripleChance;
        public float DoubleChance;
        public float BlockedChance;
        public float MobileScale;
        public float IncomingChance;
        public float SequenceChance;
        public float NarrowChance;
        /// <summary>Déblocages/événements qui deviennent possibles dans ce palier (FR).</summary>
        public string UnlocksFr;
        public string UnlocksEn;
    }

    /// <summary>Paramètres de génération effectifs à une distance donnée.</summary>
    public struct DifficultyParams
    {
        public int TierIndex;
        public float BeatIntervalSeconds; // temps cible entre rangées
        public float TrainChance;         // prob. patron train (si éligible)
        public float WagonChance;         // prob. patron wagon (si éligible)
        public float TripleChance;        // prob. triple uniforme (3 voies libres)
        public float DoubleChance;        // prob. double mixte
        public float BlockedChance;       // part ESQUIVE dans les patrons mixtes
        public float MobileScale;         // multiplicateur des obstacles mobiles
        public float IncomingChance;      // part des trains éligibles qui arrivent
        public float SequenceChance;      // prob. de démarrer une séquence (si cooldown ok)
        public float NarrowChance;        // prob. passage étroit (si cooldown ok)
    }

    /// <summary>
    /// DIFFICULTÉ PROGRESSIVE PAR PALIERS (V4, agent gameplay).
    ///
    /// Fichier PUR (System uniquement) : consommé par TrackPlanner
    /// (génération) et TrackManager (vitesse de validation), testé hors
    /// Unity dans tools/logic-tests (GameplayV4Tests + TrackPlannerTests).
    ///
    /// PALIERS (ancres au début du palier, interpolation linéaire entre
    /// ancres ; vitesse de référence = circuit BaseSpeed 11 / MaxSpeed 25,
    /// avant multiplicateur de circuit 0,96..1,12) :
    ///
    ///  #  Palier            Début   Vitesse réf.  Intervalle  Densité visée
    ///  0  Découverte           0 m   11,0 m/s      0,95 s      simple/double, tutoriel
    ///  1  Échauffement       250 m   14,4 m/s      0,89 s      triples, mobiles, séquences
    ///  2  Rythme             700 m   18,6 m/s      0,80 s      doubles/triples fréquents
    ///  3  Trains            1500 m   22,4 m/s      0,71 s      trains arrivants, passages étroits
    ///  4  Haute vitesse     3000 m   24,5 m/s      0,64 s      combinaisons denses
    ///  5  Expert            5500 m   24,9 m/s      0,61 s      mobiles quasi systématiques
    ///  6  Légende          10000 m   25,0 m/s      0,60 s      plafond (jamais en dessous)
    ///
    /// GARANTIES DE JUSTICE (prouvées par simulation, pas par intention) :
    ///  - Intervalle plancher 0,60 s : à la vitesse de progression, deux
    ///    changements de voie (0,55 s) restent toujours possibles entre
    ///    deux rangées ; la variation d'espacement ne descend jamais sous
    ///    l'intervalle du palier (TrackPlanner.ComputeSpacing).
    ///  - Validation à vitesse majorée : le planificateur valide chaque
    ///    rangée comme si le joueur arrivait FairnessSpeedFactor (x1,25)
    ///    plus vite que la progression — le boost de zone néon (x1,25,
    ///    GameManager) ne peut donc pas rendre une rangée impossible.
    ///    Les boosts plus forts (sprint/hoverboard/véhicules x1,4, fusée)
    ///    sont volontaires et protégés : destruction des cassables,
    ///    absorption d'un choc ou invincibilité (CollisionLogic).
    ///  - Vitesse asymptotique plafonnée au MaxSpeed du circuit : la
    ///    difficulté sature (palier 6 constant), elle ne diverge jamais.
    ///  - Chaque candidat est validé par propagation des voies/postures
    ///    atteignables et dégradé jusqu'à être franchissable
    ///    (TrackPlanner.TryValidate/DowngradeCandidate) : il existe
    ///    toujours un chemin au sol, le toit de train n'est qu'un bonus.
    ///  - Les mouvements (train arrivant, glissement latéral, balancement)
    ///    ne changent ni l'exigence, ni la voie, ni la distance d'arrivée
    ///    validée (voir ObstacleMotion) ; MobileScale ne fait qu'augmenter
    ///    leur fréquence, jamais leur amplitude ni leur vitesse relative
    ///    au-delà des bornes existantes (ratio train &lt;= 1,45).
    /// </summary>
    public static class DifficultyDirector
    {
        /// <summary>Intervalle minimal entre rangées (s) : plancher de justice.</summary>
        public const float MinBeatIntervalSeconds = 0.60f;
        /// <summary>Majoration de vitesse utilisée pour valider les rangées
        /// (couvre le boost de zone x1,25 de GameManager).</summary>
        public const float FairnessSpeedFactor = 1.25f;
        /// <summary>Constante de montée de vitesse (m) : ~63 % du chemin à 900 m.</summary>
        public const float SpeedRampMeters = 900f;

        // Déblocages (distances de course, inchangés par rapport à 3.1.1
        // sauf passage étroit : difficulté > 0,28 valait ~427 m, arrondi 430).
        public const float WagonUnlockDistance = 110f;
        public const float TrainUnlockDistance = 170f;
        public const float LateralSlideUnlockDistance = 300f;
        public const float SnowballUnlockDistance = 320f;
        public const float SequenceUnlockDistance = 380f;
        public const float NarrowUnlockDistance = 430f;
        public const float IncomingUnlockDistance = 450f;

        private static readonly DifficultyTier[] TierTable =
        {
            new DifficultyTier
            {
                Index = 0, NameFr = "Découverte", NameEn = "Discovery",
                StartDistance = 0f, BeatIntervalSeconds = 0.95f,
                TrainChance = 0.10f, WagonChance = 0.10f,
                TripleChance = 0f, DoubleChance = 0.45f,
                BlockedChance = 0.16f, MobileScale = 0.55f,
                IncomingChance = 0f, SequenceChance = 0f, NarrowChance = 0f,
                UnlocksFr = "Tutoriel SAUTE/GLISSE/ESQUIVE, premier wagon (110 m), premier train (170 m)",
                UnlocksEn = "JUMP/SLIDE/DODGE tutorial, first wagon (110 m), first train (170 m)",
            },
            new DifficultyTier
            {
                Index = 1, NameFr = "Échauffement", NameEn = "Warm-up",
                StartDistance = 250f, BeatIntervalSeconds = 0.89f,
                TrainChance = 0.13f, WagonChance = 0.11f,
                TripleChance = 0.06f, DoubleChance = 0.55f,
                BlockedChance = 0.19f, MobileScale = 0.80f,
                IncomingChance = 0.38f, SequenceChance = 0.048f, NarrowChance = 0f,
                UnlocksFr = "Triples uniformes, bonhommes glissants (300 m), boules roulantes (320 m), séquences (380 m), trains arrivants (450 m)",
                UnlocksEn = "Uniform triples, sliding snowmen (300 m), rolling snowballs (320 m), sequences (380 m), incoming trains (450 m)",
            },
            new DifficultyTier
            {
                Index = 2, NameFr = "Rythme", NameEn = "Rhythm",
                StartDistance = 700f, BeatIntervalSeconds = 0.80f,
                TrainChance = 0.17f, WagonChance = 0.13f,
                TripleChance = 0.20f, DoubleChance = 0.66f,
                BlockedChance = 0.23f, MobileScale = 1.00f,
                IncomingChance = 0.42f, SequenceChance = 0.053f, NarrowChance = 0.066f,
                UnlocksFr = "Passages étroits, doubles mixtes dominants, bonus rares et anneaux boost",
                UnlocksEn = "Narrow passages, dominant mixed doubles, rare bonuses and boost rings",
            },
            new DifficultyTier
            {
                Index = 3, NameFr = "Trains", NameEn = "Trains",
                StartDistance = 1500f, BeatIntervalSeconds = 0.71f,
                TrainChance = 0.21f, WagonChance = 0.16f,
                TripleChance = 0.26f, DoubleChance = 0.66f,
                BlockedChance = 0.27f, MobileScale = 1.12f,
                IncomingChance = 0.46f, SequenceChance = 0.059f, NarrowChance = 0.079f,
                UnlocksFr = "Trains longs et arrivants fréquents, couloirs dangereux à deux wagons",
                UnlocksEn = "Frequent long and incoming trains, two-wagon danger corridors",
            },
            new DifficultyTier
            {
                Index = 4, NameFr = "Haute vitesse", NameEn = "High speed",
                StartDistance = 3000f, BeatIntervalSeconds = 0.64f,
                TrainChance = 0.24f, WagonChance = 0.17f,
                TripleChance = 0.32f, DoubleChance = 0.66f,
                BlockedChance = 0.30f, MobileScale = 1.25f,
                IncomingChance = 0.50f, SequenceChance = 0.063f, NarrowChance = 0.090f,
                UnlocksFr = "Combinaisons denses 2-3 voies, mobiles majoritaires",
                UnlocksEn = "Dense 2-3 lane combinations, mostly mobile obstacles",
            },
            new DifficultyTier
            {
                Index = 5, NameFr = "Expert", NameEn = "Expert",
                StartDistance = 5500f, BeatIntervalSeconds = 0.61f,
                TrainChance = 0.26f, WagonChance = 0.18f,
                TripleChance = 0.34f, DoubleChance = 0.66f,
                BlockedChance = 0.32f, MobileScale = 1.35f,
                IncomingChance = 0.52f, SequenceChance = 0.065f, NarrowChance = 0.094f,
                UnlocksFr = "Pression maximale lisible : badges et télégraphes restent la règle",
                UnlocksEn = "Maximum readable pressure: badges and telegraphs remain the rule",
            },
            new DifficultyTier
            {
                Index = 6, NameFr = "Légende", NameEn = "Legend",
                StartDistance = 10000f, BeatIntervalSeconds = MinBeatIntervalSeconds,
                TrainChance = 0.26f, WagonChance = 0.18f,
                TripleChance = 0.34f, DoubleChance = 0.66f,
                BlockedChance = 0.32f, MobileScale = 1.40f,
                IncomingChance = 0.52f, SequenceChance = 0.065f, NarrowChance = 0.095f,
                UnlocksFr = "Plafond de difficulté : paramètres constants, seule l'endurance compte",
                UnlocksEn = "Difficulty ceiling: constant parameters, only endurance matters",
            },
        };

        public static int TierCount { get { return TierTable.Length; } }

        /// <summary>Palier courant à cette distance (dernier palier atteint).</summary>
        public static DifficultyTier TierAt(float distance)
        {
            DifficultyTier tier = TierTable[0];
            for (int i = 1; i < TierTable.Length; i++)
            {
                if (distance < TierTable[i].StartDistance) break;
                tier = TierTable[i];
            }
            return tier;
        }

        public static DifficultyTier Tier(int index)
        {
            if (index < 0) index = 0;
            if (index >= TierTable.Length) index = TierTable.Length - 1;
            return TierTable[index];
        }

        /// <summary>
        /// Paramètres effectifs : interpolation linéaire entre l'ancre du
        /// palier courant et celle du suivant (constante après le dernier).
        /// Monotone par construction : l'intervalle ne remonte jamais, les
        /// fréquences ne redescendent jamais (testé).
        /// </summary>
        public static DifficultyParams ParamsAt(float distance)
        {
            float d = Math.Max(0f, distance);
            int i = 0;
            while (i < TierTable.Length - 1 && d >= TierTable[i + 1].StartDistance) i++;
            DifficultyTier a = TierTable[i];
            DifficultyParams p;
            p.TierIndex = a.Index;
            if (i >= TierTable.Length - 1)
            {
                p.BeatIntervalSeconds = a.BeatIntervalSeconds;
                p.TrainChance = a.TrainChance;
                p.WagonChance = a.WagonChance;
                p.TripleChance = a.TripleChance;
                p.DoubleChance = a.DoubleChance;
                p.BlockedChance = a.BlockedChance;
                p.MobileScale = a.MobileScale;
                p.IncomingChance = a.IncomingChance;
                p.SequenceChance = a.SequenceChance;
                p.NarrowChance = a.NarrowChance;
                return p;
            }
            DifficultyTier b = TierTable[i + 1];
            float span = Math.Max(1f, b.StartDistance - a.StartDistance);
            float t = Math.Min(1f, Math.Max(0f, (d - a.StartDistance) / span));
            p.BeatIntervalSeconds = Lerp(a.BeatIntervalSeconds, b.BeatIntervalSeconds, t);
            p.TrainChance = Lerp(a.TrainChance, b.TrainChance, t);
            p.WagonChance = Lerp(a.WagonChance, b.WagonChance, t);
            p.TripleChance = Lerp(a.TripleChance, b.TripleChance, t);
            p.DoubleChance = Lerp(a.DoubleChance, b.DoubleChance, t);
            p.BlockedChance = Lerp(a.BlockedChance, b.BlockedChance, t);
            p.MobileScale = Lerp(a.MobileScale, b.MobileScale, t);
            p.IncomingChance = Lerp(a.IncomingChance, b.IncomingChance, t);
            p.SequenceChance = Lerp(a.SequenceChance, b.SequenceChance, t);
            p.NarrowChance = Lerp(a.NarrowChance, b.NarrowChance, t);
            return p;
        }

        /// <summary>Temps cible entre deux rangées à cette distance (&gt;= plancher).</summary>
        public static float BeatIntervalSeconds(float distance)
        {
            float interval = ParamsAt(distance).BeatIntervalSeconds;
            return interval < MinBeatIntervalSeconds
                ? MinBeatIntervalSeconds : interval;
        }

        /// <summary>
        /// Vitesse de progression (sans boost) à cette distance, formule
        /// historique du jeu : montée asymptotique BaseSpeed -&gt; MaxSpeed
        /// (~63 % à 900 m, ~86 % à 1 800 m), plafonnée à MaxSpeed, fois le
        /// multiplicateur de difficulté du circuit. GameManager applique la
        /// même formule en jeu ; TrackManager l'utilise ici pour valider la
        /// génération à la vitesse d'arrivée réelle.
        /// </summary>
        public static float SpeedAt(float distance, float baseSpeed,
            float maxSpeed, float circuitMultiplier)
        {
            float t = 1f - (float)Math.Exp(
                -Math.Max(0f, distance) / SpeedRampMeters);
            float speed = baseSpeed + (maxSpeed - baseSpeed) * t;
            if (speed > maxSpeed) speed = maxSpeed;
            return speed * circuitMultiplier;
        }

        /// <summary>Vitesse de référence documentée (circuit 11 -&gt; 25 m/s, x1).</summary>
        public static float ReferenceSpeedAt(float distance)
        {
            return SpeedAt(distance, 11f, 25f, 1f);
        }

        /// <summary>
        /// Difficulté normalisée 0..1 (HUD/debug, compatibilité
        /// TrackPlanner.DifficultyAt) : 0 au départ, ~0,54 à 1 000 m,
        /// ~0,90 à 3 000 m, sature vers 1 sans jamais l'atteindre.
        /// </summary>
        public static float Difficulty01(float distance)
        {
            return 1f - (float)Math.Exp(-Math.Max(0f, distance) / 1300f);
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }
    }
}
