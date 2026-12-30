#!/usr/bin/env python3
"""Synthesises every sound and all three music tracks of the game. No recordings are used; the result is the same on every run."""
import os, wave
import numpy as np
SR = 32000; rng = np.random.default_rng(1937)
ROOT = os.path.join(os.path.dirname(__file__), '..', '..', 'src', 'Client', 'assets')

def t(sec): return np.arange(int(sec * SR)) / SR
def save(path, x, peak=0.8):
    x = np.asarray(x, float); x = x / max(1e-9, np.abs(x).max()) * peak
    if x.ndim == 1: x = x[:, None]
    os.makedirs(os.path.dirname(os.path.join(ROOT, path)), exist_ok=True)
    with wave.open(os.path.join(ROOT, path), 'wb') as w: w.setnchannels(x.shape[1]); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype('<i2').tobytes())
def band(x, lo, hi, soft=0.25):
    """Band-pass in the frequency domain with soft edges. Works on the whole signal, so a looped signal stays seamless."""
    f = np.fft.rfftfreq(len(x), 1 / SR); g = 1 / (1 + (lo / np.maximum(f, 1)) ** (2 / soft)) / (1 + (f / hi) ** (2 / soft)); return np.fft.irfft(np.fft.rfft(x) * g, len(x))
def noise(sec): return rng.standard_normal(int(sec * SR))
def env(n, a, d): e = np.exp(-np.arange(n) / SR / d); k = max(1, int(a * SR)); e[:k] *= np.linspace(0, 1, k); return e
def hz(m): return 440 * 2 ** ((m - 69) / 12)

# ------------------------------------------------------------------ instruments
def piano(m, dur, vel=1.0):
    x = t(dur + 1.6); f = hz(m); y = np.zeros_like(x)
    for k in range(1, 9):
        fk = f * k * np.sqrt(1 + 0.0004 * k * k)
        if fk < SR * 0.45: y += np.sin(2 * np.pi * fk * x + k) * (0.9 ** k) / k ** (1.35 - 0.3 * vel) * np.exp(-x * (0.55 + 0.32 * k) * (f / 260) ** 0.4)
    rel = np.clip((dur + 1.4 - x) / 1.2, 0, 1); hit = band(rng.standard_normal(len(x)), 300, 2500) * np.exp(-x * 90) * 0.12; return (y + hit) * rel * np.minimum(1, x / 0.004) * vel
def strings(m, dur, vel=1.0):
    x = t(dur + 0.9); y = np.zeros_like(x); f = hz(m)
    for det, ph in ((-0.9, 0.3), (0.0, 1.7), (1.1, 4.0)):
        vib = 0.0035 * np.sin(2 * np.pi * (4.7 + det * 0.2) * x + ph) * np.minimum(1, x / 1.2); phase = 2 * np.pi * np.cumsum(f * (1 + det * 0.0012 + vib)) / SR
        for k in range(1, 11):
            if f * k < SR * 0.4: y += np.sin(phase * k + ph * k) / k ** 1.5 / (1 + (f * k / 2600) ** 2)
    a = np.minimum(1, x / min(0.55, dur * 0.4)) * np.clip((dur + 0.85 - x) / 0.85, 0, 1); return y * a * 0.4 * vel
def clarinet(m, dur, vel=1.0):
    x = t(dur + 0.15); f = hz(m); vib = 0.002 * np.sin(2 * np.pi * 5.1 * x) * np.clip((x - 0.35) / 0.5, 0, 1); ph = 2 * np.pi * np.cumsum(f * (1 + vib)) / SR; y = np.zeros_like(x)
    for k, a in ((1, 1), (2, 0.06), (3, 0.42), (4, 0.05), (5, 0.17), (7, 0.07), (9, 0.03)): y += a * np.sin(ph * k)
    y += band(rng.standard_normal(len(x)), 800, 3000) * 0.012; return y * np.minimum(1, x / 0.05) * np.clip((dur + 0.12 - x) / 0.14, 0, 1) * 0.55 * vel
def pizz(m, vel=1.0):
    x = t(0.9); f = hz(m); y = np.zeros_like(x)
    for k in range(1, 8): y += np.sin(2 * np.pi * f * k * x + k * 0.7) / k ** 1.3 * np.exp(-x * (5.5 + 3.2 * k))
    return y * np.minimum(1, x / 0.003) * vel
def horn(m, dur, vel=1.0):
    x = t(dur + 0.4); f = hz(m); ph = 2 * np.pi * f * x; bright = 0.45 + 0.5 * np.minimum(1, x / 0.35); y = np.zeros_like(x)
    for k in range(1, 9): y += np.sin(ph * k + k) / k * bright ** k
    return y * np.minimum(1, x / 0.12) * np.clip((dur + 0.35 - x) / 0.35, 0, 1) * 0.55 * vel
def drum(kind, vel=1.0):
    if kind == 'bass': x = t(0.9); return np.sin(2 * np.pi * (46 * x + 3.0 * (1 - np.exp(-x * 28)))) * np.exp(-x * 5.5) * vel
    x = t(0.22); return (band(noise(0.22), 900, 6500) * 0.5 + np.sin(2 * np.pi * 185 * x) * 0.35 * np.exp(-x * 30)) * np.exp(-x * 24) * vel

class Track:
    def __init__(s, sec): s.dry = np.zeros((int(sec * SR) + 4 * SR, 2)); s.wet = np.zeros_like(s.dry)
    def add(s, y, at, pan=0.0, vol=1.0, rev=0.35):
        i = int(at * SR); n = min(len(y), len(s.dry) - i)
        if n <= 0: return
        lr = np.stack([y[:n] * np.sqrt((1 - pan) / 2), y[:n] * np.sqrt((1 + pan) / 2)], 1) * vol; s.dry[i:i + n] += lr; s.wet[i:i + n] += lr * rev
    def mix(s, size=2.4):
        n = int(size * SR); out = s.dry.copy(); L = len(out) + n
        for c in (0, 1):
            ir = band(rng.standard_normal(n), 180, 4200) * np.exp(-np.arange(n) / SR * 6.9 / size); ir[:int(0.012 * SR)] = 0; ir /= np.sqrt((ir ** 2).sum()); out[:, c] += np.fft.irfft(np.fft.rfft(s.wet[:, c], L) * np.fft.rfft(ir, L), L)[:len(out)]
        k = int(2.5 * SR); out[-k:] *= np.linspace(1, 0, k)[:, None] ** 1.5; return out

# ------------------------------------------------------------------ music (original themes)
def atlas():
    """Quiet theme of the menu and of peace: piano arpeggios, strings and a slow clarinet line in D dorian."""
    b = 60 / 66; bars = 32; T = Track(bars * 4 * b + 3); H = [(38, 62, 65, 69), (34, 62, 65, 70), (41, 60, 65, 69), (36, 60, 64, 67), (43, 62, 67, 70), (38, 62, 65, 69), (45, 61, 64, 69), (38, 62, 66, 69)]
    mel = {8: [(74, 0, 2), (72, 2, 1), (69, 3, 1)], 9: [(70, 0, 3), (69, 3, 1)], 10: [(67, 0, 1.5), (69, 1.5, .5), (72, 2, 2)], 11: [(64, 0, 4)], 12: [(70, 0, 2), (74, 2, 1), (72, 3, 1)], 13: [(69, 0, 3), (65, 3, 1)], 14: [(64, 0, 1.5), (65, 1.5, .5), (67, 2, 1), (61, 3, 1)], 15: [(62, 0, 4)],
           20: [(77, 0, 2), (74, 2, 2)], 21: [(72, 0, 1), (74, 1, 1), (69, 2, 2)], 22: [(70, 0, 2), (67, 2, 1), (64, 3, 1)], 23: [(66, 0, 4)], 24: [(74, 0, 2), (72, 2, 1), (69, 3, 1)], 25: [(70, 0, 3), (67, 3, 1)], 26: [(65, 0, 2), (69, 2, 2)], 27: [(67, 0, 4)], 28: [(70, 0, 2), (69, 2, 2)], 29: [(65, 0, 4)], 30: [(64, 0, 2), (61, 2, 2)], 31: [(62, 0, 4)]}
    for i in range(bars):
        at = i * 4 * b; c = H[i % 8]; T.add(piano(c[0], 3.8 * b, 0.75), at, -0.25, 0.5); order = [1, 2, 3, 2, 1, 2, 3, 2] if i % 2 == 0 else [1, 3, 2, 3, 1, 3, 2, 3]
        if i < bars - 1:
            for k, n in enumerate(order): T.add(piano(c[n] + (12 if 16 <= i < 24 and k % 4 == 2 else 0), 0.9 * b, 0.42 + 0.12 * (k == 0) + 0.04 * rng.random()), at + (k * 0.5 + 0.012 * rng.random()) * b, 0.2, 0.42)
        else: [T.add(piano(n, 4 * b, 0.4), at + j * 0.09, 0.1, 0.4) for j, n in enumerate(c[1:])]
        if i >= 4: [T.add(strings(n - (12 if j else 0), 4 * b, 0.5 + 0.02 * (i % 16)), at, (-0.5, 0, 0.5)[j], 0.19, 0.6) for j, n in enumerate(c[1:])]
        for n, s, d in mel.get(i, []): T.add((clarinet if i < 16 else strings)(n, d * b * 0.96, 0.9), at + s * b, 0.12, 0.26 if i < 16 else 0.34, 0.55)
    return T.mix(2.8)
def cabinet():
    """Work of a government: a restrained waltz of the interwar years for pizzicato, piano and clarinet in A minor."""
    b = 60 / 112; bars = 64; T = Track(bars * 3 * b + 2); H = [(45, 60, 64), (45, 60, 64), (50, 62, 65), (50, 62, 65), (40, 59, 62), (40, 56, 62), (45, 60, 64), (45, 60, 64), (41, 60, 65), (41, 60, 65), (43, 59, 65), (43, 59, 62), (48, 60, 64), (47, 59, 65), (40, 56, 62), (45, 57, 60)]
    A = [(0, 76, 2), (2, 74, 1), (3, 72, 3), (6, 74, 2), (8, 77, 1), (9, 74, 3), (12, 71, 2), (14, 74, 1), (15, 71, 1), (16, 68, 2), (18, 69, 6), (24, 72, 2), (26, 69, 1), (27, 65, 3), (30, 74, 2), (32, 71, 1), (33, 67, 3), (36, 76, 2), (38, 79, 1), (39, 77, 2), (41, 74, 1), (42, 71, 1), (43, 68, 1), (44, 71, 1), (45, 69, 3)]
    for i in range(bars):
        at = i * 3 * b; c = H[i % 16]; quiet = 32 <= i < 48; T.add(pizz(c[0], 0.9), at, -0.3, 0.6, 0.25)
        for k in (1, 2):
            for n in c[1:]: T.add(pizz(n, 0.42) if not quiet else piano(n, 0.35, 0.3), at + k * b, 0.35, 0.36, 0.25)
        if quiet: [T.add(strings(n, 3 * b, 0.6), at, p, 0.17, 0.6) for n, p in zip((c[0] + 12, *c[1:]), (-0.5, 0.1, 0.5))]
    for s0 in (16, 48):
        for s, n, d in A: T.add(clarinet(n, d * b * 0.92, 0.85), (s0 * 3 + s) * b, 0.1, 0.32, 0.4)
    for s, n, d in A: T.add(piano(n - 12, d * b, 0.6), (32 * 3 + s) * b, 0.0, 0.4, 0.4)
    for s, n, d in A[13:]: T.add(strings(n - 12, d * b, 0.7), (48 * 3 + s) * b, -0.2, 0.2, 0.6)
    return T.mix(1.8)
def front():
    """Time of war: a low ostinato, distant drums and horns in C minor."""
    b = 60 / 84; bars = 40; T = Track(bars * 4 * b + 3); H = [36, 36, 32, 31, 36, 34, 32, 31]; tri = {36: (60, 63, 67), 34: (58, 62, 65), 32: (56, 60, 63), 31: (55, 59, 62)}
    line = [(67, 0, 3), (68, 3, 1), (67, 4, 2), (63, 6, 2), (60, 8, 3), (62, 11, 1), (59, 12, 4), (67, 16, 3), (72, 19, 1), (70, 20, 2), (65, 22, 2), (63, 24, 2), (60, 26, 2), (62, 28, 4)]
    for i in range(bars):
        at = i * 4 * b; r = H[i % 8]; loud = min(1, 0.45 + i / 28) if i < 34 else max(0.35, 1 - (i - 33) * 0.12)
        for k in range(8): T.add(pizz(r + (12 if k in (3, 6) else 0), 0.7) + 0.5 * np.pad(strings(r + (12 if k in (3, 6) else 0), 0.28 * b, 0.6), (0, SR))[:int(0.9 * SR)], at + k * 0.5 * b, -0.25, 0.5 * loud, 0.3)
        if i >= 4: [T.add(strings(n - 12, 4 * b, 0.6), at, p, 0.2 * loud, 0.6) for n, p in zip(tri[r], (-0.5, 0, 0.5))]
        if i >= 8: T.add(drum('bass'), at, 0, 0.75 * loud, 0.5); T.add(drum('bass', 0.6), at + 2.5 * b, 0, 0.6 * loud, 0.5)
        if i >= 8 and i % 4 == 3: [T.add(drum('snare', 0.3 + 0.05 * k), at + (2 + k * 0.25) * b, 0.15, 0.3 * loud, 0.6) for k in range(8)]
        elif i >= 16: [T.add(drum('snare', v), at + p * b, 0.15, 0.28 * loud, 0.6) for p, v in ((1, .6), (1.75, .3), (2, .5), (3, .7))]
    for s0, f, v in ((8, horn, 0.24), (16, strings, 0.42), (24, horn, 0.3)):
        for n, s, d in line: T.add(f(n - (12 if f is horn else 0), d * b * 0.95, 0.9), (s0 * 4 + s) * b, -0.1, v, 0.6)
    return T.mix(3.0)

# ------------------------------------------------------------------ interface sounds
def effects():
    x = t(0.06); save('sounds/click.wav', band(noise(0.06), 1500, 6000) * np.exp(-x * 160) + 0.4 * np.sin(2 * np.pi * 1400 * x) * np.exp(-x * 120), 0.35)
    x = t(0.12); save('sounds/select.wav', np.sin(2 * np.pi * 620 * x) * np.exp(-x * 45) + 0.5 * band(noise(0.12), 900, 4000) * np.exp(-x * 90), 0.35)
    x = t(0.35); pencil = sum(np.where((x > a) & (x < a + 0.09), 1, 0) * np.sin(np.pi * np.clip((x - a) / 0.09, 0, 1)) for a in (0.0, 0.11, 0.22)); save('sounds/order.wav', band(noise(0.35), 2200, 7500) * pencil, 0.4)
    x = t(0.3); save('sounds/deny.wav', (np.sin(2 * np.pi * 165 * x) + 0.4 * np.sin(2 * np.pi * 330 * x)) * (np.exp(-x * 26) + np.where(x > 0.13, np.exp(-(x - 0.13) * 26), 0)), 0.5)
    def bell(f, d, dec): x = t(d); return sum(a * np.sin(2 * np.pi * f * k * x) * np.exp(-x * dec * (0.7 + 0.5 * k)) for k, a in ((1, 1), (2.01, .5), (2.76, .35), (4.1, .18), (5.4, .1)))
    def seq(parts, d):
        y = np.zeros(int(d * SR))
        for at, p in parts: i = int(at * SR); n = min(len(p), len(y) - i); y[i:i + n] += p[:n]
        return y
    save('sounds/alert.wav', seq([(0, bell(880, .7, 6)), (.16, bell(1174.7, .7, 6))], 0.9), 0.5); save('sounds/critical.wav', seq([(k * .19, bell(740, .5, 8)) for k in range(4)], 1.2), 0.65)
    save('sounds/diplomacy.wav', seq([(0, piano(62, .5, .7)), (.13, piano(66, .5, .7)), (.26, piano(69, .8, .8))], 1.8), 0.5); save('sounds/event.wav', seq([(0, piano(50, 1, .8)), (0, piano(57, 1, .6)), (.04, piano(65, 1, .5))], 2.2), 0.5)
    save('sounds/research.wav', seq([(k * .09, bell(f, .5, 7)) for k, f in enumerate((784, 988, 1175, 1568))], 1.0), 0.42); hammer = lambda: seq([(0, bell(1900, .16, 30) * .5), (0, band(noise(.16), 500, 3000) * np.exp(-t(.16) * 60))], .2); save('sounds/build.wav', seq([(0, hammer()), (.2, hammer() * .8), (.4, hammer())], 0.65), 0.5)
    x = t(0.38); save('sounds/page.wav', band(noise(0.38), 700, 5200) * np.sin(np.pi * np.clip(x / 0.38, 0, 1)) ** 2 * (0.6 + 0.4 * np.sin(2 * np.pi * 17 * x)), 0.3); save('sounds/success.wav', seq([(0, piano(60, .5, .7)), (.14, piano(64, .5, .7)), (.28, piano(67, .5, .7)), (.42, piano(72, 1.2, .9))], 2.6), 0.55)

def ambience():
    """Twelve second loops. Filtering is circular, so the end meets the beginning."""
    D = 12; x = t(D); w = lambda k, p=0: np.sin(2 * np.pi * k * x / D + p)
    def put(y, s, at):
        i = int(at * SR) % len(y); idx = (i + np.arange(len(s))) % len(y); y[idx] += s
    save('sounds/amb_wind.wav', band(noise(D), 160, 620) * (0.6 + 0.25 * w(2) + 0.15 * w(5, 1)) + 0.3 * band(noise(D), 900, 1500) * (0.4 + 0.4 * w(3, 2)), 0.4)
    rain = band(noise(D), 1200, 9000) * 0.5
    for _ in range(900): k = t(0.02); put(rain, np.sin(2 * np.pi * rng.uniform(1800, 5200) * k) * np.exp(-k * 300) * rng.uniform(.3, 1.4), rng.uniform(0, D))
    save('sounds/amb_rain.wav', rain, 0.4); sea = band(noise(D), 90, 900); save('sounds/amb_sea.wav', sea * (0.35 + 0.65 * np.clip(0.5 + 0.5 * w(2), 0, 1) ** 2) + 0.35 * band(noise(D), 1200, 5000) * np.clip(0.5 + 0.5 * w(2, -0.7), 0, 1) ** 4, 0.45)
    rail = band(noise(D), 60, 300) * 0.35
    for k in range(24):
        for off, v in ((0, 1), (.13, .8)): n = t(0.12); put(rail, (band(noise(.12), 150, 1800) * 1.2 + np.sin(2 * np.pi * 95 * n)) * np.exp(-n * 42) * v, k * .5 + off)
    save('sounds/amb_rail.wav', rail, 0.45); battle = band(noise(D), 30, 110) * 0.12
    for _ in range(26): L = rng.uniform(.6, 1.6); n = t(L); put(battle, band(rng.standard_normal(len(n)), 28, rng.uniform(90, 260)) * np.exp(-n * rng.uniform(3, 7)) * np.minimum(1, n / .02) * rng.uniform(.5, 2), rng.uniform(0, D))
    save('sounds/amb_battle.wav', battle, 0.6); har = band(noise(D), 80, 500) * 0.3 * (0.6 + 0.4 * w(3)); n = t(1.8); put(har, sum(np.sin(2 * np.pi * f * n) for f in (110, 138.6, 165)) * np.sin(np.pi * np.clip(n / 1.8, 0, 1)) ** .5 * 0.12, 4)
    for _ in range(9): k = t(0.35); put(har, np.sin(2 * np.pi * rng.uniform(500, 1300) * k) * np.exp(-k * 16) * 0.25, rng.uniform(0, D))
    save('sounds/amb_harbour.wav', har, 0.4); pl = sum(np.sin(2 * np.pi * k * round(f * D) / D * x + p) / k for f, p in ((88, 0), (90.5, 1), (93, 2)) for k in range(1, 7)); save('sounds/amb_planes.wav', pl * (0.7 + 0.3 * w(1)) + 0.4 * band(noise(D), 100, 700), 0.4)

if __name__ == '__main__':
    effects(); ambience()
    for f in (atlas, cabinet, front): save(f'music/{f.__name__}.wav', f(), 0.85)
    for d in ('sounds', 'music'):
        for f in sorted(os.listdir(os.path.join(ROOT, d))):
            if f.endswith('.wav'):
                with wave.open(os.path.join(ROOT, d, f)) as w: a = np.frombuffer(w.readframes(w.getnframes()), '<i2') / 32767; print(f'{d}/{f:20} {w.getnframes() / SR:6.1f} s  špička {np.abs(a).max():.2f}  RMS {np.sqrt((a ** 2).mean()):.3f}')
