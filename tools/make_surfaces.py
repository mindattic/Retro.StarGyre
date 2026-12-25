"""Draws StarGyre's tiling surface textures (RSG-T173): python tools/make_surfaces.py

Each surface is two 512 px images in Assets/Resources/Surfaces: <name>.png (rgb: how light or dark the model's own
colour gets there, mid grey for unchanged; alpha: where it lights up) and <name>-n.png (its bumps, a normal map).
The Skin shader wraps them round any model, so models need no texture coordinates.
"""
import os, sys
import numpy as np
from PIL import Image

N = 512
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "..", "Assets", "Resources", "Surfaces")


def noise(seed, power, low=1, high=N):
    """Tiling cloud noise, 0..1: random waves, weaker the finer they are."""
    r = np.random.default_rng(seed)
    f = np.hypot(*np.meshgrid(np.fft.fftfreq(N) * N, np.fft.fftfreq(N) * N))
    amp = np.where((f >= low) & (f <= high), 1 / np.maximum(f, 1) ** power, 0)
    n = np.fft.ifft2(np.fft.fft2(r.standard_normal((N, N))) * amp).real
    lo, hi = np.percentile(n, [1, 99])
    return np.clip((n - lo) / (hi - lo), 0, 1)


def cells(seed, count, warp=0.0):
    """Tiling Voronoi: distance to the nearest point, to the edge between cells, and which cell it is."""
    r = np.random.default_rng(seed)
    p = r.random((count, 2)) * N
    y, x = np.mgrid[0:N, 0:N].astype(float)
    if warp:
        x = x + (noise(seed + 90, 2.4) - .5) * warp
        y = y + (noise(seed + 91, 2.4) - .5) * warp
    a, b, who = np.full((N, N), 1e9), np.full((N, N), 1e9), np.zeros((N, N), int)
    for i, (px, py) in enumerate(p):
        dx, dy = np.abs((x - px) % N), np.abs((y - py) % N)
        d = np.hypot(np.minimum(dx, N - dx), np.minimum(dy, N - dy))
        near = d < a
        b = np.where(near, a, np.minimum(b, d))
        who = np.where(near, i, who)
        a = np.where(near, d, a)
    return a, b - a, who


def smooth(a, lo, hi):
    t = np.clip((a - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def save(name, shade, height, bump, glow=None):
    shade = shade if shade.ndim == 3 else np.repeat(shade[..., None], 3, 2)
    a = np.zeros((N, N)) if glow is None else glow
    img = np.dstack([np.clip(shade, 0, 1), np.clip(a, 0, 1)])
    Image.fromarray((img * 255 + .5).astype(np.uint8), "RGBA").save(os.path.join(OUT, name + ".png"))
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * bump
    dy = (np.roll(height, 1, 0) - np.roll(height, -1, 0)) * bump
    n = np.dstack([-dx, -dy, np.ones((N, N))])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(((n * .5 + .5) * 255 + .5).astype(np.uint8), "RGB").save(os.path.join(OUT, name + "-n.png"))


def craters(h, seed, count, rmin, rmax):
    r = np.random.default_rng(seed)
    y, x = np.mgrid[0:N, 0:N].astype(float)
    for _ in range(count):
        cx, cy = r.random(2) * N
        rad = rmin + (rmax - rmin) * r.random() ** 2.5
        dx, dy = np.abs(x - cx), np.abs(y - cy)
        d = np.hypot(np.minimum(dx, N - dx), np.minimum(dy, N - dy)) / rad
        h = h - .42 * np.sqrt(rad / rmax) * (1 - smooth(d, .45, .95)) + .20 * np.sqrt(rad / rmax) * np.exp(-((d - 1) / .16) ** 2)
    return h


def rock():
    ridge = 1 - np.abs(noise(1, 2.0, 2) * 2 - 1)
    h = .50 * ridge + .30 * noise(2, 1.9, 5) + .06 * noise(8, .9, 24)
    h = craters(h, 3, 60, 10, 86)
    _, edge, _ = cells(4, 22, 70)
    crack = 1 - smooth(edge, 0, 5)
    h -= .16 * crack * (noise(5, 1.5) > .45)
    s = .20 + .52 * h + .16 * (noise(6, .7, 20) - .5) + .10 * noise(7, 1.8)
    save("rock", s, h, 13)


def plate():
    """Ship's hull: panels of many sizes, seams, rivets, streaks of grime, a few lit slots."""
    r = np.random.default_rng(11)
    h, tone, glow = np.ones((N, N)) * .5, np.zeros((N, N)), np.zeros((N, N))
    def split(x, y, w, d, depth):
        if depth == 0 or min(w, d) < 48 or (depth < 3 and r.random() < .22):
            t = r.random()
            tone[y:y + d, x:x + w] = .475 + .07 * t      # neighbours close in tone: any more and a hull reads as a chequerboard (RSG-T267)
            h[y:y + d, x:x + w] = .5 + .12 * r.random()
            for k, dark in ((0, .30), (1, .12)):
                tone[y + k, x:x + w] -= dark; tone[y:y + d, x + k] -= dark
            h[y:y + 2, x:x + w] = .1; h[y:y + d, x:x + 2] = .1
            tone[y + 2, x + 2:x + w - 1] += .13
            if r.random() < .5 and min(w, d) >= 32:
                for px in range(x + 7, x + w - 4, 14):
                    for py in (y + 7, y + d - 7): h[py:py + 2, px:px + 2] = .9; tone[py:py + 2, px:px + 2] += .14
            if r.random() < .22 and w >= 60 and d >= 40:
                gy, gx = y + d // 2, x + 14
                tone[gy - 7:gy + 7, gx:x + w - 14] -= .19; h[gy - 7:gy + 7, gx:x + w - 14] = .2
                for px in range(gx + 4, x + w - 20, 11): glow[gy - 3:gy + 3, px:px + 6] = .5 + .5 * r.random()
            elif r.random() < .25 and w >= 40 and d >= 40:
                for py in range(y + 10, y + d - 10, 6): tone[py:py + 3, x + 10:x + w - 10] -= .15; h[py:py + 3, x + 10:x + w - 10] = .25
            return
        if w > d: a = int(w * r.choice([.33, .5, .62])) // 8 * 8; split(x, y, a, d, depth - 1); split(x + a, y, w - a, d, depth - 1)
        else: a = int(d * r.choice([.33, .5, .62])) // 8 * 8; split(x, y, w, a, depth - 1); split(x, y + a, w, d - a, depth - 1)
    split(0, 0, N, N, 7)
    grime = noise(12, 1.4) * .10 + noise(13, .5, 30) * .07
    streak = np.repeat(noise(14, .8)[:1], N, 0) * noise(15, 2.0) * .14
    save("plate", tone + .06 - grime - streak + .06, h, 2.4, glow)


def windows():
    """A tower's face by night: rows of windows, some lit, floors between, a plant floor now and then."""
    r = np.random.default_rng(21)
    cols, rows = 16, 16
    cw, ch = N // cols, N // rows
    tone, h, glow = np.full((N, N), .38), np.full((N, N), .6), np.zeros((N, N))
    for j in range(rows):
        plant = j in (5, 13)
        busy = r.random() * .5 + .15
        c = 0
        while c < cols:
            run = int(r.integers(1, 4))
            lit = r.random() < busy
            level = .45 + .55 * r.random()
            for k in range(c, min(c + run, cols)):
                x, y = k * cw + 5, j * ch + 8
                if plant:
                    tone[y - 2:y + 18, x - 3:x + cw - 7] = .27; tone[y:y + 16:4, x - 3:x + cw - 7] = .45
                    continue
                tone[y:y + ch - 13, x:x + cw - 9] = .74 if lit else .16
                h[y:y + ch - 13, x:x + cw - 9] = .15
                if lit:
                    glow[y:y + ch - 13, x:x + cw - 9] = level
                    if r.random() < .35: glow[y:y + (ch - 13) // 2, x:x + cw - 9] *= .3
            c += run
        tone[j * ch:j * ch + 3] -= .13; tone[j * ch + 3:j * ch + 5] += .1; h[j * ch:j * ch + 3] = .3
    for k in range(0, cols, 4): tone[:, k * cw:k * cw + 3] += .12; h[:, k * cw:k * cw + 3] = 1
    save("windows", tone + .06 - noise(22, 1.5) * .12, h, 2.2, glow)


def ice():
    _, e1, _ = cells(31, 12, 130)
    _, e2, _ = cells(32, 48, 60)
    c = np.maximum((1 - smooth(e1, 0, 7)), .5 * (1 - smooth(e2, 0, 4)))
    f = noise(33, 1.7)
    h = .5 + .3 * f - .3 * c
    save("ice", .40 + .22 * f + .42 * c + .1 * (noise(34, .7, 20) - .5), h, 5, np.clip(c - .55, 0, 1) * .5)


def hide():
    """Living skin: plates of scale with dark folds between and veins that glow faintly."""
    d, e, who = cells(41, 130, 26)
    t = np.random.default_rng(42).random(200)[who]
    dome = smooth(e, 0, 22)
    _, v, _ = cells(43, 9, 160)
    vein = 1 - smooth(v, 0, 6)
    save("hide", .14 + .34 * dome + .14 * t + .1 * noise(44, .9, 10), dome * .8 + .1 * noise(45, .8, 20), 5, vein * .8)


def sand():
    y, x = np.mgrid[0:N, 0:N] / N * 2 * np.pi
    w = (noise(51, 2.2) - .5) * 9
    rip = .5 + .5 * np.sin(y * 18 + w + np.sin(x) * 1.2)
    rip = rip ** 1.5
    save("sand", .34 + .20 * rip + .16 * (noise(52, 1.6) - .5) + .18 * (noise(53, .3, 60) - .5), rip, 3.2)


def stone():
    """Cut blocks, worn at the edges: ruins, piers, temple walls."""
    r = np.random.default_rng(61)
    tone, h = np.zeros((N, N)), np.zeros((N, N))
    rows = 8; ch = N // rows
    yy, xx = np.mgrid[0:N, 0:N]
    for j in range(rows):
        n = int(r.integers(4, 7)); cuts = np.sort((np.arange(n) + r.random(n) * .4) * N / n).astype(int)
        for i in range(n):
            a, b = cuts[i], cuts[(i + 1) % n] + (N if i == n - 1 else 0)
            t = r.random()
            u = (xx - a) % N
            on = (u < b - a) & (yy // ch == j)
            edge = np.minimum(np.minimum(u, b - a - u), np.minimum(yy % ch, ch - yy % ch))
            f = smooth(edge + (noise(62, 1.2) - .5) * 9, 0, 7)
            tone[on] = (.12 + f * (.30 + .16 * t))[on]; h[on] = (f * (.7 + .3 * t))[on]
    wear = noise(63, 1.2)
    save("stone", tone + .22 * (wear - .4) + .12 * (noise(64, .5, 30) - .5) + .04, h + .3 * wear, 4)


def molten():
    """Cooled crust with the fire showing in its cracks."""
    _, e, who = cells(71, 34, 80)
    t = np.random.default_rng(72).random(60)[who]
    crack = 1 - smooth(e, 0, 9 + 9 * noise(73, 1.8))
    crust = noise(74, 1.7, 4)
    save("molten", .16 + .32 * crust + .1 * t + .3 * crack, crust * .6 + .6 * (1 - crack), 6, crack ** 1.5)


def hazard():
    """Scuffed warning stripes."""
    y, x = np.mgrid[0:N, 0:N]
    s = smooth(np.abs(((x + y) % 128) - 64.), 30, 34)
    worn = noise(81, 1.1, 4)
    save("hazard", .12 + .66 * s - .30 * smooth(worn, .66, .82) * s + .1 * (noise(82, .5, 30) - .5), s * .1 + worn * .2, 3)


def mist():
    """Four soft banks of cloud to a sheet, white with the shape in alpha, for World/Surrounds."""
    y, x = np.mgrid[0:N, 0:N] / N * 2 - 1
    sheet = np.zeros((N * 2, N * 2, 4))
    sheet[..., :3] = 1
    for i in range(4):
        body = noise(101 + i, 1.7)
        wisp = noise(111 + i, 1.2, 6)
        d = np.hypot(x * (.98 if i % 2 else 1.02), y * (1.5 if i < 2 else 1.05)) + (noise(121 + i, 2.2) - .5) * .5
        a = (1 - smooth(d, .10, .86)) * (.25 + .75 * smooth(body, .18, .8)) * (.72 + .28 * wisp)
        a *= (1 - smooth(np.maximum(np.abs(x), np.abs(y)), .8, .98))
        r, c = i // 2 * N, i % 2 * N
        shade = .74 + .26 * smooth(body - .45 * y, .1, 1.1)      # lit from above
        sheet[r:r + N, c:c + N, :3] = shade[..., None]
        sheet[r:r + N, c:c + N, 3] = a
    Image.fromarray((np.clip(sheet, 0, 1) * 255 + .5).astype(np.uint8), "RGBA").save(os.path.join(OUT, "mist.png"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for make in (rock, plate, windows, ice, hide, sand, stone, molten, hazard, mist): make(); print("drew", make.__name__)
