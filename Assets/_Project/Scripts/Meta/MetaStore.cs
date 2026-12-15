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
            if (!string.IsNullOrEmpty(path))
            {
                string dir = Path.GetDirectoryName(path);
                DeviceEntitlementKeyProvider.SetSecretPathForTests(
                    Path.Combine(dir ?? "", "entitlement_install_secret.bin"));
            }
        }

        /// <summary>Enveloppe signée HMAC (audit 5.0.0), même schéma que
        /// AdminStore : avant, meta.json sans checksum permettait de
        /// forger AdsRemovedSimulated / StarterPackOwnedSimulated.</summary>
        [Serializable]
        private class MetaFileEnvelope
        {
            public int Version = 2;
            public string Payload = "";
            public string Tag = "";
        }

        private static bool TryParseMeta(string json, out MetaData data, out bool legacy)
        {
            data = null;
            legacy = false;
            if (string.IsNullOrEmpty(json)) return false;
            MetaFileEnvelope envelope = JsonUtility.FromJson<MetaFileEnvelope>(json);
            if (envelope != null && !string.IsNullOrEmpty(envelope.Payload))
            {
                if (!EntitlementIntegrity.VerifyTag(envelope.Payload, envelope.Tag,
                        DeviceEntitlementKeyProvider.Instance.DerivedKey))
                    return false;
                data = JsonUtility.FromJson<MetaData>(envelope.Payload);
                return data != null;
            }
            if (DeviceEntitlementKeyProvider.SecretExistedAtFirstAccess)
                return false; // downgrade non signé après migration
            data = JsonUtility.FromJson<MetaData>(json);
            legacy = data != null;
            return legacy;
        }

        /// <summary>Les achats simulés TEST ne donnent aucun droit en
        /// PRODUCTION, même scellés depuis un build DEV/STAGING.</summary>
        private static void NeutralizeSimulatedInProduction(MetaData d)
        {
            if (!EnvironmentConfig.IsProduction || d == null) return;
            d.AdsRemovedSimulated = false;
            d.StarterPackOwnedSimulated = false;
            d.ClubEndUtcTicks = 0;
            d.SeasonPassEndUtcTicks = 0;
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
                string main = File.Exists(FilePath) ? File.ReadAllText(FilePath) : null;
                string bak = EconomySaveIntegrity.ReadBackup(FilePath);
                MetaData parsed;
                bool legacy;
                if (TryParseMeta(main, out parsed, out legacy))
                {
                    _data = MetaLogic.Sanitize(parsed);
                    NeutralizeSimulatedInProduction(_data);
                    if (legacy) Save(); // rescellement HMAC immédiat
                    return _data;
                }
                if (TryParseMeta(bak, out parsed, out legacy))
                {
                    Debug.LogWarning("[MetaStore] meta.json corrompu/altéré : restauré depuis la copie de secours signée.");
                    _data = MetaLogic.Sanitize(parsed);
                    NeutralizeSimulatedInProduction(_data);
                    Save();
                    return _data;
                }
                if (main != null || bak != null)
                    Debug.LogWarning("[MetaStore] meta.json rejeté (intégrité), état Méta réinitialisé.");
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
                NeutralizeSimulatedInProduction(_data);
                string payload = JsonUtility.ToJson(_data, true);
                var envelope = new MetaFileEnvelope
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
