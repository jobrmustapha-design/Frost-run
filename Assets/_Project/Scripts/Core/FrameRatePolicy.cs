using System;

namespace PereNoelDash
{
    /// <summary>
    /// Logique pure du haut rafraîchissement (60 / 90 / 120 Hz) :
    /// aucune dépendance Unity, testable hors éditeur
    /// (tools/logic-tests/FrameRatePolicyTests.cs).
    ///
    /// Principes :
    ///  - On ne vise jamais au-dessus de ce que l'écran sait afficher
    ///    (un choix manuel 120 sur un écran 90 Hz devient 90).
    ///  - En mode Auto, la qualité adaptative absorbe d'abord
    ///    (renderScale / ombres / post) ; la cadence ne baisse que si
    ///    le palier de qualité le plus bas ne suffit toujours pas.
    ///  - Remonter de cadence exige une preuve de marge : le temps de
    ///    travail réel (CPU/GPU, hors attente vsync) doit tenir dans
    ///    72 % du budget de la cadence supérieure, durablement. Le
    ///    frame time mesuré sous cap ne prouve rien (il vaut le cap).
    ///  - Batterie faible non branchée : Auto plafonne à 60.
    /// </summary>
    public static class FrameRatePolicy
    {
        public const int ModeAuto = 0;

        /// <summary>Cadences proposées, croissantes.</summary>
        public static readonly int[] Steps = { 60, 90, 120 };

        // Seuils de détection écran : un panneau 120 Hz peut rapporter
        // 119,88 ; un 90 Hz rapporte 90 ; un 75 Hz desktop reste à 60
        // (pas de cadence intermédiaire proposée au joueur).
        public static int MaxSupportedTarget(double displayHz)
        {
            if (displayHz >= 110.0) return 120;
            if (displayHz >= 80.0) return 90;
            return 60;
        }

        public static bool IsSupported(int targetFps, double displayHz)
        {
            return targetFps <= MaxSupportedTarget(displayHz);
        }

        /// <summary>
        /// Cadence effective pour un choix joueur (60/90/120) sur un
        /// écran donné : la plus haute cadence proposée qui ne dépasse
        /// ni le choix ni l'écran. Un choix invalide retombe à 60.
        /// </summary>
        public static int ClampToDisplay(int requestedFps, double displayHz)
        {
            int cap = Math.Min(requestedFps, MaxSupportedTarget(displayHz));
            int best = 60;
            for (int i = 0; i < Steps.Length; i++)
                if (Steps[i] <= cap) best = Steps[i];
            return best;
        }

        public static int NextLower(int currentFps)
        {
            int best = 60;
            for (int i = 0; i < Steps.Length; i++)
                if (Steps[i] < currentFps) best = Steps[i];
            return best;
        }

        /// <summary>Cadence supérieure supportée, ou 0 si aucune.</summary>
        public static int NextHigher(int currentFps, double displayHz)
        {
            for (int i = 0; i < Steps.Length; i++)
                if (Steps[i] > currentFps &&
                    Steps[i] <= MaxSupportedTarget(displayHz))
                    return Steps[i];
            return 0;
        }

        public static double BudgetMs(int targetFps)
        {
            return targetFps > 0 ? 1000.0 / targetFps : 1000.0 / 60.0;
        }

        /// <summary>
        /// Seuil « trop lent » de la qualité adaptative, relatif au
        /// budget : 60 Hz → 19,0 ms (valeur historique), 90 → 12,7,
        /// 120 → 9,5. En dessous, on tient la cadence ; au-dessus
        /// durablement, on dégrade la qualité avant de perdre des
        /// frames.
        /// </summary>
        public static double SlowThresholdMs(int targetFps)
        {
            return BudgetMs(targetFps) * 1.14;
        }

        /// <summary>
        /// Temps de travail (hors attente) sous lequel remonter la
        /// qualité / la cadence est prudent : 78 % du budget laisse
        /// une marge pour les pics (build de segment, effets).
        /// </summary>
        public static double HeadroomThresholdMs(int targetFps)
        {
            return BudgetMs(targetFps) * 0.78;
        }

        /// <summary>Batterie faible non branchée : Auto plafonne à 60.
        /// level01 &lt; 0 = inconnu (desktop) : aucun plafond.</summary>
        public static bool BatteryCapsAuto(float level01, bool charging)
        {
            return !charging && level01 >= 0f && level01 < 0.20f;
        }

        /// <summary>
        /// Cadence Auto au démarrage : la meilleure supportée, sauf si
        /// une session précédente a prouvé qu'elle ne tenait pas
        /// (rememberedFps, persisté lors d'une baisse) ou si la
        /// batterie impose 60.
        /// </summary>
        public static int InitialAutoTarget(double displayHz,
            int rememberedFps, bool batteryCapped)
        {
            if (batteryCapped) return 60;
            int max = MaxSupportedTarget(displayHz);
            if (rememberedFps >= 60 && rememberedFps < max)
                return ClampToDisplay(rememberedFps, displayHz);
            return max;
        }

        public enum GovernorAction { None, DropRate, RaiseRate }

        /// <summary>
        /// Régulateur Auto : décide des baisses/remontées de cadence.
        /// État explicite, Tick déterministe (testé hors Unity).
        /// La qualité adaptative a la priorité : tant qu'il reste un
        /// palier de qualité à dégrader, le régulateur attend.
        /// </summary>
        public sealed class Governor
        {
            // Baisse : frame moyen > 118 % du budget pendant 4 s au
            // palier de qualité maximal. Remontée : marge de travail
            // prouvée pendant 20 s. Cooldowns anti-oscillation, et au
            // plus 2 baisses « perf » par session avant de cesser de
            // retenter une remontée (signal thermique probable).
            public const float DropAfterSeconds = 4f;
            public const float RaiseAfterSeconds = 20f;
            public const int MaxDropsBeforeNoRaise = 2;

            private float _slowTime;
            private float _headroomTime;
            private float _cooldown;
            private int _dropsThisSession;

            public int DropsThisSession { get { return _dropsThisSession; } }

            public void Reset()
            {
                _slowTime = 0f;
                _headroomTime = 0f;
                _cooldown = 0f;
            }

            /// <param name="emaFrameMs">Frame time moyen mesuré (cap inclus).</param>
            /// <param name="workMs">Temps de travail CPU/GPU hors attente,
            /// &lt;= 0 si inconnu (pas de remontée sans preuve).</param>
            /// <param name="tier">Palier qualité courant.</param>
            /// <param name="tierMax">Palier qualité le plus bas.</param>
            public GovernorAction Tick(float dt, double emaFrameMs,
                double workMs, int targetFps, double displayHz,
                int tier, int tierMax, bool batteryCapped)
            {
                if (dt <= 0f) return GovernorAction.None;
                if (_cooldown > 0f) _cooldown -= dt;

                if (batteryCapped)
                {
                    _headroomTime = 0f;
                    if (targetFps > 60) return GovernorAction.DropRate;
                    return GovernorAction.None;
                }

                double budget = BudgetMs(targetFps);

                // --- Baisse : qualité épuisée et toujours trop lent.
                if (emaFrameMs > budget * 1.18 && tier >= tierMax &&
                    targetFps > 60)
                {
                    _slowTime += dt;
                    _headroomTime = 0f;
                    if (_slowTime >= DropAfterSeconds && _cooldown <= 0f)
                    {
                        _slowTime = 0f;
                        _cooldown = 30f;
                        _dropsThisSession++;
                        return GovernorAction.DropRate;
                    }
                    return GovernorAction.None;
                }
                _slowTime = 0f;

                // --- Remontée : marge réelle prouvée, durable.
                int next = NextHigher(targetFps, displayHz);
                if (next == 0 || _dropsThisSession >= MaxDropsBeforeNoRaise)
                {
                    _headroomTime = 0f;
                    return GovernorAction.None;
                }
                bool hasHeadroom = workMs > 0.0 &&
                    workMs < BudgetMs(next) * 0.72 &&
                    emaFrameMs <= budget * 1.05;
                if (!hasHeadroom)
                {
                    _headroomTime = 0f;
                    return GovernorAction.None;
                }
                _headroomTime += dt;
                if (_headroomTime >= RaiseAfterSeconds && _cooldown <= 0f)
                {
                    _headroomTime = 0f;
                    _cooldown = 90f;
                    return GovernorAction.RaiseRate;
                }
                return GovernorAction.None;
            }
        }
    }
}
