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
                HeroOverride o = OwnerOverrides.Hero(id);
                if (o == null) return -1;
                return currency == UnlockCurrency.Gifts
                    ? o.PriceGiftsOverride : o.PriceStarsOverride;
            };
            EconomyManager.OwnerSkinPriceOverride = skinIndex =>
            {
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
                    _subscriptions = new LocalSimulatedSubscriptionService(Data.Subscription,
                        onPersist: state => { Data.Subscription = state; Save(); });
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

        public static AdminData Load()
        {
            _loaded = true;
            try
            {
                string json = EconomySaveIntegrity.ReadWithBackup(FilePath);
                if (json != null)
                {
                    AdminData parsed = JsonUtility.FromJson<AdminData>(json);
                    if (parsed != null) { _data = Sanitize(parsed); return _data; }
                    string bak = EconomySaveIntegrity.ReadBackup(FilePath);
                    AdminData backup = bak != null
                        ? JsonUtility.FromJson<AdminData>(bak) : null;
                    if (backup != null)
                    {
                        Debug.LogWarning("[AdminStore] owner_admin.json corrompu : restauré depuis la copie de secours.");
                        _data = Sanitize(backup);
                        Save();
                        return _data;
                    }
                    Debug.LogWarning("[AdminStore] owner_admin.json illisible, état admin réinitialisé.");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AdminStore] Lecture impossible (" + e.Message + "), état admin réinitialisé.");
            }
            _data = Sanitize(new AdminData());
            return _data;
        }

        public static void Save()
        {
            if (!_loaded) Load();
            try
            {
                EconomySaveIntegrity.WriteAtomicWithBackup(
                    FilePath, JsonUtility.ToJson(_data, true));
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
            HeroOverride o = Hero(id);
            return o == null || o.Enabled;
        }

        public static bool IsHeroForceUnlocked(CharacterId id)
        {
            HeroOverride o = Hero(id);
            return o != null && o.ForceUnlocked;
        }

        public static int HeroPriceStars(CharacterId id)
        {
            // MYTHIQUE : valeur catalogue fixe, surcharge ignorée
            // (aligné CharacterDefinition.UnlockCost).
            if (CharacterCatalog.RequiresSubscription(id))
                return CharacterCatalog.Get(id).UnlockCostStars;
            HeroOverride o = Hero(id);
            return o != null && o.PriceStarsOverride >= 0
                ? o.PriceStarsOverride : CharacterCatalog.Get(id).UnlockCostStars;
        }

        public static int HeroPriceGifts(CharacterId id)
        {
            if (CharacterCatalog.RequiresSubscription(id))
                return CharacterCatalog.Get(id).UnlockCostGifts;
            HeroOverride o = Hero(id);
            return o != null && o.PriceGiftsOverride >= 0
                ? o.PriceGiftsOverride : CharacterCatalog.Get(id).UnlockCostGifts;
        }

        public static float HeroSpeedMultiplier(CharacterId id)
        {
            HeroOverride o = Hero(id);
            return o != null ? Mathf.Clamp(o.SpeedMultiplier, 0.5f, 2f) : 1f;
        }

        public static float HeroPowerMultiplier(CharacterId id)
        {
            HeroOverride o = Hero(id);
            return o != null ? Mathf.Clamp(o.PowerMultiplier, 0.25f, 4f) : 1f;
        }

        public static bool IsTrackEnabled(TrackId id)
        {
            TrackOverride o = Track(id);
            return o == null || o.Enabled;
        }

        public static bool IsTrackForceUnlocked(TrackId id)
        {
            TrackOverride o = Track(id);
            return o != null && o.ForceUnlocked;
        }

        public static float TrackDifficultyMultiplier(TrackId id)
        {
            TrackOverride o = Track(id);
            return o != null ? Mathf.Clamp(o.DifficultyMultiplier, 0.5f, 2f) : 1f;
        }

        public static float TrackRewardMultiplier(TrackId id)
        {
            TrackOverride o = Track(id);
            float trackMul = o != null ? Mathf.Clamp(o.RewardMultiplier, 0f, 5f) : 1f;
            return trackMul * Mathf.Clamp(AdminStore.Data.Economy.GlobalRewardMultiplier, 0f, 5f)
                * PremiumAccess.Entitlements.RewardMultiplier;
        }

        public static bool WeatherEnabledFor(TrackId id)
        {
            TrackOverride o = Track(id);
            return o == null || o.WeatherEnabled;
        }

        public static bool EffectsEnabledFor(TrackId id)
        {
            TrackOverride o = Track(id);
            return o == null || o.EffectsEnabled;
        }

        public static WeatherMode WeatherModeFor(TrackId id)
        {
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

        /// <summary>Mode TEST OWNER actif (premium complet + tout débloqué, badge TEST).</summary>
        public static bool TestModeEnabled { get { return AdminStore.Data.TestModeEnabled; } }
    }
}
