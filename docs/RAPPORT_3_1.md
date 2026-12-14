# FROST RUN — Rapport de livraison 3.1.0 (code 6)

Date : 14 décembre 2026. Référence : cahier des charges V4.0.
**Aucun statut « VALIDÉ PAR MUSTAPHA » dans ce rapport** : la 3.1.0 est
livrée et prouvée ci-dessous, la validation reste le test Redmi de Mustapha.
Statuts V4 utilisés : IMPLÉMENTÉ / TESTÉ (preuves citées) / À VALIDER.

## Composition — 6 agents experts

| Agent | Périmètre | Livré en 3.1 |
|---|---|---|
| 1 | Collisions / gameplay | C1-C4 + M1-M7 : trains statique/arrivant/flanc/toit/rampe, poursuite 1 erreur → récupération, 2e → capture |
| 2 | UI / écrans | Marges pieds héros 61-64, sélection courte, toasts, badge OWNER, glows, rotation normalisée |
| 3 | Graphique / circuits | Cadrage, variantes shader (36 matériaux), tangentes, circuits diurnes, qualité adaptative 4 paliers |
| 4 | Audio / AdMob | Suppression voix/TTS, AdMob réel + UMP, bug crédit pub réelle, radio aperçu 1/session |
| 5 | Économie / boutique | Expiration Pass/Club, grants TEST suivis, double pub corrigée, doc d'équilibrage |
| 6 | Intégration / QA / perf | Revue merge, signaux croisés, QA multi-tailles 5 formats, captures, vidéo, builds, ce rapport |

## Signaux croisés traités (agent 6)

- Proposition Continuer game-over : ajout échange ◆→★ (50 ◆ = 200 ★,
  confirmation explicite, aucun débit en 1 tap) + option Pass de saison,
  en plus de pub +25 / Club / gratuit / retour. Hauteur modale dynamique.
- Tenue Santa boutique branchée sur `TryBuySkin(CharacterId.Santa)`
  (débit EconomyManager unique, plus de débit UI parallèle).
- Dashboard OWNER : grants explicites via `GrantAllForOwner()`.
- Héros masqué derrière la grille circuits, restauré sur les autres écrans.
- Modale d'offre/confirmation fermée à toute navigation (bug trouvé en QA :
  confirmation Continuer restée ouverte en sélection puis en course).
- Libellé bouton plans Club raccourci « ACTIVER (TEST) » (texte tronqué
  constaté sur capture, corrigé et recapturé).
- Doc IARC : mention prénom/voix périmée retirée. Audit AdMob du dashboard
  aligné. Stubs `validate.sh` AdMob/URP/UI alignés sur les API réelles.
- Bug réel corrigé : `weld.Clear()` orphelin dans `PrimitiveBuilder.cs`.
- Marges tête Santa vérifiées pleine taille 1080×2400 et 1080×1920 : OK.

## Preuves chiffrées

- Compilation Unity réelle : builds Linux + Android, **0 erreur CS**
  (logs `build/logs/unity-*.log`, non commités).
- `tools/validation/validate.sh` : OK, 0 erreur, 0 avertissement.
- Tests logiques dotnet : **356 OK / 0 échec**. Génération : 124 503
  rangées, **0 impossible**, 0 vide, 0 chevauchement, 0 triple train,
  espacement max 16,5 m, densité 15,1 obstacles/100 m (32 seeds).
- QA 3.1 complète (`-qa31`, player Linux rendu logiciel) :
  - 1080×2400 : 40 PASS / 1 FAIL (proposition Continuer : solde de fin de
    course crédité après le reset du check — check corrigé, pas le jeu).
  - 1080×1920 + vidéo : **41 PASS / 0 FAIL** (voix absentes, boutique
    proposition sans débit, pub abandonnée sans crédit, pub complétée
    +25 exact, fusion MetaHub, radio, expiration Pass, circuits sans
    héros, tenue Santa Economy 600 ★, proposition Continuer complète,
    5 héros sélection + course, trains statique/arrivant/flanc/rampe/toit,
    poursuite récupération 5,3 s mesurée / 2e erreur capture fatale).
  - Signaux croisés seuls retestés aux deux formats : 5 PASS / 0 FAIL ×2.
- **QA multi-tailles (directive Mustapha 14/12, avant livraison)** —
  gameplay/collisions/poursuite vérifiés par format (`-qa31`) :
  1080×1920 **41/0**, 720×1280 **41/0**, 540×960 (petit écran) **41/0**,
  720×1600 signaux croisés **5/0**, 1080×2400 signaux croisés **5/0**
  (complète 40/1 avant correction du check, voir ci-dessus).
  Captures 16 scènes × 5 formats inspectées pleine taille (accueil,
  sélection héros, circuits, boutique, missions, game over, HUD course) :
  aucun texte déformé, safe areas OK. Deux défauts 16:9 trouvés et
  corrigés puis recapturés aux 5 formats : bouton pub missions qui
  chevauchait la nav basse (liste compactée), bouton pub game over
  écrasé hauteur 76 libellé coupé (→ 100, pile rééquilibrée).
- Captures avant/après : `docs/captures-redmi-3.0.0/` (Redmi) vs
  `docs/playtest/captures-3.1.0/` — 16 scènes × 5 formats, inspectées
  pleine taille, désert/île diurnes inclus.
- Vidéo réelle collision + poursuite : `docs/media/frost-run-gameplay-3.1.0.mp4`
  (142 frames du run QA 1080×1920, 17,75 s, 8 img/s, H.264).
- Perf (rendu logiciel, **pas un FPS téléphone**) : renderers actifs
  médiane 1 236 / max 1 497 (sonde `-perfprobe`, 540×960, distance 247 m),
  ~1,11 M triangles au snapshot max ; QA 1080×1920 : 960 renderers actifs,
  1080×2400 : 1 061. Qualité adaptative : paliers 1→3 déclenchés sous
  charge (renderScale 0,90/0,80/0,68, ombres 40/32/24 m, particules
  75/50/30 %). Le nombre de renderers reste élevé : levier restant
  (fusion personnages/collectibles) à mesurer sur appareil.
- Builds Android 3.1.0 code 6 : voir section Livrables (tailles + SHA-256).
- Scan secrets du diff : aucun secret (IDs AdMob publics uniquement,
  deploy key hors repo).

## Livrables

- `~/workspace/your_files/frost-run-3.1.0.apk` — 99 290 521 octets,
  SHA-256 `01c9e49325ed81422ba4723e4ea0faad4bd2b47b21bf99b50f064242b1b4bba4`.
  Badging vérifié : `com.aimadepractical.perenoeldash`, versionCode 6,
  versionName 3.1.0, minSdk 25, targetSdk 35, permissions fusionnées
  (INTERNET, VIBRATE, ACCESS_NETWORK_STATE, AD_ID + AdServices).
- `~/workspace/your_files/frost-run-3.1.0.aab` — 42 039 402 octets,
  SHA-256 `8e67b2908c68b9ca0523ff5472de228164ef3b840eedc4aeb8eac1b366b4595d`,
  `bundletool validate` OK, manifeste versionCode 6 / 3.1.0 vérifié.
- Packaging Android **manuel** (pas un build Gradle standard) : le daemon
  Gradle meurt dans cet environnement (même échec connu en 3.0.0, aussi
  en `--no-daemon`). Export Gradle Unity frais + IL2CPP régénéré par le
  build direct (arrêté à l'étape Gradle), dépendances Maven résolues
  (66 fichiers), manifestes fusionnés, aapt2/d8/zipalign/apksigner,
  bundletool pour l'AAB. APK et AAB signés avec le certificat **debug**
  (SHA-256 `26bee45d…5540ac`, identique aux APK précédents) : ce n'est
  pas l'AAB release signé avec le keystore production de Mustapha.
- `~/workspace/your_files/frost-run-gameplay.mp4` — 17,75 s, 1080×1920,
  15 006 429 octets.

## Restant honnête (À VALIDER / non prouvable ici)

- **Test Redmi 3.1.0 par Mustapha** : collisions ressenties, marges,
  fluidité réelle 60/90/120 Hz — rien n'est VALIDÉ PAR MUSTAPHA.
- **UMP + vraie pub AdMob sur appareil** : code branché (consentement
  avant demande, classification G, aucun interstitiel, bloc TEST Google
  en dev / vrai bloc en store), mais non prouvable sur cette machine.
  App AdMob non publiée : examen Google + profil de paiement de Mustapha
  après publication Play.
- **Billing réel non branché** : achats Club/Pass en simulation TEST
  explicite (« aucun paiement réel » affiché), aucun store branché.
- iOS non compilé (pas de Mac) ; projet Xcode exportable seulement.
- Réserves visuelles constatées sur captures : barbe Santa sombre sous
  l'éclairage Royaume de glace, bande de ciel rosée en haut de l'accueil
  1080×1920, Givre très présent au premier plan en début de course,
  cause game-over « qa-capture » = artefact du directeur QA.
- Comptes stores (Google Play / Apple / RevenueCat) et test fermé Play :
  côté Mustapha. Titre complet « FROST RUN — Endless Adventure »
  recommandé (homonymes « Frost Run »).

## Correctif 3.1.1 (2026-12-14) — « Application non installée » sur Redmi

- **Symptôme** : Mustapha, Redmi Note 12 Pro 5G, APK 3.1.0 →
  « Application non installée ».
- **Cause exacte prouvée** : le packaging manuel (`package.py`) rezipait
  la sortie aapt2 en ZIP_DEFLATED systématique, donc `resources.arsc`
  compressé (compress_type 8). Android 11+ refuse d'installer un APK
  targetSdk ≥ 30 dont `resources.arsc` n'est pas stocké sans compression
  (INSTALL_FAILED_INVALID_APK). En 3.0.0, `resources.arsc` était stocké
  (compress_type 0) → installation OK.
- **Écarté par vérification** : signature identique 3.0.0/3.1.0
  (certificat debug SHA-256 `26bee45d…5540ac`, apksigner v2+v3 OK),
  même package `com.aimadepractical.perenoeldash`, versionCode 6 > 5,
  minSdk 25 / targetSdk 35 identiques, ABI arm64-v8a, zipalign OK,
  zip intègre (670 entrées, aucun doublon), manifeste exported OK.
- **Correctif** : `package.py` préserve le type de compression aapt2 de
  chaque entrée ; version 3.1.1, versionCode 7 (ProjectSettings inclus).
- **APK 3.1.1** : `frost-run-3.1.1.apk`, 99 732 889 octets,
  SHA-256 `fd7902ba04eb52a53a20197b509ddb5a52e1928ea457b76b7deaa5169ea9d28a`.
  Vérifié : `resources.arsc` compress_type 0 (stocké), zipalign -c -p OK,
  apksigner verify v2+v3 OK, même certificat que la 3.0.0 installée →
  mise à jour directe sans désinstallation.
- **À VALIDER** : installation + test Redmi par Mustapha. Rien n'est
  VALIDÉ PAR MUSTAPHA avant son retour.
