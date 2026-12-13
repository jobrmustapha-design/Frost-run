# FROST RUN V3.0 — Typographie premium + présentation cinématographique

Mission UI du 13 décembre 2026 (accueil + sélection héros, finition
commerciale / trailer). Périmètre : `Scripts/UI/` (sauf
`CircuitSelectionManager.cs`), `Resources/Fonts/`, `docs/`.

## Diagnostic de départ

La police en place, `Baloo2.ttf`, est une **variable** dont le défaut est
Regular (400) : tout le « gras » de l'UI était **synthétisé** par Unity,
d'où un rendu générique malgré une bonne famille. C'est la cause
principale du retour « police plus jolie ».

## Hiérarchie typographique (toutes OFL 1.1, voir LICENSES.md)

| Rôle | Police | Fichier | Licence |
|---|---|---|---|
| Display gonflé : titres d'écran, nom du héros, score HUD/game over, compte à rebours, titre boot/pause | **Titan One** | `Resources/Fonts/TitanOne.ttf` | OFL, fichier officiel non modifié (google/fonts), RFN « Titan » |
| Boutons, badges, CTA, tagline, archétype, % de stats, bannière | **Lilita One** | `Resources/Fonts/LilitaOne.ttf` | OFL, fichier officiel non modifié, RFN « Lilita » |
| UI, HUD, chiffres score/monnaie, labels gras | **Baloo 2 ExtraBold** (800) | `Resources/Fonts/Baloo2-ExtraBold.ttf` | OFL, instance statique dérivée de la variable (fontTools) |
| Texte courant, descriptions | **Baloo 2 SemiBold** (600) | `Resources/Fonts/Baloo2-SemiBold.ttf` | OFL, idem |

- Aucun gras/italique synthétisé : la graisse vient du fichier
  (`UiFactory.LabelOn` choisit ExtraBold/SemiBold, `fontStyle=Normal` ;
  signatures en `Italic` seul).
- Symboles absents des display (★ ▶ ✓ ◆) : repli automatique vers
  Baloo 2 ExtraBold via `fallbackFontReferences` dans les `.meta`
  (vérifié sur captures : ▶ JOUER, ✓ SÉLECTIONNÉ, ★ soldes).
- `Baloo2.ttf` variable conservé : les textes 3D des autres équipes
  (`TrackManager`, `PrimitiveBuilder`) le chargent encore — bascule
  recommandée vers `Baloo2-ExtraBold` à l'intégration.
- Traitement display (`UiFactory.ApplyDisplay`) : dégradé vertical sur
  les glyphes (`UiGradientText`, multiplication donc contours sombres
  préservés), contour épais façon logo (diagonales + cardinales),
  ombre portée profonde. Auto-fit `FitText` inchangé et appliqué
  partout où il l'était (aucun chevauchement réintroduit, vérifié aux
  deux formats).

## Présentation cinématographique (accueil + sélection + boot)

Composition « trailer » 100 % code UI, au-dessus du 3D, sous le contenu,
sans toucher navigation/fonctions :

- `CinematicBackdrop` : lumière **golden hour** chaude en haut, **néons**
  cyan (gauche) / magenta (droite), halo d'accent — profondeur et
  saturation sans laver le héros (alphas calibrés sur captures).
- `HeroBurst` : rayons de soleil tournants lentement + halo derrière le
  héros (accueil/sélection) et derrière le logo (boot) ; halo cyan
  derrière le logo accueil, logo agrandi 600 → 620.
- `UiSparkles` : étincelles dorées/cyan/rose qui montent et scintillent,
  en plus de la neige existante.
- `Vignette` cinéma en dernier enfant : bords assombris, œil concentré
  sur héros/logo, non interactive.
- Boutons premium : ombre interne basse, reflet supérieur renforcé,
  liseré supérieur « verre », libellé Lilita One ; CTA JOUER agrandi
  (720×156, 96). Panneaux diagonaux sélection plus saturés.
- Nom du héros en Titan One 104, dégradé glace, contour bleu nuit,
  légère inclinaison d'affiche (−2°) ; titre d'écran Titan One dégradé
  or/orange.

Piège corrigé et documenté dans le code : un `OutlinePanel` à
remplissage transparent laisse transparaître le panneau extérieur sur
toute la surface (boutons délavés crème/rose/mint) — remplacé par un
liseré supérieur fin.

## Captures de présentation

`docs/playtest/presentation/{1080x2400,1080x1920}/{accueil,selection-heros}.png`
— vérifiées visuellement, zéro chevauchement de texte aux deux formats
(en 1080×1920 le héros passe partiellement derrière la pastille record /
le chip, layout responsive préexistant, aucun texte recouvert).

Reproduction : player Linux, argument `-presentation-capture`
(`PresentationCaptureDirector`, sortie `-pc-out <dossier>`). Le directeur
masque le temps des captures la pastille OWNER et l'onboarding première
ouverture (chrome hors expérience de présentation) et laisse pose du
héros/étincelles se stabiliser. Le circuit d'arrière-plan et les soldes
reflètent la sauvegarde partagée au moment de la capture (autres équipes
actives en parallèle) ; refaire les captures à l'intégration sur la
sauvegarde de référence si un fond précis est voulu.

## Compilation

Build Linux playtest Unity 6000.3.30f1 : **0 erreur** (plusieurs builds
successifs, dernier `Résultat : Succeeded | erreurs : 0`). Pas de
commit/APK (coordinateur).

## Restant / recommandations intégration

1. Textes 3D (panneaux piste, badges) encore en Baloo variable Regular :
   basculer sur `Baloo2-ExtraBold` (équipes pistes/personnages).
2. `CircuitSelectionManager` (hors périmètre) bénéficiera des boutons
   Lilita automatiquement ; appliquer `ApplyDisplay` à ses titres de
   circuit pour la cohérence totale.
3. Recapturer la présentation sur sauvegarde de référence (circuit
   Royaume de glace, soldes propres) pour les visuels store.
4. Valider sur appareil (Redmi) : fallback symboles et lisibilité
   Titan/Lilita en conditions réelles.
