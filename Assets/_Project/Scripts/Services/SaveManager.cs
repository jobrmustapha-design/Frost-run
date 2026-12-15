using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>Données persistées (JSON). Tous les champs sont publics pour JsonUtility.</summary>
    [Serializable]
    public class SaveData
    {
        public int SaveVersion = 2; // V4 : champs additifs ci-dessous, v1 lisible

        // Économie / progression
        public int Stars = 0;
        public int Gifts = 0;
        // Pièces (3e monnaie, 4.0.1) : historiquement en PlayerPrefs
        // "pnd_coins" côté UI, désormais source unique ici comme les
        // étoiles/cadeaux (même écriture atomique, même checksum).
        // Migration unique par EconomyManager.EnsureCoinsMigrated :
        // l'ancien solde PlayerPrefs est importé puis remis à 0, donc
        // aucune pièce gagnée avant la mise à jour n'est perdue.
        public int Coins = 0;
        public bool CoinsMigratedFromPrefs = false;
        public int BestScore = 0;
        public float BestDistance = 0f;

        // Sélection / réglages
        public int SelectedHero = 0;          // (int)HeroId
        // Circuits V2.0 (champs additifs : anciennes sauvegardes compatibles,
        // valeurs par défaut = Royaume de glace, aucun déblocage forcé).
        public int SelectedCircuit = 0;       // (int)TrackId
        public List<int> UnlockedCircuits = new List<int>(); // (int)TrackId débloqués par progression
        public float[] CircuitBestDistances = new float[11]; // index = (int)TrackId (9 + Paris/NY VIP)
        public string Language = "fr";        // "fr" ou "en"
        public float MusicVolume = 0.8f;      // 0..1
        public float SfxVolume = 1f;          // 0..1
        // (Anciens champs voix/prénom retirés le 2026-12-13 sur ordre de
        // Mustapha : JsonUtility ignore les clés inconnues des vieilles
        // sauvegardes, elles disparaissent à la prochaine écriture.)
        public bool Vibration = true;
        // Radio FROST RUN (additif) : station choisie, stations achetées
        // (simulation TEST tant que le billing store n'est pas branché),
        // sélection automatique selon le circuit.
        public string RadioStationId = "frost-fm";
        public List<string> OwnedRadioStations = new List<string>();
        public bool RadioAutoByCircuit = false;
        public bool TutorialDone = false;

        // Skins : OwnedSkins = clés "hero:skin" (ex. "0:1"), skin 0 toujours possédé.
        public List<string> OwnedSkins = new List<string>();
        public int[] EquippedSkins = new int[4]; // index = (int)HeroId, valeur = skin équipé

        // Statistiques cumulées
        public int TotalRuns = 0;
        public float TotalDistance = 0f;
        public int TotalGifts = 0;
        public int TotalStars = 0;
        public int TotalNearMisses = 0;
        public int TotalJumps = 0;
        public int TotalAbilities = 0;

        // Missions : progression encodée "id=progress", réclamées = liste d'id.
        public List<string> MissionProgress = new List<string>();
        public List<string> MissionsClaimed = new List<string>();
        public string LastDailyDate = "";     // "yyyy-MM-dd" (UTC)
        public List<string> DailyProgress = new List<string>();
        public List<string> DailyMissionsClaimed = new List<string>();
        // Pub récompensée volontaire +25 étoiles (3.1, additif) : compteur
        // quotidien persistant (reset date UTC), total à vie pour stats.
        public string RewardedAdDate = "";    // "yyyy-MM-dd" (UTC)
        public int RewardedAdCountToday = 0;
        public int RewardedAdTotalWatched = 0;

        // ---- V4 (additif, anciennes sauvegardes compatibles) ----
        // XP joueur (niveau dérivé, EconomyManager.LevelForXp) : gagné en
        // course et via missions, jamais achetable, jamais dépensé.
        public int PlayerXp = 0;
        // Registre anti-double-récompense : ids uniques déjà crédités
        // ("mission:<id>:<période>", "season-tier:...", "reward:...").
        // Marqué dans la MÊME écriture que le crédit (voir EconomyManager).
        public List<string> ClaimedRewardIds = new List<string>();
        // Missions hebdomadaires (reset semaine ISO) et saisonnières
        // (reset mois UTC = saison), même encodage "id=progress".
        public string LastWeeklyKey = "";     // "yyyy-Www" ISO
        public List<string> WeeklyProgress = new List<string>();
        public List<string> WeeklyMissionsClaimed = new List<string>();
        public string LastSeasonKey = "";     // "yyyy-MM" UTC
        public List<string> SeasonalProgress = new List<string>();
        public List<string> SeasonalMissionsClaimed = new List<string>();
        // Progression saisonnière (piste gratuite + premium Season Pass) :
        // XP de saison et paliers déjà réclamés, reset à chaque saison.
        public int SeasonXp = 0;
        public List<int> SeasonTiersClaimed = new List<int>();
        public List<int> SeasonPremiumTiersClaimed = new List<int>();
        // Intégrité : "hmac1:" + HMAC-SHA256 du JSON (champ vide), clé
        // dérivée du secret d'installation lié à l'appareil
        // (EntitlementIntegrity). L'ancien SHA-256 nu était recalculable
        // par quiconque éditait le fichier. Limite franche : un attaquant
        // root lisant le secret peut reforger ; les droits payants
        // exigeront la vérification serveur des reçus.
        public string Checksum = "";
    }

    /// <summary>Intégrité + écriture sûre partagées (save/meta/admin) :
    /// écriture atomique tmp -> remplacement, copie .bak de la dernière
    /// version valide, restauration automatique depuis .bak si le
    /// fichier principal est corrompu ou altéré.</summary>
    public static class EconomySaveIntegrity
    {
        public static string ComputeChecksum(string jsonWithEmptyChecksum)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(
                    Encoding.UTF8.GetBytes(jsonWithEmptyChecksum ?? ""));
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public const string HmacPrefix = "hmac1:";

        /// <summary>Checksum HMAC lié à l'installation/appareil.</summary>
        public static string ComputeHmacChecksum(string jsonWithEmptyChecksum)
        {
            return HmacPrefix + EntitlementIntegrity.ComputeTag(
                jsonWithEmptyChecksum ?? "",
                DeviceEntitlementKeyProvider.Instance.DerivedKey);
        }

        public static bool VerifyHmacChecksum(
            string jsonWithEmptyChecksum, string claimed)
        {
            if (string.IsNullOrEmpty(claimed)
                || !claimed.StartsWith(HmacPrefix, StringComparison.Ordinal))
                return false;
            return EntitlementIntegrity.VerifyTag(
                jsonWithEmptyChecksum ?? "",
                claimed.Substring(HmacPrefix.Length),
                DeviceEntitlementKeyProvider.Instance.DerivedKey);
        }

        /// <summary>Écrit atomiquement et conserve l'ancienne version en .bak.</summary>
        public static void WriteAtomicWithBackup(string path, string json)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, json);
            if (File.Exists(path))
            {
                string bak = path + ".bak";
                if (File.Exists(bak)) File.Delete(bak);
                File.Copy(path, bak);
                File.Delete(path);
            }
            File.Move(tmp, path);
        }

        /// <summary>Lit le fichier principal, sinon sa sauvegarde .bak.</summary>
        public static string ReadWithBackup(string path)
        {
            if (File.Exists(path)) return File.ReadAllText(path);
            string bak = path + ".bak";
            return File.Exists(bak) ? File.ReadAllText(bak) : null;
        }

        public static string ReadBackup(string path)
        {
            string bak = path + ".bak";
            return File.Exists(bak) ? File.ReadAllText(bak) : null;
        }
    }

    /// <summary>
    /// Sauvegarde JSON statique dans Application.persistentDataPath/save.json.
    /// Fichier absent ou corrompu = valeurs par défaut, jamais de crash.
    /// </summary>
    public static class SaveManager
    {
        private const string FileName = "save.json";
        private static SaveData _data;
        private static bool _loaded;

        // ---- Écriture coalescée (4.0.1, performance Redmi) ----
        // Chaque pièce/cadeau collecté en course appelait Save() :
        // sérialisation JSON complète x2 + SHA-256 + écriture tmp +
        // copie .bak + remplacement, plusieurs fois par seconde sur
        // la flash du téléphone (micro-saccades + usure). Les crédits
        // fréquents passent par SaveCoalesced() : au plus une écriture
        // par intervalle, le reste est marqué "dirty" et vidé par
        // FlushPending() (pause/veille/fermeture via MetaHub, fin de
        // course via MissionManager.NotifyRun, et tout Save() direct :
        // achats, claims, débits restent immédiats et persistants).
        // Perte maximale en cas de kill brutal sans pause : les crédits
        // des ~1,5 dernières secondes, jamais un débit ni un claim.
        public const float CoalesceIntervalSeconds = 1.5f;
        private static bool _dirty;
        private static float _lastWriteRealtime = -100f;

        /// <summary>True si des crédits attendent leur écriture différée.</summary>
        public static bool HasPendingSave { get { return _dirty; } }

        /// <summary>Marque la sauvegarde à écrire, sans écrire tout de
        /// suite si la dernière écriture est récente. Retourne true si
        /// l'écriture a eu lieu immédiatement.</summary>
        public static bool SaveCoalesced()
        {
            float now = Time.realtimeSinceStartup;
            if (now - _lastWriteRealtime >= CoalesceIntervalSeconds)
            {
                Save();
                return true;
            }
            _dirty = true;
            return false;
        }

        /// <summary>Écrit immédiatement si des crédits sont en attente.
        /// À appeler sur pause/veille/fermeture et fin de course.</summary>
        public static void FlushPending()
        {
            if (_dirty) Save();
        }

        public static string FilePath { get { return Path.Combine(Application.persistentDataPath, FileName); } }

        /// <summary>Données courantes (chargées paresseusement au premier accès).</summary>
        public static SaveData Data
        {
            get
            {
                if (!_loaded) Load();
                return _data;
            }
        }

        /// <summary>True si la dernière lecture a restauré le .bak
        /// (fichier principal corrompu/altéré) — affichable en support.</summary>
        public static bool LastLoadRestoredFromBackup { get; private set; }

        private static SaveData TryParseVerified(string json, out bool legacy)
        {
            legacy = false;
            if (string.IsNullOrEmpty(json)) return null;
            SaveData parsed = JsonUtility.FromJson<SaveData>(json);
            if (parsed == null) return null;
            string claimed = parsed.Checksum ?? "";
            parsed.Checksum = "";
            string canonical = JsonUtility.ToJson(Sanitize(parsed), true);
            if (claimed.StartsWith(EconomySaveIntegrity.HmacPrefix,
                    StringComparison.Ordinal))
            {
                if (!EconomySaveIntegrity.VerifyHmacChecksum(canonical, claimed))
                    return null; // altéré, copié d'un autre appareil, ou secret perdu
                parsed.Checksum = claimed;
                return Sanitize(parsed);
            }
            // Legacy SHA-256 nu / sans checksum : recalculable, donc
            // accepté UNE fois lors de la première mise à jour (secret
            // d'installation pas encore créé), puis rescellé HMAC par
            // Load. Après migration, un fichier legacy est un downgrade
            // forgé et il est rejeté (repli .bak, sinon défauts).
            if (DeviceEntitlementKeyProvider.SecretExistedAtFirstAccess)
                return null;
            if (!string.IsNullOrEmpty(claimed)
                && EconomySaveIntegrity.ComputeChecksum(canonical) != claimed)
                return null;
            legacy = true;
            parsed.Checksum = claimed;
            return Sanitize(parsed);
        }

        public static SaveData Load()
        {
            _loaded = true;
            _dirty = false;
            LastLoadRestoredFromBackup = false;
            try
            {
                string json = EconomySaveIntegrity.ReadWithBackup(FilePath);
                bool legacy;
                SaveData parsed = TryParseVerified(json, out legacy);
                if (parsed != null)
                {
                    _data = parsed;
                    if (legacy) Save(); // rescellement HMAC immédiat
                    return _data;
                }
                if (json != null)
                {
                    // Principal illisible/altéré : restauration .bak.
                    SaveData backup = TryParseVerified(
                        EconomySaveIntegrity.ReadBackup(FilePath), out legacy);
                    if (backup != null)
                    {
                        LastLoadRestoredFromBackup = true;
                        Debug.LogWarning("[SaveManager] Sauvegarde principale "
                            + "corrompue/altérée : restaurée depuis la copie de secours.");
                        _data = backup;
                        Save(); // réécrit un principal valide + checksum
                        return _data;
                    }
                    Debug.LogWarning("[SaveManager] Sauvegarde illisible, valeurs par défaut utilisées.");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveManager] Lecture impossible (" + e.Message + "), valeurs par défaut utilisées.");
            }
            _data = Sanitize(new SaveData());
            return _data;
        }

        public static void Save()
        {
            if (!_loaded) Load();
            try
            {
                Sanitize(_data);
                _data.SaveVersion = 2;
                _data.Checksum = "";
                _data.Checksum = EconomySaveIntegrity.ComputeHmacChecksum(
                    JsonUtility.ToJson(_data, true));
                string json = JsonUtility.ToJson(_data, true);
                EconomySaveIntegrity.WriteAtomicWithBackup(FilePath, json);
                _dirty = false;
                _lastWriteRealtime = Time.realtimeSinceStartup;
            }
            catch (Exception e)
            {
                // Garder _dirty : FlushPending réessaiera (pause/fermeture).
                _dirty = true;
                Debug.LogError("[SaveManager] Écriture impossible : " + e.Message);
            }
        }

        public static void ResetAll()
        {
            _data = Sanitize(new SaveData());
            _loaded = true;
            _dirty = false;
            Save();
            Debug.Log("[SaveManager] Sauvegarde réinitialisée.");
        }

        /// <summary>Plafond anti-overflow des soldes : au-delà, un ajout
        /// int passerait en négatif et Sanitize remettrait le solde à 0.
        /// Très au-dessus de toute économie réelle du jeu.</summary>
        public const int MaxBalance = 999999999;

        // Corrige toute valeur hors bornes / liste nulle venant d'un vieux fichier.
        private static SaveData Sanitize(SaveData d)
        {
            d.Stars = Mathf.Clamp(d.Stars, 0, MaxBalance);
            d.Gifts = Mathf.Clamp(d.Gifts, 0, MaxBalance);
            d.Coins = Mathf.Clamp(d.Coins, 0, MaxBalance);
            d.BestScore = Mathf.Max(0, d.BestScore);
            d.BestDistance = Mathf.Max(0f, d.BestDistance);
            d.SelectedHero = Mathf.Clamp(d.SelectedHero, 0, 3);
            d.SelectedCircuit = Mathf.Clamp(d.SelectedCircuit, 0, 10); // 11 circuits (Paris/NY VIP inclus)
            if (d.UnlockedCircuits == null) d.UnlockedCircuits = new List<int>();
            for (int i = d.UnlockedCircuits.Count - 1; i >= 0; i--)
                if (d.UnlockedCircuits[i] < 0 || d.UnlockedCircuits[i] > 10)
                    d.UnlockedCircuits.RemoveAt(i);
            if (d.CircuitBestDistances == null || d.CircuitBestDistances.Length != 11)
            {
                float[] fixedDistances = new float[11];
                if (d.CircuitBestDistances != null)
                    Array.Copy(d.CircuitBestDistances, fixedDistances,
                        Mathf.Min(11, d.CircuitBestDistances.Length));
                d.CircuitBestDistances = fixedDistances;
            }
            for (int i = 0; i < 11; i++)
                d.CircuitBestDistances[i] = Mathf.Max(0f, d.CircuitBestDistances[i]);
            if (d.Language != "fr" && d.Language != "en") d.Language = "fr";
            d.MusicVolume = Mathf.Clamp01(d.MusicVolume);
            d.SfxVolume = Mathf.Clamp01(d.SfxVolume);
            if (string.IsNullOrEmpty(d.RadioStationId)) d.RadioStationId = "frost-fm";
            if (d.OwnedRadioStations == null) d.OwnedRadioStations = new List<string>();
            if (d.OwnedSkins == null) d.OwnedSkins = new List<string>();
            if (d.EquippedSkins == null || d.EquippedSkins.Length != 4)
            {
                int[] fixedSkins = new int[4];
                if (d.EquippedSkins != null)
                    Array.Copy(d.EquippedSkins, fixedSkins, Mathf.Min(4, d.EquippedSkins.Length));
                d.EquippedSkins = fixedSkins;
            }
            for (int i = 0; i < 4; i++) d.EquippedSkins[i] = Mathf.Clamp(d.EquippedSkins[i], 0, 2);
            d.TotalRuns = Mathf.Max(0, d.TotalRuns);
            d.TotalDistance = Mathf.Max(0f, d.TotalDistance);
            d.TotalGifts = Mathf.Max(0, d.TotalGifts);
            d.TotalStars = Mathf.Max(0, d.TotalStars);
            d.TotalNearMisses = Mathf.Max(0, d.TotalNearMisses);
            d.TotalJumps = Mathf.Max(0, d.TotalJumps);
            d.TotalAbilities = Mathf.Max(0, d.TotalAbilities);
            if (d.MissionProgress == null) d.MissionProgress = new List<string>();
            if (d.MissionsClaimed == null) d.MissionsClaimed = new List<string>();
            if (d.LastDailyDate == null) d.LastDailyDate = "";
            if (d.DailyProgress == null) d.DailyProgress = new List<string>();
            if (d.DailyMissionsClaimed == null) d.DailyMissionsClaimed = new List<string>();
            if (d.RewardedAdDate == null) d.RewardedAdDate = "";
            d.RewardedAdCountToday = Mathf.Max(0, d.RewardedAdCountToday);
            d.RewardedAdTotalWatched = Mathf.Max(0, d.RewardedAdTotalWatched);
            d.PlayerXp = Mathf.Max(0, d.PlayerXp);
            if (d.ClaimedRewardIds == null) d.ClaimedRewardIds = new List<string>();
            // Dédoublonnage défensif (ordre conservé) : un id en double
            // gaspille le plafond ci-dessous et pourrait faire sortir un
            // id permanent encore utile du registre.
            if (d.ClaimedRewardIds.Count > 1)
            {
                var seen = new HashSet<string>();
                for (int i = d.ClaimedRewardIds.Count - 1; i >= 0; i--)
                {
                    string id = d.ClaimedRewardIds[i];
                    if (string.IsNullOrEmpty(id) || !seen.Add(id))
                        d.ClaimedRewardIds.RemoveAt(i);
                }
            }
            // Registre borné : les ids de période ancienne ne servent plus
            // (missions reset par période), on garde les 2 000 plus récents.
            // Les ids permanents (onboarding, missions "perm") sont aussi
            // gardés par leurs listes dédiées (MissionsClaimed, meta.json),
            // donc leur sortie du registre ne rouvre aucun double crédit.
            if (d.ClaimedRewardIds.Count > 2000)
                d.ClaimedRewardIds.RemoveRange(0, d.ClaimedRewardIds.Count - 2000);
            if (d.LastWeeklyKey == null) d.LastWeeklyKey = "";
            if (d.WeeklyProgress == null) d.WeeklyProgress = new List<string>();
            if (d.WeeklyMissionsClaimed == null) d.WeeklyMissionsClaimed = new List<string>();
            if (d.LastSeasonKey == null) d.LastSeasonKey = "";
            if (d.SeasonalProgress == null) d.SeasonalProgress = new List<string>();
            if (d.SeasonalMissionsClaimed == null) d.SeasonalMissionsClaimed = new List<string>();
            d.SeasonXp = Mathf.Max(0, d.SeasonXp);
            if (d.SeasonTiersClaimed == null) d.SeasonTiersClaimed = new List<int>();
            if (d.SeasonPremiumTiersClaimed == null) d.SeasonPremiumTiersClaimed = new List<int>();
            if (d.Checksum == null) d.Checksum = "";
            return d;
        }
    }
}
