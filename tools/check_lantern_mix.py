"""Verify rendered dialogue against the actual captured gameplay mix.

Run after check_first_light.py --lantern-film. Requires NumPy, SciPy and SoundFile.
Matching separately at the beginning and end catches dropped dialogue at scene cuts.
"""

import argparse
import csv
from collections import defaultdict
import json
from pathlib import Path
import re

import numpy as np
from scipy import signal
import soundfile as sf

BANK = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources/LanternVoices"


def match(mix, voice, rate):
    # Ignore DC and low-frequency environmental energy. Match each half independently.
    hp = signal.butter(3, 200, "highpass", fs=rate, output="sos")
    # A mixer block can begin just before the corresponding picture. Include both
    # signs of lag for the first half, where a valid-only search would reject that.
    margin = round(0.16 * rate)
    clean = np.pad(signal.sosfilt(hp, mix), margin)
    expected = signal.sosfilt(hp, voice)
    half = len(expected) // 2
    matches = []
    for offset, part in [(0, expected[:half]), (half, expected[half:])]:
        correlation = signal.correlate(clean, part, "valid", method="fft")
        energy = np.cumsum(np.r_[0, clean**2])
        energy = energy[len(part) :] - energy[: -len(part)]
        scaled = correlation / np.sqrt(np.maximum(1e-12, energy * np.sum(part**2)))
        peak = np.argmax(scaled)
        matches.append(
            [round(float(scaled[peak]), 3), round((int(peak) - offset - margin) / rate, 4)]
        )
    return matches


def verify(folder):
    source = {
        "relief-senn": "publicBrief",
        "relief-oran": "publicDesk",
        "relief-panel": "publicClinic",
        "relief-live": "publicLive",
        "relief-answer": "publicEnd",
        "wire-call": "privateCall",
        "wire-senn": "privateBrief",
        "wire-reel": "privateReel",
        "wire-panel": "privateDesk",
        "wire-live": "privateLive",
        "wire-answer": "privateEnd",
        "relief-resident": "evacuate",
        "relief-news": "reopen",
        "wire-resident": "static",
        "wire-news": "reply",
    }
    local = dict(
        re.findall(r"LANTERN_REPLY (\w+) (.+?) at [0-9]", (folder / "player.log").read_text())
    )
    lines = json.loads((BANK / "Captions.json").read_text())["lines"]
    starts = defaultdict(list)
    with (folder / "frames/shots.csv").open() as f:
        for row in csv.DictReader(f):
            starts[row["shot"]].append(int(row["frame"]))
    mix, rate = sf.read(folder / "frames/game.wav", dtype="float32", always_2d=True)
    assert abs(len(mix) - sum(len(times) for times in starts.values()) * rate / 24) < 2
    mix = mix.mean(axis=1)
    results = {}
    for shot, cue in source.items():
        voice, hz = sf.read(BANK / f"{cue}.wav", dtype="float32")
        if cue in local:
            card = next(c for c in lines if c["cue"] == cue and c["speaker"] == local[cue])
            voice = voice[round(card["begin"] * hz) : round(card["end"] * hz)]
        voice = signal.resample_poly(voice, rate, hz)
        frames = starts[shot]
        assert (len(frames) / 24) >= len(voice) / rate
        section = mix[round(frames[0] * rate / 24) : round((frames[-1] + 1) * rate / 24)]
        values = match(section, voice, rate)
        results[shot] = dict(cue=cue, speaker=local.get(cue), samples=values)
        print(shot, *values)
    failures = [
        name
        for name, record in results.items()
        if any(score < 0.26 or abs(offset) > 0.16 for score, offset in record["samples"])
    ]
    (folder / "dialogue-matches.json").write_text(json.dumps(results, indent=2) + "\n")
    if failures:
        raise SystemExit(f"Inspect dialogue timing or audibility in {failures}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture", type=Path)
    verify(parser.parse_args().capture)
