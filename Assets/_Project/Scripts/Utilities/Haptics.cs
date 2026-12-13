using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Vibrations mobiles, gardées par le réglage utilisateur (SaveManager.Data.Vibration)
    /// et la plateforme. Sans plugin natif, une seule intensité est disponible.
    /// </summary>
    public static class Haptics
    {
        public static bool Enabled
        {
            get { return SaveManager.Data.Vibration; }
            set
            {
                SaveManager.Data.Vibration = value;
                SaveManager.Save();
            }
        }

        public static void Vibrate()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (!SaveManager.Data.Vibration) return;
            if (!Application.isMobilePlatform) return;
            Handheld.Vibrate();
#endif
        }

        /// <summary>Retour léger (ramassage, frôlement) — même vibration native.</summary>
        public static void Tick() { Vibrate(); }

        /// <summary>Retour fort (crash, game over) — même vibration native.</summary>
        public static void Thud() { Vibrate(); }
    }
}
