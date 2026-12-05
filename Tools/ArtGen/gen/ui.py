"""Arayüz parçaları: buton/panel/kart kutuları, ikonlar, çubuklar (varyanta göre).

Ölçüler 1080x1920 referans ekran pikseli. Tuval piksel koordinatlı (y yukarı); kutu (0..w, 0..h)
alanını kaplar, kontur ve gölge için çevresine pay bırakılır. Her çizim (görsel, (pay_x, pay_üst))
döner: çağıran, içeriğin sol üst köşesini (x, y) yerleştirmek için görseli (x - pay_x, y - pay_üst)'e koyar.
Stil meyve setine uyar: koyu kahverengi kontur, düz dolgu, tek gölge tonu, küçük beyaz parlama.
"""
import numpy as np

from .canvas import Canvas, hex_rgb, mix, rot, sd_circle, sd_rect

WHITE = np.ones(3, np.float32)


def outline_rgb(cfg):
    return hex_rgb(cfg["palette"]["outline"])


def colors(cfg, key):
    fill, shade = cfg["ui"]["colors"][key]
    return hex_rgb(fill), hex_rgb(shade)


def variant(cfg, name):
    return cfg["ui"]["variants"][name]


def _canvas(w, h, pad_x, pad_top, pad_bottom, ss):
    W, H = int(np.ceil(w + 2 * pad_x)), int(np.ceil(h + pad_top + pad_bottom))
    return Canvas(ss=ss, width=W, height=H, units=(-pad_x, W - pad_x, -pad_bottom, H - pad_bottom))


def _shape(x, y, w, h, r, circle, dy=0.0):
    """Kutu ya da daire SDF'i (dy: dikey kaydırma)."""
    if circle:
        rr = min(w, h) * 0.5
        return sd_circle(x, y, w * 0.5, h * 0.5 + dy, rr)
    return sd_rect(x, y, 0.0, w, dy, h + dy, min(r, w * 0.5, h * 0.5))


def box(cfg, w, h, color, v, circle=False, radius=None, gloss=True, ss=4):
    """Buton/panel/kart gövdesi. v: varyant sözlüğü. radius: px (verilmezse v.radius x yükseklik)."""
    ink = outline_rgb(cfg)
    fill, shade = colors(cfg, color) if isinstance(color, str) else color
    ow = v["outline"]
    lip = v["lip"] * min(h, 400)            # dev paneller dev kenar almasın
    drop = v["drop_shadow"] * min(h, 400)
    r = radius if radius is not None else v["radius"] * min(h, 260)
    pad = ow + 3
    cv = _canvas(w, h, pad, pad, pad + drop, ss)
    x, y = cv.x, cv.y

    fh = h - lip                             # yüz yüksekliği; yüz alt kenarın lip kadar üstünde
    face = _shape(x, y - lip, w, fh, r, circle)
    base = _shape(x, y, w, fh, r, circle)
    outer = np.minimum(face, base)

    if drop > 0:  # yumuşak alt gölge (kontur renginde)
        sh = _shape(x, y + drop, w, fh, r, circle)
        sh = np.minimum(sh, _shape(x, y - lip + drop, w, fh, r, circle))
        cv.paint(cv.cover(sh, soft=drop * 0.8) * 0.22, ink)

    cv.paint(cv.cover(outer), ink)
    body = cv.cover(outer + ow)
    cv.paint(body, shade)                    # 3B alt kenar (lip) gölge tonunda
    face_in = cv.cover(face + ow)
    if v["gradient"]:
        t = np.clip((y - lip) / max(fh, 1), 0, 1)[..., None]
        col = mix(fill, mix(fill, WHITE, 0.45), t)
        cv.paint(face_in, col)
    else:
        cv.paint(face_in, fill)

    band = v["shade_band"] * min(fh, 200)
    if band > 0:  # tek gölge tonu: yüzün alt hilali (meyvelerdeki gibi)
        up = _shape(x, y - lip - band, w, fh, r, circle)
        cv.paint(face_in * (1 - cv.cover(up + ow)), shade)

    if gloss and v["gloss"] == "strip":
        m = r * 0.55 if not circle else w * 0.22
        top = lip + fh - ow - fh * 0.08
        g = sd_rect(x, y, m, w - m, top - fh * 0.30, top, fh * 0.15)
        cv.paint(cv.cover(g, soft=1.5) * face_in * 0.45, WHITE)
    elif gloss and v["gloss"] == "dot":
        s = min(w, fh)
        cx0 = (w * 0.16 if circle else min(r * 0.75, w * 0.2)) + ow
        cy = lip + fh - ow - s * (0.20 if circle else 0.22)
        L, th = s * 0.20, s * 0.085
        a, b = rot(x, y, cx0, cy, 25 if circle else 0)
        pill = sd_rect(a, b, 0, L, -th / 2, th / 2, th / 2)
        dot = sd_circle(a, b, L + th * 1.3, 0, th * 0.5)
        cv.paint(cv.cover(np.minimum(pill, dot)) * face_in * 0.9, WHITE)

    return cv.to_image(), (pad, pad)


# ---------------- İkonlar (beyaz, kahverengi konturlu) ----------------

def _poly(x, y, pts):
    """Dışbükey çokgen (saat yönünün tersi sıralı köşeler) için yaklaşık SDF (keskin köşeli)."""
    pts = np.asarray(pts, np.float32)
    area = np.sum(pts[:, 0] * np.roll(pts[:, 1], -1) - np.roll(pts[:, 0], -1) * pts[:, 1])
    if area < 0:  # saat yönündeyse çevir
        pts = pts[::-1]
    d = None
    for a, b in zip(pts, np.roll(pts, -1, axis=0)):
        e = b - a
        n = np.array([e[1], -e[0]], np.float32) / max(np.hypot(*e), 1e-6)  # dış normal
        di = (x - a[0]) * n[0] + (y - a[1]) * n[1]
        d = di if d is None else np.maximum(d, di)
    return d


def _wedge(x, y, a1, a2):
    """a1 < a2 (derece) arasındaki açısal dilim (içi negatif)."""
    r1, r2 = np.deg2rad(a1), np.deg2rad(a2)
    s1 = -(np.cos(r1) * y - np.sin(r1) * x)
    s2 = -(np.sin(r2) * x - np.cos(r2) * y)
    return np.maximum(s1, s2)


def icon_sdf(name, x, y):
    """Birim ikon şekli; koordinatlar yaklaşık -0.7..0.7."""
    if name == "pause":
        return np.minimum(sd_rect(x, y, -0.42, -0.14, -0.48, 0.48, 0.1), sd_rect(x, y, 0.14, 0.42, -0.48, 0.48, 0.1))
    if name == "play":
        return _poly(x, y, [(-0.36, -0.52), (0.56, 0.0), (-0.36, 0.52)]) - 0.06
    if name == "close":
        a = sd_rect(*rot(x, y, 0, 0, 45), -0.56, 0.56, -0.14, 0.14, 0.14)
        b = sd_rect(*rot(x, y, 0, 0, -45), -0.56, 0.56, -0.14, 0.14, 0.14)
        return np.minimum(a, b)
    if name == "home":
        roof = _poly(x, y, [(-0.66, 0.02), (0.66, 0.02), (0.0, 0.62)]) - 0.04
        body = sd_rect(x, y, -0.44, 0.44, -0.56, 0.12, 0.08)
        door = sd_rect(x, y, -0.13, 0.13, -0.62, -0.14, 0.06)
        return np.maximum(np.minimum(roof, body), -door)
    if name == "restart":
        ring = np.abs(np.hypot(x, y) - 0.40) - 0.11
        ring = np.maximum(ring, -_wedge(x, y, 18, 75))
        th = np.deg2rad(18)
        c = np.array([np.cos(th), np.sin(th)]) * 0.40
        t = np.array([np.sin(th), -np.cos(th)])   # saat yönünde teğet
        n = np.array([np.cos(th), np.sin(th)])
        tip = c + t * 0.30
        p1, p2 = c + n * 0.27, c - n * 0.27
        head = _poly(x, y, [p1, p2, tip]) - 0.03
        return np.minimum(ring, head)
    if name == "gear":
        g = sd_circle(x, y, 0, 0, 0.42)
        for k in range(8):
            u, v = rot(x, y, 0, 0, k * 45)
            g = np.minimum(g, sd_rect(u, v, 0.25, 0.64, -0.13, 0.13, 0.05))
        return np.maximum(g, -sd_circle(x, y, 0, 0, 0.17))
    if name == "crown":
        base = sd_rect(x, y, -0.55, 0.55, -0.45, -0.12, 0.06)
        mid = _poly(x, y, [(-0.25, -0.2), (0.25, -0.2), (0.0, 0.45)])
        left = _poly(x, y, [(-0.62, -0.2), (-0.18, -0.2), (-0.58, 0.32)])
        right = _poly(x, y, [(0.18, -0.2), (0.62, -0.2), (0.58, 0.32)])
        balls = np.minimum(sd_circle(x, y, 0, 0.5, 0.09),
                           np.minimum(sd_circle(x, y, -0.6, 0.37, 0.08), sd_circle(x, y, 0.6, 0.37, 0.08)))
        return np.minimum(np.minimum(np.minimum(base, mid), np.minimum(left, right)) - 0.03, balls)
    raise KeyError(name)


def icon(cfg, name, size, outline_px=5.0, fill=None, ss=4):
    """Beyaz (ya da fill renkli) ikon + kahverengi kontur; size px kare."""
    cv = Canvas(size=size, ss=ss)            # koordinatlar -1..1
    unit = 2.0 / size
    d = icon_sdf(name, cv.x, cv.y)
    cv.paint(cv.cover(d - outline_px * unit), outline_rgb(cfg))
    cv.paint(cv.cover(d), WHITE if fill is None else fill)
    return cv.to_image()


# ---------------- Bileşik parçalar ----------------

def bar(cfg, w, h, frac, v, fill_color="green"):
    """İlerleme çubuğu: iz + dolgu (dolgu da aynı biçimde kutu)."""
    vv = dict(v, lip=0.0, drop_shadow=0.0, gloss="none" if v["gloss"] == "dot" else v["gloss"])
    back, (px, py) = box(cfg, w, h, "track", dict(vv, shade_band=0.0, gradient=False), radius=h / 2, gloss=False)
    fw = max(h, w * frac)
    if frac > 0:
        f, _ = box(cfg, fw, h, fill_color, vv, radius=h / 2)
        back.alpha_composite(f, (0, 0))
    return back, (px, py)


def ribbon(cfg, w, h, v, color="coral"):
    """Başlık kurdelesi: gövde + arkada çentikli iki kuyruk."""
    ink = outline_rgb(cfg)
    fill, shade = colors(cfg, color)
    ow = v["outline"]
    tail_w, drop = h * 0.55, h * 0.22
    pad = ow + 3
    cv = _canvas(w + 2 * tail_w, h, pad, pad, pad + drop, 4)
    x, y = cv.x - tail_w, cv.y
    tails = None
    for side in (-1, 1):
        x0 = -tail_w if side < 0 else w - tail_w * 0.2
        x1 = x0 + tail_w * 1.2
        t = sd_rect(x, y, x0, x1, -drop, h - drop, 0.0)
        nx = x0 if side < 0 else x1
        notch = _poly(x, y, [(nx, -drop), (nx + side * -h * 0.32, (h - 2 * drop) / 2), (nx, h - drop)]
                      if side > 0 else [(nx, h - drop), (nx + h * 0.32, (h - 2 * drop) / 2), (nx, -drop)])
        t = np.maximum(t, -notch)
        tails = t if tails is None else np.minimum(tails, t)
    cv.paint(cv.cover(tails), ink)
    cv.paint(cv.cover(tails + ow), shade)
    body = sd_rect(x, y, 0, w, 0, h, h * 0.18)
    cv.paint(cv.cover(body), ink)
    bi = cv.cover(body + ow)
    cv.paint(bi, mix(fill, WHITE, 0.25) if v["gradient"] else fill)
    if v["shade_band"] > 0 or v["gradient"]:
        up = sd_rect(x, y, 0, w, h * 0.2, h + h * 0.2, h * 0.18)
        cv.paint(bi * (1 - cv.cover(up + ow)), shade)
    return cv.to_image(), (pad + tail_w, pad)


def toggle(cfg, w, h, on, v):
    track, (px, py) = box(cfg, w, h, "green" if on else "grey", dict(v, lip=0.0, drop_shadow=0.0), radius=h / 2, gloss=False)
    k = h * 0.92
    knob, (kx, ky) = box(cfg, k, k, "card", v, circle=True)
    cx = w - k - (h - k) / 2 if on else (h - k) / 2
    track.alpha_composite(knob, (int(px + cx - kx), int(py + (h - k) / 2 - ky + v["lip"] * k * 0.5)))
    return track, (px, py)


def slider(cfg, w, h, t, v):
    tr, (px, py) = bar(cfg, w, h, t, v, "orange")
    k = h * 2.0
    knob, (kx, ky) = box(cfg, k, k, "card", v, circle=True)
    img = _pad_image(tr, int(k), int(k))
    cx = px + int(k) + w * t - k / 2
    img.alpha_composite(knob, (int(cx - kx), int(py + int(k) + h / 2 - k / 2 - ky)))
    return img, (px + int(k), py + int(k))


def _pad_image(img, pad_x, pad_y):
    from PIL import Image
    out = Image.new("RGBA", (img.width + 2 * pad_x, img.height + 2 * pad_y))
    out.alpha_composite(img, (pad_x, pad_y))
    return out
