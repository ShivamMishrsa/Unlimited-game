"""Makes the finished store pictures and films from the raw ones of the self-playing game.

Raw pictures:  Slidventure.exe -batchmode -demo posters <shots>   and   -demo film-<world> <shots>   and   -demo chase-<world> <shots>   and   -demo storm-<world> <shots>   and   -demo animals-<world> <shots>   and   -demo start-<world> <shots>   for all nine worlds,   and   -demo power-<rider> <shots>   for all eight riders
Finished ones: python make_store.py <shots> <out> [--name "Slidventure"] [--only pictures|films]

Needs: pip install pillow numpy imageio-ffmpeg
"""
import argparse, os, subprocess, tempfile, wave
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
FONT = os.path.join(ROOT, "Assets/_Project/Resources/GameFont.ttf")
AUDIO = os.path.join(ROOT, "Assets/_Project/Resources/Audio")
FPS, RATE = 30, 44100
INK, SUN, WHITE = (18, 41, 82), (255, 204, 41), (255, 255, 255)

# The same picture as the icon in the game.
ICON = os.path.join(ROOT, "Docs/Store/icon-1024.png")
WIDE = "wide-4"
# Caption, world, picture number, colour behind it.
SCREENS = [
    ("Get dragon wings!", "city", 34, (92, 60, 170)),
    ("Outrun the avalanche!", "chase-snow", 45, (74, 150, 232)),
    ("Race to the volcano!", "volcano", 40, (196, 72, 44)),
    ("Ride a unicorn!", "town", 62, (52, 128, 190)),
    ("Say hi to the penguins!", "animals-snow", 54, (52, 128, 214)),
    ("Survive the sandstorm!", "storm-dunes", 112, (206, 128, 52)),
    ("A new world every ride!", "start-sky", 45, (176, 92, 190)),
    ("Call the lightning!", "power-bolt", 42, (222, 84, 66)),
]
# World ("storm-" before it: its storm; "power-" and a rider: the big power), first picture, how many.
# The animals were recorded with SLIDE_AT_SNOW=14,188 (snow2: 4,112), DUNES=9,135, JUNGLE=6,100 (jungle2: 9,82), CANYON=9,250.
FILMS = {
    "worlds": [("start-sky", 20, 62), ("city", 0, 40), ("volcano", 15, 40), ("sky", 38, 40), ("town", 45, 40), ("canyon", 0, 40), ("jungle", 15, 40), ("dunes", 62, 40), ("icecave", 135, 40), ("animals-snow", 25, 40)],
    "animals": [("animals-snow", 25, 44), ("animals-dunes", 12, 56), ("animals-jungle", 46, 42), ("sky", 138, 38), ("animals-jungle2", 74, 34), ("animals-canyon", 14, 34), ("animals-snow2", 14, 52)],
    "danger": [("start-volcano", 28, 106), ("chase-snow", 18, 62), ("chase-dunes", 25, 52), ("chase-volcano", 42, 54), ("chase-town", 30, 56), ("chase-jungle", 28, 56), ("chase-city", 40, 70)],
    "rides": [("town", 40, 90), ("snow", 100, 85), ("canyon", 0, 60), ("dunes", 130, 60), ("sky", 5, 65)],
    "storms": [("storm-dunes", 95, 75), ("storm-town", 160, 75), ("storm-volcano", 165, 70), ("storm-jungle", 110, 70), ("storm-canyon", 65, 75)],
    "powers": [("power-kai", 8, 48), ("power-bolt", 8, 48), ("power-luna", 10, 60), ("power-max", 10, 45), ("power-coco", 8, 45), ("power-zuri", 8, 45), ("power-yuki", 10, 40), ("power-pip", 15, 60)],
}
LINES = {"worlds": "9 worlds. 16 special rides.", "danger": "Something is right behind you!", "rides": "Slide. Float. Fly.", "storms": "Every world has its storm!", "powers": "8 riders. 8 big powers!", "animals": "Wild animals on the way!"}
# These begin with the first screen of the game, which has words of its own: the line comes after it.
LATE = {"worlds": 62, "danger": 46}
# Each film has one song of the game, from start to end.
TUNES = {"worlds": "music", "danger": "song-volcano", "rides": "song-jungle", "storms": "song-canyon", "powers": "song-city", "animals": "song-snow"}


def text(img, words, centre, size, fill=WHITE, tilt=0, widest=None):
    font = ImageFont.truetype(FONT, size)
    while widest and font.getlength(words) > widest:
        size -= 2
        font = ImageFont.truetype(FONT, size)
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    edge = max(2, size // 14)
    d.text((centre[0], centre[1] + size // 12), words, font=font, anchor="mm", fill=INK, stroke_width=edge, stroke_fill=INK)
    d.text(centre, words, font=font, anchor="mm", fill=fill, stroke_width=edge, stroke_fill=INK)
    if tilt:
        layer = layer.rotate(tilt, center=centre, resample=Image.BICUBIC)
    img.paste(layer, (0, 0), layer)


def folder(shots, world):
    return os.path.join(shots, world if world.startswith(("storm-", "power-", "animals-", "chase-", "start-")) else "film-" + world)


def frame(shots, world, n):
    return Image.open(os.path.join(folder(shots, world), f"{n:04d}.jpg")).convert("RGB")


def screen(shots, out, prefix, size, n, caption, world, number, colour):
    w, h = size
    top = np.array(colour) * 0.72
    ramp = np.linspace(0, 1, h)[:, None]
    back = (top * (1 - ramp) + np.minimum(255, np.array(colour) * 1.25) * ramp).astype(np.uint8)
    img = Image.fromarray(np.repeat(back[:, None, :], w, axis=1))
    shot = frame(shots, world, number)
    sw = int(w * 0.86)
    shot = shot.resize((sw, sw * shot.height // shot.width), Image.LANCZOS)
    y = max(int(h * 0.145), h - shot.height - int(h * 0.03))
    mask = Image.new("L", shot.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, shot.width - 1, shot.height - 1), 48, fill=255)
    rim = 12
    ImageDraw.Draw(img).rounded_rectangle((w // 2 - sw // 2 - rim, y - rim, w // 2 + sw // 2 + rim, y + shot.height + rim), 58, fill=WHITE)
    img.paste(shot, (w // 2 - sw // 2, y), mask)
    text(img, caption, (w // 2, y // 2), 128, SUN if n % 2 else WHITE, 1.5, w * 0.9)
    img.save(os.path.join(out, f"{prefix}-{n}.png"))


def pictures(shots, out, name):
    icon = Image.open(ICON).convert("RGB")
    icon.resize((512, 512), Image.LANCZOS).save(os.path.join(out, "icon-512.png"))
    icon.save(os.path.join(out, "icon-1024.png"))
    wide = Image.open(os.path.join(shots, WIDE + ".png")).convert("RGB").resize((1024, 500), Image.LANCZOS)
    text(wide, name, (800, 150), 100, WHITE, 3, 410)
    text(wide, "Outrun everything!", (800, 235), 48, SUN, 3, 400)
    wide.save(os.path.join(out, "feature-1024x500.png"))
    with ThreadPoolExecutor(4) as pool:
        jobs = [pool.submit(screen, shots, out, p, s, i + 1, *S) for p, s in (("phone", (1080, 1920)), ("iphone", (1290, 2796))) for i, S in enumerate(SCREENS)]
        for j in jobs: j.result()


# ---- Films ----

_clips = {}


def clip(name):
    if name not in _clips:
        import imageio_ffmpeg
        file = next(p for p in (os.path.join(AUDIO, name + end) for end in (".wav", ".ogg")) if os.path.exists(p))
        raw = subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-loglevel", "error", "-i", file, "-f", "s16le", "-ac", "1", "-ar", str(RATE), "-"], capture_output=True, check=True).stdout
        _clips[name] = np.frombuffer(raw, dtype=np.int16).astype(np.float32) / 32768
    return _clips[name]


def sound(shots, parts, tune):
    total = sum(n for _, _, n in parts)
    step = RATE // FPS
    mix = np.zeros((total + 1) * step, np.float32)
    at = 0
    for world, first, count in parts:
        loops = {}
        with open(os.path.join(folder(shots, world), "sounds.txt"), encoding="utf-8") as f:
            for line in f:
                kind, n, name, *rest = line.split()
                n = int(n) - first
                if not 0 <= n < count: continue
                if kind == "L":
                    loops.setdefault(name, np.zeros(count, np.float32))[n] = float(rest[0])
                else:
                    c, pitch = clip(name), float(rest[1])
                    c = np.interp(np.arange(0, len(c), pitch), np.arange(len(c)), c) * float(rest[0])
                    s = (at + n) * step
                    c = c[: len(mix) - s]
                    mix[s:s + len(c)] += c
        for name, volume in loops.items():
            if name == "music" or name.startswith("song-"): continue      # a film has one tune from start to end
            c = np.resize(clip(name), count * step)
            mix[at * step:(at + count) * step] += c * np.repeat(volume, step)
        at += count
    mix += np.resize(clip(tune), len(mix)) * 0.5
    fade = RATE // 2
    mix[-fade:] *= np.linspace(1, 0, fade)
    return np.tanh(mix * 0.75) * 0.89  # Loud moments bend instead of crackling.


def film(shots, out, title, name):
    import imageio_ffmpeg
    parts = FILMS[title]
    with tempfile.TemporaryDirectory() as tmp:
        wav = os.path.join(tmp, "a.wav")
        with wave.open(wav, "wb") as f:
            f.setnchannels(1); f.setsampwidth(2); f.setframerate(RATE)
            f.writeframes((sound(shots, parts, TUNES[title]) * 32767).astype(np.int16).tobytes())
        size = (1080, 1920)
        # The line at the start, and the name at the end.
        start, end = Image.new("RGBA", size, (0, 0, 0, 0)), Image.new("RGBA", size, (0, 0, 0, 0))
        text(start, LINES[title], (540, 455), 92, SUN, 2, 960)
        text(end, name, (540, 1520), 150, WHITE, 3, 960)
        text(end, "Free to play", (540, 1680), 76, SUN, 3, 900)
        total, done = sum(n for _, _, n in parts), 0
        cmd = [imageio_ffmpeg.get_ffmpeg_exe(), "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", "1080x1920", "-r", str(FPS), "-i", "-",
               "-i", wav, "-c:v", "libx264", "-preset", "fast", "-crf", "20", "-pix_fmt", "yuv420p", "-threads", "3", "-c:a", "aac", "-b:a", "160k", "-shortest", "-movflags", "+faststart",
               os.path.join(out, f"video-{title}.mp4")]
        pipe = subprocess.Popen(cmd, stdin=subprocess.PIPE)
        for world, first, count in parts:
            for n in range(first, first + count):
                img = frame(shots, world, n)
                if 0 <= done - LATE.get(title, 0) < 2 * FPS: img.paste(start, (0, 0), start)
                if done >= total - 2 * FPS: img.paste(end, (0, 0), end)
                pipe.stdin.write(img.tobytes())
                done += 1
        pipe.stdin.close()
        if pipe.wait() != 0: raise SystemExit("ffmpeg failed")
    print(f"video-{title}.mp4  {total / FPS:.1f} s")


if __name__ == "__main__":
    a = argparse.ArgumentParser()
    a.add_argument("shots"); a.add_argument("out"); a.add_argument("--name", default="Slidventure"); a.add_argument("--only", choices=["pictures", "films"])
    a = a.parse_args()
    os.makedirs(a.out, exist_ok=True)
    if a.only != "films": pictures(a.shots, a.out, a.name)
    if a.only != "pictures":
        with ThreadPoolExecutor(2) as pool:
            for j in [pool.submit(film, a.shots, a.out, t, a.name) for t in FILMS]: j.result()
    print("done:", os.path.abspath(a.out))
