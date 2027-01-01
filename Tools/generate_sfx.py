"""Synthesises every placeholder sound of Splash Clash. Original, no samples. Usage: python Tools/generate_sfx.py [--m002 or --m003 for that set only]
Replace any Resources/Audio/Sfx/<Name>_<n>.wav by hand (for example with ElevenLabs output); the game picks files by name."""
import os, sys, wave
import numpy as np
SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "SplashClash", "Resources", "Audio", "Sfx")
rng = np.random.default_rng(79)

def t(d): return np.arange(int(d * SR)) / SR
def noise(d): return rng.standard_normal(int(d * SR))
def band(x, lo, hi, soft=0.35):
    f = np.fft.rfftfreq(len(x), 1 / SR); X = np.fft.rfft(x); f = np.maximum(f, 1)
    g = 1 / (1 + (lo / f) ** (2 / soft)) / (1 + (f / hi) ** (2 / soft))
    return np.fft.irfft(X * g, len(x))
def env(d, a, k): x = t(d); return np.minimum(1, x / max(a, 1e-4)) * np.exp(-np.maximum(0, x - a) * k)
def sweep(d, f0, f1, curve=1.0):
    x = np.linspace(0, 1, int(d * SR)) ** curve; f = f0 * (f1 / f0) ** x
    return np.sin(2 * np.pi * np.cumsum(f) / SR)
def norm(x, p=0.85): return x / (np.max(np.abs(x)) + 1e-9) * p
def mix(*parts):
    n = max(int(o * SR) + len(x) for o, x in parts); y = np.zeros(n)
    for o, x in parts: i = int(o * SR); y[i:i + len(x)] += x
    return y
def drops(d, n, lo, hi, late=1.0, vol=0.3):
    """Falling droplets: short rising sine blips."""
    y = np.zeros(int(d * SR))
    for _ in range(n):
        L = rng.uniform(0.018, 0.05); f = rng.uniform(lo, hi); b = sweep(L, f, f * rng.uniform(1.3, 2.1)) * env(L, 0.002, 70) * rng.uniform(0.2, 1) * vol
        i = int((d - L) * rng.uniform(0, 1) ** late * SR); y[i:i + len(b)] += b
    return y
def save(name, k, x, peak=0.85):
    x = norm(x, peak); n = min(len(x), int(0.006 * SR)); x[-n:] *= np.linspace(1, 0, n)
    with wave.open(os.path.join(OUT, f"{name}_{k}.wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype("<i2").tobytes())

def pop(f, d=0.05): return band(noise(d), f, f * 5) * env(d, 0.0006, 90)
def splash(d, lo, hi, a, k): return band(noise(d), lo, hi) * env(d, a, k)
def thump(d, f0, f1, k): return sweep(d, f0, f1, 0.5) * env(d, 0.002, k)

def burst(size):
    j = rng.uniform(0.93, 1.07)
    if size == 0:   # crisp snap
        return mix((0, pop(2600 * j) * 1.2), (0.004, splash(0.16, 1800, 9000, 0.002, 32) * 0.7), (0.02, drops(0.2, 6, 1500, 3200)))
    if size == 1:   # classic water balloon
        return mix((0, pop(1300 * j) * 1.2), (0, thump(0.12, 260 * j, 110, 28) * 0.6), (0.006, splash(0.34, 700, 6500, 0.006, 13)), (0.06, drops(0.45, 16, 900, 2600, 1.3)))
    if size == 2:   # fat slap with body
        return mix((0, pop(800 * j) * 1.1), (0, thump(0.26, 170 * j, 58, 13) * 1.25), (0.008, splash(0.6, 350, 5000, 0.014, 7.5) * 1.1), (0.12, drops(0.75, 34, 600, 2100, 1.2)))
    # XXL: boom, wave, then rain
    return mix((0, pop(500 * j) * 1.2), (0, thump(0.55, 120 * j, 32, 6.5) * 2.0), (0.01, splash(1.15, 160, 3800, 0.035, 4.2) * 1.4), (0.16, splash(0.9, 1200, 8000, 0.16, 4) * 0.45), (0.45, drops(1.15, 90, 500, 2300, 0.9, 0.35)))

def whoosh(d, lo, hi): x = t(d) / d; return band(noise(d), lo, hi) * np.sin(np.pi * x) ** 2
def boing(f, d=0.5, wob=9):
    x = t(d); fr = f * (1 + 0.45 * np.exp(-x * 7) * np.sin(2 * np.pi * wob * x)) * (1 + 0.5 * x / d)
    p = 2 * np.pi * np.cumsum(fr) / SR
    return (np.sin(p) + 0.35 * np.sin(2 * p) + 0.15 * np.sin(3 * p)) * env(d, 0.004, 6)
def slide(f0, f1, d, vib=0): x = t(d); v = 1 + vib * np.sin(2 * np.pi * 11 * x); p = 2 * np.pi * np.cumsum(f0 * (f1 / f0) ** (x / d) * v) / SR; return (np.sin(p) + 0.12 * np.sin(3 * p)) * np.minimum(1, x / 0.012) * np.minimum(1, (d - x) / 0.04)
def bell(f, d=0.5, k=8): x = t(d); return (np.sin(2 * np.pi * f * x) + 0.4 * np.sin(2 * np.pi * f * 2.76 * x) * np.exp(-x * 9) + 0.25 * np.sin(2 * np.pi * f * 2 * x)) * env(d, 0.002, k)
def marimba(f, d=0.35): x = t(d); return (np.sin(2 * np.pi * f * x) + 0.3 * np.sin(2 * np.pi * f * 4 * x) * np.exp(-x * 30)) * env(d, 0.002, 11)
def yelp(f):
    d = 0.24; x = t(d); fr = f * (1 + 0.9 * np.sin(np.pi * np.minimum(1, x / d * 1.15)) ** 1.4) * (1 + 0.03 * np.sin(2 * np.pi * 26 * x)); p = 2 * np.pi * np.cumsum(fr) / SR
    saw = sum(np.sin(p * h) / h for h in range(1, 9))
    return (band(saw, 500, 1100) + 0.7 * band(saw, 1700, 2600)) * np.sin(np.pi * x / d) ** 0.6

def main():
    os.makedirs(OUT, exist_ok=True)
    N = lambda n, k, f, p=0.85: [save(n, i, f(), p) for i in range(k)]
    N("Spray", 4, lambda: band(noise(0.17), 900, 6500) * np.sin(np.pi * t(0.17) / 0.17) ** 1.2 + 0.25 * drops(0.17, 5, 900, 2200), 0.5)
    N("WideBurst", 2, lambda: mix((0, splash(0.42, 500, 7000, 0.02, 9)), (0, thump(0.14, 220, 90, 22) * 0.6), (0.1, drops(0.35, 14, 900, 2500))))
    N("Cannon", 3, lambda: mix((0, thump(0.24, 210, 62, 15) * 1.6), (0, pop(600)), (0.01, splash(0.3, 300, 3600, 0.01, 13) * 0.8)))
    N("SlugHit", 3, lambda: mix((0, thump(0.16, 180, 80, 20)), (0, splash(0.36, 400, 5200, 0.006, 12)), (0.06, drops(0.3, 10, 800, 2200))))
    N("PressureBlast", 2, lambda: mix((0, thump(0.42, 150, 38, 8) * 1.7), (0, whoosh(0.5, 200, 5000) * 1.5), (0.08, drops(0.5, 24, 700, 2400))))
    N("Patter", 5, lambda: mix((0, splash(0.07, 1300, 7000, 0.002, 55)), (0.005, drops(0.09, 3, 1000, 2600))), 0.5)
    N("HitBody", 3, lambda: mix((0, thump(0.11, 320, 130, 30)), (0, splash(0.2, 700, 6000, 0.002, 24))))
    N("Bonk", 3, lambda: mix((0, marimba(rng.uniform(380, 460), 0.25) * 1.3), (0, thump(0.1, 500, 200, 32)), (0.01, splash(0.18, 1200, 7000, 0.002, 28) * 0.5)))
    N("Throw", 3, lambda: whoosh(0.24, 350, 2600), 0.6)
    N("ChargeFull", 1, lambda: mix((0, bell(1320, 0.2, 18)), (0.05, bell(1760, 0.25, 16))), 0.5)
    for i, n in enumerate(["BurstSmall", "BurstMedium", "BurstLarge", "BurstXXL"]): N(n, 4 if i < 2 else 3, lambda: burst(i), [0.6, 0.72, 0.85, 0.95][i])
    N("Boing", 4, lambda: mix((0, boing(rng.uniform(150, 230), 0.55, rng.uniform(7, 12))), (0.02, splash(0.2, 800, 5000, 0.004, 20) * 0.3)))
    N("Trip", 3, lambda: mix((0, slide(rng.uniform(900, 1100), 330, 0.38, 0.03)), (0.36, thump(0.14, 240, 80, 22) * 1.2)))
    N("Yelp", 5, lambda: yelp(rng.uniform(300, 430)), 0.7)
    N("Soaked", 2, lambda: mix((0, burst(2)), (0.1, slide(760, 190, 0.6, 0.05) * 0.7), (0.45, drops(0.5, 26, 400, 1500))))
    N("BubblePop", 2, lambda: mix((0, sweep(0.07, 420, 1500) * env(0.07, 0.003, 30)), (0.07, pop(1900))))
    N("Respawn", 1, lambda: mix(*[(i * 0.07, marimba(f)) for i, f in enumerate([523, 659, 784, 1047])]), 0.6)
    N("Refill", 4, lambda: mix(*[(i * 0.035, sweep(0.07, f, f * 1.7) * env(0.07, 0.006, 32)) for i, f in enumerate(rng.uniform(380, 760, 5))]), 0.5)
    N("Empty", 2, lambda: mix((0, sweep(0.06, 260, 170) * env(0.06, 0.002, 40)), (0.07, band(noise(0.1), 1500, 5000) * env(0.1, 0.01, 40) * 0.5)), 0.5)
    N("Select", 1, lambda: sweep(0.07, 620, 900) * env(0.07, 0.003, 35), 0.5)
    N("Step", 4, lambda: band(noise(0.07), 180, 1400) * env(0.07, 0.003, 60), 0.5)
    N("StepWet", 4, lambda: mix((0, splash(0.1, 700, 5000, 0.004, 40)), (0.02, drops(0.08, 2, 700, 1500))), 0.5)
    N("Jump", 2, lambda: sweep(0.16, 260, 560) * env(0.16, 0.01, 14), 0.5)
    N("Land", 2, lambda: mix((0, thump(0.1, 170, 70, 30)), (0, band(noise(0.08), 300, 2200) * env(0.08, 0.002, 45) * 0.6)), 0.6)
    N("Ability", 1, lambda: mix(*[(i * 0.05, bell(f, 0.35, 11)) for i, f in enumerate([587, 740, 880, 1175])], (0, whoosh(0.45, 800, 6000) * 0.7)))
    N("Inflate", 1, lambda: mix((0, whoosh(0.5, 500, 3500)), (0.05, slide(120, 420, 0.42, 0.02) * 0.6), (0.45, boing(230, 0.3, 14) * 0.6)))
    N("Deflate", 1, lambda: mix((0, slide(620, 110, 0.65, 0.09) * 0.8), (0, band(noise(0.65), 900, 5000) * env(0.65, 0.02, 4) * 0.4)))
    N("Sprinkler", 1, lambda: mix(*[(i * 0.09, splash(0.08, 1500, 8000, 0.003, 45)) for i in range(7)], (0, bell(880, 0.6, 6) * 0.6), (0.12, bell(1175, 0.6, 6) * 0.6)))
    N("Barrel", 2, lambda: mix((0, burst(3)), (0, marimba(150, 0.3) * 1.2)), 0.95)
    N("Ready", 1, lambda: mix((0, bell(784, 0.3, 11)), (0.09, bell(1175, 0.4, 10))), 0.5)
    N("Countdown", 1, lambda: mix((0, marimba(523, 0.4)), (0, bell(523, 0.4, 10) * 0.4)), 0.7)
    N("Go", 1, lambda: mix((0, marimba(1047, 0.5)), (0, bell(784, 0.6, 6) * 0.6), (0, bell(1047, 0.7, 5) * 0.6), (0, whoosh(0.4, 900, 7000) * 0.5)), 0.8)
    N("FinalTick", 1, lambda: mix((0, marimba(880, 0.2)), (0, pop(2500, 0.03) * 0.3)), 0.6)
    N("Whistle", 1, lambda: mix(*[(o, np.sin(2 * np.pi * np.cumsum(2350 + 130 * np.sign(np.sin(2 * np.pi * 24 * t(d)))) / SR) * np.minimum(1, t(d) / 0.01) * np.minimum(1, (d - t(d)) / 0.05)) for o, d in [(0, 0.22), (0.3, 0.75)]]), 0.5)
    N("Victory", 1, lambda: mix(*[(o, marimba(f, 0.6) + 0.5 * bell(f, 0.6, 5)) for o, f in [(0, 523), (0.13, 659), (0.26, 784), (0.42, 1047), (0.42, 784), (0.68, 988), (0.84, 1047), (0.84, 1319), (0.84, 784)]]), 0.8)
    N("Defeat", 1, lambda: mix((0, slide(392, 370, 0.3)), (0.32, slide(349, 330, 0.3)), (0.64, slide(311, 200, 0.95, 0.04))), 0.6)
    N("Click", 1, lambda: mix((0, sweep(0.05, 700, 1000) * env(0.05, 0.002, 50)), (0.01, drops(0.06, 1, 1500, 1800))), 0.5)
    N("Hover", 1, lambda: sweep(0.03, 900, 1050) * env(0.03, 0.003, 80), 0.25)
    N("Headshot", 1, lambda: mix((0, bell(1568, 0.5, 8)), (0.06, bell(2093, 0.6, 7)), (0, marimba(784, 0.3))), 0.6)
    N("Ragdoll", 1, lambda: mix((0, slide(420, 1250, 0.2)), (0.2, bell(1318, 0.45, 9)), (0.27, bell(1760, 0.5, 8))), 0.5)
    N("HitMarker", 1, lambda: sweep(0.045, 1500, 1100) * env(0.045, 0.001, 70), 0.45)
    # Quiet summer air with a few synthetic birds; loops.
    d = 14; y = band(noise(d), 200, 1100) * 0.05 * (1 + 0.4 * np.sin(2 * np.pi * t(d) / d * 2))
    for _ in range(11):
        f = rng.uniform(2600, 4300); o = rng.uniform(0.5, d - 1.2)
        for i in range(rng.integers(2, 5)): b = sweep(0.08, f, f * rng.uniform(0.75, 1.3)) * np.sin(np.pi * t(0.08) / 0.08) * 0.05; k = int((o + i * 0.13) * SR); y[k:k + len(b)] += b
    n = SR // 2; y[:n] = y[:n] * np.linspace(0, 1, n) + y[-n:] * np.linspace(1, 0, n); y = y[:-n]
    save("Ambience", 0, np.concatenate([y, np.zeros(1)]), 0.3)
def loop(y):
    """Cross-fades the end into the start, so ambience repeats without a seam."""
    n = SR // 2; y[:n] = y[:n] * np.linspace(0, 1, n) + y[-n:] * np.linspace(1, 0, n); return y[:-n]
def chirps(y, d, count, lo, hi, vol, notes=(2, 5)):
    for _ in range(count):
        f = rng.uniform(lo, hi); o = rng.uniform(0.5, d - 1.4)
        for i in range(rng.integers(*notes)): b = sweep(0.08, f, f * rng.uniform(0.75, 1.3)) * np.sin(np.pi * t(0.08) / 0.08) * vol; k = int((o + i * 0.13) * SR); y[k:k + len(b)] += b
    return y

def soakdown():
    """M002 set. Own random stream: adding sounds here never changes the older files."""
    global rng
    rng = np.random.default_rng(204)
    N = lambda n, k, f, p=0.85: [save(n, i, f(), p) for i in range(k)]
    # Every water gun has its own voice: squeak, chatter, hose, whip, bucket.
    N("GunPistol", 4, lambda: mix((0, sweep(0.05, rng.uniform(900, 1100), 1900) * env(0.05, 0.003, 45) * 0.35), (0.004, splash(0.11, 1800, 8000, 0.006, 30))), 0.5)
    N("GunRapid", 5, lambda: mix((0, thump(0.045, rng.uniform(330, 390), 190, 60) * 0.8), (0, splash(0.075, 1200, 6500, 0.003, 42))), 0.45)
    N("GunRifle", 5, lambda: mix((0, band(noise(0.19), 500, 4200) * np.sin(np.pi * t(0.19) / 0.19) ** 1.1), (0, thump(0.07, 170, 110, 28) * 0.4), (0.03, drops(0.14, 4, 600, 1500))), 0.45)
    N("GunLong", 3, lambda: mix((0, pop(1500, 0.04)), (0, sweep(0.3, 2600, 480, 0.6) * env(0.3, 0.002, 14) * 0.35), (0, splash(0.42, 900, 9000, 0.004, 11)), (0, thump(0.16, 230, 70, 20))), 0.85)
    N("GunDrench", 3, lambda: mix((0, thump(0.3, 150, 48, 11) * 1.7), (0, splash(0.5, 220, 3600, 0.022, 8) * 1.3), (0.1, drops(0.5, 26, 400, 1700))), 0.95)
    N("PumpUp", 2, lambda: mix(*[(i * 0.15, mix((0, whoosh(0.13, 500 + 180 * i, 2400 + 500 * i)), (0.09, thump(0.04, 300 + 60 * i, 200, 60) * 0.6))) for i in range(5)]), 0.5)
    N("Reload", 2, lambda: mix((0, thump(0.05, 420, 260, 60)), *[(0.1 + i * 0.17, mix((0, whoosh(0.12, 400, 2600) * 0.9), (0.08, sweep(0.07, 420 + 90 * i, 760 + 120 * i) * env(0.07, 0.006, 32) * 0.7))) for i in range(3)]), 0.55)
    N("ReloadDone", 1, lambda: mix((0, thump(0.05, 520, 320, 55)), (0.05, marimba(880, 0.2) * 0.6)), 0.5)
    N("Swap", 3, lambda: mix((0, whoosh(0.16, 300, 2200)), (0.11, thump(0.05, rng.uniform(380, 460), 260, 60) * 0.8)), 0.5)
    # Water on people: tick, slosh, slap, crash.
    N("StreamHit", 6, lambda: mix((0, thump(0.04, rng.uniform(420, 560), 260, 70) * 0.6), (0, splash(0.085, 1000, 7500, 0.0015, 44)), (0.02, drops(0.09, 3, 1200, 2800))), 0.6)
    N("SplashHit", 4, lambda: mix((0, splash(0.3, 500, 4200, 0.03, 13)), (0.05, drops(0.3, 14, 800, 2400))), 0.6)
    N("DirectHit", 4, lambda: mix((0, pop(rng.uniform(1000, 1300), 0.05) * 1.3), (0, thump(0.16, 260, 88, 19) * 1.4), (0.004, splash(0.32, 600, 6500, 0.003, 14)), (0.07, drops(0.3, 14, 900, 2500))), 0.85)
    N("PowerHit", 3, lambda: mix((0, pop(700, 0.06) * 1.3), (0, thump(0.5, 175, 36, 7) * 2.1), (0, marimba(rng.uniform(150, 175), 0.3) * 0.7), (0.008, splash(0.85, 260, 5200, 0.012, 5.5) * 1.5), (0.2, drops(0.85, 55, 500, 2300))), 0.97)
    N("MarkDirect", 1, lambda: mix((0, marimba(1175, 0.16)), (0, pop(3000, 0.02) * 0.2)), 0.5)
    N("MarkPower", 1, lambda: mix((0, marimba(880, 0.3)), (0.045, marimba(1319, 0.35)), (0.045, bell(1760, 0.4, 9) * 0.5)), 0.6)
    N("Cloth", 5, lambda: band(noise(0.13), 700, 4200) * np.sin(np.pi * t(0.13) / 0.13) ** 2 * (1 + 0.6 * np.sin(2 * np.pi * rng.uniform(28, 44) * t(0.13))), 0.4)
    N("ShakeOff", 2, lambda: mix(*[(i * 0.07, mix((0, splash(0.09, 900, 6000, 0.012, 30)), (0.01, drops(0.1, 5, 1200, 3000)))) for i in range(7)]), 0.6)
    N("Drop", 5, lambda: sweep(0.07, rng.uniform(700, 1300), rng.uniform(1500, 2600)) * env(0.07, 0.003, 50), 0.4)
    N("Cheer", 4, lambda: mix((0, yelp(rng.uniform(330, 470))), (0.17, yelp(rng.uniform(430, 560)))), 0.6)
    N("ZoneMove", 1, lambda: mix(*[(i * 0.09, bell(f, 0.5, 8)) for i, f in enumerate([659, 880, 1109, 1319])], (0, whoosh(0.6, 500, 6000))), 0.6)
    N("ZoneGain", 1, lambda: mix((0, marimba(659, 0.3)), (0.08, marimba(988, 0.4)), (0, whoosh(0.35, 700, 5000) * 0.5)), 0.6)
    N("Score", 1, lambda: mix((0, marimba(784, 0.2)), (0.06, marimba(1175, 0.3))), 0.5)
    # Park: wide breeze, more birds, distant children's swing squeak.
    d = 16; x = t(d); y = band(noise(d), 150, 800) * 0.055 * (1 + 0.6 * np.sin(2 * np.pi * x / d * 3)); y = chirps(y, d, 20, 2900, 5200, 0.045, (2, 7))
    for o in np.arange(1.0, d - 1.5, 2.7): b = slide(1250, 1420, 0.3, 0.02) * 0.012; k = int(o * SR); y[k:k + len(b)] += b
    save("Ambience", 1, loop(y), 0.3)
    # Camp: trees, crickets, lake lapping and a slow cuckoo.
    d = 16; x = t(d); y = band(noise(d), 250, 1700) * 0.05 * (1 + 0.5 * np.sin(2 * np.pi * x / d * 2)); y += band(noise(d), 200, 700) * 0.06 * np.maximum(0, np.sin(2 * np.pi * x / d * 5)) ** 3
    y += np.sin(2 * np.pi * 4300 * x) * 0.007 * (np.sin(2 * np.pi * 17 * x) > 0.2) * (np.sin(2 * np.pi * x / d * 8) > -0.3)
    for o in (3.0, 4.4, 10.5, 11.9):
        for dt, f in ((0, 740), (0.33, 587)): b = np.sin(2 * np.pi * f * t(0.26)) * np.sin(np.pi * t(0.26) / 0.26) * 0.03; k = int((o + dt) * SR); y[k:k + len(b)] += b
    save("Ambience", 2, loop(chirps(y, d, 6, 2200, 3400, 0.03)), 0.3)

def waterwar():
    """M003 set: hit confirmation that cuts through the splashing. Own random stream."""
    global rng
    rng = np.random.default_rng(303)
    N = lambda n, k, f, p=0.85: [save(n, i, f(), p) for i in range(k)]
    # Wet tick, hollow wash, wooden knock, bright chord: four sounds that cannot be confused.
    N("MarkStream", 3, lambda: mix((0, sweep(0.055, rng.uniform(1250, 1330), 2100) * env(0.055, 0.0015, 55)), (0, pop(3600, 0.015) * 0.35)), 0.6)
    N("MarkSplash", 2, lambda: mix((0, sweep(0.13, 520, 330) * env(0.13, 0.008, 22)), (0, splash(0.16, 900, 4200, 0.02, 24) * 0.5)), 0.6)
    N("MarkDirect", 1, lambda: mix((0, marimba(1047, 0.2)), (0, pop(2600, 0.03) * 0.5), (0.05, marimba(1568, 0.22) * 0.9)), 0.7)
    N("MarkPower", 1, lambda: mix((0, thump(0.12, 300, 120, 22) * 0.9), (0, marimba(784, 0.35)), (0.05, marimba(1175, 0.35)), (0.1, marimba(1568, 0.45)), (0.1, bell(2349, 0.5, 8) * 0.5)), 0.8)

if __name__ == "__main__":
    only = [a for a in sys.argv[1:] if a.startswith("--m")]
    if not only: main()
    if not only or "--m002" in only: soakdown()
    waterwar()  # last, because it replaces two sounds of the older set
