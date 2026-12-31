"""Makes the music: the theme of the title screen and one song for each world. No third-party audio, so no licences.
Run: python Tools/make_music.py [song ...]      (needs numpy, and imageio-ffmpeg or ffmpeg for packing)
Every song is made to loop: tails and echoes run over the end into the start."""
import os, sys
from concurrent.futures import ProcessPoolExecutor
from functools import lru_cache
import numpy as np
import make_audio as A
from make_audio import R, t_, hz, band, env, sweep, bell, pluck, pad, bass, lead

rnd = np.random.default_rng(11)
def noise(sec): return rnd.uniform(-1, 1, int(sec * R))
def fade(x, a=.004, r=.03):
    n = len(x); t = np.arange(n) / R
    return x * np.minimum(1, t / a) * np.minimum(1, (n / R - t) / r)

# ---- instruments; every note is made once ----
def tone(m, sec, parts, a=.005, r=.04, vib=0., rate=5.3):
    """Overtones, each with its own loudness and how fast it dies away."""
    t = t_(sec); f = hz(m); p = 2 * np.pi * f * t
    if vib: p = p + vib * np.sin(2 * np.pi * rate * t) * np.minimum(1, t / .3) * f / rate * .06
    x = np.zeros(len(t))
    for h, vol, die in parts:
        if f * h < 15000: x += vol * np.sin(p * h + h * .7) * np.exp(-die * t)
    return fade(x, a, min(r, sec / 3))
@lru_cache(None)
def string(m, sec=.9, pick=.18, dark=1.):
    f = hz(m)
    return tone(m, sec, [(h, np.sin(np.pi * h * pick) * 1.6 / h, 1.6 + dark * (.5 * h + .05 * h * h) * (f / 300) ** .4) for h in range(1, 22)], .002)
@lru_cache(None)
def marimba(m, sec=.5): return tone(m, sec, [(1, 1, 6), (3.93, .32, 17), (9.2, .1, 34)], .002)
@lru_cache(None)
def glass(m, sec=1.6): return tone(m, sec, [(1, 1, 2.6), (2.76, .34, 5), (5.4, .13, 9), (1.003, .5, 2.4)], .003, .1)
@lru_cache(None)
def epiano(m, sec):
    t = t_(sec); f = hz(m)
    return fade(np.sin(2*np.pi*f*t + 1.5 * np.exp(-3.5*t) * np.sin(2*np.pi*f*t) + .22 * np.exp(-9*t) * np.sin(2*np.pi*f*14*t)) * np.exp(-1.5 * t), .004, .08)
@lru_cache(None)
def saw(m, sec, bright=3000., a=.006, wide=.07):
    t = t_(sec); x = np.zeros(len(t)); top = bright * (.35 + .65 * np.exp(-3.2 * t))
    for d in (-wide, 0, wide):
        f = hz(m + d)
        for h in range(1, int(min(40, bright * 2.2 / f)) + 1): x += np.sin(2*np.pi*f*h*t + d * 40 + h) / h / (1 + (f * h / top) ** 4)
    return fade(x * .5, a, min(.05, sec / 3))
@lru_cache(None)
def brass(m, sec):
    t = t_(sec); f = hz(m); open_ = 500 + 1900 * np.minimum(1, t / .11) * np.exp(-1.1 * t); x = np.zeros(len(t))
    for h in range(1, 16): x += np.sin(2*np.pi*f*h*t + .15*np.sin(2*np.pi*5*t)*np.minimum(1, t/.3)) / h ** .8 / (1 + (f*h/open_) ** 3)
    return fade(x * .6, .03, min(.09, sec / 3))
@lru_cache(None)
def flute(m, sec):
    t = t_(sec); breath = band(noise(sec), hz(m) * .8, hz(m) * 2.5) * .1
    return fade(tone(m, sec, [(1, 1, .3), (2, .3, .5), (3, .1, .8)], .04, .07, .7) + breath * np.exp(-2 * t), .03, min(.07, sec / 3))
@lru_cache(None)
def whistle(m, sec): return fade(tone(m, sec, [(1, 1, .25), (2, .06, .5)], .05, .08, 1.2, 5.8) + band(noise(sec), hz(m) * .9, hz(m) * 1.1) * .12, .05, min(.08, sec / 3))
@lru_cache(None)
def reed(m, sec): return tone(m, sec, [(h, (1 if h % 2 else .3) / h ** .9, .35) for h in range(1, 14)], .03, .06, 1., 5.6) * .8
@lru_cache(None)
def soft(ms, sec, bright=1.):
    t = t_(sec); x = np.zeros((len(t), 2))
    for m in ms:
        for side, d in ((0, -.07), (1, .07), (0, .02), (1, -.02)):
            for h, v in ((1, 1), (2, .4 * bright), (3, .18 * bright), (4, .08 * bright), (5, .05 * bright)): x[:, side] += v * np.sin(2*np.pi*hz(m + d)*h*t + h + m)
    return x * (np.minimum(1, t / .25) * np.minimum(1, (sec - t) / .3))[:, None] * .5
@lru_cache(None)
def low(m, sec, grit=1.6): t = t_(sec); return fade(np.tanh(grit * (np.sin(2*np.pi*hz(m)*t) + .4*np.sin(4*np.pi*hz(m)*t) + .15*np.sin(6*np.pi*hz(m)*t))) * np.exp(-1.6 * t / sec), .005, .025)
# drums
@lru_cache(None)
def kick(hard=1.): return np.tanh(1.5 * hard * (sweep(165, 47, .26, .32) * env(int(.26*R), .001, .24))) + .25 * band(noise(.26), 1800, 6000) * env(int(.26*R), .0005, .012, 5)
@lru_cache(None)
def snare(): return (band(noise(.2), 1400, 9000) * 1.7 + .7 * sweep(255, 180, .2)) * env(int(.2*R), .001, .17, 5)
@lru_cache(None)
def clap():
    x = band(noise(.24), 900, 5200) * 2; e = np.zeros(len(x)); t = np.arange(len(x)) / R
    for a, v in ((0, .7), (.011, .8), (.023, 1.)): e = np.maximum(e, v * (t >= a) * np.exp(-(t - a) * (90 if a < .02 else 19)))
    return x * e
@lru_cache(None)
def hat(sec=.05): return band(noise(sec), 7000, 16000) * env(int(sec * R), .001, sec, 5) * 1.5
@lru_cache(None)
def shaker(sec=.09): return band(noise(sec), 4500, 12000) * np.sin(np.linspace(0, np.pi, int(sec * R))) ** 1.6
@lru_cache(None)
def sleigh(): return sum(tone(m, .22, [(1, .5, 16), (1.52, .4, 20)]) for m in (112, 115.4, 117.1)) * .5
@lru_cache(None)
def tom(m, sec=.32): return sweep(hz(m) * 1.45, hz(m), sec, .3) * env(int(sec * R), .001, sec, 4.2) + .12 * band(noise(sec), 500, 3000) * env(int(sec * R), .001, .03, 5)
@lru_cache(None)
def slap(m=66): return tone(m, .16, [(1, .8, 26), (1.6, .5, 30), (2.3, .3, 34)], .001) + .5 * band(noise(.16), 1500, 6000) * env(int(.16*R), .0005, .03, 5)
@lru_cache(None)
def wood(m=84): return tone(m, .1, [(1, 1, 45), (2.6, .4, 60)], .001)
@lru_cache(None)
def crash(): return band(noise(1.8), 3500, 14000) * env(int(1.8*R), .002, 1.5, 4.5)

MAJOR, MINOR, DORIAN, MIXO, LYDIAN, SPICE = (0,2,4,5,7,9,11), (0,2,3,5,7,8,10), (0,2,3,5,7,9,10), (0,2,4,5,7,9,10), (0,2,4,6,7,9,11), (0,1,4,5,7,8,10)

class Song:
    """A loop of 16 bars. Things are put on beats; `wet` is how much of them goes into the echo."""
    def __init__(self, bpm, root, scale, chords, bars=16):
        self.bpm, self.root, self.scale, self.chords, self.bars, self.beat = bpm, root, scale, chords, bars, 60 / bpm
        self.n = int(round(bars * 4 * self.beat * R))
        self.dry, self.send, self.under, self.kicks = np.zeros((self.n, 2)), np.zeros((self.n, 2)), np.zeros((self.n, 2)), []
        self.before = None
    def d(self, i): return self.root + 12 * (i // 7) + self.scale[i % 7]
    def chord(self, bar): return self.chords[bar % len(self.chords)]
    def tones(self, bar, seven=False): c = self.chord(bar); return [c, c + 2, c + 4] + ([c + 6] if seven else [])
    def put(self, at, x, vol, pan=0., wet=.15, duck=False):
        """duck: it steps back for a moment whenever the big drum sounds."""
        if x.ndim == 1: x = np.stack((x * min(1, 1 - pan), x * min(1, 1 + pan)), 1)
        i = (int(round(at * self.beat * R)) + np.arange(len(x))) % self.n
        np.add.at(self.under if duck else self.dry, i, x * vol)
        if wet: np.add.at(self.send, i, x * vol * wet)
    def kick(self, at, vol=.5, hard=1.): self.kicks.append(at); self.put(at, kick(hard), vol, wet=.02)
    def tune(self, bar, rhythm, shape):
        """A melody of two bars: `shape` says how high each note wants to be. Notes on the beat move to the nearest note of the chord, so it always fits."""
        if self.before is None: self.before = self.dry.copy(), self.send.copy()    # all but the melody
        out = []
        for (at, ln), want in zip(rhythm, shape):
            b = bar + int(at // 4)
            if at % 1 == 0 or ln >= 1:
                near = [c + 7 * o for c in self.tones(b) for o in range(-2, 4)]
                want = min(near, key=lambda c: (abs(c - want), -c))
            out.append((bar * 4 + at, self.d(want), ln * self.beat))
        return out
    def finish(self, name, room=1.6, wet=.9, loud=-15.5):
        # The low, long sounds make place for the drum.
        duck = np.ones(self.n); w = int(.26 * R); dip = 1 - .55 * np.linspace(1, 0, w) ** 1.5
        for k in self.kicks: i = (int(round(k * self.beat * R)) + np.arange(w)) % self.n; duck[i] = np.minimum(duck[i], dip)
        m = int(room * 1.2 * R); t = np.arange(m) / R
        ir = np.stack([band(rnd.uniform(-1, 1, m), 250, 5200)[:m] * np.exp(-6.9 * t / room) * np.minimum(1, t / .012) for _ in range(2)], 1)
        ir /= np.sqrt((ir ** 2).sum(0)); full = np.zeros((self.n, 2)); full[:m] = ir
        rev = np.fft.irfft(np.fft.rfft(self.send, axis=0) * np.fft.rfft(full, axis=0), self.n, axis=0)
        if self.before is not None:                            # the melody is clear, but not on top of everything
            dry, send = self.before; k = 10 ** ((-1.2 - loudness(self.dry - dry) + loudness(dry + self.under)) / 20)
            self.dry, self.send = dry + (self.dry - dry) * k, send + (self.send - send) * k
        write(name, self.dry + self.under * duck[:, None] + rev * wet, loud)

def loudness(x):
    """Roughly how loud ears find it: deep sounds count less, bright ones a little more. Quiet moments are left out."""
    f = np.fft.rfftfreq(len(x), 1 / R); g = (f / 60) ** 2 / (1 + (f / 60) ** 2) * (1 + .58 * (f / 1700) ** 2 / (1 + (f / 1700) ** 2))
    y = np.fft.irfft(np.fft.rfft(x, axis=0) * g[:, None], len(x), axis=0); w = int(.4 * R); k = len(y) // w
    p = (y[:k * w].reshape(k, w, -1) ** 2).mean(1).sum(1); p = p[p > p.mean() * .1]
    return -.7 + 10 * np.log10(p.mean())

def write(name, x, loud):
    f = np.fft.rfftfreq(len(x), 1 / R)
    x = np.fft.irfft(np.fft.rfft(x, axis=0) * (1 / (1 + (32 / np.maximum(f, 1)) ** 4) * (1 - .25 / (1 + (f / 130) ** 4)) * (1 + .75 / (1 + (3000 / np.maximum(f, 1)) ** 2)))[:, None], len(x), axis=0)      # for the small speaker of a phone
    for _ in range(4):                                         # to the same loudness; peaks are rounded off, not cut
        x = x * 10 ** ((loud - loudness(x)) / 20)
        x = np.where(np.abs(x) < .6, x, np.sign(x) * (.6 + .3 * np.tanh((np.abs(x) - .6) / .3)))
    A.pack(name, x)
    seam = np.abs(x[0] - x[-1]).max(); step = np.abs(np.diff(x, axis=0)).max()
    p = (np.abs(np.fft.rfft(x.mean(1))) ** 2); f = np.fft.rfftfreq(len(x), 1 / R); part = [10 * np.log10(p[(f >= a) & (f < b)].sum() / p.sum()) for a, b in ((0, 150), (150, 600), (600, 2500), (2500, 7000), (7000, 20000))]
    print(f"{name}: parts from deep to high {' '.join(f'{v:.0f}' for v in part)} dB, {len(x)/R:.1f} s, loudness {loudness(x):.1f}, highest {np.abs(x).max():.2f}, step at the seam {seam:.3f} (largest inside {step:.3f})", flush=True)

EIGHTS = [(i * .5, .5) for i in range(8)]

def snow():         # bright and cheerful: sleigh bells and chimes
    s = Song(128, 62, MAJOR, [0, 4, 5, 3, 0, 4, 3, 4, 3, 4, 2, 5, 3, 4, 0, 4])
    r1 = [(0, 1), (1, .5), (1.5, .5), (2, 1), (3, .5), (3.5, .5), (4, 1), (5, .5), (5.5, .5), (6, 1.5)]
    r2 = [(0, 1.5), (1.5, .5), (2, 1), (3, 1), (4, .5), (4.5, .5), (5, 1), (6, 2)]
    for b in range(16):
        c = s.chord(b); at = b * 4; full = b >= 4
        s.put(at, soft(tuple(s.d(i) for i in s.tones(b)), 4.3 * s.beat), .055, duck=True, wet=.4)
        for k in range(8):
            s.put(at + k * .5, low(s.d(c - 14) + (12 if k % 4 == 3 else 0), .44 * s.beat), .25, duck=True, wet=0)
            s.put(at + k * .5, sleigh(), .10 if k % 2 == 0 else .055, .35, .2)
            s.put(at + k * .5, string(s.d(s.tones(b)[(0, 2, 1, 2, 0, 2, 1, 2)[k]] + 7), .5), .075, -.5 if k % 2 else .5, .25)
        for k in range(4):
            s.kick(at + k, .40)
            if k % 2: s.put(at + k, clap(), .16); s.put(at + k, snare(), .07)
            if full: s.put(at + k + .5, hat(), .09, .2)
        if b % 4 == 3:
            for k in range(4): s.put(at + 3 + k * .25, snare(), .05 + .025 * k)
    for bar, r, sh in ((0, r1, (4, 5, 4, 2, 1, 2, 4, 3, 2, 0)), (2, r2, (5, 4, 2, 4, 3, 4, 5, 4)), (4, r1, (4, 5, 4, 2, 1, 2, 4, 3, 2, 0)), (6, r2, (5, 7, 8, 7, 5, 4, 3, 4)),
                       (8, r2, (7, 8, 9, 7, 8, 7, 6, 4)), (10, r1, (9, 8, 7, 6, 4, 5, 9, 8, 7, 5)), (12, r2, (7, 8, 9, 10, 9, 8, 11, 9)), (14, r1, (9, 8, 7, 6, 4, 2, 4, 5, 6, 4))):
        for at, m, ln in s.tune(bar, r, sh): s.put(at, bell(m + 12, .75, .7), .13, -.1, .4); s.put(at, lead(m, ln), .075, .15, .25)
    s.put(0, crash(), .05, wet=.3); s.put(32, crash(), .06, wet=.3); s.finish("song-snow")

def dunes():        # a caravan: lute, reed pipe and hand drums
    s = Song(112, 62, SPICE, [0, 0, 1, 0, 0, 3, 1, 0, 3, 3, 0, 0, 1, 6, 1, 0])
    r1 = [(0, .75), (.75, .25), (1, .5), (1.5, .5), (2, .5), (2.5, .5), (3, 1), (4, .75), (4.75, .25), (5, .5), (5.5, .5), (6, 2)]
    r2 = [(0, 1.5), (1.5, .25), (1.75, .25), (2, 2), (4, .5), (4.5, .5), (5, .5), (5.5, .5), (6, 2)]
    for b in range(16):
        c = s.chord(b); at = b * 4
        s.put(at, soft((s.root - 12, s.root - 5), 4.3 * s.beat, .7), .05, duck=True, wet=.4)
        for k, v in ((0, 1), (1.5, .7), (2, .8), (3, .7), (3.5, .6)): s.put(at + k, low(s.d(c - 14), .45 * s.beat), .24 * v, duck=True, wet=0)
        for k, v in ((0, 1), (1.5, .75), (2.5, .85)): s.kick(at + k, .36 * v)
        for k, v in ((.5, .7), (1, 1), (2, .8), (3, 1), (3.5, .6), (3.75, .45)): s.put(at + k, slap(67 if v > .7 else 71), .15 * v, .2, .2)
        for k in range(16): s.put(at + k * .25, shaker(), .06 if k % 4 == 2 else .03, -.35, .1)
        if b >= 8:
            for k in range(4): s.put(at + k + .5, sleigh(), .035, .4, .2)
            s.put(at + 1, clap(), .09, wet=.3); s.put(at + 3, clap(), .09, wet=.3)
        for k, i in enumerate((0, 2, 4, 2, 7, 4, 2, 4)): s.put(at + k * .5, string(s.d(c + i - 7), .6, .1, .7), .085, .45 if k % 2 else -.45, .2)
    for bar, r, sh, who in ((0, r1, (4, 5, 4, 3, 2, 3, 4, 5, 4, 3, 2, 1), string), (2, r2, (4, 3, 2, 1, 2, 3, 2, 1, 0), string), (4, r1, (4, 5, 7, 6, 5, 6, 7, 8, 7, 6, 5, 4), string), (6, r2, (5, 4, 3, 2, 1, 2, 3, 1, 0), string),
                            (8, r2, (7, 8, 7, 5, 7, 6, 5, 4, 3), reed), (10, r2, (7, 8, 9, 7, 8, 7, 6, 5, 4), reed), (12, r1, (8, 9, 8, 7, 8, 7, 6, 7, 6, 5, 4, 6), reed), (14, r2, (5, 6, 5, 4, 3, 2, 1, 2, 0), reed)):
        for at, m, ln in s.tune(bar, r, sh):
            if who is string: s.put(at, string(m + 12, 1., .1, .7), .22, .05, .3); s.put(at + .02, string(m, 1., .12, .8), .10, -.2, .3)
            else: s.put(at, reed(m, ln * 1.02), .10, 0, .45); s.put(at, string(m + 12, .8, .1, .7), .09, .2, .3)
    s.finish("song-dunes", 1.9)

def volcano():      # danger: drums, low brass and a racing bass
    s = Song(140, 62, MINOR, [0, 0, 5, 6, 0, 0, 5, 4, 3, 3, 0, 0, 5, 6, 0, 4])
    r1 = [(0, 1.5), (1.5, .5), (2, 1), (3, 1), (4, 1.5), (5.5, .5), (6, 2)]
    r2 = [(0, .5), (.5, .5), (1, 1), (2, .5), (2.5, .5), (3, 1), (4, 1), (5, 1), (6, 2)]
    for b in range(16):
        c = s.chord(b); at = b * 4; full = b >= 4
        s.put(at, soft(tuple(s.d(i) - 12 for i in s.tones(b)), 4.3 * s.beat, .8), .05, duck=True, wet=.4)
        for k in range(16):
            if k % 4 == 0: continue
            s.put(at + k * .25, saw(s.d(c - 14) + (12 if k % 8 == 6 else 0), .23 * s.beat, 900.), .17, duck=True, wet=0)
        for k in range(4):
            s.kick(at + k, .44, 1.5)
            if k % 2: s.put(at + k, snare(), .19, wet=.25); s.put(at + k, clap(), .10, wet=.3)
            s.put(at + k + .5, hat(.08), .10, .25)
        for k, m, v in ((0, 45, 1), (.75, 45, .7), (1.5, 50, .8), (2.25, 45, .7), (3, 53, .8), (3.5, 50, .8)): s.put(at + k, tom(m), .20 * v * (1 if full else .7), (m - 49) * .08, .25)
        for k in (0, 1.5, 3) if b % 2 == 0 else (0, 2):
            for i in s.tones(b): s.put(at + k, brass(s.d(i) - 12, .7 * s.beat), .055, (i % 3 - 1) * .4, .35)
        if full:
            for k in range(8): s.put(at + k * .5, string(s.d(s.tones(b)[k % 3] + (7 if k % 4 > 1 else 0)), .3, .2, 1.3), .07, .5 if k % 2 else -.5, .2)
        if b % 4 == 3:
            for k in range(8): s.put(at + 2 + k * .25, tom(57 - k * 1.7), .10 + .015 * k, -.5 + k * .14, .25)
    for bar, r, sh in ((0, r1, (4, 3, 2, 0, 2, 3, 1)), (2, r1, (5, 4, 2, 5, 6, 5, 4)), (4, r2, (7, 6, 4, 5, 4, 2, 4, 5, 4)), (6, r2, (5, 6, 7, 9, 8, 7, 6, 5, 4)),
                       (8, r1, (7, 8, 9, 7, 8, 7, 5)), (10, r1, (7, 8, 9, 7, 9, 8, 7)), (12, r2, (9, 8, 7, 8, 9, 10, 9, 8, 6)), (14, r2, (7, 6, 4, 5, 4, 2, 4, 6, 8))):
        for at, m, ln in s.tune(bar, r, sh): s.put(at, brass(m, ln * .97), .15, 0, .35); s.put(at, saw(m + 12, ln * .97, 2600., .01, .1), .04, .2, .35)
    for k in (0, 16, 32, 48): s.put(k, crash(), .07, -.2, .3)
    s.finish("song-volcano", 1.7)

def town():         # a rainy evening: electric piano and brushes
    s = Song(104, 62, MAJOR, [3, 2, 1, 4, 3, 2, 1, 0, 5, 1, 4, 0, 3, 2, 1, 4])
    r1 = [(0, 1), (1, .5), (1.5, 1), (2.5, .5), (3, 1), (4, .5), (4.5, .5), (5, 1), (6, 1.5)]
    r2 = [(.5, .5), (1, .5), (1.5, .5), (2, 1.5), (4, 1), (5, .5), (5.5, .5), (6, 2)]
    for b in range(16):
        c = s.chord(b); at = b * 4
        ch = [s.d(i) for i in s.tones(b, True)]
        for k, ln in ((0, 1.4), (1.5, .9), (2.5, 1.4)):
            for j, m in enumerate(ch): s.put(at + k + j * .012, epiano(m if m < 74 else m - 12, ln * s.beat), .075 if k == 0 else .055, (-.45, -.15, .15, .45)[j], .3)
        for k, i, ln in ((0, 0, 1.4), (1.5, 0, .45), (2, 4, .9), (3, 2, .45), (3.5, 1, .45)): s.put(at + k, low(s.d(c - 14 + i) if s.d(c - 14 + i) < 55 else s.d(c - 21 + i), ln * s.beat, 1.1), .27, duck=True, wet=.02)
        s.kick(at, .38, .8); s.kick(at + 2.5, .28, .8)
        if b % 2: s.kick(at + 1.75, .2, .8)
        for k in (1, 3): s.put(at + k, snare(), .13, wet=.25); s.put(at + k, wood(79), .05, .2, .3)
        for k in range(4): s.put(at + k, hat(.04), .10, .3); s.put(at + k + .56, hat(.06), .075, .3); s.put(at + k + .5, shaker(.13), .05, -.35)
        if b >= 8:
            for k, i in ((.5, 4), (1.5, 6), (2.5, 9), (3.5, 7)): s.put(at + k, glass(s.d(c + i) + 0, .9), .035, .5 if k % 2 > 1 else -.5, .5)
    for bar, r, sh in ((0, r1, (7, 6, 5, 4, 6, 5, 4, 3, 4)), (2, r2, (5, 6, 7, 8, 8, 7, 6, 4)), (4, r1, (7, 6, 5, 4, 6, 5, 4, 3, 4)), (6, r2, (3, 4, 5, 7, 4, 3, 2, 2)),
                       (8, r1, (9, 8, 7, 9, 8, 7, 8, 7, 5)), (10, r2, (8, 9, 10, 8, 9, 8, 7, 7)), (12, r1, (7, 9, 8, 7, 6, 5, 4, 3, 4)), (14, r2, (5, 6, 7, 8, 8, 7, 6, 6))):
        for at, m, ln in s.tune(bar, r, sh):
            if bar < 8: s.put(at, epiano(m + 12, ln * 1.3), .15, .05, .35)
            else: s.put(at, flute(m + 12, ln), .11, 0, .4); s.put(at, epiano(m + 12, ln), .06, .2, .3)
    s.finish("song-town", 1.5)

def jungle():       # marimbas, hand drums and a wooden flute
    s = Song(118, 62, MIXO, [0, 0, 6, 3, 0, 0, 6, 0, 3, 3, 0, 0, 6, 3, 4, 0])
    r1 = [(0, .5), (.5, .5), (1, .5), (1.5, 1), (2.5, .5), (3, 1), (4, .5), (4.5, .5), (5, .5), (5.5, .5), (6, 1.5)]
    r2 = [(0, 1), (1, .5), (1.5, .5), (2, 1.5), (3.5, .5), (4, 1), (5, .5), (5.5, .5), (6, 2)]
    for b in range(16):
        c = s.chord(b); at = b * 4; full = b >= 4
        s.put(at, soft(tuple(s.d(i) - 12 for i in s.tones(b)), 4.3 * s.beat, .7), .04, duck=True, wet=.4)
        for k, i in ((0, 0), (.75, 0), (1.5, 4), (2, 2), (2.75, 0), (3.5, 4)): s.put(at + k, low(s.d(c - 14 + i) if s.d(c - 14 + i) < 56 else s.d(c - 21 + i), .5 * s.beat, 1.2), .26, duck=True, wet=0)
        for k, i in enumerate((0, 4, 2, 4, 7, 4, 2, 4, 0, 4, 2, 4, 7, 9, 7, 4)):
            if k % 16 in (3, 11): continue
            s.put(at + k * .25, marimba(s.d(c + i - (7 if c > 3 else 0))), .115 if k % 4 == 0 else .08, .55 if k % 2 else -.55, .2)
        s.kick(at, .40); s.kick(at + 2, .36); s.kick(at + 2.75, .22)
        for k, m, v in ((.5, 62, .7), (1, 57, 1), (1.75, 62, .7), (2.5, 57, .8), (3, 62, 1), (3.25, 62, .5), (3.5, 57, .9)): s.put(at + k, tom(m, .22), .17 * v, .3 if m > 60 else -.3, .2)
        for k in range(8): s.put(at + k * .5, shaker(), .07 if k % 2 else .04, .4, .1)
        for k in (0, .75, 1.5, 2.5, 3): s.put(at + k, wood(86 if k else 91), .05, -.4, .25)
        if full: s.put(at + 1, clap(), .10, wet=.25); s.put(at + 3, clap(), .10, wet=.25)
        if b % 4 == 3:
            for k in range(6): s.put(at + 2.5 + k * .25, tom(64 - k * 2, .2), .13, -.4 + k * .16, .2)
    for bar, r, sh in ((0, r1, (4, 5, 7, 5, 4, 2, 4, 5, 4, 2, 1)), (2, r2, (6, 5, 4, 3, 4, 5, 4, 3, 3)), (4, r1, (4, 5, 7, 5, 4, 2, 4, 5, 4, 2, 1)), (6, r2, (6, 7, 8, 6, 5, 4, 2, 1, 0)),
                       (8, r2, (7, 8, 9, 10, 9, 7, 8, 9, 7)), (10, r2, (7, 8, 9, 9, 8, 7, 5, 4, 4)), (12, r1, (8, 7, 6, 8, 7, 6, 7, 8, 9, 8, 7)), (14, r2, (8, 9, 8, 6, 5, 4, 2, 1, 0))):
        for at, m, ln in s.tune(bar, r, sh):
            s.put(at, marimba(m + 12, .6), .17 if bar < 8 else .09, 0, .3)
            if bar >= 4: s.put(at, flute(m + 12, ln * .98), .10, .1, .45)
    s.finish("song-jungle", 1.5)

def cave():         # wide and full of echoes: glass and deep drums
    s = Song(100, 59, MINOR, [0, 5, 2, 6, 0, 5, 3, 4, 5, 6, 0, 0, 5, 6, 3, 4])
    r1 = [(0, 1.5), (1.5, .5), (2, 2), (4, 1.5), (5.5, .5), (6, 2)]
    r2 = [(0, 1), (1, 1), (2, 1), (3, 1), (4, 1.5), (5.5, .5), (6, 2)]
    for b in range(16):
        c = s.chord(b); at = b * 4; full = b >= 4
        s.put(at, soft(tuple(s.d(i) for i in s.tones(b)), 4.6 * s.beat, 1.1), .075, wet=.6, duck=True)
        for k, ln in ((0, 1.4), (1.5, .9), (2.5, 1.4)): s.put(at + k, low(s.d(c - 14) if s.d(c - 14) > 34 else s.d(c - 7), ln * s.beat, 1.2), .27, duck=True, wet=.05)
        for k, i in enumerate((0, 2, 4, 7, 9, 7, 4, 2, 0, 2, 4, 7, 11, 9, 7, 4)):
            v = .06 if k % 4 == 0 else .042
            s.put(at + k * .25, glass(s.d(c + i) + 12 if c < 4 else s.d(c + i), .8), v, .7 * np.sin(k * .8), .5); s.put(at + k * .25 + .75, glass(s.d(c + i) + 12 if c < 4 else s.d(c + i), .6), v * .35, -.7 * np.sin(k * .8), .6)
        s.kick(at, .46); s.kick(at + 2.5, .34)
        if full: s.kick(at + 1.75, .2)
        s.put(at + 2, clap(), .19, wet=.9); s.put(at + 2, snare(), .10, wet=.6)
        for k in range(8): s.put(at + k * .5, hat(.04), .075 if k % 2 else .045, .4 if k % 4 > 1 else -.4, .4)
        if full: s.put(at + 3.25, wood(90), .07, -.6, .9); s.put(at + 1.25, wood(95), .05, .6, .9)
        if b % 4 == 3: s.put(at + 3, tom(50, .5), .2, -.3, .7); s.put(at + 3.5, tom(45, .5), .2, .3, .7)
    for bar, r, sh in ((0, r1, (7, 8, 9, 9, 8, 7)), (2, r1, (9, 8, 6, 8, 7, 6)), (4, r2, (7, 8, 9, 11, 9, 8, 7)), (6, r2, (10, 9, 8, 7, 8, 7, 6)),
                       (8, r1, (12, 11, 9, 10, 9, 8)), (10, r2, (11, 10, 9, 7, 9, 8, 7)), (12, r1, (12, 11, 9, 10, 11, 13)), (14, r2, (12, 11, 10, 8, 8, 9, 8))):
        for at, m, ln in s.tune(bar, r, sh): s.put(at, glass(m + 12, 1.8), .13, 0, .7); s.put(at, flute(m, ln), .07, .15, .7)
    s.finish("song-cave", 3.0, 1.)

def canyon():       # a western ride: guitars, a whistled tune and a gallop
    s = Song(126, 62, DORIAN, [0, 0, 6, 3, 0, 0, 6, 0, 2, 6, 3, 0, 2, 6, 4, 0])
    r1 = [(0, 1.5), (1.5, .5), (2, 1), (3, 1), (4, 1), (5, 1), (6, 2)]
    r2 = [(0, .5), (.5, .5), (1, 1), (2, 1.5), (3.5, .5), (4, 1.5), (5.5, .5), (6, 2)]
    for b in range(16):
        c = s.chord(b); at = b * 4; full = b >= 4; ch = [s.d(i) for i in s.tones(b)]
        s.put(at, soft(tuple(m - 12 for m in ch), 4.3 * s.beat, .7), .04, duck=True, wet=.4)
        for k in range(4):
            s.put(at + k, low(s.d(c - 14 + (4 if k % 2 else 0)) if s.d(c - 10) < 58 else s.d(c - 21 + (4 if k % 2 else 0)), .8 * s.beat, 1.2), .27, duck=True, wet=0)
            for g, v in ((0, 1), (.5, .55), (.75, .7)):                     # ta, ta-dam
                for j, m in enumerate(ch): s.put(at + k + g + j * .02, string(m, .32, .14, 1.4), .065 * v, -.5 if g else -.35, .15)
                s.put(at + k + g, shaker(.07), .06 * v, .4, .1); s.put(at + k + g, wood(74 if g else 79), .05 * v, .3, .2)
            s.kick(at + k, .38)
            if k % 2: s.put(at + k, snare(), .15, wet=.25); s.put(at + k, clap(), .08, wet=.3)
        if full:
            for k, i in enumerate((0, 4, 7, 4, 9, 7, 4, 2)): s.put(at + k * .5, string(s.d(c + i), .8, .08, .6), .085, .5, .3)
        if b % 4 == 3:
            for k in range(4): s.put(at + 3 + k * .25, snare(), .06 + .025 * k, wet=.2)
    for bar, r, sh, who in ((0, r1, (4, 5, 4, 2, 0, 2, 4), 0), (2, r1, (6, 5, 4, 3, 5, 4, 3), 0), (4, r1, (4, 5, 7, 6, 4, 5, 7), 0), (6, r2, (6, 5, 4, 3, 1, 2, 1, 0), 0),
                            (8, r1, (9, 8, 7, 6, 8, 7, 6), 1), (10, r2, (7, 8, 9, 10, 9, 9, 8, 7), 1), (12, r1, (9, 10, 11, 9, 10, 9, 8), 1), (14, r2, (8, 7, 6, 4, 5, 4, 2, 0), 1)):
        for at, m, ln in s.tune(bar, r, sh):
            if who: s.put(at, whistle(m + 12, ln), .115, 0, .5); s.put(at, string(m, 1.2, .08, .5), .12, .1, .35)
            else: s.put(at, string(m, 1.4, .07, .45), .27, .05, .4); s.put(at, string(m - 12, 1.2, .07, .5), .10, -.15, .3)
    s.put(0, crash(), .05, wet=.3); s.put(32, crash(), .06, wet=.3); s.finish("song-canyon", 1.9)

def sky():          # light as air: harp, soft voices and a flute
    s = Song(110, 67, LYDIAN, [0, 1, 0, 1, 4, 5, 1, 4, 0, 1, 5, 4, 0, 1, 2, 4])
    r1 = [(0, 2), (2, .5), (2.5, .5), (3, 1), (4, 1.5), (5.5, .5), (6, 2)]
    r2 = [(0, 1), (1, .5), (1.5, .5), (2, 1), (3, 1), (4, 1), (5, .5), (5.5, .5), (6, 2)]
    for b in range(16):
        c = s.chord(b); at = b * 4; full = b >= 4
        s.put(at, soft(tuple(s.d(i) - (12 if s.d(i) > 73 else 0) for i in s.tones(b, True)), 4.7 * s.beat, 1.1), .06, wet=.6, duck=True)
        for k, i in enumerate((0, 2, 4, 7, 9, 11, 9, 7, 4, 7, 9, 11, 14, 11, 9, 7)): s.put(at + k * .25, string(s.d(c + i) - (12 if c > 2 else 0), 1., .3, .7), .105 if k % 4 == 0 else .07, -.6 + k * .08, .4)
        for k, ln in ((0, 1.4), (1.5, .45), (2, .9), (3, .9)): s.put(at + k, low(s.d(c - 21) if s.d(c - 21) > 42 else s.d(c - 14), ln * s.beat, 1.1), .24, duck=True, wet=.03)
        s.kick(at, .36); s.kick(at + 2, .30); s.kick(at + 3.5 if b % 2 else at + 1.5, .2)
        for k in (1, 3): s.put(at + k, clap(), .13, wet=.5)
        for k in range(8): s.put(at + k * .5, shaker(.1), .065 if k % 2 else .035, .35, .2)
        if full:
            for k in (.5, 1.75, 3): s.put(at + k, bell(s.d(c + (7 if k < 2 else 9)) + (12 if c < 3 else 0), .9, .4), .03, -.5 if k < 1 else .5, .6)
        if b % 8 == 7: s.put(at + 2, crash()[::-1][-int(2 * s.beat * R):], .06, wet=.4)
    for bar, r, sh in ((0, r1, (4, 5, 4, 2, 5, 4, 3)), (2, r1, (4, 5, 6, 7, 8, 7, 5)), (4, r2, (8, 7, 6, 4, 5, 7, 6, 5, 4)), (6, r2, (5, 6, 7, 8, 7, 6, 5, 4, 4)),
                       (8, r1, (9, 8, 7, 9, 8, 7, 5)), (10, r2, (9, 8, 7, 9, 7, 8, 7, 6, 6)), (12, r1, (7, 8, 9, 11, 10, 9, 8)), (14, r2, (9, 8, 7, 6, 8, 7, 6, 5, 4))):
        for at, m, ln in s.tune(bar, r, sh): s.put(at, flute(m, ln * 1.03), .14, 0, .5); s.put(at, bell(m + 12, .9, .4), .035, .2, .5)
    s.finish("song-sky", 2.4, .95)

def city():         # night drive: synthesizers
    s = Song(120, 62, MINOR, [0, 0, 5, 5, 2, 2, 6, 6, 3, 3, 5, 5, 0, 0, 6, 4])
    r1 = [(0, .75), (.75, .75), (1.5, .5), (2, 1), (3, 1), (4, .75), (4.75, .75), (5.5, .5), (6, 2)]
    r2 = [(0, 1.5), (1.5, .5), (2, .5), (2.5, .5), (3, 1), (4, 1.5), (5.5, .5), (6, 2)]
    for b in range(16):
        c = s.chord(b); at = b * 4; full = b >= 4; ch = [s.d(i) for i in s.tones(b)]
        for j, m in enumerate(ch): s.put(at, saw(m - 12 if m > 72 else m, 4.05 * s.beat, 1300., .15, .11), .06, (-.6, .6, 0)[j], .35, True)
        for k in range(8): s.put(at + k * .5, saw(s.d(c - 14) + (12 if k % 2 else 0), .42 * s.beat, 800.), .23, duck=True, wet=0)
        for k, i in enumerate((0, 2, 4, 7, 4, 2, 7, 4, 0, 2, 4, 7, 9, 7, 4, 2)): s.put(at + k * .25, saw(s.d(c + i) + (12 if c < 3 else 0), .2 * s.beat, 3200., .003, .05), .05, .6 if k % 2 else -.6, .35)
        for k in range(4):
            s.kick(at + k, .46, 1.2)
            s.put(at + k + .5, hat(.09), .11, .15); s.put(at + k + .25, hat(.03), .05, -.3); s.put(at + k + .75, hat(.03), .05, -.3)
            if k % 2: s.put(at + k, snare(), .20, wet=.7); s.put(at + k, clap(), .12, wet=.6)
        if b % 4 == 3:
            for k, m in enumerate((60, 57, 53, 48)): s.put(at + 3 + k * .25, tom(m, .3), .2, -.5 + k * .33, .4)
    for bar, r, sh in ((0, r1, (4, 3, 2, 4, 2, 4, 3, 2, 0)), (2, r2, (5, 4, 2, 4, 5, 7, 6, 5)), (4, r1, (4, 5, 6, 8, 6, 5, 4, 5, 6)), (6, r2, (8, 7, 6, 5, 6, 8, 7, 6)),
                       (8, r1, (7, 8, 9, 7, 5, 7, 8, 9, 10)), (10, r2, (9, 8, 7, 8, 9, 9, 8, 7)), (12, r1, (11, 9, 8, 9, 7, 9, 8, 7, 9)), (14, r2, (8, 7, 6, 7, 8, 8, 6, 4))):
        for at, m, ln in s.tune(bar, r, sh): s.put(at, saw(m + 12 if bar < 8 else m, ln * .96, 2700., .012, .1), .11, 0, .4); s.put(at, bell(m + 12, .5, .5), .04, .3, .4)
    for k in (0, 32): s.put(k, crash(), .07, -.2, .3)
    s.finish("song-city", 1.8)

def theme():        # the tune of the game, on the title screen and between rides
    x = A.music(); s = Song(128, 62, MAJOR, [0], 32); s.dry = x[:s.n].copy(); s.send = x[:s.n] * .16; s.finish("music", 1.6)

SONGS = dict(theme=theme, snow=snow, dunes=dunes, volcano=volcano, town=town, jungle=jungle, cave=cave, canyon=canyon, sky=sky, city=city)
def make(name):
    global rnd
    rnd = np.random.default_rng(sum(map(ord, name)))           # the same result every time, in any order
    SONGS[name]()
if __name__ == "__main__":
    os.makedirs(A.OUT, exist_ok=True)
    with ProcessPoolExecutor(3, max_tasks_per_child=1) as pool: list(pool.map(make, sys.argv[1:] or SONGS))
