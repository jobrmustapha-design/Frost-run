#!/usr/bin/env python3
"""Bibliothèque QA FROST RUN 4.0.1 (agent 4/6) — stdlib uniquement.

Partagée par test_qa401.py (suite automatisée) et verify_captures.py
(contrôle d'un dossier de captures). Aucun accès en écriture au jeu :
lecture des sources Assets/ (contrat) et des captures docs/playtest/.
"""
import os
import re
import struct

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))

# Les 5 formats de référence des captures 4.0.0 (docs/RAPPORT_V4.md).
FORMATS = [(540, 960), (720, 1280), (720, 1600), (1080, 1920), (1080, 2400)]
# Écrans layout ciblés 4.0.1 : accueil, HUD course, fin de course.
SCREENS = ["accueil", "hud-course", "game-over"]
# Seuils anti-capture-vide, calibrés sur captures-4.0.0 (min observé :
# 106 735 octets, écart-type luminance 33,7 sur les 15 écrans ciblés).
MIN_BYTES = 30_000
MIN_STDEV = 15.0


def read_source(relpath):
    with open(os.path.join(ROOT, relpath), encoding="utf-8") as fh:
        return fh.read()


def strip_comments(cs):
    """Retire commentaires // et /* */ (approximation suffisante ici :
    aucune chaîne du périmètre ne contient « // »)."""
    cs = re.sub(r"/\*.*?\*/", "", cs, flags=re.S)
    return re.sub(r"//[^\n]*", "", cs)


def method_body(cs, name):
    """Corps (accolades équilibrées) de la DÉFINITION de `name`
    (signature private/public/...), pas d'un site d'appel."""
    m = re.search(r"(?:private|public|protected|internal)\b[^;=()]*\b"
                  + re.escape(name) + r"\s*\(", cs)
    if not m:
        m = re.search(r"\b" + re.escape(name) + r"\s*\(", cs)
    if not m:
        return None
    start = cs.find("{", m.end())
    if start < 0:
        return None
    depth = 0
    for i in range(start, len(cs)):
        if cs[i] == "{":
            depth += 1
        elif cs[i] == "}":
            depth -= 1
            if depth == 0:
                return cs[start + 1:i]
    return None


def image_size(path):
    """(largeur, hauteur) d'un PNG ou JPEG, sans dépendance externe."""
    with open(path, "rb") as fh:
        data = fh.read(262144)
    if data[:8] == b"\x89PNG\r\n\x1a\n" and data[12:16] == b"IHDR":
        w, h = struct.unpack(">II", data[16:24])
        return w, h
    if data[:2] == b"\xff\xd8":  # JPEG : chercher un marqueur SOFn
        i = 2
        while i + 9 < len(data):
            if data[i] != 0xFF:
                i += 1
                continue
            marker = data[i + 1]
            if marker in (0xC0, 0xC1, 0xC2):
                h, w = struct.unpack(">HH", data[i + 5:i + 9])
                return w, h
            if marker in (0xD8, 0x01) or 0xD0 <= marker <= 0xD7:
                i += 2
                continue
            length = struct.unpack(">H", data[i + 2:i + 4])[0]
            i += 2 + length
    return None


def luminance_stdev(path):
    """Écart-type luminance (miniature 54x96) via PIL si disponible,
    sinon None (le contrôle est alors sauté, pas simulé)."""
    try:
        from PIL import Image
    except ImportError:
        return None
    import statistics
    with Image.open(path) as im:
        px = list(im.convert("L").resize((54, 96)).getdata())
    return statistics.pstdev(px)


def find_capture(base, fmt, screen):
    """Chemin de la capture (png du harness ou jpg converti) ou None."""
    folder = os.path.join(base, "%dx%d" % fmt)
    for ext in (".png", ".jpg", ".jpeg"):
        path = os.path.join(folder, screen + ext)
        if os.path.isfile(path):
            return path
    return None


def check_captures(base, formats=FORMATS, screens=SCREENS):
    """Contrôle un dossier de captures. Retourne (erreurs, lignes) :
    présence, dimensions exactes du format, taille et variance
    anti-écran-vide. Ne prouve PAS l'absence de débordement visuel
    (inspection des images requise, voir README)."""
    errors, lines = [], []
    for fmt in formats:
        for screen in screens:
            label = "%dx%d/%s" % (fmt[0], fmt[1], screen)
            path = find_capture(base, fmt, screen)
            if path is None:
                errors.append(label + " : capture manquante")
                lines.append("MANQUANT " + label)
                continue
            size = image_size(path)
            nbytes = os.path.getsize(path)
            stdev = luminance_stdev(path)
            problems = []
            if size != fmt:
                problems.append("dimensions %s != %s" % (size, fmt))
            if nbytes < MIN_BYTES:
                problems.append("taille %d < %d (capture vide ?)"
                                % (nbytes, MIN_BYTES))
            if stdev is not None and stdev < MIN_STDEV:
                problems.append("variance %.1f < %.1f (écran uni ?)"
                                % (stdev, MIN_STDEV))
            lines.append("%s %s %s %d octets variance=%s" % (
                "ÉCHEC " if problems else "OK    ", label, size, nbytes,
                "n/a (PIL absent)" if stdev is None else "%.1f" % stdev))
            errors.extend(label + " : " + p for p in problems)
    return errors, lines


def canvas_units(width, height, ref_w=1080.0, ref_h=1920.0):
    """Unités canvas Unity (ScaleWithScreenSize, MatchWidthOrHeight)
    avec la règle UIManager.UpdateCanvasMatch : aspect > ref -> match
    height (1), sinon match width (0). Le canvas fait donc toujours
    au moins ref_w x ref_h unités."""
    match = 1.0 if (width / float(height)) > (ref_w / ref_h) else 0.0
    scale = (height / ref_h) if match == 1.0 else (width / ref_w)
    return width / scale, height / scale, match
