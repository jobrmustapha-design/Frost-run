# FROST RUN V3 — Checklist de production / lancement

> ⚠️ **HISTORIQUE FROST RUN V3 (13/12/2026) — NE PAS SUIVRE tel quel
> pour ELARUSH 5.0.1.** Décision nom tranchée (ELARUSH), catalogue
> 11 circuits/7 héros, fiches et bloqueurs actuels dans
> `store/AUDIT_STORE_LICENCES_5_0_1.md` §6 et
> `RAPPORT_AUDIT_5_0_1.md` §4. Restent valables : comptes stores,
> keystore/Play App Signing, test fermé 12 testeurs × 14 jours si
> compte personnel, privacy hébergée, aucun TEST/OWNER en production.

> Préparé le 13 décembre 2026. **Aucune dépense engagée.** Objectif :
> prêt production la semaine du 14 au 20 décembre 2026.
> ⚠️ Réalité calendaire : si le compte Google Play est un compte
> **personnel** créé récemment, le test fermé obligatoire (12 testeurs
> opt-in pendant 14 jours continus) repousse la production Play
> **après Noël**. Le plan ci-dessous distingue donc « prêt à soumettre »
> (atteignable la semaine prochaine) et « en ligne » (dépend des stores).
> État de départ honnête : monétisation en simulation TEST hors-ligne
> (voir `MONETISATION_LIVEOPS.md`), aucun backend, aucun SDK store/pub
> branché, FPS 90/120 codés mais non mesurés sur téléphone
> (voir `HAUT_RAFRAICHISSEMENT.md`), version projet passée en **3.0.0 (code 5)**
> à l'intégration du 13 décembre 2026 (voir `RAPPORT_V4_3.0.0.md`).

## A. Dépend de Mustapha (décisions + comptes + argent)

- [ ] **Décision nom** (avant création des fiches, irréversible en pratique) :
      garder « Frost Run: Endless Adventure » ou passer à
      « Niko's Frost Run » (recommandé pour se distinguer).
      Homonymes documentés dans `IDENTITY_FROST_RUN.md` §1
      (Tidbit Arcade oct. 2026, itch.io nov. 2026, Run Frost Run –
      Penguin Run sur Play, ToolStudio 2023 non reconfirmé).
      Vérification formelle gratuite 30 min : TMview/EUIPO classes 9+41,
      USPTO, DATA INPI, recherche directe Play/App Store.
- [ ] **Décision prix Club Frost annuel** : 24,99 $/an visé vs plafond
      code « rien > 19,99 $ » qui applique 19,99 $ (voir
      `MONETISATION_LIVEOPS.md` §2 et `store/COHERENCE_NOTE.md`).
      Trancher avant création des produits IAP.
- [ ] **Décision périmètre lancement** : lancer V3 gratuite sans achats
      réels (simulation TEST retirée/masquée) **ou** brancher d'abord
      IAP + pubs récompensées réelles (SDK, consentement RGPD/ATT,
      validation de reçus). Les fiches stores ne doivent annoncer que
      ce qui est réellement achetable au jour de la soumission.
- [ ] **Compte Google Play Developer : 25 $** (une fois) — dépense
      uniquement sur accord explicite. Vérifier type de compte
      (personnel vs organisation) : il conditionne le test fermé.
- [ ] **Compte Apple Developer : 99 $/an** — uniquement sur accord
      explicite. + accès à un **Mac avec Xcode** (personnel ou service
      cloud payant) : impossible de publier iOS sans.
- [ ] **Keystore release Android** : à créer par Mustapha (ou en sa
      présence), mot de passe jamais dans le chat ni commité
      (`*.keystore`/`*.jks` déjà gitignorés). **Sauvegarde double**
      (coffre + copie hors machine) : perte du keystore = impossible de
      mettre à jour l'app Play sous le même listing (sauf Play App
      Signing, à activer dès le premier envoi : Google détient la clé
      de signature finale, la clé d'envoi reste récupérable).
- [ ] **Coordonnées support** : e-mail support public (obligatoire Play
      + App Store), nom développeur public affiché, adresse/coordonnées
      exigées par les stores selon le type de compte.
- [ ] **Hébergement politique de confidentialité** : URL publique stable
      (obligatoire des deux stores dès qu'il y a IAP/pubs/données).
      Brouillon prêt : `store/PRIVACY_POLICY_FR_EN.md`. L'héberger sur
      un domaine/page durable, pas un lien éphémère.
- [ ] **Classification d'âge** : répondre aux questionnaires IARC
      (Play) et App Store (âge) — réponses honnêtes : pas de violence
      réaliste, achats intégrés si activés, pubs si activées.
- [ ] **Test fermé Play (si compte personnel récent)** : recruter
      **12 testeurs** réels qui restent opt-in **14 jours continus**,
      puis demander l'accès production. À lancer dès le compte créé :
      c'est le chemin critique, pas le code.
- [ ] **Validation gameplay sur son téléphone** (Redmi Note 12 Pro 5G) :
      fluidité 90/120 mesurée (procédure `HAUT_RAFRAICHISSEMENT.md`),
      lisibilité, difficulté — avant gel des captures stores.
- [ ] **Accord budget** : toute dépense (comptes, Mac cloud, marque)
      validée une par une. Rien n'est engagé par cette checklist.

## B. Équipe (technique + contenu)

### Build & signature
- [x] Passer `bundleVersion` 1.2.0 → **3.0.0**, `AndroidBundleVersionCode`
      incrémenté (fait le 13 décembre 2026, code 5, même package) ; décider le bundle id définitif (actuellement
      `com.aimadepractical.perenoeldash` : renommable **avant** première
      publication, jamais après sans nouveau listing).
- [ ] Build **AAB release signé** (IL2CPP ARM64, targetSdk 35, minSdk 25 (réglage projet réel)),
      Play App Signing activé, test d'installation de l'AAB via piste
      interne (bundletool / Play Console), pas seulement l'APK debug.
- [ ] iOS : projet Xcode généré, archive signée, envoi TestFlight,
      test sur iPhone réel (ProMotion 120 Hz à vérifier).
- [ ] Retirer/masquer tout libellé **TEST** et le mode OWNER/admin des
      builds publics ; vérifier qu'aucun achat simulé ne peut être
      confondu avec un vrai achat (risque de rejet + tromperie).
- [ ] Icônes/splash Frost Run branchés (assets prêts dans
      `docs/identity/`, procédure `IDENTITY_FROST_RUN.md` §3) ;
      ancien `AppIcon.png` remplacé/archivé.

### Taille & performance
- [ ] Taille AAB/téléchargement mesurée (cible ≤ 200 Mo, playtest
      Linux ≈ 99 Mo — à re-mesurer sur le build store réel),
      compression textures ASTC, stripping, pas d'assets inutilisés.
- [ ] Perf appareil réel : 60/90/120 FPS mesurés (overlay), courses
      longues 10 min (échauffement), circuits les plus denses
      (village ~2 200 renderers relevés), appareils milieu de gamme.
- [ ] Démarrage à froid, mémoire, batterie ; aucune régression
      responsive 720×1280 / 1080×1920 / 1080×2400.

### Stores & conformité
- [ ] Fiches FR + EN remplies depuis `store/STORE_LISTING_FR.md` /
      `STORE_LISTING_EN.md` (limites de caractères vérifiées).
- [ ] Captures finales selon `store/SCREENSHOTS_PLAN.md` après gel
      visuel (formats Play + App Store), feature graphic 1024×500.
      Icône 512/1024 prête dans `store/assets/`.
- [ ] Produits IAP/abonnements créés dans les consoles **si** périmètre
      monétisation réelle retenu : prix alignés, restauration d'achats
      testée, conditions d'abonnement affichées (renouvellement,
      annulation) — exigence Apple/Google.
- [ ] Déclarations à saisir depuis `store/IARC_DATA_SAFETY_FR_EN.md`
      (réponses prêtes, à aligner sur AAB/SDK réels), étiquettes de
      confidentialité Apple, présence de pubs, public cible,
      conformité RGPD/ATT si SDK pub.
- [ ] Politique de confidentialité hébergée et URL renseignée partout.
- [ ] QA finale : onboarding 90 s, boucle quotidienne (dates UTC,
      changement d'heure), déblocages circuits/héros, sauvegarde
      anciennes versions, mode avion (100 % hors-ligne annoncé),
      rotation/verrouillage portrait, interruptions (appel, retour).

### Soumission
- [ ] Piste interne Play → test fermé (si requis) → production par
      paliers (déploiement progressif 10 % → 50 % → 100 %).
- [ ] TestFlight interne/externe → revue App Store → sortie manuelle
      ou automatique après approbation.
- [ ] Notes pour les relecteurs : comment tester, aucun compte requis,
      achats/pubs : état exact au jour J.
- [ ] Plan de réponse aux avis + correctif rapide (hotfix) prêt.

## C. Planning réaliste — semaine du 14 au 20 décembre 2026

| Jour | Mustapha | Équipe |
|---|---|---|
| Lun 14 | Décisions nom, prix annuel, périmètre monétisation | Gel périmètre V3, passage 3.0.0, branchement icônes/splash |
| Mar 15 | Création comptes (si accord dépenses), keystore + sauvegarde | AAB release signé, piste interne, mesures taille/perf |
| Mer 16 | Recrutement 12 testeurs, e-mail support, hébergement privacy | Captures stores, fiches FR/EN saisies, déclarations données |
| Jeu 17 | Test sur Redmi, retours gameplay | QA complète, corrections, TestFlight si Mac dispo |
| Ven 18 | Validation finale fiche + captures | Lancement test fermé Play (jour 1/14 si requis), soumission Apple |
| Sam 19 – Dim 20 | Réponses relecteurs si besoin | Surveillance revues, hotfix prêt, préparation communication |

**Lecture honnête** : « prêt production » la semaine prochaine = oui
(build signé, fiches, captures, test fermé démarré). « En ligne sur
les deux stores avant Noël » = seulement si compte Play organisation
ou ancien (pas de test fermé) **et** revue Apple rapide. Avec un
compte personnel neuf, la production Play arrive début janvier au
mieux : viser alors un lancement « Noël 12 mois » assumé plutôt qu'une
course perdue contre le 25 décembre.

## D. Risques de lancement

| Risque | Impact | Mitigation |
|---|---|---|
| Test fermé Play 12 testeurs / 14 jours (compte personnel) | Production après Noël | Lancer le test fermé dès le compte créé ; recruter large (famille, communauté AI Made Practical) |
| Revue Apple : achats simulés/TEST visibles, abonnement mal décrit, captures non conformes | Rejet, +2–7 jours par aller-retour | Masquer TEST, décrire Club Frost exactement, captures réelles du jeu |
| Revue Google : Data Safety incohérente avec la privacy policy, pubs non déclarées | Rejet / suspension fiche | Aligner déclarations sur l'état réel (voir brouillon privacy) |
| Nom « Frost Run » confondu avec homonymes | Découvrabilité faible, avis égarés | Titre complet + Niko partout, ou variante « Niko's Frost Run » |
| Performance appareil réel (120 Hz non tenu, chauffe) | Avis négatifs, promesse FPS intenable | Mesurer sur Redmi avant d'annoncer 90/120 ; Auto dégrade la qualité d'abord |
| Perte du keystore | Plus de mises à jour Play | Play App Signing + double sauvegarde dès le jour 1 |
| Promesses stores > fonctionnalités réelles | Rejet + avis 1 étoile | `store/COHERENCE_NOTE.md` : rien annoncer qui n'existe pas |
| Saisonnalité : lancement manqué en décembre | Trafic Noël perdu | Positionnement « Noël 12 mois », 8 circuits non-Noël en avant |
