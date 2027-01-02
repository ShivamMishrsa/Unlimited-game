"""Puts the app icon together from the pictures of the "icon" part of the test build.
Usage: python make_icon.py <folder with icon-*.png>   Writes Assets/_Project/Icon and Docs/Store/icon-1024.png."""
import math, os, sys
from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SHOTS = sys.argv[1]
N = 1024


def rider(name):
    """The rider alone: where black and white behind it give different colours, it is see-through."""
    black = Image.open(f"{SHOTS}/icon-{name}-black.png").convert("RGB")
    white = Image.open(f"{SHOTS}/icon-{name}-white.png").convert("RGB")
    alpha = ImageChops.invert(ImageChops.subtract(white, black).convert("L"))
    out = black.convert("RGBA")
    px, a = out.load(), alpha.load()
    for y in range(N):
        for x in range(N):
            k = a[x, y]
            if 0 < k < 255:
                r, g, b, _ = px[x, y]
                px[x, y] = tuple(min(255, c * 255 // k) for c in (r, g, b)) + (k,)
            else:
                px[x, y] = px[x, y][:3] + (k,)
    rgb = ImageEnhance.Contrast(ImageEnhance.Color(out.convert("RGB")).enhance(1.15)).enhance(1.06)
    rgb.putalpha(alpha)
    return rgb


def world(size, middle, zoom):
    """The volcano, clearer and with rays of light that lead to the rider."""
    b = Image.open(f"{SHOTS}/icon-back-Volcano.png").convert("RGB")
    w = int(N / zoom)
    left = int(N * 0.55 - w * 0.5)
    b = b.crop((left, 60, left + w, 60 + w)).resize((size, size), Image.LANCZOS)
    b = ImageEnhance.Contrast(ImageEnhance.Color(b).enhance(1.35)).enhance(1.12).filter(ImageFilter.GaussianBlur(size / 500))
    # Redder and deeper, so the rider stands out.
    b = ImageChops.multiply(b, Image.new("RGB", b.size, (255, 150, 150)))
    rays = Image.new("L", (size, size), 0)
    d = ImageDraw.Draw(rays)
    cx, cy = middle[0] * size, middle[1] * size
    for i in range(18):
        a = i / 18 * math.tau
        d.polygon([(cx, cy)] + [(cx + math.cos(a + k) * size * 2, cy + math.sin(a + k) * size * 2) for k in (-0.085, 0.085)], fill=60)
    rays = rays.filter(ImageFilter.GaussianBlur(size / 260))
    glow = Image.new("L", (size, size), 0)
    r = size * 0.42
    ImageDraw.Draw(glow).ellipse((cx - r, cy - r, cx + r, cy + r), fill=215)
    glow = glow.filter(ImageFilter.GaussianBlur(size * 0.13))
    b = ImageChops.screen(b, Image.composite(Image.new("RGB", b.size, (255, 170, 30)), Image.new("RGB", b.size), rays))
    return ImageChops.screen(b, Image.composite(Image.new("RGB", b.size, (255, 150, 10)), Image.new("RGB", b.size), glow))


def figure(size, box, line):
    """The rider inside a box (left, top, width), with a white line around."""
    who = rider("a")
    who = who.crop(who.getbbox())
    left, top, wide = (v * size for v in box)
    who = who.resize((int(wide), int(wide * who.height / who.width)), Image.LANCZOS)
    full = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    full.paste(who, (int(left), int(top)))
    a = full.getchannel("A")
    k = max(3, int(size * line) | 1)
    edge = a.filter(ImageFilter.GaussianBlur(k * 0.5)).point(lambda v: min(255, max(0, (v - 20) * 9)))
    shade = Image.new("RGBA", full.size, (60, 8, 30, 0))
    shade.putalpha(ImageChops.offset(edge, 0, int(size * 0.014)).filter(ImageFilter.GaussianBlur(size * 0.018)).point(lambda v: int(v * 0.6)))
    out = Image.new("RGBA", full.size, (0, 0, 0, 0))
    out.alpha_composite(shade)
    white = Image.new("RGBA", full.size, (255, 255, 255, 0))
    white.putalpha(edge)
    out.alpha_composite(white)
    out.alpha_composite(full)
    return out


big = 2048
icon = world(big, (0.54, 0.45), 1.25).convert("RGBA")
icon.alpha_composite(figure(big, (-0.01, 0.045, 1.2), 0.02))
icon = icon.convert("RGB").resize((N, N), Image.LANCZOS)
icon.save(f"{ROOT}/Docs/Store/icon-1024.png")
icon.resize((512, 512), Image.LANCZOS).save(f"{ROOT}/Assets/_Project/Icon/icon.png")
# Android moves the two layers a little against each other. Only the middle two thirds can be seen for sure.
back = world(1728, (0.52, 0.46), 1.0)
back.resize((432, 432), Image.LANCZOS).save(f"{ROOT}/Assets/_Project/Icon/icon-back.png")
figure(1728, (0.17, 0.195, 0.78), 0.014).resize((432, 432), Image.LANCZOS).save(f"{ROOT}/Assets/_Project/Icon/icon-front.png")
