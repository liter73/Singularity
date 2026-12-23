"""Composes the music and the signals of the game. Nothing is sampled, every sound is calculated here.

Usage: python3 Tools/BuildSound.py [folder]     (needs numpy, scipy and ffmpeg with libvorbis; set FFMPEG if it is not in PATH)
The result goes to Game/Sounds. The same numbers give the same music, so the files change only together with this script.
"""
import os
import subprocess
import sys
from concurrent.futures import ProcessPoolExecutor

import numpy as np
from scipy.signal import butter, fftconvolve, sosfilt

RATE = 44100
NOTES = {n: i for i, n in enumerate(["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"])}


def hz(note):
    """Frequency of a MIDI note."""
    return 440 * 2 ** ((note - 69) / 12)


def midi(name):
    """'F#4' as a MIDI note."""
    return NOTES[name[:-1]] + 12 * (int(name[-1]) + 1)


def low(x, cut, order=2):
    return sosfilt(butter(order, cut, fs=RATE, output="sos"), x, axis=-1)


def high(x, cut, order=2):
    return sosfilt(butter(order, cut, "highpass", fs=RATE, output="sos"), x, axis=-1)


def ends(x, attack, release):
    """Soft start and end, so that no note clicks."""
    a, r = max(1, int(attack * RATE)), max(1, int(release * RATE))
    x[:a] *= np.sin(np.linspace(0, np.pi / 2, a)) ** 2
    x[-r:] *= np.cos(np.linspace(0, np.pi / 2, r)) ** 2
    return x


# Instruments. Each returns one channel.
def piano(f, long, force):
    """A soft electric piano: one sine bends another, the bend fades faster than the tone."""
    t = np.arange(int((long + .5) * RATE)) / RATE
    bend = (.5 + 1.1 * force) * np.exp(-t * 5) * np.sin(2 * np.pi * f * t)
    bell = .10 * force * np.exp(-t * 14) * np.sin(2 * np.pi * f * 7.01 * t)
    return ends((np.sin(2 * np.pi * f * t + bend) + bell) * np.exp(-t * (.9 + f / 900)) * force, .004, .4)


def pluck(f, force):
    """A thumb piano: a round tone with a short wooden knock."""
    t = np.arange(int(1.4 * RATE)) / RATE
    tone = np.sin(2 * np.pi * f * t) * np.exp(-t * 4.2) + .22 * np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t * 7) \
        + .10 * np.sin(2 * np.pi * f * 5.4 * t) * np.exp(-t * 30)
    return ends(tone * force, .002, .2)


def pad(f, long, force):
    """Slow strings: a few voices slightly out of tune, only the lower overtones."""
    t = np.arange(int((long + 1.6) * RATE)) / RATE
    x = sum(np.sin(2 * np.pi * f * d * k * t + p) / k ** 1.8
            for d, p in ((.9965, 0), (1.0, 2.1), (1.0038, 4.0)) for k in (1, 2, 3, 4, 5))
    return ends(x * force / 3 * (1 + .12 * np.sin(2 * np.pi * .21 * t)), 1.1, 1.5)


def bass(f, long, force):
    t = np.arange(int((long + .1) * RATE)) / RATE
    return ends((np.sin(2 * np.pi * f * t) + .25 * np.sin(4 * np.pi * f * t) * np.exp(-t * 3)) * np.exp(-t * 1.1) * force, .012, .1)


def brush(rng, force, dark):
    t = np.arange(int(.12 * RATE)) / RATE
    return ends(high(rng.standard_normal(len(t)), 3500 if dark else 6500) * np.exp(-t * (32 if dark else 60)) * force * .35, .004, .03)


def thump(force):
    t = np.arange(int(.28 * RATE)) / RATE
    return ends(np.sin(2 * np.pi * (52 * t + 3.2 * (1 - np.exp(-t * 32)))) * np.exp(-t * 13) * force, .003, .05)


class Tape:
    def __init__(self, seconds):
        self.dry = np.zeros((2, int(seconds * RATE) + RATE * 4), np.float32)
        self.wet = np.zeros_like(self.dry)

    def put(self, x, at, side=0.0, room=.3):
        """Adds a sound at a time in seconds. Side goes from -1, left, to 1, right."""
        i = max(0, int(at * RATE))
        x = x[:self.dry.shape[1] - i]
        for c, gain in enumerate((np.cos((side + 1) * np.pi / 4), np.sin((side + 1) * np.pi / 4))):
            self.dry[c, i:i + len(x)] += x * gain
            self.wet[c, i:i + len(x)] += x * gain * room

    def mix(self, seed, seconds, tail=2.4, bright=5200):
        """Adds the echo of a room and sets the loudness."""
        rng = np.random.default_rng(seed)
        t = np.arange(int(tail * RATE)) / RATE
        room = low(rng.standard_normal((2, len(t))) * np.exp(-t * 6.9 / tail) * np.minimum(1, t / .012), bright, 1)
        room /= np.sqrt((room ** 2).sum(axis=1, keepdims=True))
        x = high(self.dry + fftconvolve(self.wet, room, axes=1)[:, :self.dry.shape[1]], 32)
        return low(x[:, :int(seconds * RATE)], 11000, 1)


def loud(x, rms, top=.89):
    """Brings the music to a set average loudness and rounds the few peaks that stick out."""
    level = np.sqrt(np.mean(x ** 2))
    x = x * (rms / max(level, 1e-9))
    return np.tanh(x / top) * top


SHAPES = {"maj9": [0, 4, 7, 11, 14], "maj7": [0, 4, 7, 11], "m9": [0, 3, 7, 10, 14], "m7": [0, 3, 7, 10], "6": [0, 4, 7, 9], "sus": [0, 5, 7, 10], "add9": [0, 4, 7, 14]}
# Melody rhythms of two bars, in quarters: when a note starts and how long it lasts.
PHRASES = [
    [(0, 1.5), (1.5, .5), (2, 2), (5, 1), (6, 2)],
    [(.5, 1), (1.5, 1.5), (3, 1), (4, 3)],
    [(0, 1), (1, 1), (2, 1.5), (3.5, .5), (4, 1.5), (5.5, 2)],
    [(1, 1), (2, 2), (4.5, 1), (5.5, .5), (6, 2)],
    [(0, 3), (3, 1), (4, 1), (5, 3)],
]


def song(name, tempo, scale, home, parts, plan, seed, lead, arps, drums, swing=.0, bright=5200):
    """parts: chords by letter. plan: which part sounds and which layers it has: p pad, e piano, b bass, m melody, a arpeggio, d drums."""
    rng = np.random.default_rng(seed)
    beat = 60 / tempo
    bars = sum(len(parts[k]) for k, _ in plan)
    seconds = bars * 4 * beat + 4
    tape = Tape(seconds)
    ladder = [n for n in range(home - 5, home + 20) if n % 12 in {(NOTES[s]) for s in scale}]
    lines = {}  # A melody is remembered by its part, so it comes back later and becomes familiar.

    def melody(key, chords):
        if key in lines:
            return lines[key]
        place, notes = ladder.index(min(ladder, key=lambda n: abs(n - home - 7))), []
        shapes = [PHRASES[rng.integers(len(PHRASES))] for _ in range(2)]
        for two in range(0, len(chords), 2):
            shape = shapes[0 if two // 2 % 2 == 0 else 1]
            for start, long in shape:
                chord = chords[min(len(chords) - 1, two + int(start // 4))]
                place = int(np.clip(place + rng.choice([-2, -1, -1, 1, 1, 2]), 2, len(ladder) - 3))
                if start % 2 == 0:  # Strong beats rest on a note of the chord.
                    tones = {(chord[0] + s) % 12 for s in SHAPES[chord[1]]}
                    place = min((i for i in range(len(ladder)) if ladder[i] % 12 in tones), key=lambda i: (abs(i - place), i))
                notes.append((two * 4 + start, long, ladder[place]))
        lines[key] = notes
        return notes

    bar = 0
    for part, layers in plan:
        chords = [(midi(c.split(":")[0]), c.split(":")[1]) for c in parts[part]]
        for i, (root, shape) in enumerate(chords):
            at = (bar + i) * 4 * beat
            tones = [root + s for s in SHAPES[shape]]
            middle = [n + 12 * ((60 - n) // 12 + (1 if n % 12 < 4 else 0)) if n < 52 else n for n in tones]
            middle = sorted({n - 12 if n > 74 else n for n in middle})
            if "p" in layers:
                for k, n in enumerate(middle):
                    tape.put(pad(hz(n), 4 * beat, .085), at, (-.7, .7, -.3, .3, 0)[k % 5], .5)
            if "e" in layers:
                hits = [(0, 1.9, .30), (2.5 if i % 2 else 1.5, 1.2, .20)] + ([(3.5, .5, .14)] if i % 4 == 3 else [])
                for start, long, force in hits:
                    for k, n in enumerate(middle):
                        tape.put(piano(hz(n), long * beat, force * rng.uniform(.8, 1.0)), at + (start + swing * (start % 1)) * beat + k * .012 + rng.uniform(0, .008), -.25 + .12 * k, .3)
            if "b" in layers:
                deep = root - 12 if root > 47 else root
                for start, long, force in [(0, 1.7, .42), (2, 1.2, .30)] + ([(3.5, .5, .22)] if i % 2 else []):
                    tape.put(bass(hz(deep + (7 if start == 3.5 else 0)), long * beat, force), at + start * beat, 0, .05)
            if "a" in layers:
                notes = sorted(middle + [n + 12 for n in middle])
                for k in range(8):
                    n = notes[[0, 2, 4, 3, 5, 4, 2, 3][k] % len(notes)] + (12 if arps == "high" else 0)
                    tape.put(pluck(hz(n), rng.uniform(.09, .13) * (1.25 if k % 4 == 0 else 1)), at + (k + swing * (k % 2)) * beat / 2 + rng.uniform(0, .006), .55 if k % 2 else -.55, .45)
            if "d" in layers:
                for k in range(8):
                    tape.put(brush(rng, drums * (.9 if k % 4 == 2 else .45) * rng.uniform(.75, 1), k % 4 == 2), at + (k + swing * (k % 2)) * beat / 2, .3 if k % 2 else -.2, .2)
                tape.put(thump(drums * 1.6), at, 0, .05)
                tape.put(thump(drums * 1.1), at + 2.5 * beat, 0, .05)
        if "m" in layers:
            for start, long, n in melody(part, chords):
                when = (bar * 4 + start + swing * (start % 1)) * beat + rng.uniform(0, .012)
                x = pluck(hz(n), .30 * rng.uniform(.85, 1)) if lead == "pluck" else piano(hz(n), long * beat, .34 * rng.uniform(.85, 1))
                tape.put(x, when, .12, .55)
        bar += len(chords)
    x = loud(tape.mix(seed, seconds, bright=bright), .085)
    a, r = int(.4 * RATE), int(3.5 * RATE)
    x[:, :a] *= np.linspace(0, 1, a)
    x[:, -r:] *= np.linspace(1, 0, r) ** 1.5
    return name, x


def morning():
    return song("morning", 80, "FGACD", 65, {
        "A": ["F2:maj9", "E2:m7", "D2:m9", "C2:maj7"] * 2, "B": ["A#2:maj7", "A2:m7", "G2:m9", "C2:sus", "A#2:maj7", "A2:m7", "G2:m9", "C2:sus"], "O": ["F2:maj9", "D2:m9", "A#2:maj7", "F2:maj9"]},
        [("O", "pe"), ("A", "pebm"), ("A", "pebmd"), ("B", "pebad"), ("A", "pebmad"), ("O", "pea")], 11, "piano", "low", .10, swing=.12)


def night():
    return song("night", 66, "ACDEG", 69, {
        "A": ["A2:m9", "F2:maj7", "C2:maj7", "G2:6"] * 2, "B": ["D2:m9", "A2:m9", "F2:maj7", "E2:m7"], "O": ["A2:m9", "F2:maj7"]},
        [("O", "p"), ("A", "pam"), ("B", "peb"), ("A", "pebam"), ("B", "peba"), ("O", "pa")], 23, "pluck", "low", .06, bright=3600)


def growth():
    return song("growth", 96, "DEF#AB".replace("F#", "f"), 74, {
        "A": ["D2:maj9", "B2:m7", "G2:maj7", "A2:6"] * 2, "B": ["E2:m9", "F#2:m7", "G2:maj7", "A2:sus"] * 2, "O": ["G2:maj7", "A2:6", "D2:maj9", "D2:maj9"]},
        [("O", "pa"), ("A", "pab"), ("A", "pabmd"), ("B", "pebad"), ("A", "pebamd"), ("B", "pebmd"), ("O", "pea")], 37, "pluck", "high", .11)


def signals():
    """Short sounds of the interface. All of them fit the keys of the music."""
    def notes(names, step, make, seconds, gain, room=.35):
        tape = Tape(seconds)
        for i, n in enumerate(names):
            for one in n.split("+"):
                tape.put(make(hz(midi(one))), i * step, 0, room)
        x = tape.mix(5, seconds, tail=1.2)
        x = x / np.abs(x).max() * gain
        r = int(.15 * RATE)
        x[:, -r:] *= np.linspace(1, 0, r)
        return x

    t = np.arange(int(.05 * RATE)) / RATE
    tick = ends(np.sin(2 * np.pi * 1150 * t) * np.exp(-t * 130) + .35 * np.sin(2 * np.pi * 2300 * t) * np.exp(-t * 220), .001, .01)
    swell = Tape(3.4)
    for i, n in enumerate(["F3", "C4", "G4", "A4", "C5"]):
        swell.put(pad(hz(midi(n)), 1.4, .3), i * .08, (i - 2) * .3, .6)
        swell.put(pluck(hz(midi(n) + 12), .35), .9 + i * .09, (i - 2) * .3, .6)
    era = swell.mix(6, 3.4)
    era = era / np.abs(era).max() * .6
    era[:, -RATE // 2:] *= np.linspace(1, 0, RATE // 2)
    return {
        "click": np.stack([tick, tick]) * .22,
        "month": notes(["G5", "C6"], .11, lambda f: pluck(f, .5), 1.0, .30),
        "money": notes(["E6", "A6", "E7"], .06, lambda f: pluck(f, .4), .9, .26),
        "ready": notes(["C5", "F5", "A5"], .10, lambda f: pluck(f, .5), 1.2, .38),
        "win": notes(["F4+A4", "C5", "F5+A5"], .12, lambda f: piano(f, .8, .5), 1.7, .45),
        "record": notes(["F4", "A4", "C5", "F5", "A5+C6+F6"], .11, lambda f: piano(f, 1.2, .5) + .0, 2.4, .5, .5),
        "bad": notes(["D4+F4", "C4+D#4"], .22, lambda f: piano(f, .8, .4), 1.6, .42),
        "era": era,
    }


def write(folder, name, x, quality):
    out = os.path.join(folder, name + ".ogg")
    # Fixed stream numbers and no dates keep the files the same from run to run.
    subprocess.run([os.environ.get("FFMPEG", "ffmpeg"), "-y", "-loglevel", "error", "-f", "f32le", "-ar", str(RATE), "-ac", "2", "-i", "-", "-map_metadata", "-1",
                    "-fflags", "+bitexact", "-flags:a", "+bitexact", "-serial_offset", "1", "-c:a", "libvorbis", "-q:a", str(quality), out], input=x.T.astype("<f4").tobytes(), check=True)
    level = 20 * np.log10(np.sqrt(np.mean(x ** 2)))
    print(f"{name:8} {x.shape[1] / RATE:6.1f} s  {level:6.1f} dB  peak {np.abs(x).max():.2f}  {os.path.getsize(out) / 1024:7.0f} KB")


def make(track):
    return track()


if __name__ == "__main__":
    NOTES["f"] = NOTES["F#"]
    target = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Game", "Sounds")
    os.makedirs(target, exist_ok=True)
    with ProcessPoolExecutor(3) as pool:
        for title, sound in pool.map(make, [morning, night, growth]):
            write(target, title, sound, 1)
    for title, sound in signals().items():
        write(target, title, sound, 3)
