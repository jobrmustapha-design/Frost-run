// =============================================================================
// FROST RUN — CharacterSelectionManager.cs  (agent UI/UX)
// Écran de sélection des 5 personnages (Niko, Zia, Kai, Amira, Santa) :
//   - panneaux diagonaux colorés par héros (référence « Choose your Hero »)
//   - héros 3D en grand au centre, rotation tactile + inertie + auto-rotation
//     (le modèle est celui du jeu, affiché derrière l'UI par le bootstrap ;
//      Santa sans modèle 3D = grand avatar de repli, TODO-INTEGRATION)
//   - vignettes/carrousel des 5, flèches, nom, archétype, circuit,
//     phrase signature, pouvoir exact, jauges Vitesse/Saut/Pouvoir
//   - bouton Débloquer (prix étoiles) / Sélectionner / Sélectionné + Jouer
// Les données et les actions (achat, sélection, aperçu modèle) restent
// dans UIManager via callbacks : ce manager ne connaît que l'affichage.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PereNoelDash
{
    public class CharacterSelectionManager
    {
        // Callbacks fournis par UIManager.
        public Action<int> OnFocusChanged;
        public Action OnActionPressed;
        public Action OnPlayPressed;
        public Func<Transform> ModelTransform;
        public Action<string> PlaySfx;
        public Func<int, string> FormatNumber;

        public int FocusIndex { get; private set; }
        public UiDragRotate DragRotate { get; private set; }

        private readonly List<Image> _diagonalPanels = new List<Image>();
        private Text _nameLabel;
        private Text _archetypeLabel;
        private Text _signatureLabel;
        private RectTransform _fallbackAvatarHost;
        private RectTransform _thumbsHost;
        private Text _powerLabel;
        private Text _powerDescLabel;
        private UiGauge _speedGauge;
        private UiGauge _jumpGauge;
        private UiGauge _powerGauge;
        private Button _actionButton;
        private Button _playButton;
        private List<UiCharacterInfo> _characters = new List<UiCharacterInfo>();

        private string Format(int value)
        {
            return FormatNumber != null ? FormatNumber(value) : value.ToString();
        }

        private void Sfx(string name)
        {
            if (PlaySfx != null) PlaySfx(name);
        }

        /// <summary>Construit l'écran dans le RectTransform fourni (plein écran, safe area).</summary>
        public void Build(RectTransform screen)
        {
            // Présentation cinématographique : golden hour, néons,
            // rayons + aura derrière le héros, étincelles.
            UiFactory.CinematicBackdrop(screen, DesignSystem.ElectricCyan);
            UiFactory.HeroBurst(screen, "SelectionHeroBurst", DesignSystem.PremiumGold,
                0.5f, 0.5f, 0f, 110f, 1240f);
            UiFactory.TopGradient(screen, 620f, 0.72f);
            UiFactory.BottomGradient(screen, 1080f, 0.90f);
            UiFactory.Snowfall(screen, "SelectionSnow", 30);
            UiFactory.Sparkles(screen, "SelectionSparkles", 30);

            // Panneaux diagonaux colorés (un par héros, référence Mustapha).
            for (int i = 0; i < 5; i++)
            {
                float posX = -430f + i * 215f;
                Image panel = UiFactory.DiagonalPanel(screen, "DiagonalPanel" + i,
                    DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.25f),
                    0.5f, 0.5f, posX, 260f, 235f, 980f, -12f);
                _diagonalPanels.Add(panel);
            }

            // Nom / archétype / circuit / phrase signature.
            _nameLabel = UiFactory.LabelAt(screen, "HeroName", string.Empty, 104,
                DesignSystem.Hex(0xFFFFFF), 0.5f, 1f, 0f, -214f, 980f, 122f);
            UiFactory.ApplyDisplay(_nameLabel, new Color(0.55f, 0.84f, 1f, 1f),
                DesignSystem.WithAlpha(DesignSystem.Hex(0x0B2A5E), 0.95f), 6f);
            UiFactory.FitText(_nameLabel, 64);
            // Légère inclinaison dynamique façon affiche.
            _nameLabel.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -2f);
            // Pastille sombre derrière l'archétype : la couleur d'accent du
            // héros (orange/rouge…) était illisible sur la piste claire
            // (captures select-*.png 1.2.0).
            UiFactory.PanelAt(screen, "ArchetypeBackdrop", 0.5f, 1f, 0f, -378f, 780f, 66f,
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.62f), 33);
            _archetypeLabel = UiFactory.LabelAt(screen, "HeroArchetype", string.Empty, 46,
                DesignSystem.ElectricCyan, 0.5f, 1f, 0f, -350f, 760f, 56f);
            UiFactory.ApplyButtonFont(_archetypeLabel);
            UiFactory.FitText(_archetypeLabel, 26);
            UiFactory.AddShadow(_archetypeLabel, 0f, -4f, 0.5f);

            // Bulle phrase signature : zone réservée SOUS l'archétype et
            // AU-DESSUS du héros 3D — elle ne recouvre ni les jauges
            // (bas d'écran) ni le nom (défaut 1.1.0 corrigé).
            RectTransform quote = UiFactory.Rect(screen, "SignatureQuote", 0.5f, 1f, 0f, -502f, 880f, 84f);
            UiFactory.OutlinePanel(quote, "QuoteBg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.84f),
                DesignSystem.WithAlpha(DesignSystem.PremiumGold, 0.65f), 41, 4f);
            _signatureLabel = UiFactory.Label(quote, "QuoteText", string.Empty, 40, DesignSystem.PremiumGold);
            _signatureLabel.fontStyle = FontStyle.Italic;
            _signatureLabel.rectTransform.offsetMin = new Vector2(36f, 8f);
            _signatureLabel.rectTransform.offsetMax = new Vector2(-36f, -8f);
            UiFactory.FitTextMultiline(_signatureLabel, 26);
            UiEntrance quoteEntrance = quote.gameObject.AddComponent<UiEntrance>();
            quoteEntrance.Delay = 0.06f;
            quoteEntrance.FromScale = 0.9f;
            quoteEntrance.Rise = -24f;
            quoteEntrance.Duration = 0.32f;
            UiFactory.AddShadow(_signatureLabel, 0f, -3f, 0.45f);

            // Zone de présentation 3D : transparente, rotation tactile.
            // Le héros 3D du jeu est visible derrière (caméra menu du bootstrap).
            RectTransform dragZone = UiFactory.Rect(screen, "HeroDragZone", 0.5f, 0.5f, 0f, 100f, 980f, 592f);
            var dragImage = dragZone.gameObject.AddComponent<Image>();
            dragImage.color = new Color(1f, 1f, 1f, 0f);
            dragImage.raycastTarget = true;
            DragRotate = dragZone.gameObject.AddComponent<UiDragRotate>();
            // Pas d'auto-rotation UI : HeroAnimator oscille déjà de face,
            // les deux rotations cumulées mettaient le héros de dos.
            DragRotate.AutoRotateDegreesPerSecond = 0f;
            DragRotate.Target = () => ModelTransform != null ? ModelTransform() : null;

            // Avatar de repli (Santa tant que son modèle 3D n'est pas branché).
            _fallbackAvatarHost = UiFactory.Rect(screen, "FallbackAvatarHost", 0.5f, 0.5f, 0f, 100f, 520f, 520f);
            _fallbackAvatarHost.gameObject.SetActive(false);

            // Flèches précédent / suivant.
            UiFactory.IconButtonAt(screen, "PrevHero", "‹",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f), DesignSystem.SoftWhite,
                0f, 0.5f, 78f, 100f, 112f, 72, () => Step(-1));
            UiFactory.IconButtonAt(screen, "NextHero", "›",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f), DesignSystem.SoftWhite,
                1f, 0.5f, -78f, 100f, 112f, 72, () => Step(1));

            // Pastille sombre : l'indice passait sur les jambes du héros /
            // la piste claire, blanc à 75 % illisible par endroits.
            UiFactory.PanelAt(screen, "DragHintBackdrop", 0.5f, 0f, 0f, 728f, 600f, 56f,
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.55f), 28);
            Text hint = UiFactory.LabelAt(screen, "DragHint", Localization.T("drag_to_rotate"),
                34, DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.92f),
                0.5f, 0f, 0f, 705f, 580f, 46f);
            UiFactory.FitText(hint, 24);
            UiFactory.AddShadow(hint, 0f, -3f, 0.45f);

            // Vignettes des 5 héros.
            _thumbsHost = UiFactory.Rect(screen, "HeroThumbs", 0.5f, 0f, 0f, 598f, 1000f, 208f);

            // Panneau d'informations : pouvoir + jauges.
            RectTransform info = UiFactory.FrozenGlassPanel(screen, "HeroInfoPanel",
                0.5f, 0f, 0f, 332f, 980f, 308f, 48);
            UiEntrance infoEntrance = info.gameObject.AddComponent<UiEntrance>();
            infoEntrance.Delay = 0.1f;
            infoEntrance.FromScale = 0.96f;
            infoEntrance.Rise = 34f;
            infoEntrance.Duration = 0.34f;
            _powerLabel = UiFactory.LabelAt(info, "PowerName", string.Empty, 48,
                DesignSystem.PremiumGold, 0f, 1f, 44f, -26f, 892f, 52f, TextAnchor.MiddleLeft);
            UiFactory.ApplyButtonFont(_powerLabel);
            UiFactory.FitText(_powerLabel, 28);
            UiFactory.AddShadow(_powerLabel, 0f, -3f, 0.45f);
            _powerDescLabel = UiFactory.LabelAt(info, "PowerDesc", string.Empty, 31,
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.92f),
                0f, 1f, 44f, -80f, 892f, 56f, TextAnchor.UpperLeft, bold: false);
            UiFactory.FitTextMultiline(_powerDescLabel, 23);
            _speedGauge = UiFactory.StatGaugeRow(info, "SpeedGauge", Localization.T("stat_speed"),
                0.5f, 1f, 0f, -172f, 892f, DesignSystem.ElectricCyan);
            _jumpGauge = UiFactory.StatGaugeRow(info, "JumpGauge", Localization.T("stat_jump"),
                0.5f, 1f, 0f, -220f, 892f, DesignSystem.SuccessGreen);
            _powerGauge = UiFactory.StatGaugeRow(info, "PowerGauge", Localization.T("stat_power"),
                0.5f, 1f, 0f, -268f, 892f, DesignSystem.PremiumGold);

            // Actions : débloquer/sélectionner + jouer.
            _actionButton = UiFactory.ButtonAt(screen, "HeroActionButton", Localization.T("select_hero"),
                DesignSystem.ElectricCyan, DesignSystem.MidnightNavy,
                0.5f, 0f, -248f, 88f, 470f, 140f, 50,
                () => { if (OnActionPressed != null) OnActionPressed(); }, radius: 71);
            _actionButton.gameObject.AddComponent<UiShake>();
            _playButton = UiFactory.ButtonAt(screen, "HeroPlayButton", Localization.T("play"),
                DesignSystem.CoralRed, DesignSystem.SoftWhite,
                0.5f, 0f, 248f, 88f, 470f, 140f, 50,
                () => { if (OnPlayPressed != null) OnPlayPressed(); }, radius: 71);
            _playButton.gameObject.AddComponent<UiShake>();
            // Vignette cinéma par-dessus tout (non interactive).
            UiFactory.Vignette(screen, 0.48f);
        }

        private void Step(int direction)
        {
            if (_characters.Count == 0) return;
            int next = (FocusIndex + direction + _characters.Count) % _characters.Count;
            Sfx("ui_click");
            Focus(next, notify: true);
        }

        /// <summary>Met le focus sur un héros (vignette, flèche) et notifie UIManager.</summary>
        public void Focus(int index, bool notify)
        {
            if (_characters.Count == 0) return;
            FocusIndex = Mathf.Clamp(index, 0, _characters.Count - 1);
            if (notify && OnFocusChanged != null) OnFocusChanged(FocusIndex);
        }

        public void ShakeAction()
        {
            UiShake shake = _actionButton != null ? _actionButton.GetComponent<UiShake>() : null;
            if (shake != null) shake.Shake();
        }

        public void ShakePlay()
        {
            UiShake shake = _playButton != null ? _playButton.GetComponent<UiShake>() : null;
            if (shake != null) shake.Shake();
        }

        /// <summary>Rafraîchit tout l'affichage depuis les données fournies par UIManager.</summary>
        public void Refresh(List<UiCharacterInfo> characters, int focusIndex, int starBalance)
        {
            if (characters == null || characters.Count == 0) return;
            _characters = characters;
            FocusIndex = Mathf.Clamp(focusIndex, 0, characters.Count - 1);
            UiCharacterInfo hero = characters[FocusIndex];

            // Panneaux diagonaux : couleur du héros, focus plus lumineux.
            for (int i = 0; i < _diagonalPanels.Count && i < characters.Count; i++)
            {
                if (_diagonalPanels[i] == null) continue;
                Color baseColor = characters[i].PrimaryColor;
                _diagonalPanels[i].color = DesignSystem.WithAlpha(
                    Color.Lerp(baseColor, Color.white, i == FocusIndex ? 0.10f : 0f),
                    i == FocusIndex ? 0.30f : 0.12f);
            }

            if (_nameLabel != null) _nameLabel.text = hero.DisplayName.ToUpperInvariant();
            if (_archetypeLabel != null)
            {
                _archetypeLabel.text = hero.Archetype + "  ·  ◆ " + hero.TrackName;
                // Accent éclairci vers le blanc : lisible sur la pastille
                // sombre quelle que soit la couleur du héros.
                _archetypeLabel.color = Color.Lerp(hero.AccentColor, DesignSystem.SoftWhite, 0.38f);
            }
            if (_signatureLabel != null)
                _signatureLabel.text = "« " + hero.Signature + " »";

            // Avatar de repli uniquement sans modèle 3D (Santa non branché).
            if (_fallbackAvatarHost != null)
            {
                // Santa a un modèle 3D dès que l'adaptateur personnages est
                // branché (1.2.0) : l'avatar de repli ne doit plus le masquer.
                bool showFallback = !hero.HasHeroId && UiIntegration.Characters == null;
                _fallbackAvatarHost.gameObject.SetActive(showFallback);
                if (showFallback)
                {
                    for (int i = _fallbackAvatarHost.childCount - 1; i >= 0; i--)
                        UnityEngine.Object.Destroy(_fallbackAvatarHost.GetChild(i).gameObject);
                    RectTransform avatar = UiFactory.HeroPortrait(_fallbackAvatarHost, "SantaAvatar", hero.Id,
                        hero.PrimaryColor, hero.SecondaryColor, hero.AccentColor,
                        0.5f, 0.5f, 0f, 0f, 500f, santaBeard: true);
                    avatar.gameObject.AddComponent<UiFloaty>().Amplitude = 12f;
                }
            }

            if (_powerLabel != null)
                _powerLabel.text = hero.PowerGlyph + "  " + Localization.T("power_label") + " : " + hero.PowerName;
            if (_powerDescLabel != null) _powerDescLabel.text = hero.PowerDescription;
            SetGauge(_speedGauge, hero.Speed01);
            SetGauge(_jumpGauge, hero.Jump01);
            SetGauge(_powerGauge, hero.Power01);

            RefreshThumbs(characters);
            RefreshActionButton(hero, starBalance);

            if (_playButton != null)
            {
                Text playLabel = _playButton.GetComponentInChildren<Text>();
                if (playLabel != null)
                    playLabel.text = "▶ " + Localization.T("play_with", hero.DisplayName.ToUpperInvariant());
                Image playBg = _playButton.targetGraphic as Image;
                if (playBg != null)
                    playBg.color = hero.IsOwned ? DesignSystem.CoralRed
                        : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.94f);
            }
        }

        private static void SetGauge(UiGauge gauge, float value01)
        {
            if (gauge == null) return;
            gauge.Set01(value01);
            if (gauge.Label != null)
                gauge.Label.text = Mathf.RoundToInt(Mathf.Clamp01(value01) * 100f) + " %";
        }

        private void RefreshActionButton(UiCharacterInfo hero, int starBalance)
        {
            if (_actionButton == null) return;
            Text label = _actionButton.GetComponentInChildren<Text>();
            Image bg = _actionButton.targetGraphic as Image;
            _actionButton.interactable = true;
            // État « sélectionné » désactivé mais pas grisé : le ColorTint
            // par défaut assombrissait le vert et rendait le libellé illisible.
            ColorBlock colors = _actionButton.colors;
            colors.disabledColor = hero.IsOwned && hero.IsSelected
                ? Color.white
                : new Color(0.55f, 0.55f, 0.6f, 0.75f);
            _actionButton.colors = colors;
            if (!hero.IsOwned)
            {
                bool affordable = starBalance >= hero.PriceStars;
                if (label != null)
                {
                    label.text = Localization.T("unlock", Format(hero.PriceStars));
                    label.fontSize = 44;
                    label.color = affordable ? DesignSystem.MidnightNavy : DesignSystem.SoftWhite;
                }
                if (bg != null)
                    bg.color = affordable ? DesignSystem.PremiumGold
                        : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.65f);
            }
            else if (hero.IsSelected)
            {
                if (label != null)
                {
                    label.text = "✓ " + Localization.T("selected");
                    label.fontSize = 48;
                    label.color = DesignSystem.MidnightNavy;
                }
                if (bg != null) bg.color = DesignSystem.SuccessGreen;
                _actionButton.interactable = false;
            }
            else
            {
                if (label != null)
                {
                    label.text = Localization.T("select_hero");
                    label.fontSize = 50;
                    label.color = DesignSystem.MidnightNavy;
                }
                if (bg != null) bg.color = DesignSystem.ElectricCyan;
            }
        }

        private void RefreshThumbs(List<UiCharacterInfo> characters)
        {
            if (_thumbsHost == null) return;
            for (int i = _thumbsHost.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(_thumbsHost.GetChild(i).gameObject);

            for (int i = 0; i < characters.Count; i++)
            {
                UiCharacterInfo hero = characters[i];
                bool focused = i == FocusIndex;
                float posX = (i - (characters.Count - 1) * 0.5f) * 192f;
                RectTransform card = UiFactory.Rect(_thumbsHost, "Thumb_" + hero.Id,
                    0.5f, 0.5f, posX, 0f, 176f, 208f);
                UiFactory.OutlinePanel(card, "ThumbBg",
                    DesignSystem.WithAlpha(DesignSystem.DeepBlue, focused ? 0.96f : 0.82f),
                    focused ? DesignSystem.PremiumGold
                        : DesignSystem.WithAlpha(hero.PrimaryColor, 0.75f),
                    36, focused ? 7f : 4f);
                UiFactory.HeroPortrait(card, "ThumbAvatar", hero.Id,
                    hero.PrimaryColor, hero.SecondaryColor, hero.AccentColor,
                    0.5f, 1f, 0f, -62f, 112f, santaBeard: hero.Id == UiIntegration.SantaId);
                Text name = UiFactory.LabelAt(card, "ThumbName", hero.DisplayName, 38,
                    focused ? DesignSystem.SoftWhite : DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.8f),
                    0.5f, 0f, 0f, 48f, 168f, 44f);
                UiFactory.ApplyButtonFont(name);
                UiFactory.FitText(name, 24);
                UiFactory.AddShadow(name, 0f, -3f, 0.45f);

                string badgeText;
                Color badgeColor;
                if (hero.IsSelected)
                {
                    badgeText = "✓";
                    badgeColor = DesignSystem.SuccessGreen;
                }
                else if (!hero.IsOwned)
                {
                    badgeText = "★ " + Format(hero.PriceStars);
                    badgeColor = DesignSystem.PremiumGold;
                }
                else
                {
                    badgeText = "▶";
                    badgeColor = DesignSystem.ElectricCyan;
                }
                UiFactory.Badge(card, "ThumbBadge", badgeText, badgeColor,
                    DesignSystem.MidnightNavy, 0.5f, 0f, 0f, 26f, 132f, 42f, 30);

                int captured = i;
                UiFactory.TapArea(card, () =>
                {
                    Sfx("ui_click");
                    Focus(captured, notify: true);
                });
                // Pop de la vignette focalisée (après TapArea pour que
                // UiButtonFx ait capturé l'échelle de conception = 1).
                if (focused)
                {
                    card.gameObject.AddComponent<UiEntrance>().Configure(0f, 0.88f, 0f, 0.28f);
                }
            }
        }
    }
}
