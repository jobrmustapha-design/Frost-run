# FROST RUN — Réactions vocales (V3)

Le héros réagit à voix haute et en texte animé : « Bravo Mustapha ! »,
« Super ! », « Waouh ! », encouragements, super pouvoir, combo, record,
danger, victoire — dans la langue du jeu (FR/EN), avec le prénom du joueur
prononcé quand il l'a renseigné. **100 % hors-ligne** : synthèse vocale
native du téléphone, aucun service cloud, aucune donnée envoyée, aucune
permission Android supplémentaire.

## Fichiers

| Fichier | Rôle |
|---|---|
| `Assets/_Project/Scripts/Services/VoicePhraseBank.cs` | Logique pure (sans Unity) : banque de phrases FR/EN, sélection anti-répétition, prénom, profils de voix par héros, arbitrage `VoiceGate` (priorités/cooldown/file). Testée par `tools/logic-tests/VoiceTests.cs`. |
| `Assets/_Project/Scripts/Services/NativeTts.cs` | Pont TTS natif : Android `TextToSpeech` via `AndroidJavaObject`, iOS via le plugin ci-dessous, éditeur = indisponible (texte seul). |
| `Assets/_Project/Scripts/Services/VoiceReactions.cs` | Service auto-bootstrapé : écoute `GameManager`/`ChaserController`, parle + affiche la pilule de texte animé avec portrait expressif, réglages autonomes (bouton « 🎙 Voix » dans Paramètres + modale). |
| `Assets/Plugins/iOS/FrostRunTts.mm` | Pont iOS `AVSpeechSynthesizer` (compilable uniquement sur Mac/Xcode). |
| `SaveManager.cs` (branchement minimal) | 3 champs additifs dans `SaveData` : `PlayerName`, `VoiceEnabled`, `VoiceVolume` (+ sanitize). Anciennes sauvegardes compatibles. |
| `tools/logic-tests/` (branchement minimal) | `VoiceTests.cs` + 1 ligne dans `Program.cs` + 2 lignes dans le `.csproj`. |

Aucun autre fichier touché : pas de modification d'`UIManager`,
`GameBootstrap` ni `Localization` (chantiers parallèles). Les libellés de
la modale sont en dur FR/EN dans `VoiceReactions.RefreshSettingsTexts` —
à migrer dans `Localization.cs` quand l'écran Paramètres sera stabilisé,
en même temps que l'intégration du bouton/modale dans cet écran (même
démarche que `FrameRateSettingsPanel`).

## Déclencheurs

| Événement jeu | Réaction | Priorité | Cooldown |
|---|---|---|---|
| Départ de course (Countdown → Playing) | `RunStart` « C'est parti, {name} ! » | Normal | — |
| Frôlement (`OnNearMiss`) | `NearMiss` « Ouf, {name} ! » | Normal | 7 s |
| Combo ×3+ qui grimpe (`OnScoreChanged`) | `Combo` | Normal | 6 s |
| Super pouvoir ramassé (`OnPowerUpActivated`) | `PowerUp` | High | 4 s |
| Capacité héros (`OnAbilityActivated`) | `Ability` | Normal | 6 s |
| Cadeau doré (`OnCollect`) | `GoldenGift` | High | 5 s |
| Poursuivant en zone danger (`OnDangerEntered`) | `Danger` « Attention {name}, il arrive ! » | **Critical** | 5 s |
| Poursuivant semé (`OnBecameHidden` après danger) | `Praise` | Low | 8 s |
| Record battu en course (score > record) | `Record` | High | — |
| Palier 1500 pts / 25–35 s sans réaction | `Encouragement` | Low | 10 s |
| Fin de course (`OnGameOver`, différée 1,4 s) | `Victory` si record, sinon `Defeat` | High/Normal | — |
| Crash / capture / pause / retour accueil | **voix coupée**, file vidée | — | — |

## Phrases

12 événements × 5–9 variantes × FR/EN, chaque événement avec variantes
**avec prénom** (« Bravo {name} ! », « Great job, {name}! ») et **sans**
(« Bravo ! », « Awesome! »). Si le prénom est renseigné, ~55 % des phrases
le contiennent ; sinon seules les variantes sans prénom sortent.
Anti-répétition : jamais deux fois la même phrase d'affilée pour un même
événement/langue. Santa préfixe parfois « Ho ho ho ! » (félicitations,
victoire, départ, cadeau doré).

Prénom : saisi dans Paramètres → 🎙 Voix, nettoyé (16 caractères max,
lettres/chiffres/tiret/apostrophe, balises et emoji retirés), persisté
dans `save.json`. Il est prononcé par le TTS et affiché en doré dans la
pilule. Prénom vide = phrases génériques, aucun trou dans le texte.

## Voix par héros

Même voix système, différenciée par pitch/débit (limite honnête du TTS
natif : pas de voix enregistrées par personnage) :

| Héros | Pitch | Débit | Caractère |
|---|---|---|---|
| Niko | 1,18 | 1,08 | jeune, enthousiaste |
| Santa | 0,72 | 0,92 | grave, chaleureux, posé (+ « Ho ho ho ! ») |
| Zia | 1,25 | 1,12 | vive, assurée |
| Kai | 0,95 | 0,95 | calme, posé |
| Amira | 1,10 | 1,05 | déterminée, énergique |

Le héros courant vient de `CharacterManager.SelectedCharacter` (Santa
inclus), repli `GameManager.CurrentHero`.

## Arbitrage audio (ne jamais masquer le gameplay)

- `VoiceGate` : écart global ≥ 1,4 s entre phrases, cooldown par
  événement, file d'attente d'**une** phrase expirant après 2,5 s.
- **Danger (Critical)** interrompt la phrase en cours et vide la file.
- High (record, pouvoir, cadeau doré) interrompt Low (bravo, encouragement),
  attend sinon.
- Crash, capture, pause : `StopVoice()` immédiat — les SFX critiques
  (crash, capture, alertes poursuivant) ne sont jamais couverts.
- Pendant une phrase prononcée, **musique duckée** de 35 %
  (`AudioManager.DuckMusic`), SFX inchangés. Attributs audio Android
  `USAGE_GAME` + `CONTENT_TYPE_SPEECH` : la voix suit le volume média/jeu.
- Victoire/défaite différées de 1,4 s pour laisser respirer le SFX de fin.

## Texte animé + portrait HUD

Pilule centrée à 72 % de hauteur (référence 1080×1920), pop élastique
(`EaseOutBack`), léger wobble, fondu + montée en sortie, prénom en doré,
anneau du portrait coloré par priorité (cyan/or/corail), police adaptative
pour les phrases longues. Portrait expressif via
`HeroPortraitProvider.GetPortraitSprite(hero, 0, 256, expression)` :
Danger/Frôlement → `Fear`, Combo/Pouvoir/Capacité → `Determined`,
Bravo/Record/Victoire/Cadeau doré → `Joy`, sinon `Smile`.

**Synchronisation HeroReactionHud** : s'abonner à
`VoiceReactions.OnReaction` (`VoiceReactionInfo` : événement, texte,
héros, expression, priorité, prénom inclus, parlé ou texte seul). Si le
HUD affiche son propre portrait, passer
`VoiceReactions.ShowPortraitInOverlay = false` pour éviter le doublon
(la pilule garde le texte). API directe : `VoiceReactions.Instance.React(VoiceEvent)`,
`.ReactNow(...)` (hors arbitrage), `.StopVoice()`, `.OpenSettings()`.

## Réglages joueur

Paramètres → bouton « 🎙 Voix » (haut-droite, au-dessus de la carte) →
modale autonome : **prénom**, **voix on/off**, **volume voix** (0–100 %),
**▶ Tester la voix** (« Bravo {prénom} ! », parle même si la voix gameplay
est désactivée : action explicite), statut du moteur (« Voix du téléphone
(hors-ligne) » / indisponible / éditeur). Tout est persisté immédiatement.

## TTS natif : état par plateforme

- **Android** : `android.speech.tts.TextToSpeech` via `AndroidJavaObject`
  (aucun plugin tiers). Init asynchrone (1re phrase mise en attente),
  `setLanguage(fr-FR/en-US)` vérifié : si la langue n'a pas de voix
  installée (`LANG_MISSING_DATA`/`LANG_NOT_SUPPORTED`), repli texte animé
  seul + warning log — jamais de voix dans la mauvaise langue.
  `setPitch`/`setSpeechRate`/volume par utterance (`KEY_PARAM_VOLUME`),
  `QUEUE_FLUSH` (la file est gérée par `VoiceGate`),
  `UtteranceProgressListener` pour l'état « en train de parler ».
  ⚠️ Le code Android est gardé par `#if UNITY_ANDROID && !UNITY_EDITOR` :
  la validation stubs (`tools/validation`, qui définit les deux symboles)
  ne le compile pas. Il a été compile-checké séparément contre des stubs
  aux signatures Unity réelles (0 erreur), mais **la voix réelle n'est
  vérifiable que sur appareil** (Redmi de Mustapha).
- **iOS** : `Assets/Plugins/iOS/FrostRunTts.mm` (`AVSpeechSynthesizer`,
  voix par langue avec repli langue de base, pitch/débit/volume mappés)
  appelé en `DllImport("__Internal")`. Non compilé/testé ici (pas de Mac) :
  au premier build iOS, vérifier que le `.mm` est bien inclus pour iOS
  dans l'Inspector (PluginImporter) et tester sur appareil.
- **Éditeur / Linux / autres** : TTS indisponible, texte animé seul
  (comportement prévu, pas une erreur). C'est aussi le repli si le joueur
  désactive la voix : le texte animé reste affiché.

## Tests effectués

- **Tests logiques** (`tools/logic-tests`, dotnet) : **234 OK, 0 échec**,
  dont 31 voix — banque FR/EN complète, prénom (nettoyage, injection,
  repli), sélection FR/EN, anti-répétition (200 tirages), Santa
  « Ho ho ho », profils héros, priorités, `VoiceGate` (écart global, file,
  expiration, interruptions, cooldown, délai victoire), persistance
  prénom/on-off/volume.
- **Compilation** (`tools/validation/validate.sh`) : **0 erreur dans les
  fichiers voix**. Le script échoue globalement sur 9 erreurs préexistantes
  d'autres chantiers en cours vs stubs (`AdaptiveQuality`,
  `HeroPortraitProvider`, `UiFactory`, `CharacterShowcase`) — hors
  périmètre voix, à résorber par leurs équipes/coordinateur.
- **Branches TTS Android/iOS** compile-checkées séparément (stubs aux
  signatures réelles) : 0 erreur.
- **Capture texte animé** : mode intégré
  `-voice-capture -voice-out <dossier> [-voice-name Mustapha]
  [-voice-lang fr|en] [-voice-event praise|danger|victory|…]`
  (produit `voice-reaction.png` + `voice-settings.png`, sans persistance).
  Non exécuté ici : Unity était occupé par le build d'une autre équipe
  (pas de second Unity sur le même projet). Maquette de contrôle layout
  dans `docs/playtest/voice/maquette-pilule-reaction.png` (proportions
  réelles, portrait placeholder) — elle a révélé et fait corriger le
  débordement des phrases longues (police adaptative).

## Vérification sur appareil (Redmi) — à faire par le coordinateur/Mustapha

1. Installer l'APK, ouvrir Paramètres → 🎙 Voix : statut « Voix du
   téléphone (hors-ligne) », saisir le prénom, ▶ Tester → entendre
   « Bravo Mustapha ! » avec la voix du héros sélectionné.
2. Jouer une course : départ, frôlements, combo, pouvoir, danger
   (la phrase en cours doit être coupée), record, fin de course.
3. Vérifier que crash/capture coupent la voix et que les alertes du
   poursuivant restent audibles par-dessus.
4. Basculer le jeu en EN : phrases et voix en anglais.
5. Si aucune voix : vérifier dans Android → Paramètres → Synthèse vocale
   qu'un moteur (Google TTS) et les voix FR/EN sont installés ; sinon le
   texte animé seul doit s'afficher (repli attendu).
6. Tester chaque héros (pitch/débit) et Santa (« Ho ho ho », voix grave).

## Limites connues / restant

- Voix = TTS système : qualité et timbre dépendent de l'appareil ; les
  héros se distinguent par pitch/débit, pas par des voix d'acteurs.
  Des voix enregistrées par héros seraient un chantier séparé (assets).
- Prononciation du prénom : celle du moteur TTS (un prénom inhabituel
  peut être écorché, rien à faire côté jeu hors orthographe phonétique
  saisie par le joueur).
- iOS non testé (pas de Mac) ; Android non testé sur appareil ici.
- Intégration finale dans l'écran Paramètres d'UIManager + clés
  `Localization` quand l'écran sera stabilisé ; coordination portrait
  avec HeroReactionHud (`ShowPortraitInOverlay`).
- Capture réelle `-voice-capture` à lancer après le prochain build Linux.
