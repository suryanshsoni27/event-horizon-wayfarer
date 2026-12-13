"""Check the shipped dialogue, motion and subtitle assets without the offline voice model."""

from collections import defaultdict
import json
from pathlib import Path
import re
import wave

from lantern_residents import LINES

ASSETS = Path(__file__).resolve().parents[1] / "UnityProject/Assets"
BANKS = ("street", "evacuate", "reopen", "static", "reply")


def verify_dialogue():
    root = ASSETS / "Resources/LanternVoices"
    roster = (ASSETS / "Scripts/LanternResidents.cs").read_text()
    speakers = re.findall(r'new Person\(\s*"([^"]+)"', roster)
    assert speakers[0] == "Oran Vale"
    names = [entry[0] for entry in LINES]
    assert sorted(speakers[1:]) == sorted(names) and len(set(names)) == len(names)
    tracks = defaultdict(list)
    cards = json.loads((root / "Captions.json").read_text())["lines"]
    for card in cards:
        tracks[card["cue"]].append(card)
    assert set(tracks) == {p.stem for p in root.glob("*.wav")}
    for k, cue in enumerate(BANKS):
        assert [(c["speaker"], c["text"]) for c in tracks[cue]] == [(p[0], p[k + 1]) for p in LINES]
    for cue, lines in tracks.items():
        motion = (root / (cue + "_motion.bytes")).read_bytes()
        with wave.open(str(root / (cue + ".wav"))) as clip:
            assert clip.getnchannels() == 1 and clip.getsampwidth() == 2
            hz = clip.getframerate()
            seconds = clip.getnframes() / hz
            assert 0 <= len(motion) - seconds * 50 < 1.001, cue
            prev = 0
            for i, line in enumerate(lines):
                start = line["begin"]
                end = line["end"]
                assert prev <= start < end <= seconds and line["text"].strip(), (cue, i)
                assert max(motion[int(start * 50) : int(end * 50)]) > 32, (cue, i)
                if cue in BANKS:
                    # Leave enough room to stop playback before the following citizen.
                    assert (i == 0 or start - prev > 0.4) and end - start < 4.6, (cue, i)
                prev = end
    return len(cards), len(tracks), len(names)


if __name__ == "__main__":
    cards, tracks, cast = verify_dialogue()
    print(f"{cards} captioned lines, {tracks} motion tracks, {cast} named residents verified.")
