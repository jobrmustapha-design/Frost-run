# QA FROST RUN 4.0.1 — tests automatisés (agent QA, dépenses 0)

Périmètre : `tools/` + `docs/playtest/` uniquement. Aucun code jeu
(`Assets/`) n'est modifié par ces tests ; les sources sont lues en
lecture seule pour les contrats de branchement.

## Commandes

```bash
# 1. Logique pure (badges tutoriel, économie/missions/sauvegarde,
#    continuer, boutique 3 offres, héros) — 447 checks au 14/12/2026
#    (417 hérités 4.0.0 + 30 non-régression 4.0.1)
cd tools/logic-tests && ~/workspace/tools/dotnet/dotnet run -c Release
#    (dotnet absent du PATH sur cette machine : chemin complet ci-dessus)

# 2. Contrats + layout (badges branchement/culling/pool/reset,
#    Continuer anti double-débit, prix UI depuis catalogue, icônes
#    héros, CanvasScaler 5 formats, captures baseline/4.0.1, harness)
python3 tools/qa-4.0.1/test_qa401.py -v

# 3. Captures layout 4.0.1 (player 4.0.1 requis, 5 formats,
#    accueil/HUD/fin de course + autres écrans du harness)
tools/qa-4.0.1/run_captures_4.0.1.sh [player] [sortie]
python3 tools/qa-4.0.1/verify_captures.py docs/playtest/captures-4.0.1

# 4. Perf/stabilité harness existant (-perfprobe + -qa31)
tools/qa-4.0.1/run_perf_stability.sh [player] [sortie]
```

## Ce qui est couvert

| Domaine | Test | Type |
|---|---|---|
| Badges tutoriel : 3 obstacles d'enseignement (SAUTE/GLISSE/ESQUIVE, 3 premières rangées, latéraux exclus), puis aucun (197 rangées simulées), rampe/hors-course jamais, reset nouvelle course | `NonRegression401Tests.TutorialBadgeTests` | comportemental C# |
| Badges branchement : décision au spawn, culling `BadgeAllowed`, pool `RentItem`, reset `ClearRun` | `test_qa401.TutorialBadges401` | contrat source |
| Économie : crédit une seule fois (registre), id vide refusé, dépense insuffisante/négative sans débit | C# | comportemental |
| Missions : toutes, annoncé `RewardStars` = retour = crédité (+XP), double claim = 0, premium sans piste refusée, paliers saison annoncés = crédités une fois | C# | comportemental |
| Sauvegarde : solde + registre anti-double après `Save/Load`, re-claim après reload = 0 | C# | comportemental |
| Continuer : étoiles insuffisantes sans consommation, coût annoncé 25/50/75/100, pub 1/course, limite 3, réarmement nouvelle course | C# tracker | comportemental |
| Continuer anti double-débit : garde état → offre → contrôles → débit → `TryUse` → remboursement → reprise | `test_qa401.ContinueContract401` | contrat source |
| Boutique : exactement 3 offres (Club 3,49 €/mois récurrent, Season 5,99 €/30 j, Lifetime 19,99 € une seule fois, période 0, jamais mensuel/annuel), comparateur = catalogue, ids uniques | C# | comportemental |
| Boutique UI : prix depuis `PriceLabelFr/En`, aucun prix codé en dur, récompense mission depuis `RewardStars` | `test_qa401.ShopUiContract401` | contrat source |
| Icônes héros : 5 héros catalogue/ids (C#), provider portrait branché + repli, captures sélection 5 formats | C# + Python | mixte |
| Layout accueil/HUD/fin de course : CanvasScaler jamais sous 1080×1920 aux 5 formats, harness `-responsive-capture`, captures présence/dimensions/variance | `test_qa401.Layout401` | modèle + captures |
| Perf/stabilité : `-perfprobe` (draw calls, palier qualité) + `-qa31` PASS/FAIL, 0 exception | `run_perf_stability.sh` | harness player |

## Limites honnêtes

- **Captures 4.0.1 absentes** tant que le player 4.0.1 n'est pas
  buildé : le test correspondant est en `skip` explicite, pas un
  faux OK. `captures-4.0.0/` n'est jamais écrasé (refus scripté).
- **Débordement visuel** : présence/dimensions/variance + modèle
  CanvasScaler ne prouvent pas l'absence de chevauchement. Après
  génération, inspecter visuellement les 15 écrans
  (accueil/hud-course/game-over × 5 formats) : textes coupés,
  boutons recouverts, HUD sur titre, marges safe-area.
- **Durée harness** : observé le 14/12/2026 sur le player 4.0.0,
  540×960 sous Xvfb chargé : 13/15 écrans en 240 s (timeout pendant
  la course HUD). Timeout par défaut porté à 900 s/format ; prévoir
  ~1 h pour les 5 formats dans ces conditions.
- **Perf** : Xvfb/rendu logiciel ≠ Redmi. Stabilité et draw calls
  ici, FPS réel sur appareil uniquement.
- **Billing/pub réels** : non couverts (simulation TEST locale,
  aucun Play Billing/AdMob appareil dans ce harness).
