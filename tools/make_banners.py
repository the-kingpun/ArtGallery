"""Draws the cloth of the banners: where it is torn, how it folds, and how the folds catch the light.

Usage: python3 make_banners.py <assets folder> [<folder for a preview>]. Needs Pillow, NumPy and SciPy.

Each banner_<id>.png holds four pictures. Red is the shading, where 128 leaves the image as it is, green and blue are the
slant of the surface, and alpha is the outline. The first pixel row is the top. The numbers must match BannerStyle.cs.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter, label

# Pixels from the top to the bottom of every banner
ROWS = 1024


def size(width, length):
    return round(ROWS * width / length), ROWS


def noise(rng, count, size, layers):
    """Rough noise along a line. Each layer is (length in pixels, strength)."""
    total = np.zeros(count)
    for length, strength in layers:
        n = int(count / length) + 3
        total += strength * np.interp(np.arange(count) / length, np.arange(n), rng.uniform(-1, 1, n))
    return total


def cloud(rng, h, w, across, along):
    """Smooth noise over the cloth, about -1 to 1."""
    field = gaussian_filter(rng.standard_normal((h, w)), (along, across), mode="nearest")
    return field / (field.std() * 2)


def folds(rng, h, w, count, depth, wander, tight_top):
    """Folds that hang down. They are close together and deep at the top, or grow towards the bottom."""
    v = np.linspace(0, 1, h)[:, None]
    u = np.linspace(0, 1, w)[None, :]
    bend = wander * cloud(rng, h, w, w * .22, h * .2)
    phase = rng.uniform(0, 6.28)
    wave = np.sin(2 * np.pi * count * (u + bend) + phase) + .45 * np.sin(2 * np.pi * count * 1.9 * (u + bend * .7) + 1.7 * phase)
    strength = np.clip(1.15 - 1.1 * v, .28, 1.15) if tight_top else .45 + .55 * v
    return depth * wave * strength


def swags(h, w, points, sag, depth, rows, reach):
    """Folds that hang like chains between the points where the cloth is held."""
    y, x = np.mgrid[0:h, 0:w].astype(float)
    total = np.zeros((h, w))
    for a, b in zip(points[:-1], points[1:]):
        t = np.clip((x / w - a) / (b - a), 0, 1)
        inside = np.clip(np.minimum(x / w - a, b - x / w) / (.08 * (b - a)), 0, 1)
        belly = 4 * t * (1 - t)
        for k in range(rows):
            level = (sag * (1.0 + k * .85)) * belly * h + k * .012 * h
            width = (.010 + .006 * k) * h * (.35 + .65 * belly)
            total += inside * depth * np.exp(-((y - level) / width) ** 2) * np.exp(-k * .33) * (.4 + .6 * belly)
    return total * np.exp(-y / (reach * h))


def finish(height, mask, rng, name, out, edge=0.0):
    h, w = height.shape
    # Shreds that hang on nothing
    pieces, _ = label(mask > 0)
    mask = mask * (pieces == np.bincount(pieces[pieces > 0]).argmax())
    height = gaussian_filter(height, 1.6)
    gy, gx = np.gradient(height)
    nx, ny = -gx, gy  # Y goes up in a normal map
    # Light from the upper left, and less of it down in the folds.
    light = 1 + 1.15 * (-nx * .75 + ny * .65)
    deep = height - gaussian_filter(height, .06 * w)
    light *= 1 + np.clip(deep / (.035 * w), -.45, .16)
    weave = .025 * rng.standard_normal((h, w)) + .02 * np.sin(np.arange(w) * np.pi / 1.5)[None, :] * np.sin(np.arange(h) * np.pi / 1.5)[:, None]
    light *= 1 + weave + .05 * cloud(rng, h, w, .05 * w, .05 * w)
    inside = gaussian_filter(mask, 5)
    light *= 1 - edge * np.clip(1.6 - 1.7 * inside, 0, .55)
    light = np.clip(light, .3, 1.75)
    px = np.stack([light * 128, 128 + 127 * np.clip(nx * 1.1, -1, 1), 128 + 127 * np.clip(ny * 1.1, -1, 1), gaussian_filter(mask, .8) * 255], -1)
    im = Image.fromarray(np.clip(px, 0, 255).astype("uint8"), "RGBA")
    im.save(os.path.join(out, "banner_" + name + ".png"), optimize=True)
    print(name, im.size, os.path.getsize(os.path.join(out, "banner_" + name + ".png")) // 1024, "KB")
    return im


def sides(rng, h, w, rough, margin):
    """Left and right edges of torn cloth, for each row."""
    wear = np.linspace(.35, 1, h)
    left = margin * w * (1 + noise(rng, h, w, [(90, .5), (22, .35), (6, .2)]) * wear * rough)
    right = w - margin * w * (1 + noise(rng, h, w, [(90, .5), (22, .35), (6, .2)]) * wear * rough)
    return left, right


def shreds(rng, w, base, longest, count):
    """The lower edge of torn cloth for each column: strips that end in points."""
    cuts = np.sort(np.concatenate([[0, w], (np.arange(1, count) + rng.uniform(-.38, .38, count - 1)) * w / count]))
    bottom = np.zeros(w)
    x = np.arange(w)
    for i, (a, b) in enumerate(zip(cuts[:-1], cuts[1:])):
        inside = (x >= a) & (x < b)
        t = (x[inside] - a) / max(b - a, 1)
        tip = rng.uniform(.25, .75)
        point = np.where(t < tip, t / tip, (1 - t) / (1 - tip))
        length = longest * rng.uniform(.3, 1)
        bottom[inside] = base(x[inside] / w) - longest + length * point ** .75
    return bottom + noise(rng, w, w, [(9, .006), (3, .004)]) * longest * 6


def rip(rng, mask, x, y, length, width, lean=0.0):
    """A long narrow hole."""
    h, w = mask.shape
    yy, xx = np.mgrid[0:h, 0:w]
    t = (yy - y) / length
    middle = x + lean * (yy - y) + width * .5 * np.sin(t * 7 + x)
    half = width * np.sqrt(np.clip(1 - (2 * t) ** 2, 0, 1)) * (1 + .5 * noise(rng, h, w, [(7, 1)])[:, None])
    mask[(np.abs(xx - middle) < half) & (np.abs(t) < .5)] = 0


def grid(h, w):
    return np.mgrid[0:h, 0:w].astype(float)


def tattered(out, width=1.0, length=3.0):
    """Hung on loops, with long shreds at the bottom."""
    rng = np.random.default_rng(11)
    w, h = size(width, length)
    y, x = grid(h, w)
    loops = np.linspace(.03, .97, 6)
    top = np.zeros(w)
    for a, b in zip(loops[:-1], loops[1:]):
        t = np.clip((np.arange(w) / w - a) / (b - a), 0, 1)
        top = np.maximum(top, (4 * t * (1 - t)) ** .55 * .036 * h * rng.uniform(.8, 1.15))
    left, right = sides(rng, h, w, 1.0, .045)
    long = lambda u: h * (.985 - .30 * np.abs(2 * u - .92) ** 1.7)
    bottom = shreds(rng, w, long, .24 * h, 13)
    mask = ((y > top) & (y < bottom) & (x > left[:, None]) & (x < right[:, None])).astype(float)
    for px, py, pl, pw in ((.075, .42, .03, .008), (.93, .36, .09, .012), (.90, .60, .17, .011), (.10, .66, .2, .012), (.17, .74, .11, .01), (.82, .72, .12, .012), (.95, .1, .02, .009)):
        rip(rng, mask, px * w, py * h, pl * h, pw * w, rng.uniform(-.03, .03))
    height = folds(rng, h, w, 2.6, 5.5, .10, True) + 6 * cloud(rng, h, w, w * .12, h * .07) + swags(h, w, loops, .05, 9, 3, .16)
    stripe = ((np.abs(x / w - .14) < .035) | (np.abs(x / w - .86) < .035)) * .55
    trim(out, "tattered", mask, stripe * cloth_grain(rng, h, w), (26, 4, 3))
    return finish(height, mask, rng, "tattered", out, .9)


def swallowtail(out, width=1.2, length=2.8):
    """Held at two corners, so it sags in the middle. It ends in two points."""
    rng = np.random.default_rng(23)
    w, h = size(width, length)
    y, x = grid(h, w)
    u = np.arange(w) / w
    t = np.clip((u - .13) / .74, 0, 1)
    top = np.where((u > .13) & (u < .87), (4 * t * (1 - t)) ** .5 * .095 * h, 0)
    left, right = sides(rng, h, w, .9, .035)
    notch = h * (.80 + .17 * np.abs(2 * u - 1) ** .9)
    bottom = notch + noise(rng, w, w, [(26, .016), (9, .010), (3, .005)]) * h
    mask = ((y > top) & (y < bottom) & (x > left[:, None]) & (x < right[:, None])).astype(float)
    # Threads that hang from the lower edge
    for px, extra in ((.12, .05), (.34, .045), (.67, .055), (.90, .035)):
        c, half = int(px * w), max(2, int(.007 * w))
        for i in range(-half, half + 1):
            stop = int(min(h - 2, notch[c] + extra * h * (1 - abs(i) / (half + 1))))
            mask[int(notch[c] - .04 * h):stop, c + i] = 1
    for px, py, pl, pw in ((.055, .11, .04, .013), (.13, .06, .028, .012), (.945, .37, .10, .010), (.90, .40, .035, .012), (.05, .62, .06, .013), (.94, .70, .07, .012), (.88, .82, .06, .010)):
        rip(rng, mask, px * w, py * h, pl * h, pw * w, rng.uniform(-.03, .03))
    height = swags(h, w, [-.02, 1.02], .13, 11, 5, .5) + folds(rng, h, w, 1.7, 5, .16, False) + 6 * cloud(rng, h, w, w * .13, h * .06)
    trim(out, "swallowtail", mask, scrolls(h, w) * cloth_grain(rng, h, w), (176, 122, 52))
    return finish(height, mask, rng, "swallowtail", out, .8)


def classic(out, width=1.18, length=2.974):
    """The outline of the game's own banners: whole cloth that ends in one point."""
    rng = np.random.default_rng(31)
    w, h = size(width, length)
    y, x = grid(h, w)
    u = x / w
    # The game's banner narrows a little before the point, 45 cm above it.
    end = np.interp(np.abs(2 * u - 1), [0, .24, .48, .75, .86, 1], [.997, .967, .935, .892, .870, .846]) * h
    m = .010 * w
    mask = ((x > m) & (x < w - m) & (y < end)).astype(float)
    inner = np.minimum(np.minimum(x - m, w - m - x), (end - y) * .9)
    hem = 2.4 * np.exp(-((inner - .028 * w) / (.004 * w)) ** 2)
    height = folds(rng, h, w, 2.8, 5.5, .07, True) + 3.5 * cloud(rng, h, w, w * .14, h * .08) - hem
    band = (inner > .055 * w) & (inner < .075 * w)
    band |= (inner > .09 * w) & (inner < .10 * w)
    trim(out, "classic", mask, band * cloth_grain(rng, h, w), (214, 190, 140))
    return finish(height, mask, rng, "classic", out, .25)


def straight(out, width=1.2, length=2.4):
    """A plain rectangle. All of it shows the image."""
    rng = np.random.default_rng(47)
    w, h = size(width, length)
    y, x = grid(h, w)
    m = .008 * w
    mask = ((x > m) & (x < w - m) & (y < h - m)).astype(float)
    inner = np.minimum(np.minimum(x - m, w - m - x), h - m - y)
    hem = 2.2 * np.exp(-((inner - .025 * w) / (.0035 * w)) ** 2)
    height = folds(rng, h, w, 2.3, 5.5, .09, True) + 3.5 * cloud(rng, h, w, w * .14, h * .08) - hem
    # A band of diamonds near both ends
    wide = w / 9
    drawn = np.zeros((h, w))
    for middle in (.17 * h, .90 * h):
        d = np.abs((x % wide) - wide / 2) + np.abs(y - middle)
        drawn[(d < wide * .42) & (d > wide * .22)] = 1
        drawn[d < wide * .1] = 1
        for off in (-.62, .62):
            drawn[np.abs(y - middle - off * wide) < .007 * w] = 1
    trim(out, "straight", mask, drawn * cloth_grain(rng, h, w), (226, 200, 150))
    return finish(height, mask, rng, "straight", out, .2)


def cloth_grain(rng, h, w):
    return np.clip(.86 + .10 * cloud(rng, h, w, 9, 9), 0, 1)


def trim(out, name, mask, strength, colour):
    """What is painted on a banner that has no image yet."""
    colour = np.broadcast_to(np.array(colour, float), mask.shape + (3,)) if np.ndim(colour) == 1 else colour
    alpha = gaussian_filter(np.clip(strength, 0, 1).astype(float), .7) * 255
    px = np.concatenate([colour, alpha[..., None]], -1)
    Image.fromarray(np.clip(px, 0, 255).astype("uint8"), "RGBA").save(os.path.join(out, "trim_" + name + ".png"), optimize=True)


def scrolls(h, w):
    """Vines in both lower corners. Drawn from curls and leaves."""
    k = 3
    im = Image.new("L", (w * k, h * k), 0)
    d = ImageDraw.Draw(im)

    def stroke(points, first, last):
        for i, (px, py) in enumerate(points):
            r = (first + (last - first) * i / (len(points) - 1)) * w * k / 2
            d.ellipse([px * w * k - r, py * w * k - r, px * w * k + r, py * w * k + r], fill=255)

    def curl(cx, cy, radius, start, turn, thick):
        t = np.linspace(0, 1, 420)
        a, r = np.radians(start + turn * t), radius * (1 - .8 * t ** .85)
        stroke(list(zip(cx + r * np.cos(a), cy + r * np.sin(a))), thick, thick * .55)
        ex, ey = cx + r[-1] * np.cos(a[-1]), cy + r[-1] * np.sin(a[-1])
        stroke([(ex, ey)] * 2, thick * 1.5, thick * 1.5)

    def leaf(x0, y0, angle, length, width, bend):
        t = np.linspace(0, 1, 160)
        a = np.radians(angle + bend * t)
        xs, ys = x0 + np.cumsum(np.cos(a)) * length / 160, y0 + np.cumsum(np.sin(a)) * length / 160
        for px, py, s in zip(xs, ys, np.sin(np.pi * np.clip(t * .93 + .07, 0, 1)) ** .8):
            r = max(s * width / 2, .002) * w * k
            d.ellipse([px * w * k - r, py * w * k - r, px * w * k + r, py * w * k + r], fill=255)

    base = 1.42 * h / w / 2.333
    curl(.23, base + .02, .15, 200, 480, .030)
    curl(.20, base - .27, .085, 100, -430, .024)
    curl(.17, base + .27, .080, 250, 420, .022)
    t = np.linspace(0, 1, 500)
    stroke(list(zip(.085 + .03 * np.sin(t * 9), base - .42 + t * .82)), .020, .030)
    for x0, y0, a, l, wd, b in ((.10, base - .40, -70, .16, .055, 40), (.09, base - .30, -20, .15, .045, -50), (.10, base - .12, 200, .10, .05, 60), (.33, base + .10, 30, .15, .05, -70),
                                (.24, base - .16, -30, .13, .045, 70), (.10, base + .16, 20, .13, .05, 50), (.09, base + .36, 80, .14, .06, -40), (.23, base + .02, 250, .09, .06, 60), (.19, base + .33, 20, .09, .04, -60)):
        leaf(x0, y0, a, l, wd, b)
    half = np.asarray(im.resize((w, h), Image.LANCZOS)).astype(float) / 255
    return np.maximum(half, half[:, ::-1])


if __name__ == "__main__":
    folder = sys.argv[1]
    colours = {"classic": "2F4A7C", "straight": "7A5A1E", "tattered": "8E1C12", "swallowtail": "17557F"}
    made = [make(folder) for make in (classic, straight, tattered, swallowtail)]
    if len(sys.argv) > 2:
        sheet = Image.new("RGB", (sum(i.width + 40 for i in made), ROWS + 40), (150, 160, 170))
        at = 20
        for im, (name, code) in zip(made, colours.items()):
            px = np.asarray(im).astype(float)
            over = np.asarray(Image.open(os.path.join(folder, "trim_" + name + ".png"))).astype(float)
            cloth = np.array([int(code[i:i + 2], 16) for i in (0, 2, 4)], float)
            cloth = cloth + (over[..., :3] - cloth) * over[..., 3:] / 255
            sheet.paste(Image.fromarray(np.clip(cloth * px[..., :1] / 128, 0, 255).astype("uint8")), (at, 20), im.getchannel("A"))
            at += im.width + 40
        sheet.save(os.path.join(sys.argv[2], "banners.png"))
