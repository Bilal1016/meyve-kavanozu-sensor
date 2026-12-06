"""Uygulama ikonu: mevcut meyve görsellerinden (yeniden çizilmeden) kompozisyon.

Her varyant iki katman üretir (arka plan + ön plan); koordinatlar 108 birimlik Android adaptive
ikon tuvalindedir. Maske merkezdeki 72 birimi gösterir, önemli öğeler 66 birimlik dairede kalır.
"""
import math
import os

from PIL import Image, ImageColor, ImageDraw, ImageFilter

from . import sheets

CANVAS = 108.0
MASKED = 72.0
HERE = os.path.dirname(os.path.abspath(__file__))
FRUITS = os.path.normpath(os.path.join(HERE, "..", "..", "..", "Assets", "_Project", "Art", "Fruits"))
SIZE = 1536  # katman çalışma boyu (maskelenen kısım 1024 px)
K = SIZE / CANVAS


def _rgba(hex_color, alpha=255):
    return ImageColor.getrgb(hex_color)[:3] + (alpha,)


def _fruit(name, width, angle=0.0):
    img = Image.open(os.path.join(FRUITS, name + ".png")).convert("RGBA")
    img = img.crop(img.getbbox())
    w = round(width * K)
    img = img.resize((w, round(w * img.height / img.width)), Image.LANCZOS)
    return img.rotate(angle, Image.BICUBIC, expand=True) if angle else img


def _place(layer, img, cx, cy):
    layer.alpha_composite(img, (round(cx * K - img.width / 2), round(cy * K - img.height / 2)))


def _shadow(layer, cx, cy, rx, ry, color, alpha=90):
    s = Image.new("RGBA", layer.size)
    ImageDraw.Draw(s).ellipse([(cx - rx) * K, (cy - ry) * K, (cx + rx) * K, (cy + ry) * K], fill=_rgba(color, alpha))
    layer.alpha_composite(s.filter(ImageFilter.GaussianBlur(0.9 * K)))


def _background(colors):
    img = sheets.vertical_gradient(SIZE, SIZE, colors[0], colors[1]).convert("RGBA")
    dots = Image.new("RGBA", img.size)
    d = ImageDraw.Draw(dots)
    for x, y, r, a in ((26, 30, 9, 45), (86, 24, 5, 60), (90, 74, 11, 35), (22, 80, 6, 55), (58, 18, 3, 70)):
        d.ellipse([(x - r) * K, (y - r) * K, (x + r) * K, (y + r) * K], fill=(255, 255, 255, a))
    img.alpha_composite(dots)
    return img


def _layer():
    return Image.new("RGBA", (SIZE, SIZE))


def _shrink(layer, scale):
    small = layer.resize((round(SIZE * scale),) * 2, Image.LANCZOS)
    out = _layer()
    out.alpha_composite(small, ((SIZE - small.width) // 2,) * 2)
    return out


def _watermelon(cfg):
    """A: tek, büyük, yüzlü karpuz."""
    fg = _layer()
    _shadow(fg, 54, 80, 21, 4, cfg["palette"]["shadow"], 110)
    _place(fg, _fruit("Karpuz", 52), 54, 53)
    return fg


def _jar(cfg):
    """B: cam kavanozda üç meyve."""
    p = cfg["palette"]
    fg = _layer()
    _shadow(fg, 54, 81, 23, 3.5, p["shadow"], 110)
    box = [33 * K, 30 * K, 75 * K, 80 * K]
    glass = _layer()
    ImageDraw.Draw(glass).rounded_rectangle(box, radius=10 * K, fill=_rgba(p["glass"], 235))
    fg.alpha_composite(glass)
    _place(fg, _fruit("Karpuz", 28), 50, 65)
    _place(fg, _fruit("Portakal", 20, -8), 63.5, 52)
    _place(fg, _fruit("Cilek", 15, 12), 45, 43)
    front = _layer()
    d = ImageDraw.Draw(front)
    d.rounded_rectangle(box, radius=10 * K, outline=_rgba(p["outline"]), width=round(1.6 * K))
    d.rounded_rectangle([36.5 * K, 38 * K, 39 * K, 68 * K], radius=1.2 * K, fill=(255, 255, 255, 170))
    # Ağız halkası
    d.rounded_rectangle([30 * K, 26 * K, 78 * K, 34 * K], radius=4 * K, fill=_rgba(p["glass"]),
                        outline=_rgba(p["outline"]), width=round(1.6 * K))
    d.rounded_rectangle([34 * K, 28 * K, 52 * K, 29.6 * K], radius=0.8 * K, fill=(255, 255, 255, 230))
    fg.alpha_composite(front)
    return _shrink(fg, 0.93)


def _motion_arc(layer, cx, cy, r, start, end, width, outline):
    d = ImageDraw.Draw(layer)
    for color, w in ((_rgba(outline), width + 1.8), ((255, 255, 255, 255), width)):
        for i in range(81):  # yuvarlak uçlu kalın yay
            t = math.radians(start + (end - start) * i / 80)
            x, y = cx + r * math.cos(t), cy + r * math.sin(t)
            d.ellipse([(x - w / 2) * K, (y - w / 2) * K, (x + w / 2) * K, (y + w / 2) * K], fill=color)


def _shake(cfg):
    """C: sallanan meyveler ve hareket çizgileri (oyunun ayırt edici özelliği)."""
    p = cfg["palette"]
    fg = _layer()
    _motion_arc(fg, 54, 54, 28, 150, 205, 2.6, p["outline"])
    _motion_arc(fg, 54, 54, 28, -30, 25, 2.6, p["outline"])
    _place(fg, _fruit("Portakal", 33, 16), 49, 60)
    _place(fg, _fruit("Cilek", 23, -22), 66, 44)
    _place(fg, _fruit("Kiraz", 17, 18), 43, 38)
    return fg


# ---- Armutlu varyantlar ----

def _pear_solo(cfg):
    fg = _layer()
    _shadow(fg, 54, 82, 18, 3.5, cfg["palette"]["shadow"], 110)
    _place(fg, _fruit("Armut", 47), 54, 53)
    return fg


def _rays(bg):
    """Arka plana merkezden yayılan yumuşak ışınlar."""
    rays = Image.new("RGBA", bg.size)
    d = ImageDraw.Draw(rays)
    c, r = SIZE / 2, SIZE
    for i in range(14):
        a = math.radians(i * 360 / 14)
        b = a + math.radians(360 / 28)
        d.polygon([(c, c), (c + r * math.cos(a), c + r * math.sin(a)), (c + r * math.cos(b), c + r * math.sin(b))],
                  fill=(255, 255, 255, 55))
    bg.alpha_composite(rays)


def _pear_close(cfg):
    """Yakın plan (seçilen): hafif eğik, büyük armut."""
    fg = _layer()
    _place(fg, _fruit("Armut", 51, -10), 54, 54.5)  # tamamı 66 birimlik güvenli dairede
    return fg


def _pear_friends(cfg):
    fg = _layer()
    _shadow(fg, 54, 81, 25, 4, cfg["palette"]["shadow"], 110)
    _place(fg, _fruit("Portakal", 23, 14), 35, 65)
    _place(fg, _fruit("Cilek", 21, -16), 73, 66)
    _place(fg, _fruit("Armut", 39), 54, 48)
    _place(fg, _fruit("Kiraz", 13, 10), 49, 75)
    return fg


def _pear_jar(cfg):
    p = cfg["palette"]
    fg = _layer()
    _shadow(fg, 54, 81, 23, 3.5, p["shadow"], 110)
    box = [31 * K, 30 * K, 77 * K, 80 * K]
    glass = _layer()
    ImageDraw.Draw(glass).rounded_rectangle(box, radius=11 * K, fill=_rgba(p["glass"], 235))
    fg.alpha_composite(glass)
    _place(fg, _fruit("Cilek", 15, 14), 67, 69)
    _place(fg, _fruit("Uzum", 15, -12), 41, 70)
    _place(fg, _fruit("Armut", 33, -6), 54, 54)
    d = ImageDraw.Draw(fg)
    d.rounded_rectangle(box, radius=11 * K, outline=_rgba(p["outline"]), width=round(1.6 * K))
    d.rounded_rectangle([28 * K, 26 * K, 80 * K, 34 * K], radius=4 * K, fill=_rgba(p["glass"]),
                        outline=_rgba(p["outline"]), width=round(1.6 * K))
    d.rounded_rectangle([32 * K, 28 * K, 52 * K, 29.6 * K], radius=0.8 * K, fill=(255, 255, 255, 230))
    return _shrink(fg, 0.93)


def _pear_shake(cfg):
    p = cfg["palette"]
    fg = _layer()
    _motion_arc(fg, 54, 54, 29, 150, 210, 2.6, p["outline"])
    _motion_arc(fg, 54, 54, 29, -30, 30, 2.6, p["outline"])
    _place(fg, _fruit("Armut", 40, 18), 54, 55)
    return fg


def _pear_pile(cfg):
    """Armut önde, büyük meyveler arkada alttan taşar (dolu ve renkli kadraj)."""
    fg = _layer()
    _place(fg, _fruit("Karpuz", 38, 16), 29, 76)
    _place(fg, _fruit("Portakal", 32, -16), 80, 75)
    _place(fg, _fruit("Armut", 43), 54, 52)
    return fg


VARIANTS = {"A": ("Karpuz", _watermelon), "B": ("Kavanoz", _jar), "C": ("Sallama", _shake),
            "D": ("Armut", _pear_solo), "E": ("Yakın plan", _pear_close), "F": ("Arkadaşlar", _pear_friends),
            "G": ("Kavanozda", _pear_jar), "H": ("Sallanan", _pear_shake), "I": ("Meyve yığını", _pear_pile)}
RAYS = {"E", "H"}


def layers(cfg, key):
    bg = _background(cfg["icon"]["backgrounds"][key])
    if key in RAYS:
        _rays(bg)
    return bg, VARIANTS[key][1](cfg)


def masked(cfg, key):
    """Maskenin gösterdiği orta kare (iOS ve mağaza ikonu da bu kadrajdır)."""
    bg, fg = layers(cfg, key)
    bg.alpha_composite(fg)
    m = round((CANVAS - MASKED) / 2 * K)
    return bg.crop((m, m, SIZE - m, SIZE - m)).resize((1024, 1024), Image.LANCZOS)


def _clip(img, radius_ratio):
    s = img.width * 4
    mask = Image.new("L", (s, s))
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, s - 1, s - 1], radius=s * radius_ratio, fill=255)
    out = img.copy()
    out.putalpha(mask.resize(img.size, Image.LANCZOS))
    return out


def export(cfg, art_dir, store_dir):
    """Seçilen varyant: Android adaptive/round/legacy, iOS ve varsayılan 1024, Play Store 512."""
    key = cfg["icon"]["selected"]
    bg, fg = layers(cfg, key)
    full = masked(cfg, key)
    os.makedirs(store_dir, exist_ok=True)
    out = {
        "AdaptiveBackground": bg.resize((432, 432), Image.LANCZOS).convert("RGB"),
        "AdaptiveForeground": fg.resize((432, 432), Image.LANCZOS),
        "Round": _clip(full.resize((192, 192), Image.LANCZOS), 0.5),
        "Legacy": _clip(full.resize((192, 192), Image.LANCZOS), 0.18),
        "Icon1024": full.convert("RGB"),  # iOS alfa kabul etmez
    }
    for name, img in out.items():
        img.save(os.path.join(art_dir, name + ".png"), optimize=True)
        print(f"  Icon/{name}.png  {img.size[0]}x{img.size[1]} {img.mode}")
    full.resize((512, 512), Image.LANCZOS).save(os.path.join(store_dir, "play_icon_512.png"), optimize=True)


def preview(cfg):
    sheet = sheets.vertical_gradient(1470, 1200, "#FFFFFF", "#ECECEC").convert("RGBA")
    d = ImageDraw.Draw(sheet)
    ink = (60, 40, 35)
    d.text((40, 24), "Uygulama ikonu: tam kare (iOS / mağaza) · daire · squircle · 96 px · 48 px",
           font=sheets.font(30), fill=ink)
    for row, (key, label) in enumerate((k, VARIANTS[k][0]) for k in "ABC"):
        y = 90 + row * 365
        img = masked(cfg, key)
        d.text((40, y + 130), key, font=sheets.font(72), fill=ink)
        d.text((40, y + 220), label, font=sheets.font(28), fill=ink)
        x = 210
        for size, radius in ((320, 0.0), (320, 0.5), (320, 0.24)):
            sheet.alpha_composite(_clip(img.resize((size, size), Image.LANCZOS), radius), (x, y))
            x += size + 30
        for size in (96, 48):
            sheet.alpha_composite(_clip(img.resize((size, size), Image.LANCZOS), 0.24), (x, y + 160 - size // 2))
            x += size + 24
    return sheet


def preview_grid(cfg, keys="DEFGHI"):
    """Sayfa başına çok varyant: büyük squircle, yanında daire ve 48 px."""
    cols, cw, ch = 3, 500, 480
    rows = (len(keys) + cols - 1) // cols
    sheet = sheets.vertical_gradient(cols * cw + 20, rows * ch + 20, "#FFFFFF", "#ECECEC").convert("RGBA")
    d = ImageDraw.Draw(sheet)
    for i, key in enumerate(keys):
        x, y = 30 + (i % cols) * cw, 20 + (i // cols) * ch
        img = masked(cfg, key)
        sheet.alpha_composite(_clip(img.resize((360, 360), Image.LANCZOS), 0.24), (x, y))
        sheet.alpha_composite(_clip(img.resize((96, 96), Image.LANCZOS), 0.5), (x + 372, y + 60))
        sheet.alpha_composite(_clip(img.resize((48, 48), Image.LANCZOS), 0.24), (x + 396, y + 200))
        d.text((x, y + 375), f"{key}  {VARIANTS[key][0]}", font=sheets.font(40), fill=(60, 40, 35))
    return sheet
