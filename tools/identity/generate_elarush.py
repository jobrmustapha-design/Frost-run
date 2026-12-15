#!/usr/bin/env python3
"""ELARUSH 4.0.2 — dérivés du logo validé par Mustapha (duo Ela+garçon,
fond blanc premium, 1600x1600). Source committée :
docs/identity/elarush_logo_source.webp
Reproductible : python3 tools/identity/generate_elarush.py

Sorties :
- Resources/Identity/logo_elarush.png : carte coins arrondis (accueil/boot)
- Art/AppIcon.png + Identity/icon_1024.png : icône pleine page 1024
  (coins blancs du source remplis en glacé par flood-fill depuis les bords)
- Identity/adaptive_foreground_432.png : logo à 55 % (variante B agent2, zone sûre adaptative)
- Identity/adaptive_background_432.png : fond glacé
- Identity/round_icon_1024.png : logo à 92 % sur fond glacé (masque rond)
- Identity/android/mipmap-*/ic_launcher.png : 48..192
- Identity/ios/AppIcon.appiconset/*.png : tailles iOS existantes
- Identity/splash_elarush.png : 1080x1920 navy + carte logo
"""
import shutil
from collections import deque
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "docs/identity/elarush_logo_source.webp"
ART = ROOT / "Assets/_Project/Art"
IDENT = ART / "Identity"
RES = ROOT / "Assets/_Project/Resources/Identity"

src = Image.open(SRC).convert("RGB")
assert src.size == (1600, 1600), src.size


def flood_fill_corners(im):
    """Remplace le blanc pur connecté aux bords (coins arrondis du source)
    par un glacé clair ; le fond bleu glacé du logo (R<248) arrête le fill."""
    w, h = im.size
    px = im.load()
    seen = bytearray(w * h)
    q = deque()
    for x in range(w):
        q.append((x, 0)); q.append((x, h - 1))
    for y in range(h):
        q.append((0, y)); q.append((w - 1, y))
    mask = Image.new("L", (w, h), 0)
    mp = mask.load()
    while q:
        x, y = q.popleft()
        if x < 0 or y < 0 or x >= w or y >= h or seen[y * w + x]:
            continue
        seen[y * w + x] = 1
        r, g, b = px[x, y]
        if r > 247 and g > 247 and b > 247:
            mp[x, y] = 255
            q.extend(((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)))
    # dilate 4px pour manger le liseré d'antialiasing
    from PIL import ImageFilter
    mask = mask.filter(ImageFilter.MaxFilter(9))
    icy = Image.new("RGB", (w, h))
    d = ImageDraw.Draw(icy)
    for y in range(h):
        t = y / h
        d.line([(0, y), (w, y)], fill=(int(238 - 26 * t), int(247 - 14 * t), 253))
    return Image.composite(icy, im, mask)


def rounded_card(im, size, radius_frac=0.12):
    im = im.resize((size, size), Image.LANCZOS).convert("RGBA")
    mask = Image.new("L", (size * 4, size * 4), 0)
    d = ImageDraw.Draw(mask)
    r = int(size * 4 * radius_frac)
    d.rounded_rectangle([0, 0, size * 4 - 1, size * 4 - 1], radius=r, fill=255)
    im.putalpha(mask.resize((size, size), Image.LANCZOS))
    return im


def icy_bg(size):
    bg = Image.new("RGB", (size, size))
    d = ImageDraw.Draw(bg)
    for y in range(size):
        t = y / size
        d.line([(0, y), (size, y)],
               fill=(int(232 - 30 * t), int(244 - 20 * t), int(252 - 6 * t)))
    return bg.convert("RGBA")


full = flood_fill_corners(src.copy())          # pleine page, coins glacés
card1024 = rounded_card(src, 1024)             # carte arrondie accueil/boot

RES.mkdir(parents=True, exist_ok=True)
card1024.save(RES / "logo_elarush.png")
card1024.save(IDENT / "logo_elarush.png")

icon1024 = full.resize((1024, 1024), Image.LANCZOS).convert("RGBA")
icon1024.save(ART / "AppIcon.png")
icon1024.save(IDENT / "icon_1024.png")

# Adaptative variante B (QA agent2) : foreground logo complet à 55 %
# (238x238 centré en 97,97), fondu alpha ~24 px sur les bords du carré
# d'artwork pour cacher la couture, fond glacé uni #EAF6FB.
fg = Image.new("RGBA", (432, 432), (0, 0, 0, 0))
inner = full.resize((238, 238), Image.LANCZOS).convert("RGBA")
feather = Image.new("L", (238, 238), 255)
fd = ImageDraw.Draw(feather)
for i in range(24):
    fd.rectangle([i, i, 237 - i, 237 - i], outline=int(255 * (i + 1) / 24))
inner.putalpha(feather)
fg.alpha_composite(inner, (97, 97))
fg.save(IDENT / "adaptive_foreground_432.png")
bg = Image.new("RGBA", (432, 432), (234, 246, 251, 255))  # #EAF6FB
bg.save(IDENT / "adaptive_background_432.png")
for name in ("adaptive_foreground_432.png", "adaptive_background_432.png"):
    shutil.copy2(IDENT / name, IDENT / "android" / name)

# Rond : logo 92 % sur fond glacé (les têtes restent dans le cercle)
round_icon = icy_bg(1024)
inner = rounded_card(src, int(1024 * 0.92))
round_icon.alpha_composite(inner, ((1024 - inner.width) // 2,
                                   (1024 - inner.height) // 2))
round_icon.save(IDENT / "round_icon_1024.png")

# Mipmaps Android classiques
for density, px_ in (("mdpi", 48), ("hdpi", 72), ("xhdpi", 96),
                     ("xxhdpi", 144), ("xxxhdpi", 192)):
    d = IDENT / "android" / f"mipmap-{density}"
    d.mkdir(parents=True, exist_ok=True)
    full.resize((px_, px_), Image.LANCZOS).convert("RGBA").save(d / "ic_launcher.png")

# iOS : mêmes noms/tailles que l'existant
ios = IDENT / "ios" / "AppIcon.appiconset"
for p in sorted(ios.glob("icon_*.png")):
    with Image.open(p) as old:
        size = old.size
    full.resize(size, Image.LANCZOS).convert("RGB").save(p)  # iOS : pas d'alpha

# Splash portrait : navy du jeu + carte logo centrée haut
splash = Image.new("RGB", (1080, 1920), (16, 26, 56))
d = ImageDraw.Draw(splash)
for y in range(1920):
    t = y / 1920
    d.line([(0, y), (1080, y)],
           fill=(int(10 + 14 * t), int(24 + 22 * t), int(54 + 40 * t)))
card = rounded_card(src, 860)
splash.paste(card, ((1080 - 860) // 2, 420), card)
splash.save(IDENT / "splash_elarush.png")

# Icône Play Store 512 : PNG RGBA opaque, image inchangée
full.resize((512, 512), Image.LANCZOS).convert("RGBA").save(IDENT / "icon_512.png")
print("OK elarush assets")
for p in [RES / "logo_elarush.png", ART / "AppIcon.png",
          IDENT / "adaptive_foreground_432.png",
          IDENT / "adaptive_background_432.png",
          IDENT / "round_icon_1024.png", IDENT / "splash_elarush.png"]:
    print(p.relative_to(ROOT), Image.open(p).size, p.stat().st_size)
