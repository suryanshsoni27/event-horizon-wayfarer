"""Check actual shipped facial curves against every local line without the build-time lexicon."""

from collections import defaultdict
from pathlib import Path
import json
import math
import wave

ROOT = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources"
FPS, CHANNELS = 50, 4


def check_articulation():
    banks = defaultdict(list)
    for card in json.loads((ROOT / "LanternVoices/Captions.json").read_text())["lines"]:
        banks[card["cue"]].append(card)
    assert set(banks) == {p.stem for p in (ROOT / "HarbourSpeech").glob("*.bytes")}
    lines = 0
    for cue, cards in banks.items():
        buf = (ROOT / f"HarbourSpeech/{cue}.bytes").read_bytes()
        with wave.open(str(ROOT / f"LanternVoices/{cue}.wav")) as w:
            assert len(buf) == math.ceil(w.getnframes() / w.getframerate() * FPS) * CHANNELS, cue
        prev = 0
        for card in cards:
            a, b = round(card["begin"] * FPS) * CHANNELS, round(card["end"] * FPS) * CHANNELS
            # One frame tolerance for rounding at clip boundaries. Between resident lines
            # there must be no motion from the previous or next performer.
            assert not any(buf[prev + CHANNELS : a]), (cue, card)
            jaw, rounding, spread, seal = (buf[a + j : b : CHANNELS] for j in range(CHANNELS))
            assert max(jaw) > 55 and max(max(rounding), max(spread), max(seal)) > 61, (cue, card)
            assert not any(x > 100 and y > 183 for x, y in zip(jaw, seal)), (cue, card)
            prev = b
            lines += 1
        assert not any(buf[prev + CHANNELS :]), cue
        assert all(max(buf[j::CHANNELS]) > 30 for j in range(CHANNELS)), cue
    return lines, len(banks)


if __name__ == "__main__":
    lines, banks = check_articulation()
    print(f"{banks} four-channel mouth tracks verified against {lines} timed performances.")
