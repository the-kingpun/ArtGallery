"""Draws the wood texture and the icon of the frameless picture.

The icons of the frames are renders, see tools/preview.

Usage: python3 make_assets.py <output folder>. Needs Pillow and NumPy.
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
icon(104, 104, 0).save(os.path.join(out, "piece_panel.png"))


def weathered(width=256, height=1024):
    """An old board, 25 cm wide and 1 m long: grey and brown streaks, cracks and two knots."""
    rng = np.random.default_rng(7)
    y, x = np.mgrid[0:height, 0:width]
    bend = waves(rng, height, width, [(1, 2, 0.35)])
    knots = np.zeros((height, width))
    for ky, kx in ((250, 70), (760, 180)):
        d = np.hypot((x - kx) / 9, (y - ky) / 13)
        knots += np.exp(-d ** 2 / 2)
        bend += 1.6 * np.sign(x - kx) * np.exp(-((x - kx) / 40) ** 2 - ((y - ky) / 60) ** 2)
    rings = 0.5 + 0.5 * np.sin(2 * np.pi * 15 * x / width + 1.1 * bend)
    fibre = waves(rng, height, width, [(60, 3, 0.13), (120, 5, 0.12)])
    grey = np.clip(0.5 + waves(rng, height, width, [(3, 3, 0.17), (9, 2, 0.09)]), 0, 1)[..., None]
    base = np.array([164, 122, 78.0]) * (1 - grey) + np.array([134, 126, 118.0]) * grey
    shade = 0.95 - 0.2 * rings ** 2 + 0.3 * fibre
    cracks = np.sin(2 * np.pi * 9 * x / width + 0.9 * bend) > 0.99
    cracks &= waves(rng, height, width, [(4, 5, 0.3)]) > 0.35
    shade = np.where(cracks, shade * 0.45, shade)[..., None]
    k = np.clip(knots, 0, 1)[..., None]
    colour = base * shade * (1 - k) + np.array([112, 66, 34.0]) * k
    return Image.fromarray(np.clip(colour, 0, 255).astype("uint8"))


def dark(size=256):
    rng = np.random.default_rng(5)
    fibre = waves(rng, size, size, [(30, 2, 0.2), (80, 3, 0.2)])[..., None]
    return Image.fromarray(np.clip(np.array([58, 38, 28.0]) * (1 + 0.28 * fibre), 0, 255).astype("uint8"))


def paint(seed, stops, spots, width=128, height=256):
    """Colors from the lowest parts (left) to the highest (right), with a little wear along the other way."""
    rng = np.random.default_rng(seed)
    at = np.linspace(0, 1, width)[None, :] + 0.05 * waves(rng, height, width, [(3, 9, 0.4), (6, 25, 0.35)])
    # The far ends stay clean, because the texture repeats there.
    at = np.clip(at, 0, 1)
    p = [s[0] for s in stops]
    colour = np.stack([np.interp(at, p, [s[1][c] for s in stops]) for c in range(3)], -1)
    colour *= 1 + spots * waves(rng, height, width, [(8, 40, 0.3), (14, 80, 0.3)])[..., None]
    return Image.fromarray(np.clip(colour, 0, 255).astype("uint8"))


def card(size=256):
    """Brown cardboard, a little rough."""
    rng = np.random.default_rng(8)
    fibre = waves(rng, size, size, [(20, 60, 0.12), (70, 90, 0.12)]) + rng.normal(0, 0.35, (size, size))
    return Image.fromarray(np.clip(np.array([150, 106, 66.0]) * (1 + 0.07 * fibre[..., None]), 0, 255).astype("uint8"))


honey = np.asarray(pine()).astype(float) * np.array([0.88, 0.74, 0.55])
Image.fromarray(honey.astype("uint8")).save(os.path.join(out, "honey.png"))
weathered().save(os.path.join(out, "weathered.png"))
dark().save(os.path.join(out, "dark.png"))
card().save(os.path.join(out, "card.png"))
paint(1, [(0, (66, 34, 10)), (.25, (122, 72, 22)), (.5, (190, 132, 50)), (.8, (232, 184, 92)), (1, (255, 226, 150))], .07).save(os.path.join(out, "gold.png"))
paint(2, [(0, (44, 24, 14)), (.25, (84, 46, 24)), (.5, (140, 86, 36)), (.8, (190, 130, 52)), (1, (222, 168, 82))], .09).save(os.path.join(out, "bronze.png"))
paint(3, [(0, (10, 11, 16)), (.3, (30, 34, 46)), (.42, (52, 46, 40)), (.65, (134, 100, 50)), (1, (214, 172, 100))], .08).save(os.path.join(out, "navy.png"))
paint(4, [(0, (9, 9, 10)), (.2, (22, 21, 21)), (.38, (50, 40, 28)), (.65, (138, 104, 52)), (1, (222, 184, 112))], .10).save(os.path.join(out, "black.png"))


def marquee(width=128, height=256):
    """Red paint, orange paint and silver, side by side. The orange must match the band in BulbPainter.cs."""
    u = np.linspace(0, 1, width)
    stops = ((0, (52, 6, 8)), (.15, (112, 14, 14)), (.3, (168, 26, 20)), (.36, (232, 134, 18)), (.64, (232, 134, 18)), (.7, (120, 120, 124)), (.85, (184, 184, 188)), (1, (232, 232, 234)))
    row = np.stack([np.interp(u, [s[0] for s in stops], [s[1][c] for s in stops]) for c in range(3)], -1)
    return Image.fromarray(np.repeat(row[None], height, 0).round().astype("uint8"))


def marquee_board(width=64, height=128):
    """One row of a board for letters, with the rail that holds them at its lower edge."""
    y = np.arange(height)[::-1] / height
    shade = np.interp(y, [0, .02, .035, .07, .085, .1, .2, .75, 1], [128, 150, 196, 176, 120, 206, 238, 246, 232])
    return Image.fromarray(np.clip(shade[:, None, None] * np.array([1, .995, .975]), 0, 255).repeat(width, 1).astype("uint8"))


marquee().save(os.path.join(out, "marquee.png"))
marquee_board().save(os.path.join(out, "marquee_board.png"))
