"""Render original Lantern Steps dialogue and bake a time-aligned facial animation track.

Offline art tool using kokoro-onnx 0.6.1, NumPy, SciPy, and SoundFile.
Pass a folder containing the Kokoro v1.0 ONNX model and voices-v1.0.bin.
Only the finished dialogue, captions and envelope are consumed by the player.
"""

import argparse
from pathlib import Path
import json

from kokoro_onnx import Kokoro
from lantern_residents import LINES
import numpy as np
from scipy import signal
import soundfile as sf

DEST = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources/LanternVoices"
SENN = "Senn"
ORAN = "Oran Vale"
NELL = "Nell / Ferry Nine"
INTERCOM = "Senn / Port channel"

# Each row is a separate directed take. A short breath separates adjacent caption cards.
SCENES = {
    "opening": [
        (SENN, "Under the old pier. Listen to what came back."),
    ],
    "publicCall": [
        (INTERCOM, "Pilot? It's Senn. We got the ferry clear."),
        (INTERCOM, "The clinic's running on its last cell. Can you come home?"),
    ],
    "publicBrief": [
        (SENN, "You gave us nine minutes. Enough to get every kid off that ferry."),
        (SENN, "See the lamps by the fish market? That's our clinic now."),
        (SENN, "Go up Lantern Steps. Oran's got a spare power cell at the exchange."),
    ],
    "publicDesk": [
        (ORAN, "My last good cell. Hold it by the handles."),
        (ORAN, "Get it to the clinic. Lights first, then heat, then the cold store."),
        (ORAN, "And if Senn asks, yes. I did take it out of my kettle."),
    ],
    "publicClinic": [
        (INTERCOM, "The sockets are flooded. Set each circuit to the mark before you connect it."),
    ],
    "publicLive": [
        (INTERCOM, "There! That's the cold store. Come back to the counter, pilot."),
    ],
    "publicEnd": [
        (SENN, "Look up. Every lamp is a family that made it back."),
        (SENN, "That little one, by the blue awning? That's my sister's."),
        (SENN, "Coffee's on me. Or it will be, once I find Oran a kettle."),
    ],
    "publicMemory": [
        (SENN, "I keep one lamp burning through the day. Helps the little ones find us."),
    ],
    "privateCall": [
        (INTERCOM, "Pilot, keep this between us. I know the voice on that recording."),
        (INTERCOM, "Come back to the café after closing. Use the side gate."),
    ],
    "privateBrief": [
        (SENN, "Mara kept your tape quiet. Good. I needed to hear it alone."),
        (SENN, "That's my sister. Her ferry went missing six winters ago."),
        (SENN, "Bring the original wire reel from the end of the pier to Oran, up Lantern Steps."),
    ],
    "privateReel": [
        (INTERCOM, "Don't rewind it. The part after the silence is the one I need."),
    ],
    "privateDesk": [
        (ORAN, "You can still see the salt on the wire."),
        (ORAN, "Three channels, all drifting. Line up each carrier and lock it in."),
    ],
    "privateLive": [
        (NELL, "Senn? It's Nell. I see the lamps now."),
        (NELL, "Leave the light on by the back stairs. I'm coming in."),
        (ORAN, "Six years of silence. That reply's nine minutes old."),
    ],
    "privateEnd": [
        (SENN, "The back stairs. We used to sneak out that way."),
        (SENN, "Nobody on that ferry knew about those stairs. Except Nell."),
        (SENN, "I'll keep the receivers on. If she calls again, you'll hear it too."),
    ],
    "privateMemory": [
        (SENN, "There's a cup here for her. Same table, every night."),
    ],
}

VOICES = {
    SENN: ("af_bella", "af_heart", 0.73, "en-us", 0.98),
    ORAN: ("bm_george", "bm_daniel", 0.74, "en-gb", 0.99),
    NELL: ("af_sarah", "af_aoede", 0.77, "en-us", 0.90),
}
VOICES[INTERCOM] = VOICES[SENN]


def local_cast():
    import re

    roster = (DEST.parents[1] / "Scripts/LanternResidents.cs").read_text()
    residents = {
        name: int(identity)
        for name, identity in re.findall(r'new Person\(\s*"([^"]+)",\s*(\d+)', roster)
    }
    for role, record in enumerate(LINES):
        name = record[0]
        identity = residents[name]
        female = (identity + identity // 6) % 2 == 0
        voices = (
            ["af_nova", "af_sky", "af_kore", "af_jessica", "af_aoede", "af_sarah", "af_heart"]
            if female
            else ["am_eric", "am_michael", "am_puck", "am_fenrir", "am_liam", "am_onyx"]
        )
        VOICES[name] = (
            voices[role % len(voices)],
            voices[(role + 3) % len(voices)],
            0.62 + 0.08 * (role % 4),
            "en-us",
            0.92 + 0.035 * (role % 5),
        )
    for index, cue in enumerate(["street", "evacuate", "reopen", "static", "reply"]):
        SCENES[cue] = [(row[0], row[index + 1]) for row in LINES]


def take(model, speaker, text):
    a, b, mix, language, rate = VOICES[speaker]
    style = model.get_voice_style(a) * mix + model.get_voice_style(b) * (1 - mix)
    # These pronunciation respellings never appear in the closed captions.
    spoken = text.replace("Oran", "Orrin").replace("Senn", "Sen")
    samples, sr = model.create(spoken, voice=style, lang=language, speed=rate)
    active = np.flatnonzero(np.abs(samples) > 0.003)
    if len(active) == 0:
        raise ValueError("Silent take: " + text)
    samples = samples[max(0, active[0] - int(0.05 * sr)) : active[-1] + int(0.16 * sr)]
    lower, upper = (250, 3750) if speaker in (INTERCOM, NELL) else (85, 9900)
    samples = signal.sosfilt(
        signal.butter(3, [lower, upper], fs=sr, btype="bandpass", output="sos"), samples
    )
    if speaker == NELL:
        # The hydrophone return is a short delayed copy of Nell's own voice.
        delay = int(0.132 * sr)
        samples = np.pad(samples, (0, delay)) + 0.24 * np.pad(samples, (delay, 0))
    reference = np.sqrt(np.mean(samples**2))
    normalized = np.tanh(0.153 * samples / max(reference, 0.001)) * 0.86
    normalized[:96] *= np.linspace(0, 1, 96)
    normalized[-240:] *= np.linspace(1, 0, 240)
    return normalized, sr


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("models", type=Path)
    opts = parser.parse_args()
    local_cast()
    model = Kokoro(opts.models / "kokoro-v1.0.onnx", opts.models / "voices-v1.0.bin")
    DEST.mkdir(parents=True, exist_ok=True)
    lines = []
    locals_names = {r[0] for r in LINES}
    for cue, script in SCENES.items():
        clips = []
        for speaker, text in script:
            pcm, sr = take(model, speaker, text)
            begin = sum(len(c) for c in clips) / sr
            clips.extend((pcm, np.zeros(round((0.45 if speaker in locals_names else 0.245) * sr))))
            lines.append(
                {
                    "cue": cue,
                    "speaker": speaker,
                    "text": text,
                    "begin": round(begin, 4),
                    "end": round(begin + len(pcm) / sr, 4),
                }
            )
        track = np.concatenate(clips)
        # The envelope opens the jaw on voiced syllables. Consonants and breaths should
        # retain smaller movements, with the face resting between consecutive lines.
        stride = sr // 50
        blocks = np.pad(track, (0, (-len(track)) % stride)).reshape(-1, stride)
        rms = np.sqrt(np.mean(blocks**2, axis=1))
        motion = np.convolve(
            np.clip((rms - 0.009) / 0.19, 0, 1), [0.12, 0.24, 0.36, 0.20, 0.08], mode="same"
        )
        values = np.round(motion * 255).astype(np.uint8)
        (DEST / (cue + "_motion.bytes")).write_bytes(values.tobytes())
        sf.write(DEST / (cue + ".wav"), track, sr, subtype="PCM_16")
        print(cue, round(len(track) / sr, 2), "seconds", flush=True)
    (DEST / "Captions.json").write_text(
        json.dumps({"lines": lines}, indent=2, ensure_ascii=False) + "\n"
    )


if __name__ == "__main__":
    main()
