"""Builds the game's sound effects. Run from the repository root: python Tools/make_sounds.py"""
import wave
from pathlib import Path

import numpy as np

RATE = 44100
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


def blow(rng, pitch, length=0.4):
    """One metal edge catching the other: a snap followed by a short ring."""
    t = times(length)
    ring = sum(level * np.sin(2 * np.pi * pitch * ratio * t) * np.exp(-t / (0.09 / ratio))
               for ratio, level in [(1.0, 1.0), (1.53, 0.7), (2.21, 0.6), (3.37, 0.4)])
    snap = noise(rng, len(t), 1500, 9000) * np.exp(-t / 0.009)
    return fade_edges(0.5 * ring + 1.2 * snap)


def add_trail(rng, samples, seconds, level):
    """The sound echoing away after it stops."""
    t = times(seconds)
    echo = noise(rng, len(t), 700, 6000) * np.exp(-t / (seconds / 5))
    count = len(samples) + len(t)
    wet = np.fft.irfft(np.fft.rfft(samples, count) * np.fft.rfft(echo, count), count)
    dry = np.pad(samples, (0, len(t)))
    return dry + level * wet * np.abs(dry).max() / np.abs(wet).max()


def clash(rng, struggle=0.6):
    """Two beys locked together for a moment: steady grinding, with blows traded at uneven times."""
    t = times(struggle + 0.15)
    # The grind holds its strength, so that the blows sit on one struggle instead of bouncing apart
    hold = np.minimum(1, (t[-1] - t) / 0.25)
    grind = 0.8 * noise(rng, len(t), 1800, 7000) + 0.35 * screech(rng, len(t), 1700, roughness=0.06)
    grind *= hold * (0.85 + 0.15 * noise(rng, len(t), 5, 20))
    mix = 0.55 * grind

    # A heavy opening hit, then quicker ones of different weight
    start = 0.0
    strength = 1.0
    while start < struggle:
        hit = blow(rng, rng.uniform(900, 2300))
        first = int(RATE * start)
        hit = hit[:len(mix) - first]
        mix[first:first + len(hit)] += strength * hit
        start += rng.uniform(0.04, 0.13)
        strength = rng.uniform(0.35, 0.9)
    mix[:len(t)] += 1.2 * np.sin(phase(70 + 90 * np.exp(-t / 0.04))) * np.exp(-t / 0.07)

    mix = np.tanh(2.0 * mix / np.abs(mix).max() * 1.5)
    return fade_edges(add_trail(rng, mix, 0.6, 0.35), release=0.15)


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
    save("clash", clash(np.random.default_rng(11)))
    rng = np.random.default_rng(7)
    rng.standard_normal(6 * len(times(0.5)))  # this take of the three below starts here
    save("wall", wall(rng))
    save("scratch", scratch(rng))
    save("scratch_hard", scratch_hard(rng))
