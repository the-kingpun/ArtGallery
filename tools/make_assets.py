"""Draws the wood texture and the build menu icons.

Usage: python3 make_assets.py <output folder> [folder for the Thunderstore icon]. Needs Pillow and NumPy.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

out = sys.argv[1]


def waves(rng, height, width, layers):
    """Smooth noise that repeats at the edges. Each layer is (waves across, waves along, strength)."""
    y, x = np.mgrid[0:height, 0:width]
    total = np.zeros((height, width))
    for across, along, strength in layers:
        for _ in range(4):
            a, b = rng.integers(1, across + 1), rng.integers(-along, along + 1)
            total += strength * np.sin(2 * np.pi * (a * x / width + b * y / height) + rng.uniform(0, 6.3))
    return total


def pine(size=512):
    """Pale pine. The grain runs up, along V."""
    rng = np.random.default_rng(6)
    bend = waves(rng, size, size, [(2, 2, 0.35)])
    x = np.arange(size)[None, :] / size
    rings = 0.5 + 0.5 * np.sin(2 * np.pi * 26 * x + 1.3 * bend)
    fibre = waves(rng, size, size, [(90, 2, 0.12), (200, 3, 0.10)])
    shade = np.clip(0.42 * rings ** 3 + 0.25 * fibre + 0.2, 0, 1)[..., None]
    light, dark = np.array([238, 214, 170.0]), np.array([206, 168, 114.0])
    return Image.fromarray((light + (dark - light) * shade).astype("uint8"))


def icon(width, height, frame):
    scale, n = 4, 128
    im = Image.new("RGBA", (n * scale, n * scale), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    x0, y0, x1, y1 = [v * scale for v in ((n - width) / 2, (n - height) / 2, (n + width) / 2, (n + height) / 2)]
    b = frame * scale
    if frame:
        d.rectangle([x0, y0, x1, y1], fill=(168, 128, 78, 255))
        d.rectangle([x0 + 6, y0 + 6, x1 - 6, y1 - 6], fill=(232, 204, 156, 255))
        for x, y, ix, iy in ((x0, y0, 1, 1), (x1, y0, -1, 1), (x0, y1, 1, -1), (x1, y1, -1, -1)):
            d.line([x, y, x + ix * b, y + iy * b], fill=(168, 128, 78, 255), width=5)
        d.rectangle([x0 + b - 5, y0 + b - 5, x1 - b + 5, y1 - b + 5], fill=(140, 102, 58, 255))
    # A small landscape, so it reads as a picture
    p = Image.new("RGBA", (int(x1 - x0 - 2 * b), int(y1 - y0 - 2 * b)), (150, 190, 214, 255))
    q = ImageDraw.Draw(p)
    w, h = p.size
    q.ellipse([w * .62, h * .12, w * .62 + w * .2, h * .12 + w * .2], fill=(250, 226, 150, 255))
    q.polygon([(0, h * .75), (w * .35, h * .35), (w * .7, h * .8), (w, h * .55), (w, h), (0, h)], fill=(92, 120, 112, 255))
    q.polygon([(0, h * .85), (w * .5, h * .7), (w, h * .88), (w, h), (0, h)], fill=(66, 92, 60, 255))
    im.paste(p, (int(x0 + b), int(y0 + b)))
    return im.resize((n, n), Image.LANCZOS)


pine().save(os.path.join(out, "pine.png"))
icon(88, 120, 13).save(os.path.join(out, "piece_pine.png"))
icon(104, 104, 0).save(os.path.join(out, "piece_panel.png"))

if len(sys.argv) > 2:
    icon(88, 120, 13).resize((256, 256), Image.LANCZOS).save(os.path.join(sys.argv[2], "icon.png"))
