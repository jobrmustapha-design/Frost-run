using System;
using UnityEngine;
#if UNITY_ANDROID || UNITY_IOS
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

namespace PereNoelDash
{
    // =====================================================================
    // ADMOB RÉEL (3.1) — pub récompensée volontaire +25 étoiles.
    //
    // Compte Mustapha (France/EUR), app FROST RUN Android non publiée :
    //  - App ID Android : ca-app-pub-9995479950894538~7656747598
    //    (aussi dans AndroidManifest meta-data APPLICATION_ID)
    //  - Bloc récompensé « FROST RUN - Pub 25 etoiles » :
    //    ca-app-pub-9995479950894538/8475326049 (récompense 25 étoiles)
    // IDs publics AdMob : commitables, ce ne sont pas des secrets.
    // Réglages compte+app (console, Mustapha) : classification max G
    // Tous publics, catégories sensibles bloquées, AUCUN interstitiel.
    //
    // Règles d'intégration :
    //  - Consentement UMP (RGPD France) AVANT toute demande de pub :
    //    ConsentInformation.Update + formulaire si requis ; on ne
    //    charge/affiche que si CanRequestAds().
    //  - RequestConfiguration MaxAdContentRating = G (tous publics).
    //  - Crédit UNIQUEMENT depuis le callback récompense du SDK
    //    (OnUserEarnedReward). Fermeture sans récompense = abandon,
    //    aucun crédit, compteur quotidien non consommé.
    //  - Confirmation explicite UI avant Show (UIManager), limite
    //    quotidienne OWNER conservée (RewardedAdService).
    //  - Si SDK/réseau/consentement indisponible ou plateforme non
    //    mobile : IsReady=false. Repli simulation TEST étiquetée
    //    réservé aux builds dev (DevTools) ; en build store, aucune
    //    pub prête = aucun crédit, jamais de grant gratuit.
    //  - Aucun interstitiel, aucune bannière : seul ce format existe.
    //    (Interstitiel ABSENT par décision, pas « limité » : aucun code,
    //    aucun bloc console à créer. Lifetime/Club = aucune pub
    //    classique ; la récompensée reste facultative pour tous.)
    //  - Aucune pub affichée au démarrage, dans les menus ni en pleine
    //    action : seul l'écran d'offre explicite (confirmation UI dans
    //    UIManager, hors course) appelle TryShow. Au démarrage on ne
    //    fait que consentement UMP (si la loi l'exige) + préchargement.
    //
    // ENVIRONNEMENTS (V4, séparation stricte TEST vs PRODUCTION) :
    //  - DEV     : éditeur / build de développement / QA (DevTools) ->
    //              IDs de TEST officiels Google, pubs fictives.
    //  - STAGING : build release compilé avec le define FROST_STAGING
    //              (EnvironmentConfig ; FROST_ENV_STAGING accepté en
    //              alias historique) (test fermé Play, pré-prod) ->
    //              IDs de TEST officiels Google aussi : JAMAIS de clic
    //              de test sur le bloc de production (trafic invalide,
    //              risque de suspension du compte AdMob de Mustapha).
    //  - PROD    : build store release sans define staging -> IDs
    //              réels de Mustapha ci-dessous, uniquement.
    //  Aucun define ne peut forcer PROD dans un build dev : la garde
    //  DevTools prime toujours (protection anti-clic-accidentel).
    //
    // iOS / ATT (documenté, pas encore actif) : aucune app iOS AdMob
    // créée, donc aucun ID iOS de production et aucune pub réelle iOS
    // (DEV/STAGING iOS = bloc de test Google). Quand Mustapha créera
    // l'app iOS : (1) renseigner IosAppId/IosRewardedUnitId réels,
    // (2) ajouter NSUserTrackingUsageDescription dans l'Info.plist et
    // demander l'autorisation App Tracking Transparency AVANT toute
    // pub personnalisée (refus = pubs non personnalisées, jamais de
    // blocage du jeu), (3) UMP reste la porte RGPD des deux plateformes.
    // =====================================================================
    /// <summary>Environnement publicitaire (voir en-tête).</summary>
    public enum AdEnvironment { Dev = 0, Staging = 1, Prod = 2 }
    public class AdMobRewardedAdProvider : IRewardedAdProvider
    {
        public const string AndroidAppId =
            "ca-app-pub-9995479950894538~7656747598";
        public const string AndroidRewardedUnitId =
            "ca-app-pub-9995479950894538/8475326049";
        // Pas d'app iOS créée pour l'instant : sur iOS aucune pub réelle
        // en PROD (offre absente en build store) tant que Mustapha n'a
        // pas créé l'app iOS AdMob (voir ATT dans l'en-tête).
        public const string IosAppId = "";
        public const string IosRewardedUnitId = "";
        // IDs de TEST OFFICIELS Google (pubs fictives, compte de test
        // 3940256099942544) : DEV + STAGING uniquement, jamais PROD.
        public const string AndroidTestAppId =
            "ca-app-pub-3940256099942544~3347511713";
        public const string AndroidTestRewardedUnitId =
            "ca-app-pub-3940256099942544/5224354917";
        public const string IosTestAppId =
            "ca-app-pub-3940256099942544~1458002511";
        public const string IosTestRewardedUnitId =
            "ca-app-pub-3940256099942544/1712485313";

        /// <summary>Environnement courant, aligné sur EnvironmentConfig
        /// (source unique DEV/STAGING/PRODUCTION) : DEV si DevTools
        /// (éditeur/debug/QA), STAGING si FROST_STAGING (alias historique
        /// FROST_ENV_STAGING accepté), sinon PROD. Audit 5.0.1 : avant,
        /// seul FROST_ENV_STAGING était lu ici — un build de test fermé
        /// compilé avec FROST_STAGING (le define documenté partout
        /// ailleurs) aurait demandé le bloc RÉEL, risque de trafic
        /// invalide sur le compte AdMob de Mustapha.</summary>
        public static AdEnvironment Environment
        {
            get
            {
                if (DevTools.Enabled) return AdEnvironment.Dev;
#if FROST_ENV_STAGING
                return AdEnvironment.Staging;
#else
                return EnvironmentConfig.IsProduction
                    ? AdEnvironment.Prod : AdEnvironment.Staging;
#endif
            }
        }

        public static string EnvironmentName
        {
            get
            {
                switch (Environment)
                {
                    case AdEnvironment.Dev: return "DEV (bloc TEST Google)";
                    case AdEnvironment.Staging:
                        return "STAGING (bloc TEST Google)";
                    default: return "PROD (bloc réel Mustapha)";
                }
            }
        }

        public string SourceName { get { return "admob"; } }
        public bool IsSimulation { get { return false; } }
        public bool IsAvailable { get { return IsReady; } }
        /// <summary>True si le bloc de TEST Google est utilisé (build dev /
        /// éditeur / QA) : les logs ne doivent jamais le présenter comme
        /// une vraie pub monétisée.</summary>
        public bool UsingTestUnit
        {
            get { return Environment != AdEnvironment.Prod; }
        }

        private static AdMobRewardedAdProvider _instance;
        public static AdMobRewardedAdProvider Instance
        {
            get
            {
                if (_instance == null) _instance = new AdMobRewardedAdProvider();
                return _instance;
            }
        }

#if UNITY_ANDROID || UNITY_IOS
        private RewardedAd _ad;
        private bool _initializing;
        private bool _initialized;
        private bool _loading;
        // Consentement refusé/ne permettant pas les pubs : verrouillé pour
        // la session (ne jamais ré-afficher le formulaire UMP en boucle
        // via les polls UI). Déverrouillé uniquement si l'utilisateur
        // rouvre les options de confidentialité et consent.
        private bool _consentBlocked;
        private DateTime _nextConsentAttemptUtc = DateTime.MinValue;
        private DateTime _nextLoadAttemptUtc = DateTime.MinValue;

        public bool IsReady
        {
            get { return _ad != null && _ad.CanShowAd(); }
        }

        private static string UnitId
        {
            get
            {
#if UNITY_ANDROID
                // DEV/STAGING : bloc de test Google, jamais le vrai bloc
                // (aucun trafic invalide, aucun clic de test sur prod).
                // PROD store : vrai bloc de Mustapha, uniquement là.
                return Environment != AdEnvironment.Prod
                    ? AndroidTestRewardedUnitId : AndroidRewardedUnitId;
#elif UNITY_IOS
                // iOS : test Google en DEV/STAGING ; PROD vide tant que
                // l'app iOS AdMob n'existe pas (aucune pub réelle).
                return Environment != AdEnvironment.Prod
                    ? IosTestRewardedUnitId : IosRewardedUnitId;
#else
                return "";
#endif
            }
        }

        /// <summary>UMP puis initialisation SDK puis préchargement.
        /// Idempotent, sans effet si déjà en cours/prêt.</summary>
        public void EnsureInitialized()
        {
            if (string.IsNullOrEmpty(UnitId)) return;
            if (_initialized)
            {
                // SDK prêt mais pub absente (échec réseau transitoire,
                // pub consommée) : recharger, avec backoff dans Load().
                if (!IsReady) Load();
                return;
            }
            if (_initializing || _consentBlocked) return;
            if (DateTime.UtcNow < _nextConsentAttemptUtc) return;
            _initializing = true;
            try
            {
                var parameters = new ConsentRequestParameters
                {
                    // Jeu tous publics mais pas « conçu pour enfants » :
                    // pas de tag mineur, classification G ci-dessous.
                    TagForUnderAgeOfConsent = false,
                };
                ConsentInformation.Update(parameters, updateError =>
                {
                    if (updateError != null)
                    {
                        Debug.LogWarning("[AdMob] UMP update: " +
                            updateError.Message);
                        _initializing = false;
                        // Retry borné (pas de boucle sur les polls UI).
                        _nextConsentAttemptUtc =
                            DateTime.UtcNow.AddSeconds(60);
                        return;
                    }
                    ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                    {
                        if (formError != null)
                            Debug.LogWarning("[AdMob] UMP form: " +
                                formError.Message);
                        if (!ConsentInformation.CanRequestAds())
                        {
                            Debug.Log("[AdMob] Consentement ne permet pas " +
                                "les pubs : aucune pub demandée " +
                                "(repli TEST dev uniquement).");
                            _initializing = false;
                            if (formError != null)
                            {
                                // Échec technique (réseau), pas un refus :
                                // retry borné, pas de verrou session.
                                _nextConsentAttemptUtc =
                                    DateTime.UtcNow.AddSeconds(60);
                            }
                            else
                            {
                                // Refus explicite : verrou session.
                                _consentBlocked = true;
                            }
                            return;
                        }
                        InitializeSdk();
                    });
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AdMob] UMP indisponible: " + e.Message);
                _initializing = false;
                _nextConsentAttemptUtc = DateTime.UtcNow.AddSeconds(60);
            }
        }

        private void InitializeSdk()
        {
            try
            {
                MobileAds.SetRequestConfiguration(new RequestConfiguration
                {
                    MaxAdContentRating = MaxAdContentRating.G,
                    TagForChildDirectedTreatment =
                        TagForChildDirectedTreatment.False,
                    TagForUnderAgeOfConsent =
                        TagForUnderAgeOfConsent.False,
                });
                MobileAds.Initialize(status =>
                {
                    _initialized = true;
                    _initializing = false;
                    Debug.Log("[AdMob] SDK initialisé, préchargement pub " +
                        "récompensée.");
                    Load();
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AdMob] Init SDK: " + e.Message);
                _initializing = false;
                _nextConsentAttemptUtc = DateTime.UtcNow.AddSeconds(60);
            }
        }

        private void Load()
        {
            if (!_initialized || _loading || IsReady) return;
            if (DateTime.UtcNow < _nextLoadAttemptUtc) return;
            if (!ConsentInformation.CanRequestAds()) return;
            _loading = true;
            RewardedAd.Load(UnitId, new AdRequest(), (ad, error) =>
            {
                _loading = false;
                if (error != null || ad == null)
                {
                    Debug.LogWarning("[AdMob] Chargement pub échoué: " +
                        (error != null ? error.GetMessage() : "ad null") +
                        " — nouvel essai dans 30 s max.");
                    _ad = null;
                    _nextLoadAttemptUtc = DateTime.UtcNow.AddSeconds(30);
                    return;
                }
                if (_ad != null) _ad.Destroy(); // jamais deux pubs en vie
                _ad = ad;
                Debug.Log("[AdMob] Pub récompensée prête (" +
                    EnvironmentName + ").");
            });
        }

        /// <summary>Options de confidentialité UMP (RGPD) : à exposer
        /// dans les réglages si le statut l'exige.</summary>
        public bool PrivacyOptionsRequired
        {
            get
            {
                try
                {
                    return ConsentInformation.PrivacyOptionsRequirementStatus
                        == PrivacyOptionsRequirementStatus.Required;
                }
                catch { return false; }
            }
        }

        public void ShowPrivacyOptions()
        {
            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                if (error != null)
                    Debug.LogWarning("[AdMob] Privacy options: "
                        + error.Message);
                // L'utilisateur a pu consentir à l'instant : déverrouiller
                // et (ré)initialiser/charger sans redémarrage de l'app.
                if (ConsentInformation.CanRequestAds())
                {
                    _consentBlocked = false;
                    if (_initialized) Load();
                    else EnsureInitialized();
                }
                else
                {
                    _consentBlocked = true;
                }
            });
        }

        /// <summary>Affiche la vraie pub. onReward UNIQUEMENT depuis le
        /// callback récompense SDK ; onClosedNoReward si fermeture sans
        /// récompense ; onFailed si affichage impossible. False si pas
        /// prête (aucun repli silencieux côté appelant).</summary>
        public bool TryShow(Action onReward, Action onClosedNoReward,
            Action onFailed)
        {
            if (!IsReady)
            {
                EnsureInitialized();
                Load();
                return false;
            }
            RewardedAd ad = _ad;
            _ad = null;
            bool rewarded = false;
            bool destroyed = false;
            // Failed puis Closed peuvent tous deux arriver : Destroy et
            // rechargement une seule fois, un seul callback terminal.
            Action destroyOnce = () =>
            {
                if (destroyed) return;
                destroyed = true;
                ad.Destroy();
                Load();
            };
            ad.OnAdFullScreenContentFailed += error =>
            {
                Debug.LogWarning("[AdMob] Affichage échoué: " +
                    error.GetMessage());
                bool first = !destroyed;
                destroyOnce();
                if (first && !rewarded && onFailed != null) onFailed();
            };
            ad.OnAdFullScreenContentClosed += () =>
            {
                bool first = !destroyed;
                destroyOnce();
                if (first && !rewarded && onClosedNoReward != null)
                    onClosedNoReward();
            };
            ad.Show(reward =>
            {
                // OnUserEarnedReward : seul chemin de crédit, montant
                // STRICTEMENT validé (revue P1) : le bloc est configuré
                // 25 étoiles ; tout autre montant = pas de crédit et
                // fermeture traitée comme sans récompense. En build dev
                // le bloc de test Google renvoie son propre montant :
                // accepté uniquement là (aucun trafic réel).
                if (rewarded) return; // callback récompense unique
                bool amountOk =
                    reward.Amount == RewardedAdService.RewardStars
                    || UsingTestUnit;
                if (!amountOk)
                {
                    Debug.LogWarning("[AdMob] Montant récompense refusé: "
                        + reward.Amount + " " + reward.Type
                        + " (attendu " + RewardedAdService.RewardStars
                        + ") : aucun crédit.");
                    return;
                }
                rewarded = true;
                Debug.Log("[AdMob] Récompense SDK validée ("
                    + (UsingTestUnit ? "bloc TEST Google" : "bloc réel")
                    + "): " + reward.Amount + " " + reward.Type);
                if (onReward != null) onReward();
            });
            return true;
        }
#else
        public bool IsReady { get { return false; } }
        public bool PrivacyOptionsRequired { get { return false; } }
        public void ShowPrivacyOptions() { }
        public void EnsureInitialized() { }
        public bool TryShow(Action onReward, Action onClosedNoReward,
            Action onFailed)
        {
            return false;
        }
#endif
    }
}
