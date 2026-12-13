"""Compare each field station's clear and storm renders from the packaged Stormbreak checks."""

import argparse
from pathlib import Path

import numpy as np
from PIL import Image


def compare_weather_captures(folder):
    report = {}
    for climate in ("temperate", "arid", "frozen"):
        stem = f"stormbreak-weather-{climate}"
        with (
            Image.open(folder / f"{stem}-clear.png") as clear,
            Image.open(folder / f"{stem}.png") as storm,
        ):
            if clear.size != storm.size:
                raise ValueError(f"{climate} camera captures have different dimensions.")

            def downsample(image):
                return np.asarray(
                    image.convert("RGB").resize((320, 200), Image.Resampling.BOX), dtype=np.int16
                )

            clear_rgb, storm_rgb = downsample(clear), downsample(storm)
            # Unity draws a saturated magenta fallback when a required material fails.
            for rgb in (clear_rgb, storm_rgb):
                magenta = (rgb[:, :, 0] > 200) & (rgb[:, :, 2] > 200) & (rgb[:, :, 1] < 60)
                if magenta.mean() > 0.015:
                    raise ValueError(f"{climate} shows a large fallback-magenta region.")
            change = np.abs(storm_rgb - clear_rgb).mean(axis=2)
        # Compare broad swaths. A moving NPC or a few particles cannot pass this by themselves.
        sky = float(change[5:85, 12:-12].mean())
        terrain = float(change[120:190, 12:-12].mean())
        changed = float((change > 7).mean())
        if sky < 1.75 or terrain < 1.0 or changed < 0.045:
            raise ValueError(
                f"{climate} front did not change enough of the frame. "
                f"Sky difference {sky:.1f}, terrain {terrain:.1f}, changed area {changed:.1%}."
            )
        report[climate] = (sky, terrain, changed)
    return report


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("captures", type=Path)
    for name, (sky, ground, fraction) in compare_weather_captures(
        parser.parse_args().captures
    ).items():
        print(f"{name}: changed area {fraction:.1%}, sky difference {sky:.1f}, ground {ground:.1f}")
