using System;
using UnityEngine;

namespace PereNoelDash
{
    // =====================================================================
    // PUB RÉCOMPENSÉE VOLONTAIRE « Regarder une pub = +25 étoiles » (3.1).
    //
    // Règles (demande Mustapha, cahier V4 §12) :
    //  - 100 % volontaire : jamais forcée, jamais pendant une course,
    //    confirmation explicite avant le lancement (UI).
    //  - Récompense créditée UNIQUEMENT après visionnage complet.
    //    Abandon en cours = rien (ni étoiles, ni compteur consommé).
    //  - Limite quotidienne configurable par le OWNER (dashboard Économie,
    //    AdminStore.Data.Economy.RewardedAdDailyLimit, défaut 5/jour,
    //    0 = désactivé). Compteur persistant dans SaveData (reset UTC).
    //  - ADMOB RÉEL branché en 3.1 (AdMobRewardedAdProvider, SDK Google
    //    Mobile Ads Unity 11.7.0, UMP RGPD, classification G, aucun
    //    interstitiel). Crédit uniquement depuis le callback récompense
    //    du SDK.
    //  - REPLI SIMULATION TEST si la vraie pub n'est pas prête (SDK,
    //    réseau, consentement, plateforme non mobile) : compte à
    //    rebours local clairement étiqueté TEST, jamais présenté comme
    //    vraie pub. IsSimulation reflète l'état réel au moment de
    //    l'affichage, l'UI adapte ses textes.
    //  - Politique formats (V4) : interstitiel ABSENT (aucun code, aucun
    //    bloc), aucune bannière, aucune pub au démarrage/menu/en course.
    //    Lifetime/Club : aucune pub classique (il n'y en a pour
    //    personne) ; la récompensée +25 reste 100 % facultative pour
    //    tous, y compris Lifetime — jamais forcée, jamais un péage.
    //  - Environnements DEV/STAGING (IDs test Google) vs PROD (IDs
    //    Mustapha) : voir AdMobRewardedAdProvider.Environment. Jamais
    //    de clic de test sur le bloc de production.
    //  - App AdMob non publiée : examen app + profil paiement = Mustapha
    //    après publication Play. Idéalement SSV AdMob si un backend
    //    arrive ; en local, limite quotidienne + compteur.
    // =====================================================================

    /// <summary>Fournisseur de pub récompensée (simulation TEST ou AdMob réel).</summary>
    public interface IRewardedAdProvider
    {
        string SourceName { get; }   // "local-simulation" | "admob"
        bool IsSimulation { get; }
        bool IsAvailable { get; }
    }

    /// <summary>Simulation locale TEST : aucun SDK, aucune pub réelle.
    /// L'UI affiche un compte à rebours ; seul l'état « complet » crédite.</summary>
    public class SimulatedRewardedAdProvider : IRewardedAdProvider
    {
        public string SourceName { get { return "local-simulation"; } }
        public bool IsSimulation { get { return true; } }
        public bool IsAvailable { get { return true; } }
    }


    public static class RewardedAdService
    {
        /// <summary>Récompense fixe demandée par Mustapha : +25 étoiles.</summary>
        public const int RewardStars = 25;
        /// <summary>Limite par défaut si le OWNER n'a rien réglé.</summary>
        public const int DefaultDailyLimit = 5;
        /// <summary>Durée du visionnage simulé TEST (secondes).</summary>
        public const float SimulatedWatchSeconds = 5f;
        /// <summary>Interstitiel : absent par décision (jamais intrusif
        /// car inexistant). Constante de politique, pas un réglage.</summary>
        public const bool InterstitialEnabled = false;
        /// <summary>Bannières/pubs classiques : absentes pour tous,
        /// Lifetime/Club compris.</summary>
        public const bool ClassicAdsEnabled = false;

        /// <summary>Environnement AdMob courant (DEV/STAGING/PROD).</summary>
        public static AdEnvironment Environment
        {
            get { return AdMobRewardedAdProvider.Environment; }
        }

        public static string EnvironmentName
        {
            get { return AdMobRewardedAdProvider.EnvironmentName; }
        }

        /// <summary>Vraie pub AdMob prête à afficher maintenant ?</summary>
        public static bool RealAdReady
        {
            get { return AdMobRewardedAdProvider.Instance.IsReady; }
        }

        /// <summary>True si le prochain visionnage sera la simulation TEST
        /// (vraie pub non prête). L'UI étiquette honnêtement les deux cas.</summary>
        public static bool IsSimulation { get { return !RealAdReady; } }

        /// <summary>Démarre UMP + SDK + préchargement (idempotent).</summary>
        public static void EnsureAdMobInitialized()
        {
            AdMobRewardedAdProvider.Instance.EnsureInitialized();
        }

        /// <summary>Options de confidentialité UMP à exposer (RGPD) ?</summary>
        public static bool PrivacyOptionsRequired
        {
            get { return AdMobRewardedAdProvider.Instance.PrivacyOptionsRequired; }
        }

        public static void ShowPrivacyOptions()
        {
            AdMobRewardedAdProvider.Instance.ShowPrivacyOptions();
        }

        /// <summary>Affiche la vraie pub si prête. onReward uniquement
        /// depuis le callback récompense SDK. False = pas prête (aucun
        /// repli silencieux : l'UI refuse proprement).</summary>
        public static bool TryShowRealAd(Action onReward,
            Action onClosedNoReward, Action onFailed)
        {
            return AdMobRewardedAdProvider.Instance.TryShow(
                onReward, onClosedNoReward, onFailed);
        }

        /// <summary>Limite quotidienne réglée par le OWNER (0 = désactivé, max 20).</summary>
        public static int DailyLimit
        {
            get
            {
                try
                {
                    // PRODUCTION : réglage OWNER inerte, limite catalogue.
                    if (!EnvironmentConfig.OwnerToolsAllowed)
                        return DefaultDailyLimit;
                    int configured = AdminStore.Data.Economy.RewardedAdDailyLimit;
                    return Mathf.Clamp(configured, 0, 20);
                }
                catch { return DefaultDailyLimit; }
            }
        }

        private static string TodayKey { get { return DateTime.UtcNow.ToString("yyyy-MM-dd"); } }

        /// <summary>Visionnages complétés aujourd'hui (compteur persistant).</summary>
        public static int WatchedToday
        {
            get
            {
                SaveData data = SaveManager.Data;
                return data.RewardedAdDate == TodayKey
                    ? Mathf.Max(0, data.RewardedAdCountToday) : 0;
            }
        }

        public static int RemainingToday
        {
            get { return Mathf.Max(0, DailyLimit - WatchedToday); }
        }

        public static bool CanWatch
        {
            get
            {
                // Relance bornée (backoff + verrou consentement côté
                // provider) : une pub non chargée au démarrage (réseau,
                // consentement tardif) ne doit pas rester morte toute la
                // session. Sans effet si déjà prête/en cours/refusée.
                EnsureAdMobInitialized();
                // Build store : seule la vraie pub AdMob prête compte ;
                // le repli simulation +25 est réservé aux builds dev.
                return RemainingToday > 0
                    && (RealAdReady || DevTools.Enabled);
            }
        }

        /// <summary>
        /// À appeler UNIQUEMENT après visionnage complet (simulation TEST
        /// terminée, ou callback récompense SDK AdMob validé). Crédite
        /// +25 étoiles, incrémente le compteur persistant. False si limite
        /// atteinte (rien n'est crédité). L'abandon ne passe jamais ici.
        /// ATTENTION : ne pas exiger RealAdReady ici pour une vraie pub —
        /// au moment du callback récompense, la pub affichée est déjà
        /// consommée (et la suivante pas encore chargée) : exiger
        /// CanWatch rendait tout crédit réel impossible en build store.
        /// </summary>
        // Anti double-callback (4.0.1) : un second CompleteWatch dans
        // les 2 s suivant un crédit ne peut pas être un second
        // visionnage complet (simulation 5 s, vraie pub bien plus
        // longue + confirmation UI) : c'est un callback rejoué.
        private static float _lastCreditRealtime = -100f;

        public static bool CompleteWatch(bool realAd = false)
        {
            if (RemainingToday <= 0) return false;
            // Simulation TEST : builds dev uniquement, même si un
            // appelant contournait CanWatch/l'UI.
            if (!realAd && !DevTools.Enabled) return false;
            float now = Time.realtimeSinceStartup;
            if (now - _lastCreditRealtime < 2f)
            {
                Debug.LogWarning("[RewardedAd] CompleteWatch rejoué "
                    + "ignoré (anti double-crédit).");
                return false;
            }
            SaveData data = SaveManager.Data;
            if (data.RewardedAdDate != TodayKey)
            {
                data.RewardedAdDate = TodayKey;
                data.RewardedAdCountToday = 0;
            }
            data.RewardedAdCountToday++;
            data.RewardedAdTotalWatched = Mathf.Max(0, data.RewardedAdTotalWatched) + 1;
            _lastCreditRealtime = now;
            // Compteur et +25 dans la MÊME écriture immédiate : avant,
            // le compteur était sauvegardé puis les étoiles créditées
            // (et désormais coalescées) — un kill entre les deux
            // consommait le visionnage sans payer la récompense.
            EconomyManager.Instance.AddStars(RewardStars, immediate: true);
            string source = !realAd ? "SIMULATION TEST"
                : "admob " + EnvironmentName;
            Debug.Log("[RewardedAd] Visionnage complet (" + source
                + ") : +" + RewardStars + " étoiles ("
                + data.RewardedAdCountToday + "/" + DailyLimit + " aujourd'hui).");
            return true;
        }
    }
}
