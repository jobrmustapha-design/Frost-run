using System;

namespace PereNoelDash
{
    /// <summary>Moyen de paiement d'une continuation, choisi par le joueur
    /// dans l'UI. Aucun n'est jamais déclenché automatiquement.</summary>
    public enum ContinueMethod
    {
        None = 0,
        Stars = 1,        // monnaie du jeu (étoiles), coût croissant
        RewardedAd = 2,   // pub récompensée volontaire (1 par course)
        PremiumFree = 3   // continuation offerte Premium (1 par course)
    }

    /// <summary>Pourquoi une continuation est refusée (texte UI / debug).</summary>
    public enum ContinueRefusal
    {
        None = 0,
        RunLimitReached = 1,     // limite de continuations de la course
        AdAlreadyUsed = 2,       // pub déjà utilisée dans cette course
        AdUnavailable = 3,       // pas de pub disponible / plafond journalier
        PremiumFreeUsed = 4,     // offerte Premium déjà consommée
        NotPremium = 5,          // pas d'abonnement Premium actif
        InsufficientStars = 6    // solde d'étoiles insuffisant
    }

    /// <summary>
    /// Offre de continuation calculée pour l'écran game-over. L'UI affiche
    /// exactement ces valeurs ; elle ne recalcule ni coût ni limite.
    /// </summary>
    public struct ContinueOffer
    {
        public bool CanContinue;          // au moins un moyen disponible
        public int ContinuesUsed;
        public int MaxContinues;
        public int RemainingContinues;
        public int StarCost;              // coût de la prochaine (étoiles)
        public bool StarsAffordable;
        public bool AdOptionAvailable;    // pub volontaire proposable
        public bool PremiumFreeAvailable; // offerte Premium proposable
        public ContinueRefusal Refusal;   // si !CanContinue, la raison principale
    }

    /// <summary>
    /// POLITIQUE CONTINUER V4 (pure, testée hors Unity).
    ///
    /// Règles :
    ///  - Limite par course : 3 continuations (4 pour Premium). Au-delà,
    ///    la course se termine : pas de boucle infinie payante.
    ///  - Étoiles : coût croissant 25 / 50 / 75 / 100 (grille historique
    ///    GameManager.ContinueCost = 25 x (n+1), conservée).
    ///  - Pub récompensée : volontaire, 1 seule par course, seulement si
    ///    le service pub la déclare disponible (plafond journalier géré
    ///    par RewardedAdService, hors périmètre gameplay).
    ///  - Premium : 1 continuation offerte par course + limite relevée à 4.
    ///    L'offre ne se consomme que sur tap explicite du joueur.
    ///  - AUCUN achat automatique : cette classe ne débite rien, ne montre
    ///    aucune pub, ne consomme aucun droit. Elle évalue et comptabilise
    ///    après confirmation explicite de l'UI (voir RunContinueTracker).
    ///
    /// Branchement (intégrateur UI/GameManager) :
    ///   var offer = tracker.Offer(isPremium, starBalance, adAvailable);
    ///   // afficher offer.StarCost / AdOptionAvailable / PremiumFreeAvailable
    ///   // sur confirmation étoiles : Economy.SpendStars(offer.StarCost)
    ///   //   puis tracker.TryUse(ContinueMethod.Stars, isPremium, adAvailable)
    ///   // sur pub terminée : tracker.TryUse(ContinueMethod.RewardedAd, ...)
    ///   // sur tap Premium : tracker.TryUse(ContinueMethod.PremiumFree, ...)
    ///   // puis reprise : PlayerController.RestoreRunSnapshot(...) +
    ///   //   TrackManager.PrepareContinueResume(...)
    /// </summary>
    public static class ContinuePolicy
    {
        public const int MaxContinuesPerRun = 3;
        public const int MaxContinuesPerRunPremium = 4;
        public const int MaxAdContinuesPerRun = 1;
        public const int PremiumFreeContinuesPerRun = 1;
        /// <summary>Premier coût en étoiles ; ensuite +25 par continuation.</summary>
        public const int BaseStarCost = 25;
        public const int StarCostStep = 25;
        /// <summary>Rayon dégagé devant le joueur à la reprise (m).</summary>
        public const float ResumeClearMeters = 38f;
        /// <summary>Grâce d'invincibilité à la reprise (s).</summary>
        public const float ResumeGraceSeconds = 2.2f;

        public static int MaxContinues(bool isPremium)
        {
            return isPremium ? MaxContinuesPerRunPremium : MaxContinuesPerRun;
        }

        /// <summary>Coût en étoiles de la prochaine continuation
        /// (continuesUsed = continuations déjà consommées cette course).</summary>
        public static int StarCostFor(int continuesUsed)
        {
            if (continuesUsed < 0) continuesUsed = 0;
            return BaseStarCost + StarCostStep * continuesUsed;
        }

        public static ContinueOffer Evaluate(int continuesUsed,
            int adContinuesUsed, int premiumFreeUsed,
            bool isPremium, int starBalance, bool adAvailable)
        {
            ContinueOffer offer;
            offer.ContinuesUsed = Math.Max(0, continuesUsed);
            offer.MaxContinues = MaxContinues(isPremium);
            offer.RemainingContinues =
                Math.Max(0, offer.MaxContinues - offer.ContinuesUsed);
            offer.StarCost = StarCostFor(offer.ContinuesUsed);
            offer.StarsAffordable = starBalance >= offer.StarCost;
            offer.AdOptionAvailable = adAvailable &&
                adContinuesUsed < MaxAdContinuesPerRun;
            offer.PremiumFreeAvailable = isPremium &&
                premiumFreeUsed < PremiumFreeContinuesPerRun;
            offer.CanContinue = offer.RemainingContinues > 0 &&
                (offer.StarsAffordable || offer.AdOptionAvailable ||
                 offer.PremiumFreeAvailable);
            if (offer.RemainingContinues <= 0)
                offer.Refusal = ContinueRefusal.RunLimitReached;
            else if (offer.CanContinue)
                offer.Refusal = ContinueRefusal.None;
            else if (!offer.StarsAffordable)
                offer.Refusal = ContinueRefusal.InsufficientStars;
            else
                offer.Refusal = ContinueRefusal.None;
            return offer;
        }

        /// <summary>Raison de refus d'un moyen précis (message UI ciblé).</summary>
        public static ContinueRefusal RefusalFor(ContinueMethod method,
            int continuesUsed, int adContinuesUsed, int premiumFreeUsed,
            bool isPremium, int starBalance, bool adAvailable)
        {
            if (continuesUsed >= MaxContinues(isPremium))
                return ContinueRefusal.RunLimitReached;
            switch (method)
            {
                case ContinueMethod.Stars:
                    return starBalance >= StarCostFor(continuesUsed)
                        ? ContinueRefusal.None
                        : ContinueRefusal.InsufficientStars;
                case ContinueMethod.RewardedAd:
                    if (adContinuesUsed >= MaxAdContinuesPerRun)
                        return ContinueRefusal.AdAlreadyUsed;
                    return adAvailable
                        ? ContinueRefusal.None
                        : ContinueRefusal.AdUnavailable;
                case ContinueMethod.PremiumFree:
                    if (!isPremium) return ContinueRefusal.NotPremium;
                    return premiumFreeUsed >= PremiumFreeContinuesPerRun
                        ? ContinueRefusal.PremiumFreeUsed
                        : ContinueRefusal.None;
                default:
                    return ContinueRefusal.RunLimitReached;
            }
        }
    }

    /// <summary>
    /// Comptabilité des continuations d'UNE course (pure). BeginRun() au
    /// départ de chaque course ; TryUse() uniquement après confirmation
    /// explicite du joueur et paiement/pub validés par l'UI. Ne débite
    /// jamais rien lui-même.
    /// </summary>
    public class RunContinueTracker
    {
        public int ContinuesUsed { get; private set; }
        public int AdContinuesUsed { get; private set; }
        public int PremiumFreeUsed { get; private set; }

        public void BeginRun()
        {
            ContinuesUsed = 0;
            AdContinuesUsed = 0;
            PremiumFreeUsed = 0;
        }

        public ContinueOffer Offer(bool isPremium, int starBalance,
            bool adAvailable)
        {
            return ContinuePolicy.Evaluate(ContinuesUsed, AdContinuesUsed,
                PremiumFreeUsed, isPremium, starBalance, adAvailable);
        }

        /// <summary>
        /// Enregistre une continuation confirmée. False (sans rien
        /// comptabiliser) si le moyen n'est pas disponible ou si la limite
        /// de course est atteinte : l'UI doit alors rembourser/annuler.
        /// Pour les étoiles, l'UI débite EconomyManager AVANT d'appeler
        /// (solde vérifié par Offer) ; starBalanceAfterDebit n'est pas
        /// re-vérifié ici pour ne pas refuser un paiement déjà fait.
        /// </summary>
        public bool TryUse(ContinueMethod method, bool isPremium,
            bool adAvailable)
        {
            if (method == ContinueMethod.None) return false;
            if (ContinuesUsed >= ContinuePolicy.MaxContinues(isPremium))
                return false;
            switch (method)
            {
                case ContinueMethod.RewardedAd:
                    if (!adAvailable ||
                        AdContinuesUsed >= ContinuePolicy.MaxAdContinuesPerRun)
                        return false;
                    AdContinuesUsed++;
                    break;
                case ContinueMethod.PremiumFree:
                    if (!isPremium ||
                        PremiumFreeUsed >= ContinuePolicy.PremiumFreeContinuesPerRun)
                        return false;
                    PremiumFreeUsed++;
                    break;
            }
            ContinuesUsed++;
            return true;
        }
    }

    /// <summary>
    /// Instantané de course capturé au moment de la capture (avant les
    /// effets du crash), restauré à la reprise « Continuer » :
    /// position (voie), circuit, distance, vitesse de progression, score,
    /// collectés de la course, jauge de pouvoir et timers de power-ups /
    /// véhicules actifs. Le score, la distance, le circuit et les
    /// collectés vivent dans GameManager et ne sont pas réinitialisés par
    /// la reprise existante ; l'instantané les fige pour vérification
    /// (ValidateResume) et pour les futurs écrans de reprise.
    /// Les timers sont indexés par (int)FrostPowerUpType.
    /// </summary>
    public struct RunSnapshot
    {
        public bool Valid;
        public int TrackId;            // (int)TrackId du circuit
        public int HeroId;             // (int)HeroId
        public int Lane;               // voie au moment de la capture
        public float Distance;         // distance de course (m)
        public float ProgressionSpeed; // vitesse sans boost (m/s)
        public int Score;
        public int RunGifts;
        public int RunStars;
        public int RunNearMisses;
        public int ComboMultiplier;
        public float AbilityCharge;    // jauge pouvoir héros 0..1
        public int ResurrectionCharges;
        public int GroundVehicleType;  // (int)FrostPowerUpType, 0 si aucun
        public int FlightVehicleType;  // (int)FrostPowerUpType, 0 si aucun
        public int VehicleCharges;     // charges d'absorption restantes
        public float ShieldAbilityRemaining; // bouclier capacité héros (s)
        public float SprintRemaining;  // sprint Amira (s)
        public float[] PowerUpRemaining; // par (int)FrostPowerUpType
    }

    /// <summary>Vérifications pures autour de l'instantané de reprise.</summary>
    public static class ContinueResume
    {
        /// <summary>
        /// True si l'état courant correspond à l'instantané (même circuit,
        /// distance et score non réinitialisés) : la reprise repart bien
        /// du dernier emplacement, pas du début.
        /// </summary>
        public static bool ValidateResume(RunSnapshot snapshot,
            int currentTrackId, float currentDistance, int currentScore)
        {
            if (!snapshot.Valid) return false;
            if (snapshot.TrackId != currentTrackId) return false;
            // La décélération post-crash peut avancer légèrement la piste
            // visuelle, jamais la distance de course : tolérance 1 m.
            if (Math.Abs(snapshot.Distance - currentDistance) > 1f)
                return false;
            return currentScore >= snapshot.Score;
        }

        /// <summary>Voie de reprise : la voie capturée si elle est sûre,
        /// sinon la voie sûre la plus proche (centre préféré à égalité).</summary>
        public static int PickResumeLane(int capturedLane,
            bool laneMinusSafe, bool laneZeroSafe, bool lanePlusSafe)
        {
            bool[] safe = { laneMinusSafe, laneZeroSafe, lanePlusSafe };
            int captured = Math.Max(-1, Math.Min(1, capturedLane));
            if (safe[captured + 1]) return captured;
            if (safe[1]) return 0;
            if (safe[0] && safe[2]) return captured < 0 ? -1 : 1;
            if (safe[0]) return -1;
            if (safe[2]) return 1;
            return 0; // tout est dégagé par PrepareContinueResume de toute façon
        }
    }
}
