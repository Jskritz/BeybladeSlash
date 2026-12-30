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


def tone(t, frequency, decay):
    return np.sin(2 * np.pi * frequency * t) * np.exp(-t / decay)


def fade_edges(samples, attack=0.001, release=0.01):
    rise, fall = int(RATE * attack), int(RATE * release)
    samples[:rise] *= np.linspace(0, 1, rise)
    samples[-fall:] *= np.linspace(1, 0, fall)
    return samples


def clash(rng):
    """Two metal tops striking: a hard crack, a ringing edge and a low thump."""
    t = times(0.32)
    # Frequencies that aren't multiples of each other sound like struck metal
    partials = [(830, 0.070, 0.7), (1570, 0.085, 1.0), (2440, 0.065, 0.8),
                (3710, 0.045, 0.6), (5230, 0.030, 0.4)]
    ring = sum(level * tone(t, frequency, decay) for frequency, decay, level in partials)
    crack = noise(rng, len(t), 1500, 9000) * np.exp(-t / 0.018)
    thump = np.sin(2 * np.pi * (70 * t + 90 * 0.04 * (1 - np.exp(-t / 0.04)))) * np.exp(-t / 0.05)
    mix = 0.45 * ring + 1.3 * crack + 1.1 * thump
    return fade_edges(np.tanh(1.6 * mix / np.abs(mix).max() * 1.5), release=0.04)


def wall(rng):
    """A short, dull tap."""
    t = times(0.09)
    mix = 0.8 * tone(t, 320, 0.018) + 0.5 * noise(rng, len(t), 500, 2500) * np.exp(-t / 0.012)
    return fade_edges(mix / np.abs(mix).max(), attack=0.002)


def scratch(rng):
    """A tip grinding on the floor, as a one second loop."""
    count = RATE
    hiss = noise(rng, count, 1800, 5500)
    # Uneven swells make it grain like a scrape instead of a steady hiss
    grain = noise(rng, count, 18, 70)
    mix = hiss * (0.65 + 0.35 * grain) + 0.25 * noise(rng, count, 200, 700)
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
    rng = np.random.default_rng(7)  # the same sounds on every run
    for make in (clash, wall, scratch):
        save(make.__name__, make(rng))
