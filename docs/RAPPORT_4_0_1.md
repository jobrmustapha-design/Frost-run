# FROST RUN 4.0.1 — Rapport de livraison (mission corrective 6 agents)

Base : captures Redmi réelles V4.0.0 de Mustapha. **Rien n'est VALIDÉ PAR
MUSTAPHA** avant son test Redmi de la 4.0.1. Dépenses 0 €. Aucune
fonctionnalité supprimée, tarifs inchangés (Frost Club 3,49 €/mois,
Season Pass 5,99 €, Lifetime 19,99 € achat unique).

## Livrables vérifiés

- APK `frost-run-4.0.1.apk` : 96 Mo, package
  `com.aimadepractical.perenoeldash`, versionCode 9, versionName 4.0.1,
  minSdk 25 / targetSdk 35, extension .apk, `resources.arsc`
  compress_type 0 (STORED, anti-régression bug installation 3.1.0),
  zipalign OK, apksigner v2+v3 OK, même certificat debug que les
  versions précédentes (mise à jour directe), SHA-256
  `e6ecfb51cb4598efa13cc8ff53c6f12ded9b720a0178bea124d4871fefb82362`.
- AAB `frost-run-4.0.1.aab` : 41 Mo, signé debug (keystore production =
  Mustapha avant store).
- Export Unity Android : exit 0, 0 `error CS` ; build APK Unity exit 1
  attendu (Gradle), packaging manuel depuis l'export frais.
- Player Linux 4.0.1 : build exit 0, 0 `error CS` (captures QA).

## CORRIGÉ ET TESTÉ

- **Tutoriel** : badges SAUTE/GLISSE/ESQUIVE uniquement sur les
  3 premiers obstacles d'enseignement, puis disparition définitive
  pendant la course (reset nouvelle course). Tests comportementaux
  197 rangées simulées + contrats de branchement.
- **Économie/missions** : crédit exactement une fois (registre),
  double claim refusé, montants annoncés = crédités (étoiles + pièces),
  CONTINUER delta anti-double comptage, achats/échanges atomiques,
  pub récompensée atomique anti double-callback, sauvegarde coalescée
  + flush pause/veille. Détail : `docs/V4_0_1_AGENT4_ECONOMIE.md`.
- **CONTINUER** : coût annoncé 25/50/75/100 = débité, remboursement si
  refus, anti double-tap/double-débit, reprise payée possible même
  limite pub atteinte, limite 3 (4 Premium).
- **Boutique/abonnements** : exactement 3 offres séparées aux tarifs
  inchangés, Lifetime jamais mensuel/annuel, prix UI depuis le
  catalogue (aucun prix codé en dur), rubrique MES ABONNEMENTS et
  MON ABONNEMENT, comparateur.
- **Icônes héros** : provider portrait branché + repli, 5 héros.
- **Tests** : logique pure **482 OK / 0 échec** (dotnet, 15/12) ;
  QA Python `tools/qa-4.0.1/test_qa401.py` : **19 OK, 1 skip**
  (captures, en cours de génération) ; compilation scripts 0 erreur.

## CORRIGÉ MAIS NON TESTÉ SUR REDMI

- Layout écran de fin (CONTINUER dans le bouton, ACCUEIL visible),
  accueil (profil/Club ne chevauchent plus le titre), HUD course :
  corrigés dans le code, captures multi-tailles player Linux : 64 PNG, 5 formats ; accueil/HUD/fin de course inspectés en 720×1280 (CONTINUER dans le bouton, ACCUEIL visible, badge tutoriel au départ) ; 7 captures manquantes par timeout harness sous charge (hud/game-over 540×960, 1080×1920, 1080×2400 et game-over 720×1600). Rendu logiciel ≠ Redmi.
- Fluidité, mémoire, chauffe, batterie, veille/reprise sur Redmi réel.
- Pub AdMob réelle + consentement UMP sur appareil.
- Collisions enseignes néon ressenties en jeu réel.

## NON CORRIGÉ — EXPLICATION

- Achats réels € : simulation TEST étiquetée, billing Play/Apple non
  branché (comptes stores de Mustapha requis, règle absolue).
- iOS : préparé, non compilé/signé (Mac + compte Apple requis).
- Signature debug : à remplacer par le keystore production de
  Mustapha avant publication store. Aucune publication automatique.
- Note économie à trancher par Mustapha : circuit multiplicateur 0,9,
  une pièce peut accorder 0 étoile (cohérent avec l'annonce, ressenti
  possible « pièce sans récompense ») — aucun changement arbitraire.
