#!/usr/bin/env python3
"""FROST RUN — Endless Adventure : identité visuelle générée en code (PIL).
Reproductible : python3 tools/identity/generate_identity.py
Police : Baloo 2 (OFL, docs/licenses/Baloo2-OFL.txt) du repo.
Sorties : Assets/_Project/Art/Identity/ + docs/identity/
"""
import json, math, random, shutil
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[2]
FONT = ROOT / "Assets/_Project/Resources/Fonts/Baloo2.ttf"
OUT_ASSETS = ROOT / "Assets/_Project/Art/Identity"
OUT_DOCS = ROOT / "docs/identity"
SS = 3  # supersampling

NAVY = (10, 32, 74); NAVY2 = (16, 52, 110); DEEP = (6, 20, 48)
ICE_TOP = (255, 255, 255); ICE_MID = (168, 226, 255); ICE_LOW = (46, 140, 230)
CYAN = (64, 200, 255); RED = (224, 38, 54); RED_D = (168, 20, 38)
GOLD = (255, 196, 64); SKIN = (255, 205, 168); WHITE = (255, 255, 255)

def font(size): return ImageFont.truetype(str(FONT), int(size))

def lerp(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))

def vgrad(w, h, stops):
    col = Image.new("RGB", (1, h)); px = col.load()
    for y in range(h):
        t = y / max(h - 1, 1)
        for i in range(len(stops) - 1):
            if stops[i][0] <= t <= stops[i + 1][0]:
                tt = (t - stops[i][0]) / max(stops[i + 1][0] - stops[i][0], 1e-6)
                c = lerp(stops[i][1], stops[i + 1][1], tt); break
        else: c = stops[-1][1]
        px[0, y] = c
    return col.resize((w, h))

def snowflake(d, cx, cy, r, color, width):
    for a in range(6):
        ang = math.radians(a * 60)
        x2, y2 = cx + r * math.cos(ang), cy + r * math.sin(ang)
        d.line([cx, cy, x2, y2], fill=color, width=width)
        for s in (-1, 1):
            bx, by = cx + r * .62 * math.cos(ang), cy + r * .62 * math.sin(ang)
            ba = ang + s * math.radians(42)
            d.line([bx, by, bx + r * .34 * math.cos(ba), by + r * .34 * math.sin(ba)], fill=color, width=max(1, width - 1))

def sparkle(d, cx, cy, r, color):
    pts = []
    for i in range(8):
        ang = math.radians(i * 45 - 90); rad = r if i % 2 == 0 else r * .28
        pts.append((cx + rad * math.cos(ang), cy + rad * math.sin(ang)))
    d.polygon(pts, fill=color)

# ---------- Lettres glacées ----------
def icy_word(word, size, tracking=0.005):
    """Mot en lettres glacées : dégradé, contour navy, extrusion 3D, neige, gloss."""
    f = font(size)
    widths = []
    for ch in word:
        b = f.getbbox(ch); widths.append(b[2] - b[0])
    adv = [w + size * tracking for w in widths]
    total_w = int(sum(adv) - size * tracking + size * .30)
    H = int(size * 1.45)
    canvas = Image.new("RGBA", (total_w, H), (0, 0, 0, 0))
    # masque du mot complet (lettres légèrement inclinées en alternance)
    def build_mask(stroke):
        m = Image.new("L", (total_w, H), 0)
        x = size * .15; baseline = size * 1.08
        rots = [-3, 2, -2, 3, -2, 2, -3, 2]
        for i, ch in enumerate(word):
            tile = Image.new("L", (int(size * 1.3), int(size * 1.3)), 0)
            td = ImageDraw.Draw(tile)
            b = f.getbbox(ch)
            td.text((size * .65 - (b[2] + b[0]) / 2, size * .65 - (b[3] + b[1]) / 2), ch, font=f, fill=255,
                    stroke_width=stroke, stroke_fill=255)
            tile = tile.rotate(rots[i % len(rots)], resample=Image.BICUBIC, expand=False)
            m.paste(tile, (int(x + widths[i] / 2 - size * .65), int(baseline - size * .88)), tile)
            x += adv[i]
        return m
    mask = build_mask(int(size * .028))       # lettres charnues
    outline = build_mask(int(size * .062))    # contour navy
    depth = int(size * .055)
    ext = Image.new("RGBA", (total_w, H), (0, 0, 0, 0))
    navy_img = Image.new("RGBA", (total_w, H), NAVY + (255,))
    for i in range(depth, 0, -1):
        ext.paste(navy_img, (i, i), mask)
    canvas.alpha_composite(ext)
    # contour navy
    canvas.paste(Image.new("RGBA", (total_w, H), NAVY + (255,)), (0, 0), outline)
    # remplissage dégradé glace
    grad = vgrad(total_w, H, [(0, ICE_TOP), (.30, (205, 240, 255)), (.58, (120, 205, 255)), (1, (28, 120, 225))]).convert("RGBA")
    canvas.paste(grad, (0, 0), mask)
    # gloss : bande blanche douce en haut des lettres
    gloss = Image.new("L", (total_w, H), 0); gd = ImageDraw.Draw(gloss)
    gd.ellipse([-total_w * .1, -H * .55, total_w * 1.1, H * .62], fill=70)
    gloss = gloss.filter(ImageFilter.GaussianBlur(size * .06))
    from PIL import ImageChops
    gloss = ImageChops.multiply(gloss, mask)
    canvas.paste(Image.new("RGBA", (total_w, H), (255, 255, 255, 255)), (0, 0), gloss)
    # neige sur le dessus : masque décalé vers le haut, intersecté avec le haut des lettres
    top = Image.new("L", (total_w, H), 0)
    top.paste(mask, (0, -int(size * .10)))
    snow = ImageChops.subtract(mask, top)  # frange supérieure
    snow = snow.filter(ImageFilter.GaussianBlur(2))
    canvas.paste(Image.new("RGBA", (total_w, H), (255, 255, 255, 255)), (0, 0), snow)
    # étincelles
    d = ImageDraw.Draw(canvas); rnd = random.Random(42)
    for _ in range(7):
        sparkle(d, rnd.uniform(size * .2, total_w - size * .2), rnd.uniform(size * .25, size * .95), size * rnd.uniform(.035, .06), (255, 255, 255, 230))
    return canvas

def santa_hat(w):
    """Petit bonnet rouge incliné, posé sur le F."""
    h = int(w * .78); img = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    # calotte tombante
    d.pieslice([w * .06, h * .10, w * .86, h * 1.25], 180, 360, fill=RED + (255,), outline=NAVY + (255,), width=max(3, w // 40))
    d.polygon([(w * .78, h * .30), (w * 1.0, h * .62), (w * .70, h * .58)], fill=RED + (255,), outline=NAVY + (255,))
    # bandeau blanc
    d.rounded_rectangle([w * .02, h * .52, w * .90, h * .78], radius=h * .13, fill=WHITE + (255,), outline=NAVY + (255,), width=max(3, w // 40))
    # pompon
    r = w * .13; cx, cy = w * .95, h * .66
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=WHITE + (255,), outline=NAVY + (255,), width=max(3, w // 44))
    return img.rotate(14, resample=Image.BICUBIC, expand=True)

def make_logo():
    W, H = 2400, 2050
    # on dessine à 2x puis on réduit à 2400 de large
    k = 2
    img = Image.new("RGBA", (W * k, H * k), (0, 0, 0, 0))
    frost = icy_word("FROST", 560 * k)
    run = icy_word("RUN", 560 * k)
    # échelle : FROST occupe ~92% de la largeur
    def fit(im, target):
        r = target / im.width; return im.resize((int(im.width * r), int(im.height * r)), Image.LANCZOS)
    frost = fit(frost, int(W * k * .94)); run = fit(run, int(W * k * .60))
    img.alpha_composite(frost, ((W * k - frost.width) // 2, int(30 * k)))
    run_y = int(30 * k) + int(frost.height * .80)
    img.alpha_composite(run, ((W * k - run.width) // 2 - int(120 * k), run_y))
    # bonnet sur le F
    hat = santa_hat(int(430 * k))
    img.alpha_composite(hat, (int(150 * k), int(95 * k)))
    # étoile dorée à droite de RUN
    d = ImageDraw.Draw(img)
    sparkle(d, W * k * .80, run_y + run.height * .42, 95 * k, GOLD + (255,))
    sparkle(d, W * k * .80, run_y + run.height * .42, 52 * k, (255, 230, 150, 255))
    snowflake(d, W * k * .90, int(210 * k), 62 * k, (190, 232, 255, 255), 13 * k)
    snowflake(d, W * k * .075, run_y + int(120 * k), 44 * k, (190, 232, 255, 255), 10 * k)
    # sous-titre sur pill navy bord doré
    sub = "ENDLESS ADVENTURE"
    sf = font(150 * k)
    # letter-spacing manuel
    spacing = 26 * k
    widths = [sf.getbbox(c)[2] - sf.getbbox(c)[0] if c != ' ' else 70 * k for c in sub]
    tw = sum(widths) + spacing * (len(sub) - 1)
    pill_w, pill_h = int(tw + 230 * k), int(235 * k)
    px, py = (W * k - pill_w) // 2, run_y + int(run.height * .86)
    shadow = Image.new("RGBA", img.size, (0, 0, 0, 0)); sd = ImageDraw.Draw(shadow)
    sd.rounded_rectangle([px, py + 16 * k, px + pill_w, py + pill_h + 16 * k], radius=pill_h // 2, fill=(6, 20, 48, 160))
    img.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(10 * k)))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([px, py, px + pill_w, py + pill_h], radius=pill_h // 2, fill=NAVY + (255,), outline=GOLD + (255,), width=9 * k)
    x = px + (pill_w - tw) / 2
    for c, wch in zip(sub, widths):
        if c != ' ':
            b = sf.getbbox(c)
            d.text((x - b[0], py + pill_h / 2 - (b[3] + b[1]) / 2), c, font=sf, fill=(255, 226, 140, 255), stroke_width=3 * k, stroke_fill=(255, 226, 140, 255))
        x += wch + spacing
    img = img.resize((W, H), Image.LANCZOS)
    # recadrage au contenu + marge
    bbox = img.getbbox()
    pad = 40
    img = img.crop((max(0, bbox[0] - pad), max(0, bbox[1] - pad), min(W, bbox[2] + pad), min(H, bbox[3] + pad)))
    return img

# ---------- Niko ----------
def niko_face(size):
    """Mascotte Niko : bonnet rouge, barbe blanche, visage souriant. Fond transparent."""
    k = 3; S = size * k
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    lw = int(S * .016)
    cx = S * .47
    # barbe (grande forme blanche en goutte)
    beard = [(cx - S * .34, S * .42), (cx + S * .34, S * .42), (cx + S * .30, S * .72),
             (cx + S * .16, S * .90), (cx, S * .97), (cx - S * .16, S * .90), (cx - S * .30, S * .72)]
    d.polygon(beard, fill=WHITE + (255,))
    d.ellipse([cx - S * .345, S * .34, cx + S * .345, S * .78], fill=WHITE + (255,))
    # contour barbe (arc bas)
    d.line([(cx - S * .325, S * .62), (cx - S * .30, S * .72), (cx - S * .20, S * .87), (cx - S * .08, S * .95), (cx, S * .97), (cx + S * .08, S * .95), (cx + S * .20, S * .87), (cx + S * .30, S * .72), (cx + S * .325, S * .62)],
           fill=NAVY + (255,), width=lw, joint="curve")
    # visage
    d.ellipse([cx - S * .255, S * .24, cx + S * .255, S * .66], fill=SKIN + (255,))
    # joues rosées
    for sx in (-1, 1):
        d.ellipse([cx + sx * S * .155 - S * .055, S * .50, cx + sx * S * .155 + S * .055, S * .575], fill=(255, 150, 140, 200))
    # yeux joyeux (arcs) + sourcils blancs
    for sx in (-1, 1):
        ex = cx + sx * S * .105
        d.ellipse([ex - S * .034, S * .405, ex + S * .034, S * .485], fill=NAVY + (255,))
        d.ellipse([ex - S * .012, S * .415, ex + S * .014, S * .445], fill=WHITE + (255,))
        d.arc([ex - S * .055, S * .355, ex + S * .055, S * .425], 200, 340, fill=WHITE + (255,), width=int(S * .028))
    # nez
    d.ellipse([cx - S * .038, S * .475, cx + S * .038, S * .54], fill=(255, 170, 130, 255), outline=NAVY + (255,), width=int(lw * .7))
    # moustache blanche sous le nez
    for sx in (-1, 1):
        d.ellipse([cx + (S * .01 if sx > 0 else -S * .17), S * .525, cx + (S * .17 if sx > 0 else -S * .01), S * .615], fill=WHITE + (255,))
    # sourire ouvert
    d.pieslice([cx - S * .075, S * .545, cx + S * .075, S * .665], 15, 165, fill=(140, 40, 40, 255))
    d.pieslice([cx - S * .045, S * .595, cx + S * .045, S * .665], 0, 180, fill=(255, 120, 130, 255))
    # bonnet rouge tombant à droite
    d.pieslice([cx - S * .30, S * .015, cx + S * .30, S * .52], 180, 360, fill=RED + (255,))
    d.polygon([(cx + S * .20, S * .10), (cx + S * .44, S * .30), (cx + S * .27, S * .34)], fill=RED + (255,))
    d.arc([cx - S * .30, S * .015, cx + S * .30, S * .52], 180, 360, fill=NAVY + (255,), width=lw)
    d.line([(cx + S * .20, S * .10), (cx + S * .44, S * .30)], fill=NAVY + (255,), width=lw)
    # reflet bonnet
    d.arc([cx - S * .24, S * .05, cx + S * .10, S * .40], 190, 300, fill=(255, 140, 140, 255), width=int(S * .03))
    # bandeau blanc du bonnet
    d.rounded_rectangle([cx - S * .315, S * .245, cx + S * .315, S * .365], radius=S * .06,
                        fill=WHITE + (255,), outline=NAVY + (255,), width=lw)
    # pompon
    px, py, r = cx + S * .44, S * .335, S * .075
    d.ellipse([px - r, py - r, px + r, py + r], fill=WHITE + (255,), outline=NAVY + (255,), width=lw)
    return img.resize((size, size), Image.LANCZOS)

def pine(d, x, y, h, color):
    w = h * .42
    for i, t in enumerate((1.0, .72, .46)):
        yy = y - h * .34 * i
        d.polygon([(x - w * t / 2, yy), (x + w * t / 2, yy), (x, yy - h * .48)], fill=color)
    d.rectangle([x - h * .035, y, x + h * .035, y + h * .10], fill=color)

def make_icon(size=1024, adaptive_fg=False, adaptive_bg=False):
    k = 2; S = size * k
    if adaptive_fg:
        img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
        face = niko_face(int(S * .66))
        img.alpha_composite(face, ((S - face.width) // 2, int(S * .17)))
        return img.resize((size, size), Image.LANCZOS)
    img = vgrad(S, S, [(0, (24, 90, 180)), (.45, (46, 150, 230)), (.78, (120, 210, 250)), (1, (200, 240, 255))]).convert("RGBA")
    d = ImageDraw.Draw(img, "RGBA")
    rnd = random.Random(7)
    # aurore douce
    aur = Image.new("RGBA", (S, S), (0, 0, 0, 0)); ad = ImageDraw.Draw(aur)
    ad.ellipse([-S * .3, -S * .55, S * .75, S * .30], fill=(80, 255, 200, 70))
    ad.ellipse([S * .35, -S * .60, S * 1.3, S * .25], fill=(150, 120, 255, 60))
    img.alpha_composite(aur.filter(ImageFilter.GaussianBlur(S * .06)))
    d = ImageDraw.Draw(img, "RGBA")
    # montagnes lointaines + neige
    d.polygon([(0, S * .62), (S * .26, S * .34), (S * .48, S * .62)], fill=(70, 130, 200, 255))
    d.polygon([(S * .38, S * .62), (S * .68, S * .28), (S * 1.0, S * .62)], fill=(56, 112, 185, 255))
    d.polygon([(S * .205, S * .415), (S * .26, S * .34), (S * .315, S * .415), (S * .28, S * .40), (S * .26, S * .435), (S * .24, S * .40)], fill=WHITE + (255,))
    d.polygon([(S * .605, S * .375), (S * .68, S * .28), (S * .755, S * .375), (S * .71, S * .355), (S * .68, S * .395), (S * .65, S * .355)], fill=WHITE + (255,))
    # sol neigeux + piste
    d.ellipse([-S * .25, S * .70, S * 1.25, S * 1.25], fill=(240, 250, 255, 255))
    d.polygon([(S * .36, S * .80), (S * .64, S * .80), (S * .86, S), (S * .14, S)], fill=(170, 225, 250, 255))
    for t in (0, .33, .66):
        y = S * (.835 + t * .16); wdt = S * (.012 + t * .03)
        d.polygon([(S * .5 - wdt, y), (S * .5 + wdt, y), (S * .5 + wdt * 1.5, y + S * .045), (S * .5 - wdt * 1.5, y + S * .045)], fill=WHITE + (230,))
    # sapins
    for x, h in ((.09, .30), (.19, .22), (.88, .30), (.79, .21)):
        pine(d, S * x, S * .86, S * h, (14, 74, 96, 255))
    # flocons
    for _ in range(26):
        x, y, r = rnd.uniform(0, S), rnd.uniform(0, S * .7), rnd.uniform(S * .006, S * .016)
        d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 255, 255, rnd.randint(120, 235)))
    snowflake(d, S * .13, S * .15, S * .045, (255, 255, 255, 235), int(S * .009))
    snowflake(d, S * .88, S * .11, S * .034, (255, 255, 255, 220), int(S * .007))
    if not adaptive_bg:
        face = niko_face(int(S * .80))
        # ombre douce sous le visage
        sh = Image.new("RGBA", (S, S), (0, 0, 0, 0)); sd = ImageDraw.Draw(sh)
        sd.ellipse([S * .22, S * .80, S * .78, S * .90], fill=(10, 50, 110, 110))
        img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(S * .02)))
        img.alpha_composite(face, ((S - face.width) // 2, int(S * .055)))
    return img.resize((size, size), Image.LANCZOS)

def make_loading(logo):
    W, H = 1080, 1920; k = 2
    img = vgrad(W * k, H * k, [(0, DEEP), (.45, NAVY), (.75, NAVY2), (1, (28, 96, 170))]).convert("RGBA")
    d = ImageDraw.Draw(img, "RGBA"); rnd = random.Random(11)
    aur = Image.new("RGBA", img.size, (0, 0, 0, 0)); ad = ImageDraw.Draw(aur)
    ad.ellipse([-W * k * .4, -H * k * .28, W * k * .8, H * k * .22], fill=(70, 255, 195, 65))
    ad.ellipse([W * k * .3, -H * k * .30, W * k * 1.4, H * k * .18], fill=(150, 120, 255, 55))
    img.alpha_composite(aur.filter(ImageFilter.GaussianBlur(60 * k)))
    d = ImageDraw.Draw(img, "RGBA")
    for _ in range(160):
        x, y, r = rnd.uniform(0, W * k), rnd.uniform(0, H * k * .85), rnd.uniform(1.5 * k, 4.5 * k)
        d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 255, 255, rnd.randint(90, 230)))
    for (x, y, r) in ((.12, .10, .035), (.88, .16, .028), (.80, .52, .024), (.10, .58, .020)):
        snowflake(d, W * k * x, H * k * y, W * k * r, (190, 232, 255, 220), 6 * k)
    # montagnes + sol + piste en bas
    d.polygon([(0, H * k * .86), (W * k * .30, H * k * .68), (W * k * .58, H * k * .86)], fill=(22, 62, 120, 255))
    d.polygon([(W * k * .42, H * k * .86), (W * k * .74, H * k * .64), (W * k, H * k * .86)], fill=(18, 54, 108, 255))
    d.ellipse([-W * k * .3, H * k * .82, W * k * 1.3, H * k * 1.12], fill=(235, 248, 255, 255))
    d.polygon([(W * k * .40, H * k * .875), (W * k * .60, H * k * .875), (W * k * .88, H * k), (W * k * .12, H * k)], fill=(165, 222, 250, 255))
    for x, h in ((.08, .13), (.17, .095), (.90, .13), (.81, .09)):
        pine(d, W * k * x, H * k * .90, H * k * h, (10, 52, 78, 255))
    # Niko au centre-bas
    face = niko_face(int(W * k * .52))
    img.alpha_composite(face, ((W * k - face.width) // 2, int(H * k * .53)))
    # logo en haut
    lg = logo.resize((int(W * k * .92), int(logo.height * W * k * .92 / logo.width)), Image.LANCZOS)
    img.alpha_composite(lg, ((W * k - lg.width) // 2, int(H * k * .045)))
    return img.resize((W, H), Image.LANCZOS)

def save(img, name, both=True):
    for out in ([OUT_ASSETS, OUT_DOCS] if both else [OUT_ASSETS]):
        out.mkdir(parents=True, exist_ok=True)
        img.save(out / name)
    print(name, img.size)

def main():
    logo = make_logo(); save(logo, "logo_frost_run.png")
    # variante logo sans sous-titre (crop haut ~78%)
    save(logo.crop((0, 0, logo.width, int(logo.height * .80))), "logo_frost_run_no_subtitle.png", both=False)
    icon = make_icon(1024); save(icon, "icon_1024.png")
    save(make_loading(logo), "loading_1080x1920.png")
    # Android mipmaps
    for name, s in [("mdpi", 48), ("hdpi", 72), ("xhdpi", 96), ("xxhdpi", 144), ("xxxhdpi", 192)]:
        d = OUT_ASSETS / "android" / f"mipmap-{name}"; d.mkdir(parents=True, exist_ok=True)
        icon.resize((s, s), Image.LANCZOS).save(d / "ic_launcher.png")
        print(f"android/mipmap-{name}/ic_launcher.png", s)
    for name, im in [("adaptive_foreground_432.png", make_icon(432, adaptive_fg=True)),
                     ("adaptive_background_432.png", make_icon(432, adaptive_bg=True))]:
        save(im, name, both=False)
        shutil.copy(OUT_ASSETS / name, OUT_ASSETS / "android" / name)
    # iOS AppIcon
    ios = OUT_ASSETS / "ios" / "AppIcon.appiconset"; ios.mkdir(parents=True, exist_ok=True)
    specs = [(20, 2), (20, 3), (29, 2), (29, 3), (40, 2), (40, 3), (60, 2), (60, 3),
             (76, 2), (83.5, 2), (1024, 1)]
    images = []
    for pt, scale in specs:
        px = int(pt * scale); fn = f"icon_{pt:g}x{pt:g}@{scale}x.png"
        icon.resize((px, px), Image.LANCZOS).save(ios / fn)
        idiom = "iphone" if pt in (20, 29, 40, 60) else ("ipad" if pt in (76, 83.5) else "ios-marketing")
        if pt in (20, 29, 40):  # aussi iPad
            images.append({"size": f"{pt:g}x{pt:g}", "idiom": "ipad", "filename": fn, "scale": f"{scale}x"})
        images.append({"size": f"{pt:g}x{pt:g}", "idiom": idiom, "filename": fn, "scale": f"{scale}x"})
        print("ios", fn, px)
    (ios / "Contents.json").write_text(json.dumps({"images": images, "info": {"version": 1, "author": "xcode"}}, indent=2))
    # planche de contrôle petite taille
    sheet = Image.new("RGBA", (640, 220), (240, 244, 250, 255))
    x = 20
    for s in (192, 96, 72, 48):
        sheet.alpha_composite(icon.resize((s, s), Image.LANCZOS), (x, 20)); x += s + 24
    sheet.save(OUT_DOCS / "icon_small_sizes_check.png"); print("icon_small_sizes_check.png", sheet.size)

if __name__ == "__main__":
    main()
