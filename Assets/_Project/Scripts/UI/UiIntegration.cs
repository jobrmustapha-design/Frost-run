// =============================================================================
// FROST RUN — UiIntegration.cs  (agent UI/UX)
// Points de branchement entre l'UI et les systèmes développés en parallèle
// (personnages, gameplay/power-ups, poursuite). AUCUNE réflexion : des
// interfaces locales typées que le coordinateur branche en une ligne, p. ex.
// dans GameBootstrap après création des managers :
//
//   UiIntegration.Characters = characterManagerAdapter;   // ICharacterRosterProvider
//   UiIntegration.PowerUps   = powerUpManagerAdapter;     // IPowerUpHudProvider
//   UiIntegration.Chaser     = chaserControllerAdapter;   // IChaserHudProvider
//
// Tant qu'aucun provider n'est branché, l'UI fonctionne sur les replis
// locaux ci-dessous (catalogue lu depuis CharacterCatalog, possession/
// sélection/pièces/améliorations persistées en PlayerPrefs, dépenses
// d'étoiles via EconomyManager réel). ChaserController implémente déjà
// IChaserHudProvider ; PowerUpManager est lu en typé par le HUD.
// Rien n'est simulé en silence : chaque repli est marqué TODO-INTEGRATION
// avec la signature attendue.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Vue UI d'un personnage sélectionnable (5 héros : Niko, Zia, Kai,
    /// Amira, Santa). Id stable en minuscules : "niko", "zia", "kai",
    /// "amira", "santa". HasHeroId=false pour Santa tant que HeroId ne le
    /// contient pas (TODO-INTEGRATION personnages).
    /// </summary>
    public class UiCharacterInfo
    {
        public string Id;
        public bool HasHeroId;
        public HeroId Hero;
        public string DisplayName;
        public string ArchetypeFr;
        public string ArchetypeEn;
        public string PersonalityFr;
        public string PersonalityEn;
        public string SignatureFr;
        public string SignatureEn;
        public string PowerNameFr;
        public string PowerNameEn;
        public string PowerDescriptionFr;
        public string PowerDescriptionEn;
        public string PowerGlyph;
        public string TrackNameFr;
        public string TrackNameEn;
        public int PriceStars;          // 0 = gratuit / déjà débloqué
        public int PriceGifts;          // prix alternatif en cadeaux (héros)
        public string RarityFr;         // RARE / ÉPIQUE / CHAMPIONNE / LÉGENDAIRE
        public string RarityEn;
        public string Rarity { get { return Localization.IsFrench ? RarityFr : RarityEn; } }
        public bool IsOwned;
        public bool IsSelected;
        public float Speed01;           // jauges 0..1
        public float Jump01;
        public float Power01;
        public Color PrimaryColor;
        public Color SecondaryColor;
        public Color AccentColor;

        public string Archetype { get { return Localization.IsFrench ? ArchetypeFr : ArchetypeEn; } }
        public string Personality { get { return Localization.IsFrench ? PersonalityFr : PersonalityEn; } }
        public string Signature { get { return Localization.IsFrench ? SignatureFr : SignatureEn; } }
        public string PowerName { get { return Localization.IsFrench ? PowerNameFr : PowerNameEn; } }
        public string PowerDescription { get { return Localization.IsFrench ? PowerDescriptionFr : PowerDescriptionEn; } }
        public string TrackName { get { return Localization.IsFrench ? TrackNameFr : TrackNameEn; } }
    }

    /// <summary>
    /// TODO-INTEGRATION (agent personnages) : CharacterManager doit fournir
    /// un adaptateur implémentant cette interface, ou le coordinateur en
    /// écrit un. Signatures attendues côté CharacterManager :
    ///   IReadOnlyList&lt;UiCharacterInfo&gt; GetCharacters()
    ///       -> les 5 héros, prix/jauges/pouvoir/possession à jour.
    ///   bool TryPreview(string id)
    ///       -> affiche le modèle 3D du héros (même verrouillé) en
    ///          présentation menu, SANS changer le héros de course.
    ///   bool TrySelect(string id)
    ///       -> héros de course = id (persisté), modèle + animator à jour.
    ///   bool TryUnlock(string id)
    ///       -> débite le prix (étoiles) et débloque ; false si solde
    ///          insuffisant ou déjà possédé.
    ///   string SelectedId { get; }
    /// </summary>
    public interface ICharacterRosterProvider
    {
        IReadOnlyList<UiCharacterInfo> GetCharacters();
        bool TryPreview(string id);
        bool TrySelect(string id);
        bool TryUnlock(string id);
        string SelectedId { get; }
    }

    /// <summary>Bonus temporaire actif affiché dans le HUD.</summary>
    public class UiPowerUpState
    {
        public string Key;              // "boots", "score_x2", "shield", "magnet", "sprint"…
        public string Glyph;            // "»", "x2", "◇", "U"…
        public string NameFr;
        public string NameEn;
        public Color Color;
        public float RemainingSeconds;
        public float DurationSeconds;   // > 0 pour la jauge, sinon jauge pleine

        public string Name { get { return Localization.IsFrench ? NameFr : NameEn; } }
        public float Ratio01
        {
            get { return DurationSeconds > 0.01f ? Mathf.Clamp01(RemainingSeconds / DurationSeconds) : 1f; }
        }
    }

    /// <summary>Événements aléatoires de course affichés en bannière HUD.</summary>
    public enum UiHudEventKind
    {
        Storm,       // tempête de neige
        GiftRain,    // pluie de cadeaux
        GoldenTrain, // train doré
        Custom,      // titre/sous-titre fournis par l'appelant
    }

    /// <summary>
    /// Événement HUD à annoncer (bannière sous la barre de bonus).
    /// Title/Subtitle null = textes localisés par défaut du Kind.
    /// DurationSeconds &lt;= 0 = bannière persistante jusqu'à HideHudEvent().
    /// </summary>
    public class UiHudEventState
    {
        public UiHudEventKind Kind;
        public string Title;
        public string Subtitle;
        public float DurationSeconds = 3.5f;
        public string Glyph;   // null = glyphe par défaut du Kind
        public Color? Color;   // null = couleur par défaut du Kind
    }

    /// <summary>
    /// TODO-INTEGRATION (agent gameplay) : PowerUpManager doit exposer
    ///   bool TryGetActivePowerUp(out UiPowerUpState state)
    /// ou, à défaut, les propriétés typées ActiveType (PowerUpType),
    /// ActiveRemaining (float), ActiveDuration (float) qu'un adaptateur
    /// convertit. En attendant, le HUD lit PlayerController
    /// (BootsRemaining/ScoreX2Remaining/ShieldRemaining/MagnetRemaining/
    /// SprintRemaining, durées 8/10/12/8 s connues).
    /// </summary>
    public interface IPowerUpHudProvider
    {
        bool TryGetActivePowerUp(out UiPowerUpState state);
    }

    public enum UiChaserAlert { None = 0, Far = 1, Near = 2, Danger = 3, Caught = 4 }

    /// <summary>État du poursuivant affiché dans le HUD.</summary>
    public class UiChaserState
    {
        public bool IsChasing;
        public float DistanceMeters;    // distance derrière le joueur
        public float Proximity01;       // 0 = loin, 1 = sur le joueur
        public UiChaserAlert Alert;
    }

    /// <summary>
    /// TODO-INTEGRATION (agent poursuite) : ChaserController doit exposer
    ///   bool TryGetChaser(out UiChaserState state)
    /// ou les propriétés DistanceBehind (float), Proximity01 (float),
    /// AlertLevel (enum/int) + l'événement OnStumble pour le flash
    /// d'alerte (l'UI expose déjà UIManager.NotifyStumble()).
    /// Sans provider ni notification, l'indicateur reste masqué : l'UI
    /// n'invente pas de distance.
    /// </summary>
    public interface IChaserHudProvider
    {
        bool TryGetChaser(out UiChaserState state);
    }

    /// <summary>
    /// Registre des providers + replis locaux persistés (PlayerPrefs).
    /// Le coordinateur branche les providers ici ; l'UI lit toujours
    /// provider d'abord, repli ensuite.
    /// </summary>
    public static class UiIntegration
    {
        public static ICharacterRosterProvider Characters;

        /// <summary>
        /// TODO-INTEGRATION (équipe personnages) : portrait fidèle par
        /// héros. Brancher ici une fonction heroId ("niko", "zia",
        /// "kai", "amira", "santa") -> Sprite du portrait (rendu 3D ou
        /// icône), p. ex. UiIntegration.HeroPortraitProvider = id => ...;
        /// À défaut, l'UI cherche Resources/Portraits/hero_&lt;id&gt;
        /// (Sprite ou Texture2D), puis retombe sur l'avatar dessiné en
        /// code recoloré — que Mustapha a rejeté (Père Noël recoloré
        /// pour tous) : ce repli ne doit servir qu'en attendant les
        /// portraits. Résolution unique : UiFactory.HeroPortrait.
        /// </summary>
        public static System.Func<string, Sprite> HeroPortraitProvider;
        public static IPowerUpHudProvider PowerUps;
        public static IChaserHudProvider Chaser;

        // ------------------------------------------------------------------
        // Événements aléatoires HUD (tempête / pluie de cadeaux / train doré)
        // Branchement gameplay, au choix :
        //   uiManager.ShowHudEvent(UiHudEventKind.Storm);
        //   UiIntegration.NotifyHudEvent(new UiHudEventState { Kind = ... });
        // La 2e forme ne demande aucune référence à UIManager : l'événement
        // est mis en attente et affiché dès que le HUD de course est actif.
        // ------------------------------------------------------------------
        public static UiHudEventState PendingHudEvent;
        public static bool HudEventClearRequested;

        public static void NotifyHudEvent(UiHudEventState state)
        {
            if (state == null) return;
            PendingHudEvent = state;
            HudEventClearRequested = false;
        }

        public static void NotifyHudEvent(UiHudEventKind kind, float durationSeconds = 3.5f)
        {
            NotifyHudEvent(new UiHudEventState { Kind = kind, DurationSeconds = durationSeconds });
        }

        public static void ClearHudEvent()
        {
            PendingHudEvent = null;
            HudEventClearRequested = true;
        }

        public const string SantaId = "santa";

        // ------------------------------------------------------------------
        // Catalogue de repli (5 héros). Pouvoirs et phrases signatures :
        // fiches Mustapha du 2026-12-13. Prix en étoiles.
        // ------------------------------------------------------------------
        public static List<UiCharacterInfo> FallbackCharacters()
        {
            // Source de vérité personnages : CharacterCatalog (agent
            // personnages) — ordre d'affichage Niko, Santa, Zia, Kai, Amira,
            // prix/jauges/couleurs/phrases signatures alignés automatiquement.
            // Possession/sélection restent le repli PlayerPrefs ci-dessous
            // tant que CharacterManager n'expose pas ICharacterRosterProvider.
            string selected = SelectedCharacterId;
            var list = new List<UiCharacterInfo>();
            foreach (CharacterDefinition def in CharacterCatalog.All)
            {
                var info = new UiCharacterInfo
                {
                    Id = def.Id.ToString().ToLowerInvariant(),
                    HasHeroId = CharacterCatalog.HasLegacyHero(def.Id),
                    Hero = CharacterCatalog.ToLegacyHero(def.Id),
                    DisplayName = def.DisplayName,
                    ArchetypeFr = def.TitleFr,
                    ArchetypeEn = def.TitleEn,
                    PersonalityFr = def.PersonalityFr,
                    PersonalityEn = def.PersonalityEn,
                    SignatureFr = def.SignatureFr,
                    SignatureEn = def.SignatureEn,
                    PowerNameFr = def.PowerNameFr,
                    PowerNameEn = def.PowerNameEn,
                    PowerDescriptionFr = def.PowerDescriptionFr,
                    PowerDescriptionEn = def.PowerDescriptionEn,
                    PowerGlyph = PowerGlyph(def.Power),
                    TrackNameFr = def.TrackNameFr,
                    TrackNameEn = def.TrackNameEn,
                    PriceStars = def.UnlockCostStars,
                    PriceGifts = def.UnlockCostGifts,
                    RarityFr = def.RarityFr,
                    RarityEn = def.RarityEn,
                    Speed01 = def.SpeedStat,
                    Jump01 = def.JumpStat,
                    Power01 = def.PowerStat,
                    PrimaryColor = def.PrimaryColor,
                    SecondaryColor = def.SecondaryColor,
                    AccentColor = def.AccentColor,
                };
                info.IsOwned = def.IsFree || IsOwnedFallback(info.Id);
                info.IsSelected = info.Id == selected;
                list.Add(info);
            }
            return list;
        }

        private static string PowerGlyph(CharacterPower power)
        {
            switch (power)
            {
                case CharacterPower.IceShield: return "◇";
                case CharacterPower.MagneticPull: return "U";
                case CharacterPower.Grapple: return "↗";
                case CharacterPower.GoldenSprint: return "»";
                case CharacterPower.MysteryGift: return "◆";
                default: return "★";
            }
        }

        /// <summary>Personnages à afficher : provider si branché, sinon repli local.</summary>
        public static List<UiCharacterInfo> GetCharacters()
        {
            if (Characters != null)
            {
                try
                {
                    IReadOnlyList<UiCharacterInfo> provided = Characters.GetCharacters();
                    if (provided != null && provided.Count > 0)
                        return new List<UiCharacterInfo>(provided);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[UiIntegration] ICharacterRosterProvider en erreur : " + e.Message);
                }
            }
            return FallbackCharacters();
        }

        public static UiCharacterInfo FindCharacter(List<UiCharacterInfo> characters, string id)
        {
            if (characters == null) return null;
            foreach (UiCharacterInfo info in characters)
                if (info != null && info.Id == id) return info;
            return characters.Count > 0 ? characters[0] : null;
        }

        // ------------------------------------------------------------------
        // Replis persistés (PlayerPrefs). TODO-INTEGRATION : migrer vers
        // SaveData quand les champs existeront (OwnedHeroes, Coins,
        // UpgradeLevels) — les clés ci-dessous sont stables.
        // ------------------------------------------------------------------
        public static string SelectedCharacterId
        {
            get
            {
                if (Characters != null)
                {
                    try
                    {
                        string provided = Characters.SelectedId;
                        if (!string.IsNullOrEmpty(provided)) return provided;
                    }
                    catch { /* repli ci-dessous */ }
                }
                return PlayerPrefs.GetString("pnd_selected_character", "niko");
            }
            set
            {
                PlayerPrefs.SetString("pnd_selected_character", value ?? "niko");
                PlayerPrefs.Save();
            }
        }

        public static bool IsOwnedFallback(string id)
        {
            return !string.IsNullOrEmpty(id) && PlayerPrefs.GetInt("pnd_hero_owned_" + id, 0) == 1;
        }

        public static void MarkOwnedFallback(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            PlayerPrefs.SetInt("pnd_hero_owned_" + id, 1);
            PlayerPrefs.Save();
        }

        // Pièces (3e monnaie). TODO-INTEGRATION économie : EconomyManager
        // ne connaît que Stars/Gifts ; brancher Coins/AddCoins/SpendCoins
        // quand ils existeront, l'UI basculera via ces accesseurs.
        public static int Coins { get { return PlayerPrefs.GetInt("pnd_coins", 0); } }

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            PlayerPrefs.SetInt("pnd_coins", Coins + amount);
            PlayerPrefs.Save();
        }

        public static bool SpendCoins(int amount)
        {
            if (amount < 0 || Coins < amount) return false;
            PlayerPrefs.SetInt("pnd_coins", Coins - amount);
            PlayerPrefs.Save();
            return true;
        }

        // Améliorations de bonus (boutique). TODO-INTEGRATION gameplay :
        // PowerUpManager doit lire UiIntegration.UpgradeLevel(id) pour
        // appliquer +15 % de durée par niveau (ids : "magnet", "shield",
        // "boots", "score_x2").
        public const int MaxUpgradeLevel = 5;

        public static int UpgradeLevel(string id)
        {
            return Mathf.Clamp(PlayerPrefs.GetInt("pnd_upgrade_" + id, 0), 0, MaxUpgradeLevel);
        }

        public static void SetUpgradeLevel(string id, int level)
        {
            PlayerPrefs.SetInt("pnd_upgrade_" + id, Mathf.Clamp(level, 0, MaxUpgradeLevel));
            PlayerPrefs.Save();
        }

        /// <summary>Prix en étoiles pour passer au niveau suivant (niveau actuel 0..4).</summary>
        public static int UpgradeCost(int currentLevel)
        {
            // Grille 3.1 : 300 -> 2 500 étoiles (alignée héros/tenues).
            int[] costs = { 300, 600, 1000, 1600, 2500 };
            return costs[Mathf.Clamp(currentLevel, 0, costs.Length - 1)];
        }

        // Accessoires / skins à clé texte (Santa + accessoires boutique).
        // TODO-INTEGRATION personnages : attacher l'accessoire équipé au
        // modèle 3D (id "acc_…") et le skin Santa au HeroFactory.
        public static bool IsStringItemOwned(string key)
        {
            return !string.IsNullOrEmpty(key) && PlayerPrefs.GetInt("pnd_item_owned_" + key, 0) == 1;
        }

        public static void MarkStringItemOwned(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            PlayerPrefs.SetInt("pnd_item_owned_" + key, 1);
            PlayerPrefs.Save();
        }

        public static string EquippedStringItem(string slot)
        {
            return PlayerPrefs.GetString("pnd_equipped_item_" + slot, string.Empty);
        }

        public static void SetEquippedStringItem(string slot, string key)
        {
            PlayerPrefs.SetString("pnd_equipped_item_" + slot, key ?? string.Empty);
            PlayerPrefs.Save();
        }
    }
}
