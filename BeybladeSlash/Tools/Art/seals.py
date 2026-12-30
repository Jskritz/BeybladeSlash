"""The beasts as coiled rings round their beys, inked stroke by stroke as a power is unleashed.

Each picture is white-on-nothing in its alpha, tinted in game. Its red channel says when each part is
drawn, from 0 first to 1 last, and BeastInk.shader reveals it in that order.
"""
import math

from PIL import Image, ImageChops, ImageDraw, ImageFilter

SIZE, SS = 512, 4
N = SIZE * SS
W, C = 255, 0                  # white, cut
STROKES = 0.55                 # the last stroke starts this far through the drawing
FIT = {"Tiger": 0.88}          # drawings shrunk to sit at the same size as the others


class Art:
    """A drawing in units of -116..116 with y up, which remembers the strokes that made it."""

    def __init__(s):
        s.img = Image.new("L", (N, N), 0)
        s.d = ImageDraw.Draw(s.img)
        s.paths = []

    def at(s, p): return ((116 + p[0]) * N / 232, (116 - p[1]) * N / 232)
    def u(s, v): return v * N / 232
    def poly(s, pts, fill=W, ink=True):
        s.d.polygon([s.at(p) for p in pts], fill=fill)
        if ink and fill: s.rec(list(pts) + [pts[0]], 9)
    def mpoly(s, pts, fill=W):
        s.poly(pts, fill); s.poly([(-x, y) for x, y in pts], fill)
    def dot(s, p, r, fill=W):
        x, y = s.at(p); r = s.u(r); s.d.ellipse([x-r, y-r, x+r, y+r], fill=fill)
    def rec(s, pts, w):
        s.paths.append([w, [[round(x, 1), round(y, 1)] for x, y in pts]])

def spline(pts, n=40):
    if len(pts) == 2: n = 80
    e = [pts[0]] + list(pts) + [pts[-1]]; out = []
    for i in range(1, len(e) - 2):
        a, b, c, d = e[i-1:i+3]
        for k in range(n):
            t = k / n
            out.append(tuple(0.5*(2*b[j] + (c[j]-a[j])*t + (2*a[j]-5*b[j]+4*c[j]-d[j])*t*t + (3*b[j]-a[j]-3*c[j]+d[j])*t**3) for j in (0, 1)))
    out.append(pts[-1]); return out

def lerpw(widths, t):
    k = t * (len(widths) - 1); i = min(int(k), len(widths) - 2); f = k - i
    return widths[i] + (widths[i+1] - widths[i]) * f

def normals(p):
    out = []
    for i in range(len(p)):
        a, b = p[max(i-1, 0)], p[min(i+1, len(p)-1)]
        dx, dy = b[0]-a[0], b[1]-a[1]; l = math.hypot(dx, dy) or 1
        out.append((-dy/l, dx/l))
    return out

def taper(a, pts, widths, fill=W, ink=True):
    """A smooth band through pts whose width runs through the list of widths."""
    p = spline(pts); ns = normals(p); m = len(p) - 1
    for i in range(m):
        w0, w1 = lerpw(widths, i/m)/2, lerpw(widths, (i+1)/m)/2
        (x, y), (nx, ny), (X, Y), (mx, my) = p[i], ns[i], p[i+1], ns[i+1]
        a.d.polygon([a.at((x+nx*w0, y+ny*w0)), a.at((X+mx*w1, Y+my*w1)), a.at((X-mx*w1, Y-my*w1)), a.at((x-nx*w0, y-ny*w0))], fill=fill)
        a.dot(p[i], w0*0.96, fill)
    if ink and fill: a.rec(p[::6] + [p[-1]], max(widths) + 3)

def blade(a, pts, w, fill=W):
    taper(a, pts, [0.3, w, w*0.85, w*0.45, 0.2], fill)

def mblade(a, pts, w, fill=W):
    blade(a, pts, w, fill); blade(a, [(-x, y) for x, y in pts], w, fill)

def mtaper(a, pts, widths, fill=W):
    taper(a, pts, widths, fill); taper(a, [(-x, y) for x, y in pts], widths, fill)

def polar(r, deg): return (r*math.cos(math.radians(deg)), r*math.sin(math.radians(deg)))
def arc(r, a0, a1, n=12): return [polar(r, a0 + (a1-a0)*i/(n-1)) for i in range(n)]


def dragon_ring(a):
    body = arc(70, 118, 425, 24)
    taper(a, body, [1, 10, 17, 22, 24])
    for i in range(3, 22):
        ang = 118 + i*(425-118)/24; h = 6 + 16*i/22
        a.poly([polar(78, ang-6), polar(80+h, ang-9), polar(78+h*0.4, ang+2), polar(77, ang+6)])
    for i in range(4, 22):
        ang = 118 + i*(425-118)/24
        taper(a, [polar(68, ang-5), polar(62, ang+2), polar(68, ang+8)], [0.5, 2.6, 0.5], C)
    head = [(30,56),(14,72),(-8,80),(-32,74),(-52,66),(-50,58),(-30,60),(-14,56),(-36,48),(-48,38),(-40,34),(-20,40),(2,42),(22,46),(40,44)]
    a.poly(head)
    taper(a, [(12,70),(30,92),(52,94),(72,104)], [10,7,4,0.3])
    taper(a, [(22,66),(48,76),(68,72),(86,82)], [9,6,3,0.3])
    taper(a, [(38,86),(34,100),(40,108)], [5,3,0.3])
    taper(a, [(-46,66),(-70,68),(-82,56),(-76,44),(-68,50)], [4,3,2,1,0.3])
    taper(a, [(-44,38),(-58,22),(-52,8)], [3,2,0.3])
    a.poly([(-12,70),(6,68),(-2,62)], C); a.dot((-3,66.5), 1.8)
    for x in (-42,-34,-26): a.poly([(x-3,59),(x,51),(x+3,59)])


def tiger_ring(a):
    """Face on: the whole head is the ring, and the bey sits in its roaring mouth."""
    def M(pts, s): return [(x*s, y) for x, y in pts]
    head = [(0,108),(18,101),(34,104),(60,116),(74,92),(69,72),(90,66),(73,48),(103,30),(74,20),(105,-4),(73,-12),
            (98,-36),(69,-40),(82,-66),(54,-62),(61,-89),(37,-79),(28,-104),(14,-89),(0,-108)]
    a.poly(head + [(-x, y) for x, y in reversed(head[1:-1])])
    mouth = [(0,45),(14,56),(34,56),(52,40),(64,18),(65,-14),(56,-44),(38,-64),(16,-72),(0,-74)]
    mouth = spline(mouth, 8)
    a.poly(mouth + [(-x, y) for x, y in reversed(mouth[1:-1])], C)
    for s in (1, -1):
        a.poly(M([(50,103),(65,107),(71,90),(68,80),(60,92)], s), C)                       # ears
        a.poly(M([(9,86),(22,91),(44,103),(40,88),(29,80),(16,80)], s), C)                 # eyes
        a.poly(M([(22,87),(28,90),(27,83),(22,82)], s))
        taper(a, M([(4,96),(18,103),(34,113)], s), [1, 5, 0.3], C)                          # brow
        for root, mid, tip, w in (((86,44),(72,38),(58,34),8), ((92,9),(78,7),(64,2),8),
                                  ((86,-48),(72,-38),(58,-31),8), ((60,-80),(52,-68),(44,-60),7)):
            taper(a, M([root, mid, tip], s), [w, w*0.6, 0.2], C)                            # stripes
        for p in ((19,68),(27,71),(24,63)): a.dot((p[0]*s, p[1]), 2.1, C)
        # fangs, rooted in the jaws and curving in toward the bey
        for base0, bulge, tip, back, base1 in (((22,56),(21,34),(27,8),(39,30),(43,54)),
                                               ((23,-66),(22,-47),(28,-23),(38,-44),(42,-61))):
            edge = spline([base0, bulge, tip], 12) + spline([tip, back, base1], 12)
            taper(a, M(edge, s), [6, 6], C)
            a.poly(M(edge, s))
        for x, y0, y1 in ((6,48,36), (16,55,43), (7,-72,-58), (19,-69,-55)):
            a.poly(M([(x-5,y0),(x,y1),(x+5,y0+1)], s))
        for x, y, X, Y in ((53,39,44,30), (58,-32,47,-28)):
            a.poly([(x*s, y+6), (X*s, Y), (x*s+2*s, y-6)])
    a.poly([(-15,78),(15,78),(5,66),(0,63),(-5,66)], C)                                     # nose
    taper(a, [(0,64),(0,50)], [3, 3], C)
    taper(a, [(0,112),(0,90)], [8, 0.3], C)


def bird_ring(a):
    for i in range(8):
        t = i/7; ang = 252 - t*118
        root, mid, tip = polar(52, ang+16), polar(76 + 10*t, ang+4), polar(76 + 34*t, ang-17)
        for side in (1, -1):
            blade(a, [(side*x, y) for x, y in (root, mid, tip)], 17 - 3*t)
    mtaper(a, arc(54, 262, 112, 9), [6, 12, 16, 10, 3])
    a.poly([(-12,44),(-4,70),(6,80),(16,72),(34,66),(18,60),(12,42),(0,36)])
    a.dot((3,70), 10); a.poly([(2,71),(11,73),(6,68)], C)
    for p in ([(0,78),(-6,94),(-20,102),(-30,94)], [(4,80),(4,98),(12,110)], [(8,77),(18,92),(30,96)]):
        taper(a, p, [6,4,2,0.3]); a.dot(p[-1], 3.6)
    for dx, reach, w in ((0,108,13), (26,100,10), (-26,100,10)):
        taper(a, [(dx*0.3,-44), (dx*0.9,-66), (dx*0.3,-86), (dx*1.3,-reach)], [w*0.6, w, w*0.7, 0.5])
        a.dot((dx*1.02,-reach+17), 6); a.dot((dx*1.02,-reach+17), 2.4, C)


def tortoise_ring(a):
    for side in (1, -1):
        for ang, reach in ((28, 1), (-42, 0.96)):          # four stubby legs, clawed
            d = ang if side == 1 else 180 - ang
            base, knee, foot = polar(58, d), polar(82*reach, d), polar(90*reach, d - 9*side if ang > 0 else d - 6*side)
            taper(a, [base, knee, foot], [26, 26, 24]); a.dot(foot, 12)
            for k in (-17, 0, 17):
                an = math.degrees(math.atan2(foot[1], foot[0])) + k*0.55
                blade(a, [polar(94*reach, an), polar(104*reach, an + k*0.05), polar(112*reach, an + k*0.1)], 6.5)
    taper(a, [(0,-62), (2,-86), (-4,-104)], [20, 10, 0.4])   # tail
    a.dot((0,0), 74, 0)                                        # a clear gap round the shell
    a.dot((0,0), 70); a.dot((0,0), 61, 0); a.dot((0,0), 57); a.dot((0,0), 37, 0)
    a.rec(arc(65.5, 90, 450, 40), 11); a.rec(arc(47, 90, 450, 40), 23)
    for i in range(8):                                         # eight plates round the shell
        ang = 22.5 + 45*i
        taper(a, [polar(36, ang), polar(58, ang)], [4.4, 4.4], 0)
        mid = 45*i
        a.d.line([a.at(polar(44, mid-9)), a.at(polar(51, mid)), a.at(polar(44, mid+9))], fill=0, width=int(a.u(2.6)), joint='curve')
    for i in range(20):
        ang = 9 + 18*i
        taper(a, [polar(59, ang), polar(71, ang)], [2.6, 2.6], 0)
    a.dot((0,86), 27, 0)                                       # head, over the shell's rim
    a.mpoly([(0,112),(11,110),(21,100),(24,86),(18,72),(13,60),(0,58)])
    for side in (1, -1):
        a.dot((side*13, 92), 6.2, 0); a.dot((side*12.5, 92), 2.8)
        a.dot((side*4, 106), 1.7, 0)
    taper(a, [(-14,101), (0,98), (14,101)], [1.6, 2.8, 1.6], 0)


def order(paths):
    """When each pixel is inked: along every stroke, each starting a little after the one before."""
    times = Image.new("L", (SIZE, SIZE), 255)
    d = ImageDraw.Draw(times)
    segments = []
    for i, (width, points) in enumerate(paths):
        start = STROKES * i / len(paths)
        pixels = [((116 + x) * SIZE / 232, (116 - y) * SIZE / 232) for x, y in points]
        for k in range(len(pixels) - 1):
            t = start + (1 - STROKES) * k / (len(pixels) - 1)
            segments.append((t, pixels[k], pixels[k + 1], int(width * SIZE / 232) + 2))
    for t, a, b, width in sorted(segments, reverse=True):  # the earliest ink wins where strokes cross
        d.line([a, b], fill=int(t * 254), width=width)
        d.ellipse([b[0] - width / 2, b[1] - width / 2, b[0] + width / 2, b[1] + width / 2], fill=int(t * 254))
    # Anything no stroke passed over is inked with its nearest neighbour
    for _ in range(64):
        grown = times.filter(ImageFilter.MinFilter(5))
        times = Image.composite(grown, times, times.point(lambda v: 255 if v == 255 else 0))
    return times


def seal(name):
    art = Art()
    globals()[name.lower() + "_ring"](art)
    picture = Image.merge("RGBA", [order(art.paths)] * 3 + [art.img.resize((SIZE, SIZE), Image.LANCZOS)])
    side = round(SIZE * FIT.get(name, 1))
    fitted = Image.new("RGBA", (SIZE, SIZE), (255, 255, 255, 0))
    fitted.paste(picture.resize((side, side), Image.LANCZOS), ((SIZE - side) // 2,) * 2)
    return fitted
