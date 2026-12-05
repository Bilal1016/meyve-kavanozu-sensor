"""UI stil karşılaştırması (Faz 4): 3 varyant x UI parçaları, HUD maketleri ve font adayları.

Yalnızca karar görseli üretir (oyuna girmez). Font adayları fonts_trial/ klasöründedir (git'e girmez).
"""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFont

from . import sheets, ui

HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TRIAL = os.path.join(HERE, "fonts_trial")
INK = (78, 50, 38)
TR_TEST = "ğşıİçöüĞŞÇÖÜ"


# ---------------- Font yardımcıları ----------------

def load_font(cand, size):
    path = os.path.join(TRIAL, cand[0])
    f = ImageFont.truetype(path, size)
    if cand[2]:
        axes = f.get_variation_axes()
        vals = [cand[2] if a["name"] in (b"Weight", "Weight") else a["default"] for a in axes]
        f.set_variation_by_axes(vals)
    return f


def missing_glyphs(cand, chars=TR_TEST):
    """Eksik glif: çizimi tanımsız karakterinkiyle (.notdef) aynı olanlar."""
    f = load_font(cand, 64)

    def render(c):
        im = Image.new("L", (128, 128))
        ImageDraw.Draw(im).text((20, 10), c, font=f, fill=255)
        return im.tobytes()

    ref = render("")
    return [c for c in chars if render(c) == ref]


def text(img, xy, s, f, fill=(255, 255, 255), stroke=0, shadow=0.0, anchor="mm"):
    """Oyun yazısı: kahverengi dış çizgi + alt gölge (TMP'deki görünümün benzeri)."""
    d = ImageDraw.Draw(img)
    if shadow:
        layer = Image.new("RGBA", img.size)
        ImageDraw.Draw(layer).text((xy[0], xy[1] + shadow), s, font=f, fill=INK + (110,), anchor=anchor,
                                   stroke_width=stroke, stroke_fill=INK + (110,))
        img.alpha_composite(layer)
    d.text(xy, s, font=f, fill=fill, anchor=anchor, stroke_width=stroke, stroke_fill=INK)


def place(sheet, part, x, y):
    img, (px, py) = part
    sheet.alpha_composite(img, (int(round(x - px)), int(round(y - py))))


# ---------------- Parçalar ----------------

def button(cfg, v, w, h, color, label, f):
    img, pad = ui.box(cfg, w, h, color, v)
    lip = v["lip"] * min(h, 400)
    text(img, (pad[0] + w / 2, pad[1] + (h - lip) / 2), label, f, stroke=max(3, int(f.size * 0.09)),
         shadow=f.size * 0.06)
    return img, pad


def icon_button(cfg, v, size, color, name):
    img, pad = ui.box(cfg, size, size, color, v, circle=True)
    lip = v["lip"] * size
    ic = ui.icon(cfg, name, int(size * 0.56), outline_px=max(4.0, v["outline"]))
    img.alpha_composite(ic, (int(pad[0] + (size - ic.width) / 2), int(pad[1] + (size - lip - ic.height) / 2)))
    return img, pad


def quest_card(cfg, v, w, h, fruit, lines, done, total, f_text, f_small):
    img, pad = ui.box(cfg, w, h, "card", v, radius=34, gloss=False)
    ox, oy = pad
    lip = v["lip"] * min(h, 400)
    d_lines = lines.split("\n")
    for i, ln in enumerate(d_lines):
        text(img, (ox + w / 2, oy + 48 + i * 46), ln, f_text, fill=INK)
    fr = fruit.resize((76, 76), Image.LANCZOS)
    img.alpha_composite(fr, (int(ox + 12), int(oy + h - lip - 92)))
    b = ui.bar(cfg, w - 112, 40, done / total, v)
    place(img, b, ox + 96, oy + h - lip - 72)
    text(img, (ox + 96 + (w - 112) / 2, oy + h - lip - 52), f"{done}/{total}", f_small, stroke=4)
    return img, pad


def shake_button(cfg, v, size, charges, f):
    img, pad = ui.box(cfg, size, size, "coral", v, circle=True)
    lip = v["lip"] * size
    text(img, (pad[0] + size / 2, pad[1] + (size - lip) / 2), "SALLA", f, stroke=max(4, int(f.size * 0.1)),
         shadow=f.size * 0.07)
    dots = []
    for i in range(3):
        dots.append(ui.box(cfg, 44, 44, "yellow" if i < charges else "grey", v, circle=True))
    out = Image.new("RGBA", (img.width, img.height + 80))
    out.alpha_composite(img)
    for i, dpart in enumerate(dots):
        place(out, dpart, pad[0] + size / 2 + (i - 1) * 62 - 22, pad[1] + size + 24)
    return out, pad


def panel(cfg, v, w, h, title, f_title, f_body):
    img, pad = ui.box(cfg, w, h, "cream", v, radius=56, gloss=False)
    rb = ui.ribbon(cfg, w * 0.78, 92, v)
    out = Image.new("RGBA", (img.width + 120, img.height + 80))
    out.alpha_composite(img, (60, 60))
    place(out, rb, 60 + pad[0] + w * 0.11, 60 + pad[1] - 46)
    text(out, (60 + pad[0] + w / 2, 60 + pad[1]), title, f_title, stroke=6, shadow=4)
    # içerik: iki ayar satırı
    text(out, (60 + pad[0] + 40, 60 + pad[1] + 110), "Müzik", f_body, fill=INK, anchor="lm")
    place(out, ui.slider(cfg, 210, 26, 0.7, v), 60 + pad[0] + w - 250, 60 + pad[1] + 98)
    text(out, (60 + pad[0] + 40, 60 + pad[1] + 190), "Efekt sesi", f_body, fill=INK, anchor="lm")
    place(out, ui.toggle(cfg, 110, 56, True, v), 60 + pad[0] + w - 150, 60 + pad[1] + 162)
    bb = button(cfg, v, w * 0.62, 96, "green", "Devam", f_body)
    place(out, bb, 60 + pad[0] + w * 0.19, 60 + pad[1] + h - 128)
    return out, (60 + pad[0], 60 + pad[1])


# ---------------- HUD maketi ----------------

def clean_screenshot(base):
    """Faz 3 görüntüsünden eski HUD'u sil: satır başına arka plan rengiyle boya."""
    a = np.asarray(base.convert("RGB")).astype(np.float32)
    row = np.median(a[:, 768:790, :], axis=1)               # kavanozun sağı: yalnızca arka plan
    out = a.copy()
    for (x0, x1, y0, y1) in ((785, 1080, 0, 1920), (440, 700, 30, 226), (0, 170, 0, 115)):
        out[y0:y1, x0:x1, :] = row[y0:y1, None, :]
    return Image.fromarray(out.astype(np.uint8)).convert("RGBA")


def hud_mock(cfg, v, base, fonts, fruits):
    img = base.copy()
    f = fonts
    place(img, icon_button(cfg, v, 116, "orange", "pause"), 34, 40)
    text(img, (540, 100), "1.234", f(116), stroke=10, shadow=7)
    crown = ui.icon(cfg, "crown", 54, outline_px=4, fill=ui.hex_rgb(cfg["ui"]["colors"]["yellow"][0]))
    img.alpha_composite(crown, (432, 172))
    text(img, (495, 199), "En iyi 2.406", f(42), fill=INK, anchor="lm")
    # Sıradaki balonu
    nb = ui.box(cfg, 252, 222, "card", v, radius=40, gloss=False)
    place(img, nb, 806, 248)
    text(img, (932, 292), "Sıradaki", f(44), fill=INK)
    st = fruits["Cilek"].resize((126, 126), Image.LANCZOS)
    img.alpha_composite(st, (869, 318))
    cards = [("Ananas", "2 kez ananas\nbirleştir", 1, 2), ("Armut", "Bir armut\noluştur", 0, 1),
             ("Kiraz", "15 meyve\nbırak", 9, 15)]
    for i, (fr, ln, dn, tt) in enumerate(cards):
        place(img, quest_card(cfg, v, 262, 214, fruits[fr], ln, dn, tt, f(38), f(28)), 800, 506 + i * 236)
    place(img, shake_button(cfg, v, 236, 2, f(60)), 810, 1505)
    return img


# ---------------- Tablo ----------------

def build(cfg):
    ucfg = cfg["ui"]
    cands = ucfg["fonts"]["candidates"]
    kit = cands[ucfg["fonts"]["kit_font"]]

    def fk(size):
        return load_font(kit, size)

    art = os.path.normpath(os.path.join(HERE, cfg["output"]["unity_art_dir"]))
    fruits = {n: Image.open(os.path.join(art, "Fruits", n + ".png")).convert("RGBA")
              for n in ("Ananas", "Armut", "Kiraz", "Cilek")}
    base = clean_screenshot(Image.open(os.path.join(HERE, "..", "..", "docs", "screenshots", "faz3",
                                                    "efekt_normal_1080x1920.png")))
    names = list(ucfg["variants"])
    W, row_h, mock_w = 2560, 540, 560
    H = 150 + len(names) * row_h + 1080 + 120 + len(cands) * 250 + 60
    sheet = sheets.vertical_gradient(W, H, "#FFF6E2", "#FFE3DC")
    d = ImageDraw.Draw(sheet)
    lab, lab_s = sheets.font(44), sheets.font(28)
    d.text((40, 30), "Faz 4 – UI stil karşılaştırması (1080x1920 referansında gerçek piksel boyutu)", font=lab, fill=INK)
    d.text((40, 90), f"Kit yazıları: {kit[1]} (font seçiminden bağımsız). Kontur rengi meyvelerle aynı (#4E3226).",
           font=lab_s, fill=INK)

    y = 150
    for n in names:
        v = ui.variant(cfg, n)
        d.text((40, y + 20), v["title"], font=lab, fill=INK)
        d.line([(40, y + 4), (W - 40, y + 4)], fill=(230, 190, 190), width=3)
        x = 40
        place(sheet, button(cfg, v, 420, 150, "green", "OYNA", fk(84)), x, y + 100)
        place(sheet, button(cfg, v, 300, 108, "orange", "Ayarlar", fk(54)), x + 60, y + 290)
        x = 520
        for i, (c, ic) in enumerate((("orange", "pause"), ("blue", "gear"), ("green", "home"),
                                     ("yellow", "restart"), ("coral", "close"))):
            place(sheet, icon_button(cfg, v, 112, c, ic), x + (i % 3) * 140, y + 100 + (i // 3) * 150)
        place(sheet, ui.toggle(cfg, 110, 56, True, v), x + 290, y + 270)
        place(sheet, ui.slider(cfg, 240, 26, 0.6, v), x, y + 430)
        x = 960
        place(sheet, panel(cfg, v, 520, 400, "Duraklatma", fk(54), fk(42)), x, y + 90)
        x = 1580
        place(sheet, quest_card(cfg, v, 262, 214, fruits["Ananas"], "2 kez ananas\nbirleştir", 1, 2, fk(38), fk(28)),
              x, y + 110)
        x = 1940
        place(sheet, shake_button(cfg, v, 236, 2, fk(60)), x, y + 90)
        y += row_h

    # HUD maketleri (yarı boyut)
    d.line([(40, y + 4), (W - 40, y + 4)], fill=(230, 190, 190), width=3)
    d.text((40, y + 20), "Oyun ekranı maketleri (Faz 3 görüntüsü üzerine, %50 küçültülmüş)", font=lab, fill=INK)
    y += 90
    for i, n in enumerate(names):
        v = ui.variant(cfg, n)
        m = hud_mock(cfg, v, base, fk, fruits).resize((mock_w, int(mock_w * 1920 / 1080)), Image.LANCZOS)
        mx = 40 + i * (mock_w + 80)
        sheet.alpha_composite(m, (mx, y + 50))
        d.text((mx, y), v["title"], font=lab_s, fill=INK)
    y += 1080

    # Fontlar
    d.line([(40, y + 4), (W - 40, y + 4)], fill=(230, 190, 190), width=3)
    d.text((40, y + 20), "Font adayları (OFL) — Türkçe karakter kontrolü", font=lab, fill=INK)
    y += 110
    for c in cands:
        miss = missing_glyphs(c)
        d.text((40, y + 10), c[1], font=sheets.font(36), fill=INK)
        status = "Türkçe: tam" if not miss else "Türkçe EKSİK: " + " ".join(miss)
        d.text((40, y + 60), status, font=lab_s, fill=(60, 150, 70) if not miss else (210, 40, 60))
        text(sheet, (420, y + 60), "Meyve Kavanozu", load_font(c, 96), stroke=9, shadow=6, anchor="lm")
        text(sheet, (1280, y + 60), "OYNA · SALLA · Sıradaki", load_font(c, 70), stroke=7, shadow=5, anchor="lm")
        text(sheet, (420, y + 170), "ğ ş ı İ ç ö ü  Ğ Ş Ç Ö Ü", load_font(c, 62), fill=INK, anchor="lm")
        text(sheet, (1280, y + 170), "2 kez ananas birleştir  ·  12.345", load_font(c, 46), fill=INK, anchor="lm")
        y += 250
    return sheet
