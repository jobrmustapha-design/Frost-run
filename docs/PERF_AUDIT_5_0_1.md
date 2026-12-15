# ELARUSH — Audit performances 5.0.1 (agent 5/6, 15 décembre 2026)

Aucun FPS Redmi revendiqué : pas d'appareil ici, aucun build Unity lancé
(contrainte mémoire partagée). Mesures = player Linux 5.0.0 existant
(rendu logiciel) + audit statique du code. Optimisations appliquées
sans dégradation visuelle visée ; l'effet chiffré « après » exige le
rebuild d'intégration (procédure en bas).

## Mesures AVANT (réelles)

Player `build/LinuxPlaytest/Elarush` (5.0.0, 19h45), `-perfprobe`,
360×640, Xvfb, nice 15, machine chargée par les autres agents :
2 snapshots en 100 s puis arrêt volontaire (le run complet de
28 échantillons aurait monopolisé CPU/RAM partagés).

- Renderers actifs début de course : **1 507 puis 1 551**
  (draw calls estimés sonde = renderers actifs × sous-meshes ;
  frustum culling et SRP Batcher non comptés, donc borne haute).
  À comparer avec prudence : médiane 3.0.0 = 1 006 sur 14 s de
  course ; ici début de course seulement, décor 5.0.0 plus riche.
- Segments de zone construits (log `[Perf] segment`) :
  **71 à 137 renderers après fusion** (409 à 871 avant),
  **52 à 100 buckets**, **177 798 à 342 414 triangles par segment**
  de 20 m. Palette partagée : 64 matériaux après les premiers
  segments. C'est le poste dominant : 6 segments visibles ⇒
  ordre de grandeur 1 à 1,5 M de triangles soumis avant culling
  détail/far (détail masqué > 42 m, far > 72 m, décor > fog).
- Mémoire player Linux : **RSS ≈ 1,06 Go** en course (rendu
  logiciel Mesa inclus, pas transposable tel quel à Android ;
  signale quand même une empreinte élevée : meshes fusionnés
  ~48 o/sommet × centaines de milliers de sommets poolés par
  variante/circuit/zone).
- Historique 3.0.0 (docs/PERF_1.3.0.md) : obstacles 420 +
  collectibles 345 renderers au snapshot max, personnage 137,
  décor fusionné+animé+non fusionné ~289, particules 55 systèmes.
  Objectif < 300 draw calls réels appareil : toujours non prouvé.

## Causes identifiées

1. **Triangles** : primitives 5.0.0 haute résolution appliquées à
   toutes les tailles — sphère 28 seg/18 anneaux ≈ 952 tris,
   blob ≈ 1 064, torus 32×14 = 896, capsule ≈ 660, cône 28 seg
   profil lissé ≈ 800-1 100, boîte arrondie div 6 ≈ 430 — y
   compris ornements de 0,15 m et éclats de pièce.
2. **Buckets items** : le tier « détail » du merger (petites
   pièces < 0,60 m séparées pour DecorCulling) s'appliquait aussi
   aux obstacles/collectibles, dont le culling est global
   (TrackManager) : +1 draw call par matériau partagé entre
   petite et grande pièce, bénéfice nul.
3. **Animations invisibles** : `CollectibleView.Update` (spin/bob/
   pulse) tournait pour tous les items actifs jusqu'à l'horizon
   ~120 m (~la moitié au-delà de 55 m, quelques pixels en fog) ;
   `EnvironmentAnimator.LateUpdate` animait les 7 segments, dont
   3 centrés au-delà de 68 m (détail déjà masqué, fog > 50 %).
4. **Garbage de construction** : `EnvironmentMeshMerger` lisait
   `Mesh.vertices/normals/uv/triangles` (un tableau neuf par accès)
   et reconstruisait la clé palette complète (concaténations +
   `string.Join` des keywords) pour chaque pièce : ~9 Mo de
   garbage estimés par segment de 180-340 k tris, hoquet GC au
   changement de zone/circuit.
5. **Allocations HUD par frame** (non corrigé, fichier UI d'un
   autre agent) : `UIManager.RefreshHud` alloue chaque frame
   distance/cadeaux/étoiles/pièces (`FormatNumber` +
   `Localization.T`) et le libellé de charge, même inchangés ;
   score déjà gardé par changement. À appliquer le même garde
   sur distance (entier), gifts, stars, coins, charge %.
6. Déjà en place et vérifié : pooling items/segments/décors,
   fusion par matériau quantifié, culling fog/far/détail/ombres/
   particules, qualité adaptative 4 paliers (renderScale, MSAA,
   ombres, SSAO, lumières, cascades), SRP Batcher, textures
   procédurales ≤ 512² `Apply(true,true)`, 3 lumières max,
   aucun `GetComponent`/`FindObject`/`Camera.main` répété dans
   les Update chauds (scan statique ; `Camera.main` seulement
   dans des effets ponctuels et le badge tutoriel gardé).

## Optimisations appliquées (5.0.1, cet audit)

| Fichier | Changement | Effet attendu |
|---|---|---|
| `Characters/PrimitiveBuilder.cs` | LOD par taille : sphère/blob/cylindre/cône/capsule ≤ 0,34 m → palier bas, ≤ 0,60 m → moyen, au-delà résolution 5.0.0 inchangée (tête héros 0,68 m en plein) ; torus par diamètre extérieur ; boîte arrondie div 4/5/6 par taille | Sphère 952→572/288 tris, blob 1 064→660/352, torus 896→624/400, capsule ~660→456/320. Bbox/UV/normales lisses inchangés : écart de silhouette sub-pixel aux tailles concernées |
| `Tracks/EnvironmentMeshMerger.cs` | `MergeOptions.SplitDetailTier` (décor oui, gameplay non) ; buffers de lecture réutilisés `GetVertices/GetNormals/GetUVs/GetTriangles(List)` ; stats via `GetIndexCount` ; résolution matériau cachée par instance source | −1 bucket par matériau mixte sur obstacles/collectibles ; garbage de construction segment ~9 Mo → ~0 en régime établi ; sortie fusionnée identique |
| `Tracks/ObstacleFactory.cs`, `Tracks/CollectibleFactory.cs` | `SplitDetailTier = false` corps obstacle + visuel collectible | Voir ci-dessus (pièce étoile : les dorés petite/grande pièce retombent dans les mêmes buckets) |
| `Tracks/CollectibleView.cs` | Animation coupée au-delà de 55 m (phase `_time` conservée) | ~Moitié des Update collectibles évités en course |
| `Tracks/EnvironmentAnimator.cs` | Animation coupée segment centré > 68 m (fonction de `Time.time`, reprise sans saut) | 3 segments sur 7 ne coûtent plus d'animation |
| `tools/validation/UnityEngineStubs.cs` | Signatures stub des API `Get*(List)`/`GetIndexCount` | Validation C# sans Unity à jour |

Validation : compilation Roslyn embarquée Unity de **tous** les
scripts contre les stubs : **0 erreur sur les fichiers de cet
audit** (3 erreurs préexistantes `UiFactory` caretColor/caretWidth/
selectionColor, stubs UI incomplets, agent parallèle). Aucun test
runtime après : rebuild interdit en parallèle.

## Leviers restants (non appliqués, à décider)

- **Instancing/GPU** des pièces étoile (même mesh fusionné, ~70
  instances) : gain potentiel ~200 draw calls, mais refonte du
  pooling/animation/culling items — pas « sûr » sans mesure
  appareil. SRP Batcher rend déjà ces draws bon marché côté CPU.
- **Vertex-color shader décor** : 52-100 buckets/segment → ~5-10,
  mais perd detail/parallaxe par matériau (qualité 3.1/5.0).
- **Héros 137 renderers** : fusion par matériau des pièces non
  articulées par os (chaque os = scope) ; gain ~50-80, risque
  visuel/animation à valider en captures.
- **Halo collectible** : 2 renderers transparents non fusionnés
  par power-up/cadeau doré (anneau + voile) ; le voile alpha 0,10
  est un coût d'overdraw discutable.
- **Ombres collectibles** : les buckets > 0,55 m projettent ;
  couper l'ombre des collectibles économise la passe d'ombre
  proche, au prix d'un ancrage visuel déjà ténu.
- **Culling items tier 0** : `CullDistance` 130 m > fogEnd
  108-135 m selon circuit ; les items entre fogEnd et horizon
  sont déjà masqués par le fog dans la formule
  `min(fogEnd, CullDistance)`, rien à gagner sans pop-in.
- **Mémoire** : pool de décors par variante×circuit×zone jamais
  purgé ; envisager `Resources.UnloadUnusedAssets` au changement
  de circuit et un plafond de variantes poolées.

## Procédure de mesure APRÈS (intégration centrale)

```bash
# Après rebuild LinuxPlaytest (licence éditeur), machine libre :
cd build/LinuxPlaytest
xvfb-run -a ./Elarush -perfprobe apres-5.0.1 -screen-width 540 -screen-height 960
# Comparer : médiane/max renderers, tris, shadow casters,
# logs [Perf] segment (renderers/buckets/tris par segment).
```

Sur Redmi (seule mesure qui compte pour les FPS) : Paramètres →
FPS ON, Auto puis 120, course 2-3 min par circuit (dont Paris/
New York jour, fog 120-135 m), noter FPS moyen/p95, palier
qualité affiché, chauffe. Ne rien revendiquer avant.
