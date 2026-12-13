using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Sélection, déblocage, instanciation et phrases des 5 personnages
    /// FROST RUN (Niko, Santa, Zia, Kai, Amira — voir CharacterCatalog).
    ///
    /// API POUR L'UI DE SÉLECTION (panneaux diagonaux) :
    ///   CharacterDefinition[] defs = characters.AllCharacters;   // ordre panneaux
    ///   bool owned = characters.IsUnlocked(def.Id);
    ///   int price = characters.UnlockCost(def.Id, UnlockCurrency.Stars);
    ///   bool ok = characters.TryUnlock(def.Id, UnlockCurrency.Stars); // achète + sélectionne
    ///   bool ok2 = characters.TrySelectCharacter(def.Id);              // false si verrouillé
    ///   characters.PreviewCharacter(def.Id);  // modèle tournant, même verrouillé
    ///   characters.EndPreview();              // revient au personnage sélectionné
    ///   events : OnCharacterChanged(CharacterId), OnCharacterUnlocked(CharacterId)
    ///
    /// API POUR LE GAMEPLAY :
    ///   CharacterPowerModifiers mods = characters.CurrentModifiers;
    ///   // vitesse/saut/score/aimant/grappin/double saut/sprint/cadeau mystère
    ///   bool fired = characters.TryActivatePower(); // pont via API publiques actuelles
    ///   float charge = characters.PowerCharge01;    // jauge HUD 0..1
    ///
    /// COMPATIBILITÉ LEGACY : SelectedHero / SelectHero(HeroId,...) /
    /// OnHeroChanged sont conservés pour GameManager/UIManager actuels.
    /// Santa n'existe pas dans HeroId : SelectedHero vaut alors HeroId.Niko
    /// (même circuit glace) et SelectHero(HeroId.Niko) ne désélectionne PAS
    /// Santa (sinon GameManager.StartRun écraserait le modèle au départ) —
    /// pour revenir à Niko, appeler TrySelectCharacter(CharacterId.Niko).
    ///
    /// PERSISTANCE sans modifier SaveManager (hors périmètre) :
    /// SaveData.SelectedHero (clampé 0..3) + EquippedSkins[4] portent les
    /// 4 héros legacy ; Santa et les déblocages sont encodés dans
    /// SaveData.OwnedSkins avec des clés préfixées "frost:" qui ne
    /// collisionnent pas avec les clés skins "hero:skin" d'EconomyManager.
    /// Migration future conseillée : ajouter SelectedCharacter (int) et
    /// UnlockedCharacters (List&lt;int&gt;) à SaveData, puis relire ces clés.
    /// </summary>
    public class CharacterManager : MonoBehaviour
    {
        // ---------- état ----------
        public CharacterId SelectedCharacter { get; private set; }
        /// <summary>Équivalent legacy (Santa -> Niko). Voir résumé de classe.</summary>
        public HeroId SelectedHero { get { return CharacterCatalog.ToLegacyHero(SelectedCharacter); } }
        public int SelectedSkin { get; private set; }
        public string Language = "fr"; // "fr" ou "en", réglé par le bootstrap/UI
        public GameObject CurrentModel { get; private set; }
        public HeroAnimator Animator { get; private set; }
        /// <summary>Personnage en aperçu sélection (-1 = aucun, modèle = sélectionné).</summary>
        public int PreviewCharacterId { get; private set; }

        public CharacterDefinition CurrentDefinition
        {
            get { return CharacterCatalog.Get(SelectedCharacter); }
        }

        /// <summary>Modificateurs gameplay du personnage sélectionné.</summary>
        public CharacterPowerModifiers CurrentModifiers
        {
            get { return CurrentDefinition.Modifiers; }
        }

        /// <summary>Les 5 définitions dans l'ordre des panneaux de sélection.</summary>
        public CharacterDefinition[] AllCharacters { get { return CharacterCatalog.All; } }

        /// <summary>Jauge de pouvoir 0..1 pour le HUD (pont TryActivatePower).</summary>
        public float PowerCharge01 { get { return _powerCharge; } }
        public bool IsPowerReady
        {
            get { return _powerCharge >= 1f && _powerCooldownRemaining <= 0f; }
        }
        public float PowerCooldownRemaining { get { return _powerCooldownRemaining; } }

        public event Action<HeroId> OnHeroChanged;               // legacy
        public event Action<CharacterId> OnCharacterChanged;
        public event Action<CharacterId> OnCharacterUnlocked;

        private const float PhraseCooldownSeconds = 5f;
        private const string KeyPrefix = "frost:";
        private float _lastPhraseTime = -10f;
        private int _giftsThisRun;
        private bool _eventsWired;
        private GameManager _wiredManager;
        private float _powerCharge;
        private float _powerCooldownRemaining;

        private GameManager GM { get { return GameManager.Instance; } }
        private bool French
        {
            get { return GM != null ? GM.Language != "en" : Language != "en"; }
        }

        private void Awake()
        {
            PreviewCharacterId = -1;
            RestoreSelection();
        }

        private void Start()
        {
            if (CurrentModel == null) RefreshModel();
            TryWireEvents();
        }

        private void Update()
        {
            if (!_eventsWired) TryWireEvents();
            EnsureModelParentedToPlayer();
            if (_powerCooldownRemaining > 0f)
                _powerCooldownRemaining = Mathf.Max(0f, _powerCooldownRemaining - Time.deltaTime);
        }

        private void OnDestroy()
        {
            if (_eventsWired && _wiredManager != null)
            {
                _wiredManager.OnRunStarted -= HandleRunStarted;
                _wiredManager.OnCollect -= HandleCollect;
                _wiredManager.OnNearMiss -= HandleNearMiss;
                _wiredManager.OnCrash -= HandleCrash;
                _wiredManager.OnGameOver -= HandleGameOver;
                _wiredManager.OnStateChanged -= HandleStateChanged;
            }
            _eventsWired = false;
        }

        private void TryWireEvents()
        {
            if (_eventsWired || GM == null) return;
            _wiredManager = GM;
            GM.OnRunStarted += HandleRunStarted;
            GM.OnCollect += HandleCollect;
            GM.OnNearMiss += HandleNearMiss;
            GM.OnCrash += HandleCrash;
            GM.OnGameOver += HandleGameOver;
            GM.OnStateChanged += HandleStateChanged;
            _eventsWired = true;
        }

        // ================= catalogue / déblocage =================

        public CharacterDefinition GetDefinition(CharacterId id)
        {
            return CharacterCatalog.Get(id);
        }

        public CharacterPowerModifiers GetModifiers(CharacterId id)
        {
            return CharacterCatalog.Get(id).Modifiers;
        }

        /// <summary>True si le personnage est jouable (gratuit ou acheté).</summary>
        public bool IsUnlocked(CharacterId id)
        {
            if (!CharacterCatalog.IsValid(id)) return false;
            if (CharacterCatalog.Get(id).IsFree) return true;
            return SaveManager.Data.OwnedSkins.Contains(UnlockKey(id));
        }

        public bool IsSelected(CharacterId id)
        {
            return SelectedCharacter == id;
        }

        public int UnlockCost(CharacterId id, UnlockCurrency currency)
        {
            return CharacterCatalog.Get(id).UnlockCost(currency);
        }

        public bool CanAfford(CharacterId id, UnlockCurrency currency)
        {
            int cost = UnlockCost(id, currency);
            if (cost <= 0) return true;
            EconomyManager economy = EconomyManager.Instance;
            return currency == UnlockCurrency.Gifts
                ? economy.Gifts >= cost
                : economy.Stars >= cost;
        }

        /// <summary>
        /// Achète le personnage en étoiles ou en cadeaux/pièces, le persiste
        /// et (par défaut) le sélectionne avec son animation signature.
        /// False sans rien changer si déjà possédé ou solde insuffisant.
        /// </summary>
        public bool TryUnlock(CharacterId id, UnlockCurrency currency, bool selectAfter = true)
        {
            if (!CharacterCatalog.IsValid(id) || IsUnlocked(id)) return false;
            int cost = UnlockCost(id, currency);
            EconomyManager economy = EconomyManager.Instance;
            bool paid = currency == UnlockCurrency.Gifts
                ? economy.SpendGifts(cost)
                : economy.SpendStars(cost);
            if (!paid) return false;

            SaveManager.Data.OwnedSkins.Add(UnlockKey(id));
            SaveManager.Save();
            Debug.Log("[CharacterManager] Personnage débloqué : " + id
                + " (" + cost + " " + (currency == UnlockCurrency.Gifts ? "cadeaux" : "étoiles") + ").");
            if (OnCharacterUnlocked != null) OnCharacterUnlocked.Invoke(id);
            if (selectAfter) TrySelectCharacter(id);
            return true;
        }

        /// <summary>Déblocage gratuit (récompense mission/événement, debug).</summary>
        public bool GrantCharacter(CharacterId id, bool selectAfter = false)
        {
            if (!CharacterCatalog.IsValid(id) || IsUnlocked(id)) return false;
            SaveManager.Data.OwnedSkins.Add(UnlockKey(id));
            SaveManager.Save();
            if (OnCharacterUnlocked != null) OnCharacterUnlocked.Invoke(id);
            if (selectAfter) TrySelectCharacter(id);
            return true;
        }

        // ================= sélection =================

        /// <summary>
        /// Sélectionne un personnage débloqué, persiste le choix, recrée le
        /// modèle et joue la présentation/signature en menu.
        /// skinIndex &lt; 0 = skin équipé mémorisé pour ce personnage.
        /// False (sans rien changer) si le personnage est verrouillé :
        /// l'UI doit alors proposer TryUnlock ou PreviewCharacter.
        /// </summary>
        public bool TrySelectCharacter(CharacterId id, int skinIndex = -1, bool celebrate = true)
        {
            if (!CharacterCatalog.IsValid(id) || !IsUnlocked(id)) return false;
            int skin = skinIndex >= 0 ? skinIndex : EquippedSkinFor(id);
            bool changed = id != SelectedCharacter || skin != SelectedSkin
                || PreviewCharacterId >= 0;
            SelectedCharacter = id;
            SelectedSkin = Mathf.Max(0, skin);
            PreviewCharacterId = -1;
            PersistSelection();

            if (GM != null && GM.Player != null) GM.Player.SetHero(SelectedHero);
            if (changed || CurrentModel == null) RefreshModel();

            if (celebrate && GM != null)
            {
                if (GM.State == GameState.CharacterSelect)
                {
                    if (Animator != null) Animator.PlayPresent();
                    Speak(SignaturePhrase(id), true);
                }
                else if (GM.State == GameState.Home)
                {
                    if (Animator != null) Animator.PlaySignature();
                    Speak(SignaturePhrase(id), true);
                }
            }

            if (changed)
            {
                if (OnCharacterChanged != null) OnCharacterChanged.Invoke(id);
                if (OnHeroChanged != null) OnHeroChanged.Invoke(SelectedHero);
            }
            return true;
        }

        /// <summary>Variante sans retour pour les branchements simples (ignore si verrouillé).</summary>
        public void SelectCharacter(CharacterId id, int skinIndex = -1, bool celebrate = true)
        {
            TrySelectCharacter(id, skinIndex, celebrate);
        }

        /// <summary>
        /// Aperçu sélection : affiche le modèle (même verrouillé) en rotation
        /// de présentation sans changer la sélection ni la sauvegarde.
        /// </summary>
        public void PreviewCharacter(CharacterId id, int skinIndex = -1)
        {
            if (!CharacterCatalog.IsValid(id)) return;
            PreviewCharacterId = (int)id;
            _previewSkin = skinIndex >= 0 ? skinIndex : EquippedSkinFor(id);
            RefreshModel();
            if (Animator != null) Animator.PlayPresent();
            Speak(SignaturePhrase(id), true);
        }

        private int _previewSkin;

        /// <summary>Quitte l'aperçu et réaffiche le personnage sélectionné.</summary>
        public void EndPreview()
        {
            if (PreviewCharacterId < 0) return;
            PreviewCharacterId = -1;
            RefreshModel();
            if (Animator != null) Animator.PlayIdle();
        }

        /// <summary>
        /// Sélection legacy. Garde Santa : HeroId.Niko est le proxy legacy
        /// de Santa, donc cet appel (GameManager.Initialize/StartRun, ancienne
        /// UI) ne doit pas écraser Santa. Voir résumé de classe.
        /// </summary>
        public void SelectHero(HeroId hero, int skinIndex, bool celebrate = true)
        {
            if (SelectedCharacter == CharacterId.Santa && hero == HeroId.Niko)
            {
                // Synchronisation proxy uniquement : modèle Santa conservé.
                if (GM != null && GM.Player != null) GM.Player.SetHero(HeroId.Niko);
                if (CurrentModel == null) RefreshModel();
                return;
            }
            CharacterId id = CharacterCatalog.FromLegacyHero(hero);
            // L'ancien flux pouvait sélectionner un héros « Bientôt » : on
            // respecte l'appel (modèle + gameplay) même s'il n'est pas encore
            // débloqué via la boutique, sans le marquer comme acheté.
            bool changed = id != SelectedCharacter || skinIndex != SelectedSkin
                || PreviewCharacterId >= 0;
            SelectedCharacter = id;
            SelectedSkin = Mathf.Max(0, skinIndex);
            PreviewCharacterId = -1;
            if (IsUnlocked(id)) PersistSelection();

            if (GM != null && GM.Player != null) GM.Player.SetHero(hero);
            if (changed || CurrentModel == null) RefreshModel();

            if (celebrate && GM != null &&
                (GM.State == GameState.CharacterSelect || GM.State == GameState.Home))
            {
                if (Animator != null) Animator.PlaySignature();
                Speak(SignaturePhrase(id), true);
            }
            if (changed)
            {
                if (OnCharacterChanged != null) OnCharacterChanged.Invoke(id);
                if (OnHeroChanged != null) OnHeroChanged.Invoke(hero);
            }
        }

        public void SetSkin(int skinIndex)
        {
            CharacterId shown = PreviewCharacterId >= 0
                ? (CharacterId)PreviewCharacterId : SelectedCharacter;
            if (PreviewCharacterId >= 0)
            {
                _previewSkin = Mathf.Max(0, skinIndex);
                RefreshModel();
                if (Animator != null) Animator.PlayPresent();
                return;
            }
            TrySelectCharacter(shown, skinIndex, false);
        }

        /// <summary>Skin équipé mémorisé pour un personnage (0 par défaut).</summary>
        public int EquippedSkinFor(CharacterId id)
        {
            if (CharacterCatalog.HasLegacyHero(id))
            {
                int[] skins = SaveManager.Data.EquippedSkins;
                int index = (int)id;
                if (skins != null && index < skins.Length)
                    return Mathf.Max(0, skins[index]);
                return 0;
            }
            // Santa : clé "frost:skin:4:<skin>" dans OwnedSkins.
            string prefix = KeyPrefix + "skin:" + (int)id + ":";
            List<string> owned = SaveManager.Data.OwnedSkins;
            for (int i = 0; i < owned.Count; i++)
            {
                if (owned[i] != null && owned[i].StartsWith(prefix))
                {
                    int skin;
                    if (int.TryParse(owned[i].Substring(prefix.Length), out skin))
                        return Mathf.Max(0, skin);
                }
            }
            return 0;
        }

        /// <summary>(Re)crée le modèle affiché (sélectionné ou aperçu) sous le joueur.</summary>
        public void RefreshModel()
        {
            if (CurrentModel != null)
            {
                Destroy(CurrentModel);
                CurrentModel = null;
                Animator = null;
            }

            CharacterId shown = PreviewCharacterId >= 0
                ? (CharacterId)PreviewCharacterId : SelectedCharacter;
            int skin = PreviewCharacterId >= 0 ? _previewSkin : SelectedSkin;
            CurrentModel = HeroFactory.Create(shown, skin);
            if (CurrentModel == null) return;
            CurrentModel.name = "Hero_" + shown + "_" + skin;

            Animator = CurrentModel.GetComponent<HeroAnimator>();
            if (Animator == null) Animator = CurrentModel.GetComponentInChildren<HeroAnimator>(true);
            if (Animator != null) Animator.SetCharacter(shown);

            Transform parent = PlayerTransform();
            CurrentModel.transform.SetParent(parent, false);
            CurrentModel.transform.localPosition = Vector3.zero;
            CurrentModel.transform.localRotation = Quaternion.identity;
            CurrentModel.transform.localScale = Vector3.one;

            if (GM != null && GM.Player != null)
            {
                GM.Player.SetHero(SelectedHero);
                GM.Player.SetAnimator(Animator);
            }
            else if (Animator != null)
            {
                Animator.PlayIdle();
            }
        }

        private Transform PlayerTransform()
        {
            if (GM != null && GM.Player != null) return GM.Player.transform;
            return transform; // repli : le modèle suit ce manager en attendant le joueur
        }

        private void EnsureModelParentedToPlayer()
        {
            if (CurrentModel == null || GM == null || GM.Player == null) return;
            if (CurrentModel.transform.parent == GM.Player.transform) return;
            CurrentModel.transform.SetParent(GM.Player.transform, false);
            CurrentModel.transform.localPosition = Vector3.zero;
            CurrentModel.transform.localRotation = Quaternion.identity;
            GM.Player.SetHero(SelectedHero);
            GM.Player.SetAnimator(Animator);
        }

        public void PlayIdle()
        {
            if (Animator != null) Animator.PlayIdle();
        }

        public void Celebrate()
        {
            if (Animator != null) Animator.PlayVictory();
        }

        // ================= pouvoir (pont gameplay) =================

        /// <summary>Ajoute de la charge de pouvoir (collectes, frôlements).</summary>
        public void AddPowerCharge(float amount)
        {
            if (_powerCooldownRemaining > 0f) return;
            _powerCharge = Mathf.Clamp01(_powerCharge + amount);
        }

        /// <summary>
        /// Déclenche le pouvoir du personnage via les API publiques actuelles
        /// (PlayerController.ApplyPowerUp, TrackManager.CollectAllVisible,
        /// GameManager.ApplyNeonBoost, EconomyManager). C'est un PONT en
        /// attendant que PlayerController lise CurrentModifiers directement
        /// (double saut de Kai et invincibilité sprint d'Amira exigent son
        /// branchement : voir rapport d'intégration). Ne pas appeler en plus
        /// de PlayerController.TryActivateAbility pour le même pouvoir.
        /// </summary>
        public bool TryActivatePower()
        {
            if (GM == null || GM.State != GameState.Playing || !IsPowerReady)
                return false;
            CharacterDefinition def = CurrentDefinition;
            CharacterPowerModifiers mods = def.Modifiers;
            _powerCharge = 0f;
            _powerCooldownRemaining = mods.AbilityCooldown;

            switch (def.Power)
            {
                case CharacterPower.IceShield:
                    if (GM.Player != null) GM.Player.ApplyPowerUp(PowerUpType.Shield);
                    if (Animator != null) Animator.PlayShieldPulse();
                    break;
                case CharacterPower.MagneticPull:
                    if (GM.Player != null) GM.Player.ApplyPowerUp(PowerUpType.Magnet);
                    if (Animator != null) Animator.PlayCollect();
                    break;
                case CharacterPower.Grapple:
                    if (GM.Track != null) GM.Track.CollectAllVisible();
                    if (Animator != null) Animator.PlayCollect();
                    break;
                case CharacterPower.GoldenSprint:
                    // Pont : boost de vitesse + score x2. L'invincibilité
                    // traversée d'obstacles vient de mods.SprintInvincible,
                    // à brancher dans PlayerController/TrackManager.
                    GM.ApplyNeonBoost();
                    if (GM.Player != null) GM.Player.ApplyPowerUp(PowerUpType.ScoreX2);
                    if (Animator != null) Animator.PlayFastRun();
                    break;
                case CharacterPower.MysteryGift:
                    if (GM.Player != null) GM.Player.ApplyPowerUp(PowerUpType.Magnet);
                    EconomyManager.Instance.AddGifts(Mathf.Max(1, mods.MysteryGiftValue));
                    if (Animator != null) Animator.PlayCollect();
                    Speak(French ? "Cadeau mystère, ho ho ho !" : "Mystery gift, ho ho ho!", true);
                    break;
            }
            return true;
        }

        // ================= phrases =================

        /// <summary>Phrase signature (sélection/victoire) dans la langue courante.</summary>
        public string SignaturePhrase(CharacterId id)
        {
            CharacterDefinition def = CharacterCatalog.Get(id);
            return French ? def.SignatureFr : def.SignatureEn;
        }

        /// <summary>Phrase contextuelle : 0 signature, 1 frôlement, 2 collecte, 3 crash, 4 victoire.</summary>
        public string PhraseFor(CharacterId id, int index)
        {
            CharacterDefinition def = CharacterCatalog.Get(id);
            string[] phrases = French ? def.PhrasesFr : def.PhrasesEn;
            if (phrases == null || phrases.Length == 0) return null;
            return phrases[Mathf.Clamp(index, 0, phrases.Length - 1)];
        }

        private string Phrase(int index)
        {
            return PhraseFor(SelectedCharacter, index);
        }

        private void Speak(string text, bool force = false)
        {
            if (string.IsNullOrEmpty(text) || GM == null) return;
            if (!force && Time.unscaledTime - _lastPhraseTime < PhraseCooldownSeconds) return;
            _lastPhraseTime = Time.unscaledTime;
            GM.EmitPhrase(text);
        }

        // ================= persistance =================

        private static string UnlockKey(CharacterId id)
        {
            return KeyPrefix + "unlock:" + (int)id;
        }

        private void RestoreSelection()
        {
            SaveData data = SaveManager.Data;
            CharacterId restored = CharacterId.Niko;

            // 1) Sélection 5 personnages (clé frost:selected:<id>).
            string prefix = KeyPrefix + "selected:";
            for (int i = 0; i < data.OwnedSkins.Count; i++)
            {
                string key = data.OwnedSkins[i];
                if (key != null && key.StartsWith(prefix))
                {
                    int value;
                    if (int.TryParse(key.Substring(prefix.Length), out value)
                        && CharacterCatalog.IsValid((CharacterId)value))
                        restored = (CharacterId)value;
                }
            }
            // 2) Repli legacy si aucune clé frost (ancienne sauvegarde).
            if (restored == CharacterId.Niko && !HasSelectedKey(data))
            {
                int legacy = Mathf.Clamp(data.SelectedHero, 0, 3);
                restored = CharacterCatalog.FromLegacyHero((HeroId)legacy);
            }
            // 3) Un personnage verrouillé ne peut pas être restauré.
            if (!IsUnlocked(restored)) restored = CharacterId.Niko;

            SelectedCharacter = restored;
            SelectedSkin = EquippedSkinFor(restored);
        }

        private static bool HasSelectedKey(SaveData data)
        {
            string prefix = KeyPrefix + "selected:";
            for (int i = 0; i < data.OwnedSkins.Count; i++)
                if (data.OwnedSkins[i] != null && data.OwnedSkins[i].StartsWith(prefix))
                    return true;
            return false;
        }

        private void PersistSelection()
        {
            SaveData data = SaveManager.Data;
            // Legacy : Santa emprunte l'emplacement Niko (clamp 0..3).
            data.SelectedHero = (int)SelectedHero;
            if (CharacterCatalog.HasLegacyHero(SelectedCharacter)
                && data.EquippedSkins != null
                && (int)SelectedCharacter < data.EquippedSkins.Length)
            {
                data.EquippedSkins[(int)SelectedCharacter] = SelectedSkin;
            }
            // Clés frost : sélection exacte + skin Santa.
            RemoveKeysWithPrefix(data, KeyPrefix + "selected:");
            data.OwnedSkins.Add(KeyPrefix + "selected:" + (int)SelectedCharacter);
            if (!CharacterCatalog.HasLegacyHero(SelectedCharacter))
            {
                RemoveKeysWithPrefix(data, KeyPrefix + "skin:" + (int)SelectedCharacter + ":");
                data.OwnedSkins.Add(KeyPrefix + "skin:" + (int)SelectedCharacter + ":" + SelectedSkin);
            }
            SaveManager.Save();
        }

        private static void RemoveKeysWithPrefix(SaveData data, string prefix)
        {
            for (int i = data.OwnedSkins.Count - 1; i >= 0; i--)
            {
                if (data.OwnedSkins[i] != null && data.OwnedSkins[i].StartsWith(prefix))
                    data.OwnedSkins.RemoveAt(i);
            }
        }

        // ================= réactions gameplay =================

        private void HandleRunStarted(HeroId hero)
        {
            _giftsThisRun = 0;
            _powerCharge = 0f;
            _powerCooldownRemaining = 0f;
            PreviewCharacterId = -1;
            Speak(SignaturePhrase(SelectedCharacter), true);
        }

        private void HandleCollect(CollectibleType type, PowerUpType powerUp)
        {
            switch (type)
            {
                case CollectibleType.GoldenGift:
                    AddPowerCharge(0.25f);
                    if (Animator != null) Animator.PlayCollect();
                    Speak(Phrase(2), true);
                    break;
                case CollectibleType.Star:
                    AddPowerCharge(0.10f);
                    if (Animator != null) Animator.PlayCollectBurst();
                    break;
                case CollectibleType.Gift:
                    AddPowerCharge(0.06f);
                    _giftsThisRun++;
                    if (_giftsThisRun % 12 == 0)
                    {
                        if (Animator != null) Animator.PlayCollect();
                        Speak(Phrase(2));
                    }
                    break;
                case CollectibleType.PowerUp:
                    AddPowerCharge(0.15f);
                    if (Animator != null) Animator.PlayCollectBurst();
                    break;
            }
        }

        private void HandleNearMiss()
        {
            AddPowerCharge(0.08f);
            if (Animator != null) Animator.PlayFear(0.55f);
            Speak(Phrase(1));
        }

        private void HandleCrash(string cause)
        {
            Speak(Phrase(3), true);
        }

        private void HandleGameOver(int score, bool newRecord)
        {
            if (newRecord)
            {
                Speak(Phrase(4), true);
                if (Animator != null) Animator.PlayVictory();
            }
        }

        private void HandleStateChanged(GameState previous, GameState next)
        {
            switch (next)
            {
                case GameState.CharacterSelect:
                    if (Animator != null) Animator.PlayPresent();
                    break;
                case GameState.Home:
                case GameState.Shop:
                case GameState.Missions:
                case GameState.Settings:
                case GameState.Help:
                    EndPreview();
                    PlayIdle();
                    break;
            }
        }
    }
}
