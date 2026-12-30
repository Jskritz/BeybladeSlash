"""Builds the game's sound effects. Run from the repository root: python Tools/make_sounds.py

The clash is mixed from free recordings, so building it needs ffmpeg and a connection.
"""
import subprocess
import tempfile
import urllib.request
import wave
import zipfile
from pathlib import Path

import numpy as np

RATE = 44100
PACKS = "https://opengameart.org/sites/default/files/"
OUTPUT = Path(__file__).resolve().parent.parent / "BeybladeSlash" / "Assets" / "Audio"


def times(seconds):
    return np.arange(int(RATE * seconds)) / RATE


def noise(rng, count, low, high):
    """Noise between two frequencies. It repeats without a seam, so it can loop."""
    spectrum = np.fft.rfft(rng.standard_normal(count))
    frequency = np.fft.rfftfreq(count, 1 / RATE)
    # Soft edges, so that the band doesn't ring
    spectrum *= 1 / (1 + (low / np.maximum(frequency, 1)) ** 4) / (1 + (frequency / high) ** 4)
    band = np.fft.irfft(spectrum, count)
    return band / np.abs(band).max()


def fade_edges(samples, attack=0.001, release=0.01):
    rise, fall = int(RATE * attack), int(RATE * release)
    samples[:rise] *= np.linspace(0, 1, rise)
    samples[-fall:] *= np.linspace(1, 0, fall)
    return samples


def phase(frequency):
    """The phase of a tone whose frequency changes from sample to sample."""
    return 2 * np.pi * np.cumsum(frequency) / RATE


def screech(rng, count, pitch, roughness=0.035):
    """Steel dragged over steel: harsh tones whose pitch trembles, so they never ring cleanly."""
    mix = np.zeros(count)
    # Frequencies that aren't multiples of each other sound like struck metal
    for ratio, level in [(1.0, 1.0), (1.47, 0.8), (2.09, 0.55), (2.83, 0.35)]:
        tremble = 1 + roughness * noise(rng, count, 40, 180)
        angle = phase(pitch * ratio * tremble)
        mix += level * np.tanh(3 * np.sin(angle + 1.8 * np.sin(angle * 0.503)))
    return mix / np.abs(mix).max()


def chop(angle, depth):
    """Sharp pulses, one for every turn, as if two spinning edges keep catching each other."""
    return 1 - depth + depth * (0.5 + 0.5 * np.cos(angle)) ** 3


def download(work, pack, member):
    """One recording out of a free (CC0) pack on opengameart.org."""
    archive = work / pack
    if not archive.exists():
        request = urllib.request.Request(PACKS + pack, headers={"User-Agent": "sound-builder"})
        with urllib.request.urlopen(request) as response:
            archive.write_bytes(response.read())
    with zipfile.ZipFile(archive) as files:
        return files.extract(member, work)


def recording(path, speed):
    """A recording as samples from its first audible moment, played faster by the given factor."""
    command = ["ffmpeg", "-v", "error", "-i", path, "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"]
    samples = np.frombuffer(subprocess.run(command, capture_output=True, check=True).stdout, np.float32)
    samples = samples.astype(float) / np.abs(samples).max()
    samples = samples[np.argmax(np.abs(samples) > 0.05):]
    return np.interp(np.arange(0, len(samples) - 1, speed), np.arange(len(samples)), samples)


def band(samples, low, high):
    spectrum = np.fft.rfft(samples)
    frequency = np.fft.rfftfreq(len(samples), 1 / RATE)
    spectrum *= 1 / (1 + (low / np.maximum(frequency, 1)) ** 4) / (1 + (frequency / high) ** 6)
    return np.fft.irfft(spectrum, len(samples))


def steady(rng, samples, count):
    """Overlapping grains from the loudest parts of a recording, so that it scratches without pauses."""
    size = int(0.12 * RATE)
    power = np.convolve(samples ** 2, np.ones(size) / size, "valid")
    starts = np.where(power > 0.35 * power.max())[0]
    out = np.zeros(count + size)
    for first in range(0, count, size // 3):
        start = rng.choice(starts)
        out[first:first + size] += samples[start:start + size] * np.hanning(size) / np.sqrt(power[start])
    return out[:count] / np.abs(out[:count]).max()


def clash(seconds=0.6):
    """A hit, then both beys scraping against each other, getting duller as it dies away."""
    t = times(seconds)
    with tempfile.TemporaryDirectory() as folder:
        work = Path(folder)
        scrapes = []
        for number, speed in [(2, 2.3), (5, 1.7), (7, 2.8)]:
            path = download(work, "scrapes.zip", f"scrape-{number}.wav")
            scrapes.append(steady(np.random.default_rng(4), recording(path, speed * 1.12), len(t)))
        path = download(work, "sword_clash_-_starninjas_0.zip", "sword_clash.6.ogg")
        hit = recording(path, 1.12)[:int(0.18 * RATE)]
    # A short rise takes the edge off the strike
    hit = fade_edges(hit * np.linspace(1, 0, len(hit)) ** 2, attack=0.012)
    grind = sum(scrapes)
    grind *= np.minimum(1, (seconds - t) / (0.45 * seconds)) / np.abs(grind).max()
    grind[:len(hit)] += 0.45 * hit
    # The top end closes over the clip, so that it doesn't finish on a high note
    close = np.clip(t / (0.7 * seconds), 0, 1)
    mix = band(grind, 170, 7000) * (1 - close) + band(grind, 170, 2800) * close
    # Held back at first, so that the opening doesn't jump out over the scrape
    swell = np.interp(t, [0, 0.2], [0.55, 1])
    return fade_edges(np.tanh(2.2 * mix / np.abs(mix).max()) * swell, attack=0.008, release=0.05)


def clink(rng):
    """Two metal edges only just touching, for slow hits."""
    t = times(0.1)
    # Frequencies that aren't multiples of each other sound like struck metal
    ring = sum(level * np.sin(2 * np.pi * frequency * t) * np.exp(-t / decay)
               for frequency, decay, level in [(1900, 0.022, 1.0), (2990, 0.016, 0.6), (4520, 0.010, 0.3)])
    tick = noise(rng, len(t), 1800, 6500) * np.exp(-t / 0.004)
    mix = ring + 0.7 * tick
    return fade_edges(mix / np.abs(mix).max(), release=0.02)


def wall(rng):
    """A shorter, thinner version of the clash: a tick and a brief scrape."""
    t = times(0.18)
    grind = 0.5 * screech(rng, len(t), 1500) + 0.8 * noise(rng, len(t), 1500, 6000)
    grind *= chop(phase(np.full(len(t), 40.0)), 0.6) * np.exp(-t / 0.05)
    tick = noise(rng, len(t), 800, 5000) * np.exp(-t / 0.008)
    mix = grind + 0.9 * tick
    return fade_edges(mix / np.abs(mix).max(), release=0.03)


def loop_chop(count, rate, depth):
    # A whole number of pulses, so that the loop has no seam
    return chop(2 * np.pi * rate * np.arange(count) / count, depth)


def scratch(rng):
    """A tip scraping the floor, as a one second loop. The light layer of a hold."""
    count = RATE
    grain = noise(rng, count, 25, 90)
    mix = noise(rng, count, 1500, 5000) * (0.7 + 0.3 * grain) + 0.3 * noise(rng, count, 200, 700)
    mix *= loop_chop(count, 6, 0.45)
    return mix / np.abs(mix).max()


def scratch_hard(rng):
    """Heavy friction with a screech in it. Fades in over the light layer as the pull grows."""
    count = RATE
    grain = noise(rng, count, 40, 140)
    squeal = np.zeros(count)
    for frequency in (1250, 1840, 2610):
        wobble = 1.5 * np.sin(2 * np.pi * 6 * np.arange(count) / count)
        squeal += np.tanh(3 * np.sin(2 * np.pi * frequency * np.arange(count) / RATE + wobble))
    mix = noise(rng, count, 900, 7000) * (0.6 + 0.4 * grain) + 0.12 * squeal * (0.5 + 0.5 * grain)
    mix = np.tanh(2 * mix * loop_chop(count, 12, 0.5))
    return mix / np.abs(mix).max()


def save(name, samples, peak=0.9):
    pcm = (samples / np.abs(samples).max() * peak * 32767).astype("<i2")
    with wave.open(str(OUTPUT / f"{name}.wav"), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(pcm.tobytes())


if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    # The same sounds on every run. Each seed is fixed to the take that was picked by ear.
    save("clash", clash(), peak=0.75)
    save("clash_light", clink(np.random.default_rng(3)), peak=0.75)
    rng = np.random.default_rng(7)
    rng.standard_normal(6 * len(times(0.5)))  # this take of the three below starts here
    save("wall", wall(rng))
    save("scratch", scratch(rng))
    save("scratch_hard", scratch_hard(rng))
