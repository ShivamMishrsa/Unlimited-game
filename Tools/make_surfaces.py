"""Draws the eight seamless materials of the game: Assets/_Project/Resources/Materials.png (2 x 4 pictures of 512).
Red and green: which way the surface leans. Blue: how high it is (dark in the cracks). Alpha: how rough it is.
Needs numpy, scipy and Pillow.  python Tools/make_surfaces.py [preview.png]"""
import os, sys
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates
from scipy.spatial import cKDTree

N = 512
yy, xx = np.mgrid[0:N, 0:N] / N


def unit(a):
    return (a - a.min()) / (a.max() - a.min())


def noise(seed, beta=2.0, low=1, high=256, stretch=(1, 1)):
    """Random hills that repeat without a seam. A larger beta is softer."""
    rng = np.random.default_rng(seed)
    f = np.fft.fft2(rng.normal(size=(N, N)))
    ky, kx = np.meshgrid(np.fft.fftfreq(N) * N, np.fft.fftfreq(N) * N, indexing='ij')
    k = np.hypot(kx * stretch[0], ky * stretch[1])
    keep = np.where((k >= low) & (k <= high), np.maximum(k, 1e-6) ** (-beta / 2), 0)
    a = np.real(np.fft.ifft2(f * keep))
    a = (a - a.mean()) / a.std()
    return np.clip(a * 0.2 + 0.5, 0, 1)


def warped(x, y, seed, much, low=2, high=24):
    return x + (noise(seed, 2.4, low, high) - 0.5) * much, y + (noise(seed + 1, 2.4, low, high) - 0.5) * much


def cells(seed, count, x=xx, y=yy):
    """Distance to the nearest and second nearest point, which one it is, and the way from it."""
    rng = np.random.default_rng(seed)
    p = rng.random((count, 2))
    every = np.concatenate([p + (i, j) for i in (-1, 0, 1) for j in (-1, 0, 1)])
    at = np.stack([np.mod(x, 1), np.mod(y, 1)], -1)
    d, i = cKDTree(every).query(at, k=2)
    size = 1 / np.sqrt(count)
    return d[..., 0] / size, d[..., 1] / size, i[..., 0] % count, (at - every[i[..., 0]]) / size


def soft(a, s):
    return gaussian_filter(a, s, mode='wrap')


def step(a, b, v):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def facets(seed, count, much):
    x, y = warped(xx, yy, seed + 50, much)
    near, next_, which, way = cells(seed, count, x, y)
    rng = np.random.default_rng(seed + 9)
    lean = rng.normal(size=(count, 2)) * 0.45
    level = rng.random(count)
    return level[which] + (way * lean[which]).sum(-1), step(0.0, 0.16, next_ - near)


def rock():
    a, ca = facets(1, 22, 0.045)
    b, cb = facets(2, 150, 0.02)
    h = 0.8 * a + 0.34 * b + 0.3 * noise(3, 2.2, 3) + 0.07 * noise(4, 1.0, 30)
    h = unit(h) * (0.72 + 0.28 * ca) * (0.85 + 0.15 * cb)
    return soft(h, 0.7), 6.5, 0.72 + 0.2 * noise(5, 1.5, 4)


def snow():
    h = 0.75 * noise(11, 2.6, 2, 30) + 0.2 * noise(12, 1.6, 20) + 0.07 * noise(13, 0.2, 60)
    near, _, _, _ = cells(14, 240)
    clump = step(0.34, 0.05, near) * step(0.52, 0.7, noise(15, 2.4, 2, 12))
    return unit(h + 0.16 * clump), 3.0, 0.5 + 0.35 * noise(16, 0.6, 20)


def sand():
    y = yy * 10 + (noise(21, 3.0, 1, 7) - 0.5) * 1.25
    t = np.mod(y, 1)
    wave = np.where(t < 0.68, t / 0.68, (1 - t) / 0.32)
    wave = soft(wave * wave * (3 - 2 * wave), 1.6) * (0.35 + 0.95 * noise(22, 2.6, 2, 8))
    grain = noise(23, 0.0, 70)
    return unit(0.8 * wave + 0.35 * noise(24, 2.4, 2, 20) + 0.16 * grain), 3.4, 0.6 + 0.35 * grain


def strokes(seed, count, length, wide, along=None):
    """Many short blades on top of each other; the last ones lie highest."""
    rng = np.random.default_rng(seed)
    h = np.zeros((N, N))
    for i in range(count):
        cx, cy, a = rng.random() * N, rng.random() * N, rng.normal(along, 0.5) if along is not None else rng.random() * np.pi
        l, w, r = length * rng.uniform(0.6, 1.3), wide * rng.uniform(0.7, 1.3), int(length * 0.75) + 3
        ix, iy = np.meshgrid(np.arange(int(cx) - r, int(cx) + r), np.arange(int(cy) - r, int(cy) + r))
        dx, dy = ix - cx, iy - cy
        u, v = dx * np.cos(a) + dy * np.sin(a), -dx * np.sin(a) + dy * np.cos(a)
        v = v - 0.006 * u * u * rng.uniform(-1, 1)
        k = np.clip(u / l + 0.5, 0, 1)
        body = np.clip(1 - np.abs(v) / (w * (1.15 - k) + 0.3), 0, 1) * (np.abs(u) < l / 2)
        top = (0.25 + 0.55 * i / count + 0.2 * k) * np.minimum(1, body * 2.2)
        gy, gx = np.mod(iy, N), np.mod(ix, N)
        h[gy, gx] = np.where(body > 0.05, np.maximum(h[gy, gx] * 0.35, top), h[gy, gx])
    return h


def grass():
    return unit(strokes(31, 4200, 34, 2.6, np.pi / 2) + 0.3 * noise(32, 2.2, 2, 20)), 3.2, 0.62 + 0.25 * noise(33, 1, 8)


def wood():
    x = xx * 6 + (noise(41, 2.8, 1, 14, (1, 4)) - 0.5) * 3.0
    ring = np.abs(np.mod(x, 1) * 2 - 1) ** 1.6
    fibre = noise(42, 1.9, 5, 256, (1, 15))
    split = step(0.66, 0.78, noise(43, 1.5, 4, 120, (1, 18)))
    return unit(0.5 * ring + 0.8 * fibre) * (1 - 0.45 * split), 4.5, 0.55 + 0.3 * fibre


def ice():
    x, y = warped(xx, yy, 51, 0.03)
    near, next_, _, _ = cells(53, 16, x, y)
    crack = step(0.05, 0.0, next_ - near) * step(0.3, 0.5, noise(54, 2.2, 2, 10))
    near, next_, _, _ = cells(55, 90, x, y)
    small = step(0.04, 0.0, next_ - near) * step(0.55, 0.7, noise(56, 2.2, 2, 10))
    scratch = step(0.72, 0.86, noise(57, 1.0, 10, 200, (1, 30))) * 0.4
    h = 0.6 + 0.35 * (noise(58, 2.8, 1, 14) - 0.5) - 0.5 * crack - 0.28 * small - 0.16 * scratch
    return np.clip(h, 0, 1), 2.6, np.clip(0.12 + 0.5 * crack + 0.3 * small + 0.35 * scratch + 0.2 * noise(59, 2, 3, 30), 0, 1)


def gravel():
    h = np.zeros((N, N))
    rough = np.full((N, N), 0.85)
    for k, (count, size) in enumerate(((900, 0.5), (330, 0.72), (70, 1.0))):
        x, y = warped(xx, yy, 60 + k * 3, 0.006, 8, 40)
        near, next_, which, way = cells(61 + k * 5, count, x, y)
        rng = np.random.default_rng(70 + k)
        there = (rng.random(count) < (1.0, 0.55, 0.45)[k])[which]
        stone = np.sqrt(np.clip(1 - (near / 0.62) ** 2, 0, 1)) * there * step(0.0, 0.12, next_ - near)
        level = size * stone * (0.7 + 0.3 * rng.random(count)[which])
        rough = np.where(level > h, 0.5 + 0.35 * rng.random(count)[which], rough)
        h = np.maximum(h, level)
    return unit(h + 0.16 * noise(68, 1.2, 8)), 4.6, rough


def wool():
    """Knitted rows of small V shapes."""
    nx, ny = 22, 28
    gx, gy = np.mod(xx * nx, 1) - 0.5, yy * ny
    arm = np.mod(gy + np.abs(gx) * 1.5, 1) - 0.5
    thread = np.sqrt(np.clip(1 - (arm / 0.5) ** 2, 0, 1)) * np.sqrt(np.clip(1 - ((np.abs(gx) - 0.25) / 0.27) ** 2, 0, 1))
    hair = noise(81, 0.4, 40)
    return unit(thread + 0.22 * hair + 0.12 * noise(82, 2, 2, 12)), 3.4, 0.85 + 0.15 * hair


def pack(h, steep, rough):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * steep
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * steep      # rows of a picture run down, the shader counts up
    size = np.sqrt(dx * dx + dy * dy + 1)
    # Deep places get little light from around them.
    hollow = np.clip(0.5 + (h - soft(h, 9)) * 1.5, 0, 1) * 0.6 + np.clip(0.5 + (h - soft(h, 2.2)) * 2.5, 0, 1) * 0.4
    out = np.stack([0.5 - 0.5 * dx / size, 0.5 + 0.5 * dy / size, hollow, np.clip(rough, 0, 1)], -1)
    return (out * 255 + 0.5).astype(np.uint8)


if __name__ == '__main__':
    made = [pack(*f()) for f in (rock, snow, sand, grass, wood, ice, gravel, wool)]
    # Unity counts the pictures from the top left.
    sheet = np.concatenate([np.concatenate(made[i:i + 2], 1) for i in range(0, 8, 2)], 0)
    here = os.path.dirname(os.path.abspath(__file__))
    Image.fromarray(sheet, 'RGBA').save(os.path.join(here, '../Assets/_Project/Resources/Materials.png'), optimize=True)
    for m in made:
        print([round(float(v), 3) for v in m.reshape(-1, 4).mean(0) / 255])
    if len(sys.argv) > 1:
        tiles = []
        for m in made:
            f = m / 255.0
            n = np.stack([f[..., 0] * 2 - 1, f[..., 1] * 2 - 1], -1)
            z = np.sqrt(np.clip(1 - (n ** 2).sum(-1), 0, 1))
            lit = np.clip(0.5 * n[..., 0] + 0.5 * n[..., 1] + 0.7 * z, 0, 1) * (0.35 + 1.1 * f[..., 2])
            tiles.append(np.clip(np.tile(lit, (1, 1)) * 220, 0, 255).astype(np.uint8))
        Image.fromarray(np.concatenate([np.concatenate(tiles[i:i + 4], 1) for i in (0, 4)], 0)).save(sys.argv[1])
