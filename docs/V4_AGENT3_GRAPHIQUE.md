# V4 — Agent 3/6 Graphique / Personnages

Périmètre respecté : `Characters/*`, `Tracks/*` (sauf `ObstacleView.cs`),
`Core/GameBootstrap.cs`, `Editor/UrpSetup.cs`, ce rapport. Aucun commit.
Dépenses : 0. Rien de simulé présenté comme réel : chaque voie
d'obtention ci-dessous est branchée sur les données/APIs existantes.

## 1. Bibliothèque personnages / tenues évolutive

Nouveaux fichiers :

- `Characters/WardrobeCatalog.cs` (823 l.) — catalogue + état + économie.
- `Characters/WardrobeGeometry.cs` (572 l.) — géométrie 3D des tenues/accessoires.
- `Characters/HeroPreviewRig.cs` (254 l.) — aperçu 3D rotatif héros.
- `Tracks/CircuitPreviewRig.cs` (193 l.) — aperçu 3D fidèle circuits.

Contenu réel :

- **35 tenues** = 5 héros × 7 thèmes (classique, futuriste, sport, hiver
  polaire, Noël, tropical, légendaire), générées depuis des gabarits :
  ajouter un thème = 1 gabarit + 1 builder géométrie ; ajouter un héros
  = automatique via `CharacterCatalog`. Ids stables `outfit:<héros>:<thème>`.
- **8 accessoires** compatibles 5 héros, 4 emplacements (tête, visage,
  cou, dos) : lunettes étoile, visière néon, couronne dorée, chapeau
  d'explorateur, collier gemme, écharpe de héros, ailes d'ange,
  jetpack cadeau.
- **Raretés toutes représentées et toutes obtenables réellement** :
  - Gratuit : Classique + chapeau d'explorateur (possédés d'office).
  - Rare : Sport 400★, Hiver 550★, accessoires 300–350★ (ou cadeaux, ~1 = 4★).
  - Premium : Tropical 600★, visière 450★ — inclus Club Frost
    (`PremiumAccess.IsClub`, droit lu en direct, jamais persisté) **ou**
    achetable en étoiles : pas de paywall simulé.
  - Légendaire : tenue 2 500★, couronne 1 800★, ailes 2 200★.
  - Saisonnier : Noël 700★, jetpack 800★ — vente du 15 nov. au 6 jan.
    (UTC, fenêtre testée aux bornes), possédé ensuite pour toujours.
  - Missions : Futuriste par héros (ids réels `MissionManager` :
    `run_500`, `nearmiss_75`, `jumps_100`, `ability_25`, `gifts_400`),
    écharpe de héros (`distance_10000`) — débloqués quand la mission est
    réclamée (`SaveData.MissionsClaimed`), **pas à vendre**.
- **Achats** débités par `EconomyManager.SpendStars/SpendGifts`
  (prix affiché = prix débité), refus motivés par `WardrobeBlock`
  (saison fermée, mission incomplète, solde insuffisant…).
- **Persistance** sans toucher `SaveManager` (hors périmètre) : clés
  `v4:own:/equip:/equipacc:/fav:` dans `SaveData.OwnedSkins` (même
  pattern que les clés `frost:` de `CharacterManager`) +
  `SaveManager.Save()`. Équipement, favoris et possession survivent au
  redémarrage ; un droit Club expiré replie sur Classique sans effacer
  le choix.
- **Équipement immédiat** : `TryEquipOutfit/TryEquipAccessory` sauvent
  puis reconstruisent le modèle vivant (`CharacterManager.RefreshModel`)
  si le héros est affiché ; tout `HeroFactory.Create` ultérieur applique
  tenue + accessoires effectifs (course, accueil, sélection, portraits —
  clé de cache portrait mise à jour en conséquence).
- **Essayage** : `BeginTryOn(héros, tenue, accessoires)` pose un état de
  session (jamais persisté, aucun achat, tenue non possédée autorisée)
  lu par `HeroFactory` avant l'équipement sauvegardé ; `EndTryOn`
  restaure. L'équipement, lui, exige la possession.
- **Aperçu 3D rotatif** : `HeroPreviewRig.Create(camera)` +
  `Show(héros, skin, outfitId, accessoryIds)` — vrai modèle
  `HeroFactory` explicite (sans toucher sauvegarde/essayage),
  auto-rotation, `Drag(deltaPixels)`, `ZoomBy(pinch)`, piédestal +
  anneau accent, trio de lumières dédié layer 30. **Héros entièrement
  visible** : distance caméra calculée sur les bounds réels des
  renderers (chapeau/cape/ailes compris), marge 16 %, recalculée à
  chaque changement. `HeroFactory.Create(héros, skin, outfitId, accIds)`
  est aussi disponible pour les fiches.
- **Aucun recoloriage présenté comme nouveau** : chaque thème a une
  silhouette 3D distincte attachée au rig animé (bandeau+dossard
  numéroté, col fourrure+cache-oreilles, chapeau de paille+lei,
  bonnet+guirlande+hotte cadeau, visière+cœur énergétique+propulseurs,
  halo+cape+gemme étoile…), pièces listées dans
  `OutfitDefinition.PiecesFr/En` pour la fiche. Les pièces signature
  incompatibles du héros sont masquées (chapeau sous bonnet, sac sous
  cape) ; visage/cheveux/barbe jamais couverts (visières sur le front).

API pour l'agent UI (aucune fausse carte nécessaire) :
`WardrobeCatalog.OutfitsFor(héros, thème?, rareté?, favoris?)`,
`AccessoriesFor(slot?, favoris?)`, `IsOwned/IsEquipped/IsFavorite`,
`UnlockBlock(def, monnaie)`, `TryUnlockOutfit/Accessory(id, monnaie)`,
`TryEquipOutfit/TryEquipAccessory/UnequipAccessory`, `ToggleFavorite`,
`BeginTryOn/EndTryOn`, événement `OnChanged`. Textes FR/EN, prix,
rareté, thème, mission et fenêtre de saison sont dans les définitions.

## 2. Qualité visuelle premium

- Héros entièrement visibles en aperçu (cadrage bounds, ci-dessus) ;
  portraits tête+épaules inchangés mais désormais en tenue équipée.
- Visages/dos : géométrie vestiaire pensée dos caméra (cape, hotte,
  propulseurs, ailes, écharpes dorsales, anneau d'aura) et face
  présentation (dossard, gemme, cœur, guirlande) ; rien sur les yeux.
- Lumière/ombres/profondeur : trio dédié aperçu (clé chaude ombres
  douces, fill froid, rim cyan) isolé layer 30, exclu des lumières de
  scène dans `GameBootstrap` (comme le layer portrait 31) pour ne pas
  dépasser le budget URP de 3 lumières additionnelles/objet.
- URP (`UrpSetup`) : distance d'ombre 48 → 42 m — le brouillard
  commence à 30–42 m, les ombres au-delà étaient invisibles ; la même
  shadow map 2048 couvre une zone plus courte = ombres de contact
  héros/décor plus nettes, coût inchangé.

## 3. Circuits : aperçus fidèles + météo stricte

- `CircuitPreviewRig` : miniature rotative (×0,30) du **vrai segment**
  (`CreateSegmentAtDistance` à `CircuitCatalog.PreviewDistance` :
  château de glace, marché de Noël, arche de racines, phare, pont
  dangereux, grotte de cristal…), même décor vraie 3D, mêmes
  matériaux, mêmes particules météo que la course. Fond = ciel du
  circuit. Drag/zoom/auto-rotation comme l'aperçu héros.
- **Météo stricte V4, sans exception** : `EnvironmentZones.SanitizeSnow`
  est le point de passage unique — tout profil Snow demandé hors
  Royaume de glace / Village de Noël (mode OWNER `WeatherMode.Snow`,
  override outil `SetWeatherOverride`, zone tunnel) est remplacé par la
  météo signature du circuit. Avant, un forçage OWNER pouvait mettre de
  la neige partout ; ce n'est plus possible.
- Décor : les Montagnes fantastiques portaient de la neige de décor
  (chapeaux de pics, pins d'altitude enneigés, toit de refuge) hors
  circuit enneigé → remplacés par roche cristalline pâle, mousse
  d'altitude et couronne de pin ; fiche circuit corrigée
  (« Pics de cristal »). Plus aucun `Snow` dans
  `CircuitEnvironmentBuilders.cs`.
- Neige ambiante globale (`GameBootstrap`) : pilotée à la distance
  courante (`GetTrackWeatherAt`, neige occasionnelle du village par
  périodes enfin respectée par ce chemin) + garde `SnowAllowed` en
  défense en profondeur. Les particules de segment étaient déjà
  pilotées par le profil (désormais sanitizé) ; l'overlay tempête du
  directeur exigeait déjà `HasSnow`.

## 4. Performance renderers (sans régression)

- `HeroFactory.OptimizeHeroRenderers` : petites pièces (< 9 cm :
  reflets, grelots, gemmes) et matériaux transparents ne projettent
  plus d'ombre (invisible, mais chaque caster coûte un draw dans la
  shadow map) ; pièces maîtresses inchangées, ancrage au sol préservé.
  `allowOcclusionWhenDynamic = false` sur le héros (jamais culled une
  frame en menu).
- Tenues : 10–22 renderers, matériaux partagés `MaterialLibrary`,
  petites pièces sans ombre portée. Aperçus : un seul modèle/segment à
  la fois, détruit au changement ; segment déjà fusionné par
  `EnvironmentMeshMerger` comme en course.
- Aucune allocation par frame ajoutée (état vestiaire lu à la
  construction du modèle, pas en `Update`).

## Preuves

- Contrôles statiques : équilibrage accolades/parenthèses des 10
  fichiers touchés = 0 ; toutes les APIs référencées vérifiées présentes
  (`MaterialLibrary.*`, `PrimitiveBuilder.*`, `GameManager`,
  `CharacterManager.RefreshModel/PreviewCharacterId`,
  `PremiumAccess.IsClub`, `EconomyManager.Spend*`) et compatibles avec
  les stubs `tools/validation` (Time/Input/Bounds/Light/Camera…).
- Extraction logique du catalogue livré : 7 thèmes × 5 héros = 35
  tenues, 6 raretés couvertes, 8 accessoires / 4 emplacements, fenêtre
  de saison vérifiée aux 6 bornes (14/15 nov., 25 déc., 6/7 jan., juin).
- `grep Snow CircuitEnvironmentBuilders.cs` : 0 occurrence.
- Diff périmètre : 6 fichiers modifiés (+183/−48) + 4 nouveaux fichiers
  (+ .meta) + `HeroPortraitProvider.cs` (clé cache) + ce rapport.

## Limites honnêtes / à valider par le coordinateur

- **Pas de compilation Unity ni de test appareil dans cette session** :
  aucun compilateur C# sur la machine (`tools/validation/validate.sh`
  échoue sur « aucun compilateur », pas sur le code). À lancer par le
  coordinateur : `validate.sh`, build, captures aperçu héros (7 thèmes
  × 5 héros, face/dos) et aperçu des 9 circuits, test Redmi.
- L'UI vestiaire n'est pas dans mon périmètre : l'écran doit brancher
  l'API ci-dessus (grille, favoris, essayage, équipement). En attendant,
  l'équipement par code est fonctionnel et visible en course/accueil.
- Hors périmètre, à corriger par l'agent concerné :
  `Admin/AdminStore.cs:493` peut encore appeler
  `SetAmbientSnow(true)` sur forçage OWNER Snow hors circuits neige —
  écrasé chaque frame par `GameBootstrap` (LateUpdate), donc sans effet
  visible en jeu, mais à aligner sur la règle stricte.
- Les skins 0–2 historiques restent des variantes de palette (prix
  `EconomyManager`) : ils ne sont pas présentés comme des tenues V4 ;
  la bibliothèque V4 est la voie « nouvelles tenues ». Fusionner les
  deux systèmes est une décision produit/coordinateur.
- Prix vestiaire calés sur la grille 3.1 (héros 750–5 000★, skins
  400/1 000★) ; à revalider avec l'économie si les récompenses changent.
