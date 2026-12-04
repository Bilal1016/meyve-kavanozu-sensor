"""Kavanoz, kapak, kırmızı çizgi ve cam parlaması (9-slice sprite'lar).

Her görsel küçük bir "çekirdek" olarak çizilir; Unity'de SpriteRenderer Sliced/Tiled moduyla
GameConfig ölçülerine gerilir. Kenar (border) payları slices.json ile Unity'ye bildirilir.
Koordinatlar dünya birimi; kavanoz iç alanının sol alt köşesi (0, 0).
"""
import numpy as np

from .canvas import Canvas, hex_rgb, sd_ellipse, sd_rect, smoothstep

WHITE = np.ones(3, np.float32)
M = 0.03  # kenar payı (kontur yumuşatması tuvalden taşmasın)


def _pal(cfg):
    return {k: hex_rgb(v) for k, v in cfg["palette"].items()}


def _slice(img, ppu, border_units, pivot=(0.5, 0.5)):
    """border_units = (sol, alt, sağ, üst) birim → Unity border (px)."""
    return img, {"ppu": ppu, "border": [int(round(b * ppu)) for b in border_units], "pivot": list(pivot)}


def jar_front(cfg):
    """Duvarlar + taban + ağız halkası. İç alan şeffaf (meyveler görünür)."""
    j, p = cfg["jar"], _pal(cfg)
    ppu, t, ow = j["ppu"], j["wall_thickness"], j["outline"]
    o, rb, ra = j["rim_overhang"], j["rim_below"], j["rim_above"]
    c, hc = 0.10, 0.32                      # çekirdek iç genişlik / yükseklik (gerilen bölge)
    x0, x1 = -(t + o + M), c + t + o + M
    y0, y1 = -(t + M), hc + ra + M
    cv = Canvas.in_units(x0, x1, y0, y1, ppu, cfg["output"]["supersample"])
    x, y = cv.x, cv.y

    # Duvarlar ağız seviyesinde (hc) biter; üst köşeler yuvarlatılmaz.
    outer = np.maximum(sd_rect(x, y, -t, c + t, -t, hc + 1.0, j["corner_radius"]), y - hc)
    inner = sd_rect(x, y, 0.0, c, 0.0, 50.0, 0.0)
    wall = np.maximum(outer, -inner)
    ga = j["glass_alpha"]
    body = cv.cover(wall + ow)
    # Kontur yalnızca kenar bandı: yarı saydam cam konturun üstüne binip grileşmesin.
    cv.paint(np.clip(cv.cover(wall) - body, 0, 1), p["outline"])
    cv.paint(body * ga, p["glass"])
    # Tek gölge tonu: sağ duvarın ve tabanın dış yarısı
    shade = ((x > c + t * 0.45) | (y < -t * 0.5)).astype(np.float32)
    cv.paint(body * shade * ga, p["glass_shade"])
    # Sol duvarda dikey parlama çizgisi (alt köşeye kadar)
    hw = j["highlight_width"]
    hl = sd_rect(x, y, -t * 0.62 - hw / 2, -t * 0.62 + hw / 2, -t * 0.35, 50.0, hw / 2)
    cv.paint(cv.cover(hl) * body * 0.9, p["glass_light"])

    # Ağız halkası
    rim = sd_rect(x, y, -t - o, c + t + o, hc - rb, hc + ra, 0.10)
    cv.paint(cv.cover(rim), p["outline"])
    rim_in = cv.cover(rim + ow)
    cv.paint(rim_in * 0.95, p["glass"])
    cv.paint(rim_in * (y < hc - rb + (rb + ra) * 0.42) * 0.95, p["glass_shade"])
    line = sd_rect(x, y, -t - o + 0.16, c + t + o - 0.16, hc + ra - 0.12, hc + ra - 0.07, 0.025)
    cv.paint(cv.cover(line) * 0.9, p["glass_light"])

    border = (t + o + M, t + M + 0.05, t + o + M, ra + rb + M + 0.04)
    img, meta = _slice(cv.to_image(), ppu, border)
    # Jar.Build için: iç kutudan dışarı taşan paylar
    meta["pad"] = {"left": t + o + M, "right": t + o + M, "bottom": t + M, "top": ra + M}
    meta["wall_thickness"] = t
    return img, meta


def jar_shine(cfg):
    """İç alanda meyvelerin önünde duran iki ince parlama şeridi (dikey gerilir)."""
    ppu = cfg["jar"]["ppu"]
    cv = Canvas.in_units(0.0, 0.30, 0.0, 0.60, ppu, cfg["output"]["supersample"])
    x, y = cv.x, cv.y
    a = sd_rect(x, y, 0.03, 0.14, 0.03, 0.57, 0.055)
    b = sd_rect(x, y, 0.19, 0.24, 0.10, 0.50, 0.025)
    cv.paint(cv.cover(np.minimum(a, b)), WHITE)
    return _slice(cv.to_image(), ppu, (0, 0.16, 0, 0.16))


def jar_shadow(cfg):
    """Kavanozun altında yumuşak elips gölge."""
    p = _pal(cfg)
    cv = Canvas(ss=2, width=256, height=64, units=(-1.0, 1.0, -0.25, 0.25))
    d = sd_ellipse(cv.x, cv.y, 0, 0, 0.98, 0.22)
    cv.paint(smoothstep(0.0, -0.18, d) * 0.55, p["shadow"])
    img = cv.to_image()
    return img, {"ppu": 128, "border": [0, 0, 0, 0], "pivot": [0.5, 0.5]}


def lid_cap(cfg):
    """Kapak (yatay gerilir): tombul, yuvarlak köşeli, alt yarısı gölge tonunda."""
    l, j, p = cfg["lid"], cfg["jar"], _pal(cfg)
    ppu, ow = j["ppu"], j["outline"]
    w, h, r = 0.90, l["height"], l["corner_radius"]
    cv = Canvas.in_units(0.0, w, 0.0, h, ppu, cfg["output"]["supersample"])
    x, y = cv.x, cv.y
    cap = sd_rect(x, y, M, w - M, M, h - M, r)
    cv.paint(cv.cover(cap), p["outline"])
    fill = cv.cover(cap + ow)
    cv.paint(fill, p["lid"])
    cv.paint(fill * (y < h * 0.40), p["lid_shade"])
    # Ayırıcı çizgi + üst parlama
    sep = np.abs(y - h * 0.40) - ow * 0.35
    cv.paint(cv.cover(sep) * fill, p["outline"])
    hl = sd_rect(x, y, 0.14, w - 0.14, h * 0.66, h * 0.66 + 0.06, 0.03)
    cv.paint(cv.cover(hl) * 0.85, WHITE)
    return _slice(cv.to_image(), ppu, (0.32, 0, 0.32, 0))


def lid_side(cfg):
    """Kapak açıkken ağızdan kapağa uzanan cam duvar parçası (dikey gerilir)."""
    j, p = cfg["jar"], _pal(cfg)
    ppu, t, ow = j["ppu"], j["wall_thickness"], j["outline"]
    cv = Canvas.in_units(-M, t + M, 0.0, 0.30, ppu, cfg["output"]["supersample"])
    x, y = cv.x, cv.y
    strip = sd_rect(x, y, 0.0, t, -1.0, 2.0, 0.0)
    body = cv.cover(strip + ow)
    cv.paint(np.clip(cv.cover(strip) - body, 0, 1), p["outline"])
    cv.paint(body * j["glass_alpha"], p["glass"])
    hw = j["highlight_width"]
    hl = np.abs(x - t * 0.38) - hw / 2
    cv.paint(cv.cover(hl) * body * 0.9, p["glass_light"])
    return _slice(cv.to_image(), ppu, (0, 0.05, 0, 0.05))


def danger_line(cfg):
    """Kırmızı çizginin tek karosu (Tiled modda yan yana dizilir)."""
    d, p, ppu = cfg["danger_line"], _pal(cfg), cfg["jar"]["ppu"]
    tile, dash, h = d["tile"], d["dash"], d["height"]
    cv = Canvas.in_units(0.0, tile, 0.0, h, ppu, cfg["output"]["supersample"])
    x, y = cv.x, cv.y
    x0 = (tile - dash) / 2
    seg = sd_rect(x, y, x0, x0 + dash, 0.015, h - 0.015, (h - 0.03) / 2)
    cv.paint(cv.cover(seg), p["danger_dark"])
    cv.paint(cv.cover(seg + 0.022), p["danger"])
    hl = sd_rect(x, y, x0 + 0.05, x0 + dash - 0.05, h * 0.58, h * 0.58 + 0.022, 0.011)
    cv.paint(cv.cover(hl) * 0.7, WHITE)
    return _slice(cv.to_image(), ppu, (0, 0, 0, 0))


ALL = {
    "JarFront": jar_front,
    "JarShine": jar_shine,
    "JarShadow": jar_shadow,
    "LidCap": lid_cap,
    "LidSide": lid_side,
    "DangerLine": danger_line,
}
