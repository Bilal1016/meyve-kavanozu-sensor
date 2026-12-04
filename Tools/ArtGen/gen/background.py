"""Arka plan: yumuşak dikey gradyan + bulanık bokeh dairesi (Unity'de renklendirilir, paralaksla kayar)."""
import numpy as np
from PIL import Image

from .canvas import Canvas, gradient, hex_rgb, smoothstep


def bg_gradient(cfg):
    cols = [hex_rgb(c) for c in cfg["background"]["gradient"]]
    h = 256
    t = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    stops = [(i / (len(cols) - 1), c) for i, c in enumerate(cols)]
    rgb = gradient(np.repeat(t, 8, axis=1), stops)
    # Küçük titreşim (dithering): telefon ekranında gradyan bantlanmasın
    rng = np.random.default_rng(3)
    rgb = rgb + (rng.random(rgb.shape, np.float32) - 0.5) / 255.0
    arr = (np.clip(rgb, 0, 1) * 255 + 0.5).astype(np.uint8)
    img = Image.fromarray(np.dstack([arr, np.full(arr.shape[:2], 255, np.uint8)]), "RGBA")
    return img, {"ppu": 8, "border": [0, 0, 0, 0], "pivot": [0.5, 0.5]}


def bokeh(cfg):
    cv = Canvas(256, ss=2)
    r = np.hypot(cv.x, cv.y)
    a = smoothstep(1.0, 0.55, r) * 0.85 + smoothstep(0.98, 0.86, r) * smoothstep(0.70, 0.86, r) * 0.15
    cv.paint(a, np.ones(3, np.float32))
    return cv.to_image(), {"ppu": 256, "border": [0, 0, 0, 0], "pivot": [0.5, 0.5]}


ALL = {"BgGradient": bg_gradient, "Bokeh": bokeh}
