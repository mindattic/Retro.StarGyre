"""Draws StarGyre's enemy sprite atlas (RSG-T90): original art, made here and nowhere else.

Each enemy is a handful of solid parts (balls, limbs, bevelled plates) laid out in a unit cell, +Y toward the tunnel's
centre and -Y toward the player. The parts are depth-buffered, lit from the upper left, shaded in soft cel steps and
outlined, so every creature comes out in the same pre-rendered arcade style. Four frames each, looping.

    python tools/make_sprites.py            writes Assets/Resources/Sprites/enemies-00.png
    python tools/make_sprites.py --sheet X  also writes a labelled contact sheet to X

The atlas order is ORDER below; Art/SpriteKit.cs reads the same order from the EnemyKind enum.
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

CELL, SS, FRAMES, COLS = 128, 2, 4, 16
N = CELL * SS
TAU = np.pi * 2
ax = (np.arange(N) + 0.5) / N * 2 - 1
X, Y = np.meshgrid(ax, -ax)

# Must match EnemyKind in Assets/Scripts/Play/Enemy.cs.
ORDER = ["Drone", "Weaver", "Gunner", "Bruiser", "Satellite", "SatelliteCore", "Gold", "Bat",
         "Whale", "Angler", "Germ", "Bug", "Leech", "Pincer", "Claw", "Crane",
         "Turret", "Scrap", "Frost", "Glacier", "Ember", "Magmite", "Wasp", "Spore",
         "Sentry", "Mech", "Guard", "Mine",
         "Cog", "Welder", "Racer", "Enforcer", "Wisp", "Hulk", "Prism", "Mirror", "Shade", "Herald"]


def hexc(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])


class Canvas:
    def __init__(self):
        self.z = np.full((N, N), -9.0)
        self.col = np.zeros((N, N, 3))
        self.nrm = np.zeros((N, N, 3))
        self.nrm[..., 2] = 1
        self.emi = np.zeros((N, N))
        self.spec = np.zeros((N, N))
        self.id = np.zeros((N, N), int)
        self.count = 0

    def _put(self, mask, z, n, color, glow, spec):
        m = mask & (z > self.z)
        self.count += 1
        self.z[m] = z[m]
        c = color if isinstance(color, np.ndarray) and color.ndim == 3 else np.broadcast_to(hexc(color) if isinstance(color, str) else color, (N, N, 3))
        self.col[m] = c[m]
        self.nrm[m] = n[m]
        self.emi[m] = glow
        self.spec[m] = spec
        self.id[m] = self.count

    def ball(self, x, y, rx, ry=None, z=0.0, rz=None, rot=0.0, color="888888", glow=0.0, spec=0.5, stripes=None):
        ry = rx if ry is None else ry
        rz = min(rx, ry) if rz is None else rz
        a = np.radians(rot)
        dx, dy = X - x, Y - y
        u = (dx * np.cos(a) + dy * np.sin(a)) / rx
        v = (-dx * np.sin(a) + dy * np.cos(a)) / ry
        q = 1 - u * u - v * v
        h = np.sqrt(np.clip(q, 0, 1))
        nu, nv, nz = u / rx, v / ry, h / rz
        nx, ny = nu * np.cos(a) - nv * np.sin(a), nu * np.sin(a) + nv * np.cos(a)
        n = np.stack([nx, ny, nz], -1)
        n /= np.linalg.norm(n, axis=-1, keepdims=True) + 1e-9
        col = color
        if stripes:
            other, freq, phase = stripes
            band = (np.sin(v * freq + phase + h * 0.8) > 0)[..., None]
            col = np.where(band, hexc(other), hexc(color))
        self._put(q > 0, z + rz * h, n, col, glow, spec)

    def limb(self, x0, y0, x1, y1, r0, r1=None, z0=0.0, z1=None, color="888888", glow=0.0, spec=0.4):
        r1 = r0 if r1 is None else r1
        z1 = z0 if z1 is None else z1
        dx, dy = x1 - x0, y1 - y0
        L2 = dx * dx + dy * dy + 1e-9
        t = np.clip(((X - x0) * dx + (Y - y0) * dy) / L2, 0, 1)
        r = r0 + (r1 - r0) * t
        px, py = X - (x0 + dx * t), Y - (y0 + dy * t)
        d2 = px * px + py * py
        h = np.sqrt(np.clip(r * r - d2, 0, None))
        n = np.stack([px, py, h + 1e-4], -1)
        n /= np.linalg.norm(n, axis=-1, keepdims=True) + 1e-9
        self._put(d2 < r * r, z0 + (z1 - z0) * t + h, n, color, glow, spec)

    def plate(self, pts, z=0.0, bevel=0.05, height=0.06, color="888888", glow=0.0, spec=0.5, hazard=None):
        pts = np.asarray(pts, float)
        inside = np.zeros((N, N), bool)
        best = np.full((N, N), 9.0)
        gx, gy = np.zeros((N, N)), np.zeros((N, N))
        k = len(pts)
        for i in range(k):
            (ax0, ay0), (bx, by) = pts[i], pts[(i + 1) % k]
            ex, ey = bx - ax0, by - ay0
            t = np.clip(((X - ax0) * ex + (Y - ay0) * ey) / (ex * ex + ey * ey + 1e-9), 0, 1)
            qx, qy = X - (ax0 + ex * t), Y - (ay0 + ey * t)
            d = np.hypot(qx, qy)
            m = d < best
            best = np.where(m, d, best)
            gx, gy = np.where(m, qx, gx), np.where(m, qy, gy)
            cond = (ay0 > Y) != (by > Y)
            with np.errstate(divide="ignore", invalid="ignore"):
                xi = (bx - ax0) * (Y - ay0) / (by - ay0 + 1e-12) + ax0
            inside ^= cond & (X < xi)
        e = np.clip(best / bevel, 0, 1)
        slope = np.where(e < 1, 0.9, 0.0)
        g = np.hypot(gx, gy) + 1e-9
        n = np.stack([-gx / g * slope, -gy / g * slope, np.ones((N, N))], -1)
        n /= np.linalg.norm(n, axis=-1, keepdims=True)
        col = color
        if hazard:
            other, freq = hazard
            col = np.where((np.sin((X + Y) * freq) > 0)[..., None], hexc(other), hexc(color))
        self._put(inside, z + height * e, n, col, glow, spec)

    # ---- convenience shapes
    def box(self, x, y, w, h, rot=0.0, **k):
        a = np.radians(rot)
        c, s = np.cos(a), np.sin(a)
        self.plate([(x + (px * w * c - py * h * s) / 2, y + (px * w * s + py * h * c) / 2) for px, py in ((-1, -1), (1, -1), (1, 1), (-1, 1))], **k)

    def ngon(self, x, y, r, sides, rot=0.0, **k):
        self.plate([(x + r * np.cos(np.radians(rot) + i * TAU / sides), y + r * np.sin(np.radians(rot) + i * TAU / sides)) for i in range(sides)], **k)

    def star(self, x, y, outer, inner, points, rot=0.0, **k):
        self.plate([(x + (outer if i % 2 == 0 else inner) * np.cos(np.radians(rot) + i * np.pi / points),
                     y + (outer if i % 2 == 0 else inner) * np.sin(np.radians(rot) + i * np.pi / points)) for i in range(points * 2)], **k)

    def eye(self, x, y, r, color="ff3030", z=0.6):
        self.ball(x, y, r * 1.35, color="15151c", z=z - 0.02, rz=0.03)
        self.ball(x, y, r, color=color, glow=1.0, z=z + 0.02, rz=0.05)
        self.ball(x - r * 0.3, y + r * 0.35, r * 0.34, color="ffffff", glow=1.0, z=z + 0.08, rz=0.02)

    def finish(self):
        # A clear border, so nothing touches the next cell in the atlas.
        b = 7 * SS // 2
        self.z[:b], self.z[-b:], self.z[:, :b], self.z[:, -b:] = -9, -9, -9, -9
        mask = self.z > -5
        L = np.array([-0.45, 0.6, 0.66]); L /= np.linalg.norm(L)
        R = np.array([0.8, -0.45, 0.25]); R /= np.linalg.norm(R)
        d = np.clip(self.nrm @ L, 0, 1)
        d = 0.55 * d + 0.45 * np.floor(d * 5 + 0.5) / 5                     # soft cel steps
        rim = np.clip(self.nrm @ R, 0, 1) ** 2
        half = L + np.array([0, 0, 1]); half /= np.linalg.norm(half)
        sp = np.clip(self.nrm @ half, 0, 1) ** 28 * self.spec
        # Contact shading: darker where a nearer part overhangs.
        occ = np.zeros((N, N))
        zz = np.where(mask, self.z, -1.0)
        for ox, oy in ((-6, -6), (-10, -2), (-2, -10), (6, -6), (-6, 6), (0, -14)):
            occ += np.clip(np.roll(zz, (-oy, -ox), (0, 1)) - zz - 0.05, 0, 0.3)
        ao = np.clip(1 - occ * 0.75, 0.45, 1)
        shade = (0.30 + 0.95 * d) * ao
        sat = self.col
        dark = sat * np.array([0.62, 0.66, 1.0])                             # shadows lean blue
        lit = np.where(shade[..., None] < 0.7, dark + (sat - dark) * (shade[..., None] / 0.7), sat) * shade[..., None]
        lit = lit + rim[..., None] * np.array([0.22, 0.42, 0.75]) * 0.55 + sp[..., None]
        out = np.where(self.emi[..., None] > 0, sat * (0.75 + 0.45 * self.nrm[..., 2:3]) * self.emi[..., None] + lit * (1 - self.emi[..., None]), lit)
        # Ink: part edges with a real depth step, then the silhouette.
        ink = np.zeros((N, N), bool)
        for s in (1, 2):
            for a in (0, 1):
                for sg in (s, -s):
                    jump = np.roll(zz, sg, a) - zz
                    ink |= mask & (jump > 0.09) & (np.roll(self.id, sg, a) != self.id)
        out[ink] *= 0.28
        grow = mask.copy()
        for _ in range(5):
            g = np.pad(grow, 1)
            grow = (g[1:-1, 1:-1] | g[:-2, 1:-1] | g[2:, 1:-1] | g[1:-1, :-2] | g[1:-1, 2:])
        edge = grow & ~mask
        rgb = np.where(edge[..., None], np.array([0.03, 0.035, 0.08]), np.clip(out, 0, 1))
        a = grow.astype(float)
        # Average down with alpha weighting; bleed colour under the edge so filtering never picks up black fringes.
        def down(v):
            return v.reshape(CELL, SS, CELL, SS, -1).mean((1, 3))
        A = down(a[..., None])
        C = down(rgb * a[..., None]) / np.maximum(A, 1e-6)
        C = np.where(A > 0.01, C, np.array([0.03, 0.035, 0.08]))
        return (np.clip(np.concatenate([C, A], -1), 0, 1) * 255 + 0.5).astype(np.uint8)


def pol(r, deg):
    a = np.radians(deg)
    return r * np.cos(a), r * np.sin(a)


# ---------------------------------------------------------------- the enemies. s = sin of the loop, c = cos, t = 0..1

def Drone(k, t, s, c):
    for m in (-1, 1):
        k.plate([(m * .2, .3), (m * .9, .12 + .05 * s), (m * .78, -.3 + .05 * s), (m * .25, -.18)], z=.05, color="2f7fd6", bevel=.06)
        k.plate([(m * .55, .12), (m * .84, .08), (m * .76, -.18), (m * .56, -.1)], z=.14, color="8fd4ff", bevel=.03)
        k.ball(m * .5, -.32, .1, .16, z=.1, color="ffb040", glow=.6 + .3 * s)
    k.ball(0, .02, .36, .46, z=.15, color="4fa4f0", spec=.8)
    k.ball(0, .22, .2, .16, z=.42, color="1c3f7a")
    k.eye(0, -.08, .15, "ffd84a", z=.55)


def Weaver(k, t, s, c):
    for i in range(4):
        a = 45 + i * 90 + 10 * s
        x, y = pol(.82, a)
        px, py = pol(.24, a + 55)
        qx, qy = pol(.24, a - 55)
        k.plate([(px, py), (x, y), (qx, qy), (0, 0)], z=.05, color="a13fe0", bevel=.06)
        gx, gy = pol(.58, a)
        k.ball(gx, gy, .07, z=.15, color="ff8cff", glow=1)
    k.ball(0, 0, .34, z=.12, color="7a28b8", spec=.9)
    k.ngon(0, 0, .22, 6, 30, z=.45, color="d9a8ff", bevel=.05)
    k.eye(0, 0, .12 + .015 * c, "58ffb0", z=.6)


def Gunner(k, t, s, c):
    k.limb(0, -.1, 0, -.78 + .05 * s, .12, .1, .25, color="4a4f5c", spec=.9)
    k.ball(0, -.82 + .05 * s, .13, .09, z=.35, color="ff4f8c", glow=1)
    for m in (-1, 1):
        k.plate([(m * .18, .42), (m * .72, .34), (m * .88, -.12), (m * .6, -.42), (m * .3, -.2)], z=.05, color="e0702a", bevel=.07)
        k.limb(m * .66, 0, m * .66, -.55, .07, .05, .16, color="5a5f6c")
        k.box(m * .5, .16, .2, .1, m * -12, z=.18, color="ffd9a0", bevel=.02)
    k.ball(0, .12, .36, .4, z=.15, color="ff8a3c", spec=.7)
    k.ball(0, .3, .22, .12, z=.48, color="3a2230")
    k.eye(-.1, .27, .055, "ffe45a", z=.62)
    k.eye(.1, .27, .055, "ffe45a", z=.62)


def Bruiser(k, t, s, c):
    for i in range(6):
        x, y = pol(.74, i * 60 + 30)
        k.limb(x * .4, y * .4, x * 1.12, y * 1.12, .17, .06, .05, color="7c8294", spec=.9)
    k.ball(0, 0, .62, z=0, color="c42a38", spec=.5)
    for i in range(6):
        x, y = pol(.44, i * 60)
        k.ball(x, y, .16, z=.42, color="8c1a2a")
        k.ball(x, y, .06, z=.56, color="ffc04a", glow=.8)
    k.ngon(0, 0, .34, 6, 30, z=.55, color="4a5060", bevel=.06)
    k.box(0, -.02, .44, .12, 0, z=.63, color="1a1c26", bevel=.02, height=.02)
    k.ball(.12 * s, -.02, .07, z=.66, color="ff4040", glow=1)


def Satellite(k, t, s, c):
    for m in (-1, 1):
        k.box(m * .62, 0, .5, .5, 8 * s, z=.02, color="2450c8", bevel=.03)
        for j in (-1, 0, 1):
            k.box(m * .62, j * .15, .46, .03, 8 * s, z=.09, color="9cc4ff", bevel=.01, height=.01)
        k.limb(m * .2, 0, m * .4, 0, .05, z0=.1, color="b8bec8")
    k.box(0, 0, .42, .56, 0, z=.12, color="b9c0cc", bevel=.08, height=.12)
    k.ball(0, .1, .13, z=.24, color="5a6372")
    k.ball(0, -.38, .2, .1, z=.2, color="e8edf5")
    k.ball(0, .1, .05, z=.4, color="ff5050" if t < .5 else "702020", glow=1)


def SatelliteCore(k, t, s, c):
    for i in range(8):
        x, y = pol(.86 if i % 2 == 0 else .7, i * 45 + t * 45)
        k.limb(x * .5, y * .5, x, y, .08, .03, 0, color="fff0b0", glow=.7)
    k.ball(0, 0, .56, z=.05, color="ffc22e", spec=1)
    k.ball(0, 0, .3 + .03 * s, z=.45, color="fff6c8", glow=1)
    k.star(0, 0, .22, .09, 4, 45 + t * 90, z=.8, color="ff8c1a", glow=.6, bevel=.03)


def Gold(k, t, s, c):
    w = abs(np.cos(t * np.pi)) * .8 + .2
    pts = [((.86 if i % 2 == 0 else .4) * np.cos(np.pi / 2 + i * np.pi / 5) * w, (.86 if i % 2 == 0 else .4) * np.sin(np.pi / 2 + i * np.pi / 5)) for i in range(10)]
    k.plate(pts, z=0, color="ffc526", bevel=.12, height=.18, spec=1, glow=.25)
    k.plate([(x * .55, y * .55) for x, y in pts], z=.2, color="fff2a8", bevel=.06, glow=.5)


def Bat(k, t, s, c):
    for m in (-1, 1):
        lift = .22 * s
        k.plate([(m * .15, .16), (m * .5, .42 + lift), (m * .96, .3 + lift), (m * .8, .02 + lift * .5), (m * .68, -.18 + lift * .4),
                 (m * .52, -.02 + lift * .3), (m * .38, -.26), (m * .26, -.08)], z=.02, color="3f8f2c", bevel=.05)
        k.limb(m * .15, .16, m * .5, .42 + lift, .045, .035, .1, color="8cf05a")
        k.limb(m * .5, .42 + lift, m * .96, .3 + lift, .035, .02, .1, color="8cf05a")
        k.plate([(m * .08, .3), (m * .2, .62), (m * .3, .28)], z=.2, color="6fd044", bevel=.03)
        k.plate([(m * .05, -.18), (m * .1, -.4), (m * .15, -.18)], z=.5, color="ffffff", bevel=.01)
    k.ball(0, .02, .28, .34, z=.12, color="62c23e")
    k.ball(0, -.12, .15, .08, z=.4, color="2a0f18")
    k.eye(-.11, .1, .07, "ff3a3a", z=.52)
    k.eye(.11, .1, .07, "ff3a3a", z=.52)


def Whale(k, t, s, c):
    k.limb(0, .3, .1 * s, .74, .2, .08, 0, color="3a7ab8")
    for m in (-1, 1):
        k.plate([(.1 * s, .66), (m * .44 + .1 * s, .94), (m * .36 + .1 * s, .68)], z=.02, color="2d649c", bevel=.05)
        k.plate([(m * .4, .05), (m * .94, .2 + .14 * s), (m * .72, -.14 + .1 * s), (m * .4, -.24)], z=.05, color="2d649c", bevel=.06)
    k.ball(0, -.12, .5, .66, z=.05, color="4b96d8", spec=.7)
    k.ball(0, -.38, .38, .36, z=.32, color="d5e8f0", stripes=("9fc4d6", 14, 0))
    for m in (-1, 1):
        for i in range(3):
            k.ball(m * .33, .3 - i * .2, .05, z=.42 - i * .01, color="5affe0", glow=1)
        k.eye(m * .36, -.3, .07, "e8ff8c", z=.45)


def Angler(k, t, s, c):
    k.plate([(-.3, .5), (0, .92), (.3, .5)], z=.02, color="4a3a62", bevel=.05)
    for m in (-1, 1):
        k.plate([(m * .4, .2), (m * .92, .38 + .1 * s), (m * .84, -.02), (m * .42, -.12)], z=.03, color="54416e", bevel=.05)
    k.ball(0, .05, .6, .54, z=0, color="3a2e50", spec=.6)
    k.ball(0, -.22, .46, .3, z=.35, color="16060c")
    k.ball(0, -.2, .36, .2, z=.4, color="7a1428")
    for i in range(6):
        x = -.36 + i * .145
        k.plate([(x - .05, -.04), (x + .05, -.04), (x, -.24)], z=.78, color="fff6dc", bevel=.02)
        k.plate([(x - .02, -.5), (x + .08, -.5), (x + .03, -.32)], z=.76, color="fff6dc", bevel=.02)
    k.eye(-.3, .2, .08, "ffd040", z=.62)
    k.eye(.3, .2, .08, "ffd040", z=.62)
    k.limb(0, .4, .14 * s, .1, .03, .02, .6, .95, color="6a5a80")
    k.ball(.14 * s, .06, .11, z=1, color="a0ffb0", glow=1)


def Germ(k, t, s, c):
    for i in range(12):
        a = i * 30 + 8 * np.sin(TAU * t + i)
        x, y = pol(.86, a)
        k.limb(x * .6, y * .6, x, y, .05, .03, 0, color="9cf07a")
        k.ball(x, y, .055, z=.02, color="d8ffb0")
    k.ball(0, 0, .58 + .02 * s, .56 - .02 * s, z=0, color="58c83c", spec=1)
    k.ball(.12, .1, .26, .22, z=.42, color="d8f24a", glow=.35)
    k.ball(.14, .1, .11, z=.66, color="ff9a2a", glow=.8)
    k.ball(-.24, -.2, .09, z=.5, color="2f8a2a")
    k.ball(.2, -.3, .07, z=.5, color="2f8a2a")


def Bug(k, t, s, c):
    for m in (-1, 1):
        for i in range(3):
            y = .28 - i * .26
            w = .08 * np.sin(TAU * t + i * 2.1)
            kx, ky = m * .66, y + .14 + w
            k.limb(m * .25, y, kx, ky, .055, .045, .05, color="8a4f1c")
            k.limb(kx, ky, m * .9, y - .2 + w, .045, .02, .05, color="b8702a")
    k.ball(0, .2, .4, .5, z=.05, color="e08a24", spec=1)
    k.limb(0, .66, 0, -.2, .02, z0=.46, color="5a2c0c")
    for m in (-1, 1):
        k.ball(m * .2, .32, .09, z=.42, color="5a2c0c")
        k.ball(m * .22, .06, .07, z=.42, color="5a2c0c")
        k.plate([(m * .06, -.52), (m * .24, -.8), (m * .16, -.46)], z=.4, color="ffe0a0", bevel=.02)
    k.ball(0, -.38, .26, .2, z=.2, color="70380f")
    k.eye(-.12, -.4, .07, "ff4030", z=.42)
    k.eye(.12, -.4, .07, "ff4030", z=.42)


def Leech(k, t, s, c):
    for i in range(6):
        y = .8 - i * .2
        x = .2 * np.sin(TAU * t + i * .9) * (1 - i / 6)
        r = .14 + i * .045
        k.ball(x, y, r, r * .85, z=i * .06, color="a04a94" if i % 2 else "6e2c6c", spec=1)
    k.ball(0, -.34, .46, .44, z=.3, color="c86a8c", spec=1)
    k.ball(0, -.38, .32, .3, z=.6, color="2c0814")
    for i in range(10):
        a = i * 36 + 18
        x0, y0 = pol(.31, a - 8)
        x1, y1 = pol(.31, a + 8)
        xi, yi = pol(.16 + .02 * s, a)
        k.plate([(x0, y0 - .38), (x1, y1 - .38), (xi, yi - .38)], z=.95, color="fff0dc", bevel=.02)
    k.ball(0, -.38, .09, z=.95, color="ff3f86", glow=1)


def Pincer(k, t, s, c):
    o = .07 * s
    for m in (-1, 1):
        k.limb(m * .3, .1, m * .7, -.05, .12, .1, .05, color="b07a10")
        k.plate([(m * .6, .1), (m * (.92 + o), -.1), (m * (.86 + o), -.55), (m * (.42 + o), -.86), (m * (.62 + o), -.48), (m * .56, -.12)], z=.1, color="ffc21e", bevel=.05, hazard=("2a2620", 22))
    k.box(0, .28, .7, .56, 0, z=.12, color="ffb81a", bevel=.08, height=.12)
    k.box(0, .5, .6, .1, 0, z=.26, color="2a2620", bevel=.02)
    k.box(0, .2, .44, .24, 0, z=.26, color="1a2430", bevel=.03)
    k.box(0, .2, .36, .16, 0, z=.3, color="6fe0ff", glow=.7, bevel=.03)
    for m in (-1, 1):
        k.ball(m * .26, .72, .1, z=.1, color="ff7a20", glow=.8)


def Claw(k, t, s, c):
    k.limb(0, .9, 0, .3, .07, z0=.02, color="8a90a0", spec=1)
    for i in range(3):
        a = -90 + (i - 1) * (48 + 8 * s)
        x, y = pol(.6, a)
        ex, ey = pol(.88, a + (i - 1) * -22)
        k.limb(0, .05, x, y, .13, .1, .2 if i == 1 else .1, color="d8602a", spec=.8)
        k.limb(x, y, ex, ey, .1, .03, .2 if i == 1 else .1, color="c8ced8", spec=1)
        k.ball(x, y, .1, z=.3, color="454b58")
    k.ball(0, .14, .4, .36, z=.15, color="f07a30", spec=.7)
    k.box(0, .3, .56, .1, 0, z=.5, color="2a2620", bevel=.02)
    k.eye(0, .08, .12, "ff3838", z=.58)


def Crane(k, t, s, c):
    k.box(0, .3, .5, 1.1, 0, z=.02, color="d8a020", bevel=.05)
    for i in range(4):
        k.box(0, .72 - i * .26, .5, .06, 32 if i % 2 else -32, z=.1, color="7a5a10", bevel=.02)
    for m in (-1, 1):
        k.box(m * .56, .12, .5, .24, m * 14, z=.05, color="f0b828", bevel=.05, hazard=("2a2620", 20))
        k.limb(m * .74, .1, m * .74, -.3, .06, z0=.1, color="6a707c")
    k.box(0, -.12, .56, .44, 0, z=.18, color="ffc83a", bevel=.07, height=.12)
    k.box(0, -.08, .4, .2, 0, z=.32, color="8fe8ff", glow=.55, bevel=.03)
    k.limb(0, -.34, 0, -.76 + .06 * s, .1, .09, .2, color="4a4f5c", spec=1)
    k.ball(0, -.8 + .06 * s, .13, .1, z=.3, color="ff4f8c", glow=1)


def Turret(k, t, s, c):
    k.plate([(-.8, .5), (-.3, .78), (.2, .66), (.76, .74), (.86, .2), (.5, -.1), (-.62, -.06), (-.9, .16)], z=0, color="6c6a76", bevel=.06)
    k.limb(-.6, .5, -.86, .92, .04, z0=.06, color="2c2c34")
    k.limb(.5, .6, .7, .94, .04, z0=.06, color="2c2c34")
    for m in (-1, 1):
        k.limb(m * .17, -.05, m * .17, -.76 + .05 * s * m, .1, .08, .2, color="8a8e9c", spec=1)
        k.ball(m * .17, -.8 + .05 * s * m, .09, z=.28, color="ff4f8c", glow=1)
    k.ball(0, .12, .42, .4, z=.1, color="b03a34", spec=.7)
    k.box(0, .34, .5, .08, 0, z=.46, color="e8d8c0", bevel=.02)
    k.eye(0, .08, .13, "ffb030", z=.55)


def Scrap(k, t, s, c):
    k.plate([(-.1, .82), (-.84, .4), (-.7, -.36), (-.16, -.7)], z=.05, color="b83c34", bevel=.07)
    k.plate([(.1, .7), (.62, .56), (.9, -.1), (.46, -.84), (.12, -.5)], z=.03, color="3f74b0", bevel=.07)
    k.box(-.46, .1, .34, .1, 40, z=.14, color="f0c8b8", bevel=.02)
    k.box(.5, .06, .1, .5, 14, z=.12, color="a8d4ff", bevel=.02)
    for i in range(6):
        k.ball(.03 * (-1) ** i, .6 - i * .23, .1, z=.14, color="ffca60" if (i + int(t * 4)) % 2 else "ff7a20", glow=1)
    k.ball(.02, .02, .24, z=.15, color="565a68", spec=1)
    k.eye(.02, .02, .13, "5ae8ff", z=.42)


def Frost(k, t, s, c):
    for i in range(6):
        a = 90 + i * 60 + 6 * s
        x, y = pol(.9 if i % 3 == 0 else .72, a)
        w = pol(.13, a + 90)
        mx, my = x * .45, y * .45
        k.plate([(0, 0), (mx + w[0], my + w[1]), (x, y), (mx - w[0], my - w[1])], z=.08 if i % 3 == 0 else .03, color="a8e0ff", bevel=.05, height=.1, spec=1)
    k.ngon(0, 0, .28, 6, 0, z=.3, color="e8faff", bevel=.08, height=.14, glow=.3, spec=1)
    k.eye(0, 0, .11, "38b8ff", z=.55)


def Glacier(k, t, s, c):
    for i in range(9):
        a = i * 40 + 12
        x, y = pol(.92 if i % 2 else .76, a)
        w = pol(.17, a + 90)
        k.plate([(x * .3 + w[0], y * .3 + w[1]), (x, y), (x * .3 - w[0], y * .3 - w[1])], z=.02, color="bfe4fa", bevel=.06, height=.1, spec=1)
    k.ngon(0, 0, .56, 7, 10, z=.15, color="4a7cc0", bevel=.18, height=.24, spec=1)
    for m in (-1, 1):
        k.plate([(m * .06, .06), (m * .38, .26), (m * .32, .02)], z=.5, color="08182c", bevel=.02)
        k.ball(m * .2, .1, .07, z=.52, color="7af0ff", glow=1)
    k.plate([(-.26, -.14), (.26, -.14), (.16, -.34), (.06, -.22), (-.06, -.34), (-.16, -.22)], z=.5, color="6ae8ff", glow=.6 + .2 * s, bevel=.02)


def Ember(k, t, s, c):
    for i in range(7):
        a = 90 + (i - 3) * 24
        L = .92 - .12 * abs(i - 3) + .08 * np.sin(TAU * t + i * 1.7)
        x, y = pol(L, a)
        k.limb(x * .3, y * .3 - .15, x, y, .2, .03, 0, color="ff7a1a" if i % 2 else "ffb02a", glow=.85)
    k.ball(0, -.18, .48, .46, z=.1, color="3a1c18", spec=.6)
    for x0, y0, x1, y1 in ((-.36, 0, -.05, -.2), (-.05, -.2, .3, 0), (-.05, -.2, -.1, -.54), (.12, -.1, .3, -.4)):
        k.limb(x0, y0, x1, y1, .035, z0=.5, color="ffb040", glow=1)
    k.eye(-.17, -.1, .085, "fff080", z=.62)
    k.eye(.17, -.1, .085, "fff080", z=.62)


def Magmite(k, t, s, c):
    for m in (-1, 1):
        k.ball(m * .66, -.2 + .05 * s * m, .26, .3, z=.1, color="4a2a26")
        k.ball(m * .66, -.42 + .05 * s * m, .13, z=.24, color="ff8a20", glow=.9)
        k.plate([(m * .2, .5), (m * .5, .92), (m * .52, .4)], z=.05, color="5a3430", bevel=.06)
    k.ball(0, .08, .58, .56, z=.05, color="4e2c28", spec=.4)
    for i in range(5):
        a = i * 72 + 18
        x, y = pol(.4, a)
        k.ngon(x, y + .08, .17, 5, a, z=.45, color="6a403a", bevel=.05)
    k.ball(0, -.12, .28, .14 + .02 * s, z=.56, color="ff6a10", glow=1)
    k.ball(0, -.12, .16, .07, z=.68, color="fff0a0", glow=1)
    k.eye(-.2, .24, .08, "ffe060", z=.66)
    k.eye(.2, .24, .08, "ffe060", z=.66)


def Wasp(k, t, s, c):
    for m in (-1, 1):
        f = .16 * s
        k.plate([(m * .1, .16), (m * .6, .5 + f), (m * .96, .36 + f), (m * .8, .1 + f), (m * .2, .02)], z=.3, color="c8f4ea", bevel=.03, height=.02, glow=.25)
        k.plate([(m * .1, .04), (m * .7, -.02 - f), (m * .66, -.24 - f), (m * .16, -.12)], z=.28, color="a4dccf", bevel=.03, height=.02, glow=.2)
        k.limb(m * .12, -.34, m * .34, -.74, .03, .02, .3, color="1c1810")
    k.ball(0, .5, .26, .4, z=.05, color="ffb414", stripes=("1c1810", 12, .6), spec=1)
    k.plate([(-.06, .82), (0, .98), (.06, .82)], z=.1, color="ff5030", glow=.6, bevel=.02)
    k.ball(0, .02, .25, .24, z=.32, color="1c1810", spec=1)
    k.ball(0, -.34, .28, .22, z=.36, color="ffb414")
    for m in (-1, 1):
        k.ball(m * .17, -.34, .13, .17, z=.5, color="ff3a20", glow=.75)
        k.ball(m * .13, -.27, .04, z=.66, color="ffffff", glow=1)
        k.plate([(m * .03, -.5), (m * .16, -.7), (m * .13, -.48)], z=.5, color="1c1810", bevel=.02)


def Spore(k, t, s, c):
    for i in range(7):
        a = 40 + i * 17
        x, y = pol(.88, a + 5 * np.sin(TAU * t + i))
        k.limb(x * .4, y * .4, x, y, .07, .025, 0, color="5c8a2c")
    r = .6 + .03 * s
    k.ball(0, -.06, r, r * .96, z=0, color="9a3c98", spec=.7)
    for x, y, q in ((-.28, .2, .14), (.24, .26, .11), (.34, -.12, .15), (-.38, -.16, .11), (-.08, -.42, .15), (.02, .0, .19), (.18, -.44, .08)):
        k.ball(x, y, q * 1.25, z=.42, color="6a2468")
        k.ball(x, y, q * (1 + .1 * s), z=.5, color="d0ff50", glow=.9)


def Sentry(k, t, s, c):
    for i in range(3):
        a = 90 + i * 120
        x, y = pol(.84, a)
        w = pol(.17, a + 90)
        k.plate([(x * .4 + w[0], y * .4 + w[1]), (x + w[0] * .5, y + w[1] * .5), (x - w[0] * .5, y - w[1] * .5), (x * .4 - w[0], y * .4 - w[1])], z=.05, color="ff8a1e", bevel=.04)
    k.ball(0, 0, .54, z=.0, color="e4e8f0", spec=1)
    k.limb(-.5, .02, .5, .02, .035, z0=.42, color="5c6474")
    k.ball(0, 0, .3, z=.36, color="3a4252")
    k.eye(.07 * s, .04 * c, .15, "ff3028", z=.68)


def Mech(k, t, s, c):
    for m in (-1, 1):
        g = .06 * s * m
        k.limb(m * .26, -.12, m * .42, -.44 + g, .1, .08, .05, color="5c6474")
        k.limb(m * .42, -.44 + g, m * .32, -.76 + g, .08, .07, .08, color="7c8494")
        k.box(m * .34, -.82 + g, .3, .16, 0, z=.16, color="f0842a", bevel=.04)
        k.box(m * .68, .2, .26, .34, 0, z=.1, color="4a5262", bevel=.05)
        k.limb(m * .68, .1, m * .68, -.34, .09, .08, .2, color="8a92a4", spec=1)
        k.ball(m * .68, -.38, .09, z=.28, color="ff4f8c", glow=1)
        k.limb(m * .3, .62, m * .3, .9, .05, z0=.04, color="5c6474")
    k.plate([(-.46, .62), (.46, .62), (.54, .1), (.3, -.2), (-.3, -.2), (-.54, .1)], z=.15, color="ff9430", bevel=.08, height=.14)
    k.box(0, .0, .8, .1, 0, z=.32, color="201c1a", bevel=.02)
    k.box(0, .3, .56, .2, 0, z=.3, color="142230", bevel=.03)
    k.box(0, .3, .48, .12, 0, z=.36, color="62e0ff", glow=.85, bevel=.03)


def Guard(k, t, s, c):
    for m in (-1, 1):
        k.plate([(m * .4, .5), (m * .88, .56), (m * .92, .02), (m * .5, -.1)], z=.08, color="555c6c", bevel=.06)
        k.limb(m * .7, .1, m * .7, -.66, .1, .08, .16, color="8a92a4", spec=1)
        k.ball(m * .7, -.7, .09, z=.24, color="ff2c24", glow=1)
        k.box(m * .7, .36, .24, .05, 0, z=.18, color="ff3a30", glow=.9, bevel=.01)
    k.plate([(-.44, .72), (.44, .72), (.56, .2), (.36, -.52), (-.36, -.52), (-.56, .2)], z=.15, color="8790a2", bevel=.09, height=.16, spec=1)
    k.plate([(-.4, .6), (.4, .6), (.48, .32), (-.48, .32)], z=.34, color="3a404e", bevel=.04)
    k.box(0, .08, .78, .16, 0, z=.33, color="14161e", bevel=.02)
    k.ball(.22 * s, .08, .15, .06, z=.4, color="ff2c24", glow=1)
    for j in range(3):
        k.box(0, -.18 - j * .1, .36, .04, 0, z=.34, color="2a2f3a", bevel=.01)


def Mine(k, t, s, c):
    for i in range(8):
        x, y = pol(.88, i * 45 + 11 * t * 4)
        w = pol(.12, i * 45 + 90 + 11 * t * 4)
        k.plate([(x * .5 + w[0], y * .5 + w[1]), (x, y), (x * .5 - w[0], y * .5 - w[1])], z=.05, color="c4cad6", bevel=.05, height=.1, spec=1)
    k.ball(0, 0, .52, z=0, color="4a5264", spec=1)
    k.ngon(0, 0, .3, 8, 22, z=.42, color="2a2f3c", bevel=.04)
    k.eye(0, 0, .15 if t < .5 else .19, "ff2a20", z=.58)


# ---- the new sectors' enemies (RSG-T91)

def Cog(k, t, s, c):
    rot = t * 360 / 10
    pts = []
    for i in range(10):
        for da, r in ((-11, .7), (-7, .92), (7, .92), (11, .7)):
            pts.append(pol(r, i * 36 + da + rot))
    k.plate(pts, z=.02, color="c88a3a", bevel=.06, height=.12, spec=1)
    k.ngon(0, 0, .5, 20, 0, z=.16, color="8a5a22", bevel=.05)
    for i in range(5):
        x, y = pol(.34, i * 72 + rot)
        k.ball(x, y, .08, z=.2, color="ffd890", spec=1)
    k.eye(0, 0, .17, "ff7a20", z=.42)


def Welder(k, t, s, c):
    for m in (-1, 1):
        k.limb(m * .3, .2, m * .76, .3, .12, .1, .05, color="8a5a22")
        k.limb(m * .76, .3, m * .5, -.5, .09, .07, .1, color="c8ced8", spec=1)
        k.ball(m * .76, .3, .12, z=.16, color="5a4020")
        k.ball(m * .47, -.6, .1 + .03 * s * m, z=.2, color="a0e8ff", glow=1)
    k.ball(0, .16, .46, .5, z=.1, color="b87430", spec=.9)
    k.plate([(-.36, .34), (.36, .34), (.3, -.2), (0, -.36), (-.3, -.2)], z=.5, color="4a4f5c", bevel=.07, height=.12, spec=1)
    k.box(0, .1, .46, .16, 0, z=.63, color="ffb030", glow=.9, bevel=.03)
    for m in (-1, 1):
        k.limb(m * .2, .56, m * .24, .88, .07, .06, .1, color="6a4a20")
        k.ball(m * .24, .9, .07, z=.16, color="ff7020", glow=.7)


def Racer(k, t, s, c):
    k.plate([(0, -.94), (.2, -.3), (.26, .5), (-.26, .5), (-.2, -.3)], z=.15, color="e81e8c", bevel=.08, height=.14, spec=1)
    for m in (-1, 1):
        k.plate([(m * .2, -.1), (m * .9, .48), (m * .84, .72), (m * .22, .46)], z=.05, color="7a1cd0", bevel=.05)
        k.limb(m * .26, .0, m * .84, .52, .025, z0=.14, color="38f8ff", glow=1)
        k.ball(m * .16, .62, .1, .2 + .05 * s, z=.1, color="38f8ff", glow=1)
        k.limb(m * .12, -.5, m * .17, .3, .02, z0=.32, color="ffffff", glow=.9)
    k.ball(0, -.06, .13, .28, z=.26, color="102040", spec=1)
    k.ball(-.03, .04, .04, .1, z=.38, color="a0f0ff", glow=1)


def Enforcer(k, t, s, c):
    k.plate([(-.9, .44), (-.5, .72), (.5, .72), (.9, .44), (.74, -.3), (.34, -.62), (-.34, -.62), (-.74, -.3)], z=.02, color="2a2c56", bevel=.09, height=.14, spec=1)
    for m in (-1, 1):
        col = ("ff2a50", "3a60ff") if (t < .5) == (m < 0) else ("5a1424", "142460")
        k.box(m * .3, .5, .42, .12, 0, z=.2, color=col[0] if m < 0 else col[1], glow=1, bevel=.02)
        k.limb(m * .6, .1, m * .56, -.72, .11, .09, .16, color="7880a4", spec=1)
        k.ball(m * .56, -.76, .1, z=.24, color="ff4fc8", glow=1)
        k.limb(m * .8, .4, m * .68, -.2, .025, z0=.18, color="38f8ff", glow=.9)
    k.plate([(-.34, .3), (.34, .3), (.26, -.4), (-.26, -.4)], z=.2, color="4a4e8a", bevel=.07, height=.12)
    k.plate([(-.26, .18), (.26, .18), (.18, -.08), (-.18, -.08)], z=.36, color="ffd040", glow=.8, bevel=.03)


def Wisp(k, t, s, c):
    for j in range(5):
        a = 90 + (j - 2) * 16
        for i in range(5):
            r = .2 + i * .17
            x, y = pol(r, a + 14 * np.sin(TAU * t + i * .9 + j))
            k.ball(x, y - .2, .15 - i * .022, z=.1 - i * .02, color="4ad8ff" if i < 3 else "2a78e0", glow=.8)
    k.ball(0, -.28, .42, .4, z=.15, color="d8f8ff", spec=1, glow=.35)
    for m in (-1, 1):
        k.ball(m * .16, -.26, .1, .14, z=.52, color="0a2038")
        k.ball(m * .16, -.3, .05, z=.6, color="7affff", glow=1)
    k.ball(0, -.5, .08, .05 + .02 * s, z=.5, color="0a2038")


def Hulk(k, t, s, c):
    for m in (-1, 1):
        k.ball(m * .64, .1 + .04 * s * m, .3, .32, z=.05, color="6c7890")
        k.ball(m * .72, -.4 + .06 * s * m, .22, .24, z=.12, color="8490a8")
        k.ball(m * .68, .3, .1, z=.3, color="58d8ff", glow=.8)
    k.ngon(0, .06, .58, 7, 12, z=.1, color="5c6880", bevel=.2, height=.26)
    k.ball(0, .44, .28, .22, z=.28, color="7c88a0")
    k.limb(-.34, -.1, .06, .1, .03, z0=.4, color="58d8ff", glow=1)
    k.limb(.06, .1, .3, -.24, .03, z0=.4, color="58d8ff", glow=1)
    k.limb(.06, .1, -.06, -.36, .03, z0=.4, color="58d8ff", glow=1)
    k.eye(-.11, .42, .06, "a0f4ff", z=.52)
    k.eye(.11, .42, .06, "a0f4ff", z=.52)


def Prism(k, t, s, c):
    cols = ["ff4a5a", "ffc03a", "5aff7a", "4aa8ff"]
    for i in range(3):
        a = 90 + i * 120
        p, q = pol(.9, a), pol(.9, a + 120)
        k.plate([p, q, (0, 0)], z=.05, color=cols[(i + int(t * 4)) % 4], bevel=.1, height=.16, spec=1, glow=.25)
    k.ngon(0, 0, .3, 3, 270, z=.24, color="ffffff", bevel=.08, height=.12, glow=.5)
    k.eye(0, 0, .1, "ff3fb0", z=.5)
    k.ball(0, -.62, .1, z=.2, color="ff4f8c", glow=1)


def Mirror(k, t, s, c):
    k.plate([(0, .92), (.56, .4), (.56, -.4), (0, -.92), (-.56, -.4), (-.56, .4)], z=.02, color="7a86b0", bevel=.08, height=.14, spec=1)
    k.plate([(0, .74), (.42, .32), (.42, -.32), (0, -.74), (-.42, -.32), (-.42, .32)], z=.18, color="cfe4ff", bevel=.04, spec=1, glow=.3)
    o = -.5 + t * 1.0
    k.plate([(-.3, o - .1), (.3, o + .3), (.3, o + .42), (-.3, o + .02)], z=.23, color="ffffff", glow=1, bevel=.02, height=.01)
    k.eye(-.14, .04, .07, "6a3cff", z=.32)
    k.eye(.14, .04, .07, "6a3cff", z=.32)


def Shade(k, t, s, c):
    for i in range(7):
        x = -.6 + i * .2
        y = -.55 - .2 * (1 - abs(i - 3) / 3) + .08 * np.sin(TAU * t + i * 1.4)
        k.limb(x * .7, -.1, x, y, .15, .03, .02, color="4a1c86")
    k.ball(0, .14, .58, .52, z=.05, color="38146c", spec=.8)
    k.ball(0, .1, .4, .34, z=.4, color="0a0418")
    for m in (-1, 1):
        k.plate([(m * .06, .06), (m * .3, .22), (m * .28, .02)], z=.8, color="ff5ae0", glow=1, bevel=.02)
        k.plate([(m * .3, .5), (m * .6, .94), (m * .6, .4)], z=.05, color="5a28a0", bevel=.05)
    k.ball(0, -.08, .05, z=.78, color="ff5ae0", glow=.8)


def Herald(k, t, s, c):
    for i in range(12):
        a = i * 30 + t * 30
        x, y = pol(.92 if i % 2 else .8, a)
        k.limb(x * .72, y * .72, x, y, .05, .02, 0, color="ffb84a", glow=.8)
    k.ball(0, 0, .68, z=-.3, rz=.3, color="ff8a1e", glow=.55)
    k.ball(0, 0, .54, z=.0, color="150a28", spec=1)
    k.ball(0, 0, .3, .12, z=.45, color="ffe8b0", glow=1)
    k.ball(.1 * s, 0, .09, .11, z=.56, color="8a1cff", glow=.9)
    for m in (-1, 1):
        k.plate([(m * .4, .3), (m * .92, .8), (m * .56, .1)], z=.1, color="4a2c78", bevel=.05, spec=1)
        k.plate([(m * .4, -.3), (m * .8, -.86), (m * .54, -.1)], z=.1, color="4a2c78", bevel=.05, spec=1)


def main():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    atlas = Image.new("RGBA", (COLS * CELL, COLS * CELL), (8, 9, 20, 0))
    for i, name in enumerate(ORDER):
        for f in range(FRAMES):
            t = f / FRAMES
            k = Canvas()
            globals()[name](k, t, np.sin(TAU * t), np.cos(TAU * t))
            n = i * FRAMES + f
            atlas.paste(Image.fromarray(k.finish(), "RGBA"), ((n % COLS) * CELL, (n // COLS) * CELL))
    out = os.path.join(root, "Assets", "Resources", "Sprites", "enemies-00.png")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    atlas.save(out)
    print("wrote", out, atlas.size)
    if "--sheet" in sys.argv:
        big = Image.new("RGB", (8 * 200, 5 * 220), (26, 28, 44))
        d = ImageDraw.Draw(big)
        for i, name in enumerate(ORDER):
            n = i * FRAMES + 1
            x0, y0 = (n % COLS) * CELL, (n // COLS) * CELL
            im = atlas.crop((x0, y0, x0 + CELL, y0 + CELL)).resize((192, 192), Image.LANCZOS)
            px, py = (i % 8) * 200 + 4, (i // 8) * 220 + 2
            big.paste(im, (px, py), im)
            d.text((px + 4, py + 196), name, fill=(200, 210, 230))
        big.save(sys.argv[sys.argv.index("--sheet") + 1])


if __name__ == "__main__":
    main()
