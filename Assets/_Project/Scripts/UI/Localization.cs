// =============================================================================
// Père Noël Dash — Localization.cs  (expert UX/UI)
// Dictionnaire FR / EN de TOUS les textes d'interface. Français par défaut.
// Usage : Localization.T("play")  ->  "JOUER" / "PLAY"
//         Localization.T("continue_cost", 25) -> texte formaté {0}
// La langue est persistée par UIManager (SaveData.Language si présent,
// sinon PlayerPrefs "pnd_language"). Aucun package externe.
// =============================================================================
using System;
using System.Collections.Generic;

namespace PereNoelDash
{
    public static class Localization
    {
        /// <summary>"fr" (défaut) ou "en".</summary>
        public static string Language { get; private set; } = "fr";

        public static bool IsFrench => Language != "en";

        /// <summary>Déclenché quand la langue change (UIManager reconstruit l'UI).</summary>
        public static event Action Changed;

        public static void SetLanguage(string language)
        {
            string next = (language != null && language.ToLowerInvariant().StartsWith("en")) ? "en" : "fr";
            if (next == Language) return;
            Language = next;
            Changed?.Invoke();
        }

        /// <summary>Texte localisé ; retourne la clé elle-même si inconnue (jamais de crash).</summary>
        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            Dictionary<string, string> table = IsFrench ? Fr : En;
            string value;
            if (table.TryGetValue(key, out value)) return value;
            if (Fr.TryGetValue(key, out value)) return value; // repli FR
            return key;
        }

        public static string T(string key, params object[] args)
        {
            string format = T(key);
            if (args == null || args.Length == 0) return format;
            try { return string.Format(format, args); }
            catch (FormatException) { return format; }
        }

        // ---------------------------------------------------------------------
        // FRANÇAIS (langue par défaut)
        // ---------------------------------------------------------------------
        private static readonly Dictionary<string, string> Fr = new Dictionary<string, string>
        {
            // Marque / accueil
            { "game_title_top", "FROST" },
            { "game_title_bottom", "RUN" },
            { "game_tagline", "Cours, saute, distribue les cadeaux !" },
            { "play", "JOUER" },
            { "loading", "Préparation de la tournée…" },
            { "daily_missions", "Missions du jour" },
            { "best_score", "Record : {0}" },
            { "tap_to_change_hero", "Toucher pour changer de héros" },
            { "nav_characters", "Personnages" },
            { "nav_shop", "Boutique" },
            { "nav_missions", "Missions" },
            { "nav_stats", "Stats" },

            // Sélection personnages
            { "choose_hero", "Choisis ton héros" },
            { "playable", "JOUABLE" },
            { "soon", "Bientôt" },
            { "soon_desc", "Bientôt disponible !" },
            { "choose", "CHOISIR" },
            { "selected", "SÉLECTIONNÉ" },
            { "play_with", "JOUER AVEC {0}" },
            { "track_label", "Circuit" },
            { "power_label", "Pouvoir" },

            // HUD
            { "score", "SCORE" },
            { "distance_m", "{0} m" },
            { "combo", "COMBO x{0}" },
            { "ability_ready", "PRÊT !" },
            { "ability_charge", "{0} %" },
            { "zone_banner", "ZONE {0} — la vitesse augmente !" },
            { "speed_banner", "Plus vite ! Tiens bon !" },
            { "go", "GO !" },

            // Pause
            { "pause_title", "Pause" },
            { "resume", "REPRENDRE" },
            { "restart", "RECOMMENCER" },
            { "home", "ACCUEIL" },
            { "settings", "Réglages" },

            // Game over
            { "game_over_title", "Fin de la tournée !" },
            { "new_record", "NOUVEAU RECORD !" },
            { "record_label", "Record" },
            { "distance_label", "Distance" },
            { "gifts_won", "Cadeaux gagnés" },
            { "stars_won", "Étoiles gagnées" },
            { "replay", "REJOUER" },
            { "continue_stars", "CONTINUER · {0} ★" },
            { "continue_hint", "Reprends ta course là où tu t'es arrêté" },
            { "not_enough_stars", "Pas assez d'étoiles" },
            { "crash_default", "Aïe ! L'obstacle a gagné cette manche." },

            // Boutique
            { "shop_title", "Boutique" },
            { "shop_subtitle", "Des tenues pour briller sur la piste" },
            { "buy", "ACHETER · {0} ★" },
            { "equip", "ÉQUIPER" },
            { "equipped", "ÉQUIPÉ" },
            { "free", "GRATUIT" },
            { "skin_classic", "Classique" },
            { "skin_classic_desc", "La tenue d'origine du héros." },

            // Missions / stats
            { "missions_title", "Missions" },
            { "stats_title", "Statistiques" },
            { "claim", "RÉCUPÉRER · {0} ★" },
            { "long_term_missions", "Grands objectifs" },
            { "toast_bought", "Tenue achetée ! À toi de briller." },
            { "toast_equipped", "Tenue équipée !" },
            { "toast_hero_chosen", "{0} est prêt pour la tournée !" },
            { "claimed", "RÉCUPÉRÉ" },
            { "mission_reward", "Récompense : {0} étoiles" },
            { "mission_gifts", "Ramasser {0} cadeaux" },
            { "mission_stars", "Ramasser {0} étoiles" },
            { "mission_distance", "Parcourir {0} m en une course" },
            { "mission_score", "Atteindre {0} points en une course" },
            { "mission_runs", "Terminer {0} courses" },
            { "mission_combo", "Atteindre un combo x{0}" },
            { "stat_best_score", "Meilleur score" },
            { "stat_best_distance", "Meilleure distance" },
            { "stat_total_runs", "Courses jouées" },
            { "stat_total_gifts", "Cadeaux ramassés" },
            { "stat_total_stars", "Étoiles ramassées" },
            { "stat_total_distance", "Distance totale" },
            { "stat_heroes", "Héros débloqués" },
            { "stat_skins", "Tenues possédées" },

            // Réglages
            { "settings_title", "Réglages" },
            { "music", "Musique" },
            { "sfx", "Effets sonores" },
            { "vibration", "Vibrations" },
            { "language", "Langue" },
            { "test_sounds", "Tester les sons" },
            { "replay_tutorial", "Rejouer le tutoriel" },
            { "version", "Frost Run — Endless Adventure · v1.0" },
            { "on", "OUI" },
            { "off", "NON" },

            // Aide / comment jouer
            { "help_title", "Comment jouer" },
            { "badge_jump", "SAUTE" },
            { "badge_slide", "GLISSE" },
            { "badge_dodge", "ESQUIVE" },
            { "help_jump", "Balaye vers le haut (ou Espace) pour sauter par-dessus les obstacles bas." },
            { "help_slide", "Balaye vers le bas pour glisser sous les arches et les branches." },
            { "help_dodge", "Balaye à gauche ou à droite pour changer de voie et éviter les obstacles pleins." },
            { "help_ability", "Quand la jauge est pleine, touche le bouton pouvoir en bas à droite." },
            { "help_collect", "Ramasse cadeaux et étoiles : les étoiles achètent des tenues et des reprises." },
            { "help_combo", "Frôle les obstacles sans les toucher pour faire grimper ton combo." },
            { "help_powers_title", "Les pouvoirs des héros" },
            { "close", "FERMER" },
            { "back", "RETOUR" },
        };

        // ---------------------------------------------------------------------
        // ENGLISH
        // ---------------------------------------------------------------------
        private static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "game_title_top", "FROST" },
            { "game_title_bottom", "RUN" },
            { "game_tagline", "Run, jump, deliver the gifts!" },
            { "play", "PLAY" },
            { "loading", "Preparing the gift run…" },
            { "daily_missions", "Daily missions" },
            { "best_score", "Best: {0}" },
            { "tap_to_change_hero", "Tap to change hero" },
            { "nav_characters", "Heroes" },
            { "nav_shop", "Shop" },
            { "nav_missions", "Missions" },
            { "nav_stats", "Stats" },

            { "choose_hero", "Choose your hero" },
            { "playable", "PLAYABLE" },
            { "soon", "Coming soon" },
            { "soon_desc", "Coming soon!" },
            { "choose", "CHOOSE" },
            { "selected", "SELECTED" },
            { "play_with", "PLAY AS {0}" },
            { "track_label", "Track" },
            { "power_label", "Power" },

            { "score", "SCORE" },
            { "distance_m", "{0} m" },
            { "combo", "COMBO x{0}" },
            { "ability_ready", "READY!" },
            { "ability_charge", "{0}%" },
            { "zone_banner", "ZONE {0} — speed is rising!" },
            { "speed_banner", "Faster! Hold on!" },
            { "go", "GO!" },

            { "pause_title", "Paused" },
            { "resume", "RESUME" },
            { "restart", "RESTART" },
            { "home", "HOME" },
            { "settings", "Settings" },

            { "game_over_title", "End of the gift run!" },
            { "new_record", "NEW RECORD!" },
            { "record_label", "Best" },
            { "distance_label", "Distance" },
            { "gifts_won", "Gifts collected" },
            { "stars_won", "Stars collected" },
            { "replay", "PLAY AGAIN" },
            { "continue_stars", "CONTINUE · {0} ★" },
            { "continue_hint", "Pick up your run right where you stopped" },
            { "not_enough_stars", "Not enough stars" },
            { "crash_default", "Ouch! The obstacle wins this round." },

            { "shop_title", "Shop" },
            { "shop_subtitle", "Outfits to shine on the track" },
            { "buy", "BUY · {0} ★" },
            { "equip", "EQUIP" },
            { "equipped", "EQUIPPED" },
            { "free", "FREE" },
            { "skin_classic", "Classic" },
            { "skin_classic_desc", "The hero's original outfit." },

            { "missions_title", "Missions" },
            { "stats_title", "Statistics" },
            { "claim", "CLAIM · {0} ★" },
            { "long_term_missions", "Big goals" },
            { "toast_bought", "Outfit bought! Time to shine." },
            { "toast_equipped", "Outfit equipped!" },
            { "toast_hero_chosen", "{0} is ready for the gift run!" },
            { "claimed", "CLAIMED" },
            { "mission_reward", "Reward: {0} stars" },
            { "mission_gifts", "Collect {0} gifts" },
            { "mission_stars", "Collect {0} stars" },
            { "mission_distance", "Run {0} m in one run" },
            { "mission_score", "Reach {0} points in one run" },
            { "mission_runs", "Finish {0} runs" },
            { "mission_combo", "Reach a x{0} combo" },
            { "stat_best_score", "Best score" },
            { "stat_best_distance", "Best distance" },
            { "stat_total_runs", "Runs played" },
            { "stat_total_gifts", "Gifts collected" },
            { "stat_total_stars", "Stars collected" },
            { "stat_total_distance", "Total distance" },
            { "stat_heroes", "Heroes unlocked" },
            { "stat_skins", "Outfits owned" },

            { "settings_title", "Settings" },
            { "music", "Music" },
            { "sfx", "Sound effects" },
            { "vibration", "Vibration" },
            { "language", "Language" },
            { "test_sounds", "Test sounds" },
            { "replay_tutorial", "Replay tutorial" },
            { "version", "Santa Dash · v1.0" },
            { "on", "ON" },
            { "off", "OFF" },

            { "help_title", "How to play" },
            { "badge_jump", "JUMP" },
            { "badge_slide", "SLIDE" },
            { "badge_dodge", "DODGE" },
            { "help_jump", "Swipe up (or Space) to jump over low obstacles." },
            { "help_slide", "Swipe down to slide under arches and branches." },
            { "help_dodge", "Swipe left or right to change lane and avoid solid obstacles." },
            { "help_ability", "When the gauge is full, tap the power button at the bottom right." },
            { "help_collect", "Collect gifts and stars: stars buy outfits and continues." },
            { "help_combo", "Graze obstacles without touching them to raise your combo." },
            { "help_powers_title", "Hero powers" },
            { "close", "CLOSE" },
            { "back", "BACK" },
        };
    }
}
