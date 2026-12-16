# ELARUSH — corrective DEV 5.0.2-test (retours Redmi 5.0.1 PRODUCTION)

Date : 2026-12-16. Base : `a848708` (5.0.1 PRODUCTION, SHA-256
`fc918b3e6435813b9d6e1e98889e74102251ba865e8af5759c2c319740f183c5`,
inchangée). Équipe : 6 agents, périmètres disjoints, intégration
séquentielle. Aucune fonctionnalité hors demande.

Livrable DEV séparé : `elarush-5.0.2-test-dev.apk`, package
`com.aimadepractical.perenoeldash.dev`, label **ELARUSH TEST**,
version 5.0.2-test / versionCode 16, targetSdk 36, Release non-debug,
symbole `FROST_DEV`. Installation côte à côte avec la PROD, données et
droits isolés. Procédure : `docs/BUILD_DEV_TEST.md`.

Note captures : les trois captures Redmi annoncées n'étaient pas
présentes comme fichiers exploitables dans le workspace au moment du
travail ; analyse faite sur la description détaillée de Mustapha et les
captures 5.0.0 du projet (`docs/playtest/corrective-dev-5.0.2/before/`).
Captures après : player Linux DEV 720×1280
(`after-720x1280/`, `after2-720x1280/`), inspectées visuellement.
Rendu logiciel Linux ≠ Redmi ; validation finale = test Redmi.

## P0 — Achats testables sur Redmi

- **Problème** : impossible de tester paiements/abonnements ; la PROD
  refuse la simulation (correct) et aucun build DEV n'était fourni.
- **Cause** : simulation existante mais STAGING simulait aussi
  (`simulationAllowed: OwnerToolsAllowed`), restauration limitée à
  l'état local, accès uniquement via dashboard OWNER à PIN/boutique.
- **Correction** : gate compilé DEV uniquement
  (`FROST_DEV`/éditeur/Development ; STAGING = sandbox store, PROD =
  refus même si l'appelant force) ; registre « compte store » simulé
  scellé HMAC (restauration après reset, expiration/remboursement
  l'effacent) ; panneau autonome pastille rouge **« TEST ACHATS »**
  sans PIN, titre « TEST — aucun paiement réel », état complet
  (offre/statut/fin/renouvellement, Elaphe+Arsalan, VIP Paris/New
  York, tenues/sans-pub, piste saison) ; boutons Club essai 7 j /
  Club sans essai / Season Pass / Lifetime, Confirmer/Annuler l'achat
  (aucun droit avant confirmation), annuler renouvellement,
  renouveler, expiration forcée, remboursement, restaurer, reset,
  reset+oubli. Pass n'inclut ni mythiques ni VIP, Club/Lifetime oui.
  Droits isolés par package `.dev` ; état TEST restauré en PROD/STAGING
  rejeté par test. Aucun paiement réel possible dans ce build.
- **Fichiers** : `Services/SubscriptionService.cs`, `DevTools.cs`,
  `EntitlementIntegrity.cs`, `tools/logic-tests/DevPurchaseTestTests.cs`.
- **Test** : 22 checks dédiés, suite logique complète **667 OK / 0
  échec**, compilation validation 0 avertissement.
- **Résultat** : corrigé, à valider sur Redmi (pastille déplacée
  haut-gauche après capture QA : l'ancien bas-droite masquait JOUER et
  le libellé se tronquait ; vérifié sur capture après2).

## P1 — Personnages : pièces qui se détachent en rotation

- **Problème** : barbe Santa et accessoires/parties des héros se
  séparent/flottent en rotation 360° sélection.
- **Causes prouvées** : pose `Present` = `Celebrate` (saut +0,21,
  squash 0,87–1,10, secousse) ; double rotation animateur+parent ;
  ressorts follow-through bornés 70° (barbe ~34° en saut simulé) ;
  pivots déportés (barbe au menton, pans d'écharpe hors origine,
  panneaux d'épaules enfant de Hips, écharpe vestiaire orbitale) ;
  doublons vestiaire (premier nœud masqué/animé, remplacement visible
  rigide, deux chapeaux possibles) ; squash partiel ; cadrage preview
  au yaw courant seulement.
- **Correction 7 héros** : `Present` tenue calme pieds plantés
  (hanches ±0,008, squash 0,988–1,012), plus de yaw racine ni FX ;
  plafonds d'attachement par pièce (barbe 11°, chapeau/hotte/sac 8°,
  écharpe 26°, cheveux 28°) ; pivots à l'ancre (barbe ligne joues,
  écharpes à leur racine, panneaux enfants du bras) ; `HideBase`
  masque tous les doublons ; squash inclusif borné ; cadrage 360° ;
  `ValidateAttachmentStructure` à chaque création.
- **Fichiers** : `Characters/HeroAnimator.cs`, `HeroFactory.cs`,
  `WardrobeGeometry.cs`, `HeroPreviewRig.cs`.
- **Test** : contrôle structurel statique 56/56, simulation ressorts
  (barbe 34,3°→11° max, chapeau 24,1°→8°), compilation OK, captures
  sélection Elaphe/Amira inspectées (pièces attachées, pose tenue).
- **Résultat** : corrigé, retest rotation complète 7 héros sur Redmi
  indispensable (Santa barbe/bonnet/hotte, écharpes Niko/Amira,
  cheveux Zia/Elaphe, sacs Kai/Amira/Elaphe/Arsalan, course/crash).

## P1 — Icônes héros absentes/incorrectes

- **Causes** : premier rendu raté (transparent/blanc/noir) mis en cache
  toute la session ; texture sans `HideAndDontSave` destructible sous
  les Image affichées ; cache UiFactory jamais rafraîchi après
  changement de tenue ; skin équipé ignoré (`skinIndex=0` en dur) ;
  id invalide retombant sur Niko (mauvais héros).
- **Correction** : validation pixels de chaque rendu + re-rendus,
  repli propre à chaque héros (jamais blanc/vide) avec réessai auto,
  ré-écriture en place quand tenue/accessoires changent (mise à jour
  immédiate partout, cache UiFactory inclus), `HideAndDontSave`, id
  invalide refusé, skin équipé passé sur toutes les surfaces UIManager
  (accueil, profil, boutique, mythiques, aide, game over ; sélection/
  HUD déjà corrects), mapping explicite 7 héros.
- **Fichiers** : `Characters/HeroPortraitProvider.cs`,
  `CharacterCatalog.cs`, `CharacterRosterAdapter.cs`,
  `UI/CharacterSelectionManager.cs`, `HeroReactionHud.cs`,
  `UIManager.cs` (appels skin).
- **Test** : 7 checks mapping, suite 667 OK, captures sélection :
  7 vignettes présentes, distinctes, correctes.
- **Résultat** : corrigé, à valider Redmi (premier affichage,
  changement tenue/skin puis retour accueil/sélection).

## P1 — Accueil : flèches héros

- **Cause** : aucune flèche, modèle 3D non resynchronisé dans
  `RefreshHome` (d'où « accueil affiche Zia » sous un autre nom),
  restauration legacy uniquement, JOUER sans resync.
- **Correction** : flèches ‹ › Ø144, boucle parmi les héros jouables
  (mythiques seulement si abonnement actif, relu au tap) — le héros
  affiché est toujours celui que JOUER lance ; modèle/nom/portrait/
  circuit/pouvoir/compteur cohérents dans le même tap ; clic
  personnage ou fiche entière → page Héros existante réutilisée ;
  resync exacte 7 héros à chaque arrivée accueil et avant départ.
  Flèches décalées après capture QA (la droite passait sous JOUR).
- **Fichier** : `UI/UIManager.cs`.
- **Test** : géométrie 3 formats zéro chevauchement calculé, capture
  accueil inspectée (flèches visibles, compteur 1/1 un seul héros
  jouable, fiche cohérente).
- **Résultat** : corrigé. Décision produit ouverte : faire défiler
  aussi les héros verrouillés exigerait un flux d'achat à l'accueil
  (JOUER ne lancerait plus le héros affiché) — non fait, non demandé.

## P1 — Lisibilité circuits/obstacles

- **Cause** : chaussée/bas-côtés quasi identiques en luminance
  (Paris 1,25, Tropicale 1,10, Néon 1,08…), marquages fins peu
  émissifs, bordures proches de la chaussée, chapeau de neige masquant
  rouge/blanc, obstacles aux couleurs du sol, collectibles sans halo.
- **Correction** : palette de lecture par circuit (chaussée éclaircie,
  côtés assombris, marquages foncés sur chaussées claires), voies
  0,17→0,27 et edge 0,20→0,34 émission 1,15, caniveau sombre, teintes
  de couloir alternées, tirets élargis, bordures 0,48 alternance
  clair/saturé + réflecteurs, neige bleu-gris (pas tout blanc),
  empreinte danger universelle sur tout obstacle (bandeau rayé
  rouge/blanc émissif + losange d'action vert/orange/rouge sans texte),
  ombres renforcées, halos étoile/cadeau, pièce étoile contour bleu
  nuit émission relevée, trottoirs Paris/New York assombris.
  Contrastes chaussée/côtés : Paris 1,25→3,76, Néon 1,08→1,92,
  Jungle 1,62→4,46, Désert 1,23→2,37, Tropicale 1,10→2,08,
  Volcan 1,19→2,67, Fantasy 1,85→2,83, New York 1,59→2,68,
  marquage glace 1,58→3,02.
- **Fichiers** : `Tracks/TrackEnvironmentFactory.cs`,
  `ObstacleFactory.cs`, `CollectibleFactory.cs`, `VipCircuitBuilders.cs`.
- **Test** : diff relu, aucun test couleur cassé, captures accueil/
  sélection inspectées (voies/bordures nettement lisibles).
- **Résultat** : corrigé, capture gameplay des 11 circuits + Redmi à
  valider (directeur capture Linux trop lent en rendu logiciel pour
  atteindre circuits/gameplay dans le temps imparti ; honnête).

## P2 — Qualité générale

Tailles/positions/textes accueil et sélection audités, aucun autre
chevauchement trouvé dans le périmètre ; proportions route/personnage
inchangées (gameplay/collisions intacts) ; cohérence sélection/course
même modèle/pose signature. Pastille TEST et flèche droite corrigées
après inspection captures (voir P0/P1 accueil).

## Build DEV et gates

Export Unity DEV frais (licence réactivée après redémarrage VM),
IL2CPP Release compilé depuis ce même export (602 étapes, aucun
mélange Library/Bee), symboles hors APK, packaging variante dev,
gate packaging exacte package/label, zipalign, apksigner v2+v3,
badging 5.0.2-test/vc16/targetSdk 36/non-debuggable, resources.arsc
STORED. SHA-256 APK DEV final :
`ed391b3489ba613f6fd41bd0bce140265eaee6df5476c363d3d16a30163107cb`
(101 835 993 octets avant correctif pastille/flèches ; taille finale
re-vérifiée par gate). libil2cpp.so SHA-256
`82ee44cfbecfb88d9414706c178e17c41d81d1def3b03ba131f2c7d3629fd4f3`,
global-metadata.dat SHA-256
`bb469b11379a6f9a35be7081b6daf06e7693357dbccaf82bf2b35d914f7c5b82`,
même export DEV. PROD 5.0.1 revérifiée intacte par SHA-256.

## Limites honnêtes

- Lancement Android non prouvable ici (pas d'émulateur arm64) :
  validation = installation et test Redmi de Mustapha.
- Captures gameplay/circuits après non produites (timeout rendu
  logiciel) ; lisibilité prouvée par valeurs de contraste + captures
  accueil/sélection, pas par gameplay.
- Héros toujours procéduraux stylisés, pas sculptés au niveau des
  planches ; attachement corrigé, niveau graphique inchangé.
- Rien n'est VALIDÉ avant le test Redmi.
