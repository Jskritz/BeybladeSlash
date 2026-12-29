"""Draws the game's original cel-shaded art into Assets/. Needs Pillow and numpy.

Run from anywhere: python generate_art.py
Unity import settings (.meta files) are kept, so re-running only replaces the pictures.
"""
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

ASSETS = Path(__file__).resolve().parents[2] / "Assets"
ART = ASSETS / "Art"
SS = 4            # supersampling for clean edges
BEY = 512         # bey texture size; the blade tips touch its edges
INK = (14, 12, 28, 255)

# Looks only: both beys have the same size and rules
STYLES = {
    "Crimson": dict(blades=3, main=(224, 38, 52), shade=(140, 14, 46), lite=(255, 118, 84),
                    accent=(255, 196, 40), core=(255, 232, 120), sweep=0.55, notch=True),
    "Azure": dict(blades=4, main=(26, 116, 232), shade=(14, 58, 150), lite=(92, 196, 255),
                  accent=(226, 244, 255), core=(130, 255, 240), sweep=0.38, notch=False),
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


def bey_body(style):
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

    # Original emblem: a pinwheel of fangs around a gem
    disc(d, 0.24, (30, 26, 56), INK, 7)
    for b in range(n):
        a = b * step
        poly(d, [polar(0.05, a - 0.5), polar(0.21, a + 0.15), polar(0.16, a + 0.75),
                 polar(0.09, a + 0.3)], style["core"], 3)
    disc(d, 0.075, style["accent"], INK, 5)
    disc(d, 0.03, (255, 255, 255))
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
        body = bey_body(style)
        save(body, ART / "Beys" / f"{name}Body.png")
        save(spin_blur(body, 360 / style["blades"] * 0.6), ART / "Beys" / f"{name}Blur.png")
        save(silhouette(body), ART / "Beys" / f"{name}Flash.png")
    save(aura(), ART / "Beys" / "Aura.png")
    save(streaks(), ART / "Beys" / "Streaks.png")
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
