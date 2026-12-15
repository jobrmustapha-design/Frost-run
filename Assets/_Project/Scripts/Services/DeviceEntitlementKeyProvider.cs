using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace PereNoelDash
{
    // =====================================================================
    // CLÉ D'INTÉGRITÉ LIÉE À L'INSTALLATION + À L'APPAREIL.
    // Secret aléatoire de 32 octets généré au premier lancement, stocké
    // dans le dossier privé de l'app (persistentDataPath), jamais dans
    // Git, jamais journalisé. La clé HMAC est dérivée par PBKDF2 avec un
    // sel lié à Application.identifier + SystemInfo.deviceUniqueIdentifier :
    // copier owner_admin.json / save.json / meta.json (même avec le
    // secret) sur un autre appareil invalide les tags.
    //
    // Limite franche : un attaquant root lisant le dossier privé peut
    // reforger. Le durcissement suivant serait Android Keystore
    // (clé non exportable, plugin natif) puis, pour les droits payants,
    // la vérification serveur des reçus. Aucun secret n'est codé en dur.
    // =====================================================================
    public sealed class DeviceEntitlementKeyProvider : IEntitlementKeyProvider
    {
        private static DeviceEntitlementKeyProvider _instance;
        private static string _secretPathOverride; // tests uniquement
        private static bool? _secretExistedAtFirstAccess;

        private byte[] _derivedKey;
        private string _bindingHash;

        public static DeviceEntitlementKeyProvider Instance
        {
            get { return _instance ?? (_instance = new DeviceEntitlementKeyProvider()); }
        }

        /// <summary>True si le secret existait déjà au premier accès du
        /// processus. Sert de marqueur de migration : une fois le secret
        /// créé (build durci déjà lancé), un fichier legacy non signé
        /// est un downgrade/forgerie, plus une migration légitime.</summary>
        public static bool SecretExistedAtFirstAccess
        {
            get { EnsureSecret(); return _secretExistedAtFirstAccess.Value; }
        }

        public static void SetSecretPathForTests(string path)
        {
            _secretPathOverride = path;
            _instance = null;
            _secretExistedAtFirstAccess = null;
        }

        private static string SecretPath
        {
            get
            {
                return _secretPathOverride ?? Path.Combine(
                    Application.persistentDataPath, "entitlement_install_secret.bin");
            }
        }

        private static byte[] EnsureSecret()
        {
            string path = SecretPath;
            if (_secretExistedAtFirstAccess == null)
                _secretExistedAtFirstAccess = File.Exists(path);
            try
            {
                if (File.Exists(path))
                {
                    byte[] existing = Convert.FromBase64String(
                        File.ReadAllText(path).Trim());
                    if (existing.Length >= 32) return existing;
                }
            }
            catch (Exception) { /* secret illisible : régénéré, les anciens tags seront rejetés */ }

            byte[] secret = new byte[32];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
                rng.GetBytes(secret);
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, Convert.ToBase64String(secret));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception e)
            {
                // Sans persistance du secret, les tags ne survivront pas au
                // redémarrage : les droits TEST seront rejetés au prochain
                // lancement plutôt que silencieusement acceptés.
                Debug.LogWarning("[Entitlement] Secret d'installation non persisté : " + e.Message);
            }
            return secret;
        }

        private void EnsureDerived()
        {
            if (_derivedKey != null) return;
            string deviceId = SystemInfo.deviceUniqueIdentifier;
            string binding = (Application.identifier ?? "elarush") + "|"
                + (string.IsNullOrEmpty(deviceId) ? "device-id-unavailable" : deviceId);
            _bindingHash = EntitlementIntegrity.HashHex(binding);
            _derivedKey = EntitlementIntegrity.DeriveKey(EnsureSecret(), binding);
        }

        public byte[] DerivedKey { get { EnsureDerived(); return _derivedKey; } }
        public string BindingHash { get { EnsureDerived(); return _bindingHash; } }
    }
}
