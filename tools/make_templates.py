"""Draws the templates for banner images: a PNG and a layered PSD for each banner.

Usage: python3 make_templates.py <assets folder> <output folder>. Needs Pillow, NumPy, SciPy and psd-tools. Run make_banners.py first.
"""
import math
import os
import re
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from psd_tools import PSDImage
from psd_tools.constants import BlendMode
from scipy.ndimage import binary_dilation, binary_erosion

assets, out = sys.argv[1:3]
os.makedirs(out, exist_ok=True)
TIMES = 2  # The game shows large images at twice the size of the cloth pictures.
source = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "src", "Game", "BannerStyle.cs")).read()
font = lambda size: ImageFont.load_default(size)

for block in re.split(r"new BannerStyle\b", source[source.index("All ="):])[1:]:
    get = lambda name: float(re.search(r"\b" + name + r" = ([\d.]+)f", block)[1]) if re.search(r"\b" + name + r" = [\d.]+f", block) else 0
    name, color = re.search(r'Id = "(\w+)"', block)[1], re.search(r'Color = "(\w+)"', block)[1]
    left, top, wide, tall = (float(v) for v in re.search(r"Rect\(([\d.]+)f, ([\d.]+)f, ([\d.]+)f, ([\d.]+)f\)", block).groups())
    length, rod = get("Length"), get("Rod")
    folds = Image.open(os.path.join(assets, "banner_" + name + ".png")).convert("RGBA")
    w, h = folds.width * TIMES, folds.height * TIMES
    folds = np.asarray(folds.resize((w, h), Image.LANCZOS)).astype(float)
    mask = folds[..., 3] > 127
    # The first part is behind and on top of the rod, or inside the beam.
    over = int(h * (math.pi * (rod + .007) if rod else .148) / length)

    # Shading, for a layer that multiplies. White changes nothing, so highlights are lost here but not in the game.
    shade = np.clip(folds[..., 0] / 128 * 255, 0, 255)
    shading = Image.fromarray(np.dstack([shade] * 3 + [mask * 255.]).astype("uint8"), "RGBA")

    guides = np.zeros((h, w, 4), "uint8")
    guides[~mask] = (90, 90, 96, 215)
    guides[binary_dilation(mask, iterations=2) & ~binary_erosion(mask, iterations=2, border_value=1)] = (230, 30, 120, 255)
    band = mask.copy()
    band[over:] = False
    yy, xx = np.mgrid[0:h, 0:w]
    guides[band & ((xx + yy) % 24 < 8)] = (40, 40, 48, 170)
    guides = Image.fromarray(guides, "RGBA")
    d = ImageDraw.Draw(guides)
    box = [left * w, top * h, (left + wide) * w, (top + tall) * h]
    blue = (0, 150, 235, 255)
    for x in np.arange(box[0], box[2], 28):
        for y in (box[1], box[3]):
            d.line([x, y, min(x + 16, box[2]), y], fill=blue, width=4)
    for y in np.arange(box[1], box[3], 28):
        for x in (box[0], box[2]):
            d.line([x, y, x, min(y + 16, box[3])], fill=blue, width=4)
    d.line([w / 2, over, w / 2, h], fill=(0, 150, 235, 90), width=2)

    def text(y, line, size, fill):
        d.text((w / 2, y), line, font=font(size), fill=fill, anchor="mm", stroke_width=4, stroke_fill=(255, 255, 255, 235))

    text(over / 2, "over the rod" if rod else "inside the beam", 26, (40, 40, 48, 255))
    text(box[1] + 40, "keep what matters inside the blue line", 28 if w > 700 else 24, blue)
    middle = (box[1] + box[3]) / 2
    text(middle - 40, name, 76, (60, 60, 70, 255))
    text(middle + 30, f"{w} x {h} pixels", 44, (60, 60, 70, 255))
    text(middle + 80, "pink: edge of the cloth", 28, (230, 30, 120, 255))

    white = Image.new("RGBA", (w, h), (255, 255, 255, 255))
    soft = shading.copy()
    soft.putalpha(Image.fromarray((mask * 110).astype("uint8")))
    page = Image.alpha_composite(Image.alpha_composite(white, soft), guides)
    page.convert("RGB").save(os.path.join(out, f"banner_{name}_template.png"), optimize=True)

    psd = PSDImage.new("RGB", (w, h))
    rgb = tuple(int(color[i:i + 2], 16) for i in (0, 2, 4))
    layers = (("Cloth color (hide for a see-through PNG)", Image.new("RGBA", (w, h), rgb + (255,))), ("YOUR IMAGE", Image.new("RGBA", (w, h), (0, 0, 0, 0))),
              ("Folds (preview, hide before saving)", shading), ("Guides (hide before saving)", guides))
    for title, image in layers:
        layer = psd.create_pixel_layer(image, name=title, top=0, left=0)
        if title.startswith("Folds"):
            layer.blend_mode = BlendMode.MULTIPLY
    psd.save(os.path.join(out, f"banner_{name}_template.psd"))
    print(name, w, h)
