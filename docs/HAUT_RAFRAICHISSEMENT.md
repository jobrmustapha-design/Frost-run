# FROST RUN V3 — Haut rafraîchissement 90 / 120 FPS

Réponse à « Pourquoi pas 90 et 120 FPS ? » : parce que le jeu était
plafonné à 60 en dur (`Application.targetFrameRate = 60` dans
GameBootstrap) et que les seuils de qualité adaptative étaient
calibrés en millisecondes absolues pour 60 Hz. Les deux sont corrigés.
**Aucun FPS sur téléphone n'est revendiqué ici** : tout ce qui suit est
du code + des tests logiques ; la tenue réelle se vérifie sur le
Redmi avec l'overlay FPS (procédure en bas).

## Ce qui est implémenté

| Pièce | Rôle |
|---|---|
| `Core/FrameRatePolicy.cs` | Logique pure (sans Unity, testée) : détection écran → cadences supportées, clamp du choix joueur, seuils relatifs au budget, batterie, régulateur Auto |
| `Core/FrameRateManager.cs` | Runtime : détection `refreshRateRatio` + modes à même résolution, `targetFrameRate`, vSync 0, demande de mode écran si besoin, mesure frame time/p95/travail CPU-GPU, régulation Auto, overlay FPS, API dashboard |
| `Core/AdaptiveQuality.cs` (étendu) | Seuils relatifs au budget (19,0 ms @60 → 12,7 @90 → 9,5 @120), remontée de qualité par marge prouvée ou sonde prudente, palier initial +1 à 120 Hz, dégradation préventive quand la cible monte |
| `UI/FrameRateSettingsPanel.cs` | Réglage joueur autonome (voir plus bas) |

### Détection et frame pacing

- Taux courant : `Screen.currentResolution.refreshRateRatio` ;
  meilleur taux : modes de `Screen.resolutions` à la même résolution.
  Cadences proposées : 60 toujours, 90 si écran ≥ 80 Hz, 120 si
  écran ≥ 110 Hz (un panneau 119,88 Hz compte comme 120 ; un 144 Hz
  est plafonné à 120, choix produit).
- `QualitySettings.vSyncCount = 0` forcé (sinon `targetFrameRate`
  est ignoré sur plusieurs plateformes ; les QualitySettings du
  projet étaient déjà à 0).
- Android : Optimized Frame Pacing déjà activé dans le projet
  (`androidUseSwappy: 1`) — Swappy synchronise la présentation et
  demande le taux cible au système. Si l'écran est dans un mode
  inférieur à la cible alors qu'un mode supérieur existe à cette
  résolution, le manager demande ce mode une fois par changement de
  cible (`Screen.SetResolution`, portables uniquement, jamais dans
  l'éditeur).
- Plus aucun cap 60 codé en dur : une seule assignation
  `Application.targetFrameRate` subsiste, dans FrameRateManager.

### Réglage joueur

Paramètres → barre « Fluidité » en bas de l'écran : **Auto / 60 / 90 /
120** + bouton **FPS ON/OFF** (overlay). Persisté en PlayerPrefs
(`pnd_framerate_mode`, `pnd_fps_overlay`). Les cadences au-dessus de
l'écran sont grisées ; la ligne d'info affiche écran détecté et cible
effective (choix 120 sur écran 90 Hz → cible 90).

Le panneau est **autonome et auto-bootstrapé** (visible uniquement
quand l'état est Settings) plutôt qu'intégré à
`UIManager.BuildSettingsScreen` : cet écran est en refonte
responsive/typographie par une autre équipe et sa carte est pleine.
Quand l'écran Paramètres sera stabilisé, brancher les mêmes boutons
sur `FrameRateManager.SetMode/SetOverlay` et supprimer le panneau.

### Mode Auto

- Démarre à la meilleure cadence supportée, sauf si une session
  précédente a dû baisser (cadence tenable mémorisée,
  `pnd_framerate_auto_last`) ou batterie < 20 % non branchée (→ 60).
- **La qualité absorbe d'abord** : renderScale / MSAA / ombres / post
  / particules / culling (4 paliers AdaptiveQuality) dégradent avant
  de perdre des frames. La cadence ne baisse (120→90→60) que si le
  frame time moyen dépasse 118 % du budget pendant 4 s **au palier
  de qualité maximal**.
- Remontée de cadence uniquement sur **marge prouvée** : temps de
  travail CPU/GPU hors attente vsync (FrameTimingManager ;
  `enableFrameTimingStats` activé dans ProjectSettings) < 72 % du
  budget de la cadence supérieure pendant 20 s. Le frame time mesuré
  sous cap ne prouve rien (il vaut le cap même avec une large marge),
  d'où cette exigence. Si l'appareil ne fournit pas les timings,
  Auto ne remonte pas en session (démarrage à la meilleure mémorisée,
  baisses seulement) : comportement sûr.
- Thermique : pas d'API thermique Android dans Unity. Proxy : après
  2 baisses « perf » dans la session, plus aucune remontée tentée
  (échauffement probable) ; la cadence tenable est mémorisée pour la
  session suivante. iOS gère en plus son propre plafond thermique
  (`adjustIOSFPSUsingThermalState` déjà à 1).
- En manuel (60/90/120), la cadence choisie est respectée : seule la
  qualité absorbe, jamais de baisse de cadence imposée.

### Qualité dynamique pilotée par la cible

- Seuils AdaptiveQuality relatifs au budget (voir tableau ci-dessus).
- Remontée de palier : marge de travail prouvée < 78 % du budget
  pendant 6 s, ou sonde prudente après 14 s de cadence tenue ;
  cooldown doublé (8→64 s max) si une sonde échoue, anti-oscillation.
  (L'ancienne remontée « frame < 13,5 ms » ne pouvait jamais se
  déclencher sous cap 60 : frame mesuré ≈ 16,7 ms en permanence.)
- Décisions de palier uniquement en course (le menu léger ferait
  remonter la qualité juste avant l'effort).
- Cible 120 Hz : palier initial +1 et dégradation préventive d'un
  palier quand la cible monte. 60 Hz reste le socle milieu de gamme.
- EffectsManager (qualité particules) : seuils 24/16 ms devenus
  relatifs au budget (×1,44 / ×0,96 ; à 120 Hz : 12/8 ms).

## Audit deltaTime (gameplay/physique)

Conclusion : **le gameplay était déjà indépendant du framerate** ;
aucune vitesse liée aux FPS trouvée. Vérifié fichier par fichier :

| Système | Verdict |
|---|---|
| TrackManager (défilement, items, boule de neige, collisions par balayage PrevZ) | `dz = vitesse × dt`, spawner piloté en distance — OK à 120 |
| SegmentSpawner | Déplacement en `dz` fourni, recyclage en distance — OK |
| PlayerController (voies, saut, gravité, timers, buffer/coyote en `Time.time`) | Sous-pas d'intégration ≤ 1/60 s : à 120 Hz le pas est plus fin, trajectoires identiques — OK |
| InputManager (swipe dès le seuil, double-tap) | Temps réel (`unscaledTime`), seuils en pixels — OK, réactivité meilleure à 120 |
| ChaserController (poursuite, gap, historique de voie retardée) | Tout en `dt`/exponentiel ; historique 160 échantillons = 1,33 s à 120 Hz pour un retard de 0,32 s — OK |
| PowerUpManager (timers, items directeurs, tempête) | `dt` partout, positions en distance — OK |
| GameManager (vitesse, distance, score, combo) | `dt` + progression en distance — OK |
| HeroAnimator / ChaserModel (procédural, ressorts) | `k = 1−exp(−dt·vitesse)`, phases en `dt`, ressorts à dt plafonné 1/30 (stabilité bas FPS, sans effet à 90/120) — OK |
| EffectsManager, caméra GameBootstrap, CollectibleView, ObstacleView, EnvironmentAnimator | Exponentiels / `Time.time` / `dt` — OK |
| Physique | Aucun Rigidbody/FixedUpdate gameplay : tout est cinématique en Update — rien à re-régler |

Corrections chirurgicales faites (signalées) :

1. `GameBootstrap.Awake` : cap 60 en dur → `FrameRateManager.Ensure()`.
2. `EffectsManager` : seuils qualité particules relatifs au budget.
3. `PlaytestDirector` : métriques enrichies (`cibleHz`, `ecranHz`).
4. `ProjectSettings` : `enableFrameTimingStats: 1` (temps de travail
   CPU/GPU pour la régulation Auto ; coût négligeable).

## Mesure et API

- Overlay FPS (Paramètres → FPS ON) : FPS mesuré, frame ms, p95,
  cible, écran courant/max, palier qualité ; vert ≥ 92 % de la cible.
- `FrameRateManager.DiagnosticsSummary()` : ligne complète pour le
  dashboard owner / les logs playtest. `MeasuredFps`, `FrameMsEma`,
  `FrameMsP95`, `WorkMs`, `TargetFps`, `DisplayHz`, `MaxDisplayHz`,
  événement `OnChanged`.
- Playtest : les frame times étaient déjà collectés
  (`[PlaytestMetrics]` moyenne/p95/max) ; la cible et l'écran y sont
  maintenant journalisés.

## Tests

`tools/logic-tests/FrameRatePolicyTests.cs` : 39 checks (détection,
clamp, seuils, batterie, régulateur : baisse qualité-épuisée,
remontée sur marge, refus sans preuve, thermique). Branchés dans
`Program.cs` + `logic-tests.csproj` (fichier gitignoré : si le csproj
est régénéré, ré-ajouter `FrameRatePolicyTests.cs` et
`Assets/_Project/Scripts/Core/FrameRatePolicy.cs`) ; exécutés hors Unity : **39 OK, 0 échec**
(compilateur Mono embarqué, dotnet absent du PATH sur cette machine).

## Vérification sur le Redmi (à faire, rien n'est revendiqué avant)

1. Installer l'APK de la V3 (coordinateur), ouvrir Paramètres :
   la barre Fluidité doit afficher « Écran 120 Hz » (Redmi Note 12
   Pro 5G = panneau 120 Hz ; si 60 Hz s'affiche, vérifier le réglage
   d'affichage du téléphone : taux de rafraîchissement en 120 Hz,
   pas « adaptatif » bridé par économie d'énergie).
2. Activer **FPS ON**, choisir **120**, lancer une course de 2–3 min :
   overlay vert ≈ 115–120 FPS = tenu ; orange/rouge durable = la
   qualité a dégradé au maximum sans tenir (noter palier affiché).
3. Refaire en **Auto** : doit démarrer à 120, dégrader la qualité
   d'abord, et ne baisser à 90 que si nécessaire ; vérifier dans
   Paramètres la cible effective après la course.
4. Course longue (10 min) en Auto pour l'échauffement : la cadence
   doit se stabiliser (90 stable vaut mieux que 120 qui s'effondre).
5. Noter : FPS moyen/p95 overlay, palier qualité, batterie avant/après.
   C'est cette mesure — pas ce document — qui dira si 120 tient sur
   cet appareil, et à quel palier de qualité.

## Limites connues

- Tenue 90/120 réelle non mesurée (pas d'appareil ici) : le code
  garantit la demande, la régulation et la mesure, pas le résultat.
- Demande de mode écran (`SetResolution`) : comportement variable
  selon constructeur Android ; si le système refuse, Swappy demande
  quand même le taux cible et l'overlay montre la vérité.
- iOS ProMotion : vérifier sur appareil que 120 est bien atteint
  (clé Info.plist éventuelle selon la config Unity) ; non testé.
- Pas d'API thermique Android : proxy par baisses répétées (voir Auto).
- Le panneau Fluidité est temporaire (barre autonome) en attendant la
  stabilisation de l'écran Paramètres par l'équipe UI.
