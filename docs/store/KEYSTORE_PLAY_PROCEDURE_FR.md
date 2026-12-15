# ELARUSH — Signature production + préparation Google Play

> Audit du 15 décembre 2026 (agent 3/6). Aucun keystore de production
> n'est créé par l'équipe, aucun secret n'est généré ni ne doit passer
> par le chat ou git. L'APK 5.0.0 livré pour test Redmi est signé en
> **debug** (`androidUseCustomKeystore: 0`) : il ne doit jamais être
> envoyé tel quel sur Play.

## 1. Exigences Play en vigueur (décembre 2026) vs état du projet

| Exigence | Règle actuelle | État ELARUSH 5.0.0 |
|---|---|---|
| **Target SDK** | Depuis le **31/08/2026**, nouvelles apps et mises à jour téléphone/tablette : **Android 16 (API 36) minimum**. L'extension possible jusqu'au 01/11/2026 est expirée. Une app en API 35 serait **refusée à l'upload**. | ✅ **Corrigé le 15/12/2026** : `AndroidTargetSdkVersion: 36` (ProjectSettings) **et** `AndroidApiLevel36` dans `ProjectSetup.cs` (sinon `EnsureProject`, appelé avant chaque build, réécrivait 35). Unity installé 6000.3.30f1 contient le SDK `android-36`, build-tools 36.0.0 et l'enum `AndroidApiLevel36` : compatible. ⚠️ Non prouvé par un build dans cet audit (build interdit) : à valider au prochain build + test Android 16 (retour prédictif activé par défaut en API 36, orientation ignorée sur grands écrans ≥ 600 dp, edge-to-edge). |
| **Format** | **AAB obligatoire** pour les nouvelles apps (depuis août 2021), pas d'APK. > 200 Mo : Play Asset/Feature Delivery. | ✅ Menu `ELARUSH/Build Android AAB (Play Store)` présent (`buildAppBundle = true`). Aucun AAB produit dans cet audit. |
| **Play App Signing** | Obligatoire pour utiliser les app bundles : Google détient la **clé de signature finale**, Mustapha signe les uploads avec sa **clé d'envoi (upload key)**. Clé d'envoi perdue = réinitialisable par le propriétaire du compte. | ❌ Pas encore : pas de compte/app Play, pas de clé d'envoi. Procédure §2. |
| **64-bit** | Code natif = bibliothèques 64-bit obligatoires (`arm64-v8a`). | ✅ IL2CPP + `AndroidTargetArchitectures: 2` (ARM64 seul), minSdk 25. À confirmer dans l'AAB final (`lib/arm64-v8a/`). |
| **Pages mémoire 16 KB** | Apps ciblant API 35+ : support 16 KB requis sur appareils 64-bit ; **à partir du 01/02/2027**, les mises à jour non conformes ne pourront plus être publiées. | ⚠️ À vérifier sur l'AAB final (alignement LOAD 0x4000 de chaque `.so`, y compris plugins natifs AdMob) via l'avertissement Play Console / `bundletool`. Unity 6 récent est aligné 16 KB côté moteur, les plugins tiers restent à prouver. |
| **Test fermé** | Compte **personnel créé après le 13/11/2023** : test fermé avec **≥ 12 testeurs opt-in en continu pendant ≥ 14 jours**, puis demande d'accès production (revue Google). Le test interne ne compte pas. Comptes organisation / personnels anciens : non concernés. | ❓ Type de compte Mustapha inconnu. Si compte personnel neuf : chemin critique = recruter 15 testeurs (marge si abandon, le compteur repart à zéro pour celui qui se désinscrit) dès l'AAB prêt. |
| **Data Safety + privacy** | Formulaire Data Safety **obligatoire pour toutes les apps** (même sans collecte ; exempté seulement en test interne exclusif), cohérent avec la politique de confidentialité, dont l'**URL publique** est requise. Déclarer aussi le comportement des SDK tiers. Déclarations séparées : **contient des pubs**, **Advertising ID**. | ⚠️ Brouillons prêts (`IARC_DATA_SAFETY_FR_EN.md`, `PRIVACY_POLICY_FR_EN.md`) mais datés 3.1, champs `[ÉDITEUR]`/`[E-MAIL SUPPORT]`/`[DATE]` vides, **URL non hébergée**. AdMob réel branché (SDK 11.7.0, UMP) ⇒ déclarer : pubs oui, AD_ID oui, collecte/partage SDK (localisation approximative via IP, interactions pub, diagnostics, identifiants d'appareil) finalités publicité/analytics/anti-fraude, chiffré en transit — à aligner sur la disclosure officielle Google Mobile Ads au jour de la saisie. |
| **Classification** | Questionnaire IARC + public cible obligatoires avant production. | ⚠️ Réponses préparées dans `IARC_DATA_SAFETY_FR_EN.md`, à saisir et à réaligner sur l'état final (achats réels ou non). |
| **Achats (si activés)** | Google Play Billing Library **8+** pour les nouvelles apps/mises à jour (fin de l'extension v7 le 01/11/2026). | ⚠️ Aucun billing réel branché (simulation TEST). Choix avant soumission : lancement sans achats réels (simulations retirées/masquées) **ou** branchement Billing 8+. Ne jamais annoncer un achat non fonctionnel. |
| **Compte développeur** | 25 $ une fois, vérification d'identité ; coordonnées publiques selon type de compte. | ❌ À créer par Mustapha, dépense uniquement sur son accord explicite. |

Sources (consultées le 15/12/2026) :
- Target API : https://support.google.com/googleplay/android-developer/answer/11926878?hl=en-GB
- Test fermé : https://support.google.com/googleplay/android-developer/answer/14151465?hl=en-GB
- AAB / Play App Signing : https://support.google.com/googleplay/android-developer/answer/9844279?hl=en-GB
- Signature Android : https://developer.android.com/studio/publish/app-signing.html
- 64-bit : https://developer.android.com/games/optimize/64-bit
- Pages 16 KB : https://developer.android.com/guide/practices/page-sizes
- Data Safety : https://support.google.com/googleplay/android-developer/answer/10787469?hl=iw
- Compatibilité Unity/API 36 : https://docs.unity.com/en-us/engine/6000.0/manual/platform-specific/android/introducing/requirements-and-compatibility

## 2. Procédure keystore production (Mustapha crée, l'équipe ne touche aucun secret)

Décisions **avant** le premier upload (irréversibles en pratique) :
- **Package name définitif** : actuel `com.aimadepractical.perenoeldash`.
  Le changer après première publication = nouveau listing, perte des
  avis/installations. Trancher « perenoeldash » vs nom ELARUSH avant
  création de l'app dans Play Console.
- Nom affiché final (recommandé : « ELARUSH: Endless Runner »).

Étapes, par Mustapha (ou en sa présence, mots de passe hors chat) :

1. Créer le compte Google Play Developer (25 $, accord explicite),
   vérifier identité/paiement/taxes demandés. Noter le **type de
   compte** (personnel vs organisation) : il décide du test fermé.
2. Créer l'application dans Play Console avec le package définitif.
3. Générer la **clé d'envoi** localement, au choix :
   - Unity : *Project Settings → Player → Android → Publishing
     Settings → Keystore Manager → Create New* (keystore + alias),
     puis cocher **Use Custom Keystore** au moment du build release ;
   - ou JDK : `keytool -genkeypair -v -keystore elarush-upload.jks -alias elarush-upload -keyalg RSA -keysize 2048 -validity 10000`
     (validité ~27 ans ; Google recommande une validité longue,
     au-delà de 2033 pour les clés de signature).
   Mots de passe forts, uniques, **jamais** dans le chat, un fichier du
   repo ou un message. `.gitignore` exclut déjà `*.keystore`/`*.jks`.
4. **Sauvegarde double immédiate** : coffre de mots de passe + copie
   hors machine (support chiffré). Tester la restauration une fois.
   Avec Play App Signing, une clé d'envoi perdue peut être
   réinitialisée par le propriétaire du compte ; sans sauvegarde des
   mots de passe, chaque build devient un blocage.
5. Build AAB release signé avec cette clé d'envoi (menu
   `ELARUSH/Build Android AAB`), `AndroidBundleVersionCode` **incrémenté
   à chaque upload** (actuel : 14 ; Play refuse un code déjà utilisé).
6. Premier upload (piste **interne** d'abord) : Play Console propose
   **Play App Signing** — accepter, laisser Google générer la clé de
   signature finale. La clé de Mustapha devient la clé d'envoi.
   Noter les empreintes SHA-1/SHA-256 du certificat de signature
   (Play Console → *Release → Setup → App signing*) : ce sont elles
   (pas celles de la clé d'envoi) qu'il faudra déclarer dans
   AdMob/Firebase/Google Cloud si un jour nécessaire.
7. Tester l'installation **depuis Play** (piste interne) sur le Redmi :
   c'est le seul test qui prouve signature + AAB + API 36 ensemble.
8. Remplir *App content* : Data Safety, privacy policy URL, pubs,
   Advertising ID, IARC, public cible — alignés sur l'AAB réel.
9. Si compte personnel récent : piste **fermée**, ≥ 12 testeurs opt-in
   14 jours continus (recruter 15), recueillir de vrais retours, puis
   demande d'accès production depuis le Dashboard.
10. Production par paliers (déploiement progressif), surveillance
    Android Vitals (crashs/ANR) et avis.

L'équipe peut préparer l'AAB et la documentation ; la saisie des mots
de passe du keystore et l'upload restent sous le contrôle de Mustapha,
ou se font en sa présence. Aucun mot de passe ne transite par le chat.

## 3. Checklist avant premier envoi

- [ ] Package name + nom final tranchés (voir §2).
- [ ] Build AAB API 36 signé clé d'envoi, installé depuis la piste
      interne Play sur Redmi (preuve réelle, pas seulement l'APK debug).
- [ ] AAB inspecté : `lib/arm64-v8a/` présent, alignement 16 KB des
      `.so`, manifeste fusionné (permissions réelles : INTERNET, AD_ID…),
      taille de téléchargement mesurée.
- [ ] Simulations TEST / mode OWNER invisibles dans le build public,
      ou billing réel branché/testé si achats annoncés.
- [ ] Politique de confidentialité complétée (éditeur, e-mail support,
      date), hébergée en URL publique stable, lien aussi dans le jeu.
- [ ] Data Safety + pubs + Advertising ID + IARC saisis, cohérents
      entre eux et avec le SDK AdMob réellement intégré.
- [ ] Fiches FR/EN, icône 512, feature graphic 1024×500, captures
      finales sans TEST/OWNER (voir `SCREENSHOTS_PLAN.md`).
- [ ] `app-ads.txt` hébergé sur le domaine du développeur déclaré
      (brouillon : `docs/store/app-ads.txt`) pour la monétisation AdMob.
- [ ] Testeurs fermés recrutés si compte personnel récent (chemin
      critique calendaire : 14 jours minimum incompressibles).
