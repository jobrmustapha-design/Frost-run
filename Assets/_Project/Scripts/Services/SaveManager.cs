using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>Données persistées (JSON). Tous les champs sont publics pour JsonUtility.</summary>
    [Serializable]
    public class SaveData
    {
        public int SaveVersion = 1;

        // Économie / progression
        public int Stars = 0;
        public int Gifts = 0;
        public int BestScore = 0;
        public float BestDistance = 0f;

        // Sélection / réglages
        public int SelectedHero = 0;          // (int)HeroId
        // Circuits V2.0 (champs additifs : anciennes sauvegardes compatibles,
        // valeurs par défaut = Royaume de glace, aucun déblocage forcé).
        public int SelectedCircuit = 0;       // (int)TrackId
        public List<int> UnlockedCircuits = new List<int>(); // (int)TrackId débloqués par progression
        public float[] CircuitBestDistances = new float[9];  // index = (int)TrackId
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

        public static SaveData Load()
        {
            _loaded = true;
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath);
                    SaveData parsed = JsonUtility.FromJson<SaveData>(json);
                    if (parsed != null)
                    {
                        _data = Sanitize(parsed);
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
                string json = JsonUtility.ToJson(_data, true);
                // Écriture atomique : fichier temporaire puis remplacement.
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveManager] Écriture impossible : " + e.Message);
            }
        }

        public static void ResetAll()
        {
            _data = Sanitize(new SaveData());
            _loaded = true;
            Save();
            Debug.Log("[SaveManager] Sauvegarde réinitialisée.");
        }

        // Corrige toute valeur hors bornes / liste nulle venant d'un vieux fichier.
        private static SaveData Sanitize(SaveData d)
        {
            d.Stars = Mathf.Max(0, d.Stars);
            d.Gifts = Mathf.Max(0, d.Gifts);
            d.BestScore = Mathf.Max(0, d.BestScore);
            d.BestDistance = Mathf.Max(0f, d.BestDistance);
            d.SelectedHero = Mathf.Clamp(d.SelectedHero, 0, 3);
            d.SelectedCircuit = Mathf.Clamp(d.SelectedCircuit, 0, 8);
            if (d.UnlockedCircuits == null) d.UnlockedCircuits = new List<int>();
            for (int i = d.UnlockedCircuits.Count - 1; i >= 0; i--)
                if (d.UnlockedCircuits[i] < 0 || d.UnlockedCircuits[i] > 8)
                    d.UnlockedCircuits.RemoveAt(i);
            if (d.CircuitBestDistances == null || d.CircuitBestDistances.Length != 9)
            {
                float[] fixedDistances = new float[9];
                if (d.CircuitBestDistances != null)
                    Array.Copy(d.CircuitBestDistances, fixedDistances,
                        Mathf.Min(9, d.CircuitBestDistances.Length));
                d.CircuitBestDistances = fixedDistances;
            }
            for (int i = 0; i < 9; i++)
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
            return d;
        }
    }
}
