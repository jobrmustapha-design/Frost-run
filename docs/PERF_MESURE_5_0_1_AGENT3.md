# ELARUSH 5.0.1 — Perf agent 3 : mesures, blocage, protocole Redmi

> **Intégration finale 5.0.1 (15/12 soir)** : licence réactivée et
> rebuild Android fait (voir `RAPPORT_BUILD_5_0_1.md`) ; le blocage
> licence ci-dessous est périmé. La mesure perf « après » runtime
> reste non faite : protocole Redmi §8 / perfprobe toujours ouverts.
> Correctif HUD allocations appliqué à l'intégration (caches par valeur).

15 décembre 2026, ~22 h 25 Paris. Base : `docs/PERF_AUDIT_5_0_1.md`.
Aucun FPS Redmi revendiqué, aucune refonte, aucune baisse de qualité
appliquée par cet agent.

## Verdict

**BLOQUÉ — mesure « après » impossible ici, pour deux raisons prouvées :**

1. **Licence Unity rejetée.** Dernier export 5.0.1
   (`build/logs/export-5.0.1.log`, 21 h 17) : `Licensing::Client
   Error: Code 404 … Found 0 entitlement groups` puis `No valid Unity
   Editor license found` (exit 198 selon le rapport d'intégration).
   Aucun APK 5.0.1, aucun player Linux 5.0.1 : le player
   `build/LinuxPlaytest/Elarush` date de 19 h 45 = **5.0.0, avant
   optimisations**. Le relancer ne mesurerait que l'« avant ».
2. **RAM saturée par les agents parallèles** au moment de la mesure :
   321–441 Mo disponibles sur 7 997 Mo, alors que le player 5.0.0
   mesuré à l'audit occupait ~1,06 Go RSS. Le lancer aurait provoqué
   du swap/OOM et des chiffres pollués, pas une mesure.

Donc : « avant » = chiffres réels de l'audit ; « après » = gains
**analytiques recalculés depuis les formules du code** (ci-dessous),
pas des mesures runtime. Tout gain FPS/tris global reste **non prouvé**
tant que le rebuild + perfprobe n'a pas tourné.

## Avant (mesuré, audit 5.0.1, player Linux 5.0.0, rendu logiciel)

- Renderers actifs début de course : **1 507 puis 1 551**
  (borne haute : frustum culling et SRP Batcher non comptés).
- Segment de décor 20 m après fusion : **71–137 renderers**,
  **52–100 buckets**, **177 798–342 414 triangles/segment**.
  6 segments visibles ⇒ ordre de grandeur 1–1,5 M tris soumis avant
  culling détail (> 42 m) / far (> 72 m).
- **RSS ≈ 1,06 Go** en course (Mesa logiciel inclus, non transposable
  à Android, mais empreinte élevée).
- Palette matériaux partagée : 64. APK 5.0.0 : 98 Mo ;
  `Elarush_Data` Linux : 70 Mo.

## Après (analytique, recalculé indépendamment depuis le code)

Optimisations vérifiées présentes dans l'arbre 5.0.1 :
`LodTier` (≤ 0,34 m → palier 2 ; ≤ 0,60 m → palier 1 ; au-delà
résolution 5.0.0 inchangée), `SplitDetailTier = false` obstacles +
collectibles, animation collectibles coupée > 55 m, animation décor
coupée segment > 68 m, buffers merger réutilisés.

Triangles par primitive, recalculés depuis les formules lathe/torus/
boîte du code (pas repris de l'audit — correction capsule incluse) :

| Primitive | 5.0.0 (palier 0) | Palier 1 | Palier 2 | Gain |
|---|---|---|---|---|
| Sphère | 952 | 572 | 288 | −40 % / −70 % |
| Blob | 1 064 | 660 | 352 | −38 % / −67 % |
| Torus | 896 | 624 | 400 | −30 % / −55 % |
| Capsule | 572 (audit disait ~660) | 418 | 288 | −27 % / −50 % |
| Cylindre | 224 | 176 | 128 | −21 % / −43 % |
| Cône | 728 | 572 | 416 | −21 % / −43 % |
| Boîte arrondie | 432 | 300 | 192 | −31 % / −56 % |

Ce que ça prouve : chaque petite pièce (≤ 0,60 m) coûte 21–70 % de
tris en moins, bbox/UV/normales lisses inchangés, pièces > 0,60 m
(tête héros 0,68 m incluse) strictement identiques à 5.0.0.
Ce que ça ne prouve pas : le total par segment (dépend de la
distribution des tailles, inconnue sans run), les renderers/draw
calls après, le RSS après, ni l'absence d'écart visuel (exige
captures après rebuild). Aucune baisse de qualité n'est revendiquée
ni exclue sans ces captures.

## Reste ouvert, vérifié dans l'arbre

- **HUD** : `UIManager.RefreshHud` lignes 6026–6029 alloue toujours
  chaque frame distance/cadeaux/étoiles/pièces (`FormatNumber` +
  `Localization.T`) même inchangés ; seul le score est gardé.
  Correctif sûr recommandé (même garde par valeur que le score),
  **non appliqué ici** : fichier UI d'un agent parallèle, risque de
  conflit. Gain = garbage/frame, pas de FPS promis.
- Leviers risqués de l'audit (instancing étoiles, vertex-color décor,
  fusion héros, halo, ombres collectibles) : **non appliqués**,
  aucun sans mesure appareil d'abord.

## Dès que la licence revient : mesure après (comparable)

```bash
# Rebuild LinuxPlaytest 5.0.1, machine libre (RAM > 3 Go dispo), puis :
cd build/LinuxPlaytest
/usr/bin/time -v xvfb-run -a ./Elarush -perfprobe apres-5.0.1 \
  -screen-width 360 -screen-height 640
```

360×640 = mêmes conditions que l'« avant » (la procédure de l'audit
disait 540×960 : à faire en second run, pas en comparaison directe).
Comparer : médiane/max draw calls estimés, renderers, tris, shadow
casters, logs `[Perf] segment`, RSS max (`time -v`). Attendu si les
optimisations tiennent : tris/segment en baisse nette, renderers en
baisse légère (buckets items), RSS stable ou en baisse. Si les
renderers restent > ~1 200, le poste dominant n'est plus les tris
mais les buckets/draw calls : décider alors, preuves en main.

## Protocole Redmi précis — FPS + chauffe, 15 min

Préparation (5 min, hors chrono) : batterie 50–80 %, **pas en charge**
pendant le test, coque retirée, luminosité manuelle fixe ~70 %
(auto désactivé), applications fermées, mode avion OFF mais
notifications coupées (Ne pas déranger), rafraîchissement écran
système forcé 120 Hz si le réglage existe, pièce à température
normale. Noter : température batterie de départ (Paramètres →
Batterie, ou appli de monitoring déjà installée — ne rien installer
pour le test), % batterie de départ. Dans le jeu : affichage FPS ON.
Même héros, même circuit pour toutes les phases : **Paris de jour**
(fog long, décor dense) ; New York seulement si Paris passe sans
souci. Pas d'enregistrement d'écran (charge GPU faussée) : relever
le compteur FPS à l'œil toutes les 30 s, noter la valeur la plus
basse vue dans l'intervalle.

| Phase | Durée | Réglage FPS jeu | À noter |
|---|---|---|---|
| A. Menu | 2 min | Auto | FPS menu, temp. départ |
| B. Course | 5 min | Auto | FPS toutes les 30 s (valeur + min), hoquets aux changements de zone, palier qualité si affiché |
| C. Course | 5 min | 120 forcé | idem ; chute durable = throttling ou palier bas |
| D. Course | 3 min | 60 forcé | idem ; sert de référence chauffe |

Enchaîner les courses sans pause (relancer immédiatement après
chaque fin/chute) pour charger en continu. À la fin de chaque phase :
température batterie, % batterie, dos du téléphone (tiède / chaud /
brûlant, zone), baisse de luminosité automatique éventuelle =
signal de throttling thermique. Total jeu : 15 min.

Lecture des résultats (à remplir, rien n'est pré-rempli) :
FPS médian et minimum soutenu par phase, écart B vs C (le 120 tient-il
ou s'effondre-t-il après 2–3 min ?), Δ température sur 15 min,
% batterie consommé, hoquets datés (changement de zone/circuit =
suspect GC/construction de segment). Critères de décision : si Auto
tient ≥ 55 FPS médian sans chute thermique, ne rien dégrader ; si
chute après quelques minutes avec dos chaud, le levier est thermique
(renderScale/palier), pas les tris ; si hoquets aux changements de
zone, cibler la construction de segments, pas le rendu.
