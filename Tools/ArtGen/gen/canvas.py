"""Çizim çekirdeği: NumPy ile işaretli mesafe alanları (SDF) ve katman birleştirme.

Koordinatlar normalize: tuval [-1, 1] x [-1, 1], y yukarı. Görüntü `supersample` kat
büyük çizilir, sonra ön-çarpımlı (premultiplied) renkle kutu filtresiyle küçültülür.
"""
import numpy as np
from PIL import Image


def hex_rgb(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)], np.float32)


def mix(a, b, t):
    return a + (b - a) * t


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def gradient(t, stops):
    """t (dizi) -> renk; stops = [(konum, rgb), ...] artan sırada."""
    t = np.clip(t, 0.0, 1.0)[..., None]
    out = np.broadcast_to(stops[0][1], t.shape[:-1] + (3,)).astype(np.float32).copy()
    for (p0, c0), (p1, c1) in zip(stops, stops[1:]):
        k = np.clip((t - p0) / max(p1 - p0, 1e-6), 0.0, 1.0)
        seg = (t >= p0)
        out = np.where(seg, c0 + (c1 - c0) * k, out)
    return out


class Canvas:
    def __init__(self, size=None, ss=4, width=None, height=None, units=None):
        """size: kare tuval (koordinatlar -1..1).
        units=(x0, x1, y0, y1): width x height px tuval, koordinatlar dünya birimi (y yukarı)."""
        self.ss = ss
        self.w = width or size
        self.h = height or size
        W, H = self.w * ss, self.h * ss
        if units is None:
            a = W / H
            units = (-a, a, -1.0, 1.0)
        x0, x1, y0, y1 = units
        xs = x0 + (np.arange(W, dtype=np.float32) + 0.5) / W * (x1 - x0)
        ys = y1 - (np.arange(H, dtype=np.float32) + 0.5) / H * (y1 - y0)
        self.x = np.broadcast_to(xs[None, :], (H, W))
        self.y = np.broadcast_to(ys[:, None], (H, W))
        self.px = (y1 - y0) / H                 # bir süper örnek pikselin boyu (koordinat biriminde)
        self.p = np.zeros((H, W, 3), np.float32)  # ön-çarpımlı renk
        self.a = np.zeros((H, W), np.float32)

    @classmethod
    def in_units(cls, x0, x1, y0, y1, ppu, ss=4):
        """Dünya birimiyle tuval: ppu = Unity Pixels Per Unit."""
        w = int(round((x1 - x0) * ppu))
        h = int(round((y1 - y0) * ppu))
        return cls(ss=ss, width=w, height=h, units=(x0, x0 + w / ppu, y0, y0 + h / ppu))

    # SDF -> kapsama (kenarda ~1 piksel yumuşatma)
    def cover(self, sdf, soft=0.0):
        """soft > 0: kenar o genişlikte yumuşar (parlama, gölge)."""
        return np.clip(0.5 - sdf / (self.px + soft), 0.0, 1.0)

    def paint(self, alpha, color):
        """'Over' birleştirme. color: (3,) ya da (H, W, 3)."""
        alpha = np.clip(alpha, 0.0, 1.0).astype(np.float32)
        col = np.asarray(color, np.float32)
        a3 = alpha[..., None]
        self.p = col * a3 + self.p * (1.0 - a3)
        self.a = alpha + self.a * (1.0 - alpha)

    def to_image(self):
        s = self.ss
        H, W = self.h, self.w
        p = self.p.reshape(H, s, W, s, 3).mean(axis=(1, 3))
        a = self.a.reshape(H, s, W, s).mean(axis=(1, 3))
        rgb = np.where(a[..., None] > 1e-6, p / np.maximum(a[..., None], 1e-6), 0.0)
        arr = np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)])
        return Image.fromarray((arr * 255.0 + 0.5).astype(np.uint8), "RGBA")


# ---------------- SDF şekilleri ----------------

def rot(x, y, cx, cy, ang_deg):
    a = np.deg2rad(ang_deg)
    dx, dy = x - cx, y - cy
    c, s = np.cos(a), np.sin(a)
    return dx * c + dy * s, -dx * s + dy * c


def sd_circle(x, y, cx, cy, r):
    return np.hypot(x - cx, y - cy) - r


def sd_rect(x, y, x0, x1, y0, y1, r=0.0):
    """Köşeleri r yarıçaplı dikdörtgen (x0..x1, y0..y1)."""
    cx, cy = (x0 + x1) * 0.5, (y0 + y1) * 0.5
    hw, hh = (x1 - x0) * 0.5 - r, (y1 - y0) * 0.5 - r
    qx = np.abs(x - cx) - hw
    qy = np.abs(y - cy) - hh
    out = np.hypot(np.maximum(qx, 0), np.maximum(qy, 0))
    return out + np.minimum(np.maximum(qx, qy), 0) - r


def sd_ellipse(x, y, cx, cy, rx, ry, ang=0.0):
    u, v = rot(x, y, cx, cy, ang)
    k = np.hypot(u / rx, v / ry)
    return (k - 1.0) * min(rx, ry)


def sd_leaf(x, y, cx, cy, length, width, ang):
    """Mercek (iki çember kesişimi) biçimli yaprak; uzun ekseni ang yönünde."""
    u, v = rot(x, y, cx, cy, ang)
    h, w = length * 0.5, width * 0.5
    R = (h * h + w * w) / (2.0 * w)
    d1 = np.hypot(u, v + (R - w)) - R
    d2 = np.hypot(u, v - (R - w)) - R
    return np.maximum(d1, d2)


def bezier(p0, p1, p2, n=24):
    t = np.linspace(0, 1, n)[:, None]
    p0, p1, p2 = map(lambda p: np.asarray(p, np.float32), (p0, p1, p2))
    return (1 - t) ** 2 * p0 + 2 * (1 - t) * t * p1 + t ** 2 * p2


def sd_polyline(x, y, pts, width):
    """Kalınlığı width olan yuvarlak uçlu çizgi."""
    best = None
    # Hız için yalnızca çizginin çevresindeki kutuda hesapla.
    pad = width + 0.05
    xmin, ymin = pts.min(axis=0) - pad
    xmax, ymax = pts.max(axis=0) + pad
    cols = np.where((x[0] >= xmin) & (x[0] <= xmax))[0]
    rows = np.where((y[:, 0] >= ymin) & (y[:, 0] <= ymax))[0]
    out = np.full(x.shape, 10.0, np.float32)
    if len(cols) == 0 or len(rows) == 0:
        return out
    r0, r1, c0, c1 = rows[0], rows[-1] + 1, cols[0], cols[-1] + 1
    xs, ys = x[r0:r1, c0:c1], y[r0:r1, c0:c1]
    for a, b in zip(pts[:-1], pts[1:]):
        ab = b - a
        L2 = float(ab @ ab) or 1e-9
        t = np.clip(((xs - a[0]) * ab[0] + (ys - a[1]) * ab[1]) / L2, 0, 1)
        d = np.hypot(xs - (a[0] + ab[0] * t), ys - (a[1] + ab[1] * t))
        best = d if best is None else np.minimum(best, d)
    out[r0:r1, c0:c1] = best - width * 0.5
    return out


def hash2(ix, iy, seed=0):
    """Hücre koordinatından tekrarlanabilir 0..1 rastgele sayı (iki adet)."""
    n = (ix.astype(np.int64) * 374761393 + iy.astype(np.int64) * 668265263 + seed * 2147483647) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    a = (n & 0xFFFF) / 65535.0
    b = ((n >> 16) & 0xFFFF) / 65535.0
    return a.astype(np.float32), b.astype(np.float32)


def dots(x, y, cell, radius, seed=0, jitter=0.8):
    """Hücre başına bir rastgele nokta; noktaya mesafe SDF'i (gözenek, çekirdek vb.)."""
    gx, gy = x / cell, y / cell
    ix, iy = np.floor(gx), np.floor(gy)
    best = np.full(x.shape, 10.0, np.float32)
    for ox in (-1, 0, 1):
        for oy in (-1, 0, 1):
            cx, cy = ix + ox, iy + oy
            ja, jb = hash2(cx, cy, seed)
            px = cx + 0.5 + (ja - 0.5) * jitter
            py = cy + 0.5 + (jb - 0.5) * jitter
            best = np.minimum(best, np.hypot(gx - px, gy - py))
    return best * cell - radius


def voronoi_edges(x, y, cell, seed=0, jitter=0.9):
    """Hücre kenarlarına yakınlık (F2 - F1, normalize birimde). Kavun ağı için."""
    gx, gy = x / cell, y / cell
    ix, iy = np.floor(gx), np.floor(gy)
    f1 = np.full(x.shape, 10.0, np.float32)
    f2 = np.full(x.shape, 10.0, np.float32)
    for ox in (-1, 0, 1):
        for oy in (-1, 0, 1):
            cx, cy = ix + ox, iy + oy
            ja, jb = hash2(cx, cy, seed)
            d = np.hypot(gx - (cx + 0.5 + (ja - 0.5) * jitter), gy - (cy + 0.5 + (jb - 0.5) * jitter))
            f2 = np.where(d < f1, f1, np.minimum(f2, d))
            f1 = np.minimum(f1, d)
    return (f2 - f1) * cell
