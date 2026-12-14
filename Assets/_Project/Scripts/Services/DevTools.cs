using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Garde des simulations TEST gratuites (revue économie P0-2) :
    /// achats Club/Pass/Starter/RemoveAds simulés, stations radio TEST et
    /// repli pub simulation +25 ne sont actifs qu'en éditeur ou build de
    /// développement (APK de test de Mustapha). Dans un build store
    /// (release, non-debuggable), aucun grant gratuit : les boutons TEST
    /// refusent proprement et seule la vraie pub AdMob crédite.
    /// Le dashboard OWNER reste protégé par PIN (outil propriétaire).
    /// </summary>
    public static class DevTools
    {
        private static bool? _qaFlag;

        public static bool Enabled
        {
            get
            {
                if (Application.isEditor || Debug.isDebugBuild) return true;
                // Player QA automatisé (jamais un build store) : les
                // directeurs -qa31/-playtest/-qa-capture testent aussi
                // les simulations TEST.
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
}
