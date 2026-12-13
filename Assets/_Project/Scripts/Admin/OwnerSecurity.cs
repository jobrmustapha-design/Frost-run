using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace PereNoelDash
{
    // =====================================================================
    // SÉCURITÉ OWNER LOCALE.
    //  - Le code OWNER est choisi par le propriétaire au premier accès.
    //    Il n'existe AUCUN code par défaut et AUCUN secret dans le code
    //    source / le repo : seul un hash salé PBKDF2-HMAC-SHA256 est
    //    stocké, dans le fichier local owner_admin.json de l'appareil.
    //  - Verrouillage progressif après échecs répétés.
    //  - Journal d'audit local horodaté de toutes les actions OWNER.
    //
    // LIMITES (docs/OWNER_ADMIN.md) : protection locale contre un accès
    // occasionnel à l'appareil déverrouillé, pas une authentification
    // serveur. Un attaquant avec accès fichiers root peut effacer le
    // fichier (le code serait alors redéfini) — c'est pourquoi les
    // droits de production (Premium réel, modération réelle) devront
    // être appliqués par un backend, jamais par ce PIN.
    // Sans dépendance UnityEngine : testé hors Unity.
    // =====================================================================

    /// <summary>Enregistrement du code OWNER (hash salé uniquement, jamais le code en clair).</summary>
    [Serializable]
    public class OwnerPinRecord
    {
        public string SaltBase64 = "";
        public string HashBase64 = "";
        public int Iterations;
        public long CreatedUtcTicks;
        public int FailedAttempts;
        public long LockedUntilUtcTicks;
        public bool IsSet { get { return !string.IsNullOrEmpty(HashBase64) && !string.IsNullOrEmpty(SaltBase64); } }
    }

    [Serializable]
    public class AuditEntry
    {
        public long UtcTicks;
        public string Action = "";   // pin_created, unlock_ok, unlock_failed, grant_stars, sim_subscribe...
        public string Detail = "";
        public string WhenLocal
        {
            get
            {
                return new DateTime(UtcTicks, DateTimeKind.Utc).ToLocalTime()
                    .ToString("yyyy-MM-dd HH:mm:ss");
            }
        }
    }

    public enum PinCheckResult { Ok, WrongPin, LockedOut, NotSet, InvalidFormat }

    public static class OwnerPin
    {
        public const int MinLength = 4;
        public const int MaxLength = 12;
        public const int MaxFailedAttempts = 5;
        public const int LockoutSeconds = 60;
        private const int Iterations = 100000; // PBKDF2-HMAC-SHA256
        private const int SaltBytes = 16;
        private const int HashBytes = 32;

        /// <summary>Format accepté : 4 à 12 chiffres (clavier PIN du dashboard).</summary>
        public static bool IsValidFormat(string pin)
        {
            if (string.IsNullOrEmpty(pin) || pin.Length < MinLength || pin.Length > MaxLength) return false;
            for (int i = 0; i < pin.Length; i++) if (pin[i] < '0' || pin[i] > '9') return false;
            return true;
        }

        /// <summary>Crée l'enregistrement hashé. Le PIN en clair n'est jamais conservé.</summary>
        public static OwnerPinRecord Create(string pin, DateTime nowUtc)
        {
            if (!IsValidFormat(pin)) return null;
            byte[] salt = new byte[SaltBytes];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);
            return new OwnerPinRecord
            {
                SaltBase64 = Convert.ToBase64String(salt),
                HashBase64 = Convert.ToBase64String(Derive(pin, salt, Iterations)),
                Iterations = Iterations,
                CreatedUtcTicks = nowUtc.Ticks,
                FailedAttempts = 0,
                LockedUntilUtcTicks = 0
            };
        }

        /// <summary>
        /// Vérifie un PIN. Met à jour compteurs/verrouillage dans le record
        /// (à persister par l'appelant). Comparaison à temps constant.
        /// </summary>
        public static PinCheckResult Verify(OwnerPinRecord record, string pin, DateTime nowUtc)
        {
            if (record == null || !record.IsSet) return PinCheckResult.NotSet;
            if (record.LockedUntilUtcTicks > nowUtc.Ticks) return PinCheckResult.LockedOut;
            if (!IsValidFormat(pin)) return PinCheckResult.InvalidFormat;

            byte[] salt = Convert.FromBase64String(record.SaltBase64);
            byte[] expected = Convert.FromBase64String(record.HashBase64);
            byte[] actual = Derive(pin, salt, record.Iterations > 0 ? record.Iterations : Iterations);
            if (FixedTimeEquals(actual, expected))
            {
                record.FailedAttempts = 0;
                record.LockedUntilUtcTicks = 0;
                return PinCheckResult.Ok;
            }

            record.FailedAttempts++;
            if (record.FailedAttempts >= MaxFailedAttempts)
            {
                record.LockedUntilUtcTicks = nowUtc.AddSeconds(LockoutSeconds).Ticks;
                record.FailedAttempts = 0;
                return PinCheckResult.LockedOut;
            }
            return PinCheckResult.WrongPin;
        }

        public static int LockoutRemainingSeconds(OwnerPinRecord record, DateTime nowUtc)
        {
            if (record == null || record.LockedUntilUtcTicks <= nowUtc.Ticks) return 0;
            return (int)Math.Ceiling((record.LockedUntilUtcTicks - nowUtc.Ticks) / (double)TimeSpan.TicksPerSecond);
        }

        private static byte[] Derive(string pin, byte[] salt, int iterations)
        {
            // Rfc2898DeriveBytes(string, byte[], int, HashAlgorithmName) :
            // disponible Unity .NET Standard 2.1 et .NET 8 (tests).
            using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(
                Encoding.UTF8.GetBytes(pin), salt, iterations, HashAlgorithmName.SHA256))
                return pbkdf2.GetBytes(HashBytes);
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }

    /// <summary>Journal d'audit local (borné, plus récentes en dernier).</summary>
    public static class AuditLog
    {
        public const int MaxEntries = 500;

        public static void Add(List<AuditEntry> log, string action, string detail, DateTime nowUtc)
        {
            if (log == null) return;
            log.Add(new AuditEntry { UtcTicks = nowUtc.Ticks, Action = action ?? "", Detail = detail ?? "" });
            if (log.Count > MaxEntries) log.RemoveRange(0, log.Count - MaxEntries);
        }
    }
}
