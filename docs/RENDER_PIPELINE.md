# Pipeline de rendu — URP 17.3.0 (état 3.0.0 vérifié)

Décision Mustapha : **URP obligatoire**, style Stylized Cinematic 3D
Premium, qualité adaptative pour protéger 60/90/120 FPS selon l'écran.
Aucun FPS téléphone n'est revendiqué sans mesure sur appareil.

## Configuration réelle

- Unity 6000.3.30f1, URP 17.3.0, Forward, SRP Batcher activé,
  dynamic batching désactivé.
- HDR + color grading HDR, tonemapping ACES, bloom sélectif
  (seuil 0,72, intensité 0,55, scatter 0,62, HQ filtering coupé),
  vignette douce, contraste/saturation, balance des blancs froide,
  aberration chromatique faible pilotée par la vitesse.
- MSAA x4 aux paliers hauts, x2 aux paliers bas ; renderScale
  1 / 0,90 / 0,80 / 0,68 selon AdaptiveQuality.
- Ombres temps réel lumière principale : 2048, soft shadows,
  distance 48/40/32/24 m selon palier, 2 cascades. Lumières
  additionnelles par pixel max 3, sans ombres (rim/fill).
- **SSAO léger** (ajout V3 qualité) : BlueNoise, downsample,
  DepthNormals, normales Low, 4 échantillons, blur Kawase,
  intensité 1,15, rayon 0,045, falloff 65. Actif paliers 0-1,
  coupé paliers 2-3 par AdaptiveQuality.
- Fog linéaire par circuit/zone, ciel procédural, aurores, particules
  météo budgétées et culées par distance/palier.
- Matériaux PBR partagés (MaterialLibrary) : roughness/metallic selon
  surface, glace procédurale albedo/gloss/normales, bois, neige,
  métal doré, transparences contrôlées, émission pulsée quantifiée.
- Fusion statique du décor par matériau/palette, tiers détail/far,
  culling décor/ombres/particules, pooling segments/obstacles/items.
  Pas d'instancing GPU global : SRP Batcher + fusion sont le choix
  mesuré actuel ; l'instancing obstacles/collectibles reste un levier
  si la mesure appareil l'exige.

## Décor volumétrique V3

Sapins/pins d'altitude à branches étagées décalées + neige sur
branches, arbres jungle/géants à canopées multi-volumes, palmiers à
frondes épaisses segmentées, fleurs 3D complètes (tige/feuilles/
pétales/cœur), rochers irréguliers multi-volumes, bannières/drapeaux
épais ondulés, bordures de piste segmentées volumétriques sur tous
les circuits, joints/plaques/marquages épais sur revêtements non-glace.

## Preuves et limites

- Compilation Unity réelle, playtest et captures player Linux sous
  Xvfb (rendu logiciel) : voir `RAPPORT_V4_3.0.0.md`.
- PerfProbe avant/après : voir `PERF_1.3.0.md`. Les renderers actifs
  ont fortement baissé par rapport à 2 192, mais l'objectif <300 draw
  calls réels appareil n'est pas prouvé.
- À mesurer sur téléphone Mustapha : FPS réel 60/90/120, chauffe,
  batterie, mémoire, lisibilité en plein soleil.
