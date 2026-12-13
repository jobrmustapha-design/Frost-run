# FROST RUN — 9 circuits, météo par circuit, sélection (V2.0 → livraison V3.0.0)

## Les 9 circuits (ordre de progression / affichage)

| # | Circuit | Signatures décor | Obstacles signatures | Météo (Auto) | Difficulté | Récomp. | Déblocage |
|---|---------|------------------|----------------------|--------------|-----------|----------|-----------|
| 1 | Royaume de glace | Palais de glace, tunnel de cristal, lac gelé, forêt de sapins (zones internes), aurores | Bonhomme de neige, barrières givrées, blocs de glace | **Neige** permanente | ★★ | ×1,0 | Libre |
| 2 | Village de Noël | Marché, chalets, sapin géant, gare (zones internes) | Stands de marché, caisses/tonneaux, auvents | **Neige occasionnelle** (~55 % du temps) | ★ | ×0,9 | Libre |
| 3 | Forêt enchantée | Arbres géants, champignons lumineux, cristaux, lanternes lucioles, lune, étang magique | Champignons lumineux, arche de racines, champignon géant | Brume + feuilles | ★★ | ×1,1 | 40 ★ ou 500 m |
| 4 | Désert doré | Dunes, temples, oasis/palmiers, soleil | Jarres, temple, boule de sable | Soleil + vent de sable | ★★★ | ×1,2 | 100 ★ ou 900 m |
| 5 | Jungle tropicale | Cascades, pont suspendu, ruines/temple | Plante carnivore, troncs, ruines | Pluie (traînées + éclaboussures) | ★★★ | ×1,25 | 180 ★ ou 1 300 m |
| 6 | Ville futuriste | Gratte-ciel néons, véhicules volants, enseignes | Barrières holographiques, blocs néon | Pluie néons | ★★★★ | ×1,4 | 280 ★ ou 1 800 m |
| 7 | Île tropicale | Océan des deux côtés, plages, palmiers, phare à faisceau tournant, bateaux, port | Parasol géant, arche de palmiers, surfs/caisses | Soleil + averses occasionnelles (~30 %) | ★★★ | ×1,3 | 400 ★ ou 2 400 m |
| 8 | Montagnes fantastiques | Sommets enneigés, vallées, grotte de cristal, cascade, pont de pierre, refuge, télécabine, rochers flottants | Rochers/cristal, arche rocheuse | Brouillard + vent | ★★★★ | ×1,5 | 550 ★ ou 3 200 m |
| 9 | Royaume volcanique | Rivières de lave, volcan, fumerolles, pont dangereux « ⚠ LAVE », geysers, gardiens de lave | Rochers de lave, arche de basalte, gardien de lave | Cendres + braises, fumée | ★★★★★ | ×1,6 | 750 ★ ou 4 200 m |

Chaque circuit a sa palette fog/ambient/ciel, son ambiance sonore procédurale
(`CircuitAmbience`, boucles générées, fondu croisé), ses zones mécaniques
(boost ville/île/volcan/jungle, vent désert/montagnes, glissant
glace/village/mousse forêt) et sa vitesse de progression modulée par la
difficulté. Le circuit choisi est le circuit joué : aucune alternance forcée.
Seuls glace et village alternent des zones **internes** cohérentes.

## Règle météo absolue

En mode Auto, la neige n'existe que sur Royaume de glace et Village de Noël.
Trois verrous indépendants :

1. Profil météo du circuit (`CircuitCatalog.BaseWeather` /
   `EnvironmentZones.GetTrackWeather`) : `HasSnow` faux hors circuits neige.
2. Neige ambiante globale (`EffectsManager`) : cible calculée depuis le
   profil du circuit courant, particules effacées dès la sortie d'un circuit
   neige — plus de forçage « course = neige ».
3. Particules de segments : type de précipitation du circuit uniquement
   (sable, feuilles, pluie étirée, cendres, brouillard…), étoiles du ciel
   masquées sur les circuits de jour (désert, île) pour ne pas simuler des
   flocons.

Toggles admin OWNER respectés via `OwnerOverrides` (météo on/off par circuit,
mode forcé, circuit activé/désactivé, difficulté/récompenses, déblocage forcé,
mode TEST = tout débloqué). Un forçage explicite `WeatherMode.Snow` par
l'owner peut déroger ailleurs : c'est une décision admin, jamais le défaut.

## Écran de sélection

- Accès : nav bas « Circuits » (5 entrées) + moitié droite du chip accueil.
- Grille 3×3 de cartes illustrées (mini-scènes procédurales étalonnées :
  saturation/vignette), badge ✓ sur le circuit choisi, voile + 🔒 + condition
  sur les verrouillés.
- Panneau détail : illustration, nom, accroche, difficulté, récompenses
  effectives (owner inclus), météo, héros recommandés, record du circuit,
  signature ou condition de déblocage, badge « Circuit choisi » / « Mode TEST ».
- Aperçu 3D réel du circuit focalisé derrière l'écran (décor + atmosphère) ;
  tap sur une carte débloquée = sélection persistée immédiate ; tap sur une
  carte verrouillée = focus + aperçu sans sélection ; bouton « Jouer ce
  circuit » lance la course sur le circuit focalisé s'il est débloqué.
- Déblocage par étoiles cumulées **ou** distance record, figé dans la
  sauvegarde, toast de célébration à l'ouverture de l'écran.
- Sauvegarde additive compatible : `SelectedCircuit`, `UnlockedCircuits`,
  `CircuitBestDistances[9]` (anciennes sauvegardes relues sans perte ;
  sélection devenue inaccessible → repli Royaume de glace).

## Pièces dorées (retour Mustapha)

Or PBR brillant : métal 0,95, smoothness 0,90, jaune-or saturé
(0xFFB92E → 0xFFE98A), émission subtile 0,30–0,55, éclats d'étoile aux coins
de la pièce, rotation/flottement existants. Anneau boost et cadeau doré
alignés sur le même or.

## Pastille OWNER

Réduite (124×48), déplacée au-dessus de la nav (y ≈ 186) et à gauche de la
bande toast : ne recouvre plus rien, appui long conservé, scaler aligné
match-width comme le canvas joueur (1080×1920 et 1080×2400).

## Preuves

- Captures course par circuit : `docs/playtest/circuits/01-…` à `09-…`
  (1080×2400), sélection `selection-circuits.png` (2400) et
  `selection-circuits-1080x1920.png` (+ variantes mode TEST).
- Captures présentation sans HUD, caméra dynamique, héros en pose 3/4 :
  `docs/playtest/circuits/presentation/presentation-01-…` à `09-…`
  (argument `-circuit-presentation`).
- Playtest automatisé `-circuit-capture` : sélection, course réelle sur les
  9 circuits, journal météo + systèmes de neige actifs (0 hors circuits
  neige), renderers actifs par circuit.
- Tests logiques : `tools/logic-tests` (circuits/météo/déblocage/sélection/
  récompenses + simulation de génération 0 rangée impossible).

## Limites honnêtes

- Illustrations de cartes procédurales (pas des rendus 3D capturés) ;
  l'aperçu 3D réel derrière l'écran compense.
- Train/wagons gardent le thème Noël sur tous les circuits (identité
  ferroviaire FROST RUN), non reskinnés par circuit.
- Ambiances sonores procédurales non validées à l'écoute sur téléphone.
- Renderers actifs relevés en course ~800–2 200 selon circuit (village le
  plus dense) sur machine de test logicielle ; pas un FPS téléphone.
