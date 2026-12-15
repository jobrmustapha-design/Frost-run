# Licences des assets — ELARUSH: Endless Runner (Unity)

Audit mis à jour le 15 décembre 2026 (5.0.1, agent store/licences).
Règle : **tout asset dont la provenance/licence n'est pas certaine est
exclu** du projet. Aucun asset tiers « trouvé sur internet » n'est
utilisé. Statuts : ✅ prouvé · ⚠️ à prouver/archiver · 🚫 à retirer.

| Asset | Fichiers | Provenance | Licence | Statut |
|---|---|---|---|---|
| Musique (boucle) | `Assets/_Project/Audio/music.mp3`, copie `Resources/Audio/music.mp3` | Synthétisée par notre code sur la mélodie de **Jingle Bells** | Mélodie : domaine public (James Pierpont, **1857**). Enregistrement/arrangement : le nôtre, aucun échantillon tiers | ✅ commercial |
| Effets sonores (16) | `sfx_*.wav` + copies `Resources/Audio/` | Synthétisés par notre code | Aucun échantillon tiers | ✅ |
| Radio ELARUSH (11 stations) | Aucun fichier : synthèse runtime `RadioCatalog.cs` + `AudioManager.CreateStationClip` | Compositions originales générées par code (accords/basse/batterie/mélodie depuis Bpm/Seed/Wave) | Aucun échantillon, aucune mélodie sous droits | ✅ Ne jamais brancher un morceau externe sans licence écrite documentée ici |
| Police Baloo 2 | `Resources/Fonts/Baloo2.ttf` + instances `Baloo2-ExtraBold.ttf` / `Baloo2-SemiBold.ttf` (fontTools instancer) | Ek Type — Copyright 2019 The Baloo 2 Project Authors | **SIL OFL 1.1** — [`licenses/Baloo2-OFL.txt`](licenses/Baloo2-OFL.txt) | ✅ commercial ; ne pas vendre la police seule ; instances dérivées autorisées (aucun Reserved Font Name) |
| Police Titan One | `Resources/Fonts/TitanOne.ttf` | Rodrigo Fuenzalida, 2011, RFN « Titan » ; fichier officiel **non modifié** (google/fonts) | **SIL OFL 1.1** — [`licenses/TitanOne-OFL.txt`](licenses/TitanOne-OFL.txt) | ✅ commercial ; ne pas modifier/renommer (RFN) |
| Police Lilita One | `Resources/Fonts/LilitaOne.ttf` | Juan Montoreano, 2011, RFN « Lilita » ; fichier officiel **non modifié** (google/fonts) | **SIL OFL 1.1** — [`licenses/LilitaOne-OFL.txt`](licenses/LilitaOne-OFL.txt) | ✅ commercial ; ne pas modifier/renommer (RFN) |
| Logo / icône / splash ELARUSH | `Art/Identity/logo_elarush.png`, `icon_512.png`, `icon_1024.png`, `round_icon_1024.png`, `adaptive_*_432.png`, `splash_elarush.png`, `Resources/Identity/logo_elarush.png`, `docs/identity/elarush_*` | **Image générée par IA pour ce projet**, duo Elaphe/Arsalan fond blanc premium validé par Mustapha le 15/12/2026 ; aucun élément tiers identifié visuellement | Conditions d'utilisation commerciale du générateur **à archiver** (outil, date, plan) | ⚠️ usage non prouvé tant que la trace des conditions n'est pas archivée ; déclarer l'asset IA dans Play Console à la soumission |
| Planches personnages Elaphe/Arsalan | Hors repo (`workspace/your_files/elarush-personnages/`) ; modèles en jeu procéduraux | Générées par IA, validées par Mustapha le 15/12/2026 ; héros 3D reconstruits par code | Idem logo | ⚠️ même trace à archiver |
| Modèles 3D, décors (11 circuits dont Paris/New York), matériaux, UI | Générés par code au runtime (primitives + shaders URP) | Code du projet (`HeroFactory`, `VipCircuitBuilders`, …) | — | ✅ aucun asset externe. Marques : enseignes génériques uniquement (CAFÉ/HOTEL/TAXI/SUBWAY/ELARUSH), voir vigilance Tour Eiffel ci-dessous |
| SDK Google Mobile Ads (AdMob) | `Packages/com.google.ads.mobile/` (+ External Dependency Manager via OpenUPM) | Google, via OpenUPM | **Apache 2.0** — `Packages/com.google.ads.mobile/LICENSE.md` ; service AdMob soumis aux conditions Google | ✅ |
| Packages Unity (URP 17.3.0, uGUI 2.0.0, modules, test-framework 1.4.5) | `Packages/manifest.json` | Unity Technologies, Unity Package Manager | Conditions Unity (Personal/Pro selon éligibilité revenus) | ✅ |
| GameCI (CI GitHub Actions) | `.github/workflows/*.yml` | `game-ci/unity-builder`, `game-ci/unity-request-activation-file` | MIT ; image Unity soumise aux conditions Unity + activation du compte de Mustapha | ✅ |
| Écran de chargement ELARUSH | `Assets/_Project/Resources/Identity/loading.png` | Copie de `splash_elarush.png` (logo duo validé), remplacée le 15/12/2026 (5.0.1) : l'ancien visuel FROST RUN ne part plus dans le build ; aucune référence code/scène trouvée, GUID conservé | Idem logo IA | ⚠️ même trace conditions générateur à archiver |
| Anciens visuels FROST RUN | `Art/Identity/logo_frost_run*.png`, `loading_1080x1920.png`, `docs/identity/icon_1024.png`, `logo_frost_run.png`, `docs/store/assets/*` | Ère FROST RUN (13/12) | — | 🚫 Ne pas uploader en store ; archiver hors `Assets/` après vérification des références |

## Points de vigilance

- **Jingle Bells** : seule la mélodie de 1857 est du domaine public.
  Ne jamais remplacer `music.mp3` par un enregistrement commercial
  sans licence. Notre version synthétisée est sûre.
- **Polices** : garder les textes OFL dans `docs/licenses/`.
  Titan One / Lilita One : Reserved Font Names — fichiers utilisés
  tels quels, jamais modifiés ni renommés en interne.
- **Logo IA** : archiver outil/date/conditions commerciales du
  générateur avant soumission ; cocher la déclaration IA par asset
  dans Play Console (icône, feature graphic dérivé du logo).
- **Marque ELARUSH** : nom exact non trouvé sur Play/App Store/web
  le 15/12/2026 (vigilance ELORUSH) mais **aucune recherche formelle**
  (TMview/EUIPO/USPTO/INPI, classes 9+41) : à faire avant dépôt ou
  soumission. Ne pas présenter le nom comme juridiquement libre.
- **Paris / New York** : noms de villes en usage descriptif, enseignes
  et skyline génériques, aucun logo de marque. **Tour Eiffel** :
  structure domaine public, mais le circuit la montre **illuminée au
  crépuscule** (contour doré scintillant) ; l'éclairage nocturne est
  une œuvre protégée gérée par la Société d'Exploitation de la Tour
  Eiffel, usage commercial d'images de la tour illuminée de nuit
  soumis en principe à autorisation. Rendu 3D stylisé ≠ photo (risque
  réduit, non nul) : décision Mustapha avant commercialisation
  (licence/avis, ou atténuer la signature illuminée) et ne pas la
  mettre en avant sur les visuels store d'ici là. Détail :
  `store/AUDIT_STORE_LICENCES_5_0_1.md` §4.
- **Nouveaux assets** : avant d'ajouter un son, une image, un modèle
  ou une police, noter ici provenance exacte et licence. En cas de
  doute : ne pas l'ajouter.
