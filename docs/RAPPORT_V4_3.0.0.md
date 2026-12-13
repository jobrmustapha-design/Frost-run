# FROST RUN 3.0.0 — Rapport V4 (intégration + QA indépendante)

13 décembre 2026. Base : 1.2.0 (`92bb0ae`) + livraisons non commitées de
toutes les équipes, vérifiées une à une par QA indépendante (aucune
affirmation reprise sans preuve). Version **3.0.0, versionCode 5**,
package inchangé `com.aimadepractical.perenoeldash`, minSdk 25,
targetSdk 35, ARM64 IL2CPP.

Statuts utilisés : NON COMMENCÉ / EN COURS / BLOQUÉ / IMPLÉMENTÉ /
TESTÉ / VALIDÉ PAR MUSTAPHA. **Rien n'est VALIDÉ PAR MUSTAPHA** : c'est
à lui de valider sur son téléphone (visages, fluidité, difficulté, nom).

## Preuves d'intégration (cette passe)

| Vérification | Résultat | Preuve |
|---|---|---|
| Compilation Unity réelle 6000.3.30f1 URP | 0 erreur CS (éditeur + player Linux + IL2CPP Android) ; warnings CS0618/CS0414 non bloquants | logs batchmode |
| Tests logiques (dotnet, sans Unity) | **253 OK / 0 échec** (dont 19 radio) | `tools/logic-tests` |
| Simulation génération étendue | **124 503 rangées, 32 seeds × 60 km, 0 impossible**, 0 vide, 0 chevauchement, 0 triple train, espacement max 16,5 m, densité 15,1/100 m | validateur indépendant `TrackPlannerTests` |
| Playtest étendu player Linux | **47 PASS / 0 FAIL** final 540×960 (hoverboard + mini-avion inclus) | `[PlaytestCheck]` |
| Captures circuits | **35 PASS / 0 FAIL** + présentation 9/9 | `docs/playtest/circuits/` |
| Perf finale (PerfProbe 540×960) | renderers actifs **médiane 1 006 / max 1 272** contre 2 192 avant ; triangles 477 098 après décor volumétrique | `docs/PERF_1.3.0.md` |
| Perf playtest final 540×960 | **1 155 actifs** (Track 976), frame time machine 185,8 ms (rendu logiciel, pas un FPS téléphone) | `[PlaytestMetrics]` |
| Captures finales | présentation 2 formats, 9 circuits + sélection + présentation 9/9, showcase 66, responsive 3 formats, méta 2 formats, voix Mustapha, réactions/dos, hoverboard/avion, radio menu/aperçu, avant/après HUD/décor | `docs/playtest/` |
| Vidéo réelle | présentation/power-ups/radio + gameplay, **31,0 s**, 540×960 H.264 20 fps, 9 599 081 octets | `frost-run-gameplay.mp4` (livrable) |
| APK + AAB Android 3.0.0 | APK 87 304 580 octets, AAB 31 021 083 octets, debug même certificat que 1.2.0, bundletool validate OK | livrables `your_files/` |

Distinction des preuves : **automatisé** = tests logiques/simulation
(dotnet) ; **Unity** = compilation, playtest et captures player Linux
sous Xvfb, rendu logiciel ; **appareil physique** = rien dans cette
passe. Aucun FPS téléphone n'est revendiqué : les frame times ci-dessus
sont ceux d'une machine de test en rendu logiciel.

## Défauts d'intégration trouvés et corrigés dans cette passe

1. **Widget JOUR** recouvrait la carte Forêt enchantée (écran circuits)
   → bouton méta limité à l'écran d'accueil et déplacé en zone libre.
2. **Overlays autonomes qui se chevauchaient** : toast méta resserré
   (pastille OWNER), pastille OWNER relevée (barre Fluidité), overlay
   FPS déplacé sous la barre monnaie, onboarding méta désactivé dans
   tous les modes capture (il recouvrait la pilule voix).
3. **Titres sélection circuits** sans traitement display → `ApplyDisplay`
   (Titan One + contour) sur le nom détail et les noms de cartes.
4. **Textes 3D** en Arial/ancienne Baloo variable → Baloo 2 ExtraBold
   (badges obstacles, panneaux de zone, collectibles).
5. **Build Android cassé par la voix** : module Android JNI absent du
   manifest + signature `AndroidJavaProxy.Invoke` incorrecte → corrigés,
   compilation Android réelle ensuite.
6. **Dashboard OWNER** : badge TEST sur le bouton Verrouiller, sous-titre
   coupé, cartes d'info tronquées (hauteur sans retour à la ligne) →
   corrigés et recapturés.
7. **Pilule voix invisible en capture** (durée expirée avant le rendu
   logiciel) → durée figée en mode capture ; capture « Super Mustapha ! ».
8. **Log perf trompeur** (99 → 108 renderers/segment) : comptage après
   fusion corrigé (destructions différées).
9. Version 3.0.0/code 5 partout, y compris `ProjectSetup` qui réécrivait
   1.2.0/code 4 à chaque build, et libellé version FR/EN.

La capture dashboard OWNER a été produite avec un patch local temporaire
d'ouverture sans PIN, **retiré avant le build Android** (vérifié par
grep : aucun bypass dans le code livré).

## Tableau des fonctionnalités

| Domaine | Statut | Preuve / limite |
|---|---|---|
| Gameplay runner (3 voies, saut/glisse, pouvoirs, poursuivant Givre, événements, trains) | TESTÉ | playtest 45/45, simulation 124 503 rangées 0 impossible ; ressenti appareil non testé |
| 5 héros + skins + portraits + expressions + dos/peau | TESTÉ | showcase 66 captures recapturées, sélection/portraits branchés ; validation visages = Mustapha |
| 9 circuits + météo par circuit + pièces dorées + sélection | TESTÉ | captures 9 circuits + sélection, checks 35/35, neige uniquement glace/village (profil météo) |
| UI premium + responsive + typographie Titan/Lilita/Baloo (OFL) | TESTÉ | captures 720×1280 / 1080×1920 / 1080×2400, licences `docs/licenses/` |
| Présentation accueil/sélection | TESTÉ | captures 2 formats |
| Réactions HUD (bulle + portrait expressif) | TESTÉ | coin gauche compact semi-transparent, héros/voie centrale visibles sur captures ; score/distance dans le cadre vérifiés en gros plan |
| Hoverboard turbo + mini-avion jetpack | TESTÉ | cadeaux circuit, 10 s/8 s, HUD, sons, réaction/voix, protection 1 crash, vol + pièces en hauteur + atterrissage, captures en action, playtest 47/47 |
| Radio musicale | TESTÉ | 6 stations originales synthétisées, 3 gratuites, fondu croisé, aperçu verrouillé 12 s, volumes séparés, choix sauvegardé, OWNER catalogue/prix/accès, captures menu/aperçu, 19 tests logiques ; achat SIMULÉ TEST |
| Décor volumétrique + URP avancé | TESTÉ | sapins/pins à branches étagées + neige, jungle/géants/palmiers multi-volumes, fleurs 3D, rochers, bannières/drapeaux épais, bordures segmentées, SSAO léger paliers 0-1, bloom/vignette/ACES/fog/ombres temps réel |
| Voix TTS FR/EN avec prénom | IMPLÉMENTÉ | banque/gate testés (253), pilule + réglages capturés ; **voix réelle non entendue** : TTS natif Android/iOS à valider sur téléphone, plugin iOS non compilé (pas de Mac) |
| Méta : quotidien, onboarding, collection, boutique/pubs TEST | TESTÉ | captures méta 2 formats, tests logiques ; tout est SIMULATION TEST, aucun paiement réel |
| Admin OWNER + abonnements TEST | TESTÉ | dashboard capturé, PIN hashé local, utilisateurs simulés étiquetés TEST ; aucun backend, pas de vérification serveur |
| Performance (fusion, culling, qualité adaptative, SSAO) | TESTÉ | 2 192 → médiane 1 006 renderers actifs ; triangles en hausse après décor volumétrique ; estimation 450–650 **non atteinte**, draw calls réels appareil non mesurés |
| 90/120 FPS | IMPLÉMENTÉ | politique 60/90/120 testée logiquement, panneau + overlay ; **aucune mesure téléphone**, ne pas annoncer |
| Monétisation réelle (IAP, pubs, abonnements stores) | NON COMMENCÉ | simulation TEST uniquement ; décision Mustapha requise |
| Backend / comptes / classement en ligne | NON COMMENCÉ | 100 % hors-ligne actuellement |
| iOS (build, TestFlight) | BLOQUÉ | exige Mac + Xcode + compte Apple Developer |
| Publication Google Play (préparation équipe) | IMPLÉMENTÉ | fiches FR/EN, privacy FR/EN, IARC + Data Safety prêts à saisir, procédure keystore/Play App Signing, icône 512/1024, feature graphic 1024×500, 8 captures store FR ; rien soumis, comptes/keystore/test fermé = Mustapha |
| APK/AAB Android 3.0.0 | TESTÉ | packaging manuel documenté § Build, signature debug même certificat que 1.2.0, pas un build store signé production |

## Position honnête dans les phases V4

- **Contenu complet : atteint au sens du cahier V3** — 9 circuits,
  5 héros, méta quotidienne, admin OWNER, voix, présentation : tout est
  implémenté et testé en automatisé/Unity.
- **Production : pas atteinte.** Manquent, dans l'ordre : validation
  Mustapha sur téléphone (visages, fluidité 90/120 mesurée, difficulté),
  décisions nom/prix/monétisation, comptes stores + keystore, test fermé
  Play 12 testeurs/14 jours si compte personnel, branchement ou retrait
  de la simulation TEST, build AAB release signé, iOS via Mac.
- La perf a progressé (−54 % de renderers actifs en médiane) mais
  l'objectif < 300 draw calls et l'estimation 450–650 renderers ne sont
  **pas** atteints ; obstacles + collectibles dominent le snapshot.

## Build

Unity IL2CPP Android compile et génère le projet Gradle complet
(version 3.0.0, code 5, package inchangé), mais le daemon Gradle de
cet environnement meurt avant dispatch (`Could not dispatch a message
to the daemon`, aussi en `--no-daemon`). Packaging manuel documenté
depuis l'export Gradle Unity frais : manifeste fusionné, aapt2
compile/link, javac activité Unity, d8 (unity-classes + activité +
games-frame-pacing 2.1.2), assets/jniLibs Unity, zipalign,
apksigner debug. AAB manuel : aapt2 proto-format + bundletool
build-bundle + jarsigner debug, `bundletool validate` OK.

- APK : `frost-run-3.0.0.apk`, 87 304 580 octets,
  SHA-256 `7060f039269e2486d46e7aa538d5c39c4346d8b2a14fa6f6c0303f5294e36a2f`,
  badging package `com.aimadepractical.perenoeldash`, versionCode 5,
  versionName 3.0.0, minSdk 25, targetSdk 35, ARM64,
  permissions INTERNET + VIBRATE, certificat debug SHA-256
  `26bee45d…5540ac` identique à l'APK 1.2.0.
- AAB : `frost-run-3.0.0.aab`, 31 021 083 octets,
  SHA-256 `7884b79aee3370f69aa01ba4fd9d4c7674551df8204dfe5996c06766f9f4fdb6`,
  signé debug (même certificat), validé bundletool. Ce n'est pas
  l'AAB release signé avec le keystore production de Mustapha.
- Vidéo : `frost-run-gameplay.mp4`, 31,0 s, 540×960, H.264 20 fps,
  9 599 081 octets, SHA-256
  `5325ce01cbc50398b77caad0d77bfac8570b3f835a8b643eaf8b6b118af28175`.

## QA retours Mustapha du soir (avant/après)

- **Score/distance** : carte unique 380×192, SCORE/score/séparateur/
  distance entièrement dans le cadre, pièces décalées dessous sans
  contact. Preuve : `docs/playtest/before-after/before-reaction-hud.png`
  contre `after-hud-score-closeup.png` + réactions finales.
- **Réaction** : portrait + bulle compacts en coin gauche
  semi-transparents, héros et voie centrale visibles ; phrase tutoriel
  compacte à gauche. Captures réactions pouvoir/combo/record/danger/
  victoire + dos des 5 héros recapturées.
- **Décor 3D** : builders partagés des 9 circuits — sapins et pins
  d'altitude à branches étagées décalées + neige sur branches +
  racines/anneaux d'écorce, arbres jungle/géants à canopées
  multi-volumes, palmiers à frondes épaisses segmentées, fleurs 3D
  complètes, rochers irréguliers multi-volumes, bannières/drapeaux
  épais ondulés, bordures de piste segmentées volumétriques partout,
  joints/plaques/marquages épais hors glace, enseigne de portail
  élargie + texte ajusté. Captures 9 circuits + présentation 9/9.
- **URP** : HDR/ACES/bloom/vignette/grading/fog/ombres temps réel,
  SSAO léger downsample 4 échantillons paliers 0-1, SRP Batcher,
  fusion palette, culling, qualité adaptative 60/90/120. Aucun FPS
  téléphone revendiqué.
- **Micro-détails corrigés après inspection captures** : distance
  encore clipée au premier recapture (carte agrandie), badge
  « Acheter TEST » radio sur les noms de stations (déplacé en rangée
  d'action), bouton Fermer radio sur le slider Voix (menu resserré),
  statut voix sur le bouton Fermer (carte agrandie), multiplicateur
  Jungle ×1,25 exact, poignée slider ronde, contraste hint circuits,
  caméra reculée/relevée en hoverboard et surtout en vol.
- **Production Play** : produit fini côté équipe prêt à soumettre
  après décisions Mustapha ; comptes, keystore production, identité,
  test fermé éventuel et revue Google restent hors équipe. « Prêt
  demain » ne signifie pas publié demain.

## Problèmes restants (connus, non masqués)

- Perf : ~1 000 renderers actifs en course, triangles en hausse
  après décor volumétrique ; chauffe/batterie/120 Hz inconnus sans
  appareil.
- Peau des héros en gros plan : texture mouchetée visible (showcase
  visage) ; à valider/retoucher selon le goût de Mustapha.
- Commits par domaine : l'arbre final compile et est testé, mais les
  commits intermédiaires ne compilent pas forcément isolément (fichiers
  transverses circuits/perf/UI).
- Captures store EN : jeu capturé en FR ; recapturer l'UI en anglais
  avant soumission EN. Dashboard OWNER capturé avant l'onglet Radio
  (onglet implémenté et compilé, capture à refaire).
- `docs/BUILD_ANDROID_IOS.md` décrit encore l'état pré-Unity par endroits ;
  `docs/PRODUCTION_CHECKLIST.md` fait foi pour la suite.

## Décisions Mustapha

1. **Nom** : garder « Frost Run: Endless Adventure » ou variante
   distinctive (homonymes documentés, `docs/IDENTITY_FROST_RUN.md`).
2. **Prix Club Frost annuel** : 24,99 $/an visé contre plafond code
   « rien > 19,99 $ » qui applique 19,99 $ — trancher avant les IAP.
3. **Monétisation** : lancement gratuit sans achats réels (simulation
   TEST retirée/masquée) ou branchement IAP/pubs réelles d'abord.
4. **Keystore + comptes stores** : keystore release à créer et
   sauvegarder, Google Play (25 $), Apple (99 $/an + Mac), test fermé
   12/14 si compte personnel — dépenses uniquement sur accord explicite.
5. **Validation téléphone** : installer l'APK 3.0.0, juger visages,
   fluidité (overlay FPS dans Paramètres → Fluidité), voix avec prénom.
