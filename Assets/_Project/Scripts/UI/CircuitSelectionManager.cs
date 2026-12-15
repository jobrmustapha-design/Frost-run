using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PereNoelDash
{
    /// <summary>
    /// Écran de sélection des 11 circuits (9 V2.0 + Paris/NY VIP) :
    /// grille 3x4 de cartes compactes (rangée basse = 2 VIP + vide)
    /// illustrées (illustration procédurale fidèle à chaque circuit),
    /// panneau détail (difficulté, récompenses, météo, héros recommandés,
    /// record, condition de déblocage), choix libre persisté et aperçu 3D
    /// du circuit focalisé derrière l'interface (callback UIManager).
    /// Le OWNER en mode TEST débloque tout. Layout ancré haut/bas :
    /// aucun chevauchement en 1080x1920 ni 1080x2400 (match-width).
    /// </summary>
    public class CircuitSelectionManager
    {
        public Action<TrackId> OnCircuitFocused; // aperçu 3D + sélection si débloqué
        public Action OnPlayPressed;
        /// <summary>Tentative de jouer un circuit VIP sans Club/Lifetime
        /// actif : l'hôte (UIManager) doit ouvrir l'écran abonnement
        /// (ShowSubscription). Non branché = toast explicite en repli.</summary>
        public Action<TrackId> OnSubscriptionRequested;
        public Action<string> PlaySfx;
        public Action<string> ShowToast;

        private TrackId _focused = TrackId.IceKingdom;
        private readonly List<CardRefs> _cards = new List<CardRefs>();

        private Image _detailIllustration;
        private RawImage _detailPreview3D;
        private CircuitPreviewRig _previewRig;
        private Camera _previewCamera;
        private RenderTexture _previewTexture;
        private TrackId _previewShown = (TrackId)(-1);
        private Text _detailName, _detailTagline, _detailMeta, _detailHint;
        private RectTransform _detailBadge;
        private Text _detailBadgeText;
        private Button _playButton;
        private Text _playButtonLabel;
        private Text _testModeLabel;
        private RectTransform _testModeBackdrop;
        private RectTransform _detailPanel;
        private Text _hintLabel;

        private class CardRefs
        {
            public TrackId Track;
            public RectTransform Card;
            public int Col;
            public int Row;
            public Image Outline;
            public GameObject LockOverlay;
            public GameObject VipBadge;
            public GameObject SelectedBadge;
            public GameObject FocusBadge;
            public Text LockText;
            public Text Meta;
            public UiPop Pop;
        }

        public TrackId Focused { get { return _focused; } }

        public void Build(RectTransform screen)
        {
            UiFactory.Dim(screen, 0.50f);
            UiFactory.TopGradient(screen, 420f, 0.78f);
            UiFactory.BottomGradient(screen, 560f, 0.72f);

            BuildDetailPanel(screen);
            BuildGrid(screen);

            // Pastille sombre sous le hint : blanc sur piste claire
            // (Paris/NY) illisible sur les captures 5.0.0.
            UiFactory.PanelAt(screen, "CircuitHintBg",
                0.5f, 1f, 0f, -523f, 880f, 54f, // centre aligné sur le label (pivot haut)
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.62f), 27);
            Text hint = UiFactory.LabelAt(screen, "CircuitHint",
                Localization.T("circuit_tap_hint"), 34,
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.92f),
                0.5f, 1f, 0f, -500f, 980f, 46f);
            _hintLabel = hint;
            UiFactory.FitText(hint, 22);
            UiFactory.AddShadow(hint, 0f, -3f, 0.65f);

            // Badge MODE TEST sur pastille sombre (lisible sur la piste
            // claire) dans la bande libre 380..436 : entre JOUER
            // (<= 366) et la grille resserrée écran court (>= 587 du
            // bas en 1080x1920, ApplyResponsive) — avant, le libellé
            // mordait sur la rangée basse de la grille en écran court.
            _testModeBackdrop = UiFactory.PanelAt(screen, "CircuitTestModeBg",
                0.5f, 0f, 0f, 408f, 660f, 56f,
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.78f), 28)
                .rectTransform;
            _testModeBackdrop.gameObject.SetActive(false);
            _testModeLabel = UiFactory.LabelAt(screen, "CircuitTestMode",
                Localization.T("circuit_test_mode"), 34, DesignSystem.CoralRed,
                0.5f, 0f, 0f, 386f, 640f, 44f);
            UiFactory.FitText(_testModeLabel, 22);
            _testModeLabel.gameObject.SetActive(false);

            _playButton = UiFactory.ButtonAt(screen, "CircuitPlayButton",
                "▶  " + Localization.T("circuit_play"),
                DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                0.5f, 0f, 0f, 300f, 720f, 132f, 62,
                OnPlayButtonPressed, radius: 66);
            _playButtonLabel = _playButton.GetComponentInChildren<Text>();
            _playButton.gameObject.AddComponent<UiShake>();

            _focused = CircuitCatalog.SelectedTrack;
            Refresh();
        }

        private void BuildDetailPanel(RectTransform screen)
        {
            RectTransform panel = UiFactory.Rect(screen, "CircuitDetail",
                0.5f, 1f, 0f, -330f, 1004f, 316f);
            _detailPanel = panel;
            UiFactory.OutlinePanel(panel, "DetailBg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.92f),
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.55f), 44, 4f);

            RectTransform illustrationHost = UiFactory.Rect(panel, "DetailIllustration",
                0f, 0.5f, 196f, 0f, 344f, 252f);
            _detailIllustration = illustrationHost.gameObject.AddComponent<Image>();
            _detailIllustration.raycastTarget = false;
            _detailIllustration.preserveAspect = true;
            // Aperçu 3D fidèle (V4) : miniature rotative du vrai segment
            // (CircuitPreviewRig) rendue dans le panneau détail, par-dessus
            // l'illustration de repli. Drag = rotation du diorama.
            RectTransform previewHost = UiFactory.Stretch(illustrationHost,
                "DetailPreview3D");
            _detailPreview3D = previewHost.gameObject.AddComponent<RawImage>();
            _detailPreview3D.raycastTarget = true;
            // Pas de TapArea ici : RawImage est déjà le Graphic raycast
            // (un second Image lève une exception Unity).
            var drag = previewHost.gameObject.AddComponent<PreviewDrag>();
            drag.OnDragDelta = delta =>
            {
                if (_previewRig != null) _previewRig.Drag(delta);
            };

            _detailName = UiFactory.LabelAt(panel, "DetailName", string.Empty, 56,
                DesignSystem.SoftWhite, 0f, 1f, 396f, -36f, 560f, 68f,
                TextAnchor.MiddleLeft);
            UiFactory.ApplyDisplay(_detailName, new Color(0.55f, 0.8f, 1f),
                DesignSystem.MidnightNavy, 3f);
            UiFactory.FitText(_detailName, 30);

            // Zones réservées disjointes (V4) : nom -36..-104, description
            // -104..-168, méta 3 lignes max -168..-252, signature/condition
            // -252..-308. Avant, la méta 3 lignes (avec record) débordait
            // sur la condition de déblocage.
            // Audit visuel 5.0.0 : méta Paris/NY (météo + recommandé)
            // et signature débordaient de leurs boîtes (texte coupé en
            // pleine phrase sur les captures). Zones rééquilibrées :
            // tagline 1-2 lignes, méta 3 lignes, signature 2 lignes.
            _detailTagline = UiFactory.LabelAt(panel, "DetailTagline", string.Empty, 32,
                DesignSystem.ElectricCyan, 0f, 1f, 396f, -100f, 560f, 52f,
                TextAnchor.UpperLeft);
            UiFactory.FitTextMultiline(_detailTagline, 23);

            _detailMeta = UiFactory.LabelAt(panel, "DetailMeta", string.Empty, 29,
                DesignSystem.SoftWhite, 0f, 1f, 396f, -152f, 560f, 86f,
                TextAnchor.UpperLeft);
            UiFactory.FitTextMultiline(_detailMeta, 21);

            _detailHint = UiFactory.LabelAt(panel, "DetailHint", string.Empty, 28,
                DesignSystem.PremiumGold, 0f, 1f, 396f, -238f, 560f, 72f,
                TextAnchor.UpperLeft);
            UiFactory.FitTextMultiline(_detailHint, 20);

            // Badge resserré : à 264 il recouvrait un tiers de l'aperçu 3D.
            _detailBadge = UiFactory.Badge(panel, "DetailBadge",
                Localization.T("circuit_selected"), DesignSystem.SuccessGreen,
                DesignSystem.MidnightNavy, 0f, 1f, 124f, -42f, 208f, 50f, 26);
            _detailBadgeText = _detailBadge.GetComponentInChildren<Text>();
        }

        private void BuildGrid(RectTransform screen)
        {
            const float cardWidth = 316f;
            const float cardHeight = 234f; // 11 cartes = 4 rangées (VIP en bas)
            const float gapX = 22f;
            const float gapY = 14f;
            for (int i = 0; i < CircuitCatalog.DisplayOrder.Length; i++)
            {
                TrackId track = CircuitCatalog.DisplayOrder[i];
                CircuitDefinition def = CircuitCatalog.Get(track);
                int col = i % 3;
                int row = i / 3;
                float x = (col - 1) * (cardWidth + gapX);
                float y = -664f - row * (cardHeight + gapY);

                RectTransform card = UiFactory.Rect(screen, "CircuitCard_" + track,
                    0.5f, 1f, x, y, cardWidth, cardHeight);
                Image outline = UiFactory.OutlinePanel(card, "CardBg",
                    DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.94f),
                    DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.35f), 36, 4f);
                // OutlinePanel retourne le fond ; le liseré est l'enfant "Outline".
                Image outlineImage = card.Find("CardBg/Outline") != null
                    ? card.Find("CardBg/Outline").GetComponent<Image>() : outline;

                RectTransform illustrationHost = UiFactory.Rect(card, "Illustration",
                    0.5f, 1f, 0f, -60f, 292f, 104f);
                Image illustration = illustrationHost.gameObject.AddComponent<Image>();
                illustration.sprite = CircuitIllustration.SpriteFor(track);
                illustration.raycastTarget = false;
                illustration.preserveAspect = true;

                Text name = UiFactory.LabelAt(card, "CardName",
                    def.Glyph + " " + (Localization.IsFrench ? def.NameFr : def.NameEn),
                    36, DesignSystem.SoftWhite, 0.5f, 1f, 0f, -118f, 296f, 46f);
                UiFactory.ApplyDisplay(name, new Color(0.65f, 0.85f, 1f),
                    DesignSystem.MidnightNavy, 2.2f);
                UiFactory.FitText(name, 20);

                Text meta = UiFactory.LabelAt(card, "CardMeta", string.Empty, 31,
                    DesignSystem.PremiumGold, 0.5f, 1f, 0f, -168f, 296f, 40f);
                UiFactory.FitText(meta, 20);

                // Voile verrouillé + condition chiffrée sur la carte même
                // (V4 : avant, seul « Verrouillé » s'affichait et la
                // condition n'était lisible que dans le détail).
                RectTransform lockHost = UiFactory.Stretch(card, "LockOverlay");
                Image lockDim = lockHost.gameObject.AddComponent<Image>();
                // Voile renforcé : à 0,62 les cartes verrouillées
                // lisaient aussi lumineuses que les débloquées.
                lockDim.color = new Color(0.03f, 0.05f, 0.12f, 0.72f);
                lockDim.raycastTarget = false;
                // Audit 5.0.0 : le glyphe cadenas ne rendait pas (police)
                // et la condition dorée chevauchait le nom du circuit.
                // Condition en pastille basse, sous la méta, nom libre.
                UiFactory.PanelAt(lockHost, "LockPill",
                    0.5f, 0f, 0f, 26f, 288f, 42f,
                    DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.88f), 23);
                Text lockText = UiFactory.LabelAt(lockHost, "LockText",
                    Localization.T("circuit_locked"), 30, DesignSystem.PremiumGold,
                    0.5f, 0f, 0f, 5f, 284f, 42f); // pivot bas : aligné sur LockPill
                UiFactory.ApplyButtonFont(lockText);
                UiFactory.FitText(lockText, 20);
                UiFactory.AddShadow(lockText, 0f, -3f, 0.6f);

                // Badges APRÈS le voile (visibles même verrouillé) :
                // « choisi » vert en haut-droit, « aperçu 3D » cyan en
                // haut-gauche pour le circuit focalisé non choisi. La
                // sélection est identifiée sans recouvrir la liste.
                RectTransform badge = UiFactory.Badge(card, "SelectedBadge", "✓",
                    DesignSystem.SuccessGreen, DesignSystem.MidnightNavy,
                    1f, 1f, -42f, -42f, 62f, 62f, 40);
                RectTransform focusBadge = UiFactory.Badge(card, "FocusBadge",
                    Localization.T("circuit_preview_badge"),
                    DesignSystem.ElectricCyan, DesignSystem.MidnightNavy,
                    0f, 1f, 86f, -34f, 156f, 48f, 27);
                // Badge VIP doré permanent (Paris/NY), haut-droit sur
                // l'illustration : en bas il chevauchait la pastille de
                // condition de déblocage (audit visuel 5.0.0).
                RectTransform vipBadge = UiFactory.Badge(card, "VipBadge", "★ VIP",
                    DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                    1f, 1f, -72f, -30f, 132f, 42f, 30);
                vipBadge.gameObject.SetActive(def.RequiresSubscription);

                TrackId captured = track;
                UiFactory.TapArea(card, () => OnCardPressed(captured));

                _cards.Add(new CardRefs
                {
                    Track = track,
                    Card = card,
                    Col = col,
                    Row = row,
                    Outline = outlineImage,
                    LockOverlay = lockHost.gameObject,
                    VipBadge = vipBadge.gameObject,
                    SelectedBadge = badge.gameObject,
                    FocusBadge = focusBadge.gameObject,
                    LockText = lockText,
                    Meta = meta,
                    Pop = card.gameObject.AddComponent<UiPop>(),
                });
            }
        }

        private void OnCardPressed(TrackId track)
        {
            bool changed = track != _focused;
            _focused = track;
            bool unlocked = CircuitCatalog.IsUnlocked(track);
            if (unlocked)
            {
                CircuitCatalog.TrySelect(track);
                if (PlaySfx != null) PlaySfx("equip");
            }
            else if (PlaySfx != null) PlaySfx("ui_click");
            if (OnCircuitFocused != null) OnCircuitFocused(track);
            Refresh();
            // Animation de changement (V4) : la carte focalisée pop et le
            // panneau détail glisse en fondu d'échelle, sans déplacer la
            // grille ni recouvrir JOUER.
            if (changed)
            {
                foreach (CardRefs card in _cards)
                    if (card.Track == track && card.Pop != null)
                        card.Pop.Play(0.30f, 0.92f);
                if (_detailPanel != null)
                {
                    UiPop detailPop = _detailPanel.GetComponent<UiPop>();
                    if (detailPop == null)
                        detailPop = _detailPanel.gameObject.AddComponent<UiPop>();
                    detailPop.SetBaseScale(_detailPanel.localScale);
                    detailPop.Play(0.30f, 0.965f);
                }
            }
        }

        private void OnPlayButtonPressed()
        {
            if (!CircuitCatalog.IsUnlocked(_focused))
            {
                UiShake shake = _playButton != null
                    ? _playButton.GetComponent<UiShake>() : null;
                if (shake != null) shake.Shake();
                if (PlaySfx != null) PlaySfx("error");
                // VIP sans Club/Lifetime actif : direction l'abonnement
                // (jamais de course, jamais de sélection silencieuse).
                if (CircuitCatalog.IsVip(_focused)
                    && OnSubscriptionRequested != null)
                {
                    OnSubscriptionRequested(_focused);
                    return;
                }
                if (ShowToast != null) ShowToast(UnlockHintText(_focused));
                return;
            }
            // Circuit chargé = circuit focalisé, vérifié : si la sélection
            // échoue (droit expiré entre l'affichage et le tap), on ne
            // lance pas une course sur l'ancien circuit en silence.
            if (!CircuitCatalog.TrySelect(_focused)
                || CircuitCatalog.SelectedTrack != _focused)
            {
                if (PlaySfx != null) PlaySfx("error");
                if (ShowToast != null) ShowToast(UnlockHintText(_focused));
                Refresh();
                return;
            }
            if (OnPlayPressed != null) OnPlayPressed();
        }

        /// <summary>Focus programmatique (playtest / ouverture écran).</summary>
        public void FocusTrack(TrackId track, bool notify)
        {
            _focused = track;
            if (notify && OnCircuitFocused != null) OnCircuitFocused(track);
            Refresh();
        }

        private void EnsurePreviewRig()
        {
            if (_previewRig != null || _detailPreview3D == null) return;
            _previewTexture = new RenderTexture(688, 504, 16);
            _previewTexture.name = "CircuitPreviewRT";
            var cameraGo = new GameObject("CircuitPreviewCamera");
            _previewCamera = cameraGo.AddComponent<Camera>();
            _previewCamera.targetTexture = _previewTexture;
            _previewCamera.fieldOfView = 34f;
            _previewCamera.aspect = 688f / 504f;
            _previewCamera.depth = -10f;
            _previewRig = CircuitPreviewRig.Create(_previewCamera);
            _detailPreview3D.texture = _previewTexture;
        }

        /// <summary>Active/désactive le rendu de l'aperçu 3D (écran
        /// circuits uniquement, aucun coût en course/menus).</summary>
        public void SetPreviewActive(bool active)
        {
            if (active) EnsurePreviewRig();
            if (_previewCamera != null) _previewCamera.enabled = active;
            if (_previewRig != null) _previewRig.enabled = active;
            if (active && _previewRig != null && _previewShown != _focused)
            {
                _previewShown = _focused;
                _previewRig.Show(_focused);
            }
        }

        public void Refresh()
        {
            CircuitCatalog.RefreshUnlocks();
            TrackId selected = CircuitCatalog.SelectedTrack;
            bool french = Localization.IsFrench;

            foreach (CardRefs card in _cards)
            {
                CircuitDefinition def = CircuitCatalog.Get(card.Track);
                bool unlocked = CircuitCatalog.IsUnlocked(card.Track);
                bool isSelected = card.Track == selected;
                bool isFocused = card.Track == _focused;
                if (card.LockOverlay != null) card.LockOverlay.SetActive(!unlocked);
                if (card.SelectedBadge != null) card.SelectedBadge.SetActive(isSelected);
                if (card.FocusBadge != null)
                    card.FocusBadge.SetActive(isFocused && !isSelected);
                if (card.LockText != null && !unlocked)
                    card.LockText.text = def.RequiresSubscription
                        ? "★ CLUB / LIFETIME"
                        : Localization.T("circuit_unlock_card",
                            def.UnlockTotalStars,
                            Mathf.FloorToInt(def.UnlockBestDistance));
                if (card.Outline != null)
                    card.Outline.color = isSelected
                        ? DesignSystem.PremiumGold
                        : isFocused
                            ? (def.RequiresSubscription
                                ? DesignSystem.PremiumGold
                                : DesignSystem.ElectricCyan)
                            : def.RequiresSubscription
                                ? DesignSystem.WithAlpha(DesignSystem.PremiumGold, 0.65f)
                                : DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.35f);
                if (card.Meta != null)
                    card.Meta.text = DifficultyStars(def.Difficulty)
                        + "  ·  ×" + def.RewardMultiplier.ToString("0.##",
                            System.Globalization.CultureInfo.InvariantCulture);
            }

            CircuitDefinition focused = CircuitCatalog.Get(_focused);
            bool focusedUnlocked = CircuitCatalog.IsUnlocked(_focused);
            if (_detailIllustration != null)
                _detailIllustration.sprite = CircuitIllustration.SpriteFor(_focused);
            EnsurePreviewRig();
            if (_previewRig != null && _previewShown != _focused)
            {
                _previewShown = _focused;
                _previewRig.Show(_focused);
            }
            if (_detailName != null)
                _detailName.text = focused.Glyph + " "
                    + (french ? focused.NameFr : focused.NameEn)
                    + (focused.RequiresSubscription ? "  ★ VIP" : string.Empty);
            if (_detailTagline != null)
                _detailTagline.text = french ? focused.TaglineFr : focused.TaglineEn;
            if (_detailMeta != null)
            {
                float best = CircuitCatalog.BestDistanceOn(_focused);
                _detailMeta.text =
                    Localization.T("circuit_difficulty") + " "
                    + DifficultyStars(focused.Difficulty)
                    + "   ·   " + Localization.T("circuit_rewards") + " ×"
                    + CircuitCatalog.EffectiveRewardMultiplier(_focused).ToString("0.##",
                        System.Globalization.CultureInfo.InvariantCulture)
                    + "\n" + Localization.T("circuit_weather") + " : "
                    + (french ? focused.WeatherFr : focused.WeatherEn)
                    + "   ·   " + Localization.T("circuit_recommended") + " : "
                    + (french ? focused.RecommendedFr : focused.RecommendedEn)
                    + (best > 0f
                        ? "\n" + Localization.T("circuit_best") + " : "
                            + Mathf.FloorToInt(best) + " m"
                        : string.Empty);
            }
            if (_detailHint != null)
                _detailHint.text = focusedUnlocked
                    ? (french ? focused.SignatureFr : focused.SignatureEn)
                    : focused.RequiresSubscription
                        ? UnlockHintText(_focused) + "\n"
                            + (french
                                ? "Aperçu libre · touche le bouton VIP pour voir les offres"
                                : "Free preview · tap the VIP button to see plans")
                        : UnlockHintText(_focused) + "\n"
                            + Localization.T("circuit_unlock_progress",
                                SaveManager.Data.TotalStars,
                                Mathf.FloorToInt(SaveManager.Data.BestDistance));
            if (_detailBadge != null)
            {
                // État toujours identifié sur le détail : choisi (vert),
                // aperçu 3D d'un autre circuit (cyan), verrouillé (corail).
                _detailBadge.gameObject.SetActive(true);
                Image badgeBg = _detailBadge.GetComponent<Image>();
                bool vipLocked = !focusedUnlocked && focused.RequiresSubscription;
                if (badgeBg != null)
                    badgeBg.color = vipLocked ? DesignSystem.PremiumGold
                        : !focusedUnlocked ? DesignSystem.CoralRed
                        : _focused == selected ? DesignSystem.SuccessGreen
                        : DesignSystem.ElectricCyan;
                if (_detailBadgeText != null)
                {
                    _detailBadgeText.text = vipLocked
                        ? "★ VIP"
                        : !focusedUnlocked
                            ? Localization.T("circuit_locked_badge")
                            : _focused == selected
                                ? Localization.T("circuit_selected")
                                : Localization.T("circuit_preview_badge");
                    _detailBadgeText.color = !focusedUnlocked && !vipLocked
                        ? DesignSystem.SoftWhite : DesignSystem.MidnightNavy;
                }
            }
            if (_playButtonLabel != null)
                _playButtonLabel.text = focusedUnlocked
                    ? "▶  " + Localization.T("circuit_play")
                    : focused.RequiresSubscription
                        ? "★ VIP · CLUB/LIFETIME"
                        : "🔒  " + Localization.T("circuit_locked");
            if (_testModeLabel != null)
                _testModeLabel.gameObject.SetActive(CircuitCatalog.TestModeActive);
            if (_testModeBackdrop != null)
                _testModeBackdrop.gameObject.SetActive(CircuitCatalog.TestModeActive);
        }

        /// <summary>
        /// Layout écran court (t : 0 long 2400 -> 1 court 1920).
        /// Grille 11 cartes (4 rangées, VIP en bas) : en 1080x1920 la
        /// rangée basse finit à ~450 du bas, au-dessus du badge MODE
        /// TEST (380..436) et de JOUER (haut à 366 du bas), sans
        /// recouvrement ; le détail reste sous le titre.
        /// </summary>
        public void ApplyResponsive(float t)
        {
            t = Mathf.Clamp01(t);
            float scale = Mathf.Lerp(1f, 0.94f, t);
            if (_detailPanel != null)
            {
                _detailPanel.anchoredPosition =
                    new Vector2(0f, Mathf.Lerp(-330f, -318f, t));
                _detailPanel.localScale = Vector3.one * scale;
                UiPop detailPop = _detailPanel.GetComponent<UiPop>();
                if (detailPop != null)
                    detailPop.SetBaseScale(Vector3.one * scale);
            }
            if (_hintLabel != null)
            {
                Vector2 pos = _hintLabel.rectTransform.anchoredPosition;
                pos.y = Mathf.Lerp(-500f, -476f, t);
                _hintLabel.rectTransform.anchoredPosition = pos;
                Transform hintBg = _hintLabel.transform.parent != null
                    ? _hintLabel.transform.parent.Find("CircuitHintBg") : null;
                if (hintBg != null)
                    ((RectTransform)hintBg).anchoredPosition =
                        new Vector2(pos.x, pos.y - 23f);
            }
            foreach (CardRefs card in _cards)
            {
                if (card.Card == null) continue;
                float x = (card.Col - 1) * Mathf.Lerp(338f, 311f, t);
                float y = Mathf.Lerp(-664f - card.Row * 248f,
                    -640f - card.Row * 240f, t);
                card.Card.anchoredPosition = new Vector2(x, y);
                card.Card.localScale = Vector3.one * scale;
                UiButtonFx fx = card.Card.GetComponent<UiButtonFx>();
                if (fx != null) fx.SetBaseScale(Vector3.one * scale);
                if (card.Pop != null) card.Pop.SetBaseScale(Vector3.one * scale);
            }
        }

        private static string DifficultyStars(int difficulty)
        {
            string stars = string.Empty;
            for (int i = 0; i < 5; i++) stars += i < difficulty ? "★" : "☆";
            return stars;
        }

        private static string UnlockHintText(TrackId track)
        {
            CircuitDefinition def = CircuitCatalog.Get(track);
            if (def.RequiresSubscription)
            {
                string hero = track == TrackId.Paris ? "ELAPHE" : "ARSALAN";
                return Localization.IsFrench
                    ? "Circuit VIP d'" + hero
                        + " : abonnement Club ou Lifetime actif requis"
                    : hero + "'s VIP track: active Club or Lifetime required";
            }
            return Localization.T("circuit_unlock_hint",
                def.UnlockTotalStars, Mathf.FloorToInt(def.UnlockBestDistance));
        }
    }

    /// <summary>
    /// Illustrations procédurales des cartes circuits : mini-scène raster
    /// fidèle à chaque circuit (ciel, sol, silhouettes signatures, météo),
    /// générée une fois et cachée. Aucun asset externe.
    /// </summary>
    /// <summary>Drag sur l'aperçu 3D circuit (rotation diorama).</summary>
    public class PreviewDrag : MonoBehaviour,
        UnityEngine.EventSystems.IDragHandler
    {
        public Action<Vector2> OnDragDelta;
        public void OnDrag(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (OnDragDelta != null) OnDragDelta(eventData.delta);
        }
    }

    public static class CircuitIllustration
    {
        private const int Width = 320;
        private const int Height = 200;
        private static readonly Dictionary<TrackId, Sprite> Cache =
            new Dictionary<TrackId, Sprite>();

        public static Sprite SpriteFor(TrackId track)
        {
            Sprite sprite;
            if (Cache.TryGetValue(track, out sprite) && sprite != null) return sprite;
            Texture2D texture = Draw(track);
            sprite = Sprite.Create(texture, new Rect(0, 0, Width, Height),
                new Vector2(0.5f, 0.5f), 100f);
            Cache[track] = sprite;
            return sprite;
        }

        private static Texture2D Draw(TrackId track)
        {
            CircuitDefinition def = CircuitCatalog.Get(track);
            var canvas = new Canvas(Width, Height);
            // Ciel dégradé + sol.
            for (int y = 0; y < Height; y++)
            {
                float t = y / (float)(Height - 1);
                Color row = t < 0.30f
                    ? def.GroundColor
                    : Color.Lerp(def.SkyBottomColor, def.SkyTopColor, (t - 0.30f) / 0.70f);
                canvas.FillRect(0, y, Width, 1, row);
            }
            // Piste en perspective (trapèze central).
            canvas.FillTriangle(118, 0, 202, 0, 168, 62, Darken(def.GroundColor, 0.72f));
            canvas.FillTriangle(118, 0, 152, 62, 168, 62, Darken(def.GroundColor, 0.72f));
            canvas.FillRect(157, 2, 6, 12, def.AccentColor);
            canvas.FillRect(158, 24, 4, 10, def.AccentColor);
            canvas.FillRect(159, 44, 3, 8, def.AccentColor);

            switch (track)
            {
                case TrackId.IceKingdom:
                    canvas.FillCircle(268, 168, 17, DesignSystem.Hex(0xE8FFF2)); // lune
                    Peak(canvas, 30, 58, 95, 150, DesignSystem.Hex(0x8FB8DE));
                    Peak(canvas, 225, 58, 85, 138, DesignSystem.Hex(0x7AA8D4));
                    Castle(canvas, 128, 60, DesignSystem.Hex(0xBFE4FF));
                    SnowDots(canvas, 42);
                    break;
                case TrackId.ChristmasVillage:
                    canvas.FillCircle(52, 170, 15, DesignSystem.Hex(0xFFF3C4));
                    Chalet(canvas, 18, 58, DesignSystem.Hex(0x8B5E34), DesignSystem.Hex(0xC93A47));
                    Chalet(canvas, 238, 58, DesignSystem.Hex(0x7A4E2A), DesignSystem.Hex(0x166534));
                    GiantTree(canvas, 150, 58);
                    SnowDots(canvas, 26);
                    break;
                case TrackId.EnchantedForest:
                    canvas.FillCircle(272, 172, 15, DesignSystem.Hex(0xE8FFF2));
                    DarkTree(canvas, 26, 56, 118);
                    DarkTree(canvas, 252, 56, 132);
                    Mushroom(canvas, 78, 52, 34, DesignSystem.Hex(0xB388FF));
                    Mushroom(canvas, 214, 52, 26, DesignSystem.Hex(0x4FE3C1));
                    Mushroom(canvas, 148, 50, 20, DesignSystem.Hex(0xFF8FD8));
                    Fireflies(canvas, 30);
                    canvas.FillRect(0, 44, Width, 16, new Color(0.75f, 0.95f, 0.90f, 0.28f));
                    break;
                case TrackId.GoldenDesert:
                    canvas.FillCircle(258, 162, 24, DesignSystem.Hex(0xFFD166));
                    canvas.FillEllipse(60, 52, 120, 42, DesignSystem.Hex(0xD9A44A));
                    canvas.FillEllipse(268, 50, 110, 38, DesignSystem.Hex(0xC98F3D));
                    canvas.FillTriangle(96, 58, 168, 58, 132, 138, DesignSystem.Hex(0xE0B45C));
                    canvas.FillTriangle(132, 138, 168, 58, 146, 58, DesignSystem.Hex(0xB8842F));
                    Palm(canvas, 232, 54, 62);
                    SandStreaks(canvas, 18);
                    break;
                case TrackId.Jungle:
                    canvas.FillCircle(44, 58, 52, DesignSystem.Hex(0x1E7A46));
                    canvas.FillCircle(282, 62, 56, DesignSystem.Hex(0x14532D));
                    Temple(canvas, 118, 58);
                    canvas.FillRect(238, 58, 16, 78, new Color(0.55f, 0.88f, 1f, 0.85f));
                    canvas.FillEllipse(246, 56, 34, 12, new Color(0.55f, 0.88f, 1f, 0.8f));
                    RainLines(canvas, 34, new Color(0.75f, 0.92f, 1f, 0.75f));
                    break;
                case TrackId.NeonCity:
                    Building(canvas, 8, 58, 52, 122, DesignSystem.Hex(0xFF4FD8));
                    Building(canvas, 66, 58, 42, 92, DesignSystem.ElectricCyan);
                    Building(canvas, 214, 58, 46, 108, DesignSystem.Hex(0xFFD166));
                    Building(canvas, 266, 58, 48, 136, DesignSystem.Hex(0xFF4FD8));
                    canvas.FillEllipse(160, 148, 52, 16, DesignSystem.Hex(0x232B4D));
                    canvas.FillEllipse(160, 154, 26, 12, DesignSystem.ElectricCyan);
                    RainLines(canvas, 30, new Color(0.55f, 0.85f, 1f, 0.8f));
                    break;
                case TrackId.TropicalIsland:
                    canvas.FillCircle(266, 166, 22, DesignSystem.Hex(0xFFE9A8));
                    canvas.FillRect(0, 34, 92, 26, DesignSystem.Hex(0x1593C9));
                    canvas.FillRect(228, 34, 92, 26, DesignSystem.Hex(0x1593C9));
                    Palm(canvas, 52, 52, 84);
                    Palm(canvas, 252, 52, 68);
                    Lighthouse(canvas, 196, 56);
                    canvas.FillTriangle(96, 44, 140, 44, 118, 30, DesignSystem.Hex(0xE63946));
                    canvas.FillTriangle(118, 46, 118, 96, 142, 46, DesignSystem.SoftWhite);
                    break;
                case TrackId.VolcanoKingdom:
                    canvas.FillTriangle(58, 56, 262, 56, 160, 176, DesignSystem.Hex(0x453038));
                    canvas.FillEllipse(160, 170, 56, 16, DesignSystem.Hex(0xFF5A1E));
                    canvas.FillTriangle(148, 162, 166, 162, 178, 58, DesignSystem.Hex(0xFF7A2A));
                    canvas.FillCircle(150, 188, 20, new Color(0.5f, 0.47f, 0.52f, 0.85f));
                    canvas.FillCircle(182, 192, 15, new Color(0.45f, 0.42f, 0.48f, 0.8f));
                    canvas.FillRect(0, 40, 86, 18, DesignSystem.Hex(0xFF5A1E));
                    canvas.FillRect(234, 40, 86, 18, DesignSystem.Hex(0xFF5A1E));
                    Embers(canvas, 30);
                    break;
                case TrackId.Paris:
                    canvas.FillCircle(262, 158, 24, DesignSystem.Hex(0xFFB36B)); // soleil couchant
                    canvas.FillRect(0, 34, 96, 24, DesignSystem.Hex(0x2E4A72)); // Seine
                    canvas.FillRect(224, 34, 96, 24, DesignSystem.Hex(0x2E4A72));
                    EiffelSilhouette(canvas, 160, 52);
                    HaussmannSilhouette(canvas, 8, 56);
                    HaussmannSilhouette(canvas, 252, 56);
                    canvas.FillRect(96, 52, 128, 7, DesignSystem.Hex(0xC4B096)); // pont
                    for (int i = 0; i < 5; i++)
                        canvas.FillCircle(104 + i * 28, 66, 3, DesignSystem.PremiumGold);
                    break;
                case TrackId.NewYork:
                    canvas.FillCircle(266, 168, 20, DesignSystem.Hex(0xFFF6E0)); // soleil jour
                    NyBuilding(canvas, 6, 56, 44, 128, DesignSystem.Hex(0x6E7A8E));
                    NyBuilding(canvas, 56, 56, 36, 96, DesignSystem.Hex(0x8A94A6));
                    NyBuilding(canvas, 228, 56, 40, 138, DesignSystem.Hex(0x7E8CA0));
                    NyBuilding(canvas, 274, 56, 40, 104, DesignSystem.Hex(0xA68B6E));
                    // Câbles du pont suspendu en arrière-plan.
                    for (int i = 0; i < 9; i++)
                    {
                        int x = 96 + i * 16;
                        int y = 150 - (int)(System.Math.Sin(i / 8.0 * System.Math.PI) * 34);
                        canvas.FillCircle(x, y, 2, DesignSystem.Hex(0x35586E));
                    }
                    TaxiSilhouette(canvas, 128, 40);
                    break;
                case TrackId.FantasyMountains:
                    Peak(canvas, 6, 56, 120, 168, DesignSystem.Hex(0x55647A));
                    Peak(canvas, 196, 56, 118, 152, DesignSystem.Hex(0x42557E));
                    Peak(canvas, 104, 56, 112, 128, DesignSystem.Hex(0x6E7A8A));
                    canvas.FillEllipse(160, 150, 44, 15, DesignSystem.Hex(0x6E7A8A));
                    canvas.FillRect(146, 162, 28, 7, DesignSystem.Hex(0x4E9E5A));
                    canvas.FillRect(0, 66, Width, 15, new Color(0.85f, 0.92f, 1f, 0.30f));
                    canvas.FillRect(0, 104, Width, 12, new Color(0.85f, 0.92f, 1f, 0.22f));
                    break;
            }

            GradeTrailer(canvas.Pixels);
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.SetPixels(canvas.Pixels);
            texture.Apply(false, true);
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        /// <summary>Étalonnage présentation : saturation vibrante,
        /// contraste doux, vignette cinématique. Une fois par carte.</summary>
        private static void GradeTrailer(Color[] pixels)
        {
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                int i = y * Width + x;
                Color c = pixels[i];
                float lum = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
                const float saturation = 1.28f;
                c.r = lum + (c.r - lum) * saturation;
                c.g = lum + (c.g - lum) * saturation;
                c.b = lum + (c.b - lum) * saturation;
                const float contrast = 1.08f;
                c.r = (c.r - 0.5f) * contrast + 0.5f;
                c.g = (c.g - 0.5f) * contrast + 0.5f;
                c.b = (c.b - 0.5f) * contrast + 0.5f;
                float dx = (x / (float)Width - 0.5f) * 2f;
                float dy = (y / (float)Height - 0.5f) * 2f;
                float vignette = 1f - 0.22f * Mathf.Clamp01(dx * dx + dy * dy - 0.35f);
                pixels[i] = new Color(
                    Mathf.Clamp01(c.r * vignette),
                    Mathf.Clamp01(c.g * vignette),
                    Mathf.Clamp01(c.b * vignette), 1f);
            }
        }

        private static Color Darken(Color color, float factor)
        {
            return new Color(color.r * factor, color.g * factor, color.b * factor, 1f);
        }

        private static void EiffelSilhouette(Canvas canvas, int centerX, int baseY)
        {
            Color iron = DesignSystem.Hex(0x54371F);
            // Piliers courbes (triangles évidés par le ciel au centre).
            canvas.FillTriangle(centerX - 44, baseY, centerX - 12, baseY,
                centerX - 7, baseY + 62, iron);
            canvas.FillTriangle(centerX + 12, baseY, centerX + 44, baseY,
                centerX + 7, baseY + 62, iron);
            canvas.FillTriangle(centerX - 20, baseY + 58, centerX + 20, baseY + 58,
                centerX, baseY + 118, iron);
            canvas.FillRect(centerX - 24, baseY + 54, 48, 7, iron);
            canvas.FillRect(centerX - 13, baseY + 92, 26, 6, iron);
            canvas.FillTriangle(centerX - 4, baseY + 112, centerX + 4, baseY + 112,
                centerX, baseY + 138, iron);
            canvas.FillCircle(centerX, baseY + 140, 4, DesignSystem.PremiumGold);
            var rng = new System.Random(99);
            for (int i = 0; i < 12; i++)
                canvas.FillCircle(centerX + rng.Next(-16, 17),
                    baseY + 12 + rng.Next(0, 104), 2, DesignSystem.Hex(0xFFD98A));
        }

        private static void HaussmannSilhouette(Canvas canvas, int x, int baseY)
        {
            canvas.FillRect(x, baseY, 60, 62, DesignSystem.Hex(0xE8D9B8));
            canvas.FillTriangle(x - 3, baseY + 62, x + 63, baseY + 62,
                x + 30, baseY + 88, DesignSystem.Hex(0x5A6B7E));
            var rng = new System.Random(x * 3 + 7);
            for (int wy = baseY + 10; wy < baseY + 54; wy += 15)
                for (int wx = x + 7; wx < x + 52; wx += 14)
                    canvas.FillRect(wx, wy, 7, 9,
                        rng.NextDouble() < 0.6
                            ? DesignSystem.Hex(0xFFD9A0) : DesignSystem.Hex(0x2E3A52));
        }

        private static void NyBuilding(Canvas canvas, int x, int baseY,
            int width, int height, Color body)
        {
            canvas.FillRect(x, baseY, width, height, body);
            canvas.FillRect(x + width / 4, baseY + height, width / 2, 12, body);
            var rng = new System.Random(x * 5 + height);
            for (int wy = baseY + 9; wy < baseY + height - 8; wy += 13)
                for (int wx = x + 5; wx < x + width - 6; wx += 11)
                    if (rng.NextDouble() < 0.75)
                        canvas.FillRect(wx, wy, 6, 7, DesignSystem.Hex(0xBFE0F2));
        }

        private static void TaxiSilhouette(Canvas canvas, int x, int baseY)
        {
            Color yellow = DesignSystem.Hex(0xFFC61A);
            canvas.FillRect(x, baseY + 8, 64, 20, yellow);
            canvas.FillRect(x + 12, baseY + 26, 38, 16, DesignSystem.Hex(0x2E4A66));
            canvas.FillRect(x + 10, baseY + 40, 42, 6, yellow);
            canvas.FillRect(x + 24, baseY + 46, 16, 8, DesignSystem.Hex(0xFFF3C4));
            for (int i = 0; i < 6; i++)
                canvas.FillRect(x + 4 + i * 10, baseY + 14, 9, 6,
                    i % 2 == 0 ? DesignSystem.Hex(0x1E1E24) : DesignSystem.SoftWhite);
            canvas.FillCircle(x + 14, baseY + 8, 8, DesignSystem.Hex(0x1E1E24));
            canvas.FillCircle(x + 50, baseY + 8, 8, DesignSystem.Hex(0x1E1E24));
            canvas.FillCircle(x + 14, baseY + 8, 3, DesignSystem.Hex(0xC9D2DE));
            canvas.FillCircle(x + 50, baseY + 8, 3, DesignSystem.Hex(0xC9D2DE));
        }

        private static void Peak(Canvas canvas, int x, int baseY, int width, int height, Color color)
        {
            canvas.FillTriangle(x, baseY, x + width, baseY, x + width / 2, baseY + height, color);
            canvas.FillTriangle(x + width / 2 - width / 7, baseY + height * 3 / 4,
                x + width / 2 + width / 7, baseY + height * 3 / 4,
                x + width / 2, baseY + height, DesignSystem.SoftWhite);
        }

        private static void Castle(Canvas canvas, int x, int baseY, Color color)
        {
            canvas.FillRect(x, baseY, 64, 62, color);
            canvas.FillRect(x - 14, baseY, 20, 88, color);
            canvas.FillRect(x + 58, baseY, 20, 88, color);
            canvas.FillTriangle(x - 16, baseY + 88, x + 8, baseY + 88, x - 4, baseY + 118,
                DesignSystem.ElectricCyan);
            canvas.FillTriangle(x + 56, baseY + 88, x + 80, baseY + 88, x + 68, baseY + 118,
                DesignSystem.ElectricCyan);
            canvas.FillTriangle(x + 8, baseY + 62, x + 56, baseY + 62, x + 32, baseY + 96,
                DesignSystem.ElectricCyan);
            canvas.FillRect(x + 24, baseY, 16, 30, DesignSystem.Hex(0xFFE9A8));
        }

        private static void Chalet(Canvas canvas, int x, int baseY, Color body, Color roof)
        {
            canvas.FillRect(x, baseY, 62, 44, body);
            canvas.FillTriangle(x - 6, baseY + 44, x + 68, baseY + 44, x + 31, baseY + 74, roof);
            canvas.FillRect(x + 10, baseY + 14, 14, 16, DesignSystem.Hex(0xFFE9A8));
            canvas.FillRect(x + 38, baseY + 14, 14, 16, DesignSystem.Hex(0xFFE9A8));
            canvas.FillRect(x - 6, baseY + 44, 74, 6, DesignSystem.SoftWhite);
        }

        private static void GiantTree(Canvas canvas, int centerX, int baseY)
        {
            canvas.FillRect(centerX - 5, baseY, 10, 26, DesignSystem.Hex(0x6B4423));
            canvas.FillTriangle(centerX - 42, baseY + 18, centerX + 42, baseY + 18,
                centerX, baseY + 78, DesignSystem.Hex(0x166534));
            canvas.FillTriangle(centerX - 32, baseY + 52, centerX + 32, baseY + 52,
                centerX, baseY + 104, DesignSystem.Hex(0x1E7A46));
            canvas.FillTriangle(centerX - 21, baseY + 84, centerX + 21, baseY + 84,
                centerX, baseY + 128, DesignSystem.Hex(0x2F9E44));
            var rng = new System.Random(42);
            Color[] bulbs = { DesignSystem.CoralRed, DesignSystem.PremiumGold, DesignSystem.ElectricCyan };
            for (int i = 0; i < 18; i++)
            {
                int y = baseY + 30 + rng.Next(0, 84);
                int spread = Mathf.Max(4, (baseY + 128 - y) / 3);
                canvas.FillCircle(centerX + rng.Next(-spread, spread + 1), y, 3, bulbs[i % 3]);
            }
            canvas.FillCircle(centerX, baseY + 134, 6, DesignSystem.PremiumGold);
        }

        private static void DarkTree(Canvas canvas, int centerX, int baseY, int height)
        {
            canvas.FillRect(centerX - 6, baseY, 12, height / 2, DesignSystem.Hex(0x2E2118));
            canvas.FillCircle(centerX, baseY + height * 3 / 4, height / 3,
                DesignSystem.Hex(0x14532D));
            canvas.FillCircle(centerX - height / 5, baseY + height * 3 / 5, height / 4,
                DesignSystem.Hex(0x1E5B34));
        }

        private static void Mushroom(Canvas canvas, int centerX, int baseY, int size, Color cap)
        {
            canvas.FillRect(centerX - size / 6, baseY, size / 3, size * 3 / 4,
                DesignSystem.Hex(0xF2E8D8));
            canvas.FillEllipse(centerX, baseY + size * 3 / 4, size, size / 2, cap);
            canvas.FillCircle(centerX - size / 4, baseY + size * 7 / 8, 4, DesignSystem.SoftWhite);
            canvas.FillCircle(centerX + size / 5, baseY + size * 4 / 5, 3, DesignSystem.SoftWhite);
        }

        private static void Palm(Canvas canvas, int x, int baseY, int height)
        {
            for (int i = 0; i < height; i += 4)
                canvas.FillRect(x + i / 6, baseY + i, 6, 5, DesignSystem.Hex(0x8B5E34));
            int topX = x + height / 6;
            int topY = baseY + height;
            for (int i = 0; i < 6; i++)
            {
                float angle = i / 6f * Mathf.PI * 2f;
                canvas.FillEllipse(topX + Mathf.RoundToInt(Mathf.Cos(angle) * 24f),
                    topY + 6 + Mathf.RoundToInt(Mathf.Sin(angle) * 7f),
                    40, 9, DesignSystem.Hex(0x1F9D66));
            }
        }

        private static void Temple(Canvas canvas, int x, int baseY)
        {
            Color stone = DesignSystem.Hex(0x9A8B6F);
            canvas.FillRect(x, baseY, 104, 20, stone);
            canvas.FillRect(x + 14, baseY + 20, 76, 18, Darken(stone, 0.85f));
            canvas.FillRect(x + 28, baseY + 38, 48, 18, stone);
            canvas.FillRect(x + 38, baseY + 56, 28, 24, Darken(stone, 0.9f));
            canvas.FillRect(x + 46, baseY + 58, 12, 18, DesignSystem.PremiumGold);
            canvas.FillCircle(x + 52, baseY + 92, 7, DesignSystem.PremiumGold);
        }

        private static void Building(Canvas canvas, int x, int baseY, int width, int height,
            Color neon)
        {
            canvas.FillRect(x, baseY, width, height, DesignSystem.Hex(0x1B2340));
            var rng = new System.Random(x * 7 + height);
            for (int wy = baseY + 10; wy < baseY + height - 8; wy += 14)
                for (int wx = x + 6; wx < x + width - 6; wx += 12)
                    if (rng.NextDouble() < 0.62)
                        canvas.FillRect(wx, wy, 7, 5,
                            rng.NextDouble() < 0.3 ? neon : DesignSystem.Hex(0xFFD9A0));
            canvas.FillRect(x, baseY + height - 4, width, 4, neon);
        }

        private static void Lighthouse(Canvas canvas, int x, int baseY)
        {
            canvas.FillRect(x, baseY, 26, 84, DesignSystem.SoftWhite);
            canvas.FillRect(x, baseY + 26, 26, 18, DesignSystem.Hex(0xE63946));
            canvas.FillRect(x, baseY + 58, 26, 16, DesignSystem.Hex(0xE63946));
            canvas.FillRect(x + 3, baseY + 84, 20, 14, DesignSystem.Hex(0xFFE9A8));
            canvas.FillTriangle(x - 3, baseY + 98, x + 29, baseY + 98, x + 13, baseY + 116,
                DesignSystem.Hex(0xE63946));
        }

        private static void SnowDots(Canvas canvas, int count)
        {
            var rng = new System.Random(1234);
            for (int i = 0; i < count; i++)
                canvas.FillCircle(rng.Next(4, Width - 4), rng.Next(50, Height - 6),
                    rng.Next(2, 4), new Color(1f, 1f, 1f, 0.92f));
        }

        private static void Fireflies(Canvas canvas, int count)
        {
            var rng = new System.Random(777);
            for (int i = 0; i < count; i++)
                canvas.FillCircle(rng.Next(6, Width - 6), rng.Next(52, Height - 20),
                    3, DesignSystem.Hex(0xB6FF8A));
        }

        private static void RainLines(Canvas canvas, int count, Color color)
        {
            var rng = new System.Random(999);
            for (int i = 0; i < count; i++)
            {
                int x = rng.Next(4, Width - 10);
                int y = rng.Next(70, Height - 24);
                for (int j = 0; j < 13; j++) canvas.Blend(x + j / 3, y + j, color);
            }
        }

        private static void SandStreaks(Canvas canvas, int count)
        {
            var rng = new System.Random(555);
            for (int i = 0; i < count; i++)
            {
                int x = rng.Next(4, Width - 40);
                int y = rng.Next(58, Height - 30);
                canvas.FillRect(x, y, 26, 2, new Color(1f, 0.85f, 0.55f, 0.55f));
            }
        }

        private static void Embers(Canvas canvas, int count)
        {
            var rng = new System.Random(31337);
            for (int i = 0; i < count; i++)
                canvas.FillCircle(rng.Next(4, Width - 4), rng.Next(48, Height - 10),
                    rng.Next(2, 4), DesignSystem.Hex(0xFF8A3D));
        }

        /// <summary>Mini canvas raster (origine bas-gauche, comme Texture2D).</summary>
        private class Canvas
        {
            public readonly Color[] Pixels;
            private readonly int _width;
            private readonly int _height;

            public Canvas(int width, int height)
            {
                _width = width;
                _height = height;
                Pixels = new Color[width * height];
            }

            public void Blend(int x, int y, Color color)
            {
                if (x < 0 || x >= _width || y < 0 || y >= _height) return;
                int index = y * _width + x;
                Color under = Pixels[index];
                float a = color.a;
                Pixels[index] = new Color(
                    color.r * a + under.r * (1f - a),
                    color.g * a + under.g * (1f - a),
                    color.b * a + under.b * (1f - a), 1f);
            }

            public void FillRect(int x, int y, int width, int height, Color color)
            {
                for (int py = y; py < y + height; py++)
                    for (int px = x; px < x + width; px++)
                        Blend(px, py, color);
            }

            public void FillCircle(int centerX, int centerY, int radius, Color color)
            {
                FillEllipse(centerX, centerY, radius * 2, radius * 2, color);
            }

            public void FillEllipse(int centerX, int centerY, int width, int height, Color color)
            {
                float rx = width * 0.5f;
                float ry = height * 0.5f;
                for (int py = centerY - height / 2; py <= centerY + height / 2; py++)
                    for (int px = centerX - width / 2; px <= centerX + width / 2; px++)
                    {
                        float dx = (px - centerX) / rx;
                        float dy = (py - centerY) / ry;
                        if (dx * dx + dy * dy <= 1f) Blend(px, py, color);
                    }
            }

            public void FillTriangle(int x1, int y1, int x2, int y2, int x3, int y3, Color color)
            {
                int minX = Mathf.Min(x1, Mathf.Min(x2, x3));
                int maxX = Mathf.Max(x1, Mathf.Max(x2, x3));
                int minY = Mathf.Min(y1, Mathf.Min(y2, y3));
                int maxY = Mathf.Max(y1, Mathf.Max(y2, y3));
                float denominator = (y2 - y3) * (x1 - x3) + (x3 - x2) * (y1 - y3);
                if (Mathf.Abs(denominator) < 0.001f) return;
                for (int py = minY; py <= maxY; py++)
                    for (int px = minX; px <= maxX; px++)
                    {
                        float a = ((y2 - y3) * (px - x3) + (x3 - x2) * (py - y3)) / denominator;
                        float b = ((y3 - y1) * (px - x3) + (x1 - x3) * (py - y3)) / denominator;
                        float c = 1f - a - b;
                        if (a >= 0f && b >= 0f && c >= 0f) Blend(px, py, color);
                    }
            }
        }
    }
}
