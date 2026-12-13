"""Render the original stereo weather, cockpit instruments and Stormbreak score to Unity WAVs."""

import argparse
import wave
from pathlib import Path

import numpy as np

RATE = 24000
PERIOD = 8
DEFAULT = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources/FieldSound"
TAU = 2 * np.pi


def timebase(seconds):
    return np.arange(round(seconds * RATE)) / RATE


def band_noise(rng, count, low, high):
    """Random-phase, period-complete filtered noise. No filter tail at the loop seam."""
    freq = np.fft.rfftfreq(count, 1 / RATE)
    response = 1 / np.sqrt(1 + (freq / high) ** 6)
    response *= 1 / np.sqrt(1 + (low / np.maximum(1, freq)) ** 6)
    response[0] = 0
    spectrum = (rng.normal(size=len(freq)) + 1j * rng.normal(size=len(freq))) * response
    samples = np.fft.irfft(spectrum, n=count)
    return samples / max(np.std(samples), 1e-8)


def space_noise(rng, count, low, high):
    center = band_noise(rng, count, low, high)
    sides = band_noise(rng, count, low, high)
    return np.column_stack((0.85 * center + 0.44 * sides, 0.85 * center - 0.44 * sides))


def layer(stereo, mono, start, pan, loop=False):
    """Place one short event with equal-power panning, wrapping only for ambient beds."""
    offset = round(start * RATE)
    side = np.array([np.cos(pan * np.pi / 2), np.sin(pan * np.pi / 2)])
    if loop:
        index = (np.arange(len(mono)) + offset) % len(stereo)
        stereo[index] += mono[:, None] * side
    else:
        length = min(len(mono), len(stereo) - offset)
        stereo[offset : offset + length] += mono[:length, None] * side


def attack(t, seconds=0.004):
    return 1 - np.exp(-t / seconds)


def wind(rng, t, lower, upper):
    phase = t / PERIOD * TAU
    swells = 0.72 + 0.23 * np.cos(phase) + 0.15 * np.sin(phase * 3 + 0.7)
    eddies = 0.75 + 0.20 * np.sin(phase * 2 - 0.9) + 0.09 * np.cos(phase * 5)
    base = space_noise(rng, len(t), lower, upper) * swells[:, None]
    return base + 0.30 * space_noise(rng, len(t), upper * 0.85, upper * 2.3) * eddies[:, None]


def climate_bed(climate):
    rng = np.random.default_rng({"rain": 743, "sand": 311, "snow": 913}[climate])
    t = timebase(PERIOD)
    if climate == "rain":
        bed = wind(rng, t, 65, 610) * 0.19
        canopy = 0.85 + 0.15 * np.sin(t / PERIOD * TAU * 2 + 0.2)
        bed += space_noise(rng, len(t), 1250, 7150) * canopy[:, None] * 0.43
        for _ in range(540):
            # Drops striking the canopy have a short noisy attack and a descending drop resonance.
            d = timebase(rng.uniform(0.022, 0.115))
            f = rng.uniform(650, 2600)
            body = np.sin(TAU * f * (d - d * d)) * np.exp(-d * rng.uniform(40, 160))
            tap = band_noise(rng, len(d), 1800, 8450) * np.exp(-d * 180)
            layer(
                bed,
                (body + tap * 0.75) * attack(d, 0.0008) * rng.uniform(0.16, 1.2),
                rng.uniform(0, PERIOD),
                rng.uniform(0.04, 0.96),
                True,
            )
    elif climate == "sand":
        bed = wind(rng, t, 38, 390) * 0.52
        sheets = (0.5 + 0.5 * np.sin(t / PERIOD * TAU * 2 - 0.75)) ** 3
        bed += space_noise(rng, len(t), 650, 3600) * (0.09 + sheets * 0.36)[:, None]
        for _ in range(190):
            d = timebase(rng.uniform(0.012, 0.038))
            grain = band_noise(rng, len(d), 1900, 6700) * np.exp(-d * 210) * attack(d, 0.0007)
            layer(bed, grain * rng.uniform(0.08, 0.6), rng.uniform(0, PERIOD), rng.random(), True)
    else:
        bed = wind(rng, t, 105, 650) * 0.43
        flurry = (0.5 + 0.5 * np.cos(t / PERIOD * TAU * 3 - 1.1)) ** 2
        bed += space_noise(rng, len(t), 1200, 2900) * (0.05 + flurry * 0.19)[:, None]
        # A narrow moving resonance in the wind and sparse ice grains distinguish it from sand.
        whine = np.sin(TAU * 472 * t + 3.6 * np.sin(t / PERIOD * TAU * 2))
        bed += (0.055 * whine * flurry)[:, None]
        for _ in range(43):
            d = timebase(0.12)
            ping = np.sin(TAU * rng.uniform(2200, 4950) * d) * np.exp(-d * 65) * attack(d)
            layer(bed, ping * rng.uniform(0.09, 0.38), rng.uniform(0, PERIOD), rng.random(), True)
    return bed


def bell(t, frequency, decay, bright=0.25):
    return (
        (
            np.sin(TAU * frequency * t)
            + bright * np.sin(TAU * frequency * 2.008 * t) * np.exp(-t * 8)
            + bright * 0.3 * np.sin(TAU * frequency * 4.018 * t) * np.exp(-t * 15)
        )
        * np.exp(-t * decay)
        * attack(t, 0.004)
    )


def pulse():
    rng = np.random.default_rng(711)
    t = timebase(PERIOD)
    bed = np.zeros((len(t), 2))
    for beat in range(8):
        d = timebase(0.40)
        # The double strikes remain legible on small speakers through a muted second harmonic.
        drum = np.sin(TAU * (52 * d + 1.9 * (1 - np.exp(-d * 26))))
        drum += 0.31 * np.sin(TAU * 105 * d)
        layer(bed, drum * attack(d) * np.exp(-d * 11) * 1.1, beat, 0.48, True)
        layer(bed, bell(d, 106.5, 19) * 0.42, beat + 0.34, 0.56, True)
        for half in range(2):
            tick = timebase(0.12)
            sand = band_noise(rng, len(tick), 1100, 4900) * attack(tick, 0.002) * np.exp(-tick * 56)
            layer(
                bed,
                sand * (0.13 if half else 0.22),
                beat + 0.25 + 0.5 * half,
                0.28 + 0.46 * half,
                True,
            )
    for start, freq, pan in (
        (1.75, 164.81, 0.20),
        (3.75, 220, 0.68),
        (6.75, 164.81, 0.72),
        (7.5, 130.81, 0.34),
    ):
        tone = bell(timebase(0.8), freq, 8, 0.16)
        layer(bed, tone * 0.28, start, pan, True)
    return bed


def instrument(key):
    rng = np.random.default_rng(609)
    length = {"radio": 0.65, "gate": 0.56, "link": 1.05, "win": 2.05, "fail": 1.40}[key]
    t = timebase(length)
    out = np.zeros((len(t), 2))
    if key == "radio":
        # Narrow-band squelch, two call-sign pulses and the receiver opening.
        hiss = band_noise(rng, len(t), 750, 3150)
        opening = np.exp(-t * 33) + 0.26 * np.exp(-(((t - 0.39) / 0.075) ** 2))
        layer(out, hiss * opening * attack(t, 0.001) * 0.43, 0, 0.48)
    if key == "fail":
        layer(out, bell(timebase(1.1), 87.3, 3.2, 0.37) * 0.50, 0.06, 0.5)
    notes = {
        "radio": [(0.055, 940, 22), (0.153, 1280, 22)],
        "gate": [(0.01, 622.25, 14), (0.107, 932.33, 9)],
        "link": [(0.01, 392.0, 10), (0.135, 587.3, 10), (0.274, 784.0, 6)],
        "win": [
            (0.035, 220, 5),
            (0.16, 329.6, 5),
            (0.32, 440.0, 4),
            (0.52, 554.4, 3.1),
            (0.70, 659.3, 3),
        ],
        "fail": [(0.025, 392, 5), (0.24, 293.7, 4), (0.53, 220, 3.1)],
    }
    for i, (start, frequency, decay) in enumerate(notes[key]):
        d = timebase(length - start)
        tone = bell(d, frequency, decay, 0.12 if key == "radio" else 0.28)
        layer(out, tone, start, 0.40 + 0.14 * (i % 2))
        if key in {"link", "win"}:
            layer(out, tone * 0.13, start + 0.11, 0.70 - 0.4 * (i % 2))
    out[-240:] *= np.linspace(1, 0, 240)[:, None]
    return out


def write_clip(path, samples, peak, rms):
    samples = samples - np.mean(samples, axis=0)
    samples *= min(peak / np.max(np.abs(samples)), rms / np.sqrt(np.mean(samples**2)))
    with wave.open(str(path), "wb") as wav:
        wav.setparams((2, 2, RATE, 0, "NONE", "not compressed"))
        wav.writeframes(np.rint(samples * 32767).astype("<i2").tobytes())


def render(folder):
    folder.mkdir(parents=True, exist_ok=True)
    for name in ("rain", "sand", "snow"):
        write_clip(folder / f"{name}.wav", climate_bed(name), 0.82, 0.20)
    write_clip(folder / "pulse.wav", pulse(), 0.86, 0.17)
    for name in ("radio", "gate", "link", "win", "fail"):
        write_clip(folder / f"field-{name}.wav", instrument(name), 0.83, 0.21)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=DEFAULT)
    render(parser.parse_args().output)
