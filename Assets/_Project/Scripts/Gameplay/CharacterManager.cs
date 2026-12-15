using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Sélection, déblocage, instanciation et phrases des 7 personnages
    /// ELARUSH (Elaphe, Arsalan, Niko, Santa, Zia, Kai, Amira — voir
    /// CharacterCatalog). Elaphe/Arsalan (MYTHIQUES) : abonnement actif
    /// obligatoire, jamais achetables en étoiles/cadeaux, reverrouillés
    /// à l'expiration Club/Pass (Lifetime = définitif).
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
    /// Santa/Elaphe/Arsalan n'existent pas dans HeroId : SelectedHero vaut
    /// leur proxy (Niko/Amira/Niko) et SelectHero(proxy) ne les
    /// désélectionne PAS tant qu'ils sont débloqués (sinon
    /// GameManager.Initialize/StartRun écraserait le modèle) — pour
    /// revenir à un héros legacy, appeler TrySelectCharacter. Si le
    /// droit d'abonnement a expiré, SelectHero(proxy) et le départ de
    /// course replient au contraire sur Niko : jamais de course avec un
    /// héros MYTHIQUE sans droit actif.
    ///
    /// PERSISTANCE sans modifier SaveManager (hors périmètre) :
    /// SaveData.SelectedHero (clampé 0..3) + EquippedSkins[4] portent les
    /// 4 héros legacy ; Santa/Elaphe/Arsalan et les déblocages sont
    /// encodés dans SaveData.OwnedSkins avec des clés préfixées "frost:"
    /// qui ne collisionnent pas avec les clés skins "hero:skin"
    /// d'EconomyManager. La sélection d'un MYTHIQUE est persistée
    /// (frost:selected:5/6) mais son DÉBLOCAGE ne l'est jamais : seule
    /// la sélection survit, le droit est relu à chaque restauration.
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

        /// <summary>Les 7 définitions dans l'ordre d'affichage (vedettes d'abord).</summary>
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

        private const string KeyPrefix = "frost:";
        private int _giftsThisRun;
        private bool _eventsWired;
        private GameManager _wiredManager;
        private float _powerCharge;
        private float _powerCooldownRemaining;
        // Suivi d'activation du pouvoir legacy (proxy) pour l'effet
        // compagnon MYTHIQUE : charge pleine -> cooldown = activation.
        private float _prevAbilityCharge;
        private float _prevAbilityCooldown;
        private float _entitlementCheckTimer;

        private GameManager GM { get { return GameManager.Instance; } }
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
            TickMythicCompanionPower();
            // Droit d'abonnement relu en continu hors course : une
            // expiration (Club/Pass) reverrouille Elaphe/Arsalan et
            // replie la sélection sur Niko sans attendre un redémarrage.
            // En course on ne yank pas le héros : le contrôle a lieu à
            // la sélection et au départ (HandleRunStarted).
            _entitlementCheckTimer -= Time.deltaTime;
            if (_entitlementCheckTimer <= 0f)
            {
                _entitlementCheckTimer = 1f;
                bool inRun = GM != null && (GM.State == GameState.Playing
                    || GM.State == GameState.Countdown);
                if (!inRun) EnforceSelectionEntitlement();
            }
        }

        /// <summary>Si le héros sélectionné n'est plus débloqué
        /// (abonnement expiré), repli immédiat sur Niko (gratuit).
        /// L'aperçu d'un héros verrouillé reste possible.</summary>
        public void EnforceSelectionEntitlement()
        {
            if (SelectedCharacter == CharacterId.Niko) return;
            if (IsUnlocked(SelectedCharacter)) return;
            Debug.Log("[CharacterManager] Droit expiré pour "
                + SelectedCharacter + " : sélection repliée sur Niko.");
            TrySelectCharacter(CharacterId.Niko, -1, false);
        }

        /// <summary>
        /// Effet compagnon des pouvoirs MYTHIQUES, branché sur la vraie
        /// activation PlayerController (proxy legacy) : quand la jauge
        /// pleine se vide et le cooldown démarre en course, Elaphe reçoit
        /// l'aimant (power-up Magnet) en plus de son dash-sprint, et
        /// Arsalan une 2e source de bouclier (power-up IceShield) en plus
        /// du bouclier de capacité — ConsumeShield ne consommant qu'une
        /// source par choc, ce sont 2 charges réelles.
        /// </summary>
        private void TickMythicCompanionPower()
        {
            if (GM == null || GM.Player == null || GM.State != GameState.Playing)
            {
                _prevAbilityCharge = 0f;
                _prevAbilityCooldown = 0f;
                return;
            }
            float charge = GM.Player.AbilityCharge;
            float cooldown = GM.Player.AbilityCooldownRemaining;
            bool justActivated = _prevAbilityCharge >= 0.999f
                && _prevAbilityCooldown <= 0f
                && cooldown > 0f && charge < _prevAbilityCharge;
            _prevAbilityCharge = charge;
            _prevAbilityCooldown = cooldown;
            if (!justActivated) return;
            if (SelectedCharacter == CharacterId.Elaphe)
            {
                GM.Player.ApplyPowerUp(PowerUpType.Magnet);
                if (Animator != null) Animator.PlayCollectBurst();
            }
            else if (SelectedCharacter == CharacterId.Arsalan)
            {
                GM.Player.ApplyPowerUp(PowerUpType.Shield);
                if (Animator != null) Animator.PlayShieldPulse();
            }
        }

        private void OnDestroy()
        {
            if (_eventsWired && _wiredManager != null)
            {
                _wiredManager.OnRunStarted -= HandleRunStarted;
                _wiredManager.OnCollect -= HandleCollect;
                _wiredManager.OnNearMiss -= HandleNearMiss;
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

        /// <summary>True si le personnage est jouable MAINTENANT.
        /// Héros MYTHIQUE (Elaphe/Arsalan) : uniquement si le droit
        /// d'abonnement est actif à cet instant — une clé de sauvegarde,
        /// un grant OWNER ou un ancien achat ne comptent JAMAIS, donc
        /// l'expiration Club/Pass reverrouille immédiatement (Lifetime
        /// et octroi OWNER TEST restent actifs, sans expiration).
        /// Autres héros : gratuit, acheté/gagné (clé persistée) ou accès
        /// temporaire Club/Pass/Lifetime lu en direct.</summary>
        public bool IsUnlocked(CharacterId id)
        {
            if (!CharacterCatalog.IsValid(id)) return false;
            if (CharacterCatalog.RequiresSubscription(id))
                return PremiumAccess.Entitlements.MythicHeroesUnlocked;
            if (CharacterCatalog.Get(id).IsFree) return true;
            if (PremiumAccess.Entitlements.AllCharactersUnlocked) return true;
            return SaveManager.Data.OwnedSkins.Contains(UnlockKey(id));
        }

        /// <summary>True si le héros exige un abonnement actif
        /// (badge UI / écran droits insuffisants).</summary>
        public bool RequiresSubscription(CharacterId id)
        {
            return CharacterCatalog.RequiresSubscription(id);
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
            // MYTHIQUE : jamais payable en monnaie de jeu, quel que
            // soit le solde (le prix affiché est une valeur catalogue).
            if (CharacterCatalog.RequiresSubscription(id)) return false;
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
            // MYTHIQUE : aucun débit, jamais. L'UI doit proposer les
            // offres d'abonnement (confirmation explicite, TEST étiqueté
            // tant que le billing store n'est pas branché).
            if (CharacterCatalog.RequiresSubscription(id)) return false;
            int cost = UnlockCost(id, currency);
            EconomyManager economy = EconomyManager.Instance;
            // Atomique + anti double-débit : débit et clé de possession
            // dans la même écriture ; un double tap voit IsUnlocked
            // dès le premier appel et ne redébite pas.
            bool paid = economy.ExecutePurchase(
                currency == UnlockCurrency.Gifts ? 0 : cost,
                currency == UnlockCurrency.Gifts ? cost : 0, 0,
                () =>
                {
                    if (!SaveManager.Data.OwnedSkins.Contains(UnlockKey(id)))
                        SaveManager.Data.OwnedSkins.Add(UnlockKey(id));
                    return true;
                });
            if (!paid) return false;
            Debug.Log("[CharacterManager] Personnage débloqué : " + id
                + " (" + cost + " " + (currency == UnlockCurrency.Gifts ? "cadeaux" : "étoiles") + ").");
            if (OnCharacterUnlocked != null) OnCharacterUnlocked.Invoke(id);
            if (selectAfter) TrySelectCharacter(id);
            return true;
        }

        /// <summary>Déblocage gratuit (récompense mission/événement, debug).
        /// Refusé pour les MYTHIQUES : seul un droit d'abonnement actif
        /// (ou l'octroi OWNER TEST Premium, qui est un droit) les ouvre,
        /// sinon une clé persistée survivrait à l'expiration.</summary>
        public bool GrantCharacter(CharacterId id, bool selectAfter = false)
        {
            if (!CharacterCatalog.IsValid(id) || IsUnlocked(id)) return false;
            if (CharacterCatalog.RequiresSubscription(id)) return false;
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
                }
                else if (GM.State == GameState.Home)
                {
                    if (Animator != null) Animator.PlaySignature();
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
        /// Sélection legacy. Garde proxy : Santa/Arsalan empruntent
        /// HeroId.Niko, Elaphe emprunte HeroId.Amira ; cet appel
        /// (GameManager.Initialize/StartRun, ancienne UI) ne doit pas
        /// écraser le héros non-legacy sélectionné TANT QU'IL EST
        /// DÉBLOQUÉ. Droit expiré (MYTHIQUE) : repli Niko, jamais de
        /// course sans abonnement actif. Voir résumé de classe.
        /// </summary>
        public void SelectHero(HeroId hero, int skinIndex, bool celebrate = true)
        {
            if (!CharacterCatalog.HasLegacyHero(SelectedCharacter)
                && hero == SelectedHero)
            {
                if (!IsUnlocked(SelectedCharacter))
                {
                    TrySelectCharacter(CharacterId.Niko, -1, false);
                    return;
                }
                // Synchronisation proxy uniquement : modèle conservé.
                if (GM != null && GM.Player != null) GM.Player.SetHero(hero);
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
            // Non-legacy (Santa/Elaphe/Arsalan) : clé "frost:skin:<id>:<skin>".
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
                    break;
                case CharacterPower.StarDash:
                    // Miroir du chemin réel (proxy Amira + compagnon) :
                    // boost de vitesse + aimant simultané.
                    GM.ApplyNeonBoost();
                    if (GM.Player != null) GM.Player.ApplyPowerUp(PowerUpType.Magnet);
                    if (Animator != null) Animator.PlayFastRun();
                    break;
                case CharacterPower.CometShield:
                    // Pont seul : une source bouclier. Le chemin réel
                    // (proxy Niko + compagnon) en donne deux.
                    if (GM.Player != null) GM.Player.ApplyPowerUp(PowerUpType.Shield);
                    if (Animator != null) Animator.PlayShieldPulse();
                    break;
            }
            return true;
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

            // 1) Sélection 7 personnages (clé frost:selected:<id>).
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
            // 3) Un personnage verrouillé ne peut pas être restauré :
            // MYTHIQUE sélectionné avant expiration Club/Pass -> Niko.
            // (PremiumAccess est lié avant la création du manager par
            // GameBootstrap ; Lifetime restaure Elaphe/Arsalan.)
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
            // Legacy : le proxy emprunte l'emplacement 0..3 (Santa/Arsalan
            // -> Niko, Elaphe -> Amira) ; l'id exact vit en clé frost:.
            data.SelectedHero = (int)SelectedHero;
            if (CharacterCatalog.HasLegacyHero(SelectedCharacter)
                && data.EquippedSkins != null
                && (int)SelectedCharacter < data.EquippedSkins.Length)
            {
                data.EquippedSkins[(int)SelectedCharacter] = SelectedSkin;
            }
            // Clés frost : sélection exacte + skin non-legacy.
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
            _prevAbilityCharge = 0f;
            _prevAbilityCooldown = 0f;
            PreviewCharacterId = -1;
            // Droit vérifié à CHAQUE départ de course : abonnement
            // expiré entre sélection et départ = repli Niko avant le
            // compte à rebours, jamais de course MYTHIQUE sans droit.
            EnforceSelectionEntitlement();
        }

        private void HandleCollect(CollectibleType type, PowerUpType powerUp)
        {
            switch (type)
            {
                case CollectibleType.GoldenGift:
                    AddPowerCharge(0.25f);
                    if (Animator != null) Animator.PlayCollect();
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
        }

        private void HandleGameOver(int score, bool newRecord)
        {
            if (newRecord)
            {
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
