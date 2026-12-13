# Stormbreak

Lantern 07 has lost auxiliary power over the Pelagos coast. Six surveyors are riding it home. Dawnport can clear an approach, but the transport needs another ship to power its shield.

[Download the Apple Silicon Mac build](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/tag/v0.12.0) · [Watch the in-game rescue](media/stormbreak-tour.mp4)

## Fly the rescue

Choose **Fly Stormbreak** on the title screen, select a flight record and choose **Launch rescue**. From an expedition, open the pause menu and choose **Flight operations / Stormbreak**. Dispatch brings your ship to the Pelagos approach. Your colonies, ship upgrades, investigations and chapters carry forward. You can leave the operation from the same menu.

| Stage | What to do |
| --- | --- |
| Approach | Steer through three light rings from the approach side before the 3 minute 30 second window closes. If you pass outside a ring, turn back toward the rejoin marker and approach it again. |
| Rendezvous | Move alongside the transport’s left wing. Keep the amber coupler within 22 metres and the speed difference below 10 m/s for just over three seconds. The instrument shows the actual speed difference. |
| Escort | Follow the transport around the headland to Dawnport. Watch the range on your display. The safe radius tightens from approximately 53 metres to 32 metres in the strongest squall. If you fall behind, Lantern slows to give you a chance to recover. |

On a DualSense, the **right stick** steers, **R2** applies thrust, **L2** brakes, and the **left stick** translates the ship sideways or vertically. On a keyboard, steer with the **mouse or arrow keys**, use **W / S** to change throttle, and use **Space** to brake. Approach in short bursts. The transport is moving forward even when your range holds steady. Both input paths drive the same flight simulation.

The first safe return earns **90 alloy**, **35 science**, and a permanent garage rate of **6 alloy** in that campaign. Visit the garage or talk to people in the market afterward. Later flights can improve your rating and personal best. Bronze, Silver and Gold account for arrival time and remaining shield integrity. The game saves at each completed stage. **Options / Esc** pauses the window and lets you save during a stage.

![In-flight approach beacons and the rescue cockpit](media/stormbreak-cockpit.jpg)

## Weather beyond the rescue

The forecast also runs in ordinary exploration. On temperate worlds, look for rain, wet ground, wind moving through the canopy and rougher water. Desert worlds have drifting dust and frozen worlds have blowing snow. The conditions and wind speed appear beside the campaign resources. Each world’s forecast advances on campaign time, so loading a checkpoint returns you to that point in its weather cycle.

At Dawnport, residents on the market and garage routes wait under awnings in a heavy front. Departing pedestrians pick up their pace and freight haulers reduce speed. Away from town, look for branching ice on frozen slopes, eroded sandstone fins in the desert, and fine leaflets that cast broken shadows on temperate worlds. A low-flying ship pushes spray or dust outward during a powered descent. Hard turns in wet air can leave short traces at the wingtips.

![Lantern 07 on the approach over Pelagos, rendered by the game](media/stormbreak-flight.jpg)

![Weather on Pelagos, Cinder and Nivalis, rendered from the same positions in clear weather and under a front](media/stormbreak-weather.jpg)

![The garage welcome board and returning residents after a successful rescue](media/stormbreak-garage.jpg)

## Art, animation and audio

Lantern 07 has an original panelled hull, a glazed flight deck, moving ducted fans, running lights, a deployable power cable and a shield that follows the flight state. The craft, beacons, sea, terrain and precipitation render in real time. The title uses a separate original illustration. Weather beds, radio chirps and the adaptive score were synthesized for this game. Radio dialogue appears as subtitles. The accessibility menu controls motion and high contrast, and the audio settings provide independent music and effects volumes.

The sky uses CC0 photographic cloud data. The canopy uses photographed fern and broadleaf cutouts arranged on curved branches, with matching silhouettes in its lighting, shadow and depth passes. Terrain and landing contacts still come from the native C++ terrain sampler. The new coastline effects and foliage are visual. [Asset credits and licenses](../THIRD_PARTY_ASSETS.txt).

Guerrilla’s account of regional weather in *Horizon Zero Dawn* informed the decision to have one front drive the sky, lighting, wind and surface response together. Rockstar’s in-game footage was a visual reference for judging how a scene reads in motion. Wayfarer uses its own Unity implementation and art direction. [Guerrilla’s rendering presentation](https://www.guerrilla-games.com/read/nubis-authoring-real-time-volumetric-cloudscapes-with-the-decima-engine) · [Rockstar’s in-game footage](https://www.rockstargames.com/VI/an-extended-look).

## Verification

The packaged flight test launches through the normal title and briefing, sends stick and trigger events through Unity’s input system and flies the rescue from the approach to the debrief. It also checks pause, saving and restoring a gate checkpoint, a failed attempt, retry, repeat payouts, and service at the garage. Separate staged checks compare the same surface camera in clear and stormy conditions on three worlds. The performance run stages the camera in close formation and measures live frames on the return leg.

The downloadable player targets **Apple Silicon macOS**. It is ad-hoc signed. Gamepad verification used a simulated gamepad, and the benchmark covers one Mac and one flight scene. [Runtime and release evidence](validation/stormbreak-validation.json) · [Frame times](validation/stormbreak-performance.json) · [Package and SHA-256](validation/stormbreak-package.json).

On Apple M4 at 1920 × 1080, Ultra quality and 100% render scale, the escort averaged **58.6 FPS** over 210 frames. Its 95th-percentile frame time was 16.7 ms and its slowest frame was 66.2 ms. The release passed 823 packaged checks, including 66 for Stormbreak.

To reproduce the flight, field cutaways and benchmark after building the Mac player, run these from the repository root. The QA runner writes its campaign and screen captures inside the specified evidence directory.

```sh
python3 tools/check_stormbreak.py --game "Build/Event Horizon.app" --output evidence/stormbreak --film
python3 tools/benchmark_stormbreak.py --game "Build/Event Horizon.app" --output evidence/stormbreak-benchmark
python3 tools/make_stormbreak_tour.py --input evidence/stormbreak/stormbreak-film --require-worlds --output evidence/stormbreak-tour.mp4
```
