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
            { "tap_to_change_hero", "changer" },
            { "nav_characters", "Personnages" },
            { "nav_shop", "Boutique" },
            { "nav_missions", "Missions" },
                        { "nav_stats", "Stats" },
            { "nav_circuits", "Circuits" },
            { "choose_your_circuit", "CHOISIS TON CIRCUIT" },
            { "circuit_difficulty", "Difficulté" },
            { "circuit_rewards", "Récompenses" },
            { "circuit_weather", "Météo" },
            { "circuit_recommended", "Recommandé" },
            { "circuit_best", "Record" },
            { "circuit_locked", "Verrouillé" },
            { "circuit_unlock_hint", "Déblocage : {0} ★ cumulées ou {1} m de record" },
            { "circuit_selected", "CIRCUIT CHOISI" },
            { "circuit_play", "JOUER CE CIRCUIT" },
            { "circuit_choose", "CHOISIR CE CIRCUIT" },
            { "circuit_test_mode", "MODE TEST OWNER : tout débloqué" },
            { "circuit_unlocked_toast", "Nouveau circuit débloqué : {0} !" },
            { "circuit_tap_hint", "Touche une carte pour prévisualiser le circuit en 3D" },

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
            // Libellés courts du bouton pouvoir circulaire (jamais tronqués :
            // le nom complet reste affiché en sélection héros).
            { "ability_short_niko", "Bouclier" },
            { "ability_short_zia", "Aimant" },
            { "ability_short_kai", "Grappin" },
            { "ability_short_amira", "Sprint" },
            { "ability_short_santa", "Cadeau" },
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
            { "version", "Frost Run — Endless Adventure · v3.0.0" },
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

            // Refonte premium : sélection / boutique / HUD / missions
            { "choose_your_hero", "CHOISIS TON HÉROS" },
            { "drag_to_rotate", "Glisse pour faire tourner ton héros" },
            { "stat_speed", "Vitesse" },
            { "stat_jump", "Saut" },
            { "stat_power", "Pouvoir" },
            { "unlock", "DÉBLOQUER · {0} ★" },
            { "select_hero", "SÉLECTIONNER" },
            { "hero_unlocked", "{0} débloqué ! À toi la tournée !" },
            { "hero_locked_hint", "Débloque {0} pour jouer avec lui" },
            { "santa_model_soon", "Santa arrive très vite en 3D — la course démarre avec ton héros actuel" },
            { "shop_tab_heroes", "Héros" },
            { "shop_tab_skins", "Tenues" },
            { "shop_tab_upgrades", "Bonus" },
            { "shop_tab_currency", "Monnaies" },
            { "shop_accessories", "Accessoires" },
            { "rarity_classic", "CLASSIQUE" },
            { "rarity_rare", "RARE" },
            { "rarity_epic", "ÉPIQUE" },
            { "upgrade_level", "Niveau {0}/{1}" },
            { "upgrade_max", "MAX" },
            { "upgrade_buy", "AMÉLIORER · {0} ★" },
            { "upgrade_done", "{0} amélioré au niveau {1} !" },
            { "upgrade_magnet", "Aimant prolongé" },
            { "upgrade_magnet_desc", "+15 % de durée d'aimant par niveau." },
            { "upgrade_shield", "Bouclier prolongé" },
            { "upgrade_shield_desc", "+15 % de durée de bouclier par niveau." },
            { "upgrade_boots", "Bottes prolongées" },
            { "upgrade_boots_desc", "+15 % de durée des bottes par niveau." },
            { "upgrade_score_x2", "Score x2 prolongé" },
            { "upgrade_score_x2_desc", "+15 % de durée du score x2 par niveau." },
            { "exchange", "ÉCHANGER" },
            { "exchange_done", "Échange effectué !" },
            { "not_enough_gifts", "Pas assez de cadeaux" },
            { "not_enough_coins", "Pas assez de pièces" },
            { "currency_gifts_stars", "Cadeaux → Étoiles" },
            { "currency_stars_coins", "Étoiles → Pièces" },
            { "currency_coins_gifts", "Pièces → Cadeaux" },
            { "currency_stars_gifts", "Étoiles → Cadeaux" },
            { "coins", "Pièces" },
            { "missions_reset_in", "Nouvelles missions dans {0}" },
            { "missions_completed", "Terminées" },
            { "missions_in_progress", "En cours" },
            { "missions_locked", "À venir" },
            { "difficulty_easy", "Facile" },
            { "difficulty_medium", "Moyen" },
            { "difficulty_hard", "Difficile" },
            { "mission_reward_xp_coins", "★ {0} XP   ● {1}" },
            { "chaser_far", "Il te poursuit…" },
            { "chaser_near", "Il se rapproche !" },
            { "chaser_danger", "IL VA T'ATTRAPER !" },
            { "chaser_stumble", "Tu trébuches… il arrive !" },
            { "powerup_boots", "Bottes de vitesse" },
            { "powerup_score_x2", "Score x2" },
            { "powerup_shield", "Bouclier" },
            { "powerup_magnet", "Aimant" },
            { "powerup_sprint", "Sprint" },
            { "victory_title", "Belle tournée !" },
            { "rewards_title", "Récompenses" },
            { "pause_score", "Score : {0} · {1} m" },
            { "nav_settings", "Réglages" },
            { "acc_glasses", "Lunettes givrées" },
            { "acc_scarf", "Écharpe aurore" },
            { "acc_helmet", "Casque néon" },
            { "acc_crown", "Couronne de glace" },
            { "toast_accessory", "Accessoire équipé !" },
            { "event_storm_title", "TEMPÊTE DE NEIGE !" },
            { "event_storm_sub", "Le vent te pousse — tiens ta trajectoire !" },
            { "event_gift_rain_title", "PLUIE DE CADEAUX !" },
            { "event_gift_rain_sub", "Ramasse un maximum de cadeaux !" },
            { "event_golden_train_title", "TRAIN DORÉ !" },
            { "event_golden_train_sub", "Suis la voie dorée pour un bonus géant !" },
            { "event_custom_title", "ÉVÉNEMENT SPÉCIAL !" },
            { "run_rating", "Note de la tournée" },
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
            { "tap_to_change_hero", "change" },
            { "nav_characters", "Heroes" },
            { "nav_shop", "Shop" },
            { "nav_missions", "Missions" },
                        { "nav_stats", "Stats" },
            { "nav_circuits", "Tracks" },
            { "choose_your_circuit", "CHOOSE YOUR TRACK" },
            { "circuit_difficulty", "Difficulty" },
            { "circuit_rewards", "Rewards" },
            { "circuit_weather", "Weather" },
            { "circuit_recommended", "Recommended" },
            { "circuit_best", "Best" },
            { "circuit_locked", "Locked" },
            { "circuit_unlock_hint", "Unlock: {0} total ★ or {1} m best distance" },
            { "circuit_selected", "TRACK SELECTED" },
            { "circuit_play", "PLAY THIS TRACK" },
            { "circuit_choose", "CHOOSE THIS TRACK" },
            { "circuit_test_mode", "OWNER TEST MODE: everything unlocked" },
            { "circuit_unlocked_toast", "New track unlocked: {0}!" },
            { "circuit_tap_hint", "Tap a card to preview the track in 3D" },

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
            // Short labels for the circular ability button (never truncated:
            // the full name stays on the character select screen).
            { "ability_short_niko", "Shield" },
            { "ability_short_zia", "Magnet" },
            { "ability_short_kai", "Grapple" },
            { "ability_short_amira", "Sprint" },
            { "ability_short_santa", "Gift" },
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
            { "version", "Frost Run — Endless Adventure · v3.0.0" },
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

            { "choose_your_hero", "CHOOSE YOUR HERO" },
            { "drag_to_rotate", "Drag to spin your hero" },
            { "stat_speed", "Speed" },
            { "stat_jump", "Jump" },
            { "stat_power", "Power" },
            { "unlock", "UNLOCK · {0} ★" },
            { "select_hero", "SELECT" },
            { "hero_unlocked", "{0} unlocked! Time for the gift run!" },
            { "hero_locked_hint", "Unlock {0} to play as them" },
            { "santa_model_soon", "Santa's 3D model is coming soon — this run starts with your current hero" },
            { "shop_tab_heroes", "Heroes" },
            { "shop_tab_skins", "Outfits" },
            { "shop_tab_upgrades", "Boosts" },
            { "shop_tab_currency", "Currency" },
            { "shop_accessories", "Accessories" },
            { "rarity_classic", "CLASSIC" },
            { "rarity_rare", "RARE" },
            { "rarity_epic", "EPIC" },
            { "upgrade_level", "Level {0}/{1}" },
            { "upgrade_max", "MAX" },
            { "upgrade_buy", "UPGRADE · {0} ★" },
            { "upgrade_done", "{0} upgraded to level {1}!" },
            { "upgrade_magnet", "Longer Magnet" },
            { "upgrade_magnet_desc", "+15% magnet duration per level." },
            { "upgrade_shield", "Longer Shield" },
            { "upgrade_shield_desc", "+15% shield duration per level." },
            { "upgrade_boots", "Longer Boots" },
            { "upgrade_boots_desc", "+15% boots duration per level." },
            { "upgrade_score_x2", "Longer Score x2" },
            { "upgrade_score_x2_desc", "+15% score x2 duration per level." },
            { "exchange", "EXCHANGE" },
            { "exchange_done", "Exchange done!" },
            { "not_enough_gifts", "Not enough gifts" },
            { "not_enough_coins", "Not enough coins" },
            { "currency_gifts_stars", "Gifts → Stars" },
            { "currency_stars_coins", "Stars → Coins" },
            { "currency_coins_gifts", "Coins → Gifts" },
            { "currency_stars_gifts", "Stars → Gifts" },
            { "coins", "Coins" },
            { "missions_reset_in", "New missions in {0}" },
            { "missions_completed", "Completed" },
            { "missions_in_progress", "In progress" },
            { "missions_locked", "Locked" },
            { "difficulty_easy", "Easy" },
            { "difficulty_medium", "Medium" },
            { "difficulty_hard", "Hard" },
            { "mission_reward_xp_coins", "★ {0} XP   ● {1}" },
            { "chaser_far", "He's chasing you…" },
            { "chaser_near", "He's getting closer!" },
            { "chaser_danger", "HE'S ABOUT TO CATCH YOU!" },
            { "chaser_stumble", "You stumble… he's coming!" },
            { "powerup_boots", "Speed Boots" },
            { "powerup_score_x2", "Score x2" },
            { "powerup_shield", "Shield" },
            { "powerup_magnet", "Magnet" },
            { "powerup_sprint", "Sprint" },
            { "victory_title", "Great gift run!" },
            { "rewards_title", "Rewards" },
            { "pause_score", "Score: {0} · {1} m" },
            { "nav_settings", "Settings" },
            { "acc_glasses", "Frosty Glasses" },
            { "acc_scarf", "Aurora Scarf" },
            { "acc_helmet", "Neon Helmet" },
            { "acc_crown", "Ice Crown" },
            { "toast_accessory", "Accessory equipped!" },
            { "event_storm_title", "SNOWSTORM!" },
            { "event_storm_sub", "The wind is pushing you — hold your line!" },
            { "event_gift_rain_title", "GIFT RAIN!" },
            { "event_gift_rain_sub", "Grab as many gifts as you can!" },
            { "event_golden_train_title", "GOLDEN TRAIN!" },
            { "event_golden_train_sub", "Follow the golden track for a huge bonus!" },
            { "event_custom_title", "SPECIAL EVENT!" },
            { "run_rating", "Gift-run rating" },
        };
    }
}
