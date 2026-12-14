# Pipeline de rendu — URP 17.3.0 (refonte graphique 3.1, à valider sur appareil)

Décision Mustapha : **URP obligatoire**, style Stylized Cinematic 3D
Premium, qualité adaptative pour protéger 60/90/120 FPS selon l'écran.
Aucun FPS téléphone n'est revendiqué sans mesure sur appareil.

## Refonte 3.1 (retour Mustapha : 3.0.0 « trop ancienne »)

Diagnostic sur captures Redmi 3.0.0 : éclairage plat (ambiance
trilight écrasante, ombres à 62 % invisibles, fill délavant), bloom
à seuil bas laiteux, fog clair voilant, matières à contraste faible
posterisées par la quantification palette (smoothness 0/0,5/1),
textures étirées par les UV 0..1 du cube Unity, couture UV baveuse
sur toutes les sphères/lathes, silhouettes facettées en menu,
héros « flottant » sans ombre de contact franche.

### Éclairage / post (GameBootstrap + miroir UrpSetup)

- Soleil bas et latéral (42°/-48°), intensité 1,62, ombres douces
  à 84 %, biais resserrés (contact au sol).
- Ambiance trilight divisée ~2, écart ciel/sol creusé : le modelé
  vient du soleil, l'ambiance teinte les ombres par circuit.
- Rim cyan 0,90 ; fill chaud contenu (2,4, portée 8).
- Fog linéaire 30→108 m, couleur assombrie (profondeur en
  silhouettes, plus de voile laiteux).
- Post : ACES, exposition +0,12, contraste 23, saturation 21,
  **LiftGammaGain split-tone** (ombres froides, hautes lumières
  dorées), balance des blancs -6, bloom **sélectif** (seuil 0,88,
  intensité 0,62, scatter 0,70), vignette 0,38, aberration
  chromatique 0,02 au repos pilotée par la vitesse.
- Ciel : zénith approfondi + bande de lueur chaude à l'horizon,
  680 étoiles fines, lune texturée (cratères + terminateur),
  aurore double voile animée en offset UV, cubemap de réflexion
  avec point chaud directionnel aligné sur la lune dorée.

### Matériaux (MaterialLibrary) — 3 couches, 0 draw call en plus

1. Albédos procéduraux à contraste renforcé + bump relevé.
2. **Detail map** partagée 512 (`_DETAIL_MULX2`, albédo + normales)
   sur presque toutes les surfaces.
3. **Parallaxe** (`_PARALLAXMAP`) sur glace/neige/bois/pierre/sable.
- **Clear coat** (shader URP Complex Lit) : yeux/iris humides,
  laqué, cuir, or.
- Nouvelles matières : fourrure à mèches, feuillage à grappes
  (canopées/sapins), pierre à facettes, sable ondulé, herbe.
  Sols/pistes par circuit : rue néon mouillée réfléchissante,
  chemin de terre, dalles, sable tassé, basalte…
- Particules : texture cœur + croix d'étoile (paillettes bloom).

### Géométrie (PrimitiveBuilder)

- Box maison à **UV densité monde** (0,5 tuile/m) ; échelles des
  textures calées (piste de glace, neige) compensées.
- Sphère 24 segments, capsule 18, blob 24 : silhouettes menu nettes.
- Couture UV des lathes corrigée (sommet dupliqué + normales
  soudées par position).

### Fusion décor (EnvironmentMeshMerger)

- Quantification palette affinée : teinte 28 pas, smoothness 0,25.
  Compensation perf : coupure d'ombre des petites pièces 0,40→0,55 u.

### Variantes shader — CRITIQUE

Tous les matériaux sont runtime et activent des keywords
`shader_feature`. `UrpSetup.EnsureShaderVariantReferences` crée des
matériaux de référence dans `Resources/ShaderVariants` (inclus au
build, jamais chargés) pour forcer la compilation des variantes
(`_NORMALMAP`, `_DETAIL_MULX2`, `_PARALLAXMAP`, `_CLEARCOAT`,
`_EMISSION`, `_METALLICGLOSSMAP`, transparents). Sans eux, ces
couches sont absentes sur appareil. Le setup tourne avant chaque
build via `ProjectSetup.EnsureProject`.

## Configuration pipeline

- Unity 6000.3.30f1, URP 17.3.0, Forward, SRP Batcher activé,
  dynamic batching désactivé.
- HDR + color grading HDR, MSAA x4 paliers hauts / x2 bas,
  renderScale 1 / 0,90 / 0,80 / 0,68 selon AdaptiveQuality.
- Ombres principale 2048, distance 48/40/32/24 m, 2 cascades
  (split 0,16 resserré sur le premier plan). Additionnelles par
  pixel max 3, sans ombres (rim/fill).
- **SSAO** : BlueNoise, downsample, DepthNormals, 4 échantillons,
  blur Kawase, intensité 1,45, rayon 0,06. Actif paliers 0-1.
- Fusion statique décor par matériau/palette, tiers détail/far,
  culling, pooling. Pas d'instancing GPU global (choix mesuré).

## Décor volumétrique

Sapins à branches étagées + neige, canopées multi-volumes en
feuillage texturé, palmiers à frondes segmentées, fleurs 3D,
rochers multi-volumes, bannières épaisses ondulées, bordures
segmentées volumétriques, silhouette de forêt lointaine 3 étages.

## Preuves et limites

- 3.1 non compilée ni capturée par l'auteur de la refonte
  (contrainte de mission) : à valider à l'intégration — captures
  menu héros (face/dos), course glace + forêt + néon, sélection,
  PerfProbe draw calls avant/après, FPS/thermique Redmi.
- Objectif <300 draw calls réels appareil toujours non prouvé
  (médiane ~1006 rapportée avant refonte ; la refonte n'ajoute
  aucun renderer, +1 voile d'aurore, mais la palette affinée peut
  ajouter quelques buckets/segment, compensés en passes d'ombre).
