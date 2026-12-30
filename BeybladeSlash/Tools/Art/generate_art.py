"""Draws the game's original cel-shaded art into Assets/. Needs Pillow and numpy.

Run from anywhere: python generate_art.py
Unity import settings (.meta files) are kept, so re-running only replaces the pictures.
"""
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

from seals import seal

ASSETS = Path(__file__).resolve().parents[2] / "Assets"
ART = ASSETS / "Art"
SS = 4            # supersampling for clean edges
BEY = 512         # bey texture size; the blade tips touch its edges
INK = (14, 12, 28, 255)

# Looks only: all beys have the same size. The four are told apart by shape and emblem as well as
# colour, and their colours differ in lightness and blueness so that red-green colour blindness
# doesn't confuse them.
STYLES = {
    "Dragon": dict(blades=4, main=(0, 176, 148), shade=(0, 92, 98), lite=(112, 240, 204),
                   accent=(214, 255, 236), core=(160, 255, 220), sweep=0.66, notch=False),
    "Tiger": dict(blades=3, main=(236, 236, 244), shade=(138, 140, 164), lite=(255, 255, 255),
                  accent=(255, 190, 36), core=(255, 222, 96), sweep=0.50, notch=True),
    "Bird": dict(blades=6, main=(226, 44, 40), shade=(138, 14, 40), lite=(255, 126, 86),
                 accent=(255, 196, 120), core=(255, 232, 170), sweep=0.74, notch=False),
    "Tortoise": dict(blades=4, main=(96, 62, 186), shade=(46, 28, 108), lite=(160, 126, 255),
                     accent=(132, 120, 168), core=(196, 176, 255), sweep=0.10, notch=False),
}

def canvas(w, h=None):
    return Image.new("RGBA", (w * SS, (h or w) * SS), (0, 0, 0, 0))


def shrink(img):
    return img.resize((img.width // SS, img.height // SS), Image.LANCZOS)


def save(img, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    img.save(path)
    print(path.relative_to(ASSETS.parent))


def polar(radius, angle, centre=BEY / 2):
    """Point in supersampled pixels; radius as a share of the half size."""
    r = radius * centre * SS
    return (centre * SS + r * math.cos(angle), centre * SS - r * math.sin(angle))


def blade_outline(blades, sweep, inner, outer, notch, offset=0.0):
    """A ring of swept claw blades, pointing back against the counter-clockwise spin."""
    points = []
    step = 2 * math.pi / blades
    for b in range(blades):
        a = b * step + offset
        for i in range(21):  # leading curve: from the root out to the tip
            t = i / 20
            r = inner + (outer - inner) * t ** 0.55
            points.append(polar(r, a + step * sweep * t))
        tip = a + step * sweep
        if notch:
            points.append(polar(outer * 0.80, tip + step * 0.05))
            points.append(polar(outer * 0.92, tip + step * 0.14))
        for i in range(1, 15):  # trailing edge: back in to the next root
            t = i / 14
            r = inner + (outer * (0.76 if notch else 0.86) - inner) * (1 - t) ** 1.6
            start = tip + step * (0.16 if notch else 0.06)
            points.append(polar(r, start + (a + step - start) * t))
    return points


def disc(draw, radius, fill, outline=None, width=0):
    c = BEY / 2
    r = radius * c
    draw.ellipse([(c - r) * SS, (c - r) * SS, (c + r) * SS, (c + r) * SS],
                 fill=fill, outline=outline, width=width * SS)


def sector(draw, r_in, r_out, a0, a1, fill):
    pts = [polar(r_out, a0 + (a1 - a0) * i / 16) for i in range(17)]
    pts += [polar(r_in, a1 - (a1 - a0) * i / 16) for i in range(17)]
    draw.polygon(pts, fill=fill)


def poly(draw, points, fill, width=6):
    draw.polygon(points, fill=fill)
    if width:
        draw.line(points + points[:2], fill=INK, width=width * SS, joint="curve")


def emblem(d, name, style):
    """The beast's mark in the middle of its bey."""
    def shape(points, fill, width=3):
        poly(d, [polar(math.hypot(x, y) / 100, math.atan2(y, x)) for x, y in points], fill, width)

    colour = style["core"]
    if name == "Dragon":   # a coiling serpent with a horned head
        spine = [(0.035 + 0.155 * t / 30, math.pi * 2.6 * t / 30) for t in range(31)]
        for width, fill in ((13, INK), (8, colour)):
            points = [polar(r, a) for r, a in spine]
            d.line(points, fill=fill, width=width * SS, joint="curve")
        r, a = spine[-1]
        x, y = r * 100 * math.cos(a), r * 100 * math.sin(a)
        shape([(x + 6, y + 2), (x, y + 9), (x - 3, y + 2), (x - 11, y + 5), (x - 5, y - 6), (x + 3, y - 6)], colour)
    elif name == "Tiger":  # three claw slashes
        for x in (-10, 0, 10):
            shape([(x + 7, 18), (x + 3, 1), (x - 8, -17), (x - 2, 0)], colour)
    elif name == "Bird":   # spread wings, a crest and a flame of a tail
        for side in (1, -1):
            shape([(side * 2, -1), (side * 8, 10), (side * 21, 17), (side * 16, 7), (side * 20, 5),
                   (side * 12, 0), (side * 15, -4), (side * 3, -6)], colour)
        shape([(-3, -4), (-3, 9), (0, 15), (-1, 20), (5, 15), (7, 11), (3, 9), (3, -4)], colour)
        shape([(-3, -4), (3, -4), (9, -19), (3, -13), (0, -21), (-3, -13), (-9, -19)], colour)
    elif name == "Tortoise":  # seen from above: head, feet and a plated shell
        for x, y in ((12, 10), (-12, 10), (12, -10), (-12, -10)):
            shape([(x - 4, y), (x, y + 4), (x + 4, y), (x, y - 4)], colour)
        shape([(-4, 13), (-5, 19), (0, 22), (5, 19), (4, 13)], colour)
        shape([(0, -20), (-3, -13), (3, -13)], colour)
        shape([(0, 15), (12, 8), (12, -8), (0, -15), (-12, -8), (-12, 8)], colour)
        shape([(0, 7), (6, 3.5), (6, -3.5), (0, -7), (-6, -3.5), (-6, 3.5)], style["shade"], 2)


def bey_body(name, style):
    n, step = style["blades"], 2 * math.pi / style["blades"]
    img = canvas(BEY)
    d = ImageDraw.Draw(img)

    poly(d, blade_outline(n, style["sweep"], 0.70, 0.985, style["notch"]), style["main"], 9)
    # Hard-edged cel shading: a dark back half and a bright cutting edge on every blade
    for b in range(n):
        a = b * step
        edge = [polar(0.70 + 0.285 * (i / 20) ** 0.55, a + step * style["sweep"] * i / 20) for i in range(21)]
        back = [polar(0.66 + 0.22 * (i / 20) ** 0.55, a + step * style["sweep"] * i / 20) for i in range(21)]
        d.polygon(edge[3:] + back[3:][::-1], fill=style["lite"])
        d.line(edge, fill=INK, width=8 * SS, joint="curve")
        sector(d, 0.66, 0.76, a + step * 0.55, a + step * 0.98, style["shade"])

    # Second, smaller layer of accent claws
    poly(d, blade_outline(n, style["sweep"] * 0.8, 0.58, 0.76, False, step * 0.5), style["accent"], 6)

    disc(d, 0.62, (196, 204, 222), INK, 8)   # metal wheel
    for b in range(n * 3):
        a = b * step / 3
        sector(d, 0.47, 0.57, a + 0.05, a + step / 3 - 0.14, (92, 98, 128))
    disc(d, 0.45, style["shade"], INK, 7)
    disc(d, 0.39, style["main"])
    for b in range(n):
        a = b * step
        poly(d, [polar(0.42, a + step * 0.1), polar(0.24, a + step * 0.42),
                 polar(0.42, a + step * 0.5), polar(0.36, a + step * 0.3)], style["accent"], 4)

    disc(d, 0.25, (30, 26, 56), INK, 7)
    emblem(d, name, style)
    return shrink(img)


def spin_blur(img, degrees, samples=48):
    """Rotational motion blur, averaged with premultiplied alpha."""
    total = np.zeros((img.height, img.width, 4), np.float32)
    for i in range(samples):
        turned = np.asarray(img.rotate(degrees * (i / (samples - 1) - 0.5), Image.BICUBIC), np.float32) / 255
        turned[..., :3] *= turned[..., 3:]
        total += turned
    total /= samples
    alpha = total[..., 3:]
    total[..., :3] /= np.maximum(alpha, 1e-4)
    return Image.fromarray((np.clip(total, 0, 1) * 255).astype(np.uint8), "RGBA")


def silhouette(img):
    white = Image.new("RGBA", img.size, (255, 255, 255, 0))
    white.putalpha(img.getchannel("A"))
    return white


def radial(size, alpha_of):
    """White texture whose alpha is alpha_of(radius, angle), radius 1 at the edge."""
    y, x = np.mgrid[0:size, 0:size]
    half = (size - 1) / 2
    dx, dy = (x - half) / half, (half - y) / half
    alpha = np.clip(alpha_of(np.hypot(dx, dy), np.arctan2(dy, dx)), 0, 1)
    out = np.full((size, size, 4), 255, np.uint8)
    out[..., 3] = (alpha * 255).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def aura():
    """A ring of flame tongues, tinted and turned in game."""
    def alpha(r, a):
        tongue = ((a * 9 / (2 * math.pi) + (r - 0.6) * 1.9) % 1.0)
        edge = 0.70 + 0.27 * (1 - tongue) ** 2
        body = np.clip((edge - r) / 0.03, 0, 1) * np.clip((r - 0.45) / 0.25, 0, 1)
        return body * np.where(r > 0.72, 0.95, 0.55)
    return radial(BEY, alpha)


def streaks():
    """Anime speed arcs that circle a fast bey."""
    rng = random.Random(7)
    arcs = [(rng.uniform(0.74, 0.97), i * 2 * math.pi / 7 + rng.uniform(-0.2, 0.2),
             rng.uniform(1.0, 1.9), rng.uniform(0.010, 0.026)) for i in range(7)]

    def alpha(r, a):
        out = np.zeros_like(r)
        for radius, start, length, width in arcs:
            t = ((a - start) % (2 * math.pi)) / length   # 0 at the head, 1 at the tail
            line = np.clip(1.5 - np.abs(r - radius) / (width * np.clip(1 - t, 0, 1) + 1e-4), 0, 1)
            out = np.maximum(out, np.where(t < 1, line * (1 - t * 0.6), 0))
        return out
    return radial(BEY, alpha)


def wind():
    """A twirl of wind: tapered spiral gusts that trail against the spin, tinted and turned in game."""
    def alpha(r, a):
        out = np.zeros_like(r)
        for arm in range(3):
            for radius, offset, reach, width in ((0.56, 0.0, 2.6, 0.050), (0.74, 0.9, 1.8, 0.028)):
                start = arm * 2 * math.pi / 3 + offset
                t = ((start - a) % (2 * math.pi)) / reach   # 0 at the head, 1 at the tail
                curve = radius + 0.38 * np.clip(t, 0, 1) ** 1.3
                thick = width * np.sin(math.pi * np.clip(t, 0, 1) ** 0.6)
                line = np.clip((thick - np.abs(r - curve)) / 0.012, 0, 1)
                out = np.maximum(out, np.where(t < 1, line * (1 - t * 0.45), 0))
        return out * np.clip((1 - r) / 0.04, 0, 1)
    return radial(BEY, alpha)


def glow():
    """A soft light under a bey, strongest just past its rim."""
    return radial(256, lambda r, a: np.exp(-((r - 0.52) / 0.2) ** 2) * np.clip((1 - r) / 0.1, 0, 1))


def burst():
    """A thin shock ring with a soft inside edge, thrown out as a power becomes ready."""
    return radial(BEY, lambda r, a: np.where(r < 0.94, np.clip((r - 0.62) / 0.32, 0, 1) ** 2,
                                             np.clip((0.99 - r) / 0.02, 0, 1)))


SPIRIT = 512


def spirit(name):
    """The beast itself, flashed over its bey as the power is unleashed: a white cel drawing with
    dark cuts, tinted to the beast's colour in game. Points are in percent of the half size, y up."""
    img = canvas(SPIRIT)
    d = ImageDraw.Draw(img)
    white, shade, cut = (255, 255, 255, 255), (255, 255, 255, 150), (0, 0, 0, 0)

    def at(x, y):
        return ((100 + x) * SPIRIT * SS / 200, (100 - y) * SPIRIT * SS / 200)

    def shape(points, fill=white):
        d.polygon([at(*p) for p in points], fill=fill)

    def both(points, fill=white):
        shape(points, fill)
        shape([(-x, y) for x, y in points], fill)

    def stroke(points, start, end, fill=white):
        """A line that tapers from one width to the other along a smooth curve through the points."""
        pad = [points[0]] + points + [points[-1]]
        path = []
        for i in range(1, len(pad) - 2):
            p0, p1, p2, p3 = pad[i - 1:i + 3]
            for k in range(150):
                t = k / 150
                path.append(tuple(0.5 * (2 * p1[j] + (p2[j] - p0[j]) * t
                                         + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t * t
                                         + (3 * p1[j] - p0[j] - 3 * p2[j] + p3[j]) * t ** 3) for j in (0, 1)))
        path.append(points[-1])
        for i, p in enumerate(path):
            w = (start + (end - start) * i / (len(path) - 1)) * SPIRIT * SS / 400
            x, y = at(*p)
            d.ellipse([x - w, y - w, x + w, y + w], fill=fill)

    globals()["spirit_" + name.lower()](shape, both, stroke, white, shade, cut)
    return shrink(img)


def spirit_dragon(shape, both, stroke, white, shade, cut):
    """A serpent coiling up out of the bey, horned head to the front."""
    body = [(-16, -92), (34, -82), (66, -54), (50, -20), (-6, -14), (-58, -4), (-70, 30), (-46, 58),
            (-10, 58), (10, 40)]
    stroke(body, 2, 27)
    stroke(body[2:], 3, 4, cut)  # a seam along the belly
    for i, (x, y, dx, dy) in enumerate([(56, -63, 16, -10), (54, -28, 14, 10), (18, -10, 0, 18),
                                        (-30, -2, -4, 17), (-68, 12, -18, 2), (-66, 46, -15, 12),
                                        (-34, 66, -4, 17)]):  # fins along the back
        shape([(x - dy * 0.45, y + dx * 0.45), (x + dx, y + dy), (x + dy * 0.45, y - dx * 0.45)])
    # Head in profile, jaws open to the right
    shape([(-4, 62), (10, 74), (34, 72), (50, 60), (78, 56), (86, 46), (62, 42), (40, 44), (26, 36),
           (2, 34), (-6, 46)])
    shape([(22, 34), (42, 34), (72, 26), (58, 18), (36, 20), (14, 26)])
    for x in (46, 58, 70):
        shape([(x - 4, 44), (x, 35), (x + 3, 43)])
    stroke([(8, 68), (-12, 84), (-40, 92)], 9, 1)
    stroke([(24, 70), (16, 88), (-2, 98)], 8, 1)
    stroke([(72, 52), (88, 70), (74, 86), (56, 84)], 4, 1)
    stroke([(62, 20), (80, 4), (72, -14), (90, -22)], 4, 1)
    shape([(24, 62), (40, 60), (34, 52)], cut)


def spirit_tiger(shape, both, stroke, white, shade, cut):
    """A roaring head, face on."""
    both([(0, 62), (26, 58), (40, 72), (66, 82), (68, 52), (60, 40), (76, 22), (68, 16), (92, -6),
          (72, -10), (82, -36), (58, -34), (60, -58), (38, -54), (28, -80), (0, -92)])
    both([(46, 62), (60, 72), (60, 52)], cut)
    both([(10, 14), (44, 30), (38, 12), (18, 6)], cut)         # eyes
    both([(19, 13), (30, 18), (27, 10)])
    both([(0, 34), (6, 60), (0, 57)], cut)                      # brow stripes
    both([(10, 36), (30, 54), (16, 38)], cut)
    both([(44, 6), (74, 10), (48, -2)], cut)                    # cheek stripes
    both([(48, -12), (80, -22), (48, -20)], cut)
    both([(40, -28), (58, -46), (36, -35)], cut)
    shape([(-13, -6), (13, -6), (0, -18)], cut)                 # nose
    shape([(-2, -17), (2, -17), (2, -28), (-2, -28)], cut)
    shape([(0, -27), (32, -36), (24, -64), (0, -74), (-24, -64), (-32, -36)], cut)  # open mouth
    both([(10, -30), (22, -34), (15, -52)])                     # fangs
    both([(8, -68), (17, -64), (13, -50)])
    for y, reach in ((-14, 98), (-26, 94)):
        stroke([(36, y), (66, y - 2), (reach, y - 14)], 2.5, 0.5)
        stroke([(-36, y), (-66, y - 2), (-reach, y - 14)], 2.5, 0.5)


def spirit_bird(shape, both, stroke, white, shade, cut):
    """Wings flung up, tail streaming down like flames."""
    # Each wing is one solid fan with a ragged edge of feathers
    both([(4, 14), (24, 40), (54, 58), (80, 72), (98, 94), (92, 62), (74, 50), (98, 52), (84, 30), (62, 26),
          (90, 20), (72, 2), (50, 6), (72, -10), (52, -20), (30, -8), (8, -18)])
    for a, b in [((12, 16), (74, 56)), ((14, 6), (70, 30)), ((14, -4), (56, 2))]:
        stroke([a, ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 + 6), b], 7, 0.5, cut)
    for side in (1, -1):
        stroke([(side * 6, -20), (side * 30, -46), (side * 24, -70), (side * 52, -94)], 17, 0.5)
    stroke([(0, -18), (-8, -54), (10, -74), (-4, -100)], 22, 0.5)
    shape([(0, 22), (15, 4), (10, -18), (0, -34), (-10, -18), (-15, 4)])
    stroke([(0, 8), (-9, 28), (-2, 48), (10, 58)], 18, 13)
    shape([(-2, 58), (10, 72), (28, 62), (46, 46), (22, 50), (6, 46)])  # head and hooked beak
    stroke([(8, 68), (-8, 84), (-30, 82)], 9, 0.5)
    stroke([(12, 70), (6, 90), (-12, 99)], 9, 0.5)
    shape([(11, 63), (22, 61), (15, 55)], cut)


def spirit_tortoise(shape, both, stroke, white, shade, cut):
    """The Black Tortoise seen head on, with its snake wound over the shell."""
    dome = [(-76, -28), (-68, 4), (-48, 28), (-18, 42), (18, 42), (48, 28), (68, 4), (76, -28)]
    shape(dome + [(60, -40), (-60, -40)])
    for points in ([(-20, 24), (20, 24), (34, -2), (20, -28), (-20, -28), (-34, -2)],):
        for a, b in zip(points, points[1:] + points[:1]):
            stroke([a, b], 4.5, 4.5, cut)
    for a, b in [((-20, 24), (-28, 36)), ((20, 24), (28, 36)), ((34, -2), (68, 0)), ((-34, -2), (-68, 0)),
                 ((20, -28), (26, -40)), ((-20, -28), (-26, -40))]:
        stroke([a, b], 4, 4, cut)
    both([(62, -36), (88, -30), (80, -46), (48, -42)])          # rim spikes
    both([(30, -44), (58, -44), (66, -72), (50, -74), (44, -64), (36, -74), (26, -66)])  # legs
    shape([(-22, -42), (22, -42), (26, -62), (14, -80), (-14, -80), (-26, -62)])         # head
    both([(6, -56), (19, -52), (14, -63)], cut)
    stroke([(-15, -71), (0, -68), (15, -71)], 2.5, 2.5, cut)
    snake = [(-92, -58), (-84, -12), (-62, 26), (-26, 30), (6, 50), (44, 54), (60, 74), (38, 90), (12, 80)]
    stroke(snake, 19, 19, cut)
    stroke(snake, 1, 13)
    shape([(18, 88), (2, 96), (-22, 84), (-8, 80), (-20, 70), (4, 68), (18, 74)])
    shape([(-1, 86), (8, 88), (5, 82)], cut)


def corona():
    """Sharp spikes of light around an empowered bey, long and short by turns."""
    def alpha(r, a):
        out = np.zeros_like(r)
        for count, reach, turn in ((7, 0.99, 0.0), (7, 0.78, math.pi / 7)):
            d = np.abs(((a - turn) * count / (2 * math.pi) + 0.5) % 1.0 - 0.5) * 2   # 0 along a spike
            edge = 0.50 + (reach - 0.50) * np.clip(1 - d / 0.45, 0, 1) ** 2.2
            out = np.maximum(out, np.clip((edge - r) / 0.025, 0, 1) * np.clip((reach - r) / (reach - 0.45), 0, 1) ** 0.7)
        return out * np.clip((r - 0.30) / 0.2, 0, 1)
    return radial(BEY, alpha)


def glint():
    """A four pointed sparkle with a hot centre."""
    def alpha(r, a):
        x, y = np.abs(r * np.cos(a)), np.abs(r * np.sin(a))
        star = np.clip((1 - (x ** 0.45 + y ** 0.45) ** (1 / 0.45)) * 2.2, 0, 1)
        return np.maximum(star, np.exp(-(r / 0.16) ** 2))
    return radial(BEY, alpha)


def gloss():
    """Fixed light from the top left. It does not turn with the bey, which sells the spin."""
    def alpha(r, a):
        def arc(mid, half, radius, width):
            d = np.abs((a - mid + math.pi) % (2 * math.pi) - math.pi)
            return np.clip(1 - d / half, 0, 1) ** 0.6 * np.clip(1.5 - np.abs(r - radius) / width, 0, 1)
        return np.maximum(arc(math.radians(130), 0.75, 0.56, 0.035) * 0.85,
                          arc(math.radians(312), 0.45, 0.56, 0.022) * 0.4)
    return radial(BEY, alpha)


def shadow():
    img = radial(256, lambda r, a: np.clip((1 - r) / 0.35, 0, 1) * 0.6)
    black = Image.new("RGBA", img.size, (0, 0, 8, 0))
    black.putalpha(img.getchannel("A"))
    return black


def ember():
    """A short hot streak, pointing along +x."""
    img = canvas(128, 32)
    d = ImageDraw.Draw(img)
    d.polygon([(x * SS, y * SS) for x, y in [(2, 16), (96, 6), (126, 16), (96, 26)]], fill=(255, 255, 255, 255))
    return shrink(img)


def cracks():
    """Three stages of wear: a fracture that opens at the centre and spreads to the rim.

    Every stage is the same fracture seen further along. Soft scorching sits under dark fissures
    with a hot core, so it reads against both the red and the blue bey.
    """
    rng = random.Random(5)

    def fissure(radius, angle, reach):
        """A jagged walk outward, as (radius, angle) points."""
        points = [(radius, angle)]
        heading = angle
        while radius < reach:
            radius = min(reach, radius + rng.uniform(0.07, 0.13))
            angle = heading + rng.uniform(-0.3, 0.3) * (0.3 / max(radius, 0.3))
            points.append((radius, angle))
        return points

    # Uneven spacing, so it looks broken rather than drawn with a compass
    mains = [fissure(0.0, a, 0.9) for a in (0.35, 1.75, 2.7, 4.15, 5.3)]
    forks = []
    for i, path in enumerate(mains):
        for k in (3,) if i % 2 else (4,):
            radius, angle = path[min(k, len(path) - 2)]
            turn = 0.55 if (i + k) % 2 else -0.55
            forks.append([(radius, angle)] + fissure(radius + 0.06, angle + turn, radius + 0.24)[0:])

    y, x = np.mgrid[0:BEY, 0:BEY]
    off_centre = np.hypot(x - BEY / 2, y - BEY / 2) / (BEY / 2)
    speckle = Image.fromarray((np.random.default_rng(3).random((64, 64)) * 255).astype(np.uint8), "L")
    speckle = np.asarray(speckle.resize((BEY, BEY), Image.BICUBIC), np.float32) / 255

    # reach, width in pixels, scorch radius
    for stage, (reach, width, scorch) in enumerate([(0.42, 24, 0.40), (0.66, 30, 0.62), (0.90, 38, 0.86)]):
        lines = [[p for p in path if p[0] <= reach] for path in mains]
        if stage > 0:
            lines += [[p for p in path if p[0] <= reach] for path in forks]

        # Fuzzy burn that spreads with the fracture
        burn = np.clip((scorch - off_centre) / 0.3, 0, 1) * (0.25 + 0.75 * speckle) * (0.45 + 0.12 * stage)
        soot = np.zeros((BEY, BEY, 4), np.uint8)
        soot[..., :3] = (18, 8, 20)
        soot[..., 3] = (np.clip(burn, 0, 1) * 255).astype(np.uint8)
        img = Image.fromarray(soot, "RGBA")

        def stroke(extra, share, colour):
            layer = canvas(BEY)
            d = ImageDraw.Draw(layer)
            for path in lines:
                for i in range(len(path) - 1):
                    taper = max(0.08, 1 - path[i][0] / (reach * 1.02))
                    w = int((width * share * taper + extra * (0.35 + 0.65 * taper)) * SS)
                    a, b = polar(*path[i]), polar(*path[i + 1])
                    d.line([a, b], fill=colour, width=w)
                    d.ellipse([b[0] - w / 2, b[1] - w / 2, b[0] + w / 2, b[1] + w / 2], fill=colour)
            return shrink(layer)

        glow = stroke(18, 1.0, (255, 120, 30, 235)).filter(ImageFilter.GaussianBlur(15))
        img.alpha_composite(glow)
        img.alpha_composite(stroke(9, 1.0, INK))
        img.alpha_composite(stroke(0, 0.52, (255, 170, 45, 255)))
        img.alpha_composite(stroke(0, 0.22, (255, 250, 214, 255)))

        # The shattered heart of it
        heart = canvas(BEY)
        d = ImageDraw.Draw(heart)
        size = 0.09 + 0.045 * stage
        shape = [(1.0, 0.2), (0.5, 1.1), (1.25, 1.9), (0.55, 2.8), (1.0, 3.6), (0.6, 4.4), (1.3, 5.2), (0.5, 5.9)]
        poly(d, [polar(size * r, a) for r, a in shape], (255, 190, 70, 255), 9)
        d.polygon([polar(size * r * 0.5, a) for r, a in shape], fill=(255, 251, 224, 255))
        img.alpha_composite(shrink(heart))

        save(img, ASSETS / "Effects" / "LowDurability" / f"Cracks{stage + 1}.png")


def vignette():
    """Screen edge warning: nothing in the middle, easing in toward the edges."""
    y, x = np.mgrid[0:256, 0:256]
    dx, dy = x / 127.5 - 1, y / 127.5 - 1
    edge = np.clip(((dx ** 4 + dy ** 4) ** 0.25 - 0.55) / 0.55, 0, 1)
    out = np.full((256, 256, 4), 255, np.uint8)
    out[..., 3] = (edge ** 1.6 * 255).astype(np.uint8)
    save(Image.fromarray(out, "RGBA"), ASSETS / "Effects" / "LowDurability" / "Vignette.png")


def arrow():
    """The aiming arrow: a chevron that repeats along the shaft, and a head that rides its tip."""
    def chevron(w, h, left, thick, point, colour):
        img = canvas(w, h)
        pts = [(left, 8), (left + thick, 8), (left + thick + point, h / 2), (left + thick, h - 8),
               (left, h - 8), (left + point, h / 2)]
        pts = [(x * SS, y * SS) for x, y in pts]
        d = ImageDraw.Draw(img)
        d.polygon(pts, fill=colour)
        d.line(pts + pts[:2], fill=(255, 250, 220, 255), width=7 * SS, joint="curve")
        return shrink(img)

    save(chevron(128, 160, 6, 56, 56, (255, 166, 34, 255)), ART / "Arena" / "ArrowSegment.png")
    save(chevron(230, 276, 6, 110, 108, (255, 232, 90, 255)), ART / "Arena" / "ArrowHead.png")


def arena_floor():
    """A stadium bowl seen from above. Stretched over the Board, about 26 by 14.3 units."""
    w, h = 2048, 1124
    y, x = np.mgrid[0:h, 0:w]
    r = np.hypot((x - w / 2) / (w / 2), (y - h / 2) / (h / 2))
    # Flat bands rather than a smooth gradient, to stay cel shaded
    bands = [(0.0, (38, 40, 84)), (0.34, (32, 34, 74)), (0.62, (26, 27, 62)),
             (0.90, (19, 19, 46)), (1.15, (13, 12, 32))]
    rgb = np.zeros((h, w, 3), np.uint8)
    for start, colour in bands:
        rgb[r >= start] = colour
    base = Image.fromarray(rgb, "RGB").resize((w * 2, h * 2), Image.NEAREST).convert("RGBA")

    lines = Image.new("RGBA", base.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lines)
    cx, cy = w, h

    def ring(radius, colour, width, start=0, end=360):
        d.arc([cx - radius, cy - radius, cx + radius, cy + radius], start, end, fill=colour, width=width)

    for k in range(24):   # spokes toward the rim
        a = k * math.tau / 24
        d.line([cx + math.cos(a) * 640, cy + math.sin(a) * 640, cx + math.cos(a) * 2600,
                cy + math.sin(a) * 2600], fill=(110, 130, 220, 26), width=6)
    ring(640, (90, 150, 255, 90), 10)
    ring(668, (90, 150, 255, 45), 4)
    for k in range(4):
        ring(930, (120, 110, 235, 70), 16, k * 90 + 12, k * 90 + 78)
    ring(250, (120, 170, 255, 70), 8)
    for k in range(3):   # centre mark
        a = k * math.tau / 3 - math.pi / 2
        d.polygon([(cx + math.cos(a + o) * q, cy + math.sin(a + o) * q)
                   for o, q in [(-0.55, 70), (0.25, 225), (1.0, 150), (0.45, 75)]], fill=(120, 170, 255, 46))
    d.line([cx, 0, cx, cy - 690], fill=(110, 130, 220, 50), width=10)
    d.line([cx, cy + 690, cx, 2 * cy], fill=(110, 130, 220, 50), width=10)
    base.alpha_composite(lines)
    return base.resize((w, h), Image.LANCZOS).convert("RGB")


def wall(vertical):
    """A rail with a neon edge along the side facing the arena: bottom, or right when vertical."""
    n = 128
    bands = [(0.0, (20, 18, 40)), (0.30, (52, 50, 92)), (0.62, (84, 82, 138)),
             (0.80, (14, 12, 28)), (0.87, (58, 168, 214)), (0.94, (188, 242, 255))]
    column = np.zeros((n, 3), np.uint8)
    for start, colour in bands:
        column[int(start * n):] = colour
    img = Image.fromarray(np.repeat(column[:, None, :], n, axis=1), "RGB")
    return img.transpose(Image.TRANSPOSE) if vertical else img


def podium():
    """A three tier stadium stand for the winner, lit along each lip."""
    w, h = 520, 250
    img = canvas(w, h)
    d = ImageDraw.Draw(img)

    def tier(width, top, height, face, lid):
        x0, x1 = (w - width) / 2, (w + width) / 2
        lip = 17  # half the height of the oval lid
        def box(y):
            return [x0 * SS, (y - lip) * SS, x1 * SS, (y + lip) * SS]
        d.ellipse(box(top + height), fill=face, outline=INK, width=5 * SS)
        d.rectangle([x0 * SS, top * SS, x1 * SS, (top + height) * SS], fill=face)
        for x in (x0, x1):
            d.line([(x * SS, top * SS), (x * SS, (top + height) * SS)], fill=INK, width=5 * SS)
        d.ellipse(box(top), fill=lid, outline=(150, 232, 255, 255), width=5 * SS)

    tier(500, 160, 62, (38, 34, 72, 255), (70, 66, 120, 255))
    tier(370, 98, 56, (52, 50, 92, 255), (84, 82, 138, 255))
    tier(250, 30, 58, (70, 66, 120, 255), (112, 108, 172, 255))
    for x in (-62, 0, 62):  # gold chevrons on the front of the top tier
        cx = w / 2 + x
        poly(d, [((cx + dx) * SS, y * SS) for dx, y in
                 ((-18, 57), (0, 69), (18, 57), (18, 70), (0, 82), (-18, 70))], (255, 196, 40, 255), 3)
    return shrink(img)


def rays():
    """Light beams fanning out behind the winner, tinted and turned in game."""
    def alpha(r, a):
        beam = np.clip((np.cos(a * 14) - 0.2) * 3, 0, 1)
        return beam * np.clip((1 - r) / 0.6, 0, 1) * np.clip(r / 0.12, 0, 1)
    return radial(1024, alpha)


def tumbleweed():
    """A scraggly ball of dry, forked twigs with gaps to see through: all that turns up to a draw."""
    size = 384
    img = canvas(size)
    d = ImageDraw.Draw(img)
    rng = random.Random(11)
    centre = size * SS / 2
    reach = 0.42 * size * SS
    tans = [(150, 104, 56, 255), (190, 140, 76, 255), (232, 192, 116, 255)]

    def point(radius, angle):
        return (centre + math.cos(angle) * radius * reach, centre + math.sin(angle) * radius * reach)

    def stroke(points, width, colour):
        d.line(points, fill=colour, width=int(width * SS), joint="curve")
        h = width * SS / 2
        for x, y in (points[0], points[-1]):
            d.ellipse([x - h, y - h, x + h, y + h], fill=colour)

    def twig(points, width, colour):
        stroke(points, width * 1.35 + 5, INK)
        stroke(points, width * 1.35, colour)

    def fork(x, y, heading, length, width, colour):
        """A crooked branch that splits into smaller ones."""
        points = [(x, y)]
        for _ in range(3):
            heading += rng.uniform(-0.6, 0.6)
            x, y = x + math.cos(heading) * length / 3, y + math.sin(heading) * length / 3
            # Tips that stray too far are bent back, which keeps the ball roughly round
            stray = math.hypot(x - centre, y - centre) / reach
            if stray > 1.08:
                x, y = centre + (x - centre) * 1.08 / stray, centre + (y - centre) * 1.08 / stray
            points.append((x, y))
        twig(points, width, colour)
        if width > 3.4:
            for side in (-1, 1):
                fork(*points[rng.choice((2, 3))], heading + side * rng.uniform(0.5, 1.2),
                     length * 0.62, width * 0.68, colour)

    # A few long hoops hold it together
    def hoop(colour):
        start, sweep = rng.uniform(0, 2 * math.pi), rng.uniform(2.6, 4.2)
        radius, tilt = rng.uniform(0.78, 0.98), rng.uniform(-0.12, 0.12)
        twig([point(radius + tilt * k / 6 + rng.uniform(-0.05, 0.05), start + sweep * k / 10)
              for k in range(11)], 5.0, colour)

    # Back to front, darker to lighter, with branches crossing from every side
    for colour in tans:
        hoop(colour)
        hoop(colour)
        for i in range(6):
            angle = i * 2 * math.pi / 6 + rng.uniform(-0.5, 0.5)
            x, y = point(rng.uniform(0.55, 0.9), angle)
            heading = angle + math.pi + rng.uniform(-1.0, 1.0)  # inwards and across
            fork(x, y, heading, reach * rng.uniform(0.8, 1.15), rng.uniform(5.0, 6.5), colour)
        for _ in range(8):  # ragged ends poking out of the rim
            angle = rng.uniform(0, 2 * math.pi)
            bend = angle + rng.uniform(-0.9, 0.9)
            twig([point(0.82, angle), point(0.98, angle + 0.08), point(rng.uniform(1.08, 1.16), bend)], 3.2, colour)
    return shrink(img)


def main():
    for name, style in STYLES.items():
        body = bey_body(name, style)
        save(body, ART / "Beys" / f"{name}Body.png")
        save(spin_blur(body, 360 / style["blades"] * 0.6), ART / "Beys" / f"{name}Blur.png")
        save(silhouette(body), ART / "Beys" / f"{name}Flash.png")
        save(spirit(name), ART / "Beys" / f"{name}Spirit.png")
        save(seal(name), ART / "Beys" / f"{name}Seal.png")
    save(aura(), ART / "Beys" / "Aura.png")
    save(streaks(), ART / "Beys" / "Streaks.png")
    save(wind(), ART / "Beys" / "Wind.png")
    save(glow(), ART / "Beys" / "Glow.png")
    save(burst(), ART / "Beys" / "Burst.png")
    save(corona(), ART / "Beys" / "Corona.png")
    save(glint(), ART / "Beys" / "Glint.png")
    save(gloss(), ART / "Beys" / "Gloss.png")
    save(shadow(), ART / "Beys" / "Shadow.png")
    save(ember(), ART / "Beys" / "Ember.png")
    cracks()
    vignette()
    arrow()
    save(arena_floor(), ART / "Arena" / "Floor.png")
    save(wall(False), ART / "Arena" / "WallHorizontal.png")
    save(wall(True), ART / "Arena" / "WallVertical.png")
    save(podium(), ART / "UI" / "Podium.png")
    save(rays(), ART / "UI" / "Rays.png")
    save(tumbleweed(), ART / "UI" / "Tumbleweed.png")


if __name__ == "__main__":
    main()
