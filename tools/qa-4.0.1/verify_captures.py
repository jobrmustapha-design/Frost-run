#!/usr/bin/env python3
"""Vérifie un dossier de captures layout (5 formats x accueil/HUD/
fin de course) : présence, dimensions exactes, taille, variance
anti-écran-vide. Ne prouve pas l'absence de débordement visuel :
inspecter les images (checklist dans README.md).

Usage : python3 tools/qa-4.0.1/verify_captures.py [dossier]
Défaut : docs/playtest/captures-4.0.1
Sortie 0 = OK, 1 = erreurs listées.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import qa401_lib as lib


def main(argv):
    base = argv[1] if len(argv) > 1 else os.path.join(
        lib.ROOT, "docs/playtest/captures-4.0.1")
    if not os.path.isabs(base):
        base = os.path.join(lib.ROOT, base)
    print("== Vérification captures layout : %s ==" % base)
    errors, lines = lib.check_captures(base)
    for line in lines:
        print("  " + line)
    print("----------------------------------------")
    if errors:
        print("RÉSULTAT : %d erreur(s)" % len(errors))
        for error in errors:
            print("  ÉCHEC " + error)
        return 1
    print("RÉSULTAT : %d écrans OK (5 formats x accueil/hud-course/"
          "game-over). Inspection visuelle anti-débordement requise."
          % len(lines))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
