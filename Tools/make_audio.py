"""Makes all music and sounds of the game from nothing, so there are no third-party audio licences.
Run: python Tools/make_audio.py      (needs numpy; the result is the same every time)"""
import os, wave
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
    save("music", np.tanh(out * 1.25), 0.72, 0)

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
    sec = 8.0; total = int(sec * R); turn = 2 * np.pi * np.arange(total) / total
    def loop(name, bed, *parts, peak=.6):
        out = np.array(bed, float)
        for at, vol, x in parts:                       # tails run over the end into the start
            np.add.at(out, (int(at * R) + np.arange(len(x))) % total, vol * x)
        save(name, out, peak, 0)
    def unit(x): return x / np.abs(x).max()
    def bed(lo, hi, wave=0., times=2): return unit(band(noise(sec), lo, hi, True)) * (1 + wave * np.sin(turn * times))
    def chirp(f0, f1, d): return sweep(f0, f1, d) * np.sin(np.linspace(0, np.pi, int(d * R)))
    def echo(x, gap=.23, n=4, keep=.45):
        return mix(len(x) / R + gap * n, *[(i * gap, keep ** i, x) for i in range(n)])
    pick = np.random.default_rng(21)
    loop("amb-snow", bed(300, 900, .5) * .5, *[(a, .05, bell(m, 1.2, .4)) for a, m in ((1, 98), (1.4, 95), (4.6, 100), (5.1, 93))])
    shake = [(i * .5 + (.25 if i % 4 == 3 else 0), .3, band(noise(.09), 4000, 11000) * env(int(.09*R), .02, .08)) for i in range(16)]
    drum = [(i, .5, sweep(190, 120, .25) * env(int(.25*R), .002, .2)) for i in (0, 1.5, 2, 4, 5.5, 6, 7)]
    loop("amb-dunes", bed(350, 1500, .55, 3) * .4, *shake, *drum)
    loop("amb-volcano", bed(30, 120, .35, 5) * .8 + bed(200, 700, .3) * .12, *[(pick.uniform(0, 7.8), pick.uniform(.15, .4), sweep(pick.uniform(90, 160), pick.uniform(220, 380), .13) * env(int(.13*R), .02, .12)) for _ in range(34)])
    loop("amb-town", bed(1200, 9000, .12, 3) * .5 + bed(300, 900) * .1, *[(pick.uniform(0, 7.9), pick.uniform(.05, .2), chirp(pick.uniform(900, 1900), pick.uniform(2000, 2800), .035)) for _ in range(70)],
         (3.2, .5, band(noise(2.4), 35, 160) * env(int(2.4*R), .3, 1.6) * 8))
    birds = []
    for at, f in ((.4, 2300), (1.9, 3100), (3.3, 1900), (4.4, 2700), (6.1, 3300), (7, 2100)):
        for k in range(int(pick.integers(2, 5))): birds.append((at + k * .13, .22, chirp(f, f * pick.uniform(.8, 1.35), .09)))
    loop("amb-jungle", bed(4200, 6500) * .16 * (1 + np.sign(np.sin(turn * 96)) * .5) + bed(400, 1400, .3) * .16, *birds, *[(a, .25, sweep(170, 130, .16) * env(int(.16*R), .02, .14)) for a in (2.6, 2.85, 5.2, 5.45, 5.7)])
    loop("amb-cave", bed(80, 300, .5) * .35, *[(a, .4, echo(chirp(f, f * 1.5, .06))) for a, f in ((.3, 1300), (1.7, 1750), (2.9, 1150), (4.4, 1500), (5.2, 2000), (6.8, 1300))], *[(a, .06, bell(m, 1.6, .5)) for a, m in ((1, 86), (4, 91), (6, 89))])
    cry = mix(.8, (0, 1, sweep(2300, 1500, .7) * env(int(.7*R), .04, .9, 2)))
    loop("amb-canyon", bed(220, 900, .6) * .6, (2, .14, echo(cry, .34)), (6.2, .1, echo(cry, .34)))
    loop("amb-sky", bed(600, 2400, .5) * .16, (0, .11, pad((74, 81, 86), 4.0)), (4, .11, pad((71, 78, 83), 4.0)), *[(i * .5 + .25, .12, bell(m, 1., .4)) for i, m in enumerate((86, 90, 93, 98, 95, 93, 90, 88, 83, 86, 90, 95, 93, 90, 86, 83))])
    hum = sum(np.sin(turn * round(f * sec)) / k for k, f in enumerate((55, 110, 165, 220), 1))
    cars = [(a, .35, band(noise(1.8), 250, 1100) * np.sin(np.linspace(0, np.pi, int(1.8*R))) ** 3 * 3) for a in (.5, 3.1, 5.9)]
    loop("amb-city", hum * .12 * (1 + .4 * np.sin(turn * 4)), *cars, *[(i * .25, .1, pluck(m, .2)) for i, m in enumerate((50, 57, 62, 57, 50, 57, 65, 57, 48, 55, 60, 55, 48, 55, 64, 55) * 2)])

    t = t_(.95); f = 330 + 190 * np.minimum(1, t / .2) + 28 * np.sin(2*np.pi*23*t)
    p = 2 * np.pi * np.cumsum(f) / R
    save("trumpet", np.tanh(2.2 * sum(np.sin(p * h) / h ** .6 for h in range(1, 8))) * env(len(t), .05, 1.1, 2.5) + .2 * band(noise(.95), 700, 3500), .6, .1)
    save("thunder", band(noise(1.9), 40, 420) * env(int(1.9*R), .02, 1.5, 3.4) + .35 * band(noise(1.9), 400, 4500) * env(int(1.9*R), .004, .35, 5), .8, .2)
    save("crack", mix(.9, *[(a, v, band(noise(.3), 900, 8000) * env(int(.3*R), .001, .12, 5)) for a, v in ((0, 1), (.07, .6), (.12, .8), (.3, .4))], (.05, 1.3, band(noise(.8), 50, 260) * env(int(.8*R), .02, .6))), .7)
    t = t_(1.0); save("siren", np.tanh(1.5 * np.sin(2 * np.pi * np.cumsum(np.where((t * 4).astype(int) % 2 == 0, 740, 990)) / R)) * np.minimum(1, (1.0 - t) / .15), .35, .05)
    save("mud", mix(.4, (0, 1, sweep(260, 85, .3) * env(int(.3*R), .03, .28)), (0, .6, band(noise(.35), 250, 1400) * env(int(.35*R), .03, .25))), .55)
    save("boing", sweep(180, 520, .45, .6) * (1 + .6 * np.sin(2*np.pi*19*t_(.45)))[:int(.45*R)] * env(int(.45*R), .005, .42), .6)

os.makedirs(OUT, exist_ok=True)
sounds(); music(); worlds()
print(sum(os.path.getsize(os.path.join(OUT, f)) for f in os.listdir(OUT) if f.endswith(".wav")) // 1024, "KB")
