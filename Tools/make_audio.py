"""Makes all sounds of the game (the music: make_music.py) from nothing, so there are no third-party audio licences.
Run: python Tools/make_audio.py      (needs numpy, and imageio-ffmpeg or ffmpeg for packing; the result is the same every time)"""
import os, shutil, subprocess, tempfile, wave
import numpy as np

R = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project", "Resources", "Audio")
rng = np.random.default_rng(7)

def t_(sec): return np.arange(int(sec * R)) / R
def env(n, attack, decay, curve=4.0):
    t = np.arange(n) / R
    return np.minimum(1, t / max(attack, 1e-4)) * np.exp(-curve * np.maximum(0, t - attack) / decay)
def hz(m): return 440.0 * 2 ** ((m - 69) / 12)
def sweep(f0, f1, sec, bend=1.0):
    k = np.linspace(0, 1, int(sec * R)) ** bend
    return np.sin(2 * np.pi * np.cumsum(f0 * (f1 / f0) ** k) / R)
def noise(sec): return rng.uniform(-1, 1, int(sec * R))
def band(x, lo, hi, loop=False):
    """Soft band filter in the frequency domain; with loop=True the result repeats without a click."""
    n = len(x) if loop else len(x) + 4096
    f = np.fft.rfftfreq(n, 1 / R)
    g = 1 / (1 + (lo / np.maximum(f, 1)) ** 4) / (1 + (f / hi) ** 4)
    return np.fft.irfft(np.fft.rfft(x, n) * g, n)[:len(x)]
def mix(sec, *parts):
    out = np.zeros(int(sec * R))
    for at, vol, x in parts:
        i = int(at * R); n = min(len(x), len(out) - i)
        if n > 0: out[i:i + n] += vol * x[:n]
    return out
def save(name, x, peak=0.8, fade=0.01):
    x = np.asarray(x, float)
    if fade:
        n = int(fade * R); x = x.copy()
        if x.ndim == 1: x[-n:] *= np.linspace(1, 0, n)
        else: x[-n:] *= np.linspace(1, 0, n)[:, None]
    x = x / np.abs(x).max() * peak
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1 if x.ndim == 1 else 2); w.setsampwidth(2); w.setframerate(R)
        w.writeframes((x * 32767).astype("<i2").tobytes())

def pack(name, x):
    """Long loops are kept as ogg, or the project would grow by many megabytes."""
    with tempfile.TemporaryDirectory() as tmp:
        raw = os.path.join(tmp, "a.wav")
        with wave.open(raw, "wb") as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(R); w.writeframes((x * 32767).astype("<i2").tobytes())
        try: import imageio_ffmpeg; exe = imageio_ffmpeg.get_ffmpeg_exe()
        except ImportError: exe = shutil.which("ffmpeg")
        subprocess.run([exe, "-y", "-loglevel", "error", "-i", raw, "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact", "-c:a", "libvorbis", "-q:a", "6", os.path.join(OUT, name + ".ogg")], check=True)

# ---- instruments ----
def bell(m, sec=0.5, bright=1.0):
    t = t_(sec); f = hz(m)
    return (np.sin(2*np.pi*f*t) + 0.45*bright*np.sin(2*np.pi*f*3.01*t)*np.exp(-9*t) + 0.2*bright*np.sin(2*np.pi*f*5.9*t)*np.exp(-16*t)) * env(len(t), 0.002, sec)
def pluck(m, sec=0.45):
    t = t_(sec); f = hz(m); x = np.zeros(len(t))
    for h in range(1, 9): x += np.sin(2*np.pi*f*h*t + h) / h * np.exp(-t * (3 + 2.4*h))
    return x * env(len(t), 0.003, sec * 1.6)
def pad(ms, sec):
    t = t_(sec); x = np.zeros(len(t))
    for m in ms:
        for d in (-0.06, 0.05):
            f = hz(m + d)
            for h, a in ((1, 1), (2, 0.35), (3, 0.12)): x += a * np.sin(2*np.pi*f*h*t)
    return x * np.minimum(1, t / 0.12) * np.minimum(1, (sec - t) / 0.15)
def bass(m, sec):
    t = t_(sec); f = hz(m)
    return np.tanh(1.6*(np.sin(2*np.pi*f*t) + 0.35*np.sin(4*np.pi*f*t))) * np.minimum(1, t/0.005) * np.exp(-2.2*t/sec) * np.minimum(1, (sec-t)/0.02)
def lead(m, sec):
    t = t_(sec); f = hz(m); v = 0.006*np.sin(2*np.pi*5.5*t)*np.minimum(1, t/0.25)
    p = 2*np.pi*f*t + f*v/2
    return (np.sin(p) + 0.4*np.sin(2*p) + 0.22*np.sin(3*p) + 0.08*np.sin(5*p)) * np.minimum(1, t/0.012) * np.exp(-1.3*t/sec) * np.minimum(1, (sec-t)/0.03)
def kick(): return sweep(150, 46, 0.2, 0.45) * env(int(0.2*R), 0.001, 0.2)
def snare(): return (band(noise(0.17), 900, 7000) * 2 + 0.5*sweep(240, 170, 0.17)) * env(int(0.17*R), 0.001, 0.15, 5)
def hat(sec=0.05): return band(noise(sec), 6500, 15000) * env(int(sec*R), 0.001, sec, 5)

# ---- music: 16 bars at 128 beats a minute, made to loop ----
def music():
    beat = 60 / 128; bars = 32; total = int(round(bars * 4 * beat * R))
    out = np.zeros((total, 2))
    def put(at, x, vol, pan=0.0):
        i = int(round(at * beat * R)) % total
        idx = (i + np.arange(len(x))) % total      # tails run over the end into the start
        out[idx, 0] += x * vol * (1 - max(0, pan)); out[idx, 1] += x * vol * (1 + min(0, pan))
    # A: D  A  Bm G   B: G  A  F#m Bm / G A D D
    A = [(50, (62, 66, 69)), (45, (61, 64, 69)), (47, (62, 66, 71)), (43, (62, 67, 71))]
    B = [(43, (62, 67, 71)), (45, (61, 64, 69)), (42, (61, 66, 69)), (47, (62, 66, 71)), (43, (62, 67, 71)), (45, (61, 64, 69)), (50, (62, 66, 69)), (50, (62, 66, 69))]
    chords = A + A + A + A + B + A + A
    tuneA = [(0, 78, 1), (1, 81, .5), (1.5, 78, .5), (2, 74, 1), (3, 76, 1), (4, 76, 1.5), (5.5, 73, .5), (6, 69, 1.5),
             (8, 74, 1), (9, 78, .5), (9.5, 74, .5), (10, 71, 1), (11, 74, 1), (12, 79, 1), (13, 78, .5), (13.5, 76, .5), (14, 74, 1.5)]
    tuneB = [(0, 83, 1.5), (1.5, 81, .5), (2, 79, 1), (3, 78, 1), (4, 76, 1), (5, 81, 1), (6, 85, 1.5), (8, 81, 1), (9, 78, 1), (10, 73, 1.5), (12, 74, .5), (12.5, 76, .5), (13, 78, 1), (14, 83, 1.5),
             (16, 83, 1), (17, 86, .5), (17.5, 83, .5), (18, 79, 1), (19, 83, 1), (20, 81, 1), (21, 85, 1), (22, 88, 1.5), (24, 86, 1.5), (25.5, 81, .5), (26, 78, 1), (27, 81, 1), (28, 86, 2.5)]
    for b, (root, ch) in enumerate(chords):
        at = b * 4
        put(at, pad(ch, 4 * beat), 0.045)
        calm = b < 4 or 28 <= b
        for k in range(8):
            put(at + k * .5, bass(root - 12 + (12 if k % 4 == 3 else 0), .46 * beat), 0.30 if not calm else 0.22)
        for k in range(8):
            n = (ch + (ch[0] + 12,))[(0, 2, 1, 3, 2, 1, 3, 2)[k]]
            put(at + k * .5, pluck(n + 12), 0.10, 0.5 if k % 2 else -0.5)
        for k in range(4):
            if not (b < 2): put(at + k, kick(), 0.42)
            if k % 2 == 1 and b >= 4: put(at + k, snare(), 0.17)
            put(at + k + .5, hat(), 0.12, 0.3)
            if not calm: put(at + k + .25, hat(.03), 0.05, -0.3); put(at + k + .75, hat(.03), 0.06, -0.3)
        if b % 8 == 7:
            for k in range(4): put(at + 3 + k * .25, snare(), 0.08 + 0.03 * k)
    for start in (16, 32, 48):
        for at, m, d in tuneA: put(start + at, lead(m, d * beat), 0.13, 0.12); put(start + at, bell(m + 12, .4, .6), 0.035, -0.4)
    for at, m, d in tuneB: put(64 + at, lead(m, d * beat), 0.14, 0.12); put(64 + at, bell(m, .5), 0.04, -0.4)
    for at, m, d in tuneA: put(96 + at, bell(m, .9), 0.10, -0.2)
    for k in range(4):                                     # a quiet ending that leads back to the start
        for i, m in enumerate((62, 66, 69, 74)): put(112 + k * 4 + i * .5, bell(m + 12, .8), 0.05, 0.3)
    return np.tanh(out * 1.25)                             # Tools/make_music.py packs it

# ---- short sounds ----
def sounds():
    save("coin", mix(.3, (0, 1, bell(88, .1)), (.055, 1, bell(93, .24))), .55)
    save("gem", mix(.5, (0, 1, bell(86, .15)), (.06, 1, bell(90, .2)), (.12, 1, bell(93, .2)), (.18, 1, bell(98, .32))), .6)
    save("orb", mix(.5, (0, .7, sweep(300, 1100, .3) * env(int(.3*R), .02, .4)), (.05, .5, bell(81, .4)), (.12, .5, bell(88, .38))), .6)
    save("jump", mix(.25, (0, 1, sweep(260, 620, .2, .7) * env(int(.2*R), .008, .22)), (0, .35, band(noise(.22), 500, 3500) * env(int(.22*R), .02, .2))), .5)
    save("launch", mix(.7, (0, .8, band(noise(.7), 300, 3000) * np.sin(np.linspace(0, np.pi, int(.7*R)))), (0, .55, sweep(180, 760, .5) * env(int(.5*R), .05, .5))), .6)
    save("land", mix(.3, (0, 1, sweep(130, 55, .18, .5) * env(int(.18*R), .001, .18)), (0, .7, band(noise(.28), 700, 5000) * env(int(.28*R), .004, .22, 5))), .6)
    save("splash", band(noise(.5), 500, 5000) * env(int(.5*R), .015, .4) + .4 * band(noise(.5), 200, 900) * env(int(.5*R), .01, .3), .55)
    save("duck", band(noise(.22), 700, 4500) * np.sin(np.linspace(0, np.pi, int(.22*R))) ** 1.5, .4)
    save("trick", mix(.45, (0, .5, band(noise(.4), 900, 5000) * np.sin(np.linspace(0, 3*np.pi, int(.4*R))) ** 2), (0, .5, sweep(420, 900, .35) * env(int(.35*R), .02, .4))), .45)
    save("trickdone", mix(.55, (0, .8, bell(81, .2)), (.07, .8, bell(85, .2)), (.14, 1, bell(88, .4))), .6)
    save("near", mix(.25, (0, 1, band(noise(.25), 1500, 8000) * np.sin(np.linspace(0, np.pi, int(.25*R))) ** 3), (.03, .25, bell(95, .2))), .4)
    save("hit", mix(.35, (0, 1, sweep(210, 70, .2, .5) * env(int(.2*R), .001, .2)), (0, .8, band(noise(.3), 300, 2500) * env(int(.3*R), .001, .16, 5))), .75)
    save("crash", mix(1.1, (0, 1, sweep(170, 38, .45, .5) * env(int(.45*R), .001, .5)), (0, .9, band(noise(1), 250, 4500) * env(int(1*R), .002, .55, 5)),
                      (.22, .4, bell(69, .3)), (.36, .4, bell(65, .3)), (.5, .5, bell(62, .5))), .85)
    save("fall", mix(1, (0, 1, sweep(900, 170, .85, 1.1) * env(int(.85*R), .02, 1.6)), (.1, .4, band(noise(.8), 300, 2000) * np.linspace(1, 0, int(.8*R)))), .5)
    save("power", mix(.75, *[(i * .06, .8, bell(m, .3 if i < 4 else .5)) for i, m in enumerate((74, 78, 81, 86, 90))]), .65)
    save("powerend", mix(.35, (0, .8, bell(81, .15)), (.09, .8, bell(74, .25))), .4)
    save("rescue", mix(.6, (0, .7, band(noise(.35), 2500, 11000) * env(int(.35*R), .001, .25)), (0, .8, bell(93, .4)), (.03, .6, bell(100, .4)), (.1, .5, sweep(300, 900, .3) * env(int(.3*R), .02, .3))), .7)
    save("smash", mix(.4, (0, 1, sweep(190, 50, .22, .5) * env(int(.22*R), .001, .2)), (0, .9, band(noise(.4), 500, 6000) * env(int(.4*R), .001, .2, 5)), (.05, .5, band(noise(.2), 1500, 6000) * env(int(.2*R), .001, .1))), .7)
    save("multiplier", mix(.35, (0, .8, bell(78, .15)), (.07, 1, bell(85, .28))), .5)
    save("best", mix(1.2, *[(a, .7, bell(m, .6)) for a, m in ((0, 74), (.11, 78), (.22, 81), (.36, 86), (.36, 90), (.6, 93), (.6, 86))]), .7)
    save("button", mix(.1, (0, 1, bell(79, .1))), .4)
    save("tick", mix(.12, (0, 1, bell(86, .12, .4))), .45)
    save("ride", mix(.6, (0, .6, bell(74, .3)), (.08, .6, bell(81, .3)), (.0, .5, band(noise(.6), 400, 4000) * np.sin(np.linspace(0, np.pi, int(.6*R))))), .55)
    # Loops; their volume and pitch follow the ride.
    n = noise(3)
    save("slide", band(n, 900, 5200, True) + .5 * band(n, 180, 600, True), .5, 0)
    save("water", band(n, 350, 2600, True) * (1 + .35 * np.sin(2*np.pi*np.arange(len(n))/len(n)*7)), .5, 0)
    save("wind", band(n, 250, 1100, True) * (1 + .4 * np.sin(2*np.pi*np.arange(len(n))/len(n)*2)), .5, 0)
    save("rumble", band(n, 35, 130, True) * (1 + .3 * np.sin(2*np.pi*np.arange(len(n))/len(n)*11)), .8, 0)
    t = t_(1.5); save("rocket", band(noise(1.5), 120, 1800, True) + .25 * np.sign(np.sin(2*np.pi*82*t)), .5, 0)

# ---- the worlds: one loop each, and what their dangers sound like ----
def worlds():
    # Only what nature or the town would sound like: the music has the notes and the drums.
    sec = 12.0; total = int(sec * R); turn = 2 * np.pi * np.arange(total) / total
    pick = np.random.default_rng(21)
    def loop(name, bed, *parts, peak=.6):
        out = np.array(bed, float)
        for at, vol, x in parts:                       # tails run over the end into the start; everything has its own side
            i = (int(at * R) + np.arange(len(x))) % total; side = pick.uniform(-.7, .7)
            np.add.at(out[:, 0], i, vol * x * min(1, 1 - side)); np.add.at(out[:, 1], i, vol * x * min(1, 1 + side))
        pack(name, out / np.abs(out).max() * peak)
    def unit(x): return x / np.abs(x).max()
    def bed(lo, hi, wave=0., times=2):
        """Wind, rain or fire: a different one in each ear, that swells and fades in turns."""
        return np.stack([unit(band(noise(sec), lo, hi, True)) * (1 + wave * np.sin(turn * times + k * 1.3)) for k in range(2)], 1)
    def chirp(f0, f1, d): return sweep(f0, f1, d) * np.sin(np.linspace(0, np.pi, int(d * R)))
    def echo(x, gap=.23, n=4, keep=.45):
        return mix(len(x) / R + gap * n, *[(i * gap, keep ** i, x) for i in range(n)])
    def gust(d, lo, hi, high=False):
        x = band(noise(d), lo, hi) * np.sin(np.linspace(0, np.pi, int(d * R))) ** 2 * 3
        if high: x = x + .10 * np.sin(2*np.pi*np.cumsum(lo * 1.2 + (hi - lo) * .4 * np.sin(np.linspace(0, np.pi, len(x))) + band(noise(d), .5, 6) * 60) / R) * np.sin(np.linspace(0, np.pi, len(x))) ** 3
        return x
    def wild(n, f): return [f(pick.uniform(0, sec)) for _ in range(n)]
    loop("amb-snow", bed(260, 900, .5) * .4 + bed(3500, 9000, .4, 3) * .05, (1, .16, gust(4, 500, 1100, True)), (5.5, .2, gust(5, 420, 900, True)), (9.6, .13, gust(3, 600, 1300, True)))
    loop("amb-dunes", bed(300, 1300, .55, 3) * .4 + bed(4000, 10000, .8, 3) * .10, (.5, .2, gust(4, 350, 800, True)), (6, .24, gust(5, 300, 700, True)),
         *wild(5, lambda a: (a, .05, np.tile(np.r_[chirp(4300, 4500, .02), np.zeros(int(.03 * R))], 9))))
    loop("amb-volcano", bed(30, 120, .35, 5) * .7 + bed(200, 700, .3) * .16 + bed(1500, 6000, .5, 4) * .04, *wild(46, lambda a: (a, pick.uniform(.12, .38), sweep(pick.uniform(90, 170), pick.uniform(230, 420), .13) * env(int(.13*R), .02, .12))),
         *wild(30, lambda a: (a, pick.uniform(.05, .2), band(noise(.03), 1500, 9000) * env(int(.03*R), .0005, .02))), (3, .5, band(noise(3), 30, 110) * env(int(3*R), .4, 2) * 6))
    loop("amb-town", bed(1200, 9000, .12, 3) * .45 + bed(300, 900) * .12, *wild(110, lambda a: (a, pick.uniform(.05, .22), chirp(pick.uniform(900, 1900), pick.uniform(2000, 2800), .035))),
         (3.2, .5, band(noise(2.8), 35, 160) * env(int(2.8*R), .3, 1.9) * 8), (8.4, .10, echo(mix(.3, (0, 1, np.tanh(sum(np.sin(2*np.pi*f*t_(.22)) for f in (415, 523)))  * env(int(.22*R), .01, .5))), .3, 3, .3)))
    birds = []
    for at, f in ((.4, 2300), (1.9, 3100), (3.3, 1900), (4.4, 2700), (6.1, 3300), (7.4, 2100), (8.8, 2800), (10.3, 2500)):
        for k in range(int(pick.integers(2, 6))): birds.append((at + k * .13, .2, chirp(f, f * pick.uniform(.8, 1.35), .09)))
    loop("amb-jungle", bed(4200, 6500) * .13 * (1 + np.sign(np.sin(turn * 144)) * .5)[:, None] + bed(400, 1400, .3) * .18, *birds, *[(a, .22, sweep(170, 130, .16) * env(int(.16*R), .02, .14)) for a in (2.6, 2.85, 5.2, 5.45, 5.7, 9.4, 9.65)],
         *wild(6, lambda a: (a, .07, echo(chirp(1250, 1750, .28), .4, 2, .4))))
    loop("amb-cave", bed(70, 260, .5) * .32 + bed(500, 1500, .4) * .04, *wild(11, lambda a: (a, pick.uniform(.2, .42), echo(chirp(f := pick.uniform(1100, 2100), f * 1.5, .06)))),
         (3.4, .22, echo(sweep(210, 120, .5) * band(noise(.5), 5, 40) * 6 * env(int(.5*R), .05, .5), .3)), (9.1, .2, echo(sweep(160, 260, .4) * band(noise(.4), 5, 50) * 6 * env(int(.4*R), .05, .4), .3)))
    loop("amb-canyon", bed(220, 900, .6) * .5, (.5, .2, gust(5, 380, 900, True)), (6.5, .24, gust(5, 320, 800, True)),
         *wild(6, lambda a: (a, .08, echo(band(noise(.05), 700, 4000) * env(int(.05*R), .001, .04), .14, 5, .6))))
    loop("amb-sky", bed(500, 2000, .5) * .22, (1, .12, gust(5, 600, 1300)), (6.8, .13, gust(5, 700, 1500)),
         *[(a, .035, sum(np.sin(2*np.pi*f*r*t_(1.6)) for r in (1, 2.76)) * env(int(1.6*R), .002, 1.3)) for a, f in ((2, 1568), (2.3, 1976), (2.9, 1760), (8, 1976), (8.5, 1568), (8.7, 2349))])
    hum = sum(np.sin(turn * round(f * sec)) / k for k, f in enumerate((55, 110, 165, 220), 1))[:, None]
    cars = [(a, .32, band(noise(1.9), 250, 1100) * np.sin(np.linspace(0, np.pi, int(1.9*R))) ** 3 * 3) for a in (.5, 3.1, 5.9, 7.7, 10.2)]
    horn = np.tanh(1.5 * sum(np.sin(2*np.pi*f*t_(.32)) for f in (392, 494))) * np.minimum(1, (.32 - t_(.32)) / .04) * np.minimum(1, t_(.32) / .01)
    loop("amb-city", hum * .07 * (1 + .4 * np.sin(turn * 4))[:, None] + bed(200, 800, .2) * .12, *cars, (4.7, .035, echo(horn, .28, 3, .35)), (5.1, .03, echo(horn, .28, 3, .35)), (9.4, .025, echo(horn, .28, 3, .35)))

    t = t_(.95); f = 330 + 190 * np.minimum(1, t / .2) + 28 * np.sin(2*np.pi*23*t)
    p = 2 * np.pi * np.cumsum(f) / R
    save("trumpet", np.tanh(2.2 * sum(np.sin(p * h) / h ** .6 for h in range(1, 8))) * env(len(t), .05, 1.1, 2.5) + .2 * band(noise(.95), 700, 3500), .6, .1)
    save("thunder", band(noise(1.9), 40, 420) * env(int(1.9*R), .02, 1.5, 3.4) + .35 * band(noise(1.9), 400, 4500) * env(int(1.9*R), .004, .35, 5), .8, .2)
    save("crack", mix(.9, *[(a, v, band(noise(.3), 900, 8000) * env(int(.3*R), .001, .12, 5)) for a, v in ((0, 1), (.07, .6), (.12, .8), (.3, .4))], (.05, 1.3, band(noise(.8), 50, 260) * env(int(.8*R), .02, .6))), .7)
    t = t_(1.0); save("siren", np.tanh(1.5 * np.sin(2 * np.pi * np.cumsum(np.where((t * 4).astype(int) % 2 == 0, 740, 990)) / R)) * np.minimum(1, (1.0 - t) / .15), .35, .05)
    save("mud", mix(.4, (0, 1, sweep(260, 85, .3) * env(int(.3*R), .03, .28)), (0, .6, band(noise(.35), 250, 1400) * env(int(.35*R), .03, .25))), .55)
    save("boing", sweep(180, 520, .45, .6) * (1 + .6 * np.sin(2*np.pi*19*t_(.45)))[:int(.45*R)] * env(int(.45*R), .005, .42), .6)

# ---- what the animals say ----
def voice(sec, pitch, mouth, rough=0., rate=30., breath=.05, bright=1., attack=.02, out=.06):
    """A throat and a mouth: `pitch` and `mouth` are lists of values the voice moves through; mouth holds the places (Hz) that ring."""
    t = t_(sec); k = np.linspace(0, 1, len(t)); along = lambda v: np.interp(k, np.linspace(0, 1, len(v)), v)
    f = along(pitch) * (1 + .012 * np.sin(2*np.pi*6.3*t)); p = 2 * np.pi * np.cumsum(f) / R; rings = [along(m) for m in mouth]
    x = np.zeros(len(t))
    for h in range(1, 36):
        q = f * h
        if q.min() > 11000: break
        x += np.sin(p * h + h * h * .3) * sum(np.exp(-((q - r) / (90 + r * .16)) ** 2) / (1 + i * .5 / bright) for i, r in enumerate(rings)) + np.sin(p * h) * .05 / h
    x += breath * band(noise(sec), rings[0].mean() * .8, rings[-1].mean() * 1.3) * 3
    x *= 1 - rough * (.5 + .5 * np.sin(2*np.pi*rate*t + 2 * np.sin(2*np.pi*7*t)))
    return x * np.minimum(1, t / attack) * np.minimum(1, (sec - t) / out)
def animals():
    def call(name, sec, *parts, peak=.6): save("call-" + name, mix(sec, *parts), peak)
    honk = lambda s, f: voice(s, (f * .8, f, f * .9), ((700, 1000, 800), (1700, 2100, 1800)), .55, 38, .12)
    call("penguin", .95, (0, .7, honk(.14, 330)), (.18, .8, honk(.14, 350)), (.36, 1, honk(.5, 400)))
    call("bear", 1.2, (0, 1, voice(1.15, (70, 95, 88, 60), ((260, 480, 420, 250), (800, 1000, 900, 700)), .7, 24, .4, attack=.12, out=.4)))
    call("seal", .95, *[(a, v, voice(.22, (300, 420, 280), ((600, 1000, 600), (1500, 1900, 1400)), .4, 55, .15, out=.08)) for a, v in ((0, .8), (.3, 1), (.62, .9))])
    call("fox", .6, *[(a, v, voice(.12, (700, 1150, 700), ((1100, 1700, 1100), (2800, 3300, 2700)), .2, 60, .1)) for a, v in ((0, .8), (.17, 1), (.36, .8))])
    call("camel", 1.2, (0, 1, voice(1.15, (105, 150, 165, 120), ((330, 620, 520, 380), (900, 1250, 1100, 800)), .6, 17, .15, attack=.1, out=.3)))
    call("meerkat", .7, *[(a, v, voice(.07, (1300, 1700, 1250), ((1500, 1900, 1400), (3300, 3800, 3300)), .2, 70, .05, attack=.008, out=.03)) for a, v in ((0, .7), (.13, 1), (.26, .8), (.42, 1), (.55, .7))])
    call("vulture", .8, (0, 1, voice(.75, (380, 460, 340), ((1200, 1500, 1100), (2600, 2900, 2400)), .8, 46, .5, attack=.05, out=.2)))
    call("firebird", .9, (0, 1, voice(.6, (1500, 2300, 1400), ((1700, 2500, 1600), (3300, 4600, 3200)), .3, 34, .1, out=.2)), (.3, .35, voice(.6, (1500, 2300, 1400), ((1700, 2500, 1600), (3300, 4600, 3200)), .3, 34, .1, out=.2)), (0, .25, band(noise(.7), 600, 3000) * env(int(.7*R), .1, .6)))
    call("cat", .75, (0, 1, voice(.7, (560, 780, 740, 520), ((500, 1300, 1100, 600), (2300, 2100, 1700, 1100), (3300, 3400, 3100, 2700)), .06, 30, .04, attack=.05, out=.2)))
    call("dog", .6, *[(a, v, voice(.15, (330, 480, 250), ((600, 1050, 600), (1300, 1700, 1100)), .3, 70, .3, attack=.008, out=.07)) for a, v in ((0, 1), (.28, .9))])
    call("duck", .95, *[(a, v, voice(.17, (235, 260, 215), ((900, 1350, 1000), (2300, 2600, 2200)), .35, 90, .08, attack=.01, out=.05)) for a, v in ((0, 1), (.24, .85), (.46, .7), (.67, .55))])
    call("pigeon", 1.1, *[(a, v, voice(d, (330, 420, 340), ((380, 460, 380), (800, 900, 800)), .35, 26, .02, .4, .05, .12)) for a, d, v in ((0, .25, .7), (.28, .5, 1), (.82, .25, .6))], peak=.45)
    call("flamingo", .8, *[(a, v, voice(.2, (300, 390, 290), ((800, 1200, 800), (1900, 2300, 1800)), .5, 44, .1, out=.07)) for a, v in ((0, 1), (.24, .7), (.5, .9))])
    call("crocodile", 1.2, (0, 1, voice(1.15, (52, 62, 50), ((190, 300, 200), (520, 640, 500)), .85, 19, .6, attack=.15, out=.4)))
    call("monkey", 1., *[(a, v, voice(d, p, ((500, 800, 1100)[:3], (1100, 1500, 1900)), .1, 40, .06, out=.05)) for a, d, p, v in ((0, .13, (420, 520, 460), .7), (.18, .13, (460, 600, 500), .8), (.36, .14, (540, 760, 600), .9), (.56, .3, (700, 1150, 750), 1))])
    call("parrot", .7, (0, 1, voice(.32, (900, 1350, 800), ((1500, 2100, 1400), (3100, 3700, 2900)), .7, 58, .3, attack=.015, out=.08)), (.38, .7, voice(.24, (1000, 1450, 1100), ((1600, 2200, 1700), (3200, 3700, 3100)), .6, 62, .2, attack=.015, out=.06)))
    call("bat", .5, *[(i * .055, .5 + .1 * (i % 4), sweep(7200 - 300 * (i % 3), 4300, .03) * np.sin(np.linspace(0, np.pi, int(.03*R)))) for i in range(8)], peak=.3)
    bleat = lambda s, f, d: voice(s, (f, f * 1.08, f * .92), ((650, 900, 750), (1500, 1750, 1500), (2700, 2800, 2600)), d, 9.5, .06, attack=.04, out=.15)
    call("goat", .85, (0, 1, bleat(.8, 390, .75)))
    call("sheep", .95, (0, 1, bleat(.9, 235, .6)))
    call("eagle", 1.2, *[(a, v, voice(d, (2300, 2700, 1900), ((2300, 2700, 1900), (4600, 5400, 3800)), .15, 40, .08, .5, out=.15)) for a, d, v in ((0, .5, 1), (.45, .22, .5), (.68, .22, .45), (.9, .2, .35))], peak=.5)
    whale = voice(1.9, (150, 260, 210, 380, 300), ((200, 330, 270, 450, 360), (600, 760, 650, 900, 800)), .1, 11, .02, .5, .3, .6)
    call("whale", 2.8, (0, 1, whale), (.35, .4, whale), (.75, .2, whale), peak=.65)
    call("robot", .5, *[(a, .7, np.tanh(2 * sweep(f, g, d)) * env(int(d*R), .003, .2, 2)) for a, f, g, d in ((0, 880, 900, .07), (.1, 1320, 1330, .07), (.2, 1050, 2100, .16))], peak=.4)
    save("newworld", mix(1.6, (0, .5, band(noise(1.), 500, 5000) * np.sin(np.linspace(0, np.pi, int(1.*R))) ** 2), *[(.12 + i * .07, .5, bell(m, 1., .5)) for i, m in enumerate((74, 81, 86, 93))]), .55, .3)
    # Something sudden is coming: two short, high notes that cut through everything.
    save("alert", mix(.34, (0, 1, np.tanh(2 * bell(91, .12, 1.4))), (.1, 1, np.tanh(2 * bell(96, .2, 1.4)))), .6)

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    sounds(); worlds(); animals()
    print(sum(os.path.getsize(os.path.join(OUT, f)) for f in os.listdir(OUT) if f.endswith(".wav")) // 1024, "KB")
