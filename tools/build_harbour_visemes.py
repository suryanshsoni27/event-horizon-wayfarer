"""Fit coarticulated mouth shapes to Lantern performances locally.

Pass the path to cmudict.dict (cmudict 1.1.3). The pronunciation data is an
offline build tool. Only four normalized performance curves ship per recording.
Requires numpy and scipy. No synthesis, hosted model or voice upload.
"""

import argparse
import json
from pathlib import Path
import re
import wave

import numpy as np
from scipy.ndimage import gaussian_filter1d

RESOURCES = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources"
FPS = 50
CUSTOM = {
    "cafe": "K AE F EY",
    "reel's": "R IY L Z",
    "lift's": "L IH F T S",
    "deckhand": "D EH K HH AE N D",
    "bread's": "B R EH D Z",
    "stall's": "S T AO L Z",
    "reply's": "R IH P L AY Z",
    "pier's": "P IH R Z",
    "oran": "AO R IH N",
    "senn": "S EH N",
    "nell": "N EH L",
    "oran's": "AO R IH N Z",
    "senn's": "S EH N Z",
    "mara": "M AA R AH",
    "lanterns": "L AE N T ER N Z",
    "ferry's": "F EH R IY Z",
    "hydrophone": "HH AY D R AH F OW N",
    "daybreak": "D EY B R EY K",
    "wire's": "W AY ER Z",
    "glassworks": "G L AE S W ER K S",
}
VOWELS = set("AA AE AH AO AW AY EH ER EY IH IY OW OY UH UW".split())
HISS = set("S Z SH ZH T CH JH TH F V HH".split())


def phones(words, lexicon):
    units = ["~"]
    for item in re.findall("[a-z']+|[,.!?]", words.lower().replace("é", "e").replace("’", "'")):
        if item[0] in ",.?!":
            units.append("~")
        else:
            if item not in lexicon:
                raise ValueError(item)
            units.extend(lexicon[item].split())
    if units[-1] != "~":
        units.append("~")
    return units


def align(samples, rate, units):
    # Match the phonetic sequence to energy and sibilance at 10 ms intervals.
    # A constrained Viterbi path cannot skip a phone or leave its caption.
    step = rate // 100
    pcm = np.pad(samples, (step, step * 2))
    frames = np.lib.stride_tricks.sliding_window_view(pcm, step * 3)[::step]
    sp = np.abs(np.fft.rfft(frames * np.hanning(step * 3), axis=-1)) ** 2
    amp = np.sqrt(sp.sum(1))
    energy = np.clip((np.log(amp / (np.max(amp) + 1e-7) + 0.0001) + 4) / 3.85, 0, 1)
    noise = np.clip(sp[:, 74:].sum(1) / (sp.sum(1) + 1e-7) * 2.4, 0, 1)
    spans = np.array(
        [1.65 if p in VOWELS else 1.15 if p in HISS else 0.95 if p == "~" else 0.85 for p in units]
    )
    N = len(energy)
    spans *= N / spans.sum()
    loss = np.full((len(units) + 1, N + 1), np.inf)
    path = np.zeros_like(loss, dtype=int)
    loss[0, 0] = 0
    for k, (p, span) in enumerate(zip(units, spans)):
        e = (
            0.02
            if p == "~"
            else 0.90 if p in VOWELS else 0.27 if p in HISS or p in ("P", "B", "K", "D") else 0.61
        )
        z = 0.67 if p in HISS else 0.05
        cost = np.r_[0, np.cumsum((energy - e) ** 2 + 0.47 * (noise - z) ** 2)]
        for s in range(
            max(1, int(span * 0.27)), min(N + 1, int((5 if p == "~" else 2.35) * span + 1))
        ):
            scores = (
                loss[k, :-s]
                + cost[s:]
                - cost[:-s]
                + (0.38 if p == "~" else 1.33) * ((s - span) / span) ** 2
            )
            take = scores < loss[k + 1, s:]
            loss[k + 1, s:][take] = scores[take]
            path[k + 1, s:][take] = s
    tracks = np.zeros((N, 4))
    stop = N
    for k in range(len(units) - 1, -1, -1):
        p = units[k]
        start = stop - path[k + 1, stop]
        assert start < stop
        opened = 0.18
        if p in VOWELS:
            opened = 0.84 if p in ("AA", "AE", "AY", "AW", "AH") else 0.58
        if p in ("~", "M", "P", "B"):
            opened = 0
        rounded = (
            0.94
            if p in ("W", "UW", "OW", "OY", "UH", "AO")
            else 0.52 if p in ("SH", "JH", "CH", "ZH", "R") else 0
        )
        spread = (
            0.78
            if p in ("IY", "IH", "EY", "EH", "S", "Z", "AE")
            else 0.28 if p in ("L", "T", "D") else 0
        )
        seal = 1 if p in ("P", "M", "B") else 0.68 if p in ("F", "V") else 0
        tracks[start:stop] = [opened, rounded, spread, seal]
        stop = start
    assert stop == 0
    tracks[:, 0] *= 0.58 + 0.42 * energy
    tracks = gaussian_filter1d(tracks, 2.25, axis=0)
    return tracks[::2]


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("lexicon", type=Path)
    args = ap.parse_args()
    lexicon = {}
    for line in args.lexicon.read_text().splitlines():
        word, phon = line.split(maxsplit=1)
        lexicon[word] = re.sub("[0-9]", "", phon.split("#")[0])
    lexicon.update(CUSTOM)
    lines = json.loads((RESOURCES / "LanternVoices/Captions.json").read_text())["lines"]
    target = RESOURCES / "HarbourSpeech"
    target.mkdir(exist_ok=True)
    for cue in sorted({l["cue"] for l in lines}):
        with wave.open(str(RESOURCES / f"LanternVoices/{cue}.wav")) as w:
            assert w.getnchannels() == 1 and w.getsampwidth() == 2
            rate = w.getframerate()
            pcm = np.frombuffer(w.readframes(w.getnframes()), "<i2").astype(float) / 32768
        curves = np.zeros((int(np.ceil(len(pcm) / rate * FPS)), 4))
        for line in lines:
            if cue != line["cue"]:
                continue
            segment = pcm[round(line["begin"] * rate) : round(line["end"] * rate)]
            track = align(segment, rate, phones(line["text"], lexicon))
            t = round(line["begin"] * FPS)
            curves[t : t + len(track)] = track
        (target / (cue + ".bytes")).write_bytes(np.rint(255 * curves).astype(np.uint8).tobytes())
        print(cue, len(curves))


if __name__ == "__main__":
    main()
