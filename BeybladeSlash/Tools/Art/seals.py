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


def tiger_face(a, cy, k):
    """The roaring head, face on, k times the size of the drawing, centred at height cy."""
    def P(pts): return [(x*k, y*k + cy) for x, y in pts]
    a.mpoly(P([(0,62),(26,58),(40,72),(66,82),(68,52),(60,40),(76,22),(68,16),(92,-6),(72,-10),(82,-36),(58,-34),(60,-58),(38,-54),(28,-80),(0,-92)]))
    a.mpoly(P([(46,62),(60,72),(60,52)]), C)
    a.mpoly(P([(10,14),(44,30),(38,12),(18,6)]), C); a.mpoly(P([(19,13),(30,18),(27,10)]))
    for tri in ([(0,34),(7,62),(0,58)], [(10,36),(32,56),(18,38)], [(44,6),(76,11),(48,-4)], [(48,-12),(82,-24),(48,-23)], [(40,-28),(60,-48),(34,-35)]):
        a.mpoly(P(tri), C)
    a.poly(P([(-13,-4),(13,-4),(0,-19)]), C); a.poly(P([(-2.5,-17),(2.5,-17),(2.5,-29),(-2.5,-29)]), C)
    a.poly(P([(0,-26),(34,-36),(25,-66),(0,-76),(-25,-66),(-34,-36)]), C)
    a.mpoly(P([(9,-29),(23,-33),(15,-54)])); a.mpoly(P([(7,-69),(18,-64),(13,-48)]))


def tiger_ring(a):
    """Head at the top, both forelegs wrapped round the blade, claws meeting below it."""
    for side in (1, -1):
        def M(p): return (p[0]*side, p[1])
        leg = [M(polar(64, d)) for d in (122, 150, 180, 208, 228, 242)]
        taper(a, leg, [34, 32, 27, 23, 20, 19])
        for d, w in ((145, 9), (174, 8.5), (203, 8), (224, 6)):  # stripes, from the outside in
            taper(a, [M(polar(86, d-6)), M(polar(70, d+2)), M(polar(56, d+4))], [w, w*0.6, 0.2], C)
        for d, reach in ((143, 108), (172, 104), (201, 96)):   # ragged flame-like fur off the back
            taper(a, [M(polar(72, d-9)), M(polar(90, d-1)), M(polar(reach, d+17))], [2, 17, 9, 0.3])
        for d in (160, 189, 214):                               # and from the inside out
            taper(a, [M(polar(45, d-4)), M(polar(58, d+2)), M(polar(66, d+4))], [6.5, 3.5, 0.2], C)
        px, py = M(polar(65, 249))
        a.dot((px, py), 17.5, 0)
        a.dot((px, py), 14.5)
        for turn in (-7, 7):                                    # toes
            taper(a, [(px + side*turn*0.5, py + turn*0.2 + 1), (px + side*(8 + abs(turn)*0.2), py + turn*1.25)], [0.3, 3], C)
        for dy in (-9, 0, 9):
            taper(a, [(px + side*10, py + dy), (px + side*18, py + dy*1.2), (px + side*22, py + dy*1.1 + 6)], [6.5, 4.5, 0.3])
    a.dot((0, 74), 43, 0)
    tiger_face(a, 76, 0.47)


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
    times = order(art.paths)
    return Image.merge("RGBA", (times, times, times, art.img.resize((SIZE, SIZE), Image.LANCZOS)))
