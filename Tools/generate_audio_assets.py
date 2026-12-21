"""Generate procedural sound assets for Golden Field (no external samples).

Run with numpy installed: python3 Tools/generate_audio_assets.py
Writes 16-bit mono WAV files into Assets/Resources/Audio/ plus guid-only
.meta files matching the repository convention. Existing metas are kept.
"""
from pathlib import Path
import uuid
import wave

import numpy as np

SR = 22050
ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets" / "Resources" / "Audio"
OUT.mkdir(parents=True, exist_ok=True)


def env_exp(n, attack=0.005, decay=0.5):
    t = np.arange(n) / SR
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    d = np.exp(-t / max(decay, 1e-4))
    return a * d


def lowpass(x, k=4):
    kernel = np.ones(k) / k
    return np.convolve(x, kernel, mode="same")


def highpass(x, k=3):
    return x - lowpass(x, k)


def norm(x, peak=0.75):
    m = np.max(np.abs(x))
    return x * (peak / m) if m > 1e-9 else x


def tone(freq, dur, harmonics=((1, 1.0),), decay=None, attack=0.004):
    n = int(SR * dur)
    t = np.arange(n) / SR
    y = np.zeros(n)
    for mult, amp in harmonics:
        y += amp * np.sin(2 * np.pi * freq * mult * t)
    e = env_exp(n, attack=attack, decay=decay if decay is not None else dur * 0.4)
    return y * e


def save(name, x, sr=SR):
    x = norm(np.asarray(x, dtype=np.float64), 0.72)
    data = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    path = OUT / f"{name}.wav"
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(sr)
        w.writeframes(data.tobytes())
    meta = OUT / f"{name}.wav.meta"
    if not meta.exists():
        meta.write_text(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n")
    print(f"Audio/{name}.wav ({len(data) / sr:.2f}s)")


rng = np.random.default_rng(84019)

# --- harvest: dry rustle of cut wheat ---
n = int(SR * 0.18)
noise = rng.standard_normal(n)
rustle = highpass(lowpass(noise, 3), 6) * env_exp(n, 0.004, 0.05)
save("harvest", rustle)

# --- deposit: soft thud into the hopper ---
n = int(SR * 0.24)
thud = np.sin(2 * np.pi * 82 * np.arange(n) / SR) * env_exp(n, 0.002, 0.06)
thud += lowpass(rng.standard_normal(n), 8) * env_exp(n, 0.002, 0.035) * 0.8
save("deposit", thud)

# --- thresh: mechanical rumble ---
n = int(SR * 0.18)
t = np.arange(n) / SR
mech = 0.7 * np.sin(2 * np.pi * 54 * t) + 0.3 * np.sin(2 * np.pi * 317 * t)
mech += 0.5 * lowpass(rng.standard_normal(n), 5)
save("thresh", mech * env_exp(n, 0.003, 0.055))

# --- clean: airy sieve ---
n = int(SR * 0.2)
air = highpass(rng.standard_normal(n), 5) * env_exp(n, 0.01, 0.07)
save("clean", air)

# --- coin: classic two-tone ka-ching ---
save("coin", np.concatenate([
    tone(988, 0.07, ((1, 1.0), (2, 0.35)), decay=0.035),
    tone(1319, 0.24, ((1, 1.0), (2, 0.45), (3, 0.12)), decay=0.09, attack=0.002),
]))

# --- upgrade: rising arpeggio ---
total = int(SR * 0.95)
parts = []
for i, f in enumerate((523.25, 659.25, 783.99, 1046.5)):
    seg = tone(f, 0.2, ((1, 1.0), (2, 0.3)), decay=0.1)
    arr = np.zeros(total)
    off = int(SR * 0.07) * i
    arr[off:off + len(seg)] += seg[: total - off]
    parts.append(arr)
save("upgrade", np.sum(parts, axis=0))

# --- click: tiny UI tick ---
n = int(SR * 0.05)
click = highpass(rng.standard_normal(n), 2) * env_exp(n, 0.001, 0.012)
click += np.sin(2 * np.pi * 2100 * np.arange(n) / SR) * env_exp(n, 0.001, 0.01) * 0.5
save("click", click)

# --- victory: short fanfare ---
melody = [(523.25, 0.0), (659.25, 0.16), (783.99, 0.32), (1046.5, 0.48)]
n = int(SR * 1.5)
fanfare = np.zeros(n)
for f, start in melody:
    seg = tone(f, 0.9, ((1, 1.0), (2, 0.4), (3, 0.15)), decay=0.35, attack=0.01)
    off = int(SR * start)
    fanfare[off:off + len(seg)] += seg[: n - off]
high = tone(1568.0, 0.7, ((1, 0.5), (2, 0.2)), decay=0.3)
off = int(SR * 0.75)
fanfare[off:off + len(high)] += high[: n - off]
save("victory", fanfare)

# --- sow: scattered seeds ---
n = int(SR * 0.45)
seeds = np.zeros(n)
length = int(SR * 0.02)
for _ in range(46):
    pos = int(rng.integers(0, n - length - 1))
    tick = highpass(rng.standard_normal(length), 3) * env_exp(length, 0.001, 0.006)
    seeds[pos:pos + length] += tick * rng.uniform(0.3, 1.0)
save("sow", seeds)

# --- wind: loopable ambient bed ---
dur = 9.0
n = int(SR * dur)
brown = np.cumsum(rng.standard_normal(n))
brown = lowpass(brown, 12)
t = np.arange(n) / SR
lfo = 0.6 + 0.4 * np.sin(2 * np.pi * 2 * t / dur)  # integer cycles -> loopable
wind = brown * lfo
fade = int(SR * 0.5)
wind[:fade] = wind[:fade] * np.linspace(0, 1, fade) + wind[-fade:] * np.linspace(1, 0, fade)
save("wind", wind, SR)

# --- bird: chirp ---
n = int(SR * 0.36)
t = np.arange(n) / SR
chirp = np.zeros(n)
for i, (f0, f1, start, dur_) in enumerate(((3100, 4300, 0.0, 0.09), (4300, 2900, 0.11, 0.09), (3300, 3900, 0.23, 0.08))):
    m = int(SR * dur_)
    tt = np.arange(m) / SR
    freq = f0 + (f1 - f0) * (tt / dur_)
    phase = 2 * np.pi * np.cumsum(freq) / SR
    seg = np.sin(phase) * env_exp(m, 0.01, 0.05)
    off = int(SR * start)
    chirp[off:off + m] += seg
save("bird", chirp)

# --- step: soft footfall on soil ---
step_len = int(SR * 0.14)
step_t = np.arange(step_len) / SR
step_thud = np.sin(2 * np.pi * 118 * step_t) * env_exp(step_len, attack=0.002, decay=0.045)
step_crunch = lowpass(np.random.default_rng(91).standard_normal(step_len), k=6)
step_crunch *= env_exp(step_len, attack=0.003, decay=0.05)
step = norm(step_thud * 0.9 + step_crunch * 0.45, peak=0.45)
save("step", step)

# --- rustle: loopable wheat-in-the-wind bed for walking through the field ---
rustle_len = int(SR * 4.0)
rustle_rng = np.random.default_rng(1771)
noise = rustle_rng.standard_normal(rustle_len)
noise = highpass(lowpass(noise, k=3), k=5)          # band-ish hiss
lfo = 0.55 + 0.45 * np.sin(2 * np.pi * 0.55 * np.arange(rustle_len) / SR + 0.7)
lfo *= 0.7 + 0.3 * np.sin(2 * np.pi * 1.7 * np.arange(rustle_len) / SR)
rustle = noise * lfo
fade = int(SR * 0.25)
rustle[:fade] = rustle[:fade] * np.linspace(0, 1, fade) + rustle[-fade:] * np.linspace(1, 0, fade)
rustle = norm(rustle, peak=0.4)
save("rustle", rustle, SR)

# --- engine: loopable combine rumble ---
dur = 4.0
n = int(SR * dur)
t = np.arange(n) / SR
base = (0.6 * np.sin(2 * np.pi * 45 * t)
        + 0.35 * np.sin(2 * np.pi * 67.5 * t)
        + 0.2 * np.sin(2 * np.pi * 90 * t))
wobble = 0.85 + 0.15 * np.sin(2 * np.pi * (12 * dur) / dur * t)  # integer cycles
engine = (base + 0.18 * lowpass(rng.standard_normal(n), 6)) * wobble
fade = int(SR * 0.25)
engine[:fade] = engine[:fade] * np.linspace(0, 1, fade) + engine[-fade:] * np.linspace(1, 0, fade)
save("engine", engine, SR)

# --- thunder: low rolling crack for storm presets (independent seed) ---
n = int(SR * 2.6)
thunder_rng = np.random.default_rng(90210)
rumble = np.cumsum(thunder_rng.standard_normal(n))
rumble = lowpass(rumble, 18)
rumble = lowpass(rumble, 10)
t = np.arange(n) / SR
envelope = env_exp(n, attack=0.008, decay=0.75)
crack = highpass(lowpass(thunder_rng.standard_normal(n), 2), 3) * env_exp(n, 0.001, 0.03)
thunder = rumble * envelope * 1.15 + crack * 0.55
thunder *= (0.82 + 0.18 * np.sin(2 * np.pi * 1.7 * t))
save("thunder", thunder, SR)

print("done")
