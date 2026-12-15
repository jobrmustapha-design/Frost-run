# ELARUSH — Rapport d'intégration (mission 4.0.2, livrable réel 4.1.0)

Date : 2026-12-15. **Rien n'est VALIDÉ PAR MUSTAPHA** avant son test Redmi.
Dépenses 0 €. Tarifs inchangés : Club ELARUSH 3,49 €/mois, Pass de saison
ELARUSH 5,99 €/30 j, ELARUSH à vie 19,99 € achat unique. Billing réel non
branché : simulation TEST étiquetée, aucun achat sans confirmation.

> **Changement de version en cours d'intégration** : la mission visait la
> 4.0.2 (versionCode 10). Pendant l'intégration, l'équipe parallèle a
> commité `9d67e63 feat(ELARUSH 4.1.0)` (versionCode 11) incluant
> l'essentiel de ces correctifs, et les scripts de packaging ont été
> alignés 4.1.0. Le livrable produit et vérifié ci-dessous est donc
> **elarush-4.1.0.apk / .aab (versionCode 11)**, pas un 4.0.2. Aucun APK
> 4.0.2 n'a été produit ; étiqueter ce binaire 4.0.2 aurait été faux.

## Livrables vérifiés

- APK `~/workspace/your_files/elarush-4.1.0.apk` : 101 651 673 octets,
  package `com.aimadepractical.perenoeldash` (inchangé), versionCode 11,
  versionName 4.1.0, label **ELARUSH**, minSdk 25 / targetSdk 35,
  `resources.arsc` STORED (gate `check_apk_packaging.py` OK, 691 entrées,
  aucun doublon), zipalign OK, apksigner v2+v3 OK, **même certificat debug
  que la 4.0.1** (SHA-256 cert `26bee45d…5540ac`, mise à jour directe),
  SHA-256 APK `5a018db46c8a7149ef0df5d2e225973268499dff04834cbe401f97c8dd855da8`.
- AAB `~/workspace/your_files/elarush-4.1.0.aab` : 43 582 411 octets,
  signé debug (keystore production = Mustapha avant store), bundletool
  validate OK pendant le packaging, SHA-256
  `180050f0174f41abcd8b16f252185b6ab693a84d16dea08353ad49a5e563c7ca`.
- Export Unity Android : exit 0, 0 `error CS` ; build APK Unity exit 1
  attendu (Gradle), packaging manuel depuis l'export + IL2CPP Bee frais
  (libil2cpp.so 60 425 272 octets, régénéré le jour même).
- Player Linux : build exit 0, 0 `error CS` (captures QA).
- Compilation stubs `tools/validation/validate.sh` : **0 erreur, 0 warning**
  (stubs PlatformIcon/NamedBuildTarget ajoutés ; le code ProjectSetup
  utilisait une API GetPlatformIcons inexistante, corrigée vers l'API
  Unity 6 par type Legacy/Round/Adaptive).
- Tests logiques `tools/logic-tests` : **585 OK / 0 échec** (après alignement
  du test historique « 5 héros » → 7). QA identité
  `tools/qa-4.0.2/test_elarush_identity.py` : 0 échec.

## CORRIGÉ ET TESTÉ (code + captures)

- **7 vignettes héros** : pas dynamique sélection (1000/7), profil
  (940/7), chips tenues — Elaphe et Amira entièrement visibles aux
  captures 540×960 → 1080×2400 (sélection, profil, tenues inspectés).
- **Verrouillage abonnement honnête** : badge « ♛ ABO » vignettes,
  bouton « ♛ ABONNEMENT » sélection et boutique héros, ligne
  « MYTHIQUE ELARUSH · ★ valeur · ABONNEMENT REQUIS », aucun
  « DÉBLOQUER · étoiles » trompeur. Tenues mythiques : bouton
  « ♛ ABONNEMENT » + gate catalogue `WardrobeBlock.SubscriptionRequired`
  (achat seulement pendant un droit actif, tenue conservée après).
- **Logo accueil** : panneau verre supprimé (double cadre), logo remonté
  (centre −380 long / −342 court), flottement réduit à 5 → marge slogan
  ≥ 15 unités au point bas ; captures 540×960, 720×1600, 1080×2400 sans
  chevauchement logo/slogan/badge/profil. Ruban repli
  « ENDLESS ADVENTURE » → « ENDLESS RUNNER ». Ancien
  `logo_frost_run.png` retiré des Resources.
- **Textes FROST visibles → ELARUSH** : Club ELARUSH / ELARUSH Club,
  Pass de saison ELARUSH, ELARUSH à vie / Lifetime, badge accueil,
  « Joueur ELARUSH », ELARUSH FM, enseigne néon ELARUSH, fiches store
  FR/EN (titre « ELARUSH: Endless Runner », annuel fantôme 24,99 retiré),
  README. Grep de contrôle : zéro « Frost Club / Club Frost / CLUB FROST /
  Frost Lifetime / Joueur Frost / ENDLESS ADVENTURE » dans les chaînes
  visibles ; « 5 héros » ne subsiste que dans « 5 héros classiques »
  (honnête). Clés `frost:unlock:` etc. **non touchées** (sauvegardes).
- **IDs produit store** : `frost_*` → `elarush_*` partout (SubscriptionService,
  MetaConfig, EconomyManager, Qa31, tests) avant création Play Console.
- **Offres 5 → 7 héros + honnêteté Pass/VIP** : perks, comparateur
  (Elaphe + Arsalan nommés dans les 3 cellules), sous-textes solde
  insuffisant ; le Pass annonce explicitement que Paris/New York VIP
  n'y sont **pas** inclus (Club/À vie uniquement, conforme au code
  `CircuitCatalog.HasVipAccess`) — les textes qui promettaient le
  contraire sont corrigés (offer_pass_sub, vip_perks, hints circuits).
  Textes « tout est déblocable en jouant » corrigés FR+EN.
- **Portraits Elaphe/Arsalan sur les cartes d'offres** + badge
  « ♛ ELAPHE + ARSALAN INCLUS » (cartes 320 → 380 de haut).
- **Parcours mythique → confirmation directe** : tap sur une offre de
  l'écran ABONNEMENT REQUIS ouvre directement la confirmation de cette
  offre (plus de retour en haut de MON ABONNEMENT). Confirmation
  dédupliquée (résumé répété retiré, 3 avantages max). Fermeture modale
  ✕/retour = purge du jeton de confirmation en attente.
- **ShopScroll onglet Club** : hauteur défilante calculée depuis le `y`
  final (statut + 3 cartes + comparateur + pub + gestion), plus de
  constante 3000 trop courte.
- **Badge profil et pastille accueil par offre réelle** (Club / Pass /
  À vie), un abonné Pass ne porte plus un badge Club.
- **Fin de course** : libellé héros/circuit rétréci (380 → 300) pour ne
  plus passer sous l'avatar — « Royaume de glace » entier en capture.
- **Console dev masquée pendant les captures** (`developerConsoleVisible
  = false`) ; le filigrane « Development Build » du player QA subsiste
  (artefact, absent de l'APK release).

## Captures

`docs/playtest/captures-4.0.2/` : **105 PNG = 21 écrans × 5 formats**
(540×960, 720×1280, 720×1600, 1080×1920, 1080×2400), exit 0 et
**0 SKIP** à chaque format. Écrans clés inspectés visuellement : accueil
(540, 720×1600), sélection Elaphe (540), sélection Arsalan (720×1280),
boutique héros/tenues/club, profil, mon abonnement, circuits Paris
(1080×2400), gameplay Paris, HUD course (720×1280), fin de course.
Non commitées (126 Mo) ; à archiver ou réduire par l'équipe.

### Défauts vus en capture, NON corrigés

- **HUD course** : bandeau rose + texte géant « …TEAU DE GL… » en haut
  d'écran au départ (panneau du portail de zone CHÂTEAU DE GLACE trop
  proche de la caméra, `EnvironmentZoneBuilders` GateSign y 5,55) +
  rondin d'arche énorme à hauteur des yeux. Cause identifiée, correction
  décor à itérer avec captures (risque de casser l'arche sans itération).
- **Cartes d'offres** : le 1er avantage long est tronqué en 2 lignes
  (« …toutes les tenues, 9 » coupé) ; portraits mythiques petits et
  icônes Elaphe/Arsalan très semblables (même bleu).
- **MON ABONNEMENT gratuit** : titre « Avantages inclus » alors qu'aucun
  abonnement n'est actif (devrait être « Avantages du Club ELARUSH »),
  1er avantage en police minuscule, titre fantôme de l'écran précédent
  derrière « MON ABONNEMENT » (idem profil).
- Sélection Elaphe : description pouvoir tronquée (« …(aimant » coupé).
- Boutique héros : « Le comète ELARUSH » (grammaire), ligne mythique
  très petite. Cartes circuits VIP : badge VIP recouvre le multiplicateur
  ×1,7/×1,8. Accueil par défaut : héros Niko (cohérence logo Ela à trancher).

## CORRIGÉ MAIS NON TESTÉ SUR REDMI

- Tout le ci-dessus en rendu logiciel Linux ≠ Redmi : fluidité, mémoire,
  chauffe, 60/90/120 FPS, collisions Paris/New York, dos Elaphe/Arsalan
  en course, reverrouillage après expiration sur appareil.
- Pub AdMob réelle + consentement UMP sur appareil.

## NON CORRIGÉ — EXPLICATION / DÉCISIONS MUSTAPHA RESTANTES

1. **Modèle droits** : abonnement strict actuel (Elaphe/Arsalan jamais
   achetable en étoiles) vs modèle A des agents 3/4 (voie étoiles longue
   + exclusivités abonnement). Non tranché, code actuel = strict.
2. **Noms d'offres** : Club ELARUSH / Pass de saison ELARUSH / ELARUSH à
   vie appliqués partout — à valider ou renommer d'un bloc.
3. **Bundle id définitif** : toujours `com.aimadepractical.perenoeldash`
   (changement = nouvelle fiche store, à décider avant soumission).
4. **Recherche marque formelle ELARUSH** avant dépôt (vigilance ELORUSH).
5. **Billing réel** Play/Apple non branché (comptes + produits
   `elarush_*` à créer par Mustapha) ; avant billing : brancher
   `TransactionGuard` + `SaveData.ProcessedTx` (anti double-crédit),
   prix localisés store, liens CGU/confidentialité dans MON ABONNEMENT.
6. **iOS** préparé, non compilé/signé (Mac + compte Apple requis).
7. Signature debug : keystore production de Mustapha avant store.
   Aucune publication automatique.
8. « Givre / the Frost » (poursuivant) conservé comme personnage ;
   renommage éventuel à décider. « Aucune pub forcée » vendu Club/À vie
   alors que les interstitiels sont désactivés pour tous : garder
   l'argument seulement si les interstitiels arrivent avec le billing.
9. Asymétrie Pass (héros mythiques oui, circuits VIP Paris/New York non)
   désormais annoncée telle quelle ; à confirmer comme règle produit.
