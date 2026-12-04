"""Karşılaştırma ve önizleme tabloları (yalnızca geliştirme için, oyuna girmez)."""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFont


def font(size):
    # Yalnızca önizleme etiketleri için sistem fontu; oyuna girmez.
    for path in (r"C:\Windows\Fonts\segoeuib.ttf", r"C:\Windows\Fonts\arialbd.ttf"):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size)


def vertical_gradient(w, h, top, bottom):
    t = np.linspace(0, 1, h, dtype=np.float32)[:, None, None]
    a = np.array(Image.new("RGB", (1, 1), top).getpixel((0, 0)), np.float32)
    b = np.array(Image.new("RGB", (1, 1), bottom).getpixel((0, 0)), np.float32)
    arr = (a + (b - a) * t) * np.ones((1, w, 1), np.float32)
    return Image.fromarray(arr.astype(np.uint8), "RGB").convert("RGBA")


def game_px(cfg, level):
    p = cfg["preview"]
    return max(2, round(p["radii"][level] * 2 * p["px_per_unit"]))


def compare_sheet(cfg, rows, levels):
    """rows: [(etiket, [img, ...])], levels: her sütundaki meyvenin seviyesi."""
    big = 300
    label_w, pad = 400, 30
    small = [game_px(cfg, l) for l in levels]
    small_w = sum(small) + pad * (len(small) + 1)
    row_h = max(big, max(small)) + pad * 2 + 40
    W = label_w + len(levels) * (big + pad) + pad + small_w + pad
    H = 110 + len(rows) * row_h
    p = cfg["preview"]
    sheet = vertical_gradient(W, H, p["background_top"], p["background_bottom"])
    d = ImageDraw.Draw(sheet)
    d.text((pad, 30), "Stil karşılaştırması — solda 300 px, sağda oyundaki gerçek boyut (1080x1920)",
           font=font(34), fill=(90, 50, 60))
    for i, (label, imgs) in enumerate(rows):
        y0 = 110 + i * row_h
        d.text((pad, y0 + row_h // 2 - 30), label, font=font(30), fill=(90, 50, 60))
        x = label_w
        for img in imgs:
            sheet.alpha_composite(img.resize((big, big), Image.LANCZOS), (x, y0 + pad))
            x += big + pad
        # Ayırıcı
        d.line([(x, y0 + 10), (x, y0 + row_h - 10)], fill=(220, 180, 190), width=3)
        x += pad
        base_y = y0 + pad + max(small)
        for img, s in zip(imgs, small):
            sheet.alpha_composite(img.resize((s, s), Image.LANCZOS), (x, base_y - s))
            x += s + pad
    return sheet


def fruit_table(cfg, imgs, names):
    """11 meyve: üst satır büyük, alt satır oyundaki boyutta."""
    big, pad = 220, 24
    n = len(imgs)
    W = pad + n * (big + pad)
    small = [game_px(cfg, l) for l in range(n)]
    H = 80 + big + 60 + max(small) + pad * 2
    p = cfg["preview"]
    sheet = vertical_gradient(W, H, p["background_top"], p["background_bottom"])
    d = ImageDraw.Draw(sheet)
    f = font(26)
    for i, (img, name) in enumerate(zip(imgs, names)):
        x = pad + i * (big + pad)
        sheet.alpha_composite(img.resize((big, big), Image.LANCZOS), (x, 20))
        tw = d.textlength(f"{i} {name}", font=f)
        d.text((x + (big - tw) / 2, 30 + big), f"{i} {name}", font=f, fill=(90, 50, 60))
    # Gerçek boyut satırı (yan yana, alt hizalı)
    x, base = pad, H - pad
    for img, s in zip(imgs, small):
        if x + s > W:
            break
        sheet.alpha_composite(img.resize((s, s), Image.LANCZOS), (x, base - s))
        x += s + 8
    return sheet
