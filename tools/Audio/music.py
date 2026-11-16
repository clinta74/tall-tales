"""
The music engine: renders the tunes written out in synth.py as 44.1 kHz stereo, with folk
instruments rather than bare chip waves, but kept simple enough to still sound like this game.

- Voices: a bowed fiddle (a band-limited saw, softened, with vibrato that comes in late and a slide
  into each note), a breathy whistle, a band-limited pulse (the old chip lead, smoothed), a music
  box, and plucked strings (Karplus-Strong) for banjo, guitar and upright bass.
- Playing: swing on the off-beats, notes a little louder or softer, and a few milliseconds loose.
- Room: the instruments panned apart, a small room reverb, and a gentle limiter.

Each tune is rendered twice over and the second pass kept, so the reverb from the end runs on into
the start and the loop is seamless.
"""
import math
import re

import numpy as np

RATE = 44100
# How loud every tune is, as RMS in dB below full scale.
LOUDNESS = -17
rng = np.random.default_rng(7)


# ---- Oscillators ------------------------------------------------------------------------------

def _poly_blep(phase, dt):
    """PolyBLEP correction for a step at phase 0: smooths a hard edge so it doesn't alias."""
    out = np.zeros_like(phase)
    a = phase < dt
    t = phase[a] / dt[a]
    out[a] = t + t - t * t - 1
    b = phase > 1 - dt
    t = (phase[b] - 1) / dt[b]
    out[b] = t * t + t + t + 1
    return out


def _phase(freq, n):
    f = np.array(np.broadcast_to(np.asarray(freq, np.float64), (n,)))
    return np.cumsum(f / RATE) % 1.0, f / RATE


def saw(freq, n):
    phase, dt = _phase(freq, n)
    return 2 * phase - 1 - _poly_blep(phase, dt)


def pulse(freq, n, duty=0.5):
    phase, dt = _phase(freq, n)
    up = _poly_blep(phase, dt)
    down = _poly_blep((phase - duty) % 1.0, dt)
    return np.where(phase < duty, 1.0, -1.0) + up - down


def sine(freq, n):
    phase, _ = _phase(freq, n)
    return np.sin(2 * math.pi * phase)


def lowpass(x, cutoff):
    """A gentle low-pass: a short windowed-sinc FIR (fast with numpy)."""
    taps = 31
    fc = cutoff / RATE
    k = np.arange(taps) - (taps - 1) / 2
    h = np.sinc(2 * fc * k) * np.hamming(taps)
    h /= h.sum()
    return np.convolve(x, h, mode="same")


def highpass(x, cutoff):
    """Takes out what's below the cutoff: the signal less its own moving average."""
    width = max(1, int(RATE / cutoff))
    c = np.cumsum(np.concatenate([[0.0], x]))
    lo = np.empty_like(x)
    half = width // 2
    idx = np.arange(len(x))
    a = np.clip(idx - half, 0, len(x))
    b = np.clip(idx + half + 1, 0, len(x))
    lo[:] = (c[b] - c[a]) / (b - a)
    return x - lo


def adsr(n, attack, decay, sustain, release):
    e = np.full(n, sustain, np.float64)
    a = min(int(attack * RATE), n)
    if a:
        e[:a] = np.linspace(0, 1, a, endpoint=False)
    d = min(int(decay * RATE), n - a)
    if d:
        e[a:a + d] = np.linspace(1, sustain, d, endpoint=False)
    r = min(int(release * RATE), n)
    if r:
        e[n - r:] *= np.linspace(1, 0, r)
    return e


def pluck(freq, seconds, brightness=0.5, decay=0.996, body=1.0):
    """A plucked string (Karplus-Strong), worked a period at a time so numpy does the sums."""
    n = int(seconds * RATE)
    period = max(2, int(RATE / freq))
    burst = rng.uniform(-1, 1, period)
    burst = lowpass(burst, 2000 + 8000 * brightness) if period > 31 else burst
    y = np.zeros(n + period + 1)
    y[:period] = burst
    s = period
    while s < n:
        e = min(s + period, n)
        now = y[s - period:e - period]
        before = y[s - period - 1:e - period - 1] if s > period else np.concatenate([[0.0], y[s - period:e - period - 1]])
        y[s:e] = decay * 0.5 * (now + before)
        s = e
    out = y[:n] * body
    fade = min(int(0.01 * RATE), n)
    if fade:
        out[n - fade:] *= np.linspace(1, 0, fade)
    return out


# ---- Instruments ------------------------------------------------------------------------------

def fiddle(freq, seconds, prev=None):
    n = int(seconds * RATE)
    t = np.arange(n) / RATE
    # A slide up into the note from just under it (or from the last note, if close), then a
    # vibrato that only comes in once the note's been held a moment.
    start = prev if prev and abs(math.log2(prev / freq)) < 0.35 else freq * 2 ** (-0.6 / 12)
    glide = np.minimum(1, t / 0.045)
    f = start + (freq - start) * glide
    depth = np.clip((t - 0.18) / 0.25, 0, 1) * 0.006
    f = f * (1 + depth * np.sin(2 * math.pi * 5.6 * t))
    wave = saw(f, n) * 0.6 + pulse(f, n, 0.3) * 0.25
    wave = lowpass(wave, 5200)
    return wave * adsr(n, 0.04, 0.1, 0.8, min(0.09, seconds / 3)) * (1 + 0.04 * np.sin(2 * math.pi * 3 * t))


def whistle(freq, seconds, prev=None):
    n = int(seconds * RATE)
    t = np.arange(n) / RATE
    f = freq * (1 + np.clip((t - 0.15) / 0.3, 0, 1) * 0.005 * np.sin(2 * math.pi * 5.0 * t))
    breath = lowpass(rng.uniform(-1, 1, n), 5000) * 0.08
    wave = sine(f, n) * 0.85 + sine(f * 2, n) * 0.08 + breath
    return wave * adsr(n, 0.05, 0.08, 0.85, min(0.1, seconds / 3))


def chip(freq, seconds, prev=None, duty=0.25):
    n = int(seconds * RATE)
    t = np.arange(n) / RATE
    f = freq * (1 + np.clip((t - 0.15) / 0.2, 0, 1) * 0.004 * np.sin(2 * math.pi * 5.5 * t))
    wave = lowpass(pulse(f, n, duty), 4500)
    return wave * adsr(n, 0.008, 0.1, 0.65, min(0.06, seconds / 3)) * 0.6


def music_box(freq, seconds, prev=None):
    n = int(seconds * RATE)
    t = np.arange(n) / RATE
    tine = sine(freq * 2, n) + 0.35 * sine(freq * 4, n) * np.exp(-t * 9) + 0.15 * sine(freq * 6.1, n) * np.exp(-t * 14)
    return tine * np.exp(-t * 3.2) * adsr(n, 0.002, 0.0, 1.0, 0.02) * 0.6


LEADS = {"fiddle": fiddle, "whistle": whistle, "chip": chip, "box": music_box}


def banjo(freq, seconds):
    return pluck(freq, seconds, brightness=0.9, decay=0.990) * 0.8


def guitar(freq, seconds):
    return pluck(freq, seconds, brightness=0.45, decay=0.997)


def upright(freq, seconds):
    # A plucked string with a little sine underneath so the low notes carry, but no boom: the
    # rumble below the note itself is taken out.
    n = int(seconds * RATE)
    t = np.arange(n) / RATE
    body = sine(freq, n) * np.exp(-t * 5) * 0.25
    return highpass(lowpass(pluck(freq, seconds, brightness=0.35, decay=0.994), 2600) + body, 55)


COMPS = {"banjo": banjo, "guitar": guitar, "box": lambda f, s: music_box(f / 2, s) * 0.5}


# ---- Drums ------------------------------------------------------------------------------------

def _sweep(f0, f1, seconds):
    n = int(seconds * RATE)
    t = np.arange(n) / RATE
    f = f0 * (f1 / f0) ** (t / seconds)
    return np.sin(2 * math.pi * np.cumsum(f) / RATE)


def kick():
    n = int(0.16 * RATE)
    return highpass(_sweep(130, 55, 0.16) * np.exp(-np.arange(n) / RATE * 24), 45) * 0.55


def snare():
    n = int(0.16 * RATE)
    noise = rng.uniform(-1, 1, n)
    noise = noise - lowpass(noise, 1800)
    return (noise * 0.7 + _sweep(210, 170, 0.16) * 0.3) * np.exp(-np.arange(n) / RATE * 26) * 0.5


def brush():
    n = int(0.12 * RATE)
    noise = rng.uniform(-1, 1, n)
    noise = lowpass(noise - lowpass(noise, 2500), 9000)
    env = np.minimum(1, np.arange(n) / (0.015 * RATE)) * np.exp(-np.arange(n) / RATE * 22)
    return noise * env * 0.35


def hat():
    n = int(0.05 * RATE)
    noise = rng.uniform(-1, 1, n)
    return (noise - lowpass(noise, 6000)) * np.exp(-np.arange(n) / RATE * 70) * 0.28


def tap():
    n = int(0.05 * RATE)
    return _sweep(900, 700, 0.05) * np.exp(-np.arange(n) / RATE * 60) * 0.12


DRUMS = {"k": kick, "s": snare, "h": hat, "t": tap, "b": brush}


# ---- The room ---------------------------------------------------------------------------------

def _comb(x, delay, gain):
    y = np.copy(x)
    for s in range(delay, len(x), delay):
        e = min(s + delay, len(x))
        y[s:e] += gain * y[s - delay:e - delay]
    return y


def _allpass(x, delay, gain):
    y = np.zeros_like(x)
    xd = np.concatenate([np.zeros(delay), x])[:len(x)]
    y[:] = -gain * x + xd
    for s in range(delay, len(x), delay):
        e = min(s + delay, len(x))
        y[s:e] += gain * y[s - delay:e - delay]
    return y


def reverb(x, size=1.0, wet=0.22):
    """A small Schroeder room: four combs in parallel, then two all-passes."""
    out = np.zeros_like(x)
    for d, g in ((1557, 0.77), (1617, 0.76), (1491, 0.78), (1422, 0.75)):
        out += _comb(lowpass(x, 6000), int(d * size), g)
    out = out / 4
    for d, g in ((225, 0.5), (556, 0.5)):
        out = _allpass(out, d, g)
    return x * (1 - wet) + out * wet * 1.6


# ---- Notes and playing ------------------------------------------------------------------------

NAMES = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def freq_of(note):
    m = re.fullmatch(r"([A-G])([#b]?)(-?\d)", note)
    semis = NAMES[m.group(1)] + {"#": 1, "b": -1, "": 0}[m.group(2)] + 12 * (int(m.group(3)) + 1)
    return 440.0 * 2 ** ((semis - 69) / 12)


def midi_freq(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def chord_tones(name):
    m = re.fullmatch(r"([A-G][#b]?)(m?)(7?)", name)
    root = NAMES[m.group(1)[0]] + {"#": 1, "b": -1}.get(m.group(1)[1:], 0) + 48
    tones = [root, root + (3 if m.group(2) else 4), root + 7]
    if m.group(3):
        tones.append(root + 10)
    return tones


def swung(beat, amount):
    """Moves off-beat eighths late by the swing amount (0 is straight)."""
    whole = math.floor(beat)
    frac = beat - whole
    if frac <= 0.5:
        return whole + frac * (1 + amount)
    return whole + 0.5 * (1 + amount) + (frac - 0.5) * (1 - amount)


def pan(mono, position):
    """Stereo from mono: -1 left, +1 right (equal power)."""
    angle = (position + 1) * math.pi / 4
    return np.stack([mono * math.cos(angle), mono * math.sin(angle)], axis=1)


def render(tune):
    bpm, beats = tune["bpm"], tune["beats"]
    beat = 60.0 / bpm
    bars = tune["chords"]
    loop = len(bars) * beats * beat
    n = int(loop * RATE)
    total = 2 * n + int(2 * RATE)
    swing = tune.get("swing", 0.0)
    lead_voice = LEADS[tune.get("voice", "fiddle")]
    comp_voice = COMPS[tune.get("strings", "guitar")]
    tracks = {k: np.zeros(total) for k in ("lead", "harm", "comp", "bass", "drums")}

    def put(track, at, sound, gain=1.0):
        i = int(at * RATE + rng.normal(0, 0.003) * RATE)
        i = max(0, i)
        end = min(total, i + len(sound))
        if i < total:
            tracks[track][i:end] += sound[:end - i] * gain

    for rep in range(2):
        base = rep * loop
        # The tune, swung and played with a little give.
        at = 0.0
        prev = None
        for bar_tokens in tune["melody"]:
            for tok in bar_tokens.split():
                note, length = tok.split(":")
                start, end = swung(at, swing), swung(at + float(length), swing)
                if note != "r":
                    f = freq_of(note)
                    secs = (end - start) * beat
                    accent = 1.0 if abs(at - round(at)) < 1e-6 else 0.85
                    put("lead", base + start * beat, lead_voice(f, secs + 0.03, prev), accent * rng.uniform(0.9, 1.05))
                    if tune.get("third"):
                        put("harm", base + start * beat, whistle(f * 2 ** (-4 / 12), secs + 0.03), 0.35)
                    prev = f
                at += float(length)
        for b, name in enumerate(bars):
            tones = chord_tones(name)
            bar_start = base + b * beats * beat
            for offset, which, length in tune["bass"]:
                m = {"root": tones[0], "fifth": tones[2], "third": tones[1], "low": tones[2] - 12, "octave": tones[0] + 12}[which] - 12
                put("bass", bar_start + swung(offset, swing) * beat, upright(midi_freq(m), length * beat + 0.2), rng.uniform(0.85, 1.0))
            for offset, idx, length in tune.get("comp", []):
                m = tones[idx % len(tones)] + 12 * (idx // len(tones))
                put("comp", bar_start + swung(offset, swing) * beat, comp_voice(midi_freq(m), length * beat + 0.4), rng.uniform(0.75, 1.0))
            for offset, kind in tune.get("drums", []):
                put("drums", bar_start + swung(offset, swing) * beat, DRUMS[kind](), rng.uniform(0.8, 1.0))
        if tune.get("crackle"):
            for _ in range(int(loop * 6)):
                pop = rng.uniform(-1, 1, int(0.008 * RATE)) * np.exp(-np.arange(int(0.008 * RATE)) / RATE * 500)
                put("drums", base + rng.uniform(0, loop), lowpass(pop, 7000), rng.uniform(0.03, 0.12))

    levels = tune.get("mix", {})
    mix = (pan(tracks["lead"] * levels.get("lead", 0.42), 0.15)
           + pan(tracks["harm"] * levels.get("harm", 1.0), -0.3)
           + pan(tracks["comp"] * levels.get("comp", 0.32), -0.35)
           + pan(tracks["bass"] * levels.get("bass", 0.34), 0.0)
           + pan(tracks["drums"] * levels.get("drums", 0.55), 0.1))
    wet = np.stack([reverb(mix[:, 0], 1.0, tune.get("room", 0.2)), reverb(mix[:, 1], 1.07, tune.get("room", 0.2))], axis=1)
    # Less of the low end overall: a gentle shelf down below 150 Hz and nothing under 35.
    wet = np.stack([highpass(c, 35) - 0.3 * (c - highpass(c, 150)) for c in wet.T], axis=1)
    # Keep the second time round, which the first one's reverb runs into; then fade its last moment
    # into what came just before it, which runs straight on into its start, so the loop has no seam.
    out = wet[n:2 * n].copy()
    m = int(0.06 * RATE)
    fade = np.linspace(0, 1, m)[:, None]
    out[-m:] = out[-m:] * (1 - fade) + wet[n - m:n] * fade
    # Every tune to the same loudness, so the music doesn't jump from map to map, then a soft
    # limiter that only touches the loudest peaks.
    rms = math.sqrt(float(np.mean(out ** 2))) or 1.0
    out = out * (10 ** (LOUDNESS / 20) / rms)
    return np.clip(np.tanh(out * 1.25) / 1.25, -0.98, 0.98)
