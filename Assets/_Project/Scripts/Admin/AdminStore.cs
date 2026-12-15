using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PereNoelDash
{
    // =====================================================================
    // ÉTAT ADMIN OWNER — persistance locale unique (owner_admin.json dans
    // Application.persistentDataPath, séparé de save.json joueur).
    // Contient : hash du code OWNER, journal d'audit, état d'abonnement
    // SIMULÉ (TEST), utilisateurs SIMULÉS (TEST), surcharges de réglage
    // (personnages / circuits / économie / météo-effets) et mode TEST.
    // Aucun secret en clair, rien de ceci n'est commité dans le repo :
    // le fichier ne vit que sur l'appareil du propriétaire.
    // =====================================================================

    public enum WeatherMode { Auto = 0, Clear = 1, Snow = 2, Rain = 3, Storm = 4, Fog = 5 }

    [Serializable]
    public class HeroOverride
    {
        public int CharacterId;                 // (int)CharacterId
        public bool Enabled = true;             // false = retiré de la sélection (interface de réglage)
        public bool ForceUnlocked;              // débloqué par le OWNER
        public int PriceStarsOverride = -1;     // -1 = prix catalogue
        public int PriceGiftsOverride = -1;
        public float SpeedMultiplier = 1f;      // appliqué via OwnerOverrides (consommé par gameplay)
        public float PowerMultiplier = 1f;
    }

    [Serializable]
    public class TrackOverride
    {
        public int TrackId;                     // (int)TrackId
        public bool Enabled = true;
        public bool ForceUnlocked;
        public float DifficultyMultiplier = 1f; // 0.5 facile .. 2 difficile (consommé par gameplay)
        public float RewardMultiplier = 1f;
        public bool WeatherEnabled = true;      // interface météo : le système météo lit OwnerOverrides
        public bool EffectsEnabled = true;      // appliqué à EffectsManager quand présent
        public int WeatherMode;                 // (int)WeatherMode
    }

    [Serializable]
    public class EconomyConfig
    {
        public int SkinPrice1Override = -1;     // -1 = prix catalogue (400, grille 3.1)
        public int SkinPrice2Override = -1;     // -1 = prix catalogue (1 000, grille 3.1)
        public int RewardedAdDailyLimit = 5;    // pubs récompensées +25 étoiles / jour (0 = désactivé)
        public float GlobalRewardMultiplier = 1f;
        public string ActiveOfferName = "";     // ex. "Noël -40%" (affichage/rapport, pas de store)
        public int OfferDiscountPercent;
        public int TotalStarsGrantedByOwner;
        public int TotalGiftsGrantedByOwner;
    }

    /// <summary>Surcharge OWNER d'une station radio (catalogue/prix/accès).</summary>
    [Serializable]
    public class RadioStationOverride
    {
        public string StationId;
        public bool Enabled = true;
        public int PriceCents = -1; // -1 = prix catalogue
        public int Access = -1;     // -1 = accès catalogue, sinon (int)RadioAccess
    }

    [Serializable]
    public class AdminData
    {
        public int Version = 1;
        public OwnerPinRecord Pin = new OwnerPinRecord();
        public List<AuditEntry> Audit = new List<AuditEntry>();
        public bool TestModeEnabled;            // MODE TEST OWNER (badge TEST visible en jeu)
        public SubscriptionState Subscription = new SubscriptionState();
        public List<UserAccount> SimulatedUsers = new List<UserAccount>();
        public List<HeroOverride> Heroes = new List<HeroOverride>();
        public List<TrackOverride> Tracks = new List<TrackOverride>();
        public EconomyConfig Economy = new EconomyConfig();
        public List<RadioStationOverride> RadioStations = new List<RadioStationOverride>();
        // Clés ajoutées à SaveData.OwnedSkins par le Premium TEST, pour
        // pouvoir les retirer proprement à l'expiration (on ne touche
        // jamais aux déblocages gagnés/achetés par le joueur).
        // Réconciliées automatiquement (ReconcilePremiumGrants).
        public List<string> PremiumTestGrantedKeys = new List<string>();
        // Clés ajoutées par le OWNER via le dashboard PIN (« Tout
        // débloquer », déblocage forcé, skins donnés) SANS abonnement :
        // jamais retirées par la réconciliation d'expiration, seulement
        // par un Revert explicite (effacement simulation / mode TEST off).
        public List<string> OwnerGrantedKeys = new List<string>();
    }

    /// <summary>
    /// Accès central à l'état admin + services (auth simulée, abonnement
    /// simulé). Chargement paresseux, écriture atomique comme SaveManager.
    /// </summary>
    public static class AdminStore
    {
        private const string FileName = "owner_admin.json";
        private static AdminData _data;
        private static bool _loaded;
        private static string _pathOverride; // tests / outils uniquement

        private static LocalSimulatedSubscriptionService _subscriptions;
        private static LocalSimulatedAuthService _auth;

        public static string FilePath
        {
            get { return _pathOverride ?? Path.Combine(Application.persistentDataPath, FileName); }
        }

        public static void SetFilePathForTests(string path)
        {
            _pathOverride = path;
            _loaded = false;
            _data = null;
            _subscriptions = null;
            _auth = null;
            if (!string.IsNullOrEmpty(path))
            {
                string dir = Path.GetDirectoryName(path);
                DeviceEntitlementKeyProvider.SetSecretPathForTests(
                    Path.Combine(dir ?? "", "entitlement_install_secret.bin"));
            }
        }

        public static AdminData Data
        {
            get
            {
                WireOwnerPriceHooks();
                if (!_loaded) Load();
                return _data;
            }
        }

        /// <summary>
        /// Réglages OWNER prix réellement consommés (revue P1) : les
        /// surcharges héros (étoiles/cadeaux) et skins du dashboard sont
        /// branchées sur CharacterCatalog / EconomyManager par délégués
        /// (même pattern que CircuitCatalog : pas de dépendance inverse,
        /// logique testable hors Unity). Affiché == débité partout.
        /// </summary>
        private static bool _priceHooksWired;
        private static void WireOwnerPriceHooks()
        {
            if (_priceHooksWired) return;
            _priceHooksWired = true;
            CharacterCatalog.OwnerUnlockPriceOverride = (id, currency) =>
            {
                // PRODUCTION : surcharge prix OWNER inerte (catalogue).
                if (!EnvironmentConfig.OwnerToolsAllowed) return -1;
                HeroOverride o = OwnerOverrides.Hero(id);
                if (o == null) return -1;
                return currency == UnlockCurrency.Gifts
                    ? o.PriceGiftsOverride : o.PriceStarsOverride;
            };
            EconomyManager.OwnerSkinPriceOverride = skinIndex =>
            {
                if (!EnvironmentConfig.OwnerToolsAllowed) return -1;
                EconomyConfig e = Data.Economy;
                if (skinIndex == 1) return e.SkinPrice1Override;
                if (skinIndex == 2) return e.SkinPrice2Override;
                return -1;
            };
        }

        public static LocalSimulatedSubscriptionService Subscriptions
        {
            get
            {
                if (_subscriptions == null)
                {
                    // Simulation TEST : DEV/STAGING uniquement, jamais
                    // PRODUCTION ; état scellé HMAC lié à l'appareil.
                    _subscriptions = new LocalSimulatedSubscriptionService(Data.Subscription,
                        clockUtc: null,
                        onPersist: state => { Data.Subscription = state; Save(); },
                        simulationAllowed: EnvironmentConfig.OwnerToolsAllowed,
                        keyProvider: DeviceEntitlementKeyProvider.Instance);
                    PremiumAccess.Bind(_subscriptions);
                    // P0-1 : TOUTE transition d'abonnement (activation,
                    // annulation échue, expiration Refresh, remboursement,
                    // effacement) réconcilie immédiatement les clés unlock
                    // persistées, même si l'accès passe par PremiumAccess
                    // seul sans repasser par ce getter.
                    _subscriptions.OnChanged += state => ReconcilePremiumGrants();
                    MigrateLegacyMetaSubscription();
                }
                ReconcilePremiumGrants();
                return _subscriptions;
            }
        }

        public static LocalSimulatedAuthService Auth
        {
            get
            {
                if (_auth == null)
                {
                    _auth = new LocalSimulatedAuthService(Data.SimulatedUsers,
                        onPersist: users => { Data.SimulatedUsers = users; Save(); },
                        seedTestUsersIfEmpty: EnvironmentConfig.AllowsTestGrants);
                    // Première initialisation : figer les utilisateurs TEST semés.
                    if (Data.SimulatedUsers == null || Data.SimulatedUsers.Count == 0)
                    {
                        Data.SimulatedUsers = _auth.SimulatedUsers;
                        Save();
                    }
                }
                return _auth;
            }
        }

        /// <summary>
        /// Fusion 3.1 du double système d'abonnement : un Club/Pass acheté
        /// dans l'ancien MetaHub (MetaData.*EndUtcTicks, sans droits héros)
        /// est importé une fois dans l'état unique SubscriptionState, fin
        /// conservée, puis les champs legacy sont effacés. Le Club (sur-
        /// ensemble) prime sur le Pass si les deux existaient.
        /// </summary>
        private static void MigrateLegacyMetaSubscription()
        {
            // PRODUCTION : ne jamais créer un droit TEST depuis l'ancien
            // système (les champs legacy restent tels quels, inertes).
            if (EnvironmentConfig.IsProduction) return;
            try
            {
                MetaData meta = MetaStore.Data;
                long now = DateTime.UtcNow.Ticks;
                bool club = meta.ClubEndUtcTicks > now;
                bool pass = meta.SeasonPassEndUtcTicks > now;
                if (!club && !pass)
                {
                    if (meta.ClubEndUtcTicks != 0 || meta.SeasonPassEndUtcTicks != 0)
                    {
                        meta.ClubEndUtcTicks = 0;
                        meta.SeasonPassEndUtcTicks = 0;
                        MetaStore.Save();
                    }
                    return;
                }
                BillingResult result = club
                    ? _subscriptions.ImportLegacyTestEntitlement(
                        SubscriptionPlanId.PremiumMonthly, meta.ClubEndUtcTicks)
                    : _subscriptions.ImportLegacyTestEntitlement(
                        SubscriptionPlanId.SeasonPass, meta.SeasonPassEndUtcTicks);
                meta.ClubEndUtcTicks = 0;
                meta.SeasonPassEndUtcTicks = 0;
                MetaStore.Save();
                if (result.Ok)
                {
                    ApplyPremiumTestGrants();
                    Audit("subscription_legacy_migrated", result.Message);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AdminStore] Migration abonnement legacy impossible : " + e.Message);
            }
        }

        /// <summary>Enveloppe signée du fichier admin (audit 5.0.0) :
        /// Payload = JSON AdminData, Tag = HMAC-SHA256 du payload avec
        /// la clé dérivée du secret d'installation lié à l'appareil.
        /// Avant : aucun checksum, éditer le JSON suffisait à forger
        /// Premium Lifetime / mode TEST / déblocages forcés.</summary>
        [Serializable]
        private class AdminFileEnvelope
        {
            public int Version = 2;
            public string Payload = "";
            public string Tag = "";
        }

        /// <summary>Parse vérifié. legacy=true pour l'ancien format non
        /// signé (migration unique, voir Load). False si tag invalide,
        /// JSON illisible ou downgrade legacy après migration.</summary>
        private static bool TryParseAdmin(string json, out AdminData data, out bool legacy)
        {
            data = null;
            legacy = false;
            if (string.IsNullOrEmpty(json)) return false;
            AdminFileEnvelope envelope = JsonUtility.FromJson<AdminFileEnvelope>(json);
            if (envelope != null && !string.IsNullOrEmpty(envelope.Payload))
            {
                if (!EntitlementIntegrity.VerifyTag(envelope.Payload, envelope.Tag,
                        DeviceEntitlementKeyProvider.Instance.DerivedKey))
                    return false; // altéré, copié d'un autre appareil, ou secret perdu
                data = JsonUtility.FromJson<AdminData>(envelope.Payload);
                return data != null;
            }
            // Ancien format non signé : accepté UNE fois, uniquement si
            // le secret d'installation n'existait pas encore au premier
            // accès du processus (première mise à jour vers le build
            // durci). Ensuite, un fichier non signé est un downgrade.
            if (DeviceEntitlementKeyProvider.SecretExistedAtFirstAccess)
                return false;
            data = JsonUtility.FromJson<AdminData>(json);
            legacy = data != null;
            return legacy;
        }

        /// <summary>Migration legacy : le PIN et l'audit sont conservés,
        /// mais aucun privilège non signé n'est honoré (mode TEST,
        /// surcharges prix/déblocage, clés octroyées retirées de la
        /// sauvegarde). L'abonnement non signé sera révoqué par le
        /// service ; le OWNER le ré-accorde depuis le dashboard
        /// DEV/STAGING, puis tout est scellé.</summary>
        private static void StripLegacyPrivileges(AdminData d)
        {
            d.TestModeEnabled = false;
            d.Heroes = new List<HeroOverride>();
            d.Tracks = new List<TrackOverride>();
            d.Economy = new EconomyConfig();
            d.RadioStations = new List<RadioStationOverride>();
            if (d.PremiumTestGrantedKeys.Count > 0 || d.OwnerGrantedKeys.Count > 0)
            {
                List<string> owned = SaveManager.Data.OwnedSkins;
                foreach (string key in d.PremiumTestGrantedKeys) owned.Remove(key);
                foreach (string key in d.OwnerGrantedKeys) owned.Remove(key);
                d.PremiumTestGrantedKeys.Clear();
                d.OwnerGrantedKeys.Clear();
                SaveManager.Save();
            }
            AuditLog.Add(d.Audit, "admin_legacy_migrated",
                "Ancien owner_admin.json non signé migré : privilèges non signés retirés, fichier scellé HMAC.",
                DateTime.UtcNow);
        }

        public static AdminData Load()
        {
            _loaded = true;
            bool fileExisted = false;
            try
            {
                string main = File.Exists(FilePath) ? File.ReadAllText(FilePath) : null;
                string bak = EconomySaveIntegrity.ReadBackup(FilePath);
                fileExisted = main != null || bak != null;
                AdminData parsed;
                bool legacy;
                if (TryParseAdmin(main, out parsed, out legacy))
                {
                    _data = Sanitize(parsed);
                    if (legacy) { StripLegacyPrivileges(_data); Save(); }
                    NeutralizeTestStateInProduction();
                    return _data;
                }
                if (TryParseAdmin(bak, out parsed, out legacy))
                {
                    Debug.LogWarning("[AdminStore] owner_admin.json corrompu/altéré : restauré depuis la copie de secours signée.");
                    _data = Sanitize(parsed);
                    if (legacy) StripLegacyPrivileges(_data);
                    NeutralizeTestStateInProduction();
                    Save();
                    return _data;
                }
                if (fileExisted)
                    Debug.LogWarning("[AdminStore] owner_admin.json rejeté (intégrité) : quarantaine.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AdminStore] Lecture impossible (" + e.Message + "), état admin réinitialisé.");
            }
            _data = Sanitize(new AdminData());
            if (fileExisted)
            {
                // Quarantaine fail-closed : un fichier présent mais non
                // vérifiable ne doit ni donner de droits, ni permettre de
                // définir un nouveau PIN (sinon forger le fichier =
                // prendre le dashboard). PIN factice jamais vérifiable ;
                // récupération = effacer les données de l'app.
                _data.Pin = new OwnerPinRecord
                {
                    SaltBase64 = Convert.ToBase64String(new byte[16]),
                    HashBase64 = Convert.ToBase64String(new byte[32]),
                    Iterations = 100000,
                    CreatedUtcTicks = DateTime.UtcNow.Ticks
                };
                AuditLog.Add(_data.Audit, "admin_integrity_quarantine",
                    "owner_admin.json non vérifiable rejeté : aucun privilège, PIN verrouillé.",
                    DateTime.UtcNow);
                Save();
            }
            return _data;
        }

        /// <summary>
        /// PRODUCTION : neutralise tout état OWNER/TEST persisté par un
        /// build DEV/STAGING installé avant (même package, données
        /// conservées lors d'une mise à jour) ou par l'ancien dashboard
        /// accessible au joueur. Sans cela, fermer le dashboard ne
        /// suffirait pas : mode TEST, Premium simulé et clés unlock
        /// octroyées resteraient effectifs en production.
        /// - TestModeEnabled forcé à false ;
        /// - abonnement SIMULÉ (IsTest) effacé (un futur droit store
        ///   réel, IsTest=false, n'est jamais touché) ;
        /// - clés unlock suivies Premium TEST / OWNER retirées de la
        ///   sauvegarde (GrantKey ne suit que des clés non acquises par
        ///   le joueur : aucun acquis légitime n'est retiré).
        /// Les surcharges (prix/circuits/météo/radio) ne sont pas
        /// effacées mais rendues inertes à la lecture (OwnerOverrides,
        /// hooks prix, RadioManager) : réinstaller un build DEV les
        /// retrouve, un build PRODUCTION ne les applique jamais.
        /// Idempotent ; journalisé une seule fois quand il agit.
        /// </summary>
        private static void NeutralizeTestStateInProduction()
        {
            if (!EnvironmentConfig.IsProduction || _data == null) return;
            bool changed = false;
            if (_data.TestModeEnabled) { _data.TestModeEnabled = false; changed = true; }
            SubscriptionState sub = _data.Subscription;
            if (sub != null && sub.IsTest
                && sub.StatusEnum != SubscriptionStatus.None)
            {
                sub.PlanId = (int)SubscriptionPlanId.None;
                sub.Status = (int)SubscriptionStatus.None;
                sub.StartedUtcTicks = 0;
                sub.CurrentPeriodEndUtcTicks = 0;
                sub.GraceEndUtcTicks = 0;
                sub.AutoRenew = false;
                sub.IsTest = false;
                sub.Source = "";
                sub.TransactionId = "";
                changed = true;
            }
            if (_data.PremiumTestGrantedKeys.Count > 0
                || _data.OwnerGrantedKeys.Count > 0)
            {
                List<string> owned = SaveManager.Data.OwnedSkins;
                foreach (string key in _data.PremiumTestGrantedKeys)
                    owned.Remove(key);
                foreach (string key in _data.OwnerGrantedKeys)
                    owned.Remove(key);
                _data.PremiumTestGrantedKeys.Clear();
                _data.OwnerGrantedKeys.Clear();
                SaveManager.Save();
                changed = true;
            }
            if (!changed) return;
            AuditLog.Add(_data.Audit, "prod_test_state_neutralized",
                "État OWNER/TEST persisté neutralisé au démarrage PRODUCTION.",
                DateTime.UtcNow);
            Save();
        }

        public static void Save()
        {
            if (!_loaded) Load();
            try
            {
                string payload = JsonUtility.ToJson(_data, true);
                var envelope = new AdminFileEnvelope
                {
                    Version = 2,
                    Payload = payload,
                    Tag = EntitlementIntegrity.ComputeTag(payload,
                        DeviceEntitlementKeyProvider.Instance.DerivedKey)
                };
                EconomySaveIntegrity.WriteAtomicWithBackup(
                    FilePath, JsonUtility.ToJson(envelope, true));
            }
            catch (Exception e)
            {
                Debug.LogError("[AdminStore] Écriture impossible : " + e.Message);
            }
        }

        /// <summary>Journalise une action OWNER (horodatée) et persiste.</summary>
        public static void Audit(string action, string detail)
        {
            AuditLog.Add(Data.Audit, action, detail, DateTime.UtcNow);
            Save();
        }

        private static AdminData Sanitize(AdminData d)
        {
            if (d.Pin == null) d.Pin = new OwnerPinRecord();
            if (d.Audit == null) d.Audit = new List<AuditEntry>();
            if (d.Subscription == null) d.Subscription = new SubscriptionState();
            if (d.Subscription.History == null) d.Subscription.History = new List<SubscriptionEvent>();
            if (d.SimulatedUsers == null) d.SimulatedUsers = new List<UserAccount>();
            if (d.Heroes == null) d.Heroes = new List<HeroOverride>();
            if (d.Tracks == null) d.Tracks = new List<TrackOverride>();
            if (d.Economy == null) d.Economy = new EconomyConfig();
            if (d.RadioStations == null) d.RadioStations = new List<RadioStationOverride>();
            foreach (RadioStation station in RadioCatalog.Stations)
                if (d.RadioStations.Find(r => r.StationId == station.Id) == null)
                    d.RadioStations.Add(new RadioStationOverride { StationId = station.Id });
            if (d.PremiumTestGrantedKeys == null) d.PremiumTestGrantedKeys = new List<string>();
            if (d.OwnerGrantedKeys == null) d.OwnerGrantedKeys = new List<string>();
            // Garantir une surcharge par personnage / circuit.
            foreach (CharacterId id in Enum.GetValues(typeof(CharacterId)))
                if (d.Heroes.Find(h => h.CharacterId == (int)id) == null)
                    d.Heroes.Add(new HeroOverride { CharacterId = (int)id });
            foreach (TrackId id in Enum.GetValues(typeof(TrackId)))
                if (d.Tracks.Find(t => t.TrackId == (int)id) == null)
                    d.Tracks.Add(new TrackOverride { TrackId = (int)id });
            return d;
        }

        // ---------------- Premium TEST : droits effectifs en jeu ----------------
        // Le Premium simulé débloque réellement personnages + skins du
        // compte local (clés SaveData.OwnedSkins, format CharacterManager
        // "frost:unlock:<id>" et EconomyManager "<hero>:<skin>"), en
        // mémorisant exactement les clés ajoutées pour les retirer à la
        // désactivation sans toucher aux acquis du joueur.

        /// <summary>Clés que le droit premium courant doit garantir :
        /// héros classiques payants si premium, tenues des 7 héros
        /// ("&lt;id&gt;:&lt;skin&gt;", Santa/Elaphe/Arsalan inclus) si Club
        /// (AllSkinsUnlocked). Pass = héros seuls, sans tenues.
        /// Elaphe/Arsalan (MYTHIQUES) ne reçoivent JAMAIS de clé unlock
        /// persistée : leur droit est lu en direct
        /// (MythicHeroesUnlocked), donc l'expiration les reverrouille
        /// même si une clé traînait dans une ancienne sauvegarde.</summary>
        private static List<string> DesiredPremiumKeys()
        {
            List<string> desired = new List<string>();
            PremiumEntitlements ent = PremiumAccess.Entitlements;
            if (!ent.IsPremium) return desired;
            // PRODUCTION : un droit simulé TEST ne garantit aucune clé
            // (défense en profondeur, la neutralisation au Load a déjà
            // effacé l'état ; un droit store réel IsTest=false passe).
            if (EnvironmentConfig.IsProduction && ent.IsTest) return desired;
            foreach (CharacterId id in Enum.GetValues(typeof(CharacterId)))
            {
                if (CharacterCatalog.Get(id).IsFree) continue;
                if (CharacterCatalog.RequiresSubscription(id)) continue;
                desired.Add("frost:unlock:" + (int)id);
            }
            if (ent.AllSkinsUnlocked)
                for (int hero = 0; hero < CharacterCatalog.Count; hero++)
                    for (int skin = 1; skin < EconomyManager.SkinCount; skin++)
                        desired.Add(hero + ":" + skin);
            return desired;
        }

        /// <summary>
        /// Applique les grants du droit premium actif (idempotent).
        /// Sans premium actif, ce n'est PAS un grant gratuit joueur
        /// (P0-2) : les seuls appelants sans premium sont le dashboard
        /// OWNER protégé par PIN (« Tout débloquer », skins donnés) et
        /// les directeurs QA — leurs clés partent alors dans
        /// OwnerGrantedKeys, jamais réconciliées comme une expiration.
        /// Les achats boutique sont gatés DevTools côté UI avant tout
        /// appel, et l'activation d'abonnement réconcilie via OnChanged.
        /// </summary>
        public static void ApplyPremiumTestGrants()
        {
            if (PremiumAccess.IsPremium)
            {
                ReconcilePremiumGrants();
                return;
            }
            GrantAllForOwner();
        }

        /// <summary>Grant OWNER explicite (dashboard PIN uniquement) :
        /// héros classiques + tenues des 7 héros, clés suivies dans
        /// OwnerGrantedKeys. Elaphe/Arsalan ne sont PAS débloqués par
        /// une clé : le OWNER les ouvre via le Premium TEST (droit
        /// Lifetime TEST), comme un abonnement actif.</summary>
        public static void GrantAllForOwner()
        {
            // PRODUCTION : aucun grant OWNER, quel que soit l'appelant
            // (dashboard fermé, QA fermés, futur code joueur).
            if (!EnvironmentConfig.OwnerToolsAllowed) return;
            List<string> owned = SaveManager.Data.OwnedSkins;
            foreach (CharacterId id in Enum.GetValues(typeof(CharacterId)))
            {
                if (CharacterCatalog.Get(id).IsFree) continue;
                if (CharacterCatalog.RequiresSubscription(id)) continue;
                GrantKey(owned, "frost:unlock:" + (int)id, Data.OwnerGrantedKeys);
            }
            for (int hero = 0; hero < CharacterCatalog.Count; hero++)
                for (int skin = 1; skin < EconomyManager.SkinCount; skin++)
                    GrantKey(owned, hero + ":" + skin, Data.OwnerGrantedKeys);
            SaveManager.Save();
            Save();
        }

        private static void GrantKey(List<string> owned, string key,
            List<string> tracking)
        {
            if (owned.Contains(key)) return; // déjà acquis : ne pas y toucher
            owned.Add(key);
            if (!tracking.Contains(key)) tracking.Add(key);
        }

        private static bool _reconcilingPremium;

        /// <summary>
        /// Réconciliation par ensemble désiré (revue économie P0-1) :
        /// les clés premium suivies sont alignées sur le droit courant
        /// à chaque transition (OnChanged), chaque accès Subscriptions
        /// et au démarrage (GameBootstrap). Couvre expiration Pass 30 j,
        /// annulation échue, remboursement, redémarrage après expiration,
        /// rétrogradation Club -> Pass (tenues retirées), montée
        /// Pass -> Club (tenues ajoutées) et revert partiel suivi d'un
        /// échec d'activation. Les clés gagnées/achetées par le joueur
        /// (non suivies) et les grants OWNER ne sont jamais touchées :
        /// un héros premium ne reste jamais acquis après expiration,
        /// et un acquis gratuit n'est jamais retiré.
        /// </summary>
        public static void ReconcilePremiumGrants()
        {
            if (_reconcilingPremium || _subscriptions == null) return;
            _reconcilingPremium = true;
            try
            {
                List<string> desired = DesiredPremiumKeys();
                List<string> owned = SaveManager.Data.OwnedSkins;
                List<string> tracked = Data.PremiumTestGrantedKeys;
                bool changed = false;
                for (int i = tracked.Count - 1; i >= 0; i--)
                {
                    if (desired.Contains(tracked[i])) continue;
                    owned.Remove(tracked[i]);
                    tracked.RemoveAt(i);
                    changed = true;
                }
                foreach (string key in desired)
                {
                    if (owned.Contains(key)) continue;
                    owned.Add(key);
                    if (!tracked.Contains(key)) tracked.Add(key);
                    changed = true;
                }
                if (!changed) return;
                SaveManager.Save();
                Save();
                if (!PremiumAccess.IsPremium)
                    Audit("subscription_expired_reconciled",
                        "Droits premium expirés : clés unlock retirées.");
                ResetSelectionIfRelocked();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AdminStore] Réconciliation premium : "
                    + e.Message);
            }
            finally { _reconcilingPremium = false; }
        }

        /// <summary>Retrait explicite complet (effacement simulation,
        /// mode TEST OWNER off, changement de formule côté boutique) :
        /// grants premium ET OWNER. La réconciliation automatique, elle,
        /// ne touche jamais aux grants OWNER.</summary>
        public static void RevertPremiumTestGrants()
        {
            List<string> owned = SaveManager.Data.OwnedSkins;
            foreach (string key in Data.PremiumTestGrantedKeys) owned.Remove(key);
            foreach (string key in Data.OwnerGrantedKeys) owned.Remove(key);
            Data.PremiumTestGrantedKeys.Clear();
            Data.OwnerGrantedKeys.Clear();
            SaveManager.Save();
            Save();
            ResetSelectionIfRelocked();
        }

        private static void ResetSelectionIfRelocked()
        {
            // Si le personnage sélectionné vient d'être reverrouillé,
            // revenir à Niko. Au démarrage précoce (GameManager absent),
            // CharacterManager.RestoreSelection fait le même repli.
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.Characters != null
                && !gm.Characters.IsUnlocked(gm.Characters.SelectedCharacter))
                gm.Characters.TrySelectCharacter(CharacterId.Niko);
        }

        /// <summary>
        /// Applique les réglages météo/effets d'un circuit à ce qui existe
        /// déjà (EffectsManager). Le futur système météo doit lire
        /// OwnerOverrides.WeatherModeFor / WeatherEnabledFor au démarrage
        /// de course : c'est l'interface de réglage, pas un second moteur.
        /// </summary>
        public static void ApplyTrackEnvironment(TrackId track)
        {
            TrackOverride o = OwnerOverrides.Track(track);
            if (GameManager.Instance == null) return; // ne pas créer EffectsManager hors partie
            EffectsManager fx = EffectsManager.Instance;
            if (fx == null || o == null) return;
            fx.AutoEffectsEnabled = o.EffectsEnabled;
            // Météo stricte V4 : neige UNIQUEMENT Royaume de glace /
            // Village de Noël, même en forçage OWNER Snow.
            bool snow = o.WeatherEnabled && CircuitCatalog.SnowAllowed(track)
                && (o.WeatherMode == (int)WeatherMode.Snow
                    || o.WeatherMode == (int)WeatherMode.Auto);
            fx.SetAmbientSnow(snow && o.EffectsEnabled, 1f);
        }
    }

    /// <summary>
    /// Lecture des surcharges OWNER par le gameplay / l'UI. Valeurs par
    /// défaut = comportement catalogue inchangé tant que le OWNER n'a
    /// rien réglé. Points de consommation prévus : sélection personnage
    /// (Enabled, prix), démarrage de course (difficulté, récompenses,
    /// météo), boutique (prix skins, offre).
    /// </summary>
    public static class OwnerOverrides
    {
        /// <summary>PRODUCTION : toutes les surcharges ci-dessous sont
        /// inertes et renvoient le comportement catalogue, même si un
        /// owner_admin.json de build DEV traîne sur l'appareil. Seuls
        /// DEV/STAGING (dashboard accessible) les appliquent.</summary>
        private static bool Active
        {
            get { return EnvironmentConfig.OwnerToolsAllowed; }
        }

        public static HeroOverride Hero(CharacterId id)
        {
            return AdminStore.Data.Heroes.Find(h => h.CharacterId == (int)id);
        }

        public static TrackOverride Track(TrackId id)
        {
            return AdminStore.Data.Tracks.Find(t => t.TrackId == (int)id);
        }

        public static bool IsHeroEnabled(CharacterId id)
        {
            if (!Active) return true;
            HeroOverride o = Hero(id);
            return o == null || o.Enabled;
        }

        public static bool IsHeroForceUnlocked(CharacterId id)
        {
            if (!Active) return false;
            HeroOverride o = Hero(id);
            return o != null && o.ForceUnlocked;
        }

        public static int HeroPriceStars(CharacterId id)
        {
            // MYTHIQUE : valeur catalogue fixe, surcharge ignorée
            // (aligné CharacterDefinition.UnlockCost). PRODUCTION :
            // surcharge ignorée pour tous les héros.
            if (!Active || CharacterCatalog.RequiresSubscription(id))
                return CharacterCatalog.Get(id).UnlockCostStars;
            HeroOverride o = Hero(id);
            return o != null && o.PriceStarsOverride >= 0
                ? o.PriceStarsOverride : CharacterCatalog.Get(id).UnlockCostStars;
        }

        public static int HeroPriceGifts(CharacterId id)
        {
            if (!Active || CharacterCatalog.RequiresSubscription(id))
                return CharacterCatalog.Get(id).UnlockCostGifts;
            HeroOverride o = Hero(id);
            return o != null && o.PriceGiftsOverride >= 0
                ? o.PriceGiftsOverride : CharacterCatalog.Get(id).UnlockCostGifts;
        }

        public static float HeroSpeedMultiplier(CharacterId id)
        {
            if (!Active) return 1f;
            HeroOverride o = Hero(id);
            return o != null ? Mathf.Clamp(o.SpeedMultiplier, 0.5f, 2f) : 1f;
        }

        public static float HeroPowerMultiplier(CharacterId id)
        {
            if (!Active) return 1f;
            HeroOverride o = Hero(id);
            return o != null ? Mathf.Clamp(o.PowerMultiplier, 0.25f, 4f) : 1f;
        }

        public static bool IsTrackEnabled(TrackId id)
        {
            if (!Active) return true;
            TrackOverride o = Track(id);
            return o == null || o.Enabled;
        }

        public static bool IsTrackForceUnlocked(TrackId id)
        {
            if (!Active) return false;
            TrackOverride o = Track(id);
            return o != null && o.ForceUnlocked;
        }

        public static float TrackDifficultyMultiplier(TrackId id)
        {
            if (!Active) return 1f;
            TrackOverride o = Track(id);
            return o != null ? Mathf.Clamp(o.DifficultyMultiplier, 0.5f, 2f) : 1f;
        }

        public static float TrackRewardMultiplier(TrackId id)
        {
            // PRODUCTION : multiplicateurs OWNER (circuit + global)
            // inertes ; seul le multiplicateur Premium réel s'applique.
            float ownerMul = 1f;
            if (Active)
            {
                TrackOverride o = Track(id);
                float trackMul = o != null ? Mathf.Clamp(o.RewardMultiplier, 0f, 5f) : 1f;
                ownerMul = trackMul
                    * Mathf.Clamp(AdminStore.Data.Economy.GlobalRewardMultiplier, 0f, 5f);
            }
            return ownerMul * PremiumAccess.Entitlements.RewardMultiplier;
        }

        public static bool WeatherEnabledFor(TrackId id)
        {
            if (!Active) return true;
            TrackOverride o = Track(id);
            return o == null || o.WeatherEnabled;
        }

        public static bool EffectsEnabledFor(TrackId id)
        {
            if (!Active) return true;
            TrackOverride o = Track(id);
            return o == null || o.EffectsEnabled;
        }

        public static WeatherMode WeatherModeFor(TrackId id)
        {
            if (!Active) return WeatherMode.Auto;
            TrackOverride o = Track(id);
            return o != null ? (WeatherMode)o.WeatherMode : WeatherMode.Auto;
        }

        public static int SkinPrice(int skinIndex)
        {
            // EconomyManager.GetSkinPrice applique déjà la surcharge
            // OWNER via le délégué branché par AdminStore (source unique
            // affiché == débité, Santa compris).
            return EconomyManager.GetSkinPrice(skinIndex);
        }

        /// <summary>Mode TEST OWNER actif (premium complet + tout
        /// débloqué, badge TEST). Toujours faux en PRODUCTION, même si
        /// le flag persisté d'un build DEV traînait (neutralisé au
        /// Load, et ce garde couvre toute lecture directe).</summary>
        public static bool TestModeEnabled
        {
            get { return Active && AdminStore.Data.TestModeEnabled; }
        }
    }
}
