using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Garde des simulations TEST gratuites (revue économie P0-2, durcie
    /// V4 agent 6) : achats Club/Pass/Starter/RemoveAds simulés, stations
    /// radio TEST et repli pub simulation +25 ne sont actifs qu'en
    /// environnement DEV (éditeur, build de développement ou symbole
    /// FROST_DEV — voir EnvironmentConfig). Dans un build STAGING, les
    /// achats passent par la sandbox du store ; dans un build store
    /// PRODUCTION, aucun grant gratuit : les boutons TEST refusent
    /// proprement et seule la vraie pub AdMob crédite.
    ///
    /// Durcissement V4 : les arguments QA (-qa31/-playtest/-qa-capture)
    /// n'activent plus rien dans un player Android/iOS. Avant, un build
    /// release lancé avec -qa31 aurait activé les grants TEST. Le player
    /// QA automatisé est un build Linux/éditeur : il reste couvert.
    /// Le dashboard OWNER est fermé en PRODUCTION
    /// (EnvironmentConfig.OwnerToolsAllowed : DEV/STAGING uniquement,
    /// PIN en plus dans ces environnements).
    /// </summary>
    public static class DevTools
    {
        private static bool? _qaFlag;

        public static bool Enabled
        {
            get
            {
                // Environnement explicite : DEV = TEST autorisés,
                // STAGING/PRODUCTION = jamais de grant gratuit, quels
                // que soient les arguments de lancement.
                if (EnvironmentConfig.AllowsTestGrants) return true;
                if (EnvironmentConfig.IsStaging ||
                    EnvironmentConfig.IsProduction)
                {
#if UNITY_ANDROID || UNITY_IOS
                    return false;
#else
                    // Player QA desktop (Linux/éditeur) en release :
                    // les directeurs QA testent aussi les simulations
                    // TEST. Jamais atteignable dans un build store
                    // Android/iOS (branche ci-dessus).
                    return HasQaArgument();
#endif
                }
                return false;
            }
        }

        private static bool HasQaArgument()
        {
            if (_qaFlag == null)
            {
                _qaFlag = false;
                foreach (string arg in
                    System.Environment.GetCommandLineArgs())
                    if (arg == "-qa31" || arg == "-playtest" ||
                        arg == "-qa-capture")
                        _qaFlag = true;
            }
            return _qaFlag.Value;
        }
    }
}
