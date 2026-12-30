"""Builds the game's sound effects. Run from the repository root: python Tools/make_sounds.py

Several are built from free recordings (see CREDITS.txt), so building them needs ffmpeg and a connection.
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
PREVIEWS = "https://cdn.freesound.org/previews/"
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


def fetch(url, file):
    """Downloads a file once."""
    if not file.exists():
        request = urllib.request.Request(url, headers={"User-Agent": "sound-builder"})
        with urllib.request.urlopen(request) as response:
            file.write_bytes(response.read())
    return file


def download(work, pack, member):
    """One recording out of a free (CC0) pack on opengameart.org."""
    with zipfile.ZipFile(fetch(PACKS + pack, work / pack)) as files:
        return files.extract(member, work)


def recording(path, speed):
    """A recording as samples from its first audible moment, played faster by the given factor."""
    command = ["ffmpeg", "-v", "error", "-i", path, "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"]
    samples = np.frombuffer(subprocess.run(command, capture_output=True, check=True).stdout, np.float32)
    samples = samples.astype(float) / np.abs(samples).max()
    samples = samples[np.argmax(np.abs(samples) > 0.05):]
    return np.interp(np.arange(0, len(samples) - 1, speed), np.arange(len(samples)), samples)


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


# The clash's shape over time, measured from the reference Joshua picked: loudness, then the level
# in dB of each frequency band. Only these numbers come from it, none of its audio.
BANDS = [50, 200, 500, 1000, 2000, 3000, 4500, 6500, 9000, 13000, 18000]
SHAPE = [
    # seconds, loudness, band levels
    (0.00, 0.30, -40, -48, -53, -55, -57, -62, -60, -60, -66, -72),
    (0.10, 0.90, -35, -44, -43, -47, -46, -46, -48, -52, -52, -54),
    (0.20, 0.97, -41, -43, -43, -43, -45, -43, -43, -44, -43, -48),
    (0.30, 0.95, -37, -48, -48, -45, -45, -44, -45, -45, -45, -44),
    (0.40, 0.90, -39, -45, -46, -43, -41, -40, -39, -47, -50, -54),
    (0.55, 1.00, -38, -47, -50, -46, -41, -40, -41, -47, -50, -57),
    (0.70, 0.85, -37, -48, -47, -45, -45, -41, -43, -49, -54, -61),
    (0.82, 0.80, -34, -52, -51, -49, -48, -46, -50, -51, -60, -66),
    (0.95, 0.55, -37, -52, -54, -53, -52, -50, -54, -59, -62, -68),
    (1.08, 0.00, -45, -60, -68, -69, -72, -71, -68, -72, -73, -76),
]
# Where the screeching tones inside the grind sit over time
TONES = [
    ([0.0, 0.2, 0.35, 0.5, 0.7, 1.08], [2900, 3200, 5400, 3000, 4600, 3400]),
    ([0.0, 0.2, 0.45, 0.6, 0.85, 1.08], [2100, 2300, 3400, 3800, 2750, 2700]),
]
CLASH_PITCH = 1.15  # raises the whole measured shape, to taste


def metallic(samples):
    """Rings the sound through a small piece of metal. It dies too fast to be heard as a note."""
    t = times(0.08)
    # Frequencies that aren't multiples of each other sound like struck metal
    body = sum(np.sin(2 * np.pi * frequency * t) for frequency in (2150, 3340, 4870, 6420))
    body *= np.exp(-t / 0.018)
    count = len(samples) + len(t)
    ring = np.fft.irfft(np.fft.rfft(samples, count) * np.fft.rfft(body, count), count)[:len(samples)]
    return samples + 0.7 * ring * np.abs(samples).max() / np.abs(ring).max()


def shaped(samples, t, pace):
    """Gives a texture the measured balance of frequencies at every moment, played through at pace."""
    size, hop = 2048, 512
    window = np.hanning(size)
    frequency = np.fft.rfftfreq(size, 1 / RATE)
    members = [(frequency >= low * CLASH_PITCH) & (frequency < high * CLASH_PITCH)
               for low, high in zip(BANDS, BANDS[1:])]
    centres = np.log([np.sqrt(low * high) * CLASH_PITCH for low, high in zip(BANDS, BANDS[1:])])
    moments = [row[0] for row in SHAPE]
    padded = np.pad(samples, size)
    out = np.zeros(len(padded))
    for first in range(0, len(padded) - size, hop):
        spectrum = np.fft.rfft(padded[first:first + size] * window)
        now = (first - size / 2) / RATE * pace
        gains = []
        for band, inside in enumerate(members):
            target = 10 ** (np.interp(now, moments, [row[band + 2] for row in SHAPE]) / 10)
            gains.append(np.sqrt(target / (np.sum(np.abs(spectrum[inside]) ** 2) + 1e-9)))
        spectrum *= np.interp(np.log(np.maximum(frequency, 1)), centres, gains) * (frequency >= BANDS[0])
        out[first:first + size] += np.fft.irfft(spectrum, size) * window
    out = out[size:size + len(t)]
    # Follow the measured loudness exactly
    power = np.sqrt(np.convolve(out ** 2, np.ones(size) / size, "same")) + 1e-9
    return out / power * np.interp(t * pace, moments, [row[1] for row in SHAPE])


def clash(rng, seconds=0.6):
    """Both beys grinding against each other: a quick swell, a long harsh scrape and a fade."""
    t = times(seconds)
    pace = SHAPE[-1][0] / seconds  # squeezes the measured shape into a shorter clash
    with tempfile.TemporaryDirectory() as folder:
        work = Path(folder)
        texture = np.zeros(len(t))
        for number, speed in [(2, 2.3), (5, 1.7), (7, 2.8)]:
            path = download(work, "scrapes.zip", f"scrape-{number}.wav")
            texture += steady(rng, recording(path, speed * CLASH_PITCH), len(t))
    # A little noise fills the bands the recordings barely reach
    texture += 0.5 * noise(rng, len(t), 60, 14000)
    mix = shaped(texture, t, pace)
    screeching = np.zeros(len(t))
    for moments, pitches in TONES:
        tremble = 1 + 0.03 * noise(rng, len(t), 30, 120)
        screeching += np.sin(phase(np.interp(t * pace, moments, pitches) * CLASH_PITCH * tremble))
    mix += 0.25 * screeching * np.interp(t * pace, [row[0] for row in SHAPE], [row[1] for row in SHAPE])
    return fade_edges(np.tanh(1.8 * metallic(mix) / np.abs(mix).max()), attack=0.008, release=0.08)


def clink(rng):
    """Two metal edges only just touching, for hits that do little or no damage."""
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


# ----- The start and end of a match: drums and brass, like the last bell of a title fight -----


def drum(rng, pitch, length):
    """A big skin drum: a deep note that drops, with the slap of the stick."""
    t = times(length)
    body = np.sin(phase(pitch * (1 + 1.4 * np.exp(-t / 0.03)))) * np.exp(-t / (length / 4))
    slap = noise(rng, len(t), 300, 3000) * np.exp(-t / 0.012)
    return fade_edges(body + 0.5 * slap, release=0.05)


def plate(length, pitch, decay):
    """A struck sheet of metal."""
    t = times(length)
    ring = sum(level * np.sin(2 * np.pi * pitch * ratio * t) * np.exp(-t / (decay / ratio))
               for ratio, level in [(1.0, 1.0), (1.47, 0.7), (2.09, 0.6), (2.83, 0.4), (3.91, 0.25)])
    return fade_edges(ring, release=0.05)


def brass(notes, length):
    """A short chord that opens up brightly as it starts."""
    t = times(length)
    out = np.zeros(len(t))
    bright = 1 - np.exp(-t / 0.05)
    for note in notes:
        vibrato = 1 + 0.004 * np.sin(2 * np.pi * 5.5 * t) * np.minimum(1, t / 0.3)
        angle = phase(note * vibrato)
        for harmonic in range(1, 13):
            out += np.sin(harmonic * angle) / harmonic * bright ** (harmonic / 3)
    swell = np.minimum(1, t / 0.015) * np.minimum(1, (length - t) / (0.5 * length))
    return out * swell / np.abs(out).max()


def place(length, *parts):
    """Lays parts, given as (seconds, level, samples), into one sound."""
    out = np.zeros(int(RATE * length))
    for start, level, samples in parts:
        first = int(RATE * start)
        piece = samples[:len(out) - first]
        out[first:first + len(piece)] += level * piece / np.abs(samples).max()
    return fade_edges(out, release=0.05)


def count(rng):
    """A number of the countdown: a drum with a short brass stab."""
    return place(0.6, (0, 1.0, drum(rng, 65, 0.5)), (0, 0.6, brass((146.8, 220.0, 293.7), 0.3)))


def go(rng):
    """Play starts: the same hit, higher and held."""
    return place(1.2,
                 (0, 1.0, drum(rng, 55, 1.0)), (0, 0.8, brass((220.0, 293.7, 440.0, 587.3), 1.0)),
                 (0, 0.2, plate(0.9, 880, 0.4)))


def finish(rng):
    """The deciding blow: one deep drum under a ring of metal."""
    return place(1.0, (0, 1.0, drum(rng, 55, 0.9)), (0, 0.35, plate(0.9, 620, 0.35)))


def shutter(rng):
    """Both shutters slamming together."""
    clank = plate(0.45, 230, 0.12)
    grit = noise(rng, len(clank), 800, 6000) * np.exp(-times(0.45) / 0.025)
    return place(0.5, (0, 0.9, clank), (0, 0.7, grit), (0, 0.8, drum(rng, 80, 0.3)))


def winner(rng):
    """The winner lands: two quick brass stabs, then a held chord over the drum."""
    low = (146.8, 220.0, 293.7)          # D, A, D
    high = (196.0, 293.7, 392.0, 493.9)  # G major, one step up
    return place(1.6,
                 (0.00, 0.9, drum(rng, 65, 0.6)), (0.00, 0.6, brass(low, 0.14)),
                 (0.16, 0.6, brass(low, 0.14)),
                 (0.32, 0.9, drum(rng, 55, 1.0)), (0.32, 0.8, brass(high, 1.2)),
                 (0.32, 0.2, plate(1.2, 880, 0.5)))


def rustle(rng):
    """Dry twigs touching the ground."""
    parts = [(rng.uniform(0, 0.07), rng.uniform(0.3, 1.0),
              noise(rng, int(0.02 * RATE), 1500, 7000) * np.exp(-times(0.02) / 0.004))
             for _ in range(9)]
    return place(0.12, *parts)


def draw(rng):
    """Nobody won: a dull drum, then an empty wind."""
    t = times(3.0)
    wind = noise(rng, len(t), 250, 800) * (0.65 + 0.35 * np.sin(2 * np.pi * 0.7 * t - 1.5))
    wind *= np.minimum(1, t / 0.8) * np.minimum(1, (3.0 - t) / 1.2)
    return place(3.0, (0, 0.8, drum(rng, 45, 0.8)), (0, 0.6, wind))


# ----- Beast powers: soft hum when one is ready, then each beast's own sound as it appears -----


def curve(t, moments, values):
    return np.interp(t, moments, values)


def unit(samples):
    return samples / np.abs(samples).max()


def freed(work, path, speed, length, attack, release):
    """The start of a free (CC0) recording's preview on freesound.org, with soft ends."""
    samples = recording(str(fetch(PREVIEWS + path, work / path.split("/")[-1])), speed)
    return fade_edges(samples[:int(length * RATE)].copy(), attack, release)


def hall(rng, samples, length, amount):
    """A short echoing space around a sound."""
    t = times(length)
    tail = noise(rng, len(t), 200, 6000) * np.exp(-t / (length / 5))
    count = len(samples) + len(t)
    wet = np.fft.irfft(np.fft.rfft(samples, count) * np.fft.rfft(tail, count), count)
    return np.pad(unit(samples), (0, len(t))) + amount * unit(wet)


def lowpass(samples, cutoff):
    """Takes the hiss off a recording."""
    spectrum = np.fft.rfft(samples)
    spectrum *= 1 / (1 + (np.fft.rfftfreq(len(samples), 1 / RATE) / cutoff) ** 4)
    return np.fft.irfft(spectrum, len(samples))


def power_ready():
    """A gauge is full: a low, soft hum that swells and settles."""
    t = times(1.1)
    hum = sum(level * np.sin(2 * np.pi * f * t) for f, level in
              [(98, 1.0), (98.9, 0.8), (196, 0.45), (294.6, 0.22), (392, 0.08)])
    return unit(hum) * curve(t, [0, 0.35, 0.6, 1.1], [0, 1, 0.85, 0]) ** 1.5


def power_dragon(work):
    """A breath of wind that starts with a push."""
    air = lowpass(freed(work, "449/449996_3217484-hq.mp3", 0.85, 1.0, 0.04, 0.45), 3500)
    t = times(len(air) / RATE)[:len(air)]
    return air * (1 + 1.2 * np.exp(-((t - 0.08) / 0.06) ** 2))


def power_tiger(rng, work):
    """Three claw swipes through the air. No metal and no grinding, unlike the clash."""
    def slash(name, speed):
        swish = recording(download(work, "swishes.zip", f"swishes/{name}.wav"), speed)
        t = times(0.22)
        rip = noise(rng, len(t), 2500, 9000) * curve(t, [0, 0.066, 0.22], [0, 1, 0]) ** 2
        return place(0.3, (0, 1.0, swish), (0.01, 0.9, rip)) * np.abs(swish).max()

    first, second = slash("swish-10", 0.65), slash("swish-11", 0.7)
    swipes = place(0.6, (0, 1.0, first), (0.13, 1.0, second), (0.26, 1.0, first))
    return hall(rng, swipes, 0.35, 0.15)


def power_bird(work):
    """A rush of fire that bursts and dies down."""
    rush = freed(work, "267/267887_5025429-hq.mp3", 1.0, 1.19, 0.01, 0.3)
    ball = freed(work, "683/683179_2578040-hq.mp3", 1.0, 1.3, 0.005, 0.5)
    burst = freed(work, "539/539972_12029332-hq.mp3", 1.0, 0.7, 0.005, 0.2)
    return place(1.35, (0, 0.8, rush), (0.05, 1.0, ball), (0.05, 0.6, burst))


def power_tortoise(rng):
    """A mountain settling: a ground-shaking thud, stone grit, and a deep shell-like bell."""
    t = times(1.4)
    rumble = noise(rng, len(t), 30, 160) * curve(t, [0, 0.05, 1.4], [0, 1, 0])
    gong = sum(level * np.sin(2 * np.pi * f * t) * np.exp(-t / d)
               for f, level, d in [(98, 0.8, 0.7), (233, 0.8, 0.6), (371, 0.7, 0.5), (587, 0.5, 0.35), (911, 0.3, 0.25)])
    gong *= 1 + 0.25 * np.sin(2 * np.pi * 6 * t)
    g = times(0.35)
    stone = noise(rng, len(g), 200, 2500) * np.exp(-g / 0.07) * (0.4 + 0.6 * np.abs(noise(rng, len(g), 20, 70)))
    # Driven hard, so that the low notes still carry on a phone's speaker
    thud = np.tanh(3 * unit(drum(rng, 62, 1.0)))
    mix = place(1.5, (0, 0.45, thud), (0, 0.9, stone), (0.02, 1.0, fade_edges(gong, 0.01, 0.2)), (0, 0.2, rumble))
    return np.tanh(2 * unit(mix))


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
    save("clash", clash(np.random.default_rng(4)), peak=0.55)
    save("clash_light", clink(np.random.default_rng(3)), peak=0.75)
    rng = np.random.default_rng(7)
    rng.standard_normal(6 * len(times(0.5)))  # this take of the three below starts here
    save("wall", wall(rng))
    save("scratch", scratch(rng))
    save("scratch_hard", scratch_hard(rng))
    for sound in (count, go, finish, shutter, winner, rustle, draw):
        save(sound.__name__, sound(np.random.default_rng(11)), peak=0.8)
    save("power_ready", power_ready(), peak=0.3)
    save("power_tortoise", power_tortoise(np.random.default_rng(26)), peak=0.85)
    with tempfile.TemporaryDirectory() as folder:
        work = Path(folder)
        save("power_dragon", power_dragon(work), peak=0.85)
        save("power_tiger", power_tiger(np.random.default_rng(31), work), peak=0.85)
        save("power_bird", power_bird(work), peak=0.85)
