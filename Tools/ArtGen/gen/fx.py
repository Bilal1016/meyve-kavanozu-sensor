"""Efekt dokuları: beyaz/gri tonlu; Unity'de meyve suyu rengiyle boyanır (vertex color).
Düz dolgu + tek gölge tonu (meyve setinin stili). Her doku 1 birim genişlikte (ppu = genişlik).
"""
import numpy as np

from .canvas import Canvas, sd_circle, sd_rect, smoothstep

WHITE = np.ones(3, np.float32)
SHADE = np.full(3, 0.80, np.float32)   # boyanınca meyve suyu renginin koyu tonu olur


def _meta(size):
    return {"ppu": size, "border": [0, 0, 0, 0], "pivot": [0.5, 0.5]}


def droplet(cfg):
    """Meyve suyu damlası: daire + alt yarıda gölge tonu + küçük parlama (hız yönünde gerilir)."""
    n = 64
    cv = Canvas(n, cfg["output"]["supersample"])
    x, y = cv.x, cv.y
    body = cv.cover(sd_circle(x, y, 0, 0, 0.92))
    cv.paint(body, WHITE)
    cv.paint(body * (1 - cv.cover(sd_circle(x, y, -0.22, 0.22, 0.92))), SHADE)
    cv.paint(cv.cover(sd_circle(x, y, -0.32, 0.34, 0.22)), WHITE)
    return cv.to_image(), _meta(n)


def splat(cfg):
    """Sıçrama lekesi: dalgalı kenarlı damla + etrafında küçük damlacıklar."""
    n = 256
    cv = Canvas(n, cfg["output"]["supersample"])
    x, y = cv.x, cv.y
    r = np.hypot(x, y)
    ang = np.arctan2(y, x)
    wobble = 0.58 + 0.07 * np.sin(ang * 7.0 + 0.6) + 0.04 * np.sin(ang * 11.0 + 2.0)
    blob = cv.cover(r - wobble)
    rng = np.random.default_rng(5)
    for i in range(9):
        a = i / 9 * 2 * np.pi + rng.uniform(-0.25, 0.25)
        d = rng.uniform(0.70, 0.88)
        rad = rng.uniform(0.045, 0.085)
        blob = np.maximum(blob, cv.cover(sd_circle(x, y, d * np.cos(a), d * np.sin(a), rad)))
    cv.paint(blob, WHITE)
    cv.paint(blob * (1 - cv.cover(sd_circle(x, y, -0.10, 0.10, 0.60))), SHADE)
    return cv.to_image(), _meta(n)


def star(cfg):
    """Parıltı: 4 köşeli yıldız + yumuşak hale."""
    n = 128
    cv = Canvas(n, cfg["output"]["supersample"])
    x, y = cv.x, cv.y
    r = np.hypot(x, y)
    cv.paint(smoothstep(0.75, 0.0, r) * 0.35, WHITE)
    # Yıldız: |x|^p + |y|^p < 1 biçimli (p < 1) içbükey dört kollu şekil
    p = 0.55
    k = (np.abs(x) / 0.95) ** p + (np.abs(y) / 0.95) ** p
    cv.paint(np.clip((1.0 - k) / 0.06, 0, 1), WHITE)
    return cv.to_image(), _meta(n)


def ring(cfg):
    """Şok dalgası halkası (dışa doğru biraz yumuşak)."""
    n = 256
    cv = Canvas(n, cfg["output"]["supersample"])
    r = np.hypot(cv.x, cv.y)
    band = np.abs(r - 0.86) - 0.09
    cv.paint(cv.cover(band, 0.03), WHITE)
    return cv.to_image(), _meta(n)


def glow(cfg):
    """Yumuşak ışık (karpuz kutlamasında parlama)."""
    n = 128
    cv = Canvas(n, 2)
    r = np.hypot(cv.x, cv.y)
    cv.paint(smoothstep(1.0, 0.0, r) ** 1.6, WHITE)
    return cv.to_image(), _meta(n)


def confetti(cfg):
    """Konfeti: yuvarlak köşeli şerit, alt yarısı gölge tonu."""
    n = 64
    cv = Canvas(n, cfg["output"]["supersample"])
    x, y = cv.x, cv.y
    piece = cv.cover(sd_rect(x, y, -0.85, 0.85, -0.42, 0.42, 0.18))
    cv.paint(piece, WHITE)
    cv.paint(piece * (y < -0.05), SHADE)
    return cv.to_image(), _meta(n)


ALL = {
    "Droplet": droplet,
    "Splat": splat,
    "Star": star,
    "Ring": ring,
    "Glow": glow,
    "Confetti": confetti,
}


# ---------------- Sallama modu ----------------

def vignette(cfg):
    """Ekran kenarı vinyeti (9-slice: kenar bandı her ekran oranında aynı kalınlıkta).
    Köşelerde küçük parıltı yıldızları; Unity'de renk döngüsüyle boyanır."""
    n, band = 256, 120.0
    cv = Canvas(ss=cfg["output"]["supersample"], width=n, height=n, units=(0.0, n, 0.0, n))
    x, y = cv.x, cv.y
    # Kenara uzaklık (köşeler yuvarlatılmış): iç dikdörtgenin sınırından ölçülür
    inner = sd_rect(x, y, band, n - band, band, n - band, 0.0)
    d = np.clip(inner, 0, None) / band              # 0 = bandın iç sınırı, 1 = ekran kenarı
    a = smoothstep(0.0, 1.0, d) ** 1.4 * 0.95
    cv.paint(a, WHITE)
    # İnce, parlak iç çizgi (şeker kenarı hissi)
    line = np.abs(inner - band * 0.55) - 2.0
    cv.paint(cv.cover(line, 1.5) * 0.35, WHITE)
    # Köşe parıltıları (köşeler gerilmez)
    p = 0.55
    for cx, cy, s in ((34, 34, 18), (70, 22, 9), (22, 72, 8)):
        for fx_, fy_ in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
            px_ = cx if fx_ > 0 else n - cx
            py_ = cy if fy_ > 0 else n - cy
            k = (np.abs(x - px_) / s) ** p + (np.abs(y - py_) / s) ** p
            cv.paint(np.clip((1.0 - k) / 0.08, 0, 1), WHITE)
    b = int(band) + 4   # orta bölge 8 px (saydam)
    return cv.to_image(), {"ppu": 100, "border": [b, b, b, b], "pivot": [0.5, 0.5]}


def edge_glow_h(cfg):
    """Yönlü kenar parlaması (sol kenarda güçlü). Sağ kenar için Unity'de yansıtılır."""
    w, h = 64, 8
    t = np.linspace(0, 1, w, dtype=np.float32)[None, :].repeat(h, 0)
    a = (1.0 - t) ** 2.2
    img = np.dstack([np.ones((h, w, 3), np.float32), a])
    from PIL import Image
    return Image.fromarray((img * 255 + 0.5).astype(np.uint8), "RGBA"), _meta(w)


def edge_glow_v(cfg):
    """Yönlü kenar parlaması (üst kenarda güçlü). Alt kenar için Unity'de yansıtılır."""
    w, h = 8, 64
    t = np.linspace(0, 1, h, dtype=np.float32)[:, None].repeat(w, 1)
    a = (1.0 - t) ** 2.2
    img = np.dstack([np.ones((h, w, 3), np.float32), a])
    from PIL import Image
    return Image.fromarray((img * 255 + 0.5).astype(np.uint8), "RGBA"), _meta(h)


def swoosh(cfg):
    """Hız çizgisi: başı (sağ) kalın, kuyruğa doğru incelen yuvarlak uçlu çizgi."""
    w, h = 256, 48
    cv = Canvas(ss=cfg["output"]["supersample"], width=w, height=h, units=(0.0, 1.0, -h / w / 2, h / w / 2))
    x, y = cv.x, cv.y
    half = 0.004 + 0.075 * smoothstep(0.0, 0.85, x)    # kuyrukta ince, başta kalın
    head = np.hypot(np.clip(x - 0.9, 0, None), y) - 0.079  # yuvarlak baş
    body = np.where(x < 0.9, np.abs(y) - half, head)
    body = np.maximum(body, 0.02 - x)
    cv.paint(cv.cover(body) * (0.35 + 0.65 * smoothstep(0.0, 0.6, x)), WHITE)
    return cv.to_image(), _meta(w)


ALL.update({
    "Vignette": vignette,
    "EdgeGlowH": edge_glow_h,
    "EdgeGlowV": edge_glow_v,
    "Swoosh": swoosh,
})
