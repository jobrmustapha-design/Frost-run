# Validation de compilation sans Unity

Stubs C# de la surface API UnityEngine / UnityEngine.UI / EventSystems /
Rendering (+URP) / UnityEditor, suffisants pour compiler tous les scripts du
projet avec un compilateur C# classique. **Hors de `Assets/`** : jamais importés
par Unity, aucun impact sur le jeu.

```bash
tools/validation/validate.sh
```

Requiert `dotnet` (SDK 8) ou `csc`/`mcs`. Code de sortie : 0 = OK,
1 = erreurs de compilation, 2 = aucun compilateur.

Limite honnête : cela valide la syntaxe et l'existence des API utilisées,
pas le comportement réel dans l'éditeur ni sur appareil.

## Gate packaging APK (V4, agent 6) — obligatoire avant livraison

```bash
python3 tools/validation/check_apk_packaging.py chemin/frost-run.apk
```

Vérifie : extension `.apk`, ZIP sans doublon, **`resources.arsc` stocké
sans compression** (régression 3.1.0 non installable sur Redmi — ce
contrôle l'aurait bloquée), manifeste présent, package attendu.
Code de sortie 1 = livraison interdite. Compléter par
`apksigner verify`, `zipalign -c -p` et `aapt2 dump badging`
(checklist complète : `docs/V4_AGENT6_QA_IOS.md`).

## Matrice QA V4

`qa_v4_matrix.json` : scénarios QA-V4-01 à 18 (nouveau/gratuit/Club/
Season/Lifetime/solde insuffisant/achats/radio/circuit verrouillé/
continuer/restaurer/annuler/hors-ligne/fermeture en course…) et tailles
d'écran Android 540×960 → 1080×2400 (+ classes iOS à préparer).
Détail et critères d'acceptation : `docs/V4_AGENT6_QA_IOS.md`.
