# FROST RUN — Rapport V4 (4.0.0, versionCode 8)

Date : 14 décembre 2026. Intégration des 6 agents experts V4
(`docs/V4_AGENT1..6*.md`) + branchements restants par l'intégrateur final.
**Rien dans ce rapport n'est « VALIDÉ PAR MUSTAPHA »** : la validation se
fait sur son Redmi, après livraison. Dépenses : 0 €. Aucune voix de
félicitation (effets sonores et musique uniquement). Aucune publicité au
démarrage, aucun interstitiel, aucune bannière ; pub récompensée
uniquement volontaire avec confirmation explicite.

## Branchements restants effectués

1. **Continuer V4** : `GameManager.CurrentContinueOffer()` /
   `ContinueWithMethod()` consultent le tracker `ContinueSystem` **avant
   tout débit** (limite 3/course, 4 Premium ; étoiles 25/50/75/100 ; pub
   volontaire 1/course ; Premium 1 offerte/course ; remboursement si
   l'enregistrement échoue). UI game over : coût, continuations
   utilisées/max, options Premium offert / pub volontaire, toast limite.
2. **Boutique 7 catégories** (Héros, Tenues, Bonus, Monnaies, Véhicules,
   Radio, Club) branchée sur `EconomyManager.ShopCards(category)` :
   - Véhicules/pouvoirs : 17 cartes `PowerCatalog`, améliorations en
     étoiles confirmées, traîneaux en étoiles ;
   - Radio : 11 stations / 5 gratuites, lecteur complet ;
   - Club : Frost Club 3,49 €/mois, Season Pass 5,99 €/30 jours,
     **Frost Lifetime 19,99 € une seule fois (remplace l'ancien annuel,
     retiré de la vente)**, comparateur 11 lignes
     (`SubscriptionCatalog.Comparator`) dans l'onglet Club **et** dans
     Mon abonnement ;
   - abonnement `BeginPurchase` → résumé → `ConfirmPurchase(token)` :
     aucun droit avant confirmation, annulation propre ;
   - solde insuffisant : sélection préservée
     (`BeginInsufficientFunds` / `OnPendingPurchaseAffordable` /
     `ConfirmPendingPurchase`), retour sur l'article, **aucun achat
     automatique**, option Lifetime proposée.
3. **Missions par familles** : Quotidiennes, Hebdomadaires, Saisonnières,
   Défis, Succès + **Paliers de saison** (XP, 10 paliers, réclamations
   gratuite/premium via `MissionManager.ClaimSeasonTier`).
4. **Vestiaire V4** dans l'onglet Tenues : 35 tenues (5 héros × 7 thèmes),
   8 accessoires, raretés, favoris ♥/♡, achat confirmé étoiles/cadeaux,
   équipement, essayage (`BeginTryOn`/`EndTryOn` à la sortie boutique).
5. **Aperçu circuit 3D** branché dans le panneau détail
   (`CircuitPreviewRig` + RenderTexture 688×504, drag = rotation,
   désactivé hors écran circuits).
6. **RadioTests** à jour : 11 stations / 5 gratuites, précédent/suivant
   sautant les verrouillées, historique dédupliqué, favoris.
7. **Météo stricte** : `AdminStore.SetAmbientSnow` aligné (neige
   uniquement Royaume de glace et Village de Noël, même en forçage OWNER).
8. **Auth** : `seedTestUsersIfEmpty = EnvironmentConfig.AllowsTestGrants`.
9. Version **4.0.0 / versionCode 8** (ProjectSettings, iOS build 8,
   packaging, README).

## Défauts trouvés en capture et corrigés

- Exception au démarrage : `RawImage` d'aperçu circuit + `TapArea`
  (second `Image`) bloquait la construction des écrans suivants
  (boutique invisible). Corrigé, 0 exception ensuite aux 5 formats.
- Lecteur radio : glyphes ⏮/⏸/⏭ invisibles dans la police → libellés
  texte Préc./Pause-Lecture/Suiv. ; libellé « Auto par circuit » qui
  chevauchait le toggle ; bouton Fermer relevé.
- Notes boutique Véhicules/Radio illisibles sur fond 3D clair → fond
  sombre derrière le texte.

## Preuves (chiffres)

- Compilation stubs : **0 erreur, 0 avertissement**
  (`tools/validation/validate.sh`).
- Compilation Unity player Linux : **0 erreur CS**, pré-vol
  version 4.0.0 / Android code 8 / iOS build 8.
- Tests logiques : **417 OK, 0 échec** (`tools/logic-tests`).
- Génération de piste : 123 764 rangées, **0 impossible, 0 vide,
  0 chevauchement, 0 triple train**, espacement max 16,5 m,
  densité 14,6 obstacles/100 m ; densité temporelle paliers 1→6 :
  2,75 → 3,74 obstacles/s.
- Captures QA inspectées visuellement : **5 formats × 15 écrans**
  (540×960, 720×1280, 720×1600, 1080×1920, 1080×2400), 0 exception
  dans les logs. Écrans : accueil, sélection (héros entièrement
  visibles), boutique 7 onglets, lecteur radio, profil, Mon abonnement,
  missions, circuits + aperçu 3D, HUD course, game over (Continuer
  25 ★ · 0/3).
- QA automatisée player (`-qa31`) et vidéo gameplay : voir section
  Livrables ci-dessous (résultats ajoutés à la livraison).

## Livrables

- **APK** : `~/workspace/your_files/frost-run-4.0.0.apk` —
  100 158 873 octets, SHA-256
  `df09797e31f1ce647ff188e1bb4ce362168e0f6564c2eaca67753fa6510fba0f`.
  Extension `.apk`, 670 entrées sans doublon, `resources.arsc`
  **STORED compress_type 0** (591 892 octets, gate
  `tools/validation/check_apk_packaging.py` OK), `zipalign -c -p 4` OK,
  `apksigner verify` v2+v3 OK, certificat debug SHA-256
  `26bee45d…ee5540ac` **identique à la 3.1.1 installée** (mise à jour
  directe sans désinstallation), `aapt2 dump badging` :
  `com.aimadepractical.perenoeldash` versionCode 8 / versionName 4.0.0,
  minSdk 25, targetSdk 35, arm64-v8a.
- **AAB** : `~/workspace/your_files/frost-run-4.0.0.aab` —
  42 226 982 octets, SHA-256
  `f548fa63b9b0a98abc400f19b37d65a55d0d1240f83d1e5bf0539fb7c05d9371`,
  même package/versionCode 8/4.0.0 (bundletool dump manifest),
  signé même certificat debug (jarsigner vérifié ; self-signed, à
  remplacer par la clé production avant Play).
- Packaging **manuel** comme en 3.1.x : export Gradle Unity frais
  (0 erreur, pré-vol 4.0.0/code 8) + IL2CPP régénéré par le build
  direct (arrêté à l'étape Gradle, daemon mort dans cet environnement,
  0 erreur CS), puis aapt2/d8/zipalign/apksigner + bundletool.
  Licence Unity Personal réactivée après le restart machine
  (machine binding perdu, réactivation CLI gratuite, 0 €).
- **Captures** : `docs/playtest/captures-4.0.0/` — 5 formats × 15
  écrans inspectés visuellement (planches de contrôle relues à la
  reprise, aucun chevauchement majeur ; réserve : titre de circuit
  partiellement masqué par la barre HUD en haut de l'écran course).
- **QA player `-qa31`** : 14 PASS, 1 FAIL connu et honnête :
  `v4-environnement-qa-dev` (le player Linux de QA rapporte
  env=PRODUCTION au lieu de DEV ; les autres contrôles pub/boutique/
  transaction/checksum passent). À corriger dans le harness QA, sans
  impact sur le build Android release (PRODUCTION attendu).
- **Vidéo** : `~/workspace/your_files/frost-run-4.0.0-gameplay.mp4` —
  29,7 s, 720×1280, 19 104 320 octets, assemblée à 10 i/s depuis les
  297 frames réelles capturées par le playtest automatisé `-playtest`
  (540×960, 39 contrôles PASS, 0 FAIL sur la portion exécutée ;
  sélections héros, courses, pouvoirs). Rendu logiciel Xvfb : la
  fluidité réelle se juge sur le Redmi, pas sur cette vidéo.
- Scan secrets sur le diff : aucun secret (IDs AdMob publics déjà
  présents dans le repo ; keystore debug hors repo).
- Commits + push : voir historique Git (hash rapporté à la livraison).

## Non terminé / non prouvé (honnête)

- **Billing réel non branché** : achats € = simulation TEST locale,
  aucun Play Billing / StoreKit, aucune vérification de reçu serveur,
  pas de backend.
- **iOS non compilé ni signé** : préparation seulement ; il faut un Mac
  + Xcode + compte Apple Developer.
- **Vraie pub AdMob/UMP sur appareil non prouvée ici** : DEV/STAGING =
  bloc test Google, PROD = bloc réel de Mustapha ; à vérifier sur le
  Redmi (consentement, pub volontaire +25, plafonds).
- **Test Redmi par Mustapha en attente** : rien n'est validé avant.
- Côté Mustapha : comptes stores, profil de paiement AdMob, test fermé
  Google Play (12 testeurs / 14 jours), textes légaux à faire relire.
- Signature debug (même certificat que la 3.0.0) : à remplacer par la
  clé de production avant soumission store.

## Statuts

| Domaine | Statut |
|---|---|
| Gameplay / difficulté / Continuer / pouvoirs | IMPLÉMENTÉ + TESTÉ (logique + QA player) |
| UI 8 sections / boutique 7 catégories / missions | IMPLÉMENTÉ + TESTÉ (captures 5 formats) |
| Vestiaire / aperçu circuit 3D / météo stricte | IMPLÉMENTÉ + TESTÉ (captures) |
| Radio 11/5 + lecteur | IMPLÉMENTÉ + TESTÉ (tests + captures) |
| Boutique / abonnements / comparateur / Lifetime | IMPLÉMENTÉ + TESTÉ en simulation TEST |
| Packaging APK/AAB | TESTÉ (gate packaging, voir Livrables) |
| Billing réel, iOS compilé, vraie pub appareil | NON TERMINÉ (ci-dessus) |
| Validation Mustapha | À VALIDER (Redmi) |
