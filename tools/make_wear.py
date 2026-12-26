"""The surface of everything that has no pattern of its own (RSG-T290): faint blotches, pits and hairline scratches, near mid grey, so a
plain colour keeps its tone but is never dead flat. Writes Assets/Resources/Surfaces/wear.png and wear-n.png; both repeat at their edges."""
import pathlib
import numpy as np
from PIL import Image

N, rng = 1024, np.random.default_rng(290)
fx = np.fft.fftfreq(N)[:, None] * N
fy = np.fft.fftfreq(N)[None, :] * N
f = np.hypot(fx, fy)


def band(lo, hi, slope):
    """Noise with waves between lo and hi to a tile; it repeats by itself."""
    a = np.where((f >= lo) & (f <= hi), 1 / np.maximum(f, 1) ** slope, 0)
    n = np.fft.ifft2(np.fft.fft2(rng.standard_normal((N, N))) * a).real
    return n / n.std()


def scratches(count, long, deep):
    h = np.zeros((N, N))
    lean = rng.uniform(0, np.pi)
    for _ in range(count):
        a = lean + rng.normal(0, 0.5) if rng.random() < 0.7 else rng.uniform(0, np.pi)
        x, y, l, bow = rng.uniform(0, N), rng.uniform(0, N), rng.uniform(0.3, 1) * long, rng.normal(0, 0.0012)
        t = np.arange(0, l, 0.5)
        turn = a + bow * t
        px, py = x + np.cumsum(np.cos(turn)) * 0.5, y + np.cumsum(np.sin(turn)) * 0.5
        d = deep * rng.uniform(0.3, 1) * np.sin(np.pi * t / l) ** 0.5
        for ox, oy, k in ((0, 0, 1), (1, 0, 0.45), (0, 1, 0.45), (-1, 0, 0.45), (0, -1, 0.45)):
            np.minimum.at(h, ((px + ox).astype(int) % N, (py + oy).astype(int) % N), -d * k)
    return h


blotch, grain, broad = band(2, 14, 0.8), band(60, 330, 0.3), band(1, 5, 0.5)
pits = -np.clip(band(24, 110, 0.4) - 1.9, 0, 1.2)
marks = scratches(170, 300, 1.0) + scratches(420, 70, 0.7)
worn = np.clip(blotch * 0.8 + band(20, 80, 0.8) * 0.5 - 0.5, 0, 2)      # where the finish has rubbed thin

tone = 0.5 + 0.020 * broad + 0.024 * blotch + 0.016 * grain + 0.10 * pits + 0.055 * marks + 0.035 * worn
tone += 0.5 - tone.mean()
height = 0.5 * grain * 0.35 + 1.9 * pits + 1.5 * marks + 0.5 * worn + 0.4 * band(8, 40, 0.8)
dx, dy = np.roll(height, -1, 1) - np.roll(height, 1, 1), np.roll(height, -1, 0) - np.roll(height, 1, 0)
n = np.dstack([-dx * 0.22, dy * 0.22, np.ones_like(dx)])
n /= np.linalg.norm(n, axis=2, keepdims=True)

out = pathlib.Path(__file__).resolve().parent.parent / "Assets/Resources/Surfaces"
grey = (np.clip(tone, 0, 1) * 255).round().astype(np.uint8)
Image.fromarray(np.dstack([grey, grey, grey, np.zeros_like(grey)])).save(out / "wear.png", optimize=True)
Image.fromarray(((n * 0.5 + 0.5) * 255).round().astype(np.uint8)).save(out / "wear-n.png", optimize=True)
print("tone", tone.mean().round(3), tone.std().round(3), "lean", n[..., 0].std().round(3))
