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
    // =====================================================================
    public class AdMobRewardedAdProvider : IRewardedAdProvider
    {
        public const string AndroidAppId =
            "ca-app-pub-9995479950894538~7656747598";
        public const string AndroidRewardedUnitId =
            "ca-app-pub-9995479950894538/8475326049";
        // Pas d'app iOS créée pour l'instant : sur iOS aucune pub réelle
        // (offre absente en build store, simulation TEST en dev only)
        // tant que Mustapha n'a pas créé l'app iOS AdMob.
        public const string IosRewardedUnitId = "";
        // Bloc de TEST officiel Google (pubs fictives) : utilisé dans
        // les builds de développement pour ne jamais générer de trafic
        // invalide sur le vrai bloc (revue économie P1, appareil test).
        public const string AndroidTestRewardedUnitId =
            "ca-app-pub-3940256099942544/5224354917";

        public string SourceName { get { return "admob"; } }
        public bool IsSimulation { get { return false; } }
        public bool IsAvailable { get { return IsReady; } }
        /// <summary>True si le bloc de TEST Google est utilisé (build dev /
        /// éditeur / QA) : les logs ne doivent jamais le présenter comme
        /// une vraie pub monétisée.</summary>
        public bool UsingTestUnit
        {
            get
            {
#if UNITY_ANDROID
                return DevTools.Enabled;
#else
                return false;
#endif
            }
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
                // Build dev/éditeur/QA (APK de test Mustapha) : bloc de
                // test Google, jamais le vrai bloc (aucun trafic invalide,
                // y compris depuis l'éditeur). Build store : vrai bloc.
                return DevTools.Enabled
                    ? AndroidTestRewardedUnitId : AndroidRewardedUnitId;
#else
                return IosRewardedUnitId;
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
                    (UsingTestUnit ? "bloc TEST Google, build dev"
                                   : "bloc réel") + ").");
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
