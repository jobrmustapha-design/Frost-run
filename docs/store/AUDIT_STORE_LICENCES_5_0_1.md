# ELARUSH 5.0.1 — Audit store / licences (agent 5)

Audit du 15 décembre 2026, sur l'arbre 5.0.1 commité. **Aucun upload
store, aucune dépense.** Classement par statut de preuve :
**PROUVÉ** (vu dans un fichier/capture inspectée), **À PROUVER**
(plausible, preuve absente), **NON CONFORME / À REFAIRE**.

## 1. Fiches Play / App Store

| Élément | Statut | Preuve / action |
|---|---|---|
| Titre `ELARUSH: Endless Runner` (23 car.), sous-titres, descriptions courte/longue FR+EN | PROUVÉ | `STORE_LISTING_FR.md` / `STORE_LISTING_EN.md` réalignées audit 5.0.1 : 11 circuits, 7 héros, radio 11/5, mythiques+VIP = Club/À vie, Pass sans mythiques, prix € conditionnés au billing réel |
| Prix/abonnement annoncés | À PROUVER | Condition écrite en tête des fiches : ne publier les prix que si IAP réels branchés+testés ; sinon retirer et déclarer « aucun achat ». Pub récompensée AdMob à déclarer dans tous les cas |
| Privacy / IARC / Data Safety | PROUVÉ (brouillons) | ELARUSH, pseudo local déclaré ; placeholders `[ÉDITEUR]`, `[E-MAIL SUPPORT]`, `[DATE D'EFFET]` + URL hébergée restent à compléter par Mustapha |
| Déclaration IA Play Console | À FAIRE à la soumission | Le logo/icône ELARUSH est une image générée par IA validée par Mustapha le 15/12 : cocher la déclaration « contenu généré/édité par IA » par asset concerné (icône, feature graphic si dérivé du logo) dans Play Console. Les captures de gameplay réel ne sont pas des assets IA |
| Marque ELARUSH | À PROUVER | Nom exact non trouvé sur Play/App Store/web le 15/12 (vigilance ELORUSH) ; **aucune recherche formelle** TMview/EUIPO/USPTO/INPI classes 9+41 faite : à faire avant dépôt/soumission, ne pas présenter le nom comme « libre » |

## 2. Icône / feature graphic / captures

| Asset | Statut | Preuve / action |
|---|---|---|
| `docs/store/assets/icon-512.png`, `icon-1024.png` | **NON CONFORME — NE PAS UPLOADER** | Inspectés : ancien Père Noël, ère FROST RUN (13/12) |
| `docs/store/assets/feature-graphic-1024x500.png` | **NON CONFORME — NE PAS UPLOADER** | Inspecté : « FROST RUN / ENDLESS ADVENTURE », Niko, HUD record visible |
| `docs/store/assets/screenshots-fr/` (8) | **NON CONFORME — NE PAS UPLOADER** | 13/12, ère 9 circuits/5 héros, bandeau accroche couvrant le HUD ; aucun jeu EN |
| Icône ELARUSH source | PROUVÉ (visuel) | `docs/identity/elarush_icon_512.png` + `Assets/_Project/Art/Identity/icon_512.png`/`icon_1024.png` (15/12) : duo Elaphe/Arsalan + ELA/RUSH, fond blanc premium validé. 512×512, ~508 Ko (< 1 024 Ko Play) |
| Icône store finale | À REFAIRE (export) | L'image a des **coins arrondis cuits** dans le fichier : Play demande un carré plein (il applique son masque). Exporter une version full-bleed carrée 512×512 PNG 32 bits sRGB, vérifier lisibilité à 48 px (« ENDLESS RUNNER » illisible en petit : acceptable, ELA/RUSH reste lisible) |
| Feature graphic ELARUSH 1024×500 | **À CRÉER** | Aucun fichier ELARUSH : logo duo + gameplay Paris ou poursuite Givre, JPEG/PNG 24 bits sans alpha, sujet centré (bords rognés selon surfaces), texte = logo seulement |
| Captures 5.0.0 `docs/playtest/captures-5.0.0/720x1280/` (21) | PROUVÉ mais **non store** | Inspectées (Paris/NY) : filigrane « Development Build », format unique 720×1280, FR seulement. Preuve QA, pas fiche |
| Captures store finales | **À PRODUIRE après gel release** | Build production sans TEST/OWNER/filigrane, 1080×1920 (9:16, ratio Play ≤ 2:1), 8 FR + 8 EN selon `SCREENSHOTS_PLAN.md` mis à jour (11 circuits, 7 héros, Paris, New York), aucun prix visible |

## 3. Ressources embarquées — inventaire licences

Détail et conditions dans `docs/LICENSES.md` (mis à jour ce jour).

| Ressource | Statut | Base |
|---|---|---|
| Polices Baloo 2 (+ instances), Titan One, Lilita One | PROUVÉ | SIL OFL 1.1, textes dans `docs/licenses/` ; RFN Titan/Lilita respectés (fichiers non modifiés) |
| `music.mp3` (Jingle Bells synthétisé maison) + 16 SFX | PROUVÉ | Mélodie domaine public 1857, enregistrement maison, aucun échantillon tiers |
| Radio 11 stations | PROUVÉ | Synthèse par code (`RadioCatalog`/`AudioManager`), aucun fichier tiers. Texte droits joueur corrigé FROST RUN → ELARUSH ce jour |
| Modèles/décors/UI procéduraux (primitives, matériaux) | PROUVÉ | Code du projet, aucun asset externe dans `Assets/_Project` hors polices/audio/identité |
| Logo/icône/splash ELARUSH, planches Elaphe/Arsalan | À PROUVER (droits) | Images générées par IA pour le projet, validées par Mustapha 15/12, aucun élément tiers identifié visuellement. **Archiver les conditions d'utilisation commerciale du générateur** et la date/outil : sans cette trace, le droit d'usage n'est pas prouvé |
| SDK Google Mobile Ads (`Packages/com.google.ads.mobile`) | PROUVÉ | Apache 2.0, `LICENSE.md` inclus dans le package ; usage AdMob soumis aux conditions Google/AdMob (compte de Mustapha) |
| Packages Unity (URP 17.3.0, uGUI 2.0.0, modules, test-framework) | PROUVÉ | `Packages/manifest.json`, conditions Unity (Personal selon éligibilité revenus) |
| GameCI (CI) | PROUVÉ | MIT ; image Unity soumise à l'activation du compte |
| `Assets/_Project/Resources/Identity/loading.png` | **CORRIGÉ 5.0.1 intégration** | Était l'écran « FROST RUN » embarqué via `Resources/` ; remplacé par copie du splash ELARUSH (GUID conservé), aucune référence code/scène/prefab trouvée |
| `Assets/_Project/Art/Identity/logo_frost_run*.png`, `loading_1080x1920.png`, anciens `docs/identity/icon_1024.png` etc. | À NETTOYER | Hors `Resources/` (non embarqués sauf référence scène/prefab) mais source de confusion/upload par erreur : archiver hors `Assets/` ou supprimer après vérification des références |

## 4. Risques marques — Paris / New York / logos

Vérifié dans `VipCircuitBuilders.cs` (code lu) + captures Paris/NY inspectées :

- **Enseignes 100 % génériques** : `CAFÉ`, `HOTEL`, `TAXI`, `SUBWAY`,
  `ELARUSH`, `VIP ★`, `NEW YORK`, arc portant `ELARUSH`. Aucun logo de
  marque, aucune enseigne réelle, pas de « I ❤ NY », pas de Statue de
  la Liberté / Empire State / Chrysler reproduits (skyline générique
  à retraits/flèches). Taxis jaunes + damier + globe vert métro :
  codes visuels génériques de la ville, risque faible.
- **Noms de villes** Paris / New York dans les fiches et le jeu :
  usage descriptif/nominatif d'un décor, risque faible en soi.
- **Tour Eiffel** : silhouette stylisée procédurale, structure dans le
  domaine public (Gustave Eiffel †1923). **Point de vigilance réel** :
  le circuit est au crépuscule avec tour **illuminée** (contour doré,
  scintillements, phare pulsant dans le code). L'éclairage nocturne de
  la Tour Eiffel est une œuvre protégée gérée par la Société
  d'Exploitation de la Tour Eiffel ; l'usage professionnel/commercial
  d'images de la tour illuminée de nuit requiert en principe une
  autorisation préalable. Notre rendu est une interprétation 3D
  stylisée, pas une photo, ce qui réduit le risque sans l'annuler.
  Options avant commercialisation : (a) avis/licence SETE, ou
  (b) atténuer la signature « illuminée de nuit » (tour en lumière du
  jour/crépuscule sans scintillement caractéristique). **Décision
  Mustapha, pas tranchée ici.** Ne pas mettre la tour illuminée en
  avant sur la feature graphic/capture n°1 tant que ce n'est pas tranché.
- **Arc de triomphe / obélisque / dôme doré** : monuments anciens,
  versions génériques stylisées (dôme explicitement « sans reproduction
  d'un bâtiment précis »), risque faible.
- **Héros** Niko/Santa/Zia/Kai/Amira/Elaphe/Arsalan + Givre :
  créations originales du projet, aucun personnage sous licence.
  « Santa »/Père Noël : figure folklorique générique.
- Ceci n'est **pas un avis juridique** : recherche marque formelle +
  point Tour Eiffel à valider avant soumission commerciale.

## 5. Docs mis à jour ce jour (sûr, sans upload)

- `docs/LICENSES.md` : réécrit ELARUSH 5.0.1 (radio, logo IA, AdMob,
  Paris/NY, anciens assets FROST à retirer).
- `docs/store/SCREENSHOTS_PLAN.md` : plan ELARUSH 11/7 + Paris/NY,
  assets existants marqués NE PAS UPLOADER.
- `docs/store/COHERENCE_NOTE.md`, `docs/PRODUCTION_CHECKLIST.md` :
  bannière HISTORIQUE FROST RUN V3 en tête (contenu conservé).
- `STORE_LISTING_FR/EN.md` : note déclaration IA Play ajoutée en tête.
- `RadioCatalog.cs` : texte droits joueur FROST RUN → ELARUSH.
- Ce fichier.

## 6. Bloqueurs store restants (hors périmètre agent 5)

Billing réel ou retrait des prix, build release sans TEST/OWNER prouvé,
keystore/Play App Signing, comptes Play/Apple + test fermé 12×14 j si
compte personnel, privacy hébergée, captures/feature ELARUSH finales,
test Redmi Mustapha, recherche marque ELARUSH, décision Tour Eiffel
illuminée, trace des droits du logo IA. **Rien n'est VALIDÉ avant le
test Redmi de Mustapha.**
