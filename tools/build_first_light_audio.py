"""Synthesize the cutter hydrophone signature and local waterfront interaction sounds."""

from pathlib import Path
import wave
import numpy as np

OUT = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources/FirstLight"
RATE = 32000


def envelope(time, decay=1, attack=0.008):
    return (
        (1 - np.exp(-np.maximum(time, 0) / attack))
        * np.exp(-np.maximum(time, 0) / decay)
        * (time >= 0)
    )


def export(name, signal):
    signal = signal * np.minimum(1, np.arange(len(signal))[::-1] / (RATE * 0.06))
    signal = np.tanh(signal * 0.9)
    with wave.open(str(OUT / f"{name}.wav"), "wb") as output:
        output.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        output.writeframes((np.clip(signal, -1, 1) * 24000).astype("<i2").tobytes())


def build():
    t = np.arange(4 * RATE) / RATE
    hydro = np.zeros_like(t)
    for onset, pitch, loud in (
        (0.16, 196, 1),
        (0.64, 246.94, 0.85),
        (1.1, 185, 0.8),
        (2.48, 130.81, 0.78),
    ):
        u = t - onset
        phase = 2 * np.pi * (pitch * u + 0.8 * np.sin(np.maximum(u, 0) * 7.1))
        hydro += (
            loud
            * envelope(u, 0.36, 0.025)
            * (0.4 * np.sin(phase) + 0.13 * np.sin(phase * 1.502) + 0.1 * np.sin(phase * 0.5))
        )
        hydro += loud * 0.14 * envelope(u - 0.19, 0.51) * np.sin(phase * 0.998)
    export("PierHydrophone", hydro)
    t = np.arange(int(1.6 * RATE)) / RATE
    lift = 0.18 * np.sin(2 * np.pi * (59 * t + 17 * t * t)) * envelope(t, 0.65, 0.07)
    for start, f in ((0.04, 182), (0.12, 391), (0.72, 508), (0.82, 738)):
        u = t - start
        lift += envelope(u, 0.17) * (
            0.28 * np.sin(2 * np.pi * f * u) + 0.12 * np.sin(2 * np.pi * (f * 1.491) * u)
        )
    export("LiftInterlock", lift)
    t = np.arange(int(0.85 * RATE)) / RATE
    cup = np.zeros_like(t)
    for onset, gain in ((0.04, 1), (0.16, 0.45)):
        u = t - onset
        for hz, g in ((1620, 0.23), (2719, 0.14), (3721, 0.07), (345, 0.12)):
            cup += gain * g * envelope(u, 0.105, 0.002) * np.sin(2 * np.pi * hz * u)
    export("CounterCeramic", cup)

    # A sprung transport key, its softer return, then the capstan spinning up.
    t = np.arange(int(1.17 * RATE)) / RATE
    noise = np.random.default_rng(401).normal(size=len(t))
    scrape = np.convolve(noise, np.array([0.53, -0.29, -0.17, -0.07]), mode="same")
    key = np.zeros_like(t)
    for onset, frequency, gain, decay in (
        (0.006, 845, 0.80, 0.019),
        (0.036, 1480, 0.46, 0.014),
        (0.106, 520, 0.28, 0.030),
    ):
        u = t - onset
        key += (
            gain
            * envelope(u, decay, 0.0012)
            * (0.58 * np.sin(2 * np.pi * frequency * u) + 0.34 * scrape)
        )
    spin = np.maximum(0, t - 0.065)
    phase = 2 * np.pi * (138 * spin - 9 * (1 - np.exp(-spin * 9)))
    key += (0.074 * np.sin(phase) + 0.032 * np.sin(phase * 2.02)) * envelope(t - 0.065, 0.46, 0.035)
    export("RecorderTransport", key)


if __name__ == "__main__":
    build()
