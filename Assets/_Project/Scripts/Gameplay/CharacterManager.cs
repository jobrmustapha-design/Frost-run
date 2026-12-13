using System;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Sélection du héros / skin, instanciation du modèle, phrases contextuelles.
    /// Priorité Mustapha : Niko est le héros par défaut et le premier à rendre
    /// excellent ; Zia/Kai/Amira passent par exactement la même architecture.
    ///
    /// API SUPPOSÉE de l'expert DA :
    ///  - HeroFactory.Create(HeroId, int skinIndex) -> GameObject avec un
    ///    HeroAnimator (racine ou enfant), origine au sol, face vers +Z,
    ///    taille ~1,7 unité. Tout skinIndex >= 0 doit être accepté (repli
    ///    sur le skin 0 si inconnu).
    ///  - HeroAnimator : PlayRun/PlayJump/PlaySlide/PlayStumble/PlayCrash/
    ///    PlayCelebrate/PlayIdle/SetSpeedFactor(float), appels répétés sans
    ///    redémarrage si l'état est déjà le même.
    /// Phrases du catalogue : [0] départ, [1] frôlement, [2] collecte/record,
    /// [3] crash.
    /// </summary>
    public class CharacterManager : MonoBehaviour
    {
        public HeroId SelectedHero { get; private set; }
        public int SelectedSkin { get; private set; }
        public string Language = "fr"; // "fr" ou "en", réglé par le bootstrap/UI
        public GameObject CurrentModel { get; private set; }
        public HeroAnimator Animator { get; private set; }

        public event Action<HeroId> OnHeroChanged;

        private const float PhraseCooldownSeconds = 5f;
        private float _lastPhraseTime = -10f;
        private int _giftsThisRun;
        private bool _eventsWired;
        private GameManager _wiredManager;

        private GameManager GM { get { return GameManager.Instance; } }
        // La langue du GameManager fait foi quand il existe.
        private bool French
        {
            get { return GM != null ? GM.Language != "en" : Language != "en"; }
        }

        private void Awake()
        {
            SelectedHero = HeroId.Niko; // héros prioritaire
            SelectedSkin = 0;
        }

        private void Start()
        {
            // Modèle de preview pour le menu d'accueil.
            if (CurrentModel == null) RefreshModel();
            TryWireEvents();
        }

        private void Update()
        {
            if (!_eventsWired) TryWireEvents();
            EnsureModelParentedToPlayer();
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

        // ================= Sélection =================

        public void SelectHero(HeroId hero, int skinIndex, bool celebrate = true)
        {
            bool changed = hero != SelectedHero || skinIndex != SelectedSkin;
            SelectedHero = hero;
            SelectedSkin = Mathf.Max(0, skinIndex);

            if (GM != null && GM.Player != null) GM.Player.SetHero(hero);
            if (changed || CurrentModel == null) RefreshModel();

            if (celebrate && GM != null &&
                (GM.State == GameState.CharacterSelect || GM.State == GameState.Home))
            {
                if (Animator != null) Animator.PlayCelebrate();
                Speak(Phrase(0), true);
            }

            if (changed && OnHeroChanged != null) OnHeroChanged.Invoke(hero);
        }

        public void SetSkin(int skinIndex)
        {
            SelectHero(SelectedHero, skinIndex, false);
        }

        /// <summary>(Re)crée le modèle du héros sélectionné sous le joueur.</summary>
        public void RefreshModel()
        {
            if (CurrentModel != null)
            {
                Destroy(CurrentModel);
                CurrentModel = null;
                Animator = null;
            }

            CurrentModel = HeroFactory.Create(SelectedHero, SelectedSkin);
            if (CurrentModel == null) return;
            CurrentModel.name = "Hero_" + SelectedHero + "_" + SelectedSkin;

            Animator = CurrentModel.GetComponent<HeroAnimator>();
            if (Animator == null) Animator = CurrentModel.GetComponentInChildren<HeroAnimator>(true);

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
            if (Animator != null) Animator.PlayCelebrate();
        }

        // ================= Phrases contextuelles =================

        private string Phrase(int index)
        {
            HeroDefinition def = GameCatalog.Hero(SelectedHero);
            string[] phrases = French ? def.PhrasesFr : def.PhrasesEn;
            if (phrases == null || phrases.Length == 0) return null;
            return phrases[Mathf.Clamp(index, 0, phrases.Length - 1)];
        }

        private void Speak(string text, bool force = false)
        {
            if (string.IsNullOrEmpty(text) || GM == null) return;
            if (!force && Time.unscaledTime - _lastPhraseTime < PhraseCooldownSeconds) return;
            _lastPhraseTime = Time.unscaledTime;
            GM.EmitPhrase(text);
        }

        private void HandleRunStarted(HeroId hero)
        {
            _giftsThisRun = 0;
            Speak(Phrase(0), true);
        }

        private void HandleCollect(CollectibleType type, PowerUpType powerUp)
        {
            if (type == CollectibleType.GoldenGift)
            {
                Speak(Phrase(2), true);
                return;
            }
            if (type == CollectibleType.Gift)
            {
                _giftsThisRun++;
                if (_giftsThisRun % 12 == 0) Speak(Phrase(2));
            }
        }

        private void HandleNearMiss()
        {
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
                // Émis après la phrase de crash : c'est elle qui reste affichée.
                Speak(Phrase(2), true);
                if (Animator != null) Animator.PlayCelebrate();
            }
        }

        private void HandleStateChanged(GameState previous, GameState next)
        {
            switch (next)
            {
                case GameState.Home:
                case GameState.CharacterSelect:
                case GameState.Shop:
                case GameState.Missions:
                case GameState.Settings:
                case GameState.Help:
                    PlayIdle();
                    break;
            }
        }
    }
}
