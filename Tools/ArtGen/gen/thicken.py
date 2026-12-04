"""Mevcut meyve görsellerinin çizgilerini kalınlaştırma (tasarımı değiştirmeden).

Küçük meyveler oyunda 52-104 px'e küçülünce 512 px'teki ~12 px kontur 1-2 piksele iniyor.
Bu filtre koyu kahverengi çizgileri (dış kontur + göz, ağız, yaprak damarı gibi iç çizgiler)
yumuşak bir genişletmeyle kalınlaştırır:
  1) 4 kat büyüt (pürüzsüz kenar),
  2) kontur rengine yakın pikselleri maske yap,
  3) maskeyi Gauss bulanıklığı + eşikle genişlet (yuvarlak uçlu, kesirli kalınlık),
  4) yalnızca görselin kendi alanı içinde boya (dış sınır, dolayısıyla collider uyumu değişmez),
  5) beyaz/açık pikseller korunur (göz akı, parıltı, parlama kaybolmaz),
  6) eski boyuta küçült.
"""
import numpy as np
from PIL import Image, ImageFilter

UP = 4


def _smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def _grow(mask, d):
    """Maskeyi her yana ~d piksel genişlet (bulanıklık + eşik; adım kenarında eşik 0.15 ≈ 1.04 sigma)."""
    if d <= 0:
        return mask
    sigma = max(0.5, d / 1.04)
    b = np.asarray(Image.fromarray((mask * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(sigma)),
                   np.float32) / 255.0
    # Dar eşik penceresi: büyük sigmada da kenar keskin kalsın (bulanık hale oluşmasın).
    return np.maximum(mask, _smoothstep(0.13, 0.17, b))


def body_radius(a):
    """Gövde konturu yarıçapı (px): merkezden ışınlar, üstteki sap/yaprak bölgesi (dikeyin ±55°'si)
    atlanır, medyan alınır. Unity'deki FruitArtInstaller.MeasureBodyRadius ile aynı yöntem."""
    h, w = a.shape
    cx, cy = w / 2, h / 2
    rs = []
    for deg in range(0, 360, 3):
        if abs((deg - 90 + 180) % 360 - 180) < 55:
            continue
        t = np.deg2rad(deg)
        r = np.arange(0, w / 2, 0.5)
        x = (cx + r * np.cos(t)).astype(int)
        y = (cy - r * np.sin(t)).astype(int)
        ok = a[np.clip(y, 0, h - 1), np.clip(x, 0, w - 1)] > 0.5
        rs.append(r[np.where(ok)[0].max()] if ok.any() else 0)
    return float(np.median(rs))


def thicken(img, add_px, inner_ratio=0.4, outline_rgb=(78, 50, 38), tol=0.20, protect_luma=0.80):
    """add_px: dış kontura eklenecek kalınlık (512 px görsel ölçeğinde).
    İç çizgiler (göz, ağız, damar) add_px * inner_ratio kadar kalınlaşır: yüz detayları birbirine karışmasın."""
    if add_px <= 0:
        return img.copy()
    img = img.convert("RGBA")
    # Görsel kenara değiyorsa (ör. kirazın yaprağı) dışa büyüyen kontur kesilmesin diye saydam pay ekle.
    # Unity gövde yarıçapını görselden yeniden ölçtüğü için oyundaki boyut değişmez.
    al = np.asarray(img)[..., 3]
    if max(al[:2].max(), al[-2:].max(), al[:, :2].max(), al[:, -2:].max()) > 0:
        pad = 16
        padded = Image.new("RGBA", (img.width + 2 * pad, img.height + 2 * pad), (0, 0, 0, 0))
        padded.paste(img, (pad, pad))
        img = padded
    w, h = img.size
    big = img.convert("RGBA").resize((w * UP, h * UP), Image.LANCZOS)
    arr = np.asarray(big).astype(np.float32) / 255.0
    rgb, a = arr[..., :3], arr[..., 3]
    ol = np.array(outline_rgb, np.float32) / 255.0

    dist = np.linalg.norm(rgb - ol, axis=-1)
    line = np.clip(1.0 - dist / tol, 0.0, 1.0) * a

    # Dış kontur = görselin kenarına yakın çizgi pikselleri. Kenar bölgesi: saydamlığın ~20 px içi.
    outside = 1.0 - a
    near = np.asarray(Image.fromarray((outside * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(6 * UP)),
                      np.float32) / 255.0
    edge = _smoothstep(0.02, 0.08, near)
    # Sap/yaprak bölgesi: üst bölge (dikeyin ±55°'si). Gövde çemberi (rb) Unity ile aynı ölçülür.
    H, W = a.shape
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    dx, dy = xx - W / 2, (H / 2) - yy
    r = np.hypot(dx, dy)
    ang = np.degrees(np.arctan2(dy, dx))
    top = _smoothstep(60.0, 50.0, np.abs(ang - 90.0))
    rb = body_radius(a)
    outside_body = _smoothstep(rb * 1.01, rb * 1.04, r)   # gövde çemberinin tamamen dışı

    # Gövde konturu (çemberin içinde kalan kenar çizgisi) içe doğru tam miktar büyür.
    outer = line * edge * (1.0 - top * outside_body)
    # Çemberin dışındaki sap/yaprak konturu
    app_edge = line * edge * top * outside_body
    inner = line - outer - app_edge
    grown = np.maximum(_grow(outer, add_px * UP), _grow(inner + app_edge, add_px * inner_ratio * 0.5 * UP))

    # Korunanlar: beyazlar (göz akı, parıltı) ve üst bölgedeki açık yeşil yaprak/sap dolgusu
    # (yaprağın içi kontura boğulmasın; elmanın koyu yeşil gövdesi bu eşiğin altında kalır).
    luma = rgb @ np.array([0.299, 0.587, 0.114], np.float32)
    protect = _smoothstep(protect_luma - 0.06, protect_luma, luma)
    R, G, B = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    leafy = ((G > R * 1.15) & (G > B * 1.25) & (luma > 0.48)).astype(np.float32)
    protect = np.maximum(protect, leafy * top * _smoothstep(rb * 0.75, rb * 0.85, r))
    k = (grown * (1.0 - protect))[..., None]
    rgb = rgb * (1.0 - k) + ol * k

    # Çemberin dışındaki sap/yaprak konturu DIŞA doğru büyür (yalnızca saydam alana): gövdeyle aynı
    # kalınlığa gelir, yaprağın/sapın içi yenmez. Bu bölge collider dışında; fizik etkilenmez.
    out_k = _grow(app_edge, add_px * 0.85 * UP) * (1.0 - a)  # kaynak zaten çember dışı; sonucu yumuşak maskelemek bulanıklaştırır
    new_a = a + out_k
    rgb = (rgb * a[..., None] + ol * out_k[..., None]) / np.maximum(new_a, 1e-6)[..., None]
    a = np.clip(new_a, 0.0, 1.0)

    out = np.dstack([rgb, a])
    big2 = Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")
    return big2.resize((w, h), Image.LANCZOS)
