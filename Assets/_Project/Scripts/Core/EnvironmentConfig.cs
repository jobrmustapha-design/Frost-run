using UnityEngine;

namespace PereNoelDash
{
    // =====================================================================
    // ENVIRONNEMENTS FROST RUN — DEV / STAGING / PRODUCTION (V4, agent 6).
    //
    // Résolution, par ordre de priorité :
    //   1. Symbole de compilation explicite (PlayerSettings > Scripting
    //      Define Symbols, posé par l'intégrateur / la CI) :
    //      FROST_DEV, FROST_STAGING ou FROST_PRODUCTION.
    //   2. Éditeur Unity ou build de développement (Debug.isDebugBuild)
    //      => DEV.
    //   3. Tout le reste (build release store) => PRODUCTION.
    // Le défaut est donc SÛR : un build release sans symbole explicite ne
    // peut jamais activer les grants TEST ni les pubs de test.
    //
    // Aucun secret ici : pas de clé API, pas de mot de passe, pas d'URL
    // backend inventée. BackendBaseUrl reste vide tant qu'aucun serveur
    // réel n'existe (voir docs/V4_AGENT6_QA_IOS.md) ; le code appelant
    // doit traiter "vide" comme "pas de backend" (mode hors-ligne),
    // jamais comme une URL à deviner.
    // =====================================================================

    public enum FrostEnvironment { Dev = 0, Staging = 1, Production = 2 }

    public static class EnvironmentConfig
    {
        public static FrostEnvironment Current
        {
            get
            {
#if FROST_PRODUCTION
                return FrostEnvironment.Production;
#elif FROST_STAGING
                return FrostEnvironment.Staging;
#elif FROST_DEV
                return FrostEnvironment.Dev;
#else
                if (Application.isEditor || Debug.isDebugBuild)
                    return FrostEnvironment.Dev;
                return FrostEnvironment.Production;
#endif
            }
        }

        public static bool IsDev { get { return Current == FrostEnvironment.Dev; } }
        public static bool IsStaging { get { return Current == FrostEnvironment.Staging; } }
        public static bool IsProduction { get { return Current == FrostEnvironment.Production; } }

        /// <summary>Grants gratuits simulés (Club/Pass/radio TEST, pub
        /// simulée +25) : DEV uniquement. STAGING utilise les sandboxes
        /// des stores (achats de test réels côté store, aucun débit),
        /// PRODUCTION ne simule rien.</summary>
        public static bool AllowsTestGrants { get { return IsDev; } }

        /// <summary>Unités publicitaires de test Google : DEV et STAGING.
        /// En PRODUCTION, seuls les vrais blocs AdMob sont demandés.</summary>
        public static bool UseTestAdUnits { get { return !IsProduction; } }

        /// <summary>Achats via sandbox store (Play licence testers /
        /// StoreKit sandbox) : STAGING. DEV simule localement,
        /// PRODUCTION facture réellement.</summary>
        public static bool UseStoreSandbox { get { return IsStaging; } }

        /// <summary>Journalisation détaillée : DEV/STAGING. En
        /// PRODUCTION, ne jamais journaliser de donnée personnelle,
        /// de reçu d'achat complet ni d'identifiant publicitaire.</summary>
        public static bool VerboseLogging { get { return !IsProduction; } }

        /// <summary>URL du backend de vérification des reçus / comptes.
        /// VIDE = aucun backend branché (état réel au 14/12/2026).
        /// Quand un serveur existera, l'URL publique (non secrète) sera
        /// posée ici par environnement ; les clés serveur ne vivent
        /// JAMAIS dans le client ni dans Git.</summary>
        public static string BackendBaseUrl
        {
            get { return ""; }
        }

        public static bool HasBackend
        {
            get { return !string.IsNullOrEmpty(BackendBaseUrl); }
        }

        /// <summary>La vérification serveur des reçus est requise dès
        /// qu'un backend existe en STAGING/PRODUCTION. Sans backend,
        /// la validation locale du store reste le seul contrôle et doit
        /// être présentée comme telle (pas de "vérifié serveur").</summary>
        public static bool RequireServerReceiptValidation
        {
            get { return HasBackend && !IsDev; }
        }

        /// <summary>Libellé court pour logs/écran OWNER (jamais affiché
        /// au joueur en production).</summary>
        public static string Label
        {
            get
            {
                switch (Current)
                {
                    case FrostEnvironment.Dev: return "DEV";
                    case FrostEnvironment.Staging: return "STAGING";
                    default: return "PRODUCTION";
                }
            }
        }
    }
}
