"""Göz nakli: bir meyvenin gözünü (ör. armut: kalın halka + beyaz + göz bebeği + parıltı) tasarımını
değiştirmeden kopyalayıp başka bir meyvenin göz noktalarının üstüne, ölçekleyerek yerleştirir.
"""
import numpy as np
from PIL import Image

OUTLINE = np.array([78, 50, 38], np.float32) / 255.0


def _arr(img):
    return np.asarray(img.convert("RGBA")).astype(np.float32) / 255.0


def _is_eye_pixel(px):
    """Göz parçası mı: koyu halka/bebek ya da beyaz."""
    rgb, a = px[:3], px[3]
    if a < 0.5:
        return False
    luma = float(rgb @ np.array([0.299, 0.587, 0.114]))
    return luma < 0.32 or luma > 0.85   # koyu halka/bebek ya da beyaz; gövde rengi arada


def ring_circle(img, approx):
    """Göz halkasının dış çemberi: yaklaşık merkezden 4 yöne gözün bittiği yeri bul → merkez + yarıçap."""
    a = _arr(img)
    cx, cy = approx

    def reach(dx, dy):
        # Göz içinde yumuşatılmış ara renkli pikseller olabilir: gözün bittiği yer, ardışık
        # birkaç pikselin göz dışı (gövde rengi) olduğu ilk nokta.
        last, r = 0.0, 0.0
        while r < 80:
            x, y = int(round(cx + dx * r)), int(round(cy + dy * r))
            if _is_eye_pixel(a[y, x]):
                last = r
            elif r > 10 and r - last > 2.5:
                break
            r += 0.25
        return last + 0.5

    l, rr, u, d = reach(-1, 0), reach(1, 0), reach(0, -1), reach(0, 1)
    center = (cx + (rr - l) / 2, cy + (d - u) / 2)
    radius = (l + rr + u + d) / 4
    return center, radius


def transplant(target, source, src_eyes, dst_eyes, scale):
    """source'taki gözleri (src_eyes yaklaşık merkezleri) target'ın dst_eyes merkezlerine scale ile koyar."""
    out = target.convert("RGBA").copy()
    src = source.convert("RGBA")
    for (sx, sy), (tx, ty) in zip(src_eyes, dst_eyes):
        (scx, scy), sr = ring_circle(src, (sx, sy))
        tr = sr * scale                       # hedefteki göz yarıçapı (px)
        half = int(np.ceil(tr + 3))
        size = 2 * half
        # Hedef yamadaki (i, j) pikseli kaynakta: merkez + (i - half + 0.5) / scale
        inv = 1.0 / scale
        x0 = scx - half * inv
        y0 = scy - half * inv
        patch = src.transform((size, size), Image.AFFINE, (inv, 0, x0, 0, inv, y0), resample=Image.BICUBIC)
        # Yalnızca göz çemberi: yumuşak kenarlı daire maskesi (çevredeki armut gövdesi gelmesin)
        yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) + 0.5
        dist = np.hypot(xx - half, yy - half)
        mask = np.clip(tr + 0.5 - dist, 0.0, 1.0)
        p = np.asarray(patch).astype(np.float32)
        p[..., 3] *= mask
        patch = Image.fromarray(p.astype(np.uint8), "RGBA")
        out.alpha_composite(patch, (int(round(tx)) - half, int(round(ty)) - half))
    return out
