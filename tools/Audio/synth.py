"""
The game's music and sound effects, synthesised. Effects are chip-style square, triangle and
noise voices, 16-bit mono WAVs; the tunes are rendered by music.py as 44.1 kHz stereo with folk
instruments (fiddle, whistle, banjo, guitar, upright bass, a music box), all into
game/assets/audio. Every tune here is original, written out below in a small note format.

    python tools/Audio/synth.py [game/assets/audio] [only=name,name]

Needs numpy (Blender's Python has it).
"""
import math
import os
import re
import struct
import sys
import wave

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import music  # noqa: E402  the tunes' engine

RATE = 22050


def write(path, samples, peak=0.85):
    s = np.asarray(samples, np.float64)
    top = np.max(np.abs(s)) or 1.0
    s = np.clip(s / top * peak, -1, 1)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes((s * 32767).astype("<i2").tobytes())


def write_stereo(path, frames):
    """Writes 44.1 kHz stereo music (frames: n x 2, already levelled)."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(music.RATE)
        w.writeframes((np.clip(frames, -1, 1) * 32767).astype("<i2").tobytes())


# ---- Voices ---------------------------------------------------------------------------------

def t_of(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def square(freq, seconds, duty=0.5, vibrato=0.0):
    t = t_of(seconds)
    f = freq * (1 + vibrato * np.sin(2 * math.pi * 5.5 * t)) if vibrato else freq
    phase = np.cumsum(np.broadcast_to(f, t.shape)) / RATE
    return np.where((phase % 1.0) < duty, 1.0, -1.0)


def triangle(freq, seconds):
    t = t_of(seconds)
    phase = (t * freq) % 1.0
    return 4 * np.abs(phase - 0.5) - 1


def sine(freq, seconds):
    return np.sin(2 * math.pi * freq * t_of(seconds))


def noise(seconds, seed=0):
    return np.random.default_rng(seed).uniform(-1, 1, int(seconds * RATE))


def sweep(f0, f1, seconds, shape="square", duty=0.5):
    """A tone gliding from f0 to f1."""
    t = t_of(seconds)
    f = f0 * (f1 / f0) ** (t / max(seconds, 1e-6))
    phase = np.cumsum(f) / RATE
    if shape == "sine":
        return np.sin(2 * math.pi * phase)
    if shape == "triangle":
        return 4 * np.abs(phase % 1.0 - 0.5) - 1
    return np.where((phase % 1.0) < duty, 1.0, -1.0)


def env(n, attack=0.005, decay=0.08, sustain=0.6, release=0.04):
    """An ADSR envelope over n samples (release taken from the end)."""
    e = np.full(n, sustain, np.float64)
    a, d, r = int(attack * RATE), int(decay * RATE), int(release * RATE)
    a = min(a, n)
    e[:a] = np.linspace(0, 1, a, endpoint=False) if a else e[:a]
    d = min(d, n - a)
    e[a:a + d] = np.linspace(1, sustain, d, endpoint=False) if d else e[a:a + d]
    r = min(r, n)
    if r:
        e[n - r:] *= np.linspace(1, 0, r)
    return e


def decay(n, rate):
    return np.exp(-np.arange(n) / RATE * rate)


def lowpass(x, alpha):
    y = np.empty_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc += alpha * (v - acc)
        y[i] = acc
    return y


def mix(*parts):
    n = max(len(p) for p in parts)
    out = np.zeros(n)
    for p in parts:
        out[:len(p)] += p
    return out


def seq(*parts):
    return np.concatenate(parts)


def echo(x, delay=0.16, gain=0.28, repeats=3):
    out = np.copy(x)
    step = int(delay * RATE)
    for k in range(1, repeats + 1):
        if step * k >= len(x):
            break
        out[step * k:] += x[:len(x) - step * k] * gain ** k
    return out


# ---- Notes ----------------------------------------------------------------------------------

NAMES = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def freq_of(note):
    m = re.fullmatch(r"([A-G])([#b]?)(-?\d)", note)
    semis = NAMES[m.group(1)] + {"#": 1, "b": -1, "": 0}[m.group(2)] + 12 * (int(m.group(3)) + 1)
    return 440.0 * 2 ** ((semis - 69) / 12)


def chord_tones(name):
    """Chord root, third and fifth as MIDI numbers in the octave from C3: 'G', 'Em', 'D7', 'Bb', 'F#m'."""
    m = re.fullmatch(r"([A-G][#b]?)(m?)(7?)", name)
    root = NAMES[m.group(1)[0]] + {"#": 1, "b": -1}.get(m.group(1)[1:], 0) + 48
    third = root + (3 if m.group(2) else 4)
    tones = [root, third, root + 7]
    if m.group(3):
        tones.append(root + 10)
    return tones


def midi_freq(m):
    return 440.0 * 2 ** ((m - 69) / 12)


# ---- Tunes ----------------------------------------------------------------------------------

def render_tune(tune):
    bpm, beats = tune["bpm"], tune["beats"]
    beat = 60.0 / bpm
    bars = tune["chords"]
    total = len(bars) * beats * beat
    n = int(total * RATE)
    lead = np.zeros(n)
    bass = np.zeros(n)
    harm = np.zeros(n)
    drums = np.zeros(n)

    def put(track, at, sound):
        i = int(at * RATE)
        end = min(n, i + len(sound))
        if i < n:
            track[i:end] += sound[:end - i]

    # The tune.
    at = 0.0
    for bar_tokens in tune["melody"]:
        for tok in bar_tokens.split():
            note, length = tok.split(":")
            secs = float(length) * beat
            if note != "r":
                f = freq_of(note)
                voice = tune.get("lead", "square")
                if voice == "triangle":
                    w = triangle(f, secs) * 0.9
                elif voice == "box":
                    w = square(f * 2, secs, duty=0.125) * decay(int(secs * RATE), 5.0)[:int(secs * RATE)] * 0.7
                else:
                    w = square(f, secs, duty=tune.get("duty", 0.25), vibrato=0.004)
                if voice != "box":
                    w = w * env(len(w), attack=0.01, decay=0.12, sustain=0.65, release=min(0.06, secs / 3))
                put(lead, at, w * 0.35)
                if tune.get("third"):
                    put(harm, at, square(f * 2 ** (-4 / 12), secs, duty=0.25) * env(int(secs * RATE), 0.01, 0.12, 0.5, 0.05) * 0.12)
            at += secs
    # Bass and accompaniment, from the chords.
    for b, name in enumerate(bars):
        tones = chord_tones(name)
        start = b * beats * beat
        for offset, which, length in tune["bass"]:
            m = {"root": tones[0], "fifth": tones[2], "third": tones[1], "low": tones[2] - 12, "octave": tones[0] + 12}[which] - 12
            secs = length * beat
            w = triangle(midi_freq(m), secs) * env(int(secs * RATE), 0.005, 0.05, 0.8, 0.03)
            put(bass, start + offset * beat, w * 0.55)
        for offset, idx, length in tune.get("comp", []):
            m = tones[idx % len(tones)] + 12 * (idx // len(tones))
            secs = length * beat
            w = square(midi_freq(m), secs, duty=0.125) * env(int(secs * RATE), 0.005, 0.06, 0.35, 0.03)
            put(harm, start + offset * beat, w * 0.1)
        for offset, kind in tune.get("drums", []):
            put(drums, start + offset * beat, DRUM[kind]())
    if tune.get("crackle"):
        rng = np.random.default_rng(3)
        for _ in range(int(total * 7)):
            pop = noise(0.01, int(rng.integers(1e6))) * decay(int(0.01 * RATE), 400) * rng.uniform(0.05, 0.2)
            put(drums, rng.uniform(0, total), pop)
    out = echo(lead, 0.18, 0.22) + bass + echo(harm, 0.18, 0.2) + drums
    return out


def kick():
    n = int(0.16 * RATE)
    return sweep(140, 45, 0.16, "sine") * decay(n, 22)[:n] * 0.9


def snare():
    n = int(0.12 * RATE)
    return (noise(0.12, 7) * 0.8 + sweep(220, 160, 0.12, "triangle") * 0.3) * decay(n, 30)[:n] * 0.45


def hat():
    n = int(0.04 * RATE)
    x = noise(0.04, 11)
    return (x - lowpass(x, 0.3)) * decay(n, 90)[:n] * 0.3


def tap():
    n = int(0.05 * RATE)
    return square(1800, 0.05, 0.5) * decay(n, 120)[:n] * 0.05


DRUM = {"k": kick, "s": snare, "h": hat, "t": tap}

FOUR_ROCK = [(0, "k"), (1, "s"), (2, "k"), (3, "s")] + [(i / 2, "h") for i in range(8)]
BOOM_CHICK = [(0, "k"), (1, "h"), (2, "k"), (3, "h")]

TUNES = {
    # Title and act cards: a slow waltz by the fire.
    "campfire": dict(
        bpm=92, beats=3, lead="triangle", crackle=True, voice="fiddle", strings="guitar", room=0.28,
        mix=dict(lead=0.36, comp=0.3, bass=0.3),
        chords="D G D A D G A D Bm G D A Bm G A D".split(),
        melody=["F#4:1 A4:1 D5:1", "D5:1.5 B4:0.5 G4:1", "A4:1 F#4:1 A4:1", "E4:2 r:1",
                "F#4:1 A4:1 D5:1", "E5:1.5 D5:0.5 B4:1", "A4:1 C#5:1 E5:1", "D5:2 r:1",
                "D5:1 F#5:1 D5:1", "B4:1.5 D5:0.5 G5:1", "F#5:1 E5:1 D5:1", "C#5:2 A4:1",
                "B4:1 D5:1 F#5:1", "G5:1.5 F#5:0.5 E5:1", "E5:1 D5:1 C#5:1", "D5:3"],
        bass=[(0, "root", 1)], comp=[(1, 1, 1), (2, 2, 1)]),
    # Towns and camps: a hoedown.
    "crossroads": dict(
        bpm=126, beats=4, duty=0.25, voice="fiddle", strings="banjo", swing=0.18, room=0.16,
        chords="G C G D G C D G Em C G D Em C D G".split(),
        melody=["D4:0.5 G4:0.5 B4:0.5 G4:0.5 D5:1 B4:1", "C5:0.5 B4:0.5 A4:0.5 G4:0.5 E4:1 G4:1",
                "D4:0.5 G4:0.5 B4:0.5 D5:0.5 G5:1 D5:1", "E5:0.5 D5:0.5 C5:0.5 B4:0.5 A4:2",
                "B4:0.5 C5:0.5 D5:1 B4:0.5 G4:0.5 D4:1", "E4:0.5 G4:0.5 C5:1 E5:1 C5:1",
                "D5:0.5 C5:0.5 B4:0.5 A4:0.5 F#4:1 A4:1", "G4:1 B4:0.5 A4:0.5 G4:2",
                "E5:1 D5:0.5 B4:0.5 G4:1 B4:1", "C5:1 B4:0.5 A4:0.5 G4:1 E4:1",
                "D4:0.5 G4:0.5 B4:0.5 D5:0.5 G5:1.5 F#5:0.5", "E5:0.5 F#5:0.5 E5:0.5 D5:0.5 A4:2",
                "B4:0.5 E5:0.5 G5:1 E5:0.5 D5:0.5 B4:1", "C5:0.5 E5:0.5 G5:1 E5:1 C5:1",
                "D5:1 F#4:0.5 A4:0.5 C5:1 A4:1", "G4:2 r:2"],
        bass=[(0, "root", 1), (1, "fifth", 1), (2, "root", 1), (3, "fifth", 1)],
        comp=[(1, 1, 0.5), (1.5, 2, 0.5), (3, 1, 0.5), (3.5, 2, 0.5)], drums=[(0, "k"), (1, "b"), (2, "k"), (3, "b"), (3.5, "h")]),
    # Out on the trail.
    "trail": dict(
        bpm=112, beats=4, duty=0.25, voice="chip", strings="guitar", room=0.18,
        chords="D C G D D C A A Bm G D A Bm G A D".split(),
        melody=["A4:1.5 D5:0.5 F#5:1 E5:1", "E5:1.5 D5:0.5 C5:1 G4:1", "B4:1 D5:1 G5:1 F#5:0.5 E5:0.5", "F#5:2 D5:1 A4:1",
                "A4:1.5 D5:0.5 F#5:1 A5:1", "G5:1.5 E5:0.5 C5:1 E5:1", "D5:1 C#5:1 B4:1 C#5:1", "A4:3 r:1",
                "B4:1 D5:1 F#5:1.5 E5:0.5", "D5:1 B4:1 G4:2", "A4:1 D5:1 F#5:1 A5:1", "G5:1.5 F#5:0.5 E5:2",
                "F#5:1 D5:1 B4:1.5 C#5:0.5", "D5:1 E5:1 G5:1 F#5:0.5 E5:0.5", "E5:2 C#5:1 A4:1", "D5:3 r:1"],
        bass=[(i / 2, "root" if i % 4 != 3 else "octave", 0.5) for i in range(8)],
        comp=[(0, 0, 2), (2, 1, 2)], drums=FOUR_ROCK),
    # Dens, tunnels, the Works and the Hall.
    "deep_woods": dict(
        bpm=84, beats=4, lead="triangle", voice="whistle", strings="guitar", room=0.32,
        mix=dict(lead=0.38, comp=0.24, bass=0.5),
        chords="Em Em C B Em Am B B Am Em C B Am Em B Em".split(),
        melody=["E4:1 G4:1 B4:2", "A4:1 G4:1 F#4:2", "G4:1 E4:1 C5:2", "B4:3 r:1",
                "E5:1 D5:1 B4:2", "C5:1 B4:1 A4:2", "F#4:1 A4:1 D#5:2", "B4:3 r:1",
                "A4:2 C5:1 E5:1", "D5:1 B4:1 G4:2", "E4:1 G4:1 C5:1 B4:1", "A4:2 F#4:2",
                "E5:2 D5:1 C5:1", "B4:2 G4:2", "F#4:1 G4:1 A4:1 D#4:1", "E4:3 r:1"],
        bass=[(0, "low", 2), (2, "root", 2)], comp=[(i / 2, (0, 1, 2, 3)[i % 4], 0.5) for i in range(8)],
        drums=[(0, "k"), (2.5, "t"), (3, "t")]),
    # Bosses.
    "showdown": dict(
        bpm=150, beats=4, duty=0.5, third=True, voice="fiddle", strings="banjo", room=0.14,
        mix=dict(lead=0.44, harm=0.8, comp=0.26, bass=0.38, drums=0.55),
        chords="Am Am F G Am Am F E F G Am Am F G E E".split(),
        melody=["A4:0.5 A4:0.5 C5:0.5 A4:0.5 E5:1 D5:0.5 C5:0.5", "B4:0.5 C5:0.5 D5:0.5 E5:0.5 A4:2",
                "F5:0.5 E5:0.5 D5:0.5 C5:0.5 A4:1 C5:1", "D5:0.5 C5:0.5 B4:0.5 G4:0.5 B4:1 D5:1",
                "A5:1 G5:0.5 E5:0.5 A5:1 G5:0.5 E5:0.5", "C5:0.5 D5:0.5 E5:0.5 G5:0.5 A5:2",
                "A5:0.5 G5:0.5 F5:0.5 E5:0.5 D5:1 F5:1", "E5:1 G#4:1 B4:1 E5:1",
                "C5:1 F5:1 A5:1 F5:1", "B4:1 D5:1 G5:1 D5:1",
                "C5:0.5 E5:0.5 A5:0.5 E5:0.5 C5:0.5 E5:0.5 A5:1", "G5:0.5 E5:0.5 C5:0.5 A4:0.5 E5:2",
                "F5:1 E5:0.5 D5:0.5 C5:1 A4:1", "B4:1 C5:0.5 D5:0.5 G5:2",
                "G#5:1 E5:1 B4:1 G#4:1", "E5:2 E4:2"],
        bass=[(i / 2, "root" if i % 2 == 0 else "octave", 0.5) for i in range(8)],
        drums=[(0, "k"), (1, "s"), (1.5, "k"), (2, "k"), (3, "s")] + [(i / 2, "h") for i in range(8)]),
    # Flashbacks: a music box.
    "long_ago": dict(
        bpm=80, beats=3, lead="box", voice="box", strings="box", room=0.35,
        mix=dict(lead=0.5, comp=0.35, bass=0.45),
        chords="F Dm Bb C F Am Bb C Dm Bb F C Dm Bb C F".split(),
        melody=["A4:1 C5:1 F5:1", "E5:1.5 D5:0.5 A4:1", "D5:1 F5:1 Bb4:1", "C5:2 G4:1",
                "A4:1 C5:1 A5:1", "G5:1.5 E5:0.5 C5:1", "D5:1 C5:1 Bb4:1", "C5:3",
                "F5:1 E5:1 D5:1", "D5:1.5 C5:0.5 Bb4:1", "A4:1 C5:1 F5:1", "E5:2 C5:1",
                "D5:1 F5:1 A5:1", "G5:1.5 F5:0.5 D5:1", "E5:1 G5:1 E5:1", "F5:3"],
        bass=[(0, "root", 3)], comp=[(1, 1, 1), (2, 2, 1)]),
    # The Great Telling.
    "great_telling": dict(
        bpm=100, beats=4, duty=0.5, third=True, voice="fiddle", strings="guitar", swing=0.1, room=0.26,
        chords="C G Am F C G F G C Em F C Am F G C".split(),
        melody=["E4:1 G4:1 C5:1.5 D5:0.5", "E5:2 D5:1 B4:1", "C5:1 A4:1 E5:1.5 D5:0.5", "C5:3 r:1",
                "G4:1 C5:1 E5:1 G5:1", "F5:1.5 E5:0.5 D5:2", "C5:1 D5:1 E5:1 F5:1", "D5:3 r:1",
                "G5:1.5 E5:0.5 C5:1 E5:1", "B4:1.5 G4:0.5 E5:2", "A5:1 G5:1 F5:1 E5:1", "G5:3 r:1",
                "A5:1.5 G5:0.5 E5:1 C5:1", "D5:1 F5:1 A5:1 G5:1", "F5:1 E5:1 D5:1 B4:1", "C5:3 r:1"],
        bass=[(0, "root", 1), (1, "fifth", 1), (2, "root", 1), (3, "third", 1)],
        comp=[(0, 2, 1), (1, 1, 1), (2, 2, 1), (3, 1, 1)], drums=[(0, "k"), (1, "b"), (2, "k"), (2.5, "k"), (3, "s")]),
}


# ---- Sound effects --------------------------------------------------------------------------

def _n(seconds):
    return int(seconds * RATE)


def fx_swing():
    x = noise(0.14, 1)
    x = x - lowpass(x, 0.15)
    return x * np.sin(np.linspace(0, math.pi, len(x))) * 0.5


def fx_hit():
    return mix(sweep(260, 70, 0.12, "square", 0.5) * decay(_n(0.12), 30) * 0.6,
               noise(0.06, 2) * decay(_n(0.06), 60) * 0.7)


def fx_hurt():
    return mix(sweep(420, 120, 0.18, "square", 0.25) * decay(_n(0.18), 14) * 0.5,
               noise(0.08, 3) * decay(_n(0.08), 50) * 0.4)


def fx_defeat():
    notes = [660, 520, 390, 260]
    return mix(seq(*[square(f, 0.06, 0.25) * 0.4 for f in notes]),
               np.pad(noise(0.25, 4) * decay(_n(0.25), 14) * 0.35, (_n(0.1), 0)))


def fx_blip():
    return square(1400, 0.022, 0.5) * decay(_n(0.022), 80) * 0.25


def fx_move():
    return square(880, 0.04, 0.5) * decay(_n(0.04), 50) * 0.35


def fx_confirm():
    return seq(square(660, 0.05, 0.5) * 0.35, square(990, 0.08, 0.5) * decay(_n(0.08), 30) * 0.35)


def fx_cancel():
    return seq(square(660, 0.05, 0.5) * 0.3, square(440, 0.08, 0.5) * decay(_n(0.08), 30) * 0.3)


def fx_item():
    return seq(*[square(f, 0.07, 0.25) * 0.35 for f in (523, 659, 784)], square(1047, 0.18, 0.25) * decay(_n(0.18), 12) * 0.35)


def fx_levelup():
    notes = [(523, 0.1), (659, 0.1), (784, 0.1), (1047, 0.12), (784, 0.08), (1047, 0.35)]
    return echo(seq(*[square(f, d, 0.5) * env(_n(d), 0.003, 0.03, 0.7, 0.02) * 0.35 for f, d in notes]), 0.12, 0.3)


def fx_heal():
    return echo(seq(*[sine(f, 0.09) * env(_n(0.09), 0.01, 0.03, 0.6, 0.03) * 0.5 for f in (660, 880, 990, 1320)]), 0.1, 0.35)


def fx_notice():
    return echo(mix(sine(1047, 0.35) * decay(_n(0.35), 8), np.pad(sine(1568, 0.3) * decay(_n(0.3), 9), (_n(0.07), 0))) * 0.45, 0.14, 0.3)


def fx_feat():
    boom = sweep(90, 35, 0.9, "sine") * decay(_n(0.9), 4) * 0.8
    rush = noise(0.9, 5)
    rush = lowpass(rush, 0.08) * np.sin(np.linspace(0, math.pi, len(rush))) * 1.4
    rise = sweep(200, 900, 0.5, "square", 0.25) * env(_n(0.5), 0.05, 0.1, 0.5, 0.2) * 0.2
    return mix(boom, rush, rise)


def fx_door():
    return mix(sweep(120, 60, 0.2, "triangle") * decay(_n(0.2), 15) * 0.7, noise(0.05, 6) * decay(_n(0.05), 80) * 0.3)


def fx_chest():
    return seq(mix(sweep(180, 90, 0.08, "triangle") * 0.6, noise(0.04, 8) * decay(_n(0.04), 70) * 0.4),
               *[sine(f, 0.06) * decay(_n(0.06), 20) * 0.35 for f in (1319, 1568, 2093)])


def fx_paddle():
    x = noise(0.16, 9)
    return lowpass(x, 0.2) * decay(_n(0.16), 18) * 1.2


def fx_crash():
    return mix(noise(0.5, 10) * decay(_n(0.5), 7) * 0.7, sweep(500, 60, 0.5, "square", 0.5) * decay(_n(0.5), 6) * 0.35)


def fx_tech():
    return sweep(300, 1200, 0.22, "square", 0.25) * env(_n(0.22), 0.005, 0.05, 0.6, 0.06) * 0.35


def fx_save():
    return echo(seq(sine(784, 0.12) * decay(_n(0.12), 10), sine(1175, 0.3) * decay(_n(0.3), 7)) * 0.45, 0.15, 0.3)


def fx_knock():
    """Two raps on a wooden door."""
    rap = mix(sweep(240, 150, 0.07, "triangle") * decay(_n(0.07), 45) * 0.8, lowpass(noise(0.03, 13), 0.4) * decay(_n(0.03), 120) * 0.5)
    return seq(rap, np.zeros(_n(0.09)), rap * 0.85)


def fx_step():
    return noise(0.03, 12) * decay(_n(0.03), 120) * 0.15


def fx_throw():
    """Something heavy flung end over end: a low, wobbling whoosh."""
    x = noise(0.3, 14)
    x = lowpass(x, 0.12) - lowpass(x, 0.02)
    wobble = 0.6 + 0.4 * np.sin(np.linspace(0, 7 * math.pi, len(x)))
    return x * np.sin(np.linspace(0, math.pi, len(x))) * wobble * 1.6


def fx_snare():
    """A net dropping over someone: a rope swish and the thump of its weights."""
    swish = noise(0.16, 15)
    swish = (swish - lowpass(swish, 0.3)) * np.sin(np.linspace(0, math.pi, len(swish))) * 0.45
    thump = sweep(150, 70, 0.1, "triangle") * decay(_n(0.1), 30) * 0.6
    return seq(swish, thump)


def fx_block():
    """A hit turned aside: a dull clack, and a short ring like a staff on a buckle."""
    clack = mix(sweep(520, 300, 0.05, "square", 0.25) * decay(_n(0.05), 70) * 0.45, noise(0.03, 16) * decay(_n(0.03), 110) * 0.35)
    ring = mix(sine(1760, 0.18), sine(2350, 0.18) * 0.5) * decay(_n(0.18), 22) * 0.22
    return mix(clack, ring)


def fx_stagger():
    """Poise broken: a heavy thud with a drop under it."""
    return mix(sweep(180, 50, 0.22, "sine") * decay(_n(0.22), 12) * 0.8,
               sweep(320, 90, 0.16, "square", 0.5) * decay(_n(0.16), 22) * 0.35,
               noise(0.08, 17) * decay(_n(0.08), 50) * 0.4)


SFX = {name[3:]: fn for name, fn in globals().items() if name.startswith("fx_")}


def main():
    args = sys.argv[1:]
    out = next((a for a in args if not a.startswith("only=")), os.path.join(os.path.dirname(__file__), "..", "..", "game", "assets", "audio"))
    only = next((a[5:].split(",") for a in args if a.startswith("only=")), None)
    for name, fn in SFX.items():
        if only is None or name in only:
            write(os.path.join(out, "sfx", f"{name}.wav"), fn())
    for name, tune in TUNES.items():
        if only is None or name in only:
            write_stereo(os.path.join(out, "music", f"{name}.wav"), music.render(tune))
            print(name, f"{len(tune['chords']) * tune['beats'] * 60 / tune['bpm']:.1f}s")
    print("ok")


if __name__ == "__main__":
    main()
