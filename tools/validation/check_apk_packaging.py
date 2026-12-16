#!/usr/bin/env python3
"""Gate packaging APK FROST RUN (V4, agent 6) — stdlib uniquement.

Pourquoi : la 3.1.0 livrée à Mustapha était NON INSTALLABLE sur Redmi
(« Application non installée »). Cause prouvée : le packaging manuel
avait recompressé `resources.arsc` en ZIP_DEFLATED ; Android 11+ refuse
un APK targetSdk >= 30 dont `resources.arsc` n'est pas STOCKÉ sans
compression (INSTALL_FAILED_INVALID_APK). Corrigé en 3.1.1 ; ce script
rend la régression impossible à livrer silencieusement.

Usage (intégrateur, après packaging, AVANT toute livraison) :
    python3 tools/validation/check_apk_packaging.py build/Android/FrostRun.apk
    python3 tools/validation/check_apk_packaging.py frost-run.apk \
        --expect-package com.aimadepractical.perenoeldash
    # Variante DEV séparée (docs/BUILD_DEV_TEST.md) :
    python3 tools/validation/check_apk_packaging.py \
        ~/workspace/your_files/elarush-5.0.2-test-dev.apk \
        --expect-package com.aimadepractical.perenoeldash.dev \
        --expect-label "ELARUSH TEST"

Contrôles (échec = code de sortie 1, livraison interdite) :
  1. extension .apk obligatoire (un APK renommé casse l'installation) ;
  2. archive ZIP lisible, aucune entrée en double ;
  3. `resources.arsc` présent ET stocké sans compression
     (compress_type == 0 / ZIP_STORED) — LE contrôle anti-régression ;
  4. `AndroidManifest.xml` présent ;
  5. si --expect-package : le package EXACT est retrouvé dans le
     manifeste binaire (chaînes UTF-8 ou UTF-16LE du string pool AXML ;
     correspondance bornée : le package PROD, préfixe du package .dev,
     ne valide pas un APK DEV et inversement) ;
  5bis. si --expect-label : le label exact est retrouvé dans
     resources.arsc (même bornage : « ELARUSH » ne valide pas
     « ELARUSH TEST »).
Affiche aussi taille + SHA-256 pour le rapport de livraison.

Limites honnêtes : ne remplace ni `apksigner verify` (signature /
même certificat que la version installée), ni `zipalign -c -p`, ni
`aapt2 dump badging` (versionCode/versionName/minSdk/targetSdk).
Ces trois commandes restent obligatoires dans la checklist intégrateur
(voir docs/V4_AGENT6_QA_IOS.md, section Packaging).
"""

import argparse
import hashlib
import sys
import zipfile
from pathlib import Path


def fail(message: str) -> None:
    print(f"[APK-GATE] ÉCHEC : {message}")


def ok(message: str) -> None:
    print(f"[APK-GATE] OK : {message}")


def contains_exact(raw: bytes, text: str) -> bool:
    """Vrai si `text` apparaît comme chaîne bornée (UTF-8 ou UTF-16LE).

    Une simple recherche de sous-chaîne validerait à tort le package
    PROD dans un APK DEV (com...perenoeldash est un préfixe de
    com...perenoeldash.dev) et le label ELARUSH dans ELARUSH TEST.
    On exige donc que le caractère suivant l'occurrence ne prolonge
    pas l'identifiant (lettre/chiffre/._/espace)."""
    suffix_forbidden = set(
        b"abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789._ ")
    for encoding, unit in (("utf-8", 1), ("utf-16-le", 2)):
        needle = text.encode(encoding)
        start = 0
        while True:
            idx = raw.find(needle, start)
            if idx < 0:
                break
            after = idx + len(needle)
            if after >= len(raw):
                return True
            nxt = raw[after] if unit == 1 else (
                raw[after] if raw[after + 1:after + 2] == b"\x00" else 0)
            if nxt not in suffix_forbidden:
                return True
            start = idx + 1
    return False


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("apk", help="Chemin du fichier .apk à vérifier")
    parser.add_argument(
        "--expect-package",
        default="com.aimadepractical.perenoeldash",
        help="Package Android attendu (défaut : celui de FROST RUN ; "
        "passer une chaîne vide pour désactiver ce contrôle)",
    )
    parser.add_argument(
        "--expect-label",
        default="",
        help="Label exact attendu dans resources.arsc "
        "(ex. 'ELARUSH TEST' pour la variante DEV ; vide = pas de contrôle)",
    )
    args = parser.parse_args()

    path = Path(args.apk)
    failures = 0

    # 1. Extension .apk obligatoire.
    if path.suffix.lower() != ".apk":
        fail(f"extension '{path.suffix}' != .apk ({path})")
        failures += 1
    else:
        ok("extension .apk")

    if not path.is_file():
        fail(f"fichier introuvable : {path}")
        return 1

    data = path.read_bytes()
    print(f"[APK-GATE] taille : {len(data)} octets")
    print(f"[APK-GATE] SHA-256 : {hashlib.sha256(data).hexdigest()}")

    # 2. ZIP lisible, pas de doublon d'entrée.
    try:
        archive = zipfile.ZipFile(path)
    except zipfile.BadZipFile as exc:
        fail(f"archive ZIP illisible : {exc}")
        return 1

    infos = archive.infolist()
    names = [info.filename for info in infos]
    duplicates = sorted({name for name in names if names.count(name) > 1})
    if duplicates:
        fail(f"entrées en double : {', '.join(duplicates[:10])}")
        failures += 1
    else:
        ok(f"{len(names)} entrées, aucun doublon")

    by_name = {info.filename: info for info in infos}

    # 3. resources.arsc présent et STOCKÉ (compress_type 0). C'est le
    #    contrôle qui aurait bloqué la 3.1.0 non installable.
    arsc = by_name.get("resources.arsc")
    if arsc is None:
        fail("resources.arsc absent de l'APK")
        failures += 1
    elif arsc.compress_type != zipfile.ZIP_STORED:
        fail(
            "resources.arsc compressé "
            f"(compress_type={arsc.compress_type}, attendu 0/STORED) : "
            "Android 11+ refusera l'installation "
            "(régression 3.1.0, INSTALL_FAILED_INVALID_APK)"
        )
        failures += 1
    else:
        ok(f"resources.arsc stocké sans compression ({arsc.file_size} octets)")

    # 4. Manifeste présent.
    manifest = by_name.get("AndroidManifest.xml")
    if manifest is None:
        fail("AndroidManifest.xml absent de l'APK")
        failures += 1
        return 1
    ok("AndroidManifest.xml présent")

    # 5. Package EXACT retrouvé dans le manifeste binaire (borné :
    #    le préfixe PROD ne doit pas valider un APK .dev).
    if args.expect_package:
        raw = archive.read("AndroidManifest.xml")
        if contains_exact(raw, args.expect_package):
            ok(f"package exact {args.expect_package} présent dans le manifeste")
        else:
            fail(
                f"package exact {args.expect_package} introuvable dans le "
                "manifeste (mauvais package = pas de mise à jour, "
                "signature incompatible avec l'app installée ; "
                "variante PROD/DEV confondue ?)"
            )
            failures += 1

    # 5bis. Label exact dans resources.arsc (ELARUSH vs ELARUSH TEST).
    if args.expect_label:
        if arsc is None:
            fail("label invérifiable : resources.arsc absent")
            failures += 1
        elif contains_exact(archive.read("resources.arsc"), args.expect_label):
            ok(f"label exact {args.expect_label!r} présent dans resources.arsc")
        else:
            fail(
                f"label exact {args.expect_label!r} introuvable dans "
                "resources.arsc (variante PROD/DEV confondue ?)"
            )
            failures += 1

    # 6. Anti-crash 4.1.1 : libil2cpp + metadata présents (le mélange
    #    lib d'un build / metadata d'un autre = SIGSEGV au lancement ;
    #    l'appariement est garanti par package.py qui compile IL2CPP
    #    depuis le même export, ici on vérifie la présence).
    for required in ("lib/arm64-v8a/libil2cpp.so",
                     "lib/arm64-v8a/libunity.so",
                     "assets/bin/Data/Managed/Metadata/global-metadata.dat"):
        if required in by_name:
            ok(f"{required} présent ({by_name[required].file_size} octets)")
        else:
            fail(f"{required} absent de l'APK")
            failures += 1

    # 7. Anti-icône-blanche 4.1.1 : le foreground adaptatif ne doit pas
    #    être un aplat opaque (fond glacé passé par-dessus le logo).
    fg_names = [n for n in names if n.endswith("ic_launcher_foreground.png")]
    if not fg_names:
        fail("aucun ic_launcher_foreground.png (icône adaptative absente)")
        failures += 1
    else:
        try:
            from PIL import Image
            import io
            for n in sorted(fg_names):
                im = Image.open(io.BytesIO(archive.read(n))).convert("RGBA")
                colors = im.getcolors(1000000) or []
                alpha = im.getchannel("A").getextrema()
                if len(colors) <= 1 and alpha[0] == 255:
                    fail(f"{n} = aplat opaque 1 couleur (icône blanche, régression 4.1.1)")
                    failures += 1
                else:
                    ok(f"{n} : {len(colors)} couleurs, alpha {alpha}")
        except ImportError:
            print("[APK-GATE] PIL absent : contrôle icône sauté")

    if failures:
        print(f"[APK-GATE] RÉSULTAT : {failures} échec(s) — LIVRAISON INTERDITE")
        return 1
    print("[APK-GATE] RÉSULTAT : packaging conforme (compléter par "
          "apksigner verify + zipalign -c -p + aapt2 dump badging)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
