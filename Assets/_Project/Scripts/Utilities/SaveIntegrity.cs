using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace PereNoelDash
{
    // =====================================================================
    // INTÉGRITÉ + ÉCRITURE ATOMIQUE DE SAUVEGARDE (V4, agent 6).
    // Logique pure (System.* uniquement), testable hors Unity.
    //
    // Objectifs :
    //  - détecter une sauvegarde tronquée/corrompue (crash pendant
    //    l'écriture, fermeture en pleine course, stockage plein) au
    //    lieu de la charger silencieusement ou de repartir de zéro ;
    //  - écrire de façon atomique : fichier temporaire + remplacement,
    //    avec copie de secours (.bak) de la dernière version valide ;
    //  - reprise : si le fichier principal est illisible/invalide, on
    //    retombe sur la copie de secours plutôt que de perdre la
    //    progression.
    //
    // Limite honnête : le checksum SHA-256 détecte la corruption, il
    // n'empêche PAS un joueur déterminé de modifier sa sauvegarde
    // locale (pas de clé secrète dans le client : ce serait un faux
    // secret). La protection anti-triche réelle exige un backend.
    // =====================================================================
    public static class SaveIntegrity
    {
        /// <summary>Empreinte SHA-256 hexadécimale (minuscules) du texte.</summary>
        public static string ComputeChecksum(string payload)
        {
            if (payload == null) payload = "";
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                    sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        /// <summary>True si le payload correspond au checksum attendu.</summary>
        public static bool Verify(string payload, string expectedChecksum)
        {
            if (string.IsNullOrEmpty(expectedChecksum)) return false;
            string actual = ComputeChecksum(payload);
            // Comparaison à durée constante (bonne pratique, coût nul ici).
            if (actual.Length != expectedChecksum.Length) return false;
            int diff = 0;
            for (int i = 0; i < actual.Length; i++)
                diff |= actual[i] ^ expectedChecksum[i];
            return diff == 0;
        }

        /// <summary>
        /// Écrit <paramref name="contents"/> dans <paramref name="path"/>
        /// de façon atomique : écriture dans path + ".tmp", flush disque,
        /// copie de l'ancien fichier valide vers path + ".bak", puis
        /// remplacement. Retourne false (sans détruire l'existant) en cas
        /// d'échec d'E/S — l'appelant doit alors le signaler, pas planter.
        /// </summary>
        public static bool WriteAtomic(string path, string contents)
        {
            if (string.IsNullOrEmpty(path) || contents == null) return false;
            string tmp = path + ".tmp";
            string bak = path + ".bak";
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                using (FileStream fs = new FileStream(tmp, FileMode.Create,
                           FileAccess.Write, FileShare.None))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(contents);
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush(true); // fsync : survit à une coupure brutale
                }

                if (File.Exists(path))
                {
                    // Garder la dernière version connue avant remplacement.
                    try { File.Copy(path, bak, true); }
                    catch (IOException) { /* le .bak est un filet, pas un bloquant */ }
                    catch (UnauthorizedAccessException) { }
                }

                // Remplacement : File.Replace quand possible (atomique sur
                // la plupart des FS), sinon repli suppression + déplacement.
                try
                {
                    if (File.Exists(path)) File.Replace(tmp, path, null);
                    else File.Move(tmp, path);
                }
                catch (IOException)
                {
                    if (File.Exists(path)) File.Delete(path);
                    File.Move(tmp, path);
                }
                catch (PlatformNotSupportedException)
                {
                    if (File.Exists(path)) File.Delete(path);
                    File.Move(tmp, path);
                }
                return true;
            }
            catch (IOException) { TryDelete(tmp); return false; }
            catch (UnauthorizedAccessException) { TryDelete(tmp); return false; }
        }

        /// <summary>
        /// Lit le fichier principal ; s'il est absent/illisible ou si
        /// <paramref name="isValid"/> le rejette (JSON cassé, checksum
        /// faux…), retombe sur path + ".bak". Retourne null si rien
        /// d'exploitable (premier lancement ou corruption totale) —
        /// l'appelant décide alors (nouvelle partie signalée au joueur,
        /// jamais un reset silencieux d'une progression existante).
        /// </summary>
        public static string ReadWithBackup(string path, Func<string, bool> isValid)
        {
            string main = TryRead(path);
            if (main != null && (isValid == null || isValid(main))) return main;
            string backup = TryRead(path + ".bak");
            if (backup != null && (isValid == null || isValid(backup))) return backup;
            return null;
        }

        private static string TryRead(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
                return File.ReadAllText(path, Encoding.UTF8);
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
