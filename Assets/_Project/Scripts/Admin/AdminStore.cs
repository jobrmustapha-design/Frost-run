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
        public int SkinPrice1Override = -1;     // -1 = prix catalogue (100)
        public int SkinPrice2Override = -1;     // -1 = prix catalogue (250)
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
        // pouvoir les retirer proprement à la désactivation (on ne touche
        // jamais aux déblocages gagnés/achetés par le joueur).
        public List<string> PremiumTestGrantedKeys = new List<string>();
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
            get { if (!_loaded) Load(); return _data; }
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
                }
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
                        onPersist: users => { Data.SimulatedUsers = users; Save(); });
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

        public static AdminData Load()
        {
            _loaded = true;
            try
            {
                if (File.Exists(FilePath))
                {
                    AdminData parsed = JsonUtility.FromJson<AdminData>(File.ReadAllText(FilePath));
                    if (parsed != null) { _data = Sanitize(parsed); return _data; }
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
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(_data, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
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

        public static void ApplyPremiumTestGrants()
        {
            List<string> owned = SaveManager.Data.OwnedSkins;
            foreach (CharacterId id in Enum.GetValues(typeof(CharacterId)))
            {
                if (CharacterCatalog.Get(id).IsFree) continue;
                GrantKey(owned, "frost:unlock:" + (int)id);
            }
            for (int hero = 0; hero < 4; hero++)
                for (int skin = 1; skin < EconomyManager.SkinCount; skin++)
                    GrantKey(owned, hero + ":" + skin);
            SaveManager.Save();
            Save();
        }

        private static void GrantKey(List<string> owned, string key)
        {
            if (owned.Contains(key)) return; // déjà acquis par le joueur : ne pas y toucher
            owned.Add(key);
            if (!Data.PremiumTestGrantedKeys.Contains(key))
                Data.PremiumTestGrantedKeys.Add(key);
        }

        public static void RevertPremiumTestGrants()
        {
            List<string> owned = SaveManager.Data.OwnedSkins;
            foreach (string key in Data.PremiumTestGrantedKeys) owned.Remove(key);
            Data.PremiumTestGrantedKeys.Clear();
            SaveManager.Save();
            Save();
            // Si le personnage sélectionné vient d'être reverrouillé, revenir à Niko.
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
            bool snow = o.WeatherEnabled
                && (o.WeatherMode == (int)WeatherMode.Snow
                    || (o.WeatherMode == (int)WeatherMode.Auto && track == TrackId.IceKingdom));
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
            HeroOverride o = Hero(id);
            return o != null && o.PriceStarsOverride >= 0
                ? o.PriceStarsOverride : CharacterCatalog.Get(id).UnlockCostStars;
        }

        public static int HeroPriceGifts(CharacterId id)
        {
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
            EconomyConfig e = AdminStore.Data.Economy;
            if (skinIndex == 1 && e.SkinPrice1Override >= 0) return e.SkinPrice1Override;
            if (skinIndex == 2 && e.SkinPrice2Override >= 0) return e.SkinPrice2Override;
            return EconomyManager.GetSkinPrice(skinIndex);
        }

        /// <summary>Mode TEST OWNER actif (premium complet + tout débloqué, badge TEST).</summary>
        public static bool TestModeEnabled { get { return AdminStore.Data.TestModeEnabled; } }
    }
}
