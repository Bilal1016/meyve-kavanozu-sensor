"""ArtGen — Meyve Kavanozu görsel üreticisi (tek giriş noktası).

Kullanım (Tools/ArtGen klasöründe, sanal ortamla):
    .venv\\Scripts\\python artgen.py all             # tüm görselleri yeniden üret
    .venv\\Scripts\\python artgen.py jar             # kavanoz, kapak, kırmızı çizgi, cam parlaması
    .venv\\Scripts\\python artgen.py bg              # arka plan gradyanı + bokeh
    .venv\\Scripts\\python artgen.py fx              # efekt dokuları (damla, leke, yıldız, halka, ışık, konfeti)
    .venv\\Scripts\\python artgen.py fruits          # meyveler: source/fruits → işlem → Art/Fruits
    .venv\\Scripts\\python artgen.py fruits-preview  # meyve işleminin önce/sonra karşılaştırması (out/)
    .venv\\Scripts\\python artgen.py ui              # arayüz kiti (seçili varyant): butonlar, paneller, ikonlar → Art/UI
    .venv\\Scripts\\python artgen.py icon-preview    # uygulama ikonu varyantları (docs/screenshots/faz5)
Seçili ikon (style.toml [icon] selected) "icon" komutuyla Art/Icon ve docs/store altına yazılır.
    .venv\\Scripts\\python artgen.py ui-preview      # UI stil + font karşılaştırması (docs/screenshots/faz4)
Renk ve stil ayarları style.toml'dadır. Jar/Background klasörlerine Unity'nin 9-slice/ppu bilgisi
için slices.json yazılır (ArtImportPostprocessor okur).

Meyveler: proje sahibinin orijinal seti source/fruits'te durur ve hiç değiştirilmez. Küçük meyvelerde
oyundaki boyuta göre çizgiler kalınlaştırılır ([thicken]), kiraza armudun gözü konur ([eyes]).
İşlem her seferinde orijinalden yapılır (kalınlaştırma iki kez uygulanmaz).
"""
import argparse
import json
import os
import shutil
import sys
import time
import tomllib

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

from gen import background, eyes, fx, icon, jar, sheets, thicken, ui, ui_preview  # noqa: E402

SOURCE_FRUITS = os.path.join(HERE, "source", "fruits")


def load_cfg():
    with open(os.path.join(HERE, "style.toml"), "rb") as f:
        return tomllib.load(f)


def art_dir(cfg, sub):
    d = os.path.normpath(os.path.join(HERE, cfg["output"]["unity_art_dir"], sub))
    os.makedirs(d, exist_ok=True)
    return d


def out_dir(cfg):
    d = os.path.join(HERE, cfg["output"]["out_dir"])
    os.makedirs(d, exist_ok=True)
    return d


def write_set(cfg, folder, makers):
    d = art_dir(cfg, folder)
    items = []
    for name, fn in makers.items():
        img, meta = fn(cfg)
        img.save(os.path.join(d, name + ".png"), optimize=True)
        items.append({"name": name, **meta})
        print(f"  {folder}/{name}.png  {img.size[0]}x{img.size[1]}  ppu={meta['ppu']} border={meta['border']}")
    with open(os.path.join(d, "slices.json"), "w", encoding="utf-8") as f:
        # Unity JsonUtility sözlük okuyamaz: liste biçimi.
        json.dump({"items": items}, f, indent=2)


# ---------------- Meyveler ----------------

def process_fruit(cfg, name):
    """Orijinal görsel → (göz nakli) → (çizgi kalınlaştırma)."""
    img = Image.open(os.path.join(SOURCE_FRUITS, name + ".png")).convert("RGBA")
    e = cfg.get("eyes", {}).get(name)
    if e:  # önce göz: göz halkası da meyvenin diğer çizgileriyle aynı kalınlaşsın
        src = Image.open(os.path.join(SOURCE_FRUITS, e["source"] + ".png")).convert("RGBA")
        img = eyes.transplant(img, src, e["source_eyes"], e["target_eyes"], e["scale"])
    t = cfg["thicken"]
    if name in t:
        img = thicken.thicken(img, t[name], inner_ratio=t.get("inner_ratio", 0.4))
    return img


def cmd_fruits(cfg):
    d = art_dir(cfg, "Fruits")
    for f in sorted(os.listdir(SOURCE_FRUITS)):
        if not f.endswith(".png"):
            continue
        name = f[:-4]
        changed = name in cfg["thicken"] or name in cfg.get("eyes", {})
        if changed:
            process_fruit(cfg, name).save(os.path.join(d, f), optimize=True)
        else:
            shutil.copyfile(os.path.join(SOURCE_FRUITS, f), os.path.join(d, f))
        print(f"  Fruits/{f}  {'işlendi' if changed else 'orijinal'}")


def cmd_fruits_preview(cfg):
    """Önce/sonra: büyük, oyundaki gerçek boyut ve 2 kat büyütülmüş gerçek boyut."""
    names = [n for n in cfg["thicken"] if n != "inner_ratio"]
    old = {n: Image.open(os.path.join(SOURCE_FRUITS, n + ".png")).convert("RGBA") for n in names}
    new = {n: process_fruit(cfg, n) for n in names}
    radii = cfg["preview"]["radii"]
    level = {"Kiraz": 0, "Cilek": 1, "Uzum": 2, "Portakal": 3, "Elma": 4}

    def at_game(img, n, zoom=1):
        # Gövde çapı oyundakiyle aynı olacak ölçek (gövde oranı görselden ölçülür)
        a = np.asarray(img)[..., 3].astype(np.float32) / 255.0
        frac = thicken.body_radius(a) / img.width
        w = round(radii[level[n]] * 2 * cfg["preview"]["px_per_unit"] / (2 * frac))
        im = img.resize((w, w), Image.LANCZOS)
        return im.resize((w * zoom, w * zoom), Image.NEAREST) if zoom > 1 else im

    t = cfg["thicken"]
    sheet = sheets.vertical_gradient(1500, 1640, "#FFF6E2", "#FFE3DC")
    d = ImageDraw.Draw(sheet)
    f26, f34 = sheets.font(26), sheets.font(34)
    d.text((30, 20), "Üst: orijinal, alt: işlenmiş. Dış kontura eklenen (512 px'te): "
           + ", ".join(f"{n} +{t[n]:g}" for n in names) + f"; iç çizgiler x{t.get('inner_ratio', 0.4):g}",
           font=f26, fill=(90, 50, 60))
    for row, (label, imgs) in enumerate((("ORİJİNAL", old), ("İŞLENMİŞ", new))):
        y0 = 70 + row * 780
        d.text((30, y0), label, font=f34, fill=(90, 50, 60))
        for i, n in enumerate(names):
            sheet.alpha_composite(imgs[n].resize((260, 260), Image.LANCZOS), (30 + i * 290, y0 + 45))
        d.text((30, y0 + 320), "Oyundaki gerçek boyut:", font=f26, fill=(90, 50, 60))
        x, base = 30, y0 + 520
        for n in names:
            im = at_game(imgs[n], n)
            sheet.alpha_composite(im, (x, base - im.height))
            x += im.width + 10
        d.text((620, y0 + 320), "Gerçek boyut x2 (piksel görünümü):", font=f26, fill=(90, 50, 60))
        x, base = 620, y0 + 760
        for n in names[:3]:
            im = at_game(imgs[n], n, zoom=2)
            sheet.alpha_composite(im, (x, base - im.height))
            x += im.width + 10
    p = os.path.join(out_dir(cfg), "meyve_isleme_karsilastirma.png")
    sheet.save(p)
    print("yazıldı:", p)


def cmd_icon(cfg):
    store = os.path.normpath(os.path.join(HERE, "..", "..", "docs", "store"))
    icon.export(cfg, art_dir(cfg, "Icon"), store)


def cmd_icon_preview(cfg):
    """Uygulama ikonu varyantları: tam kare, daire/squircle maske ve küçük boylar."""
    d = os.path.normpath(os.path.join(HERE, "..", "..", "docs", "screenshots", "faz5"))
    os.makedirs(d, exist_ok=True)
    p = os.path.join(d, "ikon_varyantlari.png")
    icon.preview(cfg).convert("RGB").save(p, optimize=True)
    print("yazıldı:", p)
    p = os.path.join(d, "ikon_armut.png")
    icon.preview_grid(cfg).convert("RGB").save(p, optimize=True)
    print("yazıldı:", p)


def cmd_ui_preview(cfg):
    """Faz 4 UI stil karşılaştırması: 3 varyant, HUD maketleri, font adayları (fonts_trial/)."""
    sheet = ui_preview.build(cfg)
    d = os.path.normpath(os.path.join(HERE, "..", "..", "docs", "screenshots", "faz4"))
    os.makedirs(d, exist_ok=True)
    p = os.path.join(d, "ui_stil_karsilastirma.png")
    sheet.convert("RGB").save(p, optimize=True)
    print("yazıldı:", p)


COMMANDS = {
    "jar": lambda cfg: write_set(cfg, "Jar", jar.ALL),
    "bg": lambda cfg: write_set(cfg, "Background", background.ALL),
    "fx": lambda cfg: write_set(cfg, "FX", fx.ALL),
    "fruits": cmd_fruits,
    "ui": lambda cfg: write_set(cfg, "UI", ui.production_set(cfg)),
    "fruits-preview": cmd_fruits_preview,
    "icon": cmd_icon,
    "ui-preview": cmd_ui_preview,
    "icon-preview": cmd_icon_preview,
}


def main():
    ap = argparse.ArgumentParser(description="Meyve Kavanozu görsel üreticisi")
    ap.add_argument("command", choices=list(COMMANDS) + ["all"])
    args = ap.parse_args()
    cfg = load_cfg()
    t0 = time.time()
    names = [c for c in COMMANDS if not c.endswith("preview")] if args.command == "all" else [args.command]
    for n in names:
        print(f"[{n}]")
        COMMANDS[n](cfg)
    print(f"bitti ({time.time() - t0:.1f} sn)")


if __name__ == "__main__":
    main()
