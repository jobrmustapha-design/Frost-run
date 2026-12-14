// =============================================================================
// FROST RUN V3 — MetaStore.cs (équipe Méta / boucle quotidienne)
// Persistance de l'état Méta dans meta.json (Application.persistentDataPath),
// séparée de save.json : aucun schéma existant n'est modifié, les anciennes
// sauvegardes restent intactes. Même pattern que SaveManager/AdminStore :
// écriture atomique, fichier absent/corrompu = valeurs par défaut.
// =============================================================================
using System;
using System.IO;
using UnityEngine;

namespace PereNoelDash
{
    public static class MetaStore
    {
        private const string FileName = "meta.json";
        private static MetaData _data;
        private static bool _loaded;
        private static string _pathOverride; // captures / tests uniquement

        public static string FilePath
        {
            get { return _pathOverride ?? Path.Combine(Application.persistentDataPath, FileName); }
        }

        /// <summary>Redirige le fichier (captures de validation, tests).</summary>
        public static void SetFilePathForTests(string path)
        {
            _pathOverride = path;
            _loaded = false;
            _data = null;
        }

        public static MetaData Data
        {
            get
            {
                if (!_loaded) Load();
                return _data;
            }
        }

        public static MetaData Load()
        {
            _loaded = true;
            try
            {
                string json = EconomySaveIntegrity.ReadWithBackup(FilePath);
                if (json != null)
                {
                    MetaData parsed = JsonUtility.FromJson<MetaData>(json);
                    if (parsed != null)
                    {
                        _data = MetaLogic.Sanitize(parsed);
                        return _data;
                    }
                    // Principal corrompu : restauration copie de secours.
                    string bak = EconomySaveIntegrity.ReadBackup(FilePath);
                    MetaData backup = bak != null
                        ? JsonUtility.FromJson<MetaData>(bak) : null;
                    if (backup != null)
                    {
                        Debug.LogWarning("[MetaStore] meta.json corrompu : restauré depuis la copie de secours.");
                        _data = MetaLogic.Sanitize(backup);
                        Save();
                        return _data;
                    }
                    Debug.LogWarning("[MetaStore] meta.json illisible, état Méta réinitialisé.");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MetaStore] Lecture impossible (" + e.Message + "), état Méta réinitialisé.");
            }
            _data = MetaLogic.Sanitize(new MetaData());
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
                Debug.LogError("[MetaStore] Écriture impossible : " + e.Message);
            }
        }

        public static void ResetAll()
        {
            _data = MetaLogic.Sanitize(new MetaData());
            _loaded = true;
            Save();
            Debug.Log("[MetaStore] État Méta réinitialisé.");
        }
    }
}
