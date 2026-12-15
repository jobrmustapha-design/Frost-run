#!/usr/bin/env python3
"""ELARUSH 4.0.2 — gate identité : logo/icônes/splash présents aux bonnes
tailles, label ELARUSH, version 4.0.2/code 10, package id INCHANGÉ
(mise à jour directe), titre accueil branché sur logo_elarush.
Usage : python3 tools/qa-4.0.2/test_elarush_identity.py"""
import re
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
fails = []


def check(name, cond):
    print(("OK   " if cond else "FAIL ") + name)
    if not cond:
        fails.append(name)


def size(rel):
    p = ROOT / rel
    return Image.open(p).size if p.exists() else None


check("logo accueil 1024x1024",
      size("Assets/_Project/Resources/Identity/logo_elarush.png") == (1024, 1024))
check("AppIcon 1024x1024", size("Assets/_Project/Art/AppIcon.png") == (1024, 1024))
check("round 1024x1024",
      size("Assets/_Project/Art/Identity/round_icon_1024.png") == (1024, 1024))
check("adaptive fg 432x432",
      size("Assets/_Project/Art/Identity/adaptive_foreground_432.png") == (432, 432))
check("adaptive bg 432x432",
      size("Assets/_Project/Art/Identity/adaptive_background_432.png") == (432, 432))
check("splash 1080x1920",
      size("Assets/_Project/Art/Identity/splash_elarush.png") == (1080, 1920))
for density, px in (("mdpi", 48), ("hdpi", 72), ("xhdpi", 96),
                    ("xxhdpi", 144), ("xxxhdpi", 192)):
    check(f"mipmap {density} {px}px",
          size(f"Assets/_Project/Art/Identity/android/mipmap-{density}/ic_launcher.png")
          == (px, px))

ps = (ROOT / "ProjectSettings/ProjectSettings.asset").read_text()
check("productName ELARUSH", "productName: ELARUSH" in ps)
check("bundleVersion 4.0.2", "bundleVersion: 4.0.2" in ps)
check("AndroidBundleVersionCode 10", "AndroidBundleVersionCode: 10" in ps)
check("package id inchangé x3",
      ps.count("com.aimadepractical.perenoeldash") >= 3)

setup = (ROOT / "Assets/_Project/Scripts/Editor/ProjectSetup.cs").read_text()
check("setup productName ELARUSH", 'productName = "ELARUSH"' in setup)
check("setup icônes adaptatives", "AndroidPlatformIconKind.Adaptive" in setup)
check("setup splash", "splash_elarush.png" in setup)
check("setup bundle id inchangé",
      'BundleId = "com.aimadepractical.perenoeldash"' in setup)

ui = (ROOT / "Assets/_Project/Scripts/UI/UiFactory.cs").read_text()
check("LogoImage -> logo_elarush", "Identity/logo_elarush" in ui)
loc = (ROOT / "Assets/_Project/Scripts/UI/Localization.cs").read_text()
check("titre repli ELA/RUSH",
      '"ELA"' in loc and '"RUSH"' in loc and '"FROST"' not in loc)
check("version loc 4.0.2", "ELARUSH — Endless Runner · v4.0.2" in loc)

print("-" * 40)
print(f"RÉSULTAT : {len(fails)} échec(s)")
sys.exit(1 if fails else 0)
