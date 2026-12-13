# FROST RUN 1.3.0 — Performance + polish environnement

## Mesure AVANT (réelle, player Linux 1.2.0, rendu logiciel, 360×640)

Playtest automatisé `-playtest`, fenêtre métriques en course (distance 534 m,
45 checks PASS / 0 FAIL) :

| Système | Renderers actifs |
|---|---:|
| Track (7 segments de zone + obstacles/collectibles/zones) | **2 013** |
| Player (héros + poursuivant) | 138 |
| EffectsManager | 35 |
| GameBootstrap (ciel) | 6 |
| **Total** | **2 192** |

Frame time machine de test : 598 ms moyen (rendu logiciel, **pas un FPS
téléphone**). Les draw calls réels sont inférieurs aux renderers actifs
(frustum culling portrait), mais l'ordre de grandeur est celui-ci.
Particules ambiantes avant : 4 systèmes/segment glace, ~360 particules
vivantes/segment au maximum, bruit CPU sur les 4 couches, aucune coupure
par distance. Ombres : distance 55 m, 4 cascades, casters coupés > 48 m
(décor de zone seulement).

## Mesure APRÈS : à faire dès le retour de la licence Unity

La licence éditeur est inactive sur cette machine depuis ~17h44
(« Token not found in cache », exit 198, y compris sous Xvfb/D-Bus) :
impossible de rebuild le player ni de capturer l'après. Procédure prête :

```bash
Unity -batchmode -quit -projectPath . \
  -executeMethod PereNoelDash.Editor.BuildTools.BuildLinuxPlaytest
cd build/LinuxPlaytest
xvfb-run -a ./FrostRun -perfprobe apres-1.3.0 -screen-width 540 -screen-height 960
xvfb-run -a ./FrostRun -playtest  -screen-width 360 -screen-height 640
```

La sonde `Tracks/PerfProbe.cs` (temporaire, à supprimer avant release)
journalise renderers/draw calls estimés/triangles/ombres par système,
palier de qualité adaptative et taille de palette ; chaque segment créé
journalise aussi `[Perf] segment … renderers A -> B buckets=…`.
Captures avant : `docs/playtest/before-1.3.0/`.

Estimation analytique après (à confirmer par la sonde) : décor
~45-65 renderers/segment proche, ~30-40 au loin (détail/far coupés),
6 segments visibles sur 7 ; obstacles/collectibles fusionnés et culés
au-delà du brouillard ; total estimé **~450-650 renderers actifs**
(contre 2 192), draw calls réels inférieurs (frustum). L'objectif
< 300 draw calls totaux n'est **pas** atteignable dans le seul
périmètre Tracks/Gameplay : Player (138) + EffectsManager (35) sont
hors périmètre, et le décor multi-matériaux plafonne la fusion.
Leviers restants chiffrés : fusion/instancing des personnages
(~-100), shader vertex-color décor (1-3 buckets/segment, ~-200,
nécessite validation runtime), ou GPU instancing global avec
SRP Batcher désactivé (à mesurer sur appareil).

## Techniques appliquées (génériques, réutilisables V2.0)

- **EnvironmentMeshMerger** réécrit : scopes racine + `Anim_` (fusion
  locale, animation préservée), quantification palette partagée
  (couleur HSV, émission, metallic/smoothness) avec cache statique
  inter-segments/circuits, guirlandes pulsantes remappées 8→4 phases,
  tier `MergedDetail_` (petites pièces), `MergedFar_` sans ombre,
  chunking 58 k sommets, pièces à script/multi-matériaux exclues.
  Appliqué au décor, aux obstacles (badge exact à part) et aux
  collectibles (groupe Visual).
- **DecorCulling** (nouveau, Tracks) : décor masqué au-delà du
  brouillard, Far_ > 72 m, détail > 42 m, ombres > 42 m (modes
  d'origine restaurés), particules par distance (plein < 35 m,
  moitié < 55 m, coupées au-delà) × budget adaptatif. Consommé par
  SegmentSpawner (tous circuits) et EnvironmentDirector (zones).
- **TrackManager** : items masqués tant qu'ils sont dans le
  brouillard opaque (spawn horizon ~110-120 m), badge masqué > 58 m,
  matériaux de marqueurs cachés. Pooling existant vérifié (obstacles,
  collectibles, zones, segments, décors de zone).
- **AdaptiveQuality** (nouveau, Core) : FPS glissant (EMA écrêtée),
  4 paliers renderScale 1/0,90/0,80/0,68, MSAA x4/x4/x2/x2, ombres
  48/40/32/24 m, particules 100/75/50/30 %, culling resserré,
  bloom réduit aux paliers bas. Descente 1,5 s > 19 ms, remontée
  prudente 6 s < 13,5 ms + cooldown 8 s, palier initial selon
  l'appareil.
- **UrpSetup** : ombres 48 m, 2 cascades (split 0,22), lumières
  additionnelles max 3. Appliqué au prochain build (EnsureProject
  relance le setup) ; AdaptiveQuality impose aussi 48 m au runtime.
- **Particules** : budgets réduits (neige max 90+110+24+45 par
  segment contre 130+140+36+65), bruit CPU réservé aux couches
  proches, `cullingMode = Pause`.

## Météo pilotable (V2.0)

`EnvironmentZones.WeatherProfile` (précipitations + intensités) par
zone et par circuit, override public `SetWeatherOverride` pour
l'équipe circuits/météo. Neige uniquement circuits/zones neige :
les touches néon/jungle/désert n'ont plus de neige, tunnel atténué
(0,35), pluie/sable/étincelles/pollen prêts. La neige ambiante
globale (EffectsManager) est pilotée par ce profil depuis
GameBootstrap (ré-application en LateUpdate car EffectsManager
réactive sa neige dans son Update — à retirer quand il lira le
profil lui-même). L'overlay tempête ne s'applique que si la météo
prévoit de la neige.

## Polish environnement

- Tempête : overlay fog en rafales (start 7-14 m, end 38-52 m qui
  respirent), couleur blanc-bleu lumineuse, ambiance refroidie,
  fondu d'entrée/sortie — après le fog de PowerUpManager
  (DefaultExecutionOrder 500).
- Train arrivant plus imposant : gyrophares 0,30→0,44, faisceau
  1,05×4,6 → 1,55×6,2 plus lumineux, phare central émissif + anneau
  doré, « ! » plus grand.
- Ciel nuit plus profonde : zénith assombri (0,45→0,64 vers noir),
  étoiles 1,25→1,45, halo lunaire renforcé, horizon inchangé
  (lisibilité), far clip 160→140.
- Emprise HUD haut réduite : badge SAUTE/GLISSE/ESQUIVE échelle
  0,84, hauteurs abaissées, échelle distance plafonnée 1,28 ;
  portail de zone ×0,94/×0,90, arche guirlande ×0,92 en hauteur.

## Validation

- Compilation C# contre stubs : **0 erreur** (Roslyn embarqué Unity,
  hors `Editor/CharacterShowcase.cs` d'un autre agent, qui utilise
  `Texture2D.ReadPixels` absent des stubs).
- Compilation Unity réelle / playtest après / captures après :
  **bloqués par la licence éditeur inactive** (voir procédure).
- Aucun FPS téléphone revendiqué. Aucune fonctionnalité supprimée.

## Mesure APRÈS — intégration 3.0.0 (13 décembre 2026, QA indépendante)

Player Linux 3.0.0, rendu logiciel (pas un FPS téléphone) :

- **PerfProbe** `-perfprobe apres-3.0.0` 540×960, circuit Montagnes
  fantastiques, 28 échantillons : renderers actifs **médiane 1 018,
  max 1 241** (avant : 2 192). Détail snapshot max : obstacles 393,
  collectibles 327, décor non fusionné 162, personnage joueur 138,
  décor animé 117, particules 55, décor fusionné 34, far 8, autre 7.
  Triangles 249 142, shadow casters 166, particules vivantes 294,
  palier qualité adaptative 3 (rendu logiciel très lent).
- **Playtest étendu** fenêtre métriques : 360×640 → **1 275 renderers
  actifs** (Track 932 contre 2 013 avant, Chaser 166, Player 138,
  EffectsManager 35, GameBootstrap 4), frame time moyen machine de
  test 111,8 ms contre 598 ms avant ; 540×960 → 1 150 actifs,
  152,1 ms. Rendu logiciel : aucun FPS téléphone déduit.
- **Honnêteté** : l'estimation analytique 450–650 n'est **pas**
  atteinte ; obstacles + collectibles (720 au snapshot max) dominent.
  Les « draw calls estimés » de la sonde = renderers actifs (ni
  frustum culling ni SRP Batcher comptés) : les draw calls réels sur
  appareil restent à mesurer. Leviers restants : fusion/instancing
  obstacles-collectibles-personnages, horizon de spawn, shader
  vertex-color décor (voir ci-dessus).
- Log segment corrigé en 3.0.0 : le comptage après fusion retirait
  les pièces détruites en différé (affichait 99 → 108, réel ≈ 53).

## Mesure finale 3.0.0 après décor volumétrique + SSAO (13 décembre 2026)

Player Linux final, rendu logiciel, 540×960 :

- **PerfProbe** `final-3.0.0`, 28 échantillons : renderers actifs
  **médiane 1 006, max 1 272** (avant perf : 2 192 ; mesure
  intermédiaire avant décor volumétrique : médiane 1 018, max 1 241).
  Snapshot max : obstacles 420, collectibles 345, personnage 137,
  décor non fusionné 112, décor animé 103, décor fusionné 74,
  particules 55, détail 12, far 8. Triangles 477 098 (contre
  249 142 avant passe décor : le volume ajouté coûte des triangles,
  pas des renderers, grâce à la fusion), shadow casters 175,
  particules vivantes 98, palier adaptatif 3 sous rendu logiciel.
- **Playtest final** 540×960 : **47 PASS / 0 FAIL**, fenêtre métriques
  1 155 renderers actifs (Track 976, Player 140, EffectsManager 35,
  GameBootstrap 4), frame time moyen machine 185,8 ms. Rendu logiciel :
  aucun FPS téléphone déduit.
- SSAO léger actif paliers 0-1, coupé paliers 2-3. L'objectif
  <300 draw calls réels appareil reste non prouvé ; obstacles +
  collectibles dominent toujours.
