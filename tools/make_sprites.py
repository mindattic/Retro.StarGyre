"""Draws StarGyre's enemy sprite atlas (RSG-T90, redrawn as military hardware and predators in RSG-T181): original art,
made here and nowhere else.

Each enemy is a stack of solid parts (armour plates, tubes, chitin shells, jointed limbs) laid out in a unit cell, +Y
toward the tunnel's centre and -Y toward the player, so guns and jaws point down. Every part is a height field with its
own surface (metal or hide, roughness, wear, panel seams). The stack is lit like a small model: a key light with cast
shadows, a cool rim, a studio reflection for the metal, occlusion in the gaps and glow only from what is really lit.
Four frames each, looping.

    python tools/make_sprites.py            writes Assets/Resources/Sprites/enemies-00.png
    python tools/make_sprites.py --sheet X  also writes a labelled sheet of every frame to X
    python tools/make_sprites.py --look X   writes only a check sheet of every kind over dark, mid and bright skies, large
                                            and at the size it has in play
    python tools/make_sprites.py --only Drone,Bat --look X     the same for a few kinds

The atlas order is ORDER below; Art/SpriteKit.cs reads the same order from the EnemyKind enum.
"""
import os
import sys
import zlib
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image, ImageDraw

CELL, SS, FRAMES, COLS = 256, 2, 4, 16
N = CELL * SS
PX = 2 / N
TAU = np.pi * 2
ax = (np.arange(N) + 0.5) / N * 2 - 1
X, Y = np.meshgrid(ax, -ax)

# Must match EnemyKind in Assets/Scripts/Play/Enemy.cs.
ORDER = ["Drone", "Weaver", "Gunner", "Bruiser", "Satellite", "SatelliteCore", "Gold", "Bat",
         "Whale", "Angler", "Germ", "Bug", "Leech", "Pincer", "Claw", "Crane",
         "Turret", "Scrap", "Frost", "Glacier", "Ember", "Magmite", "Wasp", "Spore",
         "Sentry", "Mech", "Guard", "Mine",
         "Cog", "Welder", "Racer", "Enforcer", "Wisp", "Hulk", "Prism", "Mirror", "Shade", "Herald"]

# These turn on their axis in play (Spin in EnemyArt.cs), so their light comes from the front and turns with nothing.
SPINNERS = {"Weaver", "SatelliteCore", "Germ", "Frost", "Mine", "Cog"}

def lin(h):
    """A hex colour in linear light."""
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]) ** 2.2

def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)

_f = np.fft.rfftfreq(N)[None, :] ** 2 + np.fft.fftfreq(N)[:, None] ** 2

def blur(v, sigma):
    if v.ndim == 3:
        return np.stack([blur(v[..., i], sigma) for i in range(v.shape[2])], -1)
    return np.fft.irfft2(np.fft.rfft2(v) * np.exp(-2 * (np.pi * sigma) ** 2 * _f), s=(N, N))

def _noise(seed, sigmas):
    """Seamless cloud noise, about 0..1."""
    r = np.random.default_rng(seed)
    out = np.zeros((N, N))
    for i, sg in enumerate(sigmas):
        n = blur(r.standard_normal((N, N)), sg)
        out += n / n.std() * 0.6 ** i
    return np.clip(0.5 + out / out.std() * 0.22, 0, 1)

CLOUD, GRAIN = _noise(1, (40, 18, 8)), _noise(2, (5, 2.2))

class Mat:
    """A surface: colour, how metallic, how rough, how worn at the edges, how dirty, how bumpy, and its own light."""
    def __init__(self, color, metal=0.0, rough=0.5, wear=0.0, grime=0.3, bump=0.0, glow=0.0, clear=0.0):
        self.hex, self.col = color, lin(color)
        self.metal, self.rough, self.wear, self.grime, self.bump, self.glow, self.clear = metal, rough, wear, grime, bump, glow, clear

def paint(c, wear=0.55, rough=0.42):
    return Mat(c, 0.35, rough, wear, 0.45, 0.0015)

def steel(c="8b929e", rough=0.3):
    return Mat(c, 0.95, rough, 0.25, 0.4, 0.0004)

def chitin(c, rough=0.27):
    return Mat(c, 0.15, rough, 0.0, 0.4, 0.0018)

def hide(c, rough=0.5):
    return Mat(c, 0.05, rough, 0.0, 0.5, 0.0042)

def crystal(c, rough=0.1):
    return Mat(c, 0.05, rough, 0.0, 0.1, 0.002, 0.0, 1.0)

def lit(c, glow=1.6):
    return Mat(c, 0, 0.6, 0, 0, 0, glow)

GUN, IRON, DARK, BONE = steel("565c68", 0.34), steel("3a3f4a", 0.4), Mat("14161c", 0.4, 0.55, 0.1, 0.3), chitin("cfc4a6", 0.35)
SHOT = "ff4a7c"         # what an enemy's gun muzzle glows: the colour of its shots

# ---- outlines
def flip(pts):
    return [(-x, y) for x, y in pts]

def both(half):
    """A symmetrical outline from its right-hand side, listed top to bottom."""
    return list(half) + [(-x, y) for x, y in reversed(half) if abs(x) > 1e-6]

def soft(pts, n=7):
    """The same outline as a smooth closed curve through its points."""
    p, out = np.asarray(pts, float), []
    k = len(p)
    for i in range(k):
        a, b, c, d = p[i - 1], p[i], p[(i + 1) % k], p[(i + 2) % k]
        for t in np.arange(n) / n:
            out.append(tuple(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    return out

def turn(pts, deg, cx=0.0, cy=0.0):
    a = np.radians(deg)
    c, s = np.cos(a), np.sin(a)
    return [(cx + (x - cx) * c - (y - cy) * s, cy + (x - cx) * s + (y - cy) * c) for x, y in pts]

def move(pts, dx, dy):
    return [(x + dx, y + dy) for x, y in pts]

def rect(x, y, w, h, rot=0.0):
    return turn([(x - w / 2, y - h / 2), (x + w / 2, y - h / 2), (x + w / 2, y + h / 2), (x - w / 2, y + h / 2)], rot, x, y)

def gon(x, y, r, sides, rot=0.0):
    return [(x + r * np.cos(np.radians(rot) + i * TAU / sides), y + r * np.sin(np.radians(rot) + i * TAU / sides)) for i in range(sides)]

def pol(r, deg):
    a = np.radians(deg)
    return r * np.cos(a), r * np.sin(a)

def bow(p0, p1, bend, n=9):
    """Points along an arc from p0 to p1, bent sideways by a share of its length."""
    (x0, y0), (x1, y1) = p0, p1
    t = np.linspace(0, 1, n)
    b = 4 * t * (1 - t) * bend
    return [(x0 + (x1 - x0) * a - (y1 - y0) * q, y0 + (y1 - y0) * a + (x1 - x0) * q) for a, q in zip(t, b)]

class Canvas:
    def __init__(self, name):
        self.seed = zlib.crc32(name.encode())
        self.spin = name in SPINNERS
        self.z = np.full((N, N), -9.0)
        self.col, self.nrm, self.emi = np.zeros((N, N, 3)), np.zeros((N, N, 3)), np.zeros((N, N, 3))
        self.nrm[..., 2] = 1
        self.rough, self.metal, self.clear = np.full((N, N), 0.5), np.zeros((N, N)), np.zeros((N, N))
        self.id = np.zeros((N, N), int)
        self.count = 0

    def _win(self, xs, ys, pad):
        c0, c1 = int((min(xs) - pad + 1) / PX), int((max(xs) + pad + 1) / PX) + 2
        r0, r1 = int((1 - max(ys) - pad) / PX), int((1 - min(ys) + pad) / PX) + 2
        return slice(max(r0, 0), max(min(r1, N), 2)), slice(max(c0, 0), max(min(c1, N), 2))

    def _cloth(self, v, w, cx, cy):
        """A piece of noise that belongs to this part and travels with it."""
        r = (self.seed + self.count * 7919) % 100003
        return np.take(np.take(v, (np.arange(w[0].start, w[0].stop) + r % 499 + int(cy / PX)) % N, 0),
                       (np.arange(w[1].start, w[1].stop) + r % 503 - int(cx / PX)) % N, 1)

    def _put(self, w, d, h, m, cx, cy, edge=0.05, dark=None, tint=None):
        """Lays one part into the stack. d: how far inside its outline; h: its height; dark: seams and grooves 0..1."""
        self.count += 1
        cloud, grain = self._cloth(CLOUD, w, cx, cy), self._cloth(GRAIN, w, cx, cy)
        h = h + (grain - 0.5) * m.bump * 2 + (cloud - 0.5) * m.bump * 2
        if dark is not None:
            h = h - dark * 0.014
        gy, gx = np.gradient(h, PX)
        n = np.stack([-gx, gy, np.ones_like(h)], -1)
        n /= np.linalg.norm(n, axis=-1, keepdims=True)
        col = np.broadcast_to(m.col, h.shape + (3,)).copy()
        if tint is not None:
            col *= tint[..., None]
        rough, metal = np.full(h.shape, m.rough), np.full(h.shape, m.metal)
        dirt = m.grime * smooth(0.45, 0.85, cloud)
        col *= (1 - 0.6 * dirt)[..., None]
        rough = np.clip(rough + dirt * 0.25 + (grain - 0.5) * 0.12 * min(1, m.rough * 3), 0.06, 1)
        if m.wear:
            # Paint rubs through to bare metal along the edges first.
            bare = smooth(0.66, 0.80, grain * 0.62 + cloud * 0.22 + np.clip(1 - d / edge, 0, 1) * 0.42 * (0.5 + m.wear)) * m.wear
            col += (np.array([0.34, 0.34, 0.35]) - col) * bare[..., None]
            metal += (1 - metal) * bare
            rough += (0.32 - rough) * bare
        if dark is not None:
            col *= (1 - 0.8 * dark)[..., None]
        keep = (d > 0) & (h > self.z[w])
        self.z[w][keep] = h[keep]
        self.col[w][keep], self.nrm[w][keep] = col[keep], n[keep]
        self.emi[w][keep] = (col * m.glow)[keep]
        self.rough[w][keep], self.metal[w][keep] = rough[keep], metal[keep]
        self.clear[w][keep] = m.clear
        self.id[w][keep] = self.count

    @staticmethod
    def _poly(pts, x, y):
        """Distance to a polygon's outline (inside positive), and the place along its nearest side."""
        inside, best, along = np.zeros(x.shape, bool), np.full(x.shape, 9.0), np.zeros(x.shape)
        k = len(pts)
        run = 0.0
        for i in range(k):
            (x0, y0), (x1, y1) = pts[i], pts[(i + 1) % k]
            ex, ey = x1 - x0, y1 - y0
            L = np.hypot(ex, ey) + 1e-9
            t = np.clip(((x - x0) * ex + (y - y0) * ey) / (L * L), 0, 1)
            q = np.hypot(x - x0 - ex * t, y - y0 - ey * t)
            m = q < best
            best = np.where(m, q, best)
            along = np.where(m, run + t * L, along)
            run += L
            if y0 != y1:
                inside ^= ((y0 > y) != (y1 > y)) & (x < ex * (y - y0) / ey + x0)
        return np.where(inside, best, -best), along

    def plate(self, pts, m, z=0.0, h=0.06, bevel=0.035, dome=0.0, tilt=(0, 0), panel=0.0, rot=0.0, rivets=0.0, inset=0.0, seams=(), ridge=0.0):
        """An armour plate or shell. dome swells it; panel tiles it; rivets run round its edge; seams are cut lines."""
        pts = [(float(a), float(b)) for a, b in pts]
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]
        w = self._win(xs, ys, 0.02)
        x, y = X[w], Y[w]
        if x.size == 0:
            return
        d, along = self._poly(pts, x, y)
        cx, cy = sum(xs) / len(xs), sum(ys) / len(ys)
        e = np.clip(d / bevel, 0, 1)
        H = z + h * e + (x - cx) * tilt[0] + (y - cy) * tilt[1]
        if dome:
            top = max(d.max(), 1e-3)
            H = H + dome * np.sqrt(np.clip(1 - (1 - np.clip(d / top, 0, 1)) ** 2, 0, 1))
        dark, tint = np.zeros(x.shape), np.ones(x.shape)
        if panel:
            a, panel = np.radians(rot), panel * 1.45
            u, v = ((x - cx) * np.cos(a) + (y - cy) * np.sin(a)) / panel, (-(x - cx) * np.sin(a) + (y - cy) * np.cos(a)) / panel * 1.35
            row = np.floor(v)
            chance = lambda p, q: np.modf(np.abs(np.sin(p * 12.9898 + q * 78.233 + self.count) * 43758.5453))[0]
            # Rows of odd-length panels: each row starts somewhere else, and some joints are welded shut.
            u = u * (0.6 + 0.7 * chance(row, 3.0)) + chance(row, 9.0)
            cell = np.floor(u)
            left, right = chance(row, cell + 40) > 0.4, chance(row, cell + 41) > 0.4
            own = np.where(left, cell, cell - 1)
            tint = 0.84 + 0.26 * chance(row, own)
            g = np.minimum(np.minimum(np.where(left, u - cell, 9), np.where(right, 1 - u + cell, 9)) * panel, np.minimum(v - row, 1 - v + row) * panel / 1.35)
            dark = np.maximum(dark, 0.75 * (1 - smooth(0.002, 0.008, g)))
        if inset:
            dark = np.maximum(dark, 1 - smooth(0.004, 0.011, np.abs(d - inset)))
        for x0, y0, x1, y1 in seams:
            ex, ey = x1 - x0, y1 - y0
            t = np.clip(((x - x0) * ex + (y - y0) * ey) / (ex * ex + ey * ey + 1e-9), 0, 1)
            dark = np.maximum(dark, 1 - smooth(0.005, 0.013, np.hypot(x - x0 - ex * t, y - y0 - ey * t)))
        if rivets:
            q = np.hypot((along + rivets / 2) % rivets - rivets / 2, d - bevel - 0.022)
            H = H + 0.012 * np.sqrt(np.clip(1 - (q / 0.013) ** 2, 0, 1))
            dark = np.maximum(dark, 0.6 * (smooth(0.012, 0.015, q) - smooth(0.017, 0.022, q)))
        if ridge:
            H = H + 0.018 * np.abs(np.sin(d / ridge * np.pi))
        self._put(w, d, H, m, cx, cy, bevel * 1.5, dark, tint)

    def ell(self, x0, y0, rx, ry, m, z=0.0, rz=None, rot=0.0, ribs=0, facets=0.0):
        rz = min(rx, ry) if rz is None else rz
        r = max(rx, ry)
        w = self._win([x0 - r, x0 + r], [y0 - r, y0 + r], 0.02)
        a = np.radians(rot)
        dx, dy = X[w] - x0, Y[w] - y0
        u, v = (dx * np.cos(a) + dy * np.sin(a)) / rx, (-dx * np.sin(a) + dy * np.cos(a)) / ry
        q = 1 - np.sqrt(u * u + v * v)
        H = z + rz * np.sqrt(np.clip(1 - u * u - v * v, 0, 1))
        dark = None
        if ribs:
            p = np.abs(((v + 0.12 * (1 - u * u)) * ribs / 2) % 1 - 0.5) * 2
            H = H + 0.02 * np.sqrt(np.clip(1 - p ** 3, 0, 1))
            dark = 1 - smooth(0.0, 0.16, 1 - p)
        self._put(w, q * min(rx, ry), H, m, x0, y0, 0.05, dark)

    def rope(self, pts, r0, r1, m, z=0.0, z1=None, ribs=0.0, mid=None):
        """A limb, claw or tentacle along points, tapering from r0 to r1 (through mid); ribs: length of one segment."""
        z1 = z if z1 is None else z1
        p = np.asarray(pts, float)
        w = self._win(p[:, 0], p[:, 1], max(r0, r1, mid or 0) + 0.02)
        x, y = X[w], Y[w]
        L = np.hypot(*np.diff(p, axis=0).T)
        total, run = L.sum() + 1e-9, 0.0
        best, H, S = np.full(x.shape, -9.0), np.full(x.shape, -9.0), np.zeros(x.shape)
        for i in range(len(p) - 1):
            ex, ey = p[i + 1] - p[i]
            t = np.clip(((x - p[i, 0]) * ex + (y - p[i, 1]) * ey) / (L[i] ** 2 + 1e-9), 0, 1)
            f = (run + t * L[i]) / total
            r = r0 + (r1 - r0) * f if mid is None else np.where(f < 0.5, r0 + (mid - r0) * f * 2, mid + (r1 - mid) * (f * 2 - 1))
            if ribs:
                r = r * (0.86 + 0.2 * ((run + t * L[i]) / ribs % 1) ** 1.5)
            q = np.hypot(x - p[i, 0] - ex * t, y - p[i, 1] - ey * t)
            hh = z + (z1 - z) * f + np.sqrt(np.clip(r * r - q * q, 0, None))
            m1 = (r - q > best) if ribs == 0 else (np.where(r > q, hh, -8) > np.where(best > 0, H, -8))
            m1 = m1 | ((best <= 0) & (r - q > best))
            best, H, S = np.where(m1, r - q, best), np.where(m1, hh, H), np.where(m1, run + t * L[i], S)
            run += L[i]
        dark = None
        if ribs:
            g = S / ribs % 1
            dark = 0.8 * (1 - smooth(0.0, 0.16, np.minimum(g, 1 - g)))
        self._put(w, best, np.where(best > 0, H, z), m, p[0, 0], p[0, 1], 0.03, dark)

    def tube(self, x0, y0, x1, y1, r0, m, r1=None, z=0.0, bands=(), ribs=0):
        """A machined cylinder with flat ends. bands: (from, to, scale) collars along it; ribs: cooling fins."""
        r1 = r0 if r1 is None else r1
        big = max([1.0] + [b[2] for b in bands]) * max(r0, r1)
        w = self._win([x0, x1], [y0, y1], big + 0.02)
        x, y = X[w], Y[w]
        ex, ey = x1 - x0, y1 - y0
        L = np.hypot(ex, ey) + 1e-9
        t = ((x - x0) * ex + (y - y0) * ey) / (L * L)
        q = np.abs((x - x0) * ey - (y - y0) * ex) / L
        r = r0 + (r1 - r0) * np.clip(t, 0, 1)
        dark = np.zeros(x.shape)
        for a, b, k in bands:
            r = np.where((t > a) & (t < b), r * k, r)
            for e in (a, b):
                if 0.01 < e < 0.99:
                    dark = np.maximum(dark, 0.8 * (1 - smooth(0.004, 0.012, np.abs(t - e) * L)))
        if ribs:
            g = np.abs((t * ribs) % 1 - 0.5) * 2
            r = r * (1 - 0.16 * smooth(0.5, 0.9, g))
            dark = np.maximum(dark, 0.75 * smooth(0.55, 0.95, g))
        d = np.minimum(r - q, np.minimum(t, 1 - t) * L)
        self._put(w, d, z + np.sqrt(np.clip(r * r - q * q, 0, None)), m, x0, y0, 0.02, dark)

    def ring(self, x0, y0, r, wide, m, z=0.0, h=None, a0=0.0, sweep=360.0, ribs=0):
        h = wide / 2 if h is None else h
        w = self._win([x0 - r - wide, x0 + r + wide], [y0 - r - wide, y0 + r + wide], 0.02)
        dx, dy = X[w] - x0, Y[w] - y0
        d = wide / 2 - np.abs(np.hypot(dx, dy) - r)
        ang = (np.degrees(np.arctan2(dy, dx)) - a0) % 360
        dark = None
        if ribs:
            g = np.abs((ang / 360 * ribs) % 1 - 0.5) * 2
            dark = smooth(0.8, 0.95, g)
        if sweep < 360:
            d = np.where(ang < sweep, np.minimum(d, np.radians(np.minimum(ang, sweep - ang)) * r), -1)
        self._put(w, d, z + h * np.sqrt(np.clip(1 - (1 - np.clip(d / (wide / 2), 0, 1)) ** 2, 0, 1)), m, x0, y0, 0.02, dark)

    # ---- things set into the surface that is already there
    def decal(self, pts, m, sink=0.0, clip=True):
        pts = [(float(a), float(b)) for a, b in pts]
        w = self._win([p[0] for p in pts], [p[1] for p in pts], 0.03)
        if X[w].size == 0:
            return
        d, _ = self._poly(pts, X[w], Y[w])
        on = self.z[w] > -5
        a = (smooth(-0.004, 0.006, d) * on)[..., None]
        lip = (smooth(-0.022, 0.0, d) * on)[..., None] if sink else a * 0
        self.col[w] = self.col[w] * (1 - 0.75 * lip) * (1 - a) + m.col * a
        self.emi[w] = self.emi[w] * (1 - a) + m.col * m.glow * a
        self.rough[w] += (m.rough - self.rough[w]) * a[..., 0]
        self.metal[w] += (m.metal - self.metal[w]) * a[..., 0]
        if sink:
            # The upper lip throws shade, the lower lip catches light.
            self.nrm[w][..., 1] += np.exp(-(d / 0.012) ** 2) * on * np.sign(Y[w] - np.mean([p[1] for p in pts])) * -0.5
            self.nrm[w] /= np.linalg.norm(self.nrm[w], axis=-1, keepdims=True)

    def slit(self, x, y, wide, tall, color, rot=0.0, glow=1.8, at=None, part=0.4):
        """A sensor slit: a dark recess with a lit bar; at -1..1 puts a scanning bar part as wide as the recess along it."""
        self.decal(rect(x, y, wide, tall, rot), DARK, 1)
        a = np.radians(rot)
        k = 0.0 if at is None else at * (1 - part) / 2 * wide
        self.decal(rect(x + k * np.cos(a), y + k * np.sin(a), wide * (0.86 if at is None else part), tall * 0.5, rot), lit(color, glow))
        self.decal(rect(x + k * np.cos(a), y + k * np.sin(a), wide * (0.5 if at is None else part * 0.5), tall * 0.2, rot), lit("ffffff", glow))

    def eyes(self, x, y, wide, tall, color, rot=22, glow=1.8, slit=True):
        """A pair of narrow predator's eyes, slanting down to the middle."""
        for m in (-1, 1):
            lens = [(-wide / 2, 0), (-wide * .12, tall * .5), (wide / 2, tall * .28), (wide * .2, -tall * .42)]
            p = [(m * (x + a), y + b) for a, b in turn(lens, rot)]
            big = [(m * (x + a * 1.35), y + b * 1.7) for a, b in turn(lens, rot)]
            self.decal(big, DARK, 1)
            self.decal(p, lit(color, glow))
            if slit:
                self.decal(rect(m * x, y, wide * .09, tall * .9, m * (rot - 14)), DARK)

    def lamps(self, x, y, dx, dy, n, color="ffd9a0", w=0.022, h=0.03, glow=1.3):
        """A row of small lit windows."""
        for i in range(n):
            self.decal(rect(x + dx * i, y + dy * i, w, h), lit(color, glow))

    def vent(self, x, y, wide, tall, n, rot=0.0, color=None, glow=1.0):
        self.decal(rect(x, y, wide, tall, rot), DARK, 1)
        for i in range(n):
            q = turn([(x, y + (i + 0.5) / n * tall - tall / 2)], rot, x, y)[0]
            self.decal(rect(q[0], q[1], wide * 0.88, tall / n * 0.42, rot), lit(color, glow) if color else IRON)

    def stripes(self, pts, a, b, freq=11.0, lean=1.0):
        """Hazard bands over whatever lies inside an outline."""
        w = self._win([p[0] for p in pts], [p[1] for p in pts], 0.02)
        d, _ = self._poly(pts, X[w], Y[w])
        band = smooth(-0.12, 0.12, np.sin((X[w] * lean + Y[w]) * freq * np.pi))[..., None]
        k = (smooth(0, 0.008, d) * (self.z[w] > -5) * smooth(0.75, 0.5, GRAIN[w]))[..., None] * 0.9
        self.col[w] += (lin(a) * band + lin(b) * (1 - band) - self.col[w]) * k

    def scorch(self, x, y, r, strength=0.8):
        w = self._win([x - r, x + r], [y - r, y + r], 0.02)
        q = np.hypot(X[w] - x, Y[w] - y) / r + (CLOUD[w] - 0.5) * 1.1
        k = (1 - smooth(0.25, 1.0, q)) * strength
        self.col[w] *= (1 - 0.88 * k)[..., None]
        self.rough[w] += (0.8 - self.rough[w]) * k

    def cracks(self, lines, color, glow=2.0, wide=0.014):
        """Hot or bright fissures along bent lines."""
        for ln in lines:
            for (x0, y0), (x1, y1) in zip(ln, ln[1:]):
                w = self._win([x0, x1], [y0, y1], wide * 5)
                ex, ey = x1 - x0, y1 - y0
                t = np.clip(((X[w] - x0) * ex + (Y[w] - y0) * ey) / (ex * ex + ey * ey + 1e-9), 0, 1)
                q = np.hypot(X[w] - x0 - ex * t, Y[w] - y0 - ey * t) + (GRAIN[w] - 0.5) * wide * 1.5
                on = self.z[w] > -5
                self.col[w] *= (1 - 0.7 * (1 - smooth(wide, wide * 3, q)) * on)[..., None]
                self.emi[w] = np.maximum(self.emi[w], (lin(color) * glow) * ((1 - smooth(wide * 0.5, wide * 1.4, q)) * on)[..., None])

    # ---- hardware
    def gun(self, x, y0, y1, r, z=0.1, m=None, kick=0.0, color=SHOT, brake=True, hot=1.0):
        """A barrel pointing down at the player: sleeve, collars, muzzle brake and a lit bore. kick slides it back."""
        m = m or GUN
        y1 = y1 + kick
        self.tube(x, y0, x, y1, r, m, r * 0.86, z, ((0.0, 0.34, 1.32), (0.42, 0.47, 1.18)) + (((0.80, 1.0, 1.38),) if brake else ()))
        self.decal(rect(x, y1 + r * 0.62, r * 1.7, r * 0.5), DARK)
        self.decal(rect(x, y1 + r * 0.16, r * 1.5, r * 0.34), lit(color, 1.5 * hot))

    def jet(self, x, y, r, z=0.05, color="ff9a3c", glow=1.2):
        """An engine bell opening up toward the tunnel's centre."""
        self.tube(x, y - r * 1.1, x, y + r * 0.7, r * 0.8, IRON, r * 1.1, z, ((0.0, 0.25, 1.15),), 4)
        self.decal(rect(x, y + r * 0.56, r * 1.7, r * 0.26), lit(color, glow))

    def finish(self):
        b = 9 * SS          # a clear border, so nothing touches the next cell even two mips down
        for v in (self.z[:b], self.z[-b:], self.z[:, :b], self.z[:, -b:]):
            v[...] = -9
        mask = self.z > -5
        n, z = self.nrm, np.where(mask, self.z, -0.35)
        L = np.array([-0.18, 0.26, 0.95] if self.spin else [-0.50, 0.62, 0.62])
        L /= np.linalg.norm(L)
        # Cast shadows: walk toward the light and look for anything standing in the way.
        shade = np.zeros((N, N))
        run = np.hypot(L[0], L[1])
        for i in range(1, 22):
            st = i * 2.6
            dx, dy = int(round(L[0] / run * st)), int(round(-L[1] / run * st))
            over = np.roll(z, (-dy, -dx), (0, 1)) - z - st * PX * L[2] / run
            shade = np.maximum(shade, smooth(0.0, 0.035, over))
        shade = blur(shade, 1.6)
        ao = np.ones((N, N))
        for sg, k in ((3, 0.45), (9, 0.6), (26, 0.5)):
            ao *= 1 - k * smooth(0.0, 0.05 + sg * 0.006, blur(z, sg) - z)
        # The view leans a little across the cell, so flat plates still pick up a gradient.
        v = np.stack([-X * 0.45, -Y * 0.45, np.ones((N, N))], -1)
        v /= np.linalg.norm(v, axis=-1, keepdims=True)
        nv = np.clip((n * v).sum(-1), 0.02, 1)
        r = 2 * nv[..., None] * n - v
        lam = np.clip(n @ L, 0, 1) * (1 - 0.82 * shade)
        rough = np.clip(self.rough, 0.06, 1)
        up = r[..., 2] - 0.45 if self.spin else r[..., 1] * 0.8 - r[..., 0] * 0.45
        w = 0.12 + rough * 0.7
        sky = smooth(-w, w, up - 0.02)[..., None]
        env = np.array([0.02, 0.024, 0.036]) * (1 - sky) + np.array([0.46, 0.53, 0.66]) * sky
        env = env + (np.exp(-((up - 0.62) / (0.10 + rough * 0.5)) ** 2) * 0.9 / (0.6 + rough))[..., None] * np.array([1.0, 0.97, 0.9])
        R = np.array([0.72, -0.55, 0.30]); R /= np.linalg.norm(R)
        env = env + (np.exp((r @ R - 1) / (0.03 + rough * rough * 0.5)) * 1.0)[..., None] * np.array([0.45, 0.65, 1.0])
        key = np.exp((r @ L - 1) / (0.006 + rough ** 3 * 0.5)) * (0.55 / (0.06 + rough)) * (1 - shade)
        fres = (1 - nv) ** 5 * (1 - rough)
        f0 = 0.045 * (1 - self.metal[..., None]) + self.col * self.metal[..., None]
        F = f0 + (1 - f0) * fres[..., None]
        amb = (0.20 + 0.20 * n[..., 1:2]) * np.array([0.75, 0.88, 1.1]) + 0.05
        diff = self.col * (1 - self.metal[..., None] * 0.85)
        aoc = ao[..., None]
        out = diff * (lam[..., None] * np.array([2.35, 2.25, 2.05]) + amb * aoc + np.clip(n @ R, 0, 1)[..., None] * np.array([0.22, 0.34, 0.55]) * aoc)
        out = out + F * (env * 1.15 * aoc * (1 - 0.35 * shade[..., None]) + key[..., None])
        # Clear ice and glass gather light on the side away from the lamp.
        thru = np.clip(0.55 - n @ L, 0, 1) * self.clear
        out = out + self.col * thru[..., None] * 1.3
        # A thin cool rim just inside the silhouette, so it parts from a dark sky.
        near = blur(mask.astype(float), 3.2 * SS)
        rim = (1 - smooth(0.52, 0.80, near)) * mask
        out = out + rim[..., None] * (np.array([0.12, 0.17, 0.24]) + self.col * 0.4)
        # Form: the underside and the far flank fall away from the lamp. Then the grade.
        fall = np.hypot(X, Y) * 0.30 if self.spin else 0.36 * smooth(-0.7, 0.9, X * 0.5 - Y * 0.75)
        out = out * (1.06 - fall)[..., None]
        grey = (out * np.array([0.25, 0.62, 0.13])).sum(-1, keepdims=True)
        out = (grey + (out - grey) * 1.03) * 0.60        # dark in the atlas: SpriteKit and the bloom lift it in play
        glow = blur(self.emi, 5 * SS) * 0.9 + blur(self.emi, 1.6 * SS) * 0.35
        out = out * (1 - np.clip(self.emi.max(-1, keepdims=True), 0, 1) * 0.6) + self.emi + glow * mask[..., None]
        # Dark, soft contour: thin, and only where a step in depth or the sky lies behind.
        jump = np.zeros((N, N))
        for dx, dy in ((2, 0), (-2, 0), (0, 2), (0, -2)):
            near2 = np.roll(z, (dy, dx), (0, 1))
            jump = np.maximum(jump, smooth(0.03, 0.12, near2 - z) * (np.roll(self.id, (dy, dx), (0, 1)) != self.id))
        out *= (1 - 0.62 * jump * mask)[..., None]
        out = out * 1.05
        out = out * (1 + out / 6.0) / (1 + out * 0.62)              # shoulder: highlights roll off, colour stays
        rgb = np.clip(out, 0, 1) ** (1 / 2.2)
        rgb = rgb + (rgb * rgb * (3 - 2 * rgb) - rgb) * 0.55 - 0.015      # deeper darks, crisper lights
        fill = blur(np.where(mask[..., None], rgb, 0), 2.2 * SS) / np.maximum(blur(mask.astype(float), 2.2 * SS), 0.05)[..., None]
        rgb = np.clip(rgb + (rgb - fill) * 0.45, 0, 1)                      # a little sharpening, for its size in play
        edge = smooth(0.10, 0.46, blur(mask.astype(float), 1.5 * SS)) * ~mask
        halo = np.clip(glow, 0, None)
        ha = np.clip(halo.max(-1) * 1.1, 0, 0.6) * ~mask
        for v in (edge, ha):
            v[:SS * 3] = v[-SS * 3:] = 0; v[:, :SS * 3] = v[:, -SS * 3:] = 0
        hc = np.clip(halo / (halo.max(-1, keepdims=True) + 1e-6), 0, 1) ** (1 / 2.2)
        a = np.where(mask, 1.0, edge + ha * (1 - edge))
        ink = np.array([0.03, 0.035, 0.05])
        rgb = np.where(mask[..., None], rgb, (ink * edge[..., None] + hc * (ha * (1 - edge))[..., None]) / np.maximum(a, 1e-6)[..., None])

        def down(q):
            return q.reshape(CELL, SS, CELL, SS, -1).mean((1, 3))
        A = down(a[..., None])
        C = np.where(A > 0.004, down(rgb * a[..., None]) / np.maximum(A, 1e-6), ink)
        return (np.clip(np.concatenate([C, A], -1), 0, 1) * 255 + 0.5).astype(np.uint8)

# ---------------------------------------------------------------- the enemies. s = sin of the loop, c = cos, t = 0..1

def Drone(k, t, s, c):
    """Interceptor: a dart hull between two blade wings swept toward the player."""
    blue, pale = paint("3f6f9e"), paint("6f9dc0")
    for m in (-1, 1):
        f = .05 * s
        wing = [(m * .16, .34), (m * .46, .40 + f), (m * .92, .10 + f), (m * .90, -.52 + f), (m * .76, -.16 + f), (m * .40, -.10), (m * .16, -.20)]
        k.plate(wing, blue, 0, .05, .03, tilt=(-.22 * m, 0), panel=.26, rot=m * -28)
        k.plate([(m * .44, .33 + f), (m * .86, .07 + f), (m * .86, -.10 + f), (m * .46, .16 + f)], pale, .07, .03, .02, tilt=(-.22 * m, 0), rivets=.09)
        k.plate([(m * .84, .14 + f), (m * .93, .08 + f), (m * .93, -.62 + f), (m * .88, -.40 + f)], GUN, .02, .05, .02)
        k.jet(m * .27, .46, .10, .06, "ffa040", 1.3 + .5 * c)
        k.tube(m * .34, .06, m * .34, -.40, .035, GUN, z=.10)
        k.decal(rect(m * .60, .10 + f, .05, .12, m * -28), lit("ffb040", .5))
    k.plate(both([(.10, .58), (.20, .34), (.22, -.06), (.12, -.46), (0, -.86)]), blue, .08, .10, .06, dome=.10, panel=.24, seams=((-.2, .02, .2, .02),))
    k.plate(both([(.07, .50), (.11, .26), (.08, .08)]), pale, .27, .03, .02)
    k.plate(both([(.13, -.02), (.10, -.38), (0, -.66)]), IRON, .23, .04, .03, dome=.03)
    k.slit(0, -.20, .20, .075, "ffc24a", at=c * .4, part=.6)
    k.scorch(-.7, .0, .2, .6)

def Weaver(k, t, s, c):
    """Rotor hunter: four hooked blades on hydraulic roots round an armoured hub."""
    vio, dk = paint("7446a0"), paint("432a62")
    for i in range(4):
        a = i * 90 + 45
        g = 7 * s * (1 if i % 2 else -1)
        blade = [(.20, .10), (.42, .20), (.74, .15), (.95, -.10), (.93, -.26), (.72, -.06), (.44, -.02), (.22, -.10)]
        k.plate(turn(turn(blade, g, .2, 0), a), vio, .02, .06, .03, tilt=(0, 0), panel=.3, rot=a)
        edge = [(.74, .15), (.95, -.10), (.93, -.26), (.80, -.06), (.66, .09)]
        k.plate(turn(turn(edge, g, .2, 0), a), steel("a9a4b8", .22), .06, .05, .03)
        x, y = pol(.36, a + g * .4)
        k.tube(*pol(.16, a - 12), *pol(.50, a + 6 + g), .035, GUN, z=.12)
        k.decal(turn(turn(rect(.58, .06, .16, .03, -8), g, .2, 0), a), lit("d060ff", 1.2))
    k.plate(gon(0, 0, .36, 8, 22.5), dk, .10, .08, .05, rivets=.11)
    k.plate(gon(0, 0, .25, 6, 30), vio, .20, .06, .04, inset=.06)
    k.ring(0, 0, .14, .06, GUN, .28)
    k.decal(gon(0, 0, .105, 12), DARK, 1)
    k.decal(rect(0, 0, .19, .045, 45), lit("58ffb0", 1.7 + .5 * c))
    k.decal(rect(0, 0, .045, .19, 45), lit("58ffb0", 1.0 + .4 * c))

def Gunner(k, t, s, c):
    """Gun platform: a long cannon between two shoulder mounts."""
    org, dk = paint("b0602e"), paint("6e3b22")
    k1, k2 = .10 * max(s, 0), .08 * max(-s, 0)
    for m in (-1, 1):
        k.plate([(m * .14, .56), (m * .52, .54), (m * .90, .22), (m * .84, -.22), (m * .58, -.34), (m * .36, -.10), (m * .14, .0)], org, .0, .08, .04, tilt=(-.12 * m, .05), panel=.27, rot=m * -14)
        k.plate([(m * .54, .50), (m * .88, .20), (m * .83, -.12), (m * .60, .12)], dk, .08, .05, .03, rivets=.1, tilt=(-.12 * m, 0))
        k.gun(m * .66, -.02, -.60, .05, .10, kick=k2)
        k.jet(m * .30, .62, .10, .02, "ff7a30", 1.2 + .4 * c)
        k.stripes(rect(m * .36, .22, .28, .07, m * -10), "d8b070", "2a1c16", 9, m)
    k.gun(0, .04, -.95, .10, .22, kick=k1, hot=1 + max(-c, 0))
    k.plate(both([(.20, .58), (.30, .30), (.26, -.12), (.14, -.30)]), org, .20, .12, .06, dome=.06, seams=((-.3, .34, .3, .34),), panel=.3)
    k.plate(both([(.22, .26), (.24, .02), (.12, -.10)]), IRON, .37, .04, .03)
    k.slit(0, .12, .36, .075, "ffc040", at=s, part=.45)
    k.lamps(-.10, .46, .05, 0, 5)
    k.scorch(.66, -.3, .2)

def Bruiser(k, t, s, c):
    """Siege ram: six pistoned rams round a layered armour casemate."""
    red, dk = paint("8e2a30"), paint("521c24")
    for i in range(6):
        a = i * 60 + 30
        p = .05 * np.sin(TAU * t + i * TAU / 3)
        k.tube(*pol(.40, a), *pol(.74 + p, a), .085, GUN, z=.02)
        k.plate(turn([(.70 + p, .12), (.82 + p, .13), (.95 + p, .03), (.95 + p, -.03), (.82 + p, -.13), (.70 + p, -.12)], a), steel("9298a4", .3), .04, .08, .04, dome=.04)
        k.plate(turn([(.38, .22), (.60, .20), (.68, .10), (.68, -.10), (.60, -.20), (.38, -.22)], a), dk, .08, .07, .04, rivets=.1)
    k.plate(gon(0, 0, .60, 6, 0), red, .12, .10, .06, panel=.30, inset=.10)
    for i in range(6):
        k.plate(turn([(.32, .15), (.50, .17), (.54, .08), (.54, -.08), (.50, -.17), (.32, -.15)], i * 60), red, .20, .06, .03, tilt=(0, 0), rivets=.09)
        k.decal(turn(rect(.44, 0, .03, .14), i * 60), lit("ff9a40", .9 + .5 * np.sin(TAU * t + i)))
    k.plate(both([(.20, .36), (.36, .16), (.36, -.14), (.18, -.36)]), IRON, .30, .09, .05, dome=.04, panel=.3)
    k.plate(both([(.30, .16), (.33, .08), (.12, .02)]), dk, .42, .04, .02)
    k.slit(0, -.05, .54, .10, "ff3a30", at=s, part=.35, glow=2.2)
    k.vent(0, -.22, .26, .10, 3)
    k.scorch(.35, .35, .25); k.scorch(-.4, -.3, .2)

def Satellite(k, t, s, c):
    """Relay satellite: foil-wrapped bus, two cell wings, a dish toward the player."""
    foil, cell = Mat("b8955a", .95, .3, .1, .3, .010), Mat("1c3f86", .5, .18, 0, .15, .001)
    for m in (-1, 1):
        q = 7 * s
        k.tube(m * .16, .04, m * .40, .04, .03, GUN, z=.06)
        for j in (0, 1):
            x = m * (.47 + j * .29)
            k.plate(turn(rect(x, .04, .27, .58), q, m * .3, .04), steel("a4abb6", .35), 0, .03, .015, tilt=(m * .12 + s * .1, .10))
            k.plate(turn(rect(x, .04, .235, .54), q, m * .3, .04), cell, .04, .02, .01, tilt=(m * .12 + s * .1, .10))
            for i in range(-2, 3):
                k.decal(turn(rect(x, .04 + i * .108, .235, .010), q, m * .3, .04), steel("7f9cc8"))
            k.decal(turn(rect(x, .04, .010, .54), q, m * .3, .04), steel("7f9cc8"))
    k.tube(0, .30, 0, .84, .016, GUN, z=.08)
    k.plate(rect(0, .74, .20, .03), GUN, .08, .03, .01)
    k.plate(both([(.13, .40), (.19, .32), (.19, -.26), (.13, -.34)]), foil, .10, .12, .05, rivets=.12, seams=((-.2, .12, .2, .12), (-.2, -.12, .2, -.12)))
    k.plate(rect(0, .22, .24, .14), DARK, .22, .02, .02)
    k.decal(rect(0, .22, .19, .09), lit("7fc4ff", .55))
    k.plate(rect(0, .04, .30, .06), paint("d6dae2"), .22, .03, .02)
    k.ell(0, -.46, .30, .17, Mat("c4cad4", .3, .35), .12, .10)
    bowl = [(.25 * np.cos(a), -.50 + .12 * np.sin(a)) for a in np.linspace(0, TAU, 24, False)]
    k.decal(bowl, Mat("4a505c", .4, .5), 1)
    k.decal([(x * .72, -.53 + (y + .50) * .6) for x, y in bowl], Mat("8a919e", .4, .4))
    for q in (-1, 1):
        k.tube(q * .22, -.50, 0, -.68, .010, GUN, z=.25)
    k.tube(0, -.40, 0, -.70, .018, GUN, z=.26)
    k.ell(0, -.70, .035, .035, lit("ff5040", 2.2 if t < .5 else .3), .27)
    k.ell(.0, .84, .03, .03, lit("ff5040", .3 if t < .5 else 2.2), .1)

def SatelliteCore(k, t, s, c):
    """The upgrade: a gold containment core, its petals open round a white-hot cell."""
    gold, pale = steel("e0a838", .24), steel("f2d488", .2)
    for i in range(8):
        a = i * 45 + t * 90
        o = .03 * s
        if i % 2 == 0:
            k.plate(turn([(.40 + o, .13), (.72 + o, .11), (.90 + o, .03), (.90 + o, -.03), (.72 + o, -.11), (.40 + o, -.13)], a), gold, .02, .06, .03, dome=.03, inset=.05)
            k.decal(turn(rect(.70 + o, 0, .16, .022), a), lit("fff0b0", 1.4))
        else:
            k.tube(*pol(.4, a), *pol(.80, a), .022, pale, z=.03)
            k.ell(*pol(.80, a), .04, .04, lit("ffe08a", 1.6), .03)
    k.ring(0, 0, .47, .13, gold, .10, .09, ribs=16)
    k.plate(gon(0, 0, .40, 8, 22.5 + t * 90), IRON, .06, .06, .04)
    for i in range(4):
        k.plate(turn([(.16, .10), (.38, .15), (.38, -.15), (.16, -.10)], i * 90 + 45 + t * 90), pale, .14, .07, .035, rivets=.09)
    k.ell(0, 0, .20 + .015 * s, .20 + .015 * s, lit("ffd070", 1.7), .18)
    k.ell(0, 0, .11 + .01 * s, .11 + .01 * s, lit("fffbe8", 2.2), .32)

def Gold(k, t, s, c):
    """Bullion capsule: a hexagonal gold ingot-case turning on its axis between two dark caps."""
    for i in range(-1, 4):
        # Six faces roll past; each frame moves on by a quarter of a face.
        a0, a1 = (i + t) * 60 - 90 + 30, (i + 1 + t) * 60 - 90 + 30
        x0, x1 = .40 * np.sin(np.radians(np.clip(a0, -90, 90))), .40 * np.sin(np.radians(np.clip(a1, -90, 90)))
        if x1 - x0 < .02:
            continue
        lean = np.sin(np.radians((a0 + a1) / 2))
        k.plate([(x0, -.56), (x1, -.56), (x1, .56), (x0, .56)], steel("e2a92f", .22), .20 - .16 * abs(lean), .035, .02, tilt=(-lean * .9, 0), inset=.05)
        mx, w = (x0 + x1) / 2, (x1 - x0)
        k.decal([(mx - w * .09, -.40), (mx + w * .09, -.40), (mx + w * .09, .40), (mx - w * .09, .40)], lit("fff0b0", 1.2), 1)
        for y in (-.36, -.24, .24, .36):
            k.decal([(mx - w * .34, y - .012), (mx + w * .34, y - .012), (mx + w * .34, y + .012), (mx - w * .34, y + .012)], steel("6e4c10"))
    for m in (-1, 1):
        k.plate([(-.44, m * .54), (.44, m * .54), (.44, m * .66), (.30, m * .84), (-.30, m * .84), (-.44, m * .66)], steel("4a4438", .35), .12, .16, .05, tilt=(0, m * -.3), rivets=.11)
        k.tube(-.45, m * .56, .45, m * .56, .045, steel("f4cf74", .18), z=.26)
        k.decal(rect(0, m * .73, .34, .03), lit("ffd860", 1.3 + .5 * c))
        for q in (-1, 1):
            k.plate([(q * .40, m * .70), (q * .52, m * .60), (q * .52, m * .30), (q * .43, m * .40)], steel("c08a24", .28), .10, .08, .03)

def Bat(k, t, s, c):
    """Night flyer: an eyeless-looking wedge skull, mandibles forward, membrane wings on long fingers."""
    skin, bone, shell = hide("2b4424"), chitin("66783e"), chitin("263a22")
    for m in (-1, 1):
        u = .20 * s
        root, wrist, tip = (m * .14, .16), (m * .50, .50 + u * .7), (m * .96, .22 + u)
        f1, f2, f3 = (m * .84, -.24 + u * .8), (m * .62, -.36 + u * .5), (m * .36, -.40 + u * .2)
        k.plate([root, wrist, tip, (m * .84, .02 + u * .9), f1, (m * .70, -.16 + u * .6), f2, (m * .48, -.20 + u * .3), f3, (m * .16, -.10)], skin, 0, .015, .03, dome=.02)
        for q in (f1, f2, f3):
            k.rope(bow(wrist, q, m * .06), .024, .008, bone, .02)
        k.rope(bow(wrist, tip, m * .06), .034, .008, bone, .03)
        k.rope([root, (m * .32, .28 + u * .3), wrist], .06, .035, bone, .04)
        k.rope(bow(wrist, (m * .46, .72 + u * .7), m * .1), .03, .004, BONE, .05)
        k.cracks([[(m * .55, .3 + u), (m * .72, .0 + u * .8)], [(m * .5, .25 + u * .6), (m * .55, -.08 + u * .5)]], "9adf5a", .25, .008)
        k.rope(bow((m * .13, -.30), (m * .07, -.88), m * (.17 + .09 * c)), .055, .004, chitin("8f8c62"), .16)
        k.rope(bow((m * .07, .3), (m * .22, .78), m * -.14), .06, .006, shell, .04)
    k.plate(soft(both([(.05, .64), (.15, .36), (.20, .06), (.13, -.12)])), shell, .06, .04, .04, dome=.12, ridge=.09)
    k.plate(soft(both([(.10, .14), (.22, -.02), (.19, -.24), (.09, -.44), (0, -.50)])), shell, .18, .05, .04, dome=.10)
    k.plate(both([(.05, .12), (.08, -.12), (0, -.40)]), bone, .30, .03, .025, dome=.02)
    k.eyes(.125, -.17, .13, .06, "ff4a30", 38)

def Whale(k, t, s, c):
    """Void leviathan: a plated ram head, fins like hull blades, lights down its flanks."""
    skin, plate_, pale = hide("2a4f70"), chitin("23435c"), hide("48626e")
    sway = .07 * s
    k.rope([(0, .30), (sway * .5, .58), (sway * 1.6, .84)], .22, .05, skin, .02, ribs=.13)
    for m in (-1, 1):
        k.plate(soft([(sway * 1.4, .72), (m * .20 + sway * 1.5, .90), (m * .50 + sway * 2, .93), (m * .30 + sway * 1.5, .76)], 5), plate_, .02, .03, .03, dome=.03)
        f = .10 * s
        k.plate([(m * .30, .24), (m * .62, .30 + f), (m * .94, .02 + f), (m * .92, -.34 + f), (m * .80, -.10 + f), (m * .74, -.26 + f), (m * .62, -.04 + f * .6), (m * .54, -.18 + f * .5), (m * .32, -.14)], plate_, .02, .04, .03, dome=.05, ridge=.07)
        k.rope([(m * .30, .16), (m * .62, .24 + f), (m * .90, -.02 + f), (m * .915, -.30 + f)], .055, .008, skin, .05)
    k.plate(soft(both([(.10, .46), (.34, .22), (.46, -.18), (.40, -.60), (.22, -.86), (0, -.92)])), skin, .04, .06, .05, dome=.22)
    for i in range(5):
        y, w = .40 - i * .17, .22 + .05 * i - .012 * i * i
        k.plate(soft(both([(.04, y + .13), (w * .8, y + .02), (w, y - .12), (w * .5, y - .10), (0, y - .17)]), 4), plate_, .22 + .012 * i, .04, .025, dome=.05, tilt=(0, -.12))
    for m in (-1, 1):
        # Baleen jaw: a slotted grille either side of the ram.
        k.plate(soft([(m * .06, -.52), (m * .30, -.46), (m * .36, -.62), (m * .20, -.83), (m * .05, -.88)], 5), pale, .24, .04, .03, dome=.04)
        for i in range(4):
            k.decal(rect(m * (.26 + i * .042), -.66 + i * .05, .016, .20 - i * .02, m * -16), DARK, 1)
        for i in range(5):
            k.decal(rect(m * (.33 + .02 * (i % 2)), .16 - i * .13, .05, .022, m * (70 - i * 8)), lit("4fe8cc", 1.0 + .7 * np.sin(TAU * t - i * 1.2)))
        for x, y in ((.37, -.34), (.41, -.44), (.40, -.54)):
            k.decal(rect(m * x, y, .055, .018, m * 40), lit("dfff8a", 1.6), 1)
    # The ram: a keel of fused bone it drives through hulls with.
    k.plate(both([(.07, -.30), (.24, -.46), (.27, -.62), (.15, -.84), (.05, -.95), (0, -.955)]), plate_, .28, .09, .05, dome=.06, ridge=.11)
    k.plate(both([(.03, -.40), (.05, -.60), (0, -.90)]), steel("6f8c9c", .3), .42, .03, .02)
    for x0, y0, x1, y1 in ((-.18, .22, -.02, .02), (.10, -.10, .24, -.30), (-.28, -.12, -.16, -.26)):
        k.decal([(x0, y0), (x1, y1), (x0 + .02, y0 + .02)], hide("8aa0a8"))

def Angler(k, t, s, c):
    """Ambush predator seen from above: a plated skull, a longer jaw thrown out under it, needles locked between."""
    skin, fin, bone, gum = hide("352f48"), hide("453a5a"), chitin("2a2539"), hide("4e1826", .3)
    o = .05 * s
    for m in (-1, 1):
        k.plate([(m * .26, .40), (m * .60, .66 + o), (m * .92, .58 + o), (m * .76, .38 + o), (m * .93, .16 + o), (m * .70, .10), (m * .78, -.16), (m * .44, .0)], fin, .0, .02, .03, dome=.02)
        for q in ((m * .91, .57 + o), (m * .92, .16 + o), (m * .77, -.15)):
            k.rope([(m * .32, .22), q], .036, .005, bone, .02)
        # The jaw: two bony rails meeting in a hooked chin.
        rail = [(m * .44, .10), (m * (.54 + o), -.20), (m * (.40 + o), -.50), (m * .16, -.74), (0, -.86)]
        k.rope(soft(rail + [(0, -.86)], 5)[:22], .11, .050, skin, .05, mid=.080)
        for i in range(6):
            # Rooted under the rail's inner lip, raked back into the mouth.
            q = i / 5
            x, y = np.interp(q, (0, .5, 1), (.50, .38, .08)) + o * (1 - q), np.interp(q, (0, .5, 1), (-.26, -.52, -.78))
            k.rope(bow((m * x, y), (m * (x * .62), y + .25 + .05 * (i % 2)), m * .10), .026, .002, BONE, .06)
    k.plate(both([(.42, .0), (.44, -.30), (.30, -.62), (.12, -.82), (0, -.84)]), gum, -.03, .02, .03)
    k.plate(both([(.26, -.10), (.28, -.36), (.16, -.62), (0, -.72)]), DARK, -.02, .02, .03)
    k.rope([(0, .56), (.03 * s, .76), (.10 * s, .94)], .09, .012, skin, .02, ribs=.08)
    k.plate(soft(both([(.07, .66), (.26, .46), (.42, .16), (.47, -.12), (.41, -.38), (.20, -.28), (0, -.22)]), 6), skin, .10, .06, .05, dome=.18)
    for i in range(6):
        x = -.33 + i * .132
        k.rope([(x, -.18 - .9 * x * x), (x * .86, -.52 - .3 * x * x - .08 * (i % 2))], .032, .002, BONE, .10)
    for i in range(4):
        # Bone plates stacked back over the brow and spine.
        y, w = .02 + i * .17, .30 - i * .055
        k.plate(both([(.03, y + .20), (w * .7, y + .12), (w, y - .06), (w * .5, y - .02), (0, y - .13)]), bone, .29 - i * .035, .04, .025, dome=.03, tilt=(0, -.15))
    k.eyes(.345, -.13, .15, .050, "ffb83c", 58)
    k.rope(soft([(0, .20), (.04 * s, .0), (.10 * s, -.34), (.11 * s, -.56)], 6)[:19], .026, .012, fin, .36, .40)
    k.ell(.11 * s, -.60, .050, .070, lit("9affb4", 1.9), .42)
    k.ell(.11 * s, -.60, .022, .036, lit("f4fff4", 2.2), .50)

def Germ(k, t, s, c):
    """War phage: a faceted capsid, hooked receptors round it, a dark nucleus splitting inside."""
    shell, rib = Mat("30522a", .15, .22, 0, .5, .004, 0, .35), chitin("6f8a4a")
    for i in range(9):
        a = i * 40 + 5 * np.sin(TAU * t + i * 1.4)
        L = .84 + .05 * np.sin(TAU * t + i * 2.1)
        k.rope([pol(.44, a), pol(L - .1, a), pol(L, a + 4)], .040, .022, rib, .0, ribs=.08)
        for m in (-1, 1):
            k.rope(bow(pol(L - .03, a + 2), pol(L + .06, a + 2 + m * 9), m * .3), .024, .004, BONE, .02)
    r = .58 + .015 * s
    pts, inner = gon(0, 0, r, 6, 10), gon(0, 0, .31, 6, 40)
    for i in range(6):
        j = (i + 1) % 6
        a = np.radians(10 + 60 * i + 30)
        for tri, tl in (((pts[i], pts[j], inner[i]), .75), ((pts[j], inner[j], inner[i]), .42)):
            cx, cy = sum(p[0] for p in tri) / 3, sum(p[1] for p in tri) / 3
            q = np.hypot(cx, cy)
            k.plate(list(tri), shell, .26 - q * .3, .02, .02, tilt=(-cx / q * tl, -cy / q * tl))
    k.plate(inner, shell, .22, .03, .03)
    g = .05 * s
    k.decal(soft([(-.20, .10 + g), (0, .19), (.20, .08), (.17, -.12 - g), (-.03, -.20), (-.19, -.10)], 5), Mat("16280f", 0, .2), 1)
    coil = [(.11 * np.sin(i * 1.5 + TAU * t), -.13 + i * .026) for i in range(11)]
    k.cracks([coil], "ffa030", 2.0, .022)
    k.decal(rect(0, 0, .035, .30, -8 + 6 * s), lit("e6ff70", 1.4))
    k.cracks([[inner[i], pts[i]] for i in range(6)] + [[inner[i], pts[(i + 1) % 6]] for i in range(6)], "b8ff60", .35, .007)

def Bug(k, t, s, c):
    """Carapace hunter: split wing-cases, scythe forelegs, shearing mandibles."""
    sh, dk, leg = chitin("9a6424"), chitin("4e2e16"), chitin("6e4420")
    for m in (-1, 1):
        for i, (y, kx, ky, ex, ey) in enumerate(((.30, .58, .62, .90, .74), (.10, .70, .26, .96, .06), (-.10, .66, .02, .92, -.34))):
            w = .06 * np.sin(TAU * t + i * 2.1 + m)
            kn, e = (m * kx, ky + w), (m * ex, ey - w)
            k.rope([(m * .2, y), kn], .055, .045, leg, .02)
            k.ell(*kn, .055, .055, dk, .03)
            k.rope(bow(kn, e, m * -.12), .042, .005, dk, .03)
        # Scythes, drawn back and struck forward.
        g = .07 * s * m
        el, tip = (m * .56, -.38 + g), (m * .34, -.92 + g)
        k.rope([(m * .16, -.26), el], .06, .055, leg, .10)
        k.rope(bow(el, tip, m * -.30), .060, .004, steel("8c6a3c", .3), .13)
        k.rope(bow((m * .13, -.52), (m * .05, -.90), m * (.16 + .10 * c)), .045, .004, steel("6a4a2c", .3), .22)
        k.plate(soft([(m * .015, .30), (m * .22, .34), (m * .42, .10), (m * .40, .42), (m * .24, .76), (m * .03, .86)], 6), sh, .10, .05, .03, dome=.16, ridge=.10)
        k.cracks([bow((m * .12, .74), (m * .30, .24), m * .1)], "ff6a2a", .5 + .3 * c, .010)
    k.plate(soft(both([(.10, .40), (.36, .22), (.38, -.04), (.20, -.16), (0, -.18)]), 6), dk, .16, .05, .04, dome=.12)
    k.plate(both([(.05, .32), (.10, .10), (0, -.12)]), sh, .30, .03, .02)
    k.plate(soft(both([(.08, -.10), (.20, -.22), (.17, -.42), (.09, -.58), (0, -.60)]), 6), dk, .16, .04, .03, dome=.12)
    k.eyes(.115, -.36, .11, .040, "ff4a2e", 48)

def Leech(k, t, s, c):
    """Hull borer: a barbed, ribbed body behind a three-flap maw full of rings of teeth."""
    skin, dk, gum = hide("6a3a5c", .3), hide("40223c", .3), hide("5a1530", .25)
    n = 15
    body = [(.27 * np.sin(TAU * t + i * .46) * (1 - i / n) ** .7, .88 - i * .075) for i in range(n)]
    k.rope(body, .02, .24, dk, .0, .06, ribs=.095, mid=.20)
    for i in range(2, 11):
        (x0, y0), (x1, y1) = body[i], body[i + 1]
        a = np.degrees(np.arctan2(y1 - y0, x1 - x0))
        r = np.interp(i, (0, 7, 14), (.02, .20, .24))
        for m in (-1, 1):
            px, py = pol(r * .8, a + 90 * m)
            qx, qy = pol(r + .13, a + 128 * m)
            k.rope(bow((x0 + px, y0 + py), (x0 + qx, y0 + qy), .15 * m), .040, .003, chitin("8a5a7c"), .04)
        k.plate(soft([(x0 + pol(r * .62, a + 90)[0], y0 + pol(r * .62, a + 90)[1]), (x0 + pol(.07, a)[0], y0 + pol(.07, a)[1]), (x0 + pol(r * .62, a - 90)[0], y0 + pol(r * .62, a - 90)[1]), (x0 - pol(.05, a)[0], y0 - pol(.05, a)[1])], 4), skin, .02 + r * .8, .03, .025, dome=.02)
    k.cracks([[(x, y) for x, y in body[3:11]]], "ff4f9a", .7 + .3 * c, .008)
    o = .05 * s
    k.ell(0, -.40, .40, .40, dk, .10, .16)
    k.ell(0, -.42, .30 + o * .5, .30 + o * .5, gum, .27, -.10)
    k.decal(gon(0, -.42, .16, 16), DARK, 1)
    for rr, w, L, cnt in ((.31, .026, .15, 17), (.20, .020, .10, 12)):
        for i in range(cnt):
            a = i * 360 / cnt + rr * 90 + 6 * s
            x0, y0 = pol(rr + o * .5, a)
            x1, y1 = pol(rr + o * .5 - L, a + 14)
            k.rope([(x0, y0 - .42), (x1, y1 - .42)], w, .003, BONE, .22 + rr * .26)
    k.decal(gon(0, -.42, .05, 10), lit("ff3f86", 1.6 + .5 * c))
    for i in range(3):
        a = i * 120 + 90
        p = turn([(.31 + o, .24), (.46 + o, .22), (.55 + o, .08), (.55 + o, -.08), (.46 + o, -.22), (.31 + o, -.24), (.37 + o, 0)], a)
        k.plate(move(soft(p, 5), 0, -.42), skin, .20, .05, .03, dome=.06, ridge=.07)
        for q in (-20, 0, 20):
            k.rope([(e[0], e[1] - .42) for e in (pol(.45 + o, a + q), pol(.29 + o, a + q * .9))], .040, .003, BONE, .29)

def Pincer(k, t, s, c):
    """Salvage cutter: an armoured tug driving two hydraulic shears."""
    yel, dk = paint("b98a22"), paint("4c4638")
    o = 7 * s
    for m in (-1, 1):
        piv = (m * .60, .10)
        k.tube(m * .26, .16, m * .64, .10, .10, IRON, z=.02)
        outer = [(m * .48, .22), (m * .74, .24), (m * .93, -.02), (m * .95, -.40), (m * .74, -.78), (m * .46, -.94), (m * .60, -.70), (m * .72, -.42), (m * .70, -.14), (m * .52, -.02)]
        k.plate(turn(outer, m * o, *piv), yel, .05, .08, .04, tilt=(m * -.1, 0), panel=.3, rot=60 * m)
        band = [(m * .78, .20), (m * .93, -.02), (m * .945, -.26), (m * .74, -.24), (m * .70, -.08)]
        k.stripes(turn(band, m * o, *piv), "c79a30", "1d1a18", 9, m)
        edge = [(m * .72, -.42), (m * .60, -.70), (m * .46, -.94), (m * .52, -.74), (m * .60, -.54), (m * .64, -.34)]
        k.plate(turn(edge, m * o, *piv), steel("a4a9b2", .2), .08, .04, .025)
        k.tube(m * .30, -.12, *turn([(m * .72, -.20)], m * o, *piv)[0], .034, steel("b0b6c0", .2), z=.12)
        k.tube(m * .26, -.10, m * .46, -.14, .055, IRON, z=.11)
        k.ell(*piv, .11, .11, GUN, .14, .05); k.ell(*piv, .05, .05, IRON, .19, .03)
        k.jet(m * .20, .66, .13, .02, "ff8a30", 1.3 + .4 * c)
        k.tube(m * .38, .50, m * .38, .22, .05, dk, z=.10, ribs=5)
    k.plate(both([(.24, .60), (.36, .44), (.36, .04), (.22, -.24), (.10, -.30)]), yel, .08, .14, .06, panel=.28, rivets=.12)
    k.plate(both([(.20, .22), (.28, .10), (.20, -.16), (0, -.18)]), IRON, .23, .05, .04)
    for m in (-1, 1):
        k.decal([(m * .02, .13), (m * .18, .13), (m * .22, .07), (m * .02, .03)], lit("6fd8f4", 1.0), 1)
    k.slit(0, -.08, .22, .05, "ff5a2a", at=c, part=.35)
    k.vent(0, .42, .30, .12, 4)

def Claw(k, t, s, c):
    """Boarding grab: three piston talons round a cutting drill, hung on its tether."""
    org, dk = paint("a4562a"), paint("4a3a36")
    k.tube(0, .96, 0, .50, .055, steel("80868f"), z=.02, ribs=9)
    o = 9 * s
    for m in (-1, 1):
        sh = (m * .34, .14)
        el = turn([(m * .80, .02)], m * o * .6, *sh)[0]
        tip = turn([(m * .40, -.90)], m * o, *sh)[0]
        k.plate([(m * .20, .30), (el[0], el[1] + .14), (el[0] + m * .10, el[1]), (el[0] - m * .02, el[1] - .12), (m * .24, -.02)], org, .04, .08, .04, dome=.04, panel=.28, rivets=.12)
        k.plate(soft([(el[0] - m * .10, el[1] + .04), (el[0] + m * .10, el[1] + .02), (el[0] + m * .08, el[1] - .34), (tip[0] + m * .22, tip[1] + .20), tip, (tip[0] + m * .10, tip[1] + .30), (el[0] - m * .10, el[1] - .30)], 6), steel("8d939e", .26), .08, .06, .04, dome=.05)
        k.ell(*el, .11, .11, IRON, .15, .05); k.ell(*el, .045, .045, steel("b8bdc6", .2), .20, .03)
        k.tube(m * .22, -.14, el[0] - m * .02, el[1] - .24, .035, steel("b4bac4", .2), z=.14)
        k.tube(m * .20, -.13, m * .42, -.17, .058, dk, z=.13)
    # Centre talon, foreshortened, and the drill behind it.
    k.tube(0, -.22, 0, -.48 - .03 * s, .13, IRON, z=.10, ribs=4)
    k.plate(both([(.13, -.46), (.10, -.66), (0, -.92 - .03 * s)]), steel("9aa0aa", .24), .12, .06, .06, seams=[(-.14, -.5 - i * .1 - .025 * t * 4, .14, -.58 - i * .1 - .025 * t * 4) for i in range(-1, 5)])
    k.plate(both([(.18, .58), (.40, .40), (.44, .12), (.30, -.20), (.12, -.30)]), org, .12, .14, .07, dome=.06, panel=.32)
    k.plate(both([(.16, .56), (.30, .44), (.26, .34), (0, .32)]), dk, .30, .04, .03, rivets=.09)
    k.stripes(both([(.34, .30), (.37, .22), (0, .22)]), "c98a3a", "1d1a18", 9)
    k.plate(gon(0, .0, .19, 8, 22.5), IRON, .30, .05, .04)
    k.slit(0, .0, .27, .085, "ff3a34", at=c, part=.4, glow=2.1)

def Crane(k, t, s, c):
    """Gantry gun: a railgun slung under a lattice mast, counterweights either side."""
    yel, dk = paint("b88e2c"), paint("40403e")
    for m in (-1, 1):
        k.tube(m * .19, .94, m * .19, .16, .035, yel, z=.03)
    for i in range(4):
        y = .86 - i * .19
        q = 1 if i % 2 else -1
        k.tube(-.19 * q, y + .06, .19 * q, y - .12, .020, dk, z=.02)
        k.tube(-.20, y + .07, .20, y + .07, .024, yel, z=.03)
    kick = .11 * max(s, 0)
    for m in (-1, 1):
        k.plate([(m * .20, .24), (m * .62, .34), (m * .62, .18), (m * .22, .02)], yel, .02, .06, .03, rivets=.1)
        k.plate([(m * .54, .44), (m * .90, .36), (m * .94, .02), (m * .82, -.14), (m * .56, -.10)], dk, .06, .12, .05, panel=.26, rivets=.12)
        k.stripes([(m * .56, .14), (m * .93, .10), (m * .94, -.02), (m * .56, .02)], "c79a34", "1d1a18", 10, m)
        k.tube(m * .74, -.10, m * .74, -.42 + .04 * s * m, .045, steel("a4aab4", .2), z=.08)
        k.plate([(m * .66, -.36 + .04 * s * m), (m * .82, -.36 + .04 * s * m), (m * .80, -.54 + .04 * s * m), (m * .74, -.62 + .04 * s * m), (m * .68, -.54 + .04 * s * m)], GUN, .08, .06, .03)
        # Rails.
        k.plate([(m * .035, -.20), (m * .13, -.20), (m * .13, -.82 + kick), (m * .09, -.94 + kick), (m * .035, -.94 + kick)], GUN, .14, .08, .025, seams=[(m * .02, -.36 - i * .14 + kick, m * .14, -.36 - i * .14 + kick) for i in range(4)])
    k.plate(rect(0, -.52, .09, .70), DARK, .10, .02, .02)
    k.decal(rect(0, -.60 + kick, .040, .58), lit(SHOT, .7 + .5 * c))
    k.decal(rect(0, -.88 + kick, .05, .07), lit(SHOT, 2.2))
    k.plate(both([(.24, .30), (.34, .16), (.32, -.18), (.20, -.34)]), yel, .16, .12, .06, panel=.3)
    k.plate(both([(.20, .16), (.24, .06), (.18, -.10), (0, -.12)]), IRON, .29, .04, .03)
    k.decal(both([(.15, .11), (.18, .05), (.13, .0)]), lit("86d6ea", .9), 1)
    k.lamps(-.09, -.17, .06, 0, 4, "ffb040")
    k.jet(0, .22, .09, .12, "ff8a30", .8)

def Turret(k, t, s, c):
    """A battery still live on a torn hull slab: twin guns in a traversing turret."""
    slab, rust = paint("5b5c66", .7), paint("8a3a30", .7)
    k.plate([(-.92, .28), (-.70, .56), (-.52, .50), (-.36, .80), (-.06, .70), (.10, .88), (.34, .66), (.62, .78), (.74, .50), (.95, .34), (.84, .06), (.92, -.12), (.56, -.26), (.40, -.18), (.10, -.34), (-.30, -.22), (-.50, -.34), (-.80, -.14), (-.78, .06)],
            slab, 0, .06, .03, panel=.27, rot=-9, rivets=.12)
    for (a, b, q) in ((-.60, .54, .3), (.36, .68, -.2), (.80, .40, .2), (-.84, .18, .4)):
        k.rope([(a, b), (a + q * .3, b + .16), (a + q * .8, b + .22)], .018, .010, DARK, .02)
    k.scorch(-.62, .36, .26); k.scorch(.70, .18, .26, .9); k.scorch(.1, .72, .2)
    k.cracks([[(.52, .60), (.66, .44), (.62, .30), (.80, .20)]], "ff7a30", .9 + .4 * c, .010)
    k.lamps(-.58, .02, .06, .008, 3, "ffb060", glow=.9)
    k.ring(0, .10, .47, .10, IRON, .06, .06, ribs=24)
    q = 13 * s
    T = lambda p: turn(p, q, 0, .10)
    kick = (.09 * max(s, 0), .09 * max(-s, 0))
    for j, m in enumerate((-1, 1)):
        (x0, y0), (x1, y1) = T([(m * .16, -.10), (m * .16, -.90 + kick[j])])
        k.tube(x0, y0, x1, y1, .068, GUN, .058, .16, ((0, .36, 1.3), (.46, .5, 1.15), (.84, 1, 1.35)))
        k.decal(T(rect(m * .16, -.87 + kick[j], .11, .035)), lit(SHOT, 1.8))
    k.plate(T(both([(.18, .48), (.38, .32), (.42, .02), (.28, -.24), (.06, -.28)])), rust, .10, .16, .07, panel=.3, rot=q)
    k.plate(T(both([(.24, .36), (.30, .20), (0, .16)])), paint("b9a48c", .7), .27, .03, .02)
    k.plate(T(rect(0, -.12, .44, .16)), IRON, .24, .06, .03, rivets=.1)
    k.decal(T(rect(0, .06, .40, .08)), DARK, 1)
    k.decal(T(rect(.06 * c, .06, .20, .04)), lit("ffb030", 2))

def Scrap(k, t, s, c):
    """Two halves of different ships clamped round a stolen reactor."""
    red, blu = paint("7c332e", .8), paint("355676", .8)
    o = .05 * s
    k.plate(move([(-.12, .86), (-.44, .74), (-.52, .52), (-.88, .40), (-.80, .10), (-.94, -.14), (-.62, -.40), (-.50, -.72), (-.22, -.90), (-.26, -.50), (-.12, -.30), (-.20, .10), (-.08, .40)], -o, 0), red, .04, .09, .05, tilt=(.12, 0), panel=.30, rot=24)
    k.plate(move([(.10, .74), (.36, .84), (.66, .62), (.94, .22), (.86, -.10), (.66, -.30), (.62, -.62), (.40, -.92), (.32, -.66), (.12, -.52), (.20, -.12), (.10, .20)], o, 0), blu, .02, .09, .05, tilt=(-.12, 0), panel=.27, rot=-14)
    k.plate(move([(-.74, .34), (-.46, .44), (-.40, .16), (-.64, .06)], -o, 0), paint("a08f84", .8), .14, .03, .02, rivets=.09)
    k.plate(move([(.52, .40), (.76, .16), (.70, -.02), (.46, .14)], o, 0), GUN, .12, .04, .03, rivets=.09)
    k.lamps(.42 + o, -.30, .035, .07, 3, "a4d4f0"); k.lamps(-.66 - o, -.22, .06, .02, 3)
    k.scorch(-.5 - o, -.5, .28); k.scorch(.6 + o, .52, .24); k.scorch(-.3 - o, .62, .2)
    for i in range(4):
        y = .52 - i * .34
        k.tube(-.34 - o, y, .34 + o, y + .05 * (-1) ** i, .04, IRON, z=.12, bands=((0, .22, 1.5), (.78, 1, 1.5)))
    k.ring(0, .02, .25, .09, GUN, .18, .06, ribs=12)
    k.ell(0, .02, .21, .21, IRON, .14, .06)
    k.decal(gon(0, .02, .15, 8, 22.5), lit("ff8a2a", .8), 1)
    for i in range(3):
        k.decal(turn(rect(.085, .02, .10, .045), i * 120 + t * 120, 0, .02), lit("7af0ff", 1.9))
    r = np.random.default_rng(int(t * 4) + 5)
    for m in (-1, 1):
        # Arcs jump between the halves, a new path each frame.
        k.cracks([[(x, m * .62 + r.uniform(-.09, .09)) for x in np.linspace(-.24, .28, 7)]], "ffb050", 1.6, .011)
        k.rope([(x, m * .62 + r.uniform(-.06, .06)) for x in np.linspace(-.22, .24, 6)], .010, .010, lit("ffd890", 1.8), .10)
    k.gun(-.42 - o, -.40, -.86, .045, .14, kick=.06 * max(c, 0), color="ff7a30")

def Frost(k, t, s, c):
    """Cryo mine: six long shards locked in a steel yoke."""
    ice = crystal("5a94b8")
    for i in range(6):
        a = 90 + i * 60 + 5 * s
        L, w = (.95, .15) if i % 2 == 0 else (.72, .12)
        base, tip = .14, L + .02 * c
        # Two long facets a side, meeting on a sharp spine.
        k.plate(turn([(base, 0), (L * .42, w), (tip, 0)], a), ice, .04, .02, .012, tilt=tuple(np.array(pol(-.95, a + 90))))
        k.plate(turn([(base, 0), (tip, 0), (L * .42, -w)], a), ice, .04, .02, .012, tilt=tuple(np.array(pol(.95, a + 90))))
        k.cracks([[pol(base + .1, a), pol(L * .86, a)]], "dff8ff", .9, .006)
        k.plate(turn([(.60 * L, .0), (.44 * L, .07), (.36 * L, .19), (.46 * L, .10)], a), ice, .06, .02, .01)
        k.plate(turn([(.17, .10), (.36, .055), (.36, -.055), (.17, -.10)], a), GUN, .16, .05, .03)
    k.plate(gon(0, 0, .27, 6, 30 + 5 * s), IRON, .16, .09, .05, inset=.05, rivets=.1)
    k.plate(gon(0, 0, .15, 6, 5 * s), paint("4f7f9e"), .27, .04, .03)
    k.decal(gon(0, 0, .095, 6, 5 * s), DARK, 1)
    k.decal(gon(0, 0, .06 + .012 * s, 6, 5 * s), lit("58c8ff", 2.2))

def Glacier(k, t, s, c):
    """A warship's prow frozen into a berg: ice thrown up in spires, one cold seam of light."""
    ice, deep = crystal("6f9cb6"), crystal("2f5c86")
    g = np.random.default_rng(7)
    for i in range(11):
        a = 8 + i * 18.4 + g.uniform(-4, 4)
        L, w = g.uniform(.72, .97), g.uniform(.10, .15)
        for m in (-1, 1):
            k.plate(turn([(.16, 0), (.30, m * w), (L * .62, m * w * .9), (L, 0)], a), ice if i % 3 else deep, .0 + .02 * (i % 3), .02, .012, tilt=tuple(np.array(pol(-.8 * m, a + 90))))
    for x, y, L, a, w in ((-.62, -.18, .34, 205, .13), (.62, -.18, .34, 335, .13), (-.40, -.40, .46, 236, .13), (.40, -.40, .46, 304, .13)):
        for m in (-1, 1):
            k.plate(move(turn([(-.2, 0), (-.05, m * w), (L * .4, m * w * .8), (L, 0)], a), x, y), ice, .06, .02, .012, tilt=tuple(np.array(pol(-.8 * m, a + 90))))
    hull = paint("33506c", .7)
    k.plate(both([(.26, .52), (.58, .26), (.64, -.12), (.40, -.50), (.14, -.74), (0, -.80)]), hull, .08, .14, .07, dome=.05, panel=.30, rivets=.13)
    k.plate(both([(.22, .40), (.40, .20), (.36, -.02), (0, -.10)]), paint("4c6c86", .7), .24, .05, .03)
    k.plate(both([(.44, .16), (.52, .04), (.40, -.10), (0, -.20)]), IRON, .27, .06, .03, rivets=.13)
    k.slit(0, .0, .74, .075, "6fe4ff", at=s, part=.3, glow=2.0)
    for m in (-1, 1):
        k.plate([(m * .04, .38), (m * .30, .46), (m * .54, .24), (m * .42, .20), (m * .38, .06), (m * .26, .22), (m * .14, .12)], ice, .31, .03, .02, tilt=(m * -.3, .3))
        k.plate([(m * .46, -.08), (m * .62, -.04), (m * .56, -.30), (m * .48, -.40)], ice, .24, .04, .02, tilt=(m * -.6, .2))
        k.gun(m * .30, -.30, -.80, .062, .18, kick=.05 * s * m, color="6fe4ff")
        k.vent(m * .17, -.30, .05, .16, 3, 0, "6fe4ff", .8 + .4 * c)
    # The ram keel, split along its edge.
    k.plate(both([(.05, -.06), (.10, -.24), (.09, -.60), (0, -.92)]), steel("7f8ea0", .28), .24, .10, .05)
    k.cracks([[(0, -.18), (.01, -.80)]], "9af6ff", 1.2 + .4 * c, .010)

def Ember(k, t, s, c):
    """Furnace head: a re-entry shell cracked open by its own fire, heat streaming off the back."""
    shell, dk = Mat("3a2a28", .5, .5, .3, .5, .005), Mat("241a1c", .5, .5, .2, .4, .005)
    for i in range(7):
        a = 90 + (i - 3) * 19
        L = .92 - .09 * abs(i - 3) + .07 * np.sin(TAU * t + i * 1.9)
        b = .10 * np.sin(TAU * t + i * 1.3)
        for w, q, col, g in ((.13, 1, "c43a10", .9), (.08, .86, "ff7a1c", 1.3), (.04, .66, "ffd060", 1.8)):
            k.rope(bow((pol(.2, a)[0], pol(.2, a)[1] - .1), pol(L * q, a), b), w, .003, lit(col, g), -.10 + (1 - q) * .2)
    for m in (-1, 1):
        k.plate([(m * .10, .34), (m * .30, .44), (m * .58, .66), (m * .54, .24), (m * .66, -.04), (m * .58, -.34), (m * .40, -.58), (m * .20, -.62), (m * .30, -.30), (m * .12, -.06)], shell, .06, .12, .06, dome=.08, panel=.26, rot=m * 30)
        k.plate([(m * .44, .20), (m * .66, .30), (m * .82, .10), (m * .74, -.24), (m * .56, -.46), (m * .60, -.10)], dk, .04, .08, .04)
        k.cracks([[(m * .18, .22), (m * .30, .10), (m * .28, -.06), (m * .46, -.20), (m * .44, -.40)], [(m * .30, .10), (m * .46, .16), (m * .54, .36)]], "ff8a28", 1.6 + .5 * c, .014)
        k.plate(soft([(m * .18, -.36), (m * .34, -.44), (m * .26, -.70 + .03 * s), (m * .08, -.94 + .03 * s), (m * .16, -.66)], 5), dk, .18, .05, .03, dome=.03)
    k.plate(both([(.10, .40), (.20, .20), (.16, -.04), (0, -.12)]), dk, .20, .06, .04, dome=.04)
    k.decal(both([(.12, -.16), (.17, -.32), (.10, -.52), (0, -.60)]), Mat("1c0a06", 0, .8))
    k.plate(both([(.09, -.18), (.13, -.32), (.07, -.50), (0, -.56)]), lit("ff8420", 1.5 + .4 * c), .10, .02, .02)
    k.plate(both([(.04, -.24), (.06, -.33), (.03, -.44), (0, -.48)]), lit("ffe89a", 2.1), .13, .02, .02)
    k.eyes(.31, -.01, .17, .05, "ffd45a", 36, 2.0, False)

def Magmite(k, t, s, c):
    """Basalt brute: slabs of rock floating on a molten core, two ramming fists."""
    rock, dk = Mat("4a3a38", .1, .7, 0, .5, .012), Mat("2e2526", .1, .7, 0, .5, .012)
    g = 1.3 + .4 * c
    k.ell(0, .04, .56, .52, lit("e04a10", g), -.06, .10)
    k.ell(0, .10, .16, .20, lit("ff8a28", g), -.02, .10)
    for m in (-1, 1):
        d = .05 * s * m
        k.rope([(m * .44, .16), (m * .72, -.02 + d)], .13, .10, lit("d84410", g * .8), -.05)
        k.plate([(m * .40, .46), (m * .66, .54), (m * .90, .34), (m * .88, .10 + d), (m * .68, .0 + d), (m * .46, .14)], rock, .06, .12, .06, dome=.06, panel=.3, rot=20)
        k.plate([(m * .56, -.06 + d), (m * .92, -.02 + d), (m * .96, -.36 + d), (m * .84, -.66 + d), (m * .60, -.70 + d), (m * .46, -.44 + d)], dk, .08, .14, .06, dome=.06)
        k.cracks([[(m * .60, -.12 + d), (m * .72, -.30 + d), (m * .66, -.46 + d), (m * .76, -.64 + d)], [(m * .72, -.30 + d), (m * .88, -.26 + d)]], "ff7a20", g, .013)
        for j in range(3):
            k.plate([(m * (.52 + j * .13), -.58 + d), (m * (.62 + j * .13), -.58 + d), (m * (.60 + j * .13), -.80 + d), (m * (.54 + j * .13), -.82 + d)], rock, .16, .05, .03)
        k.plate([(m * .04, .84), (m * .24, .78), (m * .42, .54), (m * .32, .36), (m * .05, .42)], rock, .06, .12, .05, dome=.05)
        k.plate([(m * .10, .36), (m * .36, .32), (m * .44, .10), (m * .30, -.02), (m * .08, .06)], dk, .12, .10, .05, dome=.05)
        k.plate([(m * .06, -.24), (m * .32, -.10), (m * .42, -.32), (m * .30, -.60), (m * .08, -.70)], rock, .10, .12, .05, dome=.05)
    k.plate(both([(.12, -.12), (.17, -.26), (.10, -.48), (0, -.56)]), dk, .20, .12, .05, dome=.05)
    # Low, eyeless brow over a furnace slot.
    k.plate(both([(.14, .20), (.26, .06), (.20, -.10), (0, -.16)]), rock, .26, .08, .05, dome=.04)
    k.slit(0, -.03, .30, .06, "ffd060", at=s * .8, part=.5, glow=2.1)
    k.cracks([[(0, .80), (.03, .60), (-.03, .44)]], "ff7a20", g, .013)

def Wasp(k, t, s, c):
    """Hunter-killer: glass-hard blade wings, a hinged abdomen curled under to bring the sting forward."""
    blk, amb = chitin("2a2420", .22), chitin("b07a1c", .24)
    f = 13 * s
    for m in (-1, 1):
        for a, L, w, z, q in ((26 + f, .92, .105, .24, 1.0), (-4 - f * .8, .74, .085, .22, .8)):
            p = [(0, .02), (L * .35, w), (L * .8, w * .8), (L, -.02), (L * .7, -w * .5), (L * .2, -w * .35)]
            pts = [(m * (.10 + x), .16 + y) for x, y in turn(p, a)]
            k.plate(pts, Mat("7fa39a", .3, .14, 0, .2, .002, 0, .8), z, .02, .02, tilt=(0, .25))
            for u in (.3, .55, .8):
                k.cracks([[(m * (.10 + x), .16 + y) for x, y in turn([(L * .05, .01), (L * u, w * .7 * (1 if u > .4 else -.4))], a)]], "d8fff0", .22, .005)
            k.rope([(m * (.10 + x), .16 + y) for x, y in turn([(0, .02), (L * .35, w), (L * .8, w * .8), (L, -.02)], a)], .020, .006, blk, z + .03)
        k.rope([(m * .14, .02), (m * .42, -.16), (m * .30, -.56 + .03 * s)], .035, .008, blk, .16)
        k.rope([(m * .12, .16), (m * .34, .42), (m * .46, .84 - .03 * s)], .030, .007, blk, .04)
    # Abdomen: overlapping rings, thickest in the middle.
    for i in range(5):
        y, r = .90 - i * .125, (.09, .15, .19, .19, .15)[i]
        k.plate(both([(.03, y + .05), (r * .8, y + .03), (r, y - .08), (r * .55, y - .13), (0, y - .19)]), blk, .02 + i * .022, .05, .03, dome=.06, tilt=(0, -.25))
        k.decal([(-r * .52, y - .075), (0, y - .125), (r * .52, y - .075), (r * .5, y - .055), (0, y - .10), (-r * .5, y - .055)], lit("ff9a20", 1.0 + .4 * np.sin(TAU * t - i)))
    for m in (-1, 1):
        k.plate([(m * .07, .80), (m * .22, .92 + .03 * s), (m * .13, .70)], amb, .02, .04, .02)
    k.plate(soft(both([(.10, .30), (.20, .16), (.17, -.06), (0, -.14)]), 6), blk, .16, .05, .04, dome=.12)
    k.plate(both([(.05, .24), (.11, .12), (0, -.04)]), amb, .30, .03, .02)
    k.plate(both([(.07, -.08), (.21, -.20), (.18, -.36), (.08, -.54), (0, -.58)]), blk, .18, .06, .04, dome=.07)
    k.plate(both([(.06, -.12), (.08, -.28), (0, -.52)]), amb, .27, .03, .02)
    for m in (-1, 1):
        k.rope(bow((m * .12, -.46), (m * .03, -.72), m * (.3 + .12 * c)), .036, .004, blk, .26)
        k.rope(bow((m * .08, -.18), (m * .30, -.52), m * .3), .014, .006, blk, .30)
    k.eyes(.125, -.28, .17, .050, "ff4422", 58, 1.9)
    k.tube(0, -.50, 0, -.66, .035, GUN, z=.2)
    k.rope([(0, -.64), (0, -.95 - .03 * s)], .032, .003, steel("c4c8d0", .15), .2)

def Spore(k, t, s, c):
    """Seed bomb: a thorned husk split down its seams, lit from inside by what it carries."""
    husk, dk, root = hide("643160", .36), hide("3e1e3c", .36), hide("4a5629", .5)
    for i in range(8):
        a = 34 + i * 16
        k.rope(bow((pol(.40, a)[0], pol(.40, a)[1]), (pol(.95, a)[0], pol(.93, a)[1] + .02 * np.sin(TAU * t + i)), .16 * np.sin(TAU * t + i * 1.1)), .058, .005, root, .0, ribs=.10)
    o = .028 * s
    k.plate(soft(both([(.14, .56), (.46, .30), (.54, -.14), (.36, -.56), (0, -.72)]), 5), Mat("22300c", 0, .3), -.10, .02, .03)
    for m in (-1, 1):
        # Outer and inner lobes; the gaps between them breathe.
        k.plate(soft([(m * (.26 + o), .58), (m * (.60 + o), .34), (m * (.72 + o), -.08), (m * (.60 + o), -.50), (m * (.40 + o), -.74), (m * (.40 + o), -.34), (m * (.38 + o), .16)], 6), dk, .0, .07, .05, dome=.13, ridge=.10)
        k.plate(soft([(m * (.07 + o * .6), .62), (m * (.28 + o * .6), .46), (m * (.38 + o * .6), .04), (m * (.33 + o * .6), -.42), (m * (.12 + o * .6), -.80), (m * (.09 + o * .6), -.36), (m * (.03 + o * .6), .06)], 6), husk, .06, .08, .05, dome=.13, ridge=.12)
        for y, r in ((.20, .050), (-.06, .062), (-.32, .048)):
            k.ell(m * (.41 + o), y, r * .8, r * 1.5, lit("e4ff60", 1.3 + .5 * np.sin(TAU * t + y * 9)), .06, .05, m * -6)
        for x, y, q in ((.66, .22, 20), (.71, -.14, -8), (.60, -.44, -34)):
            k.rope([(m * (x - .08), y), (m * (x + .12), y + .10 * np.sin(np.radians(q)))], .050, .003, BONE, .06)
        k.rope(bow((m * .13, -.62), (m * .05, -.94), m * .2), .050, .004, BONE, .18)
        k.rope(bow((m * .46, -.60), (m * .40, -.90), m * .2), .050, .004, BONE, .10)
    for i in range(4):
        y = .34 - i * .24
        k.rope(bow((-.14, y + .05), (.14, y - .03), .12 * (-1) ** i), .018, .018, root, .16)
    k.ell(0, -.10, .075, .30, crystal("6f9626"), .06, .06)
    k.ell(0, -.10, .040 + .01 * s, .24 + .01 * s, lit("dcff60", 1.8), .09, .05)

def Sentry(k, t, s, c):
    """Perimeter gun: a white armoured pod on three thruster arms, one lens and one barrel."""
    wht, org = paint("b4b8c0", .5, .36), paint("b8641e")
    for i in range(3):
        a = 90 + i * 120
        q = 5 * s
        T = lambda p: turn(p, a + (q if i else 0))
        k.plate(T([(.30, .10), (.56, .13), (.62, .08), (.62, -.08), (.56, -.13), (.30, -.10)]), GUN, .02, .07, .03)
        k.plate(T([(.54, .20), (.84, .15), (.95, .05), (.95, -.05), (.84, -.15), (.54, -.20), (.60, 0)]), org, .06, .08, .04, panel=.3, tilt=tuple(np.array(pol(-.2, a))))
        k.decal(T(rect(.80, 0, .03, .16)), lit("ffb050", 1.0 + .5 * np.sin(TAU * t + i * 2)), 1)
        k.tube(*T([(.30, .0)])[0], *T([(.60, 0)])[0], .045, steel("a8aeb8", .2), z=.08)
    k.plate(both([(.24, .48), (.44, .24), (.48, -.10), (.30, -.42), (.12, -.52)]), wht, .10, .14, .07, dome=.06, panel=.34, rivets=.14)
    k.plate(both([(.14, .44), (.26, .34), (.22, .22), (0, .20)]), org, .30, .03, .02)
    k.lamps(-.06, .32, .06, 0, 3, "ffb050")
    kick = .09 * max(s, 0)
    k.gun(0, -.16, -.82, .075, .20, kick=kick)
    k.plate(both([(.26, .16), (.34, .02), (.22, -.18), (0, -.24)]), IRON, .28, .06, .04)
    k.slit(0, -.01, .46, .10, "ff3a30", at=c, part=.32, glow=2.2)
    for m in (-1, 1):
        k.decal([(m * .34, .20), (m * .41, .16), (m * .44, -.06), (m * .37, -.02)], paint("b8641e"))

def Mech(k, t, s, c):
    """Assault walker: cockpit block, shoulder rocket boxes, a cannon for each arm."""
    org, dk = paint("ae6428"), paint("4a4c54")
    for m in (-1, 1):
        g = .07 * s * m
        hip, knee, ank = (m * .22, -.16), (m * .44, -.38 + g * .5), (m * .30, -.70 + g)
        k.tube(*hip, *knee, .085, IRON, z=.04)
        k.plate([(knee[0] - m * .09, knee[1] + .12), (knee[0] + m * .10, knee[1] + .06), (knee[0] + m * .06, knee[1] - .12), (ank[0] + m * .09, ank[1] + .04), (ank[0] - m * .06, ank[1] + .04)], org, .10, .07, .035, rivets=.1)
        k.tube(knee[0] - m * .10, knee[1] - .04, ank[0] - m * .05, ank[1] + .04, .025, steel("aeb4be", .2), z=.10)
        k.plate([(ank[0] - m * .10, ank[1] + .04), (ank[0] + m * .12, ank[1] + .04), (ank[0] + m * .17, ank[1] - .12), (ank[0] + m * .05, ank[1] - .19), (ank[0] - m * .13, ank[1] - .12)], dk, .14, .08, .03, seams=((ank[0], ank[1] - .02, ank[0], ank[1] - .2),))
        # Arm cannon.
        k.plate([(m * .50, .40), (m * .82, .42), (m * .94, .22), (m * .88, .0), (m * .56, .02)], org, .08, .12, .05, panel=.3, rivets=.12)
        k.gun(m * .73, .04, -.56, .088, .10, kick=.09 * max(s * m, 0))
        k.tube(m * .87, .0, m * .87, -.28, .034, GUN, z=.10)
        # Rockets.
        k.plate(rect(m * .52, .66, .36, .34), dk, .06, .12, .04, rivets=.1)
        for i in range(2):
            for j in range(2):
                x, y = m * (.44 + i * .16), .73 - j * .14
                k.decal(gon(x, y, .058, 10), DARK, 1); k.decal(gon(x, y, .030, 8), lit("ff6a30", .9))
        k.jet(m * .16, .74, .09, .04, "62d8f4", 1.0 + .4 * c)
    k.plate(both([(.30, .60), (.48, .46), (.44, .10), (.26, -.08), (.16, -.28)]), org, .12, .16, .07, panel=.32)
    k.plate(both([(.26, .44), (.34, .34), (.24, .08), (.10, .02)]), IRON, .30, .05, .04)
    k.slit(0, .33, .44, .060, "58d4f0", glow=1.9)
    for x, w in ((-.13, .10), (.02, .05), (.12, .05)):
        k.slit(x, .16, w, .070, "ff6a30" if x < 0 else "58d4f0", glow=1.1 + .5 * c)
    k.gun(.0, .02, -.40, .045, .28, kick=.05 * max(c, 0))
    k.stripes(rect(0, -.08, .56, .08), "c8843a", "1d1a18", 9)
    k.vent(0, -.17, .26, .07, 2, 0, "ff7a30", .8)
    k.scorch(.3, .5, .2); k.scorch(-.3, -.05, .18)

def Guard(k, t, s, c):
    """Gate guard: a slab-sided hull behind two raised shields, twin heavy guns."""
    gry, dk = paint("6a7280"), paint("3c424e")
    for m in (-1, 1):
        q = .03 * s
        k.plate([(m * (.44 + q), .70), (m * (.70 + q), .78), (m * (.94 + q), .52), (m * (.95 + q), .02), (m * (.82 + q), -.26), (m * (.54 + q), -.16)], gry, .06, .12, .05, panel=.32, rivets=.12, tilt=(-.15 * m, 0))
        k.plate([(m * (.62 + q), .58), (m * (.84 + q), .44), (m * (.85 + q), .12), (m * (.64 + q), .16)], dk, .18, .04, .03, tilt=(-.15 * m, 0))
        k.decal(rect(m * (.74 + q), .36, .15, .04, m * -22), lit("ff3a2c", 1.2 + .4 * c), 1)
        k.gun(m * .62, .04, -.88, .085, .12, kick=.10 * max(s * m, 0), color="ff4a40")
        k.jet(m * .24, .78, .11, .04, "ff6a40", 1.1 + .3 * c)
    k.plate(both([(.26, .72), (.42, .48), (.44, .04), (.30, -.36), (.16, -.56), (0, -.60)]), gry, .10, .16, .07, panel=.34, inset=.09)
    k.plate(both([(.20, .60), (.32, .42), (.28, .22), (0, .16)]), dk, .28, .05, .03, rivets=.11)
    k.plate(both([(.36, .16), (.38, .02), (.26, -.14), (0, -.20)]), IRON, .28, .06, .04)
    k.slit(0, .0, .60, .085, "ff342a", at=s, part=.32, glow=2.3)
    k.vent(0, -.34, .24, .16, 4)
    k.lamps(-.09, .40, .06, 0, 4, "ffd9a0")
    k.scorch(.7, -.05, .2); k.scorch(-.2, .6, .2)

def Mine(k, t, s, c):
    """Proximity mine: split armour round a charge, contact horns out, seams running hot."""
    gm, dk = paint("5a6270", .7), IRON
    hot = 1.1 + .9 * max(c, 0)
    for i in range(8):
        a = i * 45 + 90 * t
        L = .93 if i % 2 == 0 else .74
        k.tube(*pol(.40, a), *pol(L - .16, a), .055, IRON, z=.02)
        k.plate(turn([(L - .20, .085), (L - .12, .085), (L, .012), (L, -.012), (L - .12, -.085), (L - .20, -.085)], a), steel("9aa1ad", .24), .02, .07, .035)
        k.decal(turn(rect(L - .165, 0, .025, .15), a), lit("ff3a28", hot * .8))
    k.ell(0, 0, .50, .50, lit("d8281c", hot * .7), -.04, .14)
    for i in range(4):
        a = i * 90 + 90 * t + 45
        o = .02 * (1 + c)
        k.plate(turn([(.17 + o, .13), (.36 + o, .33), (.50 + o, .24), (.58 + o, .08), (.58 + o, -.08), (.50 + o, -.24), (.36 + o, -.33), (.17 + o, -.13)], a), gm, .12, .10, .05, dome=.05, inset=.075, rivets=.13)
        k.decal(turn(rect(.44 + o, 0, .05, .16), a), DARK, 1)
    k.plate(gon(0, 0, .22, 8, 22.5), dk, .20, .10, .04, rivets=.1)
    k.decal(gon(0, 0, .12, 8, 22.5), DARK, 1)
    for i in range(3):
        k.decal(turn(rect(.052, 0, .075, .040), i * 120 + 90), lit("ff3a28", 1.2 + hot * .6))

def Cog(k, t, s, c):
    """Bore cutter: carbide teeth round a brass wheel, the spindle running red."""
    brs, dk = steel("9a6c30", .34), paint("4c3a26")
    rot = t * 36
    rim = []
    for i in range(10):
        for da, r in ((-12, .70), (-7, .80), (6, .86), (11, .70)):
            rim.append(pol(r, i * 36 + da + rot))
    k.plate(rim, brs, .02, .10, .04)
    for i in range(10):
        a = i * 36 + rot
        k.plate(turn([(.68, -.13), (.80, -.12), (.96, .10), (.82, .13), (.70, .09)], a), steel("a2a6ae", .22), .08, .07, .03)
        k.ell(*pol(.755, a), .022, .022, IRON, .16, .02)
    k.ring(0, 0, .57, .17, dk, .10, .05)
    k.ring(0, 0, .65, .035, brs, .13, .04)
    for i in range(10):
        k.decal(turn(rect(.57, 0, .09, .03), i * 36 + rot + 18), lit("ff7a24", .7), 1)
    k.plate(gon(0, 0, .50, 24), DARK, .12, .02, .02)
    for i in range(5):
        a = i * 72 + rot * 2
        k.plate(turn([(.12, .11), (.34, .05), (.52, .11), (.52, -.05), (.34, -.09), (.12, -.10)], a), brs, .13, .07, .03)
    k.plate(gon(0, 0, .25, 10, rot), dk, .19, .10, .05, rivets=.1)
    k.ring(0, 0, .155, .05, brs, .29)
    k.decal(gon(0, 0, .11, 12), DARK, 1)
    k.decal(gon(0, 0, .06, 6, rot), lit("ff7420", 2.0 + .4 * c))
    for i in range(3):
        k.decal(turn(rect(.09, 0, .05, .02), i * 120 - rot * 3), lit("ffc070", 1.5))

def Welder(k, t, s, c):
    """Breaker's drone: a blast-masked body with two arc-torch arms."""
    brs, dk = paint("96622c"), paint("44403e")
    for m in (-1, 1):
        g = .05 * s * m
        sh, el, wr = (m * .36, .26), (m * .80, .34 + g), (m * .66, -.30 + g)
        k.tube(*sh, *el, .085, brs, z=.04, bands=((.1, .3, 1.2),))
        k.ell(*el, .125, .125, IRON, .07, .07); k.ell(*el, .05, .05, brs, .13, .03)
        k.tube(*el, *wr, .070, dk, .058, .08, ((.12, .5, 1.3), (.86, 1, 1.35)))
        k.tube(el[0] - m * .10, el[1] - .10, wr[0] - m * .09, wr[1] + .06, .024, steel("b2b8c2", .2), z=.12)
        k.rope(bow(sh, wr, m * .35), .020, .020, DARK, .06)
        tip = (m * .54, -.74 + g)
        k.tube(*wr, *tip, .045, GUN, .026, .10, ((0, .3, 1.4),))
        on = .5 + .5 * np.sin(TAU * t + (0 if m > 0 else 2.2))
        k.ell(*tip, .034 + .02 * on, .034 + .02 * on, lit("dff8ff", 2.4), .12)
        r = np.random.default_rng(int(t * 4) * 2 + (m > 0) + 11)
        for i in range(6):
            a = r.uniform(200, 340)
            L = r.uniform(.08, .20) * (.5 + on)
            k.rope([tip, (tip[0] + pol(L, a)[0], tip[1] + pol(L, a)[1])], .010, .001, lit("8fe0ff", 2), .10)
        k.tube(m * .22, .54, m * .24, .90, .075, dk, z=.02, ribs=5)
        k.decal(rect(m * .24, .87, .11, .035), lit("ff7a28", 1.3 + .4 * c))
    k.plate(both([(.22, .64), (.44, .42), (.46, .02), (.26, -.28), (.10, -.38)]), brs, .10, .14, .07, dome=.05, panel=.3, rivets=.13)
    k.plate(both([(.20, .36), (.36, .24), (.32, -.12), (.16, -.40), (0, -.48)]), steel("6c707a", .36), .28, .08, .05, dome=.04, inset=.06)
    k.slit(0, .08, .46, .09, "ffac38", glow=1.9 + .3 * c)
    for m in (-1, 1):
        k.vent(m * .12, -.17, .13, .13, 3, m * 14)
    k.scorch(-.3, .4, .2); k.scorch(.1, -.35, .2)

def Racer(k, t, s, c):
    """Strike racer: a needle hull with forward canards and razor wings, coolant lines lit."""
    mag, vio = paint("a02468", .4, .28), paint("4c2478", .4, .3)
    f = .05 * s
    for m in (-1, 1):
        k.plate([(m * .14, .10), (m * .52, .28 + f), (m * .91, .64 + f), (m * .92, .82 + f), (m * .60, .62 + f), (m * .16, .56)], vio, .0, .05, .025, tilt=(-.2 * m, 0), panel=.3, rot=m * 38)
        k.plate([(m * .50, .30 + f), (m * .92, .68 + f), (m * .93, .40 + f), (m * .90, .22 + f), (m * .85, .50 + f)], GUN, .04, .04, .02)
        k.cracks([[(m * .20, .16), (m * .54, .34 + f), (m * .87, .67 + f)]], "38e8ff", 1.6, .010)
        k.plate([(m * .08, -.34), (m * .36, -.52 - f), (m * .40, -.66 - f), (m * .08, -.52)], vio, .06, .04, .02)
        k.jet(m * .17, .68, .11, .06, "48e8ff", 1.7 + .5 * c)
        k.tube(m * .17, .50, m * .17, .12, .085, IRON, .05, .10, ((.7, 1, 1.15),))
        k.tube(m * .26, .02, m * .26, -.44, .024, GUN, z=.06)
        k.decal(rect(m * .26, -.43, .035, .03), lit(SHOT, 1.6))
    k.plate(both([(.05, .74), (.11, .50), (.15, .06), (.10, -.40), (0, -.96)]), mag, .12, .12, .06, dome=.06, panel=.34)
    k.plate(both([(.04, .22), (.085, .04), (.065, -.24), (0, -.38)]), Mat("0a1424", .3, .06), .28, .04, .03, dome=.03)
    k.cracks([[(-.05, -.42), (-.012, -.80)], [(.05, -.42), (.012, -.80)]], "38e8ff", 1.2, .007)
    k.decal([(-.05, .40), (.05, .40), (.03, .60), (-.03, .60)], lit("38e8ff", .9 + .4 * c), 1)

def Enforcer(k, t, s, c):
    """Riot gunship: a broad armoured brow, two heavy cannon, warning bars burning in turn."""
    ind, dk = paint("3a3f72"), paint("23264a")
    for m in (-1, 1):
        k.plate([(m * .24, .66), (m * .58, .78), (m * .92, .50), (m * .96, .10), (m * .82, -.30), (m * .60, -.44), (m * .34, -.20)], ind, .04, .12, .06, panel=.34, rivets=.13, tilt=(-.12 * m, 0))
        k.plate([(m * .70, .62), (m * .94, .44), (m * .97, .06), (m * .84, -.22), (m * .80, .10)], dk, .13, .06, .03)
        k.cracks([[(m * .74, .52), (m * .83, .12), (m * .80, -.22)]], "38d8f0", 1.3, .010)
        k.gun(m * .52, -.04, -.92, .10, .16, kick=.11 * max(s * m, 0), color="ff4fb4")
        k.gun(m * .30, -.30, -.70, .045, .14, kick=.06 * max(-s * m, 0), color="ff4fb4", brake=False)
        on = 2.0 if (t < .5) == (m < 0) else .25
        k.plate(rect(m * .32, .60, .40, .15, m * 8), DARK, .20, .05, .03)
        k.decal(rect(m * .32, .60, .34, .07, m * 8), lit("ff2a46" if m < 0 else "3c6cff", on))
        k.jet(m * .44, .82, .10, .0, "38d8f0", 1.2)
    k.plate(both([(.20, .50), (.38, .30), (.36, -.14), (.20, -.46), (0, -.56)]), ind, .16, .14, .07, panel=.34)
    k.plate(both([(.22, .32), (.30, .16), (.22, -.14), (0, -.24)]), IRON, .32, .06, .04, rivets=.1)
    k.slit(0, .06, .46, .075, "ffc83c", at=c, part=.5, glow=2.1)
    k.vent(0, -.32, .20, .13, 3)
    k.lamps(-.10, .40, .067, 0, 4, "cfe0ff")
    k.scorch(.75, -.1, .2); k.scorch(-.4, .3, .2)

def Wisp(k, t, s, c):
    """Plasma stalker: a glassy hood over a burning cleft, hooked forelimbs, filaments trailing behind."""
    glass, bone = crystal("2c7896"), chitin("3d6c80", .22)
    for i in range(9):
        a = 90 + (i - 4) * 13
        L = .96 - .05 * abs(i - 4)
        w = .20 * np.sin(TAU * t + i * .8)
        p = [(pol(.1 + q * (L - .1), a)[0] + w * q * .5 * np.sin(q * 5 + TAU * t + i), pol(.1 + q * (L - .1), a)[1]) for q in np.linspace(0, 1, 12)]
        k.rope(p, .040, .003, lit("2aa4d8" if i % 2 else "1e5cb0", .9), -.04)
        k.rope(p[:8], .014, .003, lit("b8f4ff", 1.5), .02)
    for m in (-1, 1):
        k.plate(soft([(m * .04, .44), (m * .30, .34), (m * .56, .02), (m * .62, -.34), (m * .50, -.22), (m * .40, -.38), (m * .30, -.28), (m * .20, -.50), (m * .08, -.40)], 6), glass, .06, .06, .04, dome=.13, ridge=.11)
        k.rope([(m * .10, .38), (m * .34, .18), (m * .52, -.06), (m * .61, -.32)], .026, .008, bone, .16)
        for x, y, tx, ty, b in ((.40, -.20, .56, -.82, .22), (.20, -.30, .24, -.94, .26)):
            k.rope(bow((m * x, y), (m * tx + m * .04 * s, ty), m * (b + .06 * c)), .042, .003, bone, .14)
        k.cracks([bow((m * .14, .26), (m * .46, -.16), m * -.12), bow((m * .12, .10), (m * .32, -.24), m * -.1)], "7fecff", .9 + .4 * c, .008)
    k.plate(soft(both([(.05, .54), (.15, .28), (.17, -.08), (.08, -.40), (0, -.52)]), 6), bone, .18, .05, .04, dome=.08)
    w = .035 + .012 * s
    k.decal(both([(.012, .30), (w + .035, .0), (.02, -.36), (0, -.44)]), DARK, 1)
    k.decal(both([(.004, .24), (w, .0), (.008, -.32), (0, -.38)]), lit("8ff4ff", 2.2))

def Hulk(k, t, s, c):
    """Walking wreck: slabs of a dead ship pulled round a reactor, ending in two piston rams."""
    stl, dk = paint("5c6880", .9), paint("3a4252", .9)
    for m in (-1, 1):
        d = .06 * s * m
        k.plate([(m * .34, .50), (m * .62, .64), (m * .92, .46), (m * .95, .14), (m * .74, .0), (m * .44, .08)], stl, .10, .16, .07, dome=.04, panel=.32, rivets=.13, tilt=(-.1 * m, .1))
        k.tube(m * .70, .10, m * .72, -.34 + d, .10, IRON, z=.06, ribs=5)
        k.tube(m * .56, .06, m * .58, -.30 + d, .035, steel("aeb4be", .2), z=.10)
        k.plate([(m * .50, -.26 + d), (m * .90, -.24 + d), (m * .97, -.52 + d), (m * .88, -.80 + d), (m * .60, -.84 + d), (m * .48, -.58 + d)], dk, .10, .16, .06, dome=.03, panel=.3, rivets=.12)
        k.plate([(m * .54, -.66 + d), (m * .92, -.64 + d), (m * .86, -.86 + d), (m * .60, -.89 + d)], steel("878e9c", .3), .22, .06, .03, seams=[(m * (.66 + i * .11), -.6 + d, m * (.66 + i * .10), -.92 + d) for i in range(2)])
        k.decal(rect(m * .72, -.44 + d, .22, .045), lit("52cdf2", 1.0 + .4 * c), 1)
        k.tube(m * .30, .56, m * .40, .92, .055, dk, z=.02, bands=((.7, 1, 1.3),))
        k.scorch(m * .8, .4, .2)
    k.plate([(-.40, .50), (-.12, .66), (.26, .60), (.46, .34), (.50, -.10), (.30, -.44), (.04, -.58), (-.28, -.48), (-.48, -.14), (-.46, .22)], dk, .06, .16, .08, dome=.03, panel=.32, rot=12)
    k.plate([(-.36, .28), (-.10, .14), (-.16, -.20), (-.30, -.36), (-.44, -.10)], stl, .22, .07, .04, rivets=.11)
    k.plate([(.38, .20), (.14, .12), (.18, -.22), (.26, -.38), (.44, -.10)], stl, .22, .07, .04, rivets=.11)
    k.plate(gon(0, -.10, .16, 8, 22.5), IRON, .20, .05, .03)
    k.decal(gon(0, -.10, .10, 6, t * 60), lit("5cdcff", 1.7 + .4 * c), 1)
    k.cracks([[(-.04, .06), (-.12, .16), (-.06, .30)], [(.10, -.22), (.12, -.36), (.04, -.50)], [(-.14, -.16), (-.28, -.10), (-.40, -.18)]], "52cdf2", 1.3 + .4 * c, .013)
    k.plate(both([(.14, .62), (.28, .48), (.24, .32), (0, .26)]), stl, .24, .12, .05, dome=.03)
    k.slit(0, .42, .34, .06, "a4f2ff", at=s, part=.4, glow=2.2)

def Prism(k, t, s, c):
    """Beam splitter: a black tripod frame holding cut glass, light running down to its emitter."""
    frame, dk = paint("4a4654", .6), IRON
    hues = ("ff5a6a", "ffb84a", "62e08a", "5aa8ff")
    A, B, C = (0, .84), (-.86, -.34), (.86, -.34)
    G = [(0, .56), (-.56, -.22), (.56, -.22)]
    mid = (0, .02)
    for i in range(3):
        p, q = G[i], G[(i + 1) % 3]
        h = ((p[0] + q[0]) / 2, (p[1] + q[1]) / 2)
        for j, (u, v) in enumerate(((p, h), (h, q))):
            cx, cy = (u[0] + v[0] + mid[0]) / 3, (u[1] + v[1] + mid[1]) / 3
            r = np.hypot(cx, cy) + 1e-6
            k.plate([u, v, mid], crystal(("626880", "7c8298", "50566e")[i]), .10, .02, .015, tilt=(-cx / r * (.4 + .5 * j), -cy / r * (.5 + .4 * j)))
        # Split light travels round the facets.
        hue = hues[(i + int(t * 4)) % 4]
        k.cracks([[mid, ((mid[0] + p[0]) / 2 + .03, (mid[1] + p[1]) / 2), p]], hue, 1.4, .016)
        k.decal([(mid[0] * .4 + h[0] * .6, mid[1] * .4 + h[1] * .6), (h[0] * .9 + p[0] * .08, h[1] * .9 + p[1] * .08), (h[0] * .75 + p[0] * .2, h[1] * .75 + p[1] * .2)], lit(hue, .7))
    for i, (p, q) in enumerate(((A, B), (B, C), (C, A))):
        ex, ey = q[0] - p[0], q[1] - p[1]
        L = np.hypot(ex, ey)
        nx, ny = -ey / L * .13, ex / L * .13
        k.plate([p, q, (q[0] * .80 + nx * .4, q[1] * .80 + ny * .4), (p[0] * .80 + nx * .4, p[1] * .80 + ny * .4)], frame, .12, .08, .04, rivets=.12)
        k.tube(p[0] + ex * .36 + nx * .2, p[1] + ey * .36 + ny * .2, p[0] + ex * .64 + nx * .2, p[1] + ey * .64 + ny * .2, .06, GUN, z=.12, ribs=6)
    for p, a in ((A, 90), (B, 205), (C, 335)):
        k.plate(move(turn([(-.14, .13), (.02, .12), (.15, .03), (.15, -.03), (.02, -.12), (-.14, -.13)], a), *p), dk, .18, .08, .04, rivets=.1)
        k.decal(move(turn(rect(.02, 0, .03, .11), a), *p), lit("ff5ac0", 1.1 + .5 * c), 1)
    k.plate(both([(.17, -.16), (.22, -.34), (.14, -.52)]), dk, .22, .10, .04, inset=.05)
    k.gun(0, -.42, -.94, .080, .20, kick=.08 * max(s, 0), hot=1.2)
    k.ring(0, .02, .15, .05, steel("b4b6c2", .2), .20)
    k.ell(0, .02, .115, .115, lit("ff6cc4", 1.5 + .4 * c), .16, .06)
    k.ell(0, .02, .05, .05, lit("ffffff", 2.0), .22)

def Mirror(k, t, s, c):
    """Deflector: a blade-edged hull polished to a mirror, a violet slit down its spine."""
    chrome, dk = Mat("aab6c8", 1.0, .10, 0, .10, 0), paint("3c3f5a")
    o = .04 * s
    for m in (-1, 1):
        k.plate([(m * (.40 + o), .58), (m * (.66 + o), .30), (m * (.72 + o), -.22), (m * (.44 + o), -.66), (m * (.50 + o), -.20), (m * (.50 + o), .22)], dk, .0, .06, .03, rivets=.12)
        k.tube(m * .30, .20, m * (.56 + o), .20, .04, GUN, z=.02); k.tube(m * .30, -.20, m * (.56 + o), -.20, .04, GUN, z=.02)
        k.cracks([[(m * (.58 + o), .32), (m * (.62 + o), -.20), (m * (.54 + o), -.46)]], "9a6cff", 1.1 + .4 * c, .009)
        # Four long facets a side.
        k.plate([(0, .94), (m * .30, .50), (m * .12, .26), (0, .34)], chrome, .12, .04, .015, tilt=(-.55 * m, .55))
        k.plate([(m * .30, .50), (m * .47, .20), (m * .47, -.22), (m * .14, -.10), (m * .12, .26)], chrome, .10, .04, .015, tilt=(-.75 * m, .05))
        k.plate([(m * .47, -.22), (m * .28, -.56), (0, -.94), (0, -.40), (m * .14, -.10)], chrome, .11, .04, .015, tilt=(-.45 * m, -.45))
        # A reflection sliding down the plates, one band a frame.
        y = .70 - t * 1.36
        k.decal([(m * .04, y), (m * .44, y + .20), (m * .44, y + .27), (m * .04, y + .11)], Mat("f4f8ff", 0, .3, 0, 0, 0, .55))
    k.plate(both([(.05, .40), (.13, .22), (.13, -.16), (.05, -.42), (0, -.48)]), dk, .22, .07, .04)
    k.decal(both([(.02, .28), (.05, .06), (.02, -.30), (0, -.34)]), DARK, 1)
    k.decal(both([(.008, .22), (.030, .04), (.008, -.25), (0, -.28)]), lit("8a5cff", 2.2 + .4 * c))
    k.decal(gon(0, .04, .045, 6), lit("e6d8ff", 2.2))

def Shade(k, t, s, c):
    """Stealth predator: a black ray's hull, wings in rags of armour, claws under a hooded slit."""
    blk, vio = Mat("2c2244", .5, .28, .15, .3, .003), chitin("4c3080", .25)
    for m in (-1, 1):
        u = .07 * s
        k.plate([(m * .10, .52), (m * .34, .44), (m * .62, .60 + u), (m * .80, .85 + u), (m * .92, .40 + u), (m * .91, -.10 + u), (m * .84, -.46 + u), (m * .76, -.12 + u * .6), (m * .62, -.60 + u * .6), (m * .52, -.16), (m * .38, -.46), (m * .28, -.10), (m * .10, -.20)],
                blk, .0, .06, .03, dome=.06, panel=.36, rot=m * 24)
        k.rope([(m * .14, .30), (m * .58, .36 + u * .6), (m * .78, .77 + u)], .055, .008, vio, .07)
        for q in ((m * .84, -.40 + u), (m * .62, -.54 + u * .6), (m * .38, -.42)):
            k.rope(bow((m * .50, .34 + u * .5), q, m * -.05), .034, .005, vio, .05)
        k.cracks([[(m * .40, .34), (m * .68, .20 + u), (m * .86, -.22 + u)], [(m * .30, .22), (m * .50, .02), (m * .58, -.34)]], "b050ff", .9 + .5 * c, .008)
        k.plate([(m * .13, -.22), (m * .25, -.34), (m * (.25 + .03 * c), -.62), (m * (.11 + .03 * c), -.94), (m * (.15 + .02 * c), -.58)], steel("6e6488", .22), .14, .07, .035)
    k.plate(both([(.05, .78), (.13, .50), (.27, .24), (.28, -.10), (.14, -.40), (0, -.56)]), blk, .10, .10, .06, dome=.10)
    k.plate(both([(.03, .66), (.07, .40), (.05, .12), (0, .06)]), vio, .28, .04, .02)
    k.plate(both([(.22, .20), (.27, .06), (.14, -.02), (0, -.12)]), vio, .26, .06, .03)
    k.eyes(.125, -.09, .20, .055, "ff5ae0", 26, 2.3, False)
    k.decal(both([(.012, -.26), (.02, -.34), (0, -.46)]), lit("ff5ae0", 1.0 + .5 * c))

def Herald(k, t, s, c):
    """Eclipse herald: a black hull crossing a broken crown of burning blades, cleft by one vertical light."""
    blk, gold, vio = Mat("221a34", .7, .24, .3, .3, .002), steel("c08a34", .24), paint("43306a", .4, .3)
    for i in range(10):
        a = 90 + (i - 4.5) * 27
        g = .035 * np.sin(TAU * t + i * TAU / 5)
        L = .94 if i % 2 else .84
        k.plate(turn([(.54 + g, .07), (.66 + g, .085), (L + g, 0), (.66 + g, -.085), (.54 + g, -.07)], a), gold, -.02, .06, .03, tilt=(0, 0))
        k.decal(turn(rect(.68 + g, 0, .16, .018), a), lit("ffc85a", 1.3 + .5 * np.sin(TAU * t + i)))
    k.ring(0, 0, .57, .10, lit("ff8a24", 1.0 + .2 * c), -.04, .04, a0=-42, sweep=264)
    k.ring(0, 0, .57, .035, lit("fff0b8", 1.8), .02, .02, a0=-42, sweep=264)
    for i in range(4):
        k.ring(0, 0, .57, .16, vio, .0, .07, a0=(-46, 44, 122, 212)[i], sweep=14)
    for m in (-1, 1):
        # Forward horns: the hull's two prows reaching for the player.
        k.plate([(m * .18, .30), (m * .42, .30), (m * .56, .02), (m * .58, -.36), (m * .44, -.94 + .02 * s), (m * .38, -.52), (m * .26, -.26), (m * .10, -.10)], vio, .08, .12, .06, dome=.04, panel=.34, rot=m * 70)
        k.plate([(m * .44, .10), (m * .54, -.10), (m * .54, -.38), (m * .44, -.80), (m * .47, -.34)], gold, .20, .04, .02)
        k.gun(m * .25, -.24, -.66, .050, .10, kick=.06 * max(s * m, 0), color="ff9a40")
    k.plate(both([(.08, .54), (.30, .36), (.40, .04), (.30, -.28), (.10, -.52), (0, -.58)]), blk, .12, .16, .09, dome=.08, panel=.36)
    k.plate(both([(.06, .44), (.16, .20), (.17, -.10), (.06, -.42), (0, -.48)]), gold, .32, .05, .03)
    w = .055 + .015 * s
    k.decal(both([(.012, .34), (w + .03, .04), (.014, -.34), (0, -.38)]), DARK, 1)
    k.decal(both([(.006, .28), (w, .04), (.008, -.29), (0, -.33)]), lit("a040ff", 2.0))
    k.decal(both([(.003, .18), (w * .4, .04), (.003, -.18), (0, -.20)]), lit("fff0d0", 2.2))

def draw(job):
    name, f = job
    t = f / FRAMES
    k = Canvas(name)
    globals()[name](k, t, np.sin(TAU * t), np.cos(TAU * t))
    return k.finish()

def look_sheet(names, cells, path):
    """Every kind over dark, mid and bright skies: large, then at the size it has in play."""
    W, H, cols = 560, 262, 3
    big = Image.new("RGB", (cols * W, -(-len(names) // cols) * H), (18, 20, 30))
    d = ImageDraw.Draw(big)
    for i, name in enumerate(names):
        px, py = (i % cols) * W, (i // cols) * H
        for j, bg in enumerate(((14, 16, 30), (96, 92, 110), (205, 196, 176))):
            d.rectangle((px + 256 + j * 100, py, px + 355 + j * 100, py + 256), fill=bg)
        im = Image.fromarray(cells[(name, 0)], "RGBA")
        big.paste(im, (px, py), im)
        for j in range(3):
            y = py + 4
            for f, q in ((1, 90), (2, 64), (3, 44)):
                sm = Image.fromarray(cells[(name, f)], "RGBA").resize((q, q), Image.BOX if q < 50 else Image.LANCZOS)
                big.paste(sm, (px + 256 + j * 100 + 50 - q // 2, y), sm)
                y += q + 14
        d.text((px + 4, py + 4), name, fill=(200, 210, 230))
    big.save(path)

def main():
    arg = lambda n: sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
    names = arg("--only").split(",") if arg("--only") else ORDER
    jobs = [(n, f) for n in names for f in range(FRAMES)]
    with ProcessPoolExecutor(6) as pool:
        cells = dict(zip(jobs, pool.map(draw, jobs)))
    if arg("--look"):
        look_sheet(names, cells, arg("--look"))
        return
    atlas = Image.new("RGBA", (COLS * CELL, COLS * CELL), (8, 9, 13, 0))
    for (name, f), im in cells.items():
        n = ORDER.index(name) * FRAMES + f
        atlas.paste(Image.fromarray(im, "RGBA"), ((n % COLS) * CELL, (n // COLS) * CELL))
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    out = os.path.join(root, "Assets", "Resources", "Sprites", "enemies-00.png")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    atlas.save(out, optimize=True)
    print("wrote", out, atlas.size)
    if arg("--sheet"):
        q = 128
        big = Image.new("RGB", (COLS * q, 10 * (q + 14)), (30, 32, 44))
        d = ImageDraw.Draw(big)
        for (name, f), im in cells.items():
            n = ORDER.index(name) * FRAMES + f
            sm = Image.fromarray(im, "RGBA").resize((q, q), Image.LANCZOS)
            x, y = (n % COLS) * q, (n // COLS) * (q + 14)
            big.paste(sm, (x, y), sm)
            if f == 0:
                d.text((x + 4, y + q), name, fill=(200, 210, 230))
        big.save(arg("--sheet"))

if __name__ == "__main__":
    main()
