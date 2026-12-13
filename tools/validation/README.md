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
