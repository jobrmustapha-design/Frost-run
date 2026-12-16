using System.Collections.Generic;

namespace PereNoelDash
{
    /// <summary>
    /// Adaptateur CharacterManager -> ICharacterRosterProvider (agent UI).
    /// Branchement coordinateur, une ligne après création des managers :
    ///   UiIntegration.Characters = new CharacterRosterAdapter(characters);
    /// Dès lors l'UI lit possession/sélection/prix réels (plus de repli
    /// PlayerPrefs) et ses boutons appellent TryPreview/TrySelect/TryUnlock.
    /// TryUnlock débite en étoiles (prix affiché par l'UI) ; le prix
    /// alternatif en cadeaux reste disponible via
    /// CharacterManager.TryUnlock(id, UnlockCurrency.Gifts).
    /// </summary>
    public class CharacterRosterAdapter : ICharacterRosterProvider
    {
        private readonly CharacterManager _characters;

        public CharacterRosterAdapter(CharacterManager characters)
        {
            _characters = characters;
        }

        public string SelectedId
        {
            get
            {
                // P1 icônes : sans manager, ne pas affirmer "niko"
                // (icône/nom du mauvais héros sur accueil/profil) ;
                // chaîne vide -> UiIntegration retombe sur la sélection
                // persistée PlayerPrefs.
                return _characters != null
                    ? CharacterCatalog.IdString(_characters.SelectedCharacter)
                    : string.Empty;
            }
        }

        public IReadOnlyList<UiCharacterInfo> GetCharacters()
        {
            List<UiCharacterInfo> list = new List<UiCharacterInfo>(CharacterCatalog.Count);
            if (_characters == null) return list;
            CharacterDefinition[] defs = _characters.AllCharacters;
            for (int i = 0; i < defs.Length; i++)
            {
                CharacterDefinition def = defs[i];
                list.Add(new UiCharacterInfo
                {
                    Id = CharacterCatalog.IdString(def.Id),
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
                    // Prix effectifs (surcharge OWNER incluse) : affichés
                    // == débités par CharacterManager.TryUnlock.
                    PriceStars = def.UnlockCost(UnlockCurrency.Stars),
                    PriceGifts = def.UnlockCost(UnlockCurrency.Gifts),
                    RarityFr = def.RarityFr,
                    RarityEn = def.RarityEn,
                    RequiresSubscription = def.RequiresSubscription,
                    IsOwned = _characters.IsUnlocked(def.Id),
                    IsSelected = _characters.IsSelected(def.Id),
                    Speed01 = def.SpeedStat,
                    Jump01 = def.JumpStat,
                    Power01 = def.PowerStat,
                    PrimaryColor = def.PrimaryColor,
                    SecondaryColor = def.SecondaryColor,
                    AccentColor = def.AccentColor
                });
            }
            return list;
        }

        public bool TryPreview(string id)
        {
            CharacterId character;
            if (_characters == null || !CharacterCatalog.TryParseId(id, out character))
                return false;
            _characters.PreviewCharacter(character);
            return true;
        }

        public bool TrySelect(string id)
        {
            CharacterId character;
            if (_characters == null || !CharacterCatalog.TryParseId(id, out character))
                return false;
            return _characters.TrySelectCharacter(character);
        }

        public bool TryUnlock(string id)
        {
            CharacterId character;
            if (_characters == null || !CharacterCatalog.TryParseId(id, out character))
                return false;
            return _characters.TryUnlock(character, UnlockCurrency.Stars);
        }

        /// <summary>Déblocage alternatif en cadeaux (proposition boutique
        /// quand les étoiles manquent mais que les cadeaux suffisent).</summary>
        public bool TryUnlockWithGifts(string id)
        {
            CharacterId character;
            if (_characters == null || !CharacterCatalog.TryParseId(id, out character))
                return false;
            return _characters.TryUnlock(character, UnlockCurrency.Gifts);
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
                case CharacterPower.StarDash: return "★";
                case CharacterPower.CometShield: return "◉";
                default: return "★";
            }
        }
    }
}
