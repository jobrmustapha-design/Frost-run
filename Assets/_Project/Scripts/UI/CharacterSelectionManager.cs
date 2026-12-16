// =============================================================================
// FROST RUN — CharacterSelectionManager.cs  (agent UI/UX)
// Écran de sélection des 7 personnages (Elaphe, Arsalan en vedette,
// puis Niko, Santa, Zia, Kai, Amira) : Elaphe/Arsalan MYTHIQUES
// portent le badge ABONNEMENT REQUIS et ne s'achètent pas en étoiles.
//   - héros 3D ENTIÈREMENT visible au centre, rotation tactile + inertie
//     puis retour doux de face (le modèle est celui du jeu, affiché
//     derrière l'UI par le bootstrap ; Santa sans modèle 3D = grand
//     avatar de repli, TODO-INTEGRATION)
//   - RÈGLE 3.1 (bug captures Redmi 3.0.0 Amira/Kai) : le héros 3D est
//     DERRIÈRE le Canvas overlay, donc TOUT élément UI posé sur la zone
//     centrale passe DEVANT lui. Aucun panneau, contour, voile, rayon,
//     particule ou vignette ne recouvre donc la fenêtre héros
//     (entre la bulle signature et l'indice de rotation) : les effets
//     de sélection vivent AUTOUR (rails latéraux hors silhouette,
//     halos de coin) ou DERRIÈRE en vraie 3D (HeroStage : arche,
//     anneau au sol, éclairage portrait — profondeur réelle).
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

        // Rails latéraux d'accent (gauche/droite, hors silhouette du héros).
        private readonly List<Image> _sideRails = new List<Image>();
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
        // Références du layout responsive écran court (ApplyResponsive).
        private RectTransform _bottomGradient;
        private RectTransform _dragZone;
        private RectTransform _hintBackdrop;
        private Text _hintLabel;
        private RectTransform _infoPanel;
        private RectTransform _prevArrow;
        private RectTransform _nextArrow;
        private float _responsiveT;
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
            // Présentation 3.1 : RIEN sur la fenêtre héros (voir en-tête).
            // Ambiance uniquement dans les coins, hors silhouette ; le
            // dégradé bas est borné à la bande des cartes (<= 760) et le
            // haut à l'en-tête (posé par AddHeader, 340). Plus de
            // panneaux diagonaux centraux, rayons, neige/étincelles UI
            // ni vignette : ils lavaient/masquaient visage et corps
            // (captures Redmi 3.0.0). L'ambiance vient de la scène 3D
            // et de la scène HeroStage derrière le héros.
            // Glows de coin resserrés (3.1) : à 640/620 centrés à -90,
            // leur bord intérieur atteignait x ~230/850 et lavait les
            // bras levés de Santa ; 460 centrés à -150 => bord ~80/1000,
            // hors silhouette, alpha réduit d'autant.
            UiFactory.Glow(screen, "StageGlowTopLeft",
                new Color(1f, 0.62f, 0.28f, 0.14f), 0f, 1f, -150f, -110f, 460f, 460f);
            UiFactory.Glow(screen, "StageGlowTopRight",
                new Color(0.15f, 0.75f, 1f, 0.13f), 1f, 1f, 150f, -110f, 460f, 460f);
            UiFactory.Glow(screen, "StageGlowBottomLeft",
                new Color(0.15f, 0.75f, 1f, 0.10f), 0f, 0f, -150f, 30f, 460f, 460f);
            UiFactory.Glow(screen, "StageGlowBottomRight",
                new Color(1f, 0.30f, 0.72f, 0.09f), 1f, 0f, 150f, 30f, 460f, 460f);
            _bottomGradient = UiFactory.BottomGradient(screen, 760f, 0.88f)
                .rectTransform;

            // Rails diagonaux d'accent aux bords extrêmes : leur bord
            // intérieur reste à x <= ~175 (gauche) / >= ~905 (droite),
            // loin de la silhouette (bras levés compris, x ~240..840).
            // Teintés à la couleur du héros focalisé dans Refresh().
            Image railLeft = UiFactory.DiagonalPanel(screen, "StageRailLeft",
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.30f),
                0f, 0.5f, 34f, 60f, 64f, 920f, -10f);
            Image railRight = UiFactory.DiagonalPanel(screen, "StageRailRight",
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.30f),
                1f, 0.5f, -34f, 60f, 64f, 920f, -10f);
            _sideRails.Add(railLeft);
            _sideRails.Add(railRight);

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
            // Le héros 3D du jeu est visible derrière (caméra menu du
            // bootstrap). La zone épouse EXACTEMENT la fenêtre héros à
            // tous les formats : entre la bulle signature (bas à 552 du
            // haut) et l'indice de rotation (haut à 764 du bas) — avant,
            // un rect fixe de 592 de haut laissait la tête et les jambes
            // hors zone en 1080x2400. Les éléments interactifs posés
            // ensuite (flèches, vignettes, panneau, boutons) restent
            // au-dessus dans la hiérarchie et gardent leurs touches.
            RectTransform dragZone = UiFactory.Rect(screen, "HeroDragZone", 0.5f, 0.5f, 0f, 106f, 980f, 592f);
            _dragZone = dragZone;
            dragZone.anchorMin = new Vector2(0.06f, 0f);
            dragZone.anchorMax = new Vector2(0.94f, 1f);
            dragZone.offsetMin = new Vector2(0f, 764f);
            dragZone.offsetMax = new Vector2(0f, -552f);
            var dragImage = dragZone.gameObject.AddComponent<Image>();
            dragImage.color = new Color(1f, 1f, 1f, 0f);
            dragImage.raycastTarget = true;
            DragRotate = dragZone.gameObject.AddComponent<UiDragRotate>();
            // Pas d'auto-rotation UI : HeroAnimator oscille déjà de face,
            // les deux rotations cumulées mettaient le héros de dos.
            // Après le glisser, retour doux de face (UiDragRotate).
            DragRotate.AutoRotateDegreesPerSecond = 0f;
            DragRotate.BaseYawDegrees = 180f; // modèle face caméra en menu
            DragRotate.Target = () => ModelTransform != null ? ModelTransform() : null;

            // Avatar de repli (Santa tant que son modèle 3D n'est pas
            // branché), centré sur la fenêtre héros (centre = +106).
            _fallbackAvatarHost = UiFactory.Rect(screen, "FallbackAvatarHost", 0.5f, 0.5f, 0f, 106f, 520f, 520f);
            _fallbackAvatarHost.gameObject.SetActive(false);

            // Flèches précédent / suivant, centrées sur la fenêtre héros
            // et hors silhouette (x 22..134 / 946..1058).
            _prevArrow = UiFactory.IconButtonAt(screen, "PrevHero", "‹",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f), DesignSystem.SoftWhite,
                0f, 0.5f, 78f, 106f, 112f, 72, () => Step(-1))
                .GetComponent<RectTransform>();
            _nextArrow = UiFactory.IconButtonAt(screen, "NextHero", "›",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f), DesignSystem.SoftWhite,
                1f, 0.5f, -78f, 106f, 112f, 72, () => Step(1))
                .GetComponent<RectTransform>();

            // Pastille sombre sous les pieds du héros (bande 706..762,
            // entre vignettes <= 702 et fenêtre héros >= 764 : aucun
            // recouvrement, avant elle touchait les vignettes).
            _hintBackdrop = UiFactory.PanelAt(screen, "DragHintBackdrop", 0.5f, 0f, 0f, 734f, 600f, 56f,
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.55f), 28)
                .rectTransform;
            Text hint = UiFactory.LabelAt(screen, "DragHint", Localization.T("drag_to_rotate"),
                34, DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.92f),
                0.5f, 0f, 0f, 711f, 580f, 46f);
            _hintLabel = hint;
            UiFactory.FitText(hint, 24);
            UiFactory.AddShadow(hint, 0f, -3f, 0.45f);

            // Vignettes des 7 héros (taille dynamique, toutes visibles).
            _thumbsHost = UiFactory.Rect(screen, "HeroThumbs", 0.5f, 0f, 0f, 598f, 1000f, 208f);

            // Panneau d'informations : pouvoir + jauges.
            RectTransform info = UiFactory.FrozenGlassPanel(screen, "HeroInfoPanel",
                0.5f, 0f, 0f, 332f, 980f, 308f, 48);
            _infoPanel = info;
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
            // Pas de vignette plein écran : posée en dernier enfant, elle
            // assombrissait bras et bords du héros (règle 3.1 ci-dessus).
            HeroStage.EnsureBuilt();
        }

        /// <summary>Centre vertical de la bande indice (toast sélection).</summary>
        public float HintCenterY
        {
            get { return Mathf.Lerp(734f, 662f, _responsiveT); }
        }

        /// <summary>Masque l'indice de rotation pendant un toast posé
        /// dans sa bande (avant : le toast le recouvrait, 3.1).</summary>
        public void SetHintVisible(bool visible)
        {
            if (_hintBackdrop != null)
                _hintBackdrop.gameObject.SetActive(visible);
            if (_hintLabel != null)
                _hintLabel.gameObject.SetActive(visible);
        }

        /// <summary>
        /// Layout écran court (t : 0 long 2400 -> 1 court 1920, même
        /// paramètre que UIManager/caméra menu). La pile basse est
        /// resserrée pour que la fenêtre héros descende : indice haut
        /// à 690 (au lieu de 762), pieds du héros à ~784 et arc avant
        /// de l'anneau à ~714 en 1080x1920 — avant, l'anneau/halo
        /// passaient derrière vignettes et indice (flicker visuel à
        /// chaque changement de héros) et les pieds n'avaient que
        /// ~22 unités de marge. Aucun élément ne se recouvre :
        /// boutons 14..138, infos 150..422, vignettes 438..626,
        /// indice 634..690 (court).
        /// </summary>
        public void ApplyResponsive(float t)
        {
            _responsiveT = Mathf.Clamp01(t);
            t = _responsiveT;
            if (_bottomGradient != null)
            {
                float height = Mathf.Lerp(760f, 640f, t);
                _bottomGradient.sizeDelta = new Vector2(1080f, height);
                _bottomGradient.anchoredPosition = new Vector2(0f, height * 0.5f);
            }
            if (_dragZone != null)
                _dragZone.offsetMin = new Vector2(0f, Mathf.Lerp(764f, 692f, t));
            SetLayout(_hintBackdrop, 0f, HintCenterY, 1f);
            if (_hintLabel != null)
            {
                Vector2 pos = _hintLabel.rectTransform.anchoredPosition;
                pos.y = HintCenterY - 23f;
                _hintLabel.rectTransform.anchoredPosition = pos;
            }
            SetLayout(_thumbsHost, 0f, Mathf.Lerp(598f, 532f, t),
                Mathf.Lerp(1f, 0.90f, t));
            SetLayout(_infoPanel, 0f, Mathf.Lerp(332f, 286f, t),
                Mathf.Lerp(1f, 0.88f, t));
            float buttonScale = Mathf.Lerp(1f, 0.88f, t);
            float buttonY = Mathf.Lerp(88f, 76f, t);
            if (_actionButton != null)
                SetLayout(_actionButton.GetComponent<RectTransform>(),
                    -248f, buttonY, buttonScale);
            if (_playButton != null)
                SetLayout(_playButton.GetComponent<RectTransform>(),
                    248f, buttonY, buttonScale);
            // Flèches recentrées sur la fenêtre héros resserrée.
            float arrowY = Mathf.Lerp(106f, 60f, t);
            SetLayout(_prevArrow, 78f, arrowY, 1f);
            SetLayout(_nextArrow, -78f, arrowY, 1f);
            if (_fallbackAvatarHost != null)
                SetLayout(_fallbackAvatarHost, 0f, Mathf.Lerp(106f, 60f, t),
                    Mathf.Lerp(1f, 0.82f, t));
        }

        private static void SetLayout(RectTransform rt, float x, float y,
            float scale)
        {
            if (rt == null) return;
            Vector2 pos = new Vector2(x, y);
            Vector3 value = Vector3.one * scale;
            rt.anchoredPosition = pos;
            rt.localScale = value;
            UiButtonFx fx = rt.GetComponent<UiButtonFx>();
            if (fx != null) fx.SetBaseScale(value);
            UiEntrance entrance = rt.GetComponent<UiEntrance>();
            if (entrance != null) entrance.SetBaseLayout(pos, value);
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
            // P1 icônes : tenue/accessoires changés en boutique depuis
            // le dernier affichage -> ré-écriture synchrone des
            // portraits périmés avant de (re)construire les vignettes
            // (le ticker provider couvre les autres écrans en 0,5 s).
            HeroPortraitProvider.RefreshStalePortraits(7);
            _characters = characters;
            FocusIndex = Mathf.Clamp(focusIndex, 0, characters.Count - 1);
            UiCharacterInfo hero = characters[FocusIndex];

            // Rails latéraux + scène 3D : couleur du héros focalisé,
            // toujours hors silhouette / derrière le héros.
            Color railColor = Color.Lerp(hero.PrimaryColor, Color.white, 0.12f);
            for (int i = 0; i < _sideRails.Count; i++)
            {
                if (_sideRails[i] != null)
                    _sideRails[i].color = DesignSystem.WithAlpha(railColor, 0.32f);
            }
            HeroStage.SetAccent(hero.PrimaryColor, hero.AccentColor);

            if (_nameLabel != null) _nameLabel.text = hero.DisplayName.ToUpperInvariant();
            if (_archetypeLabel != null)
            {
                // Cohérence boutique/sélection : rareté + prix identiques
                // partout. MYTHIQUE verrouillé : valeur catalogue la plus
                // élevée + badge abonnement (jamais un prix payable).
                bool mythic = UiIntegration.RequiresSubscription(hero);
                bool fr = Localization.IsFrench;
                _archetypeLabel.text = hero.IsOwned
                    ? hero.Archetype + "  ·  ◆ " + hero.TrackName
                        + (mythic
                            ? "  ·  ♛ " + (fr ? "ABONNEMENT ACTIF" : "SUBSCRIPTION ACTIVE")
                            : string.Empty)
                    : mythic
                        ? hero.Rarity + "  ·  ★ " + Format(hero.PriceStars)
                            + "  ·  ♛ " + (fr ? "ABONNEMENT REQUIS" : "SUBSCRIPTION REQUIRED")
                        : hero.Archetype + "  ·  " + hero.Rarity
                            + "  ·  ★ " + Format(hero.PriceStars)
                            + " / ◆ " + Format(hero.PriceGifts);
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
                    RectTransform avatar = UiFactory.HeroPortrait(_fallbackAvatarHost, "FallbackAvatar", hero.Id,
                        hero.PrimaryColor, hero.SecondaryColor, hero.AccentColor,
                        0.5f, 0.5f, 0f, 0f, 500f,
                        santaBeard: hero.Id == UiIntegration.SantaId,
                        skinIndex: EquippedSkinFor(hero));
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

        /// <summary>Skin équipé du héros de la vignette (source unique
        /// provider, possession vérifiée ; 0 si id inconnu).</summary>
        private static int EquippedSkinFor(UiCharacterInfo hero)
        {
            return hero != null
                ? HeroPortraitProvider.EquippedSkinIndex(hero.Id) : 0;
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
            if (!hero.IsOwned && UiIntegration.RequiresSubscription(hero))
            {
                // MYTHIQUE : pas de bouton d'achat étoiles, direction
                // offres d'abonnement (écran droits insuffisants).
                if (label != null)
                {
                    label.text = "♛ " + (Localization.IsFrench
                        ? "ABONNEMENT" : "SUBSCRIPTION");
                    label.fontSize = 44;
                    label.color = DesignSystem.SoftWhite;
                }
                if (bg != null) bg.color = DesignSystem.Hex(0x7C3AED);
            }
            else if (!hero.IsOwned)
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

            // 7 héros entièrement visibles dans les 1000 unités du
            // bandeau : pas et carte réduits dynamiquement (avant :
            // 5 x 192, les extrêmes sortaient de l'écran à 7).
            float spacing = characters.Count > 1
                ? Mathf.Min(192f, 1000f / characters.Count) : 192f;
            float cardWidth = Mathf.Min(176f, spacing - 10f);
            float portraitSize = Mathf.Min(112f, cardWidth - 24f);
            for (int i = 0; i < characters.Count; i++)
            {
                UiCharacterInfo hero = characters[i];
                bool focused = i == FocusIndex;
                float posX = (i - (characters.Count - 1) * 0.5f) * spacing;
                RectTransform card = UiFactory.Rect(_thumbsHost, "Thumb_" + hero.Id,
                    0.5f, 0.5f, posX, 0f, cardWidth, 208f);
                UiFactory.OutlinePanel(card, "ThumbBg",
                    DesignSystem.WithAlpha(DesignSystem.DeepBlue, focused ? 0.96f : 0.82f),
                    focused ? DesignSystem.PremiumGold
                        : DesignSystem.WithAlpha(hero.PrimaryColor, 0.75f),
                    36, focused ? 7f : 4f);
                // P1 icônes : skin ÉQUIPÉ du héros (avant : défaut 0,
                // la vignette gardait la tenue classique après
                // équipement d'un skin 1/2, contrairement au modèle 3D).
                UiFactory.HeroPortrait(card, "ThumbAvatar", hero.Id,
                    hero.PrimaryColor, hero.SecondaryColor, hero.AccentColor,
                    0.5f, 1f, 0f, -62f, portraitSize, santaBeard: hero.Id == UiIntegration.SantaId,
                    skinIndex: EquippedSkinFor(hero));
                Text name = UiFactory.LabelAt(card, "ThumbName", hero.DisplayName, 38,
                    focused ? DesignSystem.SoftWhite : DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.8f),
                    0.5f, 0f, 0f, 48f, cardWidth - 8f, 44f);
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
                else if (!hero.IsOwned
                    && UiIntegration.RequiresSubscription(hero))
                {
                    badgeText = "♛ " + (Localization.IsFrench ? "ABO" : "SUB");
                    badgeColor = DesignSystem.Hex(0xA78BFA);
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
                    DesignSystem.MidnightNavy, 0.5f, 0f, 0f, 26f,
                    Mathf.Min(132f, cardWidth - 12f), 42f, 30);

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

    /// <summary>
    /// Scène de présentation 3D de la sélection (3.1) : arche lumineuse
    /// DERRIÈRE le héros (z = +1,05), anneau + halo au sol AUTOUR de ses
    /// pieds, éclairage portrait (clé chaude avant-gauche, rim teinté
    /// arrière-droit). Vraie profondeur : aucun élément ne peut passer
    /// devant le visage ou le corps, contrairement aux voiles UI.
    /// Visible uniquement sur l'écran de sélection (UIManager.ShowScreen
    /// appelle SetVisible), teintée aux couleurs du héros focalisé.
    /// Aucun collider, aucune ombre portée, 2 lumières ponctuelles à
    /// portée courte sans ombres : coût mobile négligeable, éteintes
    /// hors sélection.
    /// </summary>
    public static class HeroStage
    {
        private static GameObject _root;
        private static MeshRenderer _archRenderer;
        private static MeshRenderer _ringRenderer;
        private static MeshRenderer _glowRenderer;
        private static Light _rimLight;
        private static bool _visible;

        public static void EnsureBuilt()
        {
            if (_root != null) return;
            _root = new GameObject("HeroStage");
            Transform root = _root.transform;

            // Arche : anneau vertical derrière le héros, elle cadre la
            // silhouette sans jamais la toucher (rayon 1,08, centre
            // y 0,92 : sommet ~2,0, sous la bulle signature à l'écran).
            GameObject arch = PrimitiveBuilder.Torus(root, "StageArch",
                new Vector3(0f, 0.92f, 1.05f), 1.08f, 0.045f,
                MaterialLibrary.Get(DesignSystem.ElectricCyan, 0.55f));
            _archRenderer = arch.GetComponent<MeshRenderer>();
            if (_archRenderer != null) _archRenderer.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;

            // Anneau au sol autour des pieds (plan XZ) + halo doux :
            // l'arc avant, plus proche caméra, se projette sous les
            // bottes, jamais dessus. Hauteurs relevées (3.1) : à
            // 0,035/0,02, anneau et halo z-fightaient avec le sol de
            // la piste (flicker, surtout en écran court où l'angle
            // caméra est plus rasant) ; tri transparent explicite
            // halo sous anneau.
            GameObject ring = PrimitiveBuilder.Torus(root, "StageRing",
                new Vector3(0f, 0.07f, 0f), 0.82f, 0.035f,
                MaterialLibrary.Get(DesignSystem.PremiumGold, 0.55f),
                new Vector3(90f, 0f, 0f));
            _ringRenderer = ring.GetComponent<MeshRenderer>();
            if (_ringRenderer != null)
            {
                _ringRenderer.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                _ringRenderer.sortingOrder = 2;
            }
            GameObject glow = PrimitiveBuilder.SoftDisc(root, "StageGroundGlow",
                new Vector3(0f, 0.045f, 0f), 1.05f,
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.30f));
            _glowRenderer = glow.GetComponent<MeshRenderer>();
            if (_glowRenderer != null) _glowRenderer.sortingOrder = 1;

            // Éclairage portrait : clé chaude avant-gauche (visage),
            // rim teinté arrière-droit (détache la silhouette du fond).
            var keyGo = new GameObject("StageKeyLight");
            keyGo.transform.SetParent(root, false);
            keyGo.transform.position = new Vector3(-1.7f, 2.3f, -2.7f);
            Light key = keyGo.AddComponent<Light>();
            key.type = LightType.Point;
            key.color = new Color(1f, 0.82f, 0.62f);
            key.intensity = 3.2f;
            key.range = 8f;
            key.shadows = LightShadows.None;

            var rimGo = new GameObject("StageRimLight");
            rimGo.transform.SetParent(root, false);
            rimGo.transform.position = new Vector3(1.9f, 2.0f, 1.7f);
            _rimLight = rimGo.AddComponent<Light>();
            _rimLight.type = LightType.Point;
            _rimLight.color = DesignSystem.ElectricCyan;
            _rimLight.intensity = 2.6f;
            _rimLight.range = 7f;
            _rimLight.shadows = LightShadows.None;

            _root.SetActive(_visible);
        }

        private static GameObject _bootstrapRim;
        private static GameObject _bootstrapFill;

        /// <summary>Affiche/masque la scène (sélection uniquement).
        /// Limite lumières additionnelles URP = 3/objet (revue visuelle
        /// P1) : en sélection, clé+rim portrait remplacent rim+fill du
        /// bootstrap (sinon 4 additionnelles, la 4e est ignorée selon
        /// l'objet). Soleil principal inchangé.</summary>
        public static void SetVisible(bool visible)
        {
            _visible = visible;
            if (visible) EnsureBuilt();
            if (_root != null) _root.SetActive(visible);
            if (_bootstrapRim == null)
                _bootstrapRim = GameObject.Find("Rim Light");
            if (_bootstrapFill == null)
                _bootstrapFill = GameObject.Find("Hero Fill Light");
            if (_bootstrapRim != null) _bootstrapRim.SetActive(!visible);
            if (_bootstrapFill != null) _bootstrapFill.SetActive(!visible);
        }

        /// <summary>Teinte arche/anneau/halo/rim aux couleurs du héros.</summary>
        public static void SetAccent(Color primary, Color accent)
        {
            EnsureBuilt();
            if (_archRenderer != null)
                _archRenderer.sharedMaterial = MaterialLibrary.Get(
                    Color.Lerp(primary, Color.white, 0.15f), 0.55f);
            if (_ringRenderer != null)
                _ringRenderer.sharedMaterial = MaterialLibrary.Get(
                    Color.Lerp(accent, DesignSystem.PremiumGold, 0.35f), 0.55f);
            if (_glowRenderer != null)
            {
                var block = new MaterialPropertyBlock();
                Color glowColor = DesignSystem.WithAlpha(primary, 0.30f);
                block.SetColor("_BaseColor", glowColor);
                block.SetColor("_Color", glowColor);
                _glowRenderer.SetPropertyBlock(block);
            }
            if (_rimLight != null)
                _rimLight.color = Color.Lerp(primary, Color.white, 0.25f);
        }
    }
}
