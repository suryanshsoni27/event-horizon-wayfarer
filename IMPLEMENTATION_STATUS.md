# Implementation status

## Momentum · v0.33.0

The Apple Silicon development build passed 386 standalone assertions across ten suites, 14 Edit Mode tests and one Play Mode test. The staged finisher broke a formation in each biome. In a ten-minute simulation with an invulnerable pilot, five enemies remained active across 3,000 samples and the dragon released 92 attacks. The maximum pilot radius was 22.019 m. Among 52,839 toe samples, none went more than 6 cm below the drawn floor and 401 rose over 22 cm. These are probe counts, not independent steps. [Gallery, controls and limits](docs/MOMENTUM.md) · [Report](docs/validation/momentum/report.json)

## Wild Canopy · v0.32.0

The standalone Apple Silicon player uses the revised forest, regional lighting, six new facial rigs, airborne framing and hunt HUD. A controlled ground fight counted 171,275 foliage elements and 794,027 foliage triangles. [Visual comparisons](docs/WILD_CANOPY.md) · [M4 timings](PERFORMANCE_BUDGET.md).

The player passed 343 scripted checks in eight suites, including portrait response, geometry limits and lighting restoration. The editor passed 14 Edit Mode tests and 1 Play Mode test. [Recorded results](docs/validation/grove/report.json). Hardware gamepad testing and long runs remain open.

## Creature Atlas · v0.31.0

All 12 legged forms now use [Blender body sculpts](docs/CREATURE_ATLAS.md), articulated paws and joint lengths fitted to the species. Both mesh tiers and the authored torso curves load in the Apple Silicon standalone. The build passed 315 scripted checks across eight player suites, 14 Edit Mode tests and 1 Play Mode test. [Results](docs/validation/bodies/report.json) · [M4 timings](PERFORMANCE_BUDGET.md). Operator input was simulated. Endurance, physical controller and toe contact tests on extreme slopes are outstanding.

## Primal Visages · v0.30.0

The Apple Silicon standalone integrates six [Blender portraits and nine props](docs/PRIMAL_VISAGES.md) in Rift Trials and Dragon Realms. The three arenas use the new shader and local particle field. The player passed 253 scripted checks in seven suites, plus 14 Edit Mode tests and one Play Mode test. [Recorded results](docs/validation/visages/report.json) · [Frame timing](PERFORMANCE_BUDGET.md). Physical controller testing, extended profiling and distinct full-body sculpts remain open.

## Creature motion · v0.29.0

[Play the new encounters and compare captures](docs/CREATURE_MOTION.md). The nine ground forms and three dragons now have connected body and limb skin at both detail levels. The Mac player passed 235 scripted checks and 15 Unity tests. The measured scope is described in [the report](docs/validation/motion/report.json) and [frame timing notes](PERFORMANCE_BUDGET.md). The old app is preserved alongside the new version.

## Aftershock · v0.28.0

[Six playable attacks and counters](docs/AFTERSHOCK.md) are live in Rift Trials and Dragon Realms. This pass changes movement, posing, damage footprints, recovery, sounds and the environment. Smaller stalkers, ranged wildlife and nest escorts also vary their behavior by habitat. The rig uses procedural deformation on existing jointed meshes. Arena scarring and fractured props are local to one encounter.

[203 packaged checks and 15 Unity tests passed](docs/validation/aftershock.json) · [Frame timing conditions](PERFORMANCE_BUDGET.md) · [Remaining limitations](KNOWN_ISSUES.md)

## Six Hunts · v0.27.0

The three dragons have their own upper bodies and mouths. All six bosses have revised silhouettes and postures. Enter **Rift Trials** or **Dragon Realms** from the home menu. The new ridges, thickets, mesas, ice shelves and terrain eruptions are specific to these hunt arenas. The new body meshes also appear during expeditions. [Gameplay comparisons](docs/SIX_HUNTS.md) · [Checks](docs/validation/six-hunts.json) · [Capture steps](tools/predators/README.md#six-hunts).

## Titans · v0.26.0

Choose **Dragon Realms** or reach wave two in **Rift Trials**. Three pairs of bosses have new sculpts, larger rigs, different movement and follow-up attacks. Ground and flying forms share a regional skull. Large creatures need more time to dodge. The camera and close attacks account for the new sizes. See [controls, captures and limitations](docs/TITANS.md) and [the measured checks](docs/validation/titans.json).

## Stellar commissioning · v0.25.0

[Gameplay and controls](docs/NEW_DAWN.md#dyson-project) · [Recorded checks](docs/validation/stellar.json). Run the packaged player with `--voyager-qa --stellar-check` and an isolated `BH_EVIDENCE` directory. Add `--stellar-film` to record all frames. The film uses this build for the alignment, scale views and final swarm. Other chapters use the v0.24 player and a capture build with edited captions.

## Learning to dodge

Source v0.24.0 adds charge anticipation to Rift Trials and Dragon Realms, plus a skinned EVA suit for Orion. Strafe while holding R2 or the left mouse button, release after about a second and repeat in the same direction. A creature with room to move can sidestep a third matching attempt. Change your timing or strafe the other way to counter it.

The [20-second video](docs/media/wayfarer-world-model.mp4) combines existing launch and orbital footage with [new player tests](docs/validation/prediction-capture.json). The new capture uses a scripted starting state, virtual gamepad and extended enemy attack cooldown. The curves and counters are editorial overlays from training and player logs. Frame timing is edited. The two fitted model files reproduced byte for byte in an isolated rerun.

To repeat the tests on the Mac, use an empty evidence folder. The capture includes one orbital comparison and five charge attempts.

```sh
out="$(mktemp -d)"
BH_EVIDENCE="$out" "Build/Wayfarer 0.24.0/Event Horizon.app/Contents/MacOS/Event Horizon" --voyager-qa --mind-check -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile "$out/player.log"
python3 tools/check_prediction_capture.py "$out"
```

## Dragon Realms

Local v0.23.0 adds three dragons and three gliding sentries to 30 existing worlds. The other nine animals have new heads, jaw linings, eyelids, teeth, layered shells and feet. [See the game captures](docs/media/realms/index.html).

* **Endless hunt** starts from Dragon Realms on the main menu. Leave the marked area or interrupt the dive with a charged Aurora Ray. Capitalize on the grounded recovery and clear every guard. The first circuit visits 30 different locations, then rotates its starting point. Difficulty growth is capped. Retry the same stop after a loss.
* **After a clear**, Cross or Enter starts the next fight with 69% flux. Triangle or T grants 23% extra direct damage instead. The choice lasts for that hunt and its retries. Circle or Backspace leaves the run. Only the best clear count carries over after quitting.
* **Campaign** worlds marked [DRAGON] have gliders and a flying nest boss. Restore the relay, then approach the nest. Ordinary Rift Trials still has its three original ground bosses and the orbital finale.
* **Validation** includes [the route sweep, controller clears, save reload, rendering and before/after performance](docs/validation/dragon-realms.json). The [34.5-second capture](tools/predators/README.md#player-verification) is local and uses the game’s own camera and effects.

## Rift Trials

Local v0.22.0 on Apple Silicon adds two waves per hunt on [Brindle](docs/media/rift/thorns.jpg), [Cinder](docs/media/rift/cinder.jpg) and [Nivalis](docs/media/rift/nivalis.jpg), followed by [the Ark](docs/media/rift/ark.jpg) in orbit. Use **Rift Trials / Behemoths and fleets** on the title screen. Movement stays relative to the selected target. Build flux by landing hits. A timed guard turns incoming damage into a counter.

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move and switch target | WASD and Tab | Left stick and R3 |
| Tidal Arc, three chained hits | Tap J repeatedly | Tap Square repeatedly |
| Comet Step, dodge or close strike | Space with direction | Cross with direction |
| Aurora Ray | Hold and release left mouse | Hold and release R2 |
| Mirror Guard | Q just before impact | Circle just before impact |
| Solar Fan | E | Triangle |
| Zenith Fall | R | R1 |
| Eclipse at full flux | F | L1 |
| Toggle HUD | V | D-pad left |
| Pause | Escape | Options |
| Continue or retry at a result | Enter | Cross |
| Exit at a pause or result | Backspace | Circle |

The arcade run is independent and resets when leaving. Brood displays, changed wild encounters, plasma wakes, hull detailing and impact reactions also appear during ordinary exploration and fleet battles. The seven-action controls and fracture basins belong to Trials.

### Recordings

The local library contains four 144-second volumes and an 88-second fight. Each named planet has a six-second stop, including the archive landmark and a staged animal or pilot view. The atlas used the earlier v0.22 field build. The combat movie uses the final giant models and arenas. All five use live Mac player frames, scripted inputs, music disabled and fixed 24 Hz capture.

On a Mac with the v0.22.0 player, FFmpeg and Python 3, these commands generate a fresh set. Use an empty work folder and allow about 4 GB for the frames and exports.

```sh
python3 tools/record_rift.py --work evidence/next-rift
python3 tools/rift_library.py
```

Use `--volume 5` for combat only, or `--encode-only` with previously retained source frames. For the input test without recording, start the player with `--voyager-qa --rift-check` and set `BH_EVIDENCE` to a fresh directory. [Validation](docs/validation/rift.json) separates gameplay, video and regression checks.

## Sunward · v0.21.0 local Mac build

Choose **Sunward / City to orbit**. It is a four-chapter side story with a separate `wayfarer-sunward-v1.json` checkpoint. The twelve main chapters and the existing Skyray and Glass Coast records are independent. Resume from the same title entry or replay after delivering the plates.

| Chapter | Controls and objective |
|---|---|
| The ferry pilot | Launch with Cross / Space. Tap R1 / E to follow the bridge corridor and again when close to board [Petrel](docs/media/sunward/petrel.jpg). Hold R2 / W to fly. Steer with the left stick or A/D and arrows. Brake with L2 / S. |
| The sky goes quiet | R1 / E ignites [Aurora](docs/media/sunward/stage.jpg). Change thrust with R2 / W, trim with the stick or A/D and arrows, then watch [Pelagos](docs/media/sunward/pelagos.jpg) come into view. |
| One missing orbit | R1 / E begins the relay approach. Hold R2 / W through the three beacons. After docking, move with the stick / WASD and rise or fall with Cross and L2 / Space and left Ctrl. Approach the [clock](docs/media/sunward/clock.jpg), hold R1 / E to recover it, then return to the hatch. |
| Umbra’s reply | R1 / E transfers to [Umbra](docs/media/sunward/umbra.jpg). R2 / W zooms the telescope. Hold R1 / E to track all three exposures. The reply appears on screen and the survey awards 35 science in this record. |

Toggle the HUD with R3 / V. Jet and rocket guidance hold the route. See [scope and remaining work](KNOWN_ISSUES.md#sunward).

[The 28-second video](docs/media/wayfarer-v0.21.0-sunward.mp4) uses real frames from the packaged Mac player driven by scripted gamepad input. It shortens the flight with cuts and speed changes. Sound comes from the player’s effects mix with music turned off. [Validation](docs/validation/sunward.json) covers the route, save recovery, replay, and a pixel check on Umbra after the origin fix. No real-time FPS or physical controller result is inferred.

To reproduce on a built Mac player, use new, empty output directories. Recording needs FFmpeg for the edit and about 1 GB for the source sequence.

```sh
python3 tools/check_sunward.py
python3 tools/check_sunward.py --film --output evidence/sunward-new
python3 tools/cut_sunward.py evidence/sunward-new
```

## Skyray · v0.20.0 local Apple Silicon build

Open `Build/Wayfarer 0.20.0/Event Horizon.app` and select **Fly the Skyray suit**. The first run starts beside a parked Oriel on Sound Bridge. Subsequent runs resume the separate Skyray checkpoint. The three campaign slots and the Glass Coast drive keep their own files.

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Open outfits on foot | K | D-pad right |
| Select, rotate, equip, cancel | W/S or arrows, A/D, Enter, Esc | D-pad up/down, right stick, Cross, Circle |
| Launch or climb with Skyray | Space | Cross |
| Move and turn | WASD and mouse | Left and right sticks |
| Descend, boost | Left Ctrl, Shift | L2, R2 |
| Land or cancel landing | Q, Space | Circle, Cross |
| Board near parked vehicle | J | Triangle |
| Start or cancel Bell Line in Skyray | E | R1 |
| Cycle weather and light in free flight | F3 | D-pad up |
| Hide or show flight HUD | V | R3 |

The [Quay jacket](docs/media/skyray/jacket.jpg) and [Tide Service uniform](docs/media/skyray/astronaut.jpg) use normal on-foot movement. [Skyray](docs/media/skyray/shell.jpg) replaces jump with powered flight during surface exploration. Release lift and movement to hover. Boost follows forward look pitch outside its level band. Steering, dive and climb also work with independent controls. Turn off motion effects to suppress extra roll, speed zoom and ribbons. Clothing is available during supported story walks. The staged prologue, tram, interiors and seated travel retain their own movement.

**Bell Line** is optional. Clear the bridge, skim the north channel, climb above the ferries, cross the open bell at Calder Exchange and land beside Loom Market. The run and personal best persist. A descent over water levels off above the waves. Move over a wharf or road before landing.

Run `python3 tools/check_skyray.py` against the installed Mac player. Use `--free` for the bridge landing, `--profile` for two stationary samples or `--record` to capture fixed-step gameplay. Each test uses a fresh QA save directory.

### Verification

The Mac player completed [33 Bell Line checks and 24 free flight checks](docs/validation/skyray.json). Shared assertions run in both modes. The route passed through [Calder Exchange](docs/media/skyray/chime.jpg), finished at [Loom Quay](docs/media/skyray/feet.jpg) and turned back toward [Sound Bridge](docs/media/skyray/promenade.jpg). The final turn includes a test for the previously obstructed café camera. The v0.19 test used an archived drive save. Unity passed 14 Edit Mode and one Play Mode tests. The final build also passed 44 campaign input tests and 28 driving checks. An earlier candidate passed another 179 rally, vehicle, story and orbital checks before the camera correction. See [performance](PERFORMANCE_BUDGET.md) and [remaining issues](KNOWN_ISSUES.md).

The [v0.19 drive](docs/media/skyray/before.jpg) and [v0.20 drive](docs/media/skyray/after.jpg) show the same road, route marker at 426 m, controller sequence and 108 km/h. Both are live player captures.

## Glass Coast · v0.19.0 local Mac build

Open `Build/Wayfarer 0.19.0/Event Horizon.app` and select **Drive the Glass Coast**. Start at Tidegate in the Oriel. The first job is a westbound run to Calder Quay. Stop within 32 m of the junction. The clock determines the express bonus, and late jobs still pay. Discoveries grant science. Free driving and observation use their own record.

| Action | Keyboard | Controller |
|---|---|---|
| Drive, steer and brake | W/S, A/D, Space | R2/L2, left stick, Cross |
| Accept or deliver at a stop | E | R1 |
| Switch vehicle while stopped | X | Square |
| Cycle destination without a load | Comma / period | D-pad left / right |
| Return to lane, cycle view, get out | R, V, J | D-pad up, R3, Triangle |
| Cycle forecast, blue hour and squall | F3 | Circle |
| Open or close the observatory while parked at a stop | F7 | L1 |
| Switch optics, orbit, zoom, toggle labels | E, mouse or arrows, W/S, H | R1, right stick, triggers, Square |

The observatory points the active camera at Pelagos, Umbra, Nivalis and the spiral. A second Pelagos angle looks down on the ocean. Driving and job time pause while observing. The new star field, atmosphere, clouds, ocean, accretion shading and Nivalis ring also render in normal flight.

**Mac verification.** [Results](docs/validation/glass-coast.json) include 14 Edit Mode tests, one Play Mode test, 28 Glass Coast assertions, a native steering pass on all 20 segments, 108 story checks, 27 motor checks, 23 race checks and five orbital survey checks. The automated steering rig stages each entrance separately. The delivery exercise uses synthetic gamepad events through the main menu. Launch Services repeated all 28 checks with a disposable save in the system temporary directory. Physical controller feel remains untested.

Compare the same 1600 × 900 orbit [before](docs/media/glass-coast/before.png) and [after](docs/media/glass-coast/after.png). The local 30-second cuts in `archive/` use recorded 1920 × 1080 Unity player frames. They are silent and edited. Selected street shots start at staged positions.

```sh
python3 tools/check_glass_coast.py
python3 tools/check_glass_coast.py --roads
python3 tools/check_glass_coast.py --profile
python3 tools/check_glass_coast.py --record --full-hd
```

The last command records 30 fps JPEG sequences and frame markers in a fresh evidence directory. Allow about 1.2 GB of space.

## Meridian 06 · v0.18.0 local build

Open `Build/Wayfarer 0.18.0/Event Horizon.app` on Apple Silicon. Start **Race the Coast Cup** to drive immediately, or **Begin First Light** to see the working waterfront. Take Senn’s recorder and board the rover. Press **V** or **R3** for the driver’s seat.

- The four-seat rover has a redesigned hull, wheel arches, tread, recovery hardware, cockpit, lamp clusters and glazing. The instrument rail shows wheel travel, steering, gear, braking and speed. The six suspension samples use the driving surface on raised roads. At the same quay stop, the instrumented previous build reported zero contacts and this build reported six.
- The four Dawnport traffic bodies and two quay service vehicles run on the existing routes. They remain autonomous. The three rival crews retain their competition shells with updated finishes. Construction occurs in the existing Orbit scene at runtime.
- The [before and after measurements](PERFORMANCE_BUDGET.md) include GPU and frame-time percentiles. Open `archive/Wayfarer-v0.18.0-Motors.html` locally for 15 comparisons and the moving dashboard. The viewer embeds 31 original player frames. Exterior detail cameras share vehicle-relative offsets. The drive uses the current in-game camera in each build.
- The [validation record](docs/validation/meridian-validation.json) covers 14 Edit Mode tests, one Play Mode test and 863 packaged assertions. The world-art suite used stills, so the film-only booster separation assertion was outside this run. The Low and Ultra motor routes each passed 27 checks with 16 vehicle views. Separately, the full story tour passed 108 checks and captured 55 views. Both pre-Lantern dispositions survived conversation and save reload. The rally crossed 17 gates and finished first over 1,577 m. The input device was a synthetic gamepad. The local app passed ad hoc signature verification and the [package scan](docs/validation/meridian-app-security-summary.json).

Reproduce the motor route from the repository root. Provide the earlier instrumented run to make a local comparison. The standard v0.17 player predates the additional camera flag.

```sh
python3 tools/check_motors.py --profile --output evidence/motors/current
python3 tools/check_motors.py --low --output evidence/motors/current-low
python3 tools/check_motors.py --reuse --output evidence/motors/current --before evidence/motors/before --review evidence/motors/current-review.html
```

See [the current constraints](KNOWN_ISSUES.md) and [the next review](NEXT_SESSION.md).

## Needle Strait · earlier v0.17.0 build

Start **First Light**. The central Saltglass panel slides open as you approach. Toggle the coastal squall with **F3** or **D-pad Down** on either side of the door. Take the lift, cross to Daybreak and collect the recording. At the top of Lantern Steps, use **E** or **R1** at the Line 03 stop. Ride to Daybreak Glass with Daya, use the press and return. The installed lens stays lit. The original rover, cutter, relay, Umbra and return routes are still accessible.

| Area | Implemented | Remaining work |
|---|---|---|
| Saltglass to Lantern Steps | Walkout, furnished rooms, lift details, working café set, pier storefronts, modular skyline, moving transport, storm, wet materials, local swells and ferry wake | More accessible buildings, coherent distant shore, denser crowds and boat contact |
| Characters | Updated faces, skin, eyes, grooming, raised garment details, mouth curves, gaze, measured hand targets and interruptible exchange camera | Bespoke topology, cleaner seams, directed performance, sustained hand contact through the full motion |
| Rail and industry | Round trip, mid-trip save, casting, station mount, three story-specific lens slots | Full playthrough and close-ups of the two later lens variants, additional workers and jobs |
| Flight | Pilot optics and chest fittings, service deck, secondary disk detail and highlight response | Full crew interiors, more vehicle classes, deep-space and planet-by-planet direction |

### Reproduce the player checks

Use the built Apple Silicon player. Each command gets its own evidence directory and disposable save. Close other game players before profiling. The tour includes the balcony, press and handoff. Use the shorter standard route for comparisons against a v0.16 control instrumented with the same camera marks.

```sh
python3 tools/check_first_light.py --glass-tour --output evidence/needle-tour
python3 tools/check_first_light.py --glass --profile --output evidence/needle-ultra
python3 tools/check_first_light.py --glass --profile --balanced --output evidence/needle-balanced
python3 tools/check_first_light.py --glass --profile --performance --output evidence/needle-low
python3 tools/check_harbour_visemes.py
python3 tools/check_lantern_voice.py
```

`tools/compare_needle_strait.py BEFORE AFTER OUTPUT.html --tour TOUR` checks 16 paired views, their metadata, frame timing and the three additional views. The control needs the capture code. The public v0.16 download predates these marks. Clouds, NPCs, performances and traffic keep moving. The dashboard embeds player screenshots directly and requires no network access.

The extended player run passed 108 checks with 55 gameplay views and 19 camera marks. The ordinary Low, Balanced and Ultra runs passed 91 checks each. These repeat much of the same route. Both pre-Lantern saves retained their choice through a conversation and reload. Unity passed 14 Edit Mode tests and one Play Mode test before the last visor and elbow adjustments. The final player was rebuilt and exercised after those adjustments. Input came from a simulated controller.

The [packaged validation](docs/validation/needle-strait-validation.json) covers 864 distinct assertions across 20 reports. The first batch passed 846 before the optional planetary movie filled its scratch space. Planetary stills then passed all 17 assertions at 1920 × 1080. A motion capture of the same route at 960 × 540 passed all 18, including booster separation during the longer launch. This retry is separate from the 1080p comparison frames and profiling. See the [capture hashes](docs/validation/needle-strait-captures.json) and [arm64 package verification](docs/validation/needle-strait-package.json). The Mac app is signed locally with no Developer ID notarization.

The v0.17 app remains at `Build/Wayfarer 0.17.0/Event Horizon.app`. Open `archive/Wayfarer-v0.17.0-Visual-Review.html` for 16 before-and-after pairs and 18 additional views. The review embeds 50 original player captures. The controller checks and capture tools are in the repository. The binary and full review stay local.

For current evidence see [the performance report](PERFORMANCE_BUDGET.md) and [remaining issues](KNOWN_ISSUES.md). The entries below describe earlier builds.

First Light begins from the title screen or through the pause menu of an existing campaign. It adds a furnished walkable apartment, opening shutters, recoverable lift ride, café, signalled harbor crossing, six-wheel rover approach, cutter boarding, two named crew, a native-physics climb and a guided or manually piloted relay approach. At Umbra, the receiver compares the ship's local clock with the harbor carrier. The public warning changes garage prices and faction reputation. Keeping the recording changes the science reward.

The project includes a configurable route asset, two Unity test assemblies, isolated packaged controller acceptance, frame capture with the game mix and an Editor location panel. Saved journeys preserve the bridge, lift, approach and ending. The cutter becomes a selectable free-flight hull after either ending. Returning to the café changes Senn’s response. The quay’s wake, ferry, fabric and shader response share the port setting with the original expedition and colony campaign.

## Lantern Steps · v0.16.0

Choose **Return to Senn / Lantern Steps** from Pause on a completed First Light record, or accept the call at Umbra. A player can step away from the console, save, reload, return to the rover and revisit the result. A different flight record retains its own ending.

| Route | Gameplay and consequence |
|---|---|
| Nine Minutes of Light | The public warning saved Ferry Nine. Go up the stairs to collect Oran's cell and carry it to the market clinic. Restore the lamps, ward heat and cold storage. Talk to Senn to earn 30 alloy. |
| The Last Ferry | The private recording brings Senn to work after hours. Retrieve the wire from the pier, follow the lamps up to the exchange and lock all three carriers. Let Senn know what you heard to earn 45 science. |

The plaza, freight ramp and Signal Exchange share the walkable quay. The district adds up to 24 named residents including Oran. Paired conversations, photography, shift work, shelter and stair traversal run alongside a passing tram, moving laundry and the rotating brass instrument in the square. Street replies change after the job. Local synthetic voices for Senn, Oran, Nell and 23 residents ship with 145 timed caption cards. The performance rig drives the mouth from speech and places hands at the cell handles.

The Apple Silicon build passed **91 route checks and 864 established checks**. The 91 checks ran on both Low and Ultra. The total counts them once. All eight Edit Mode and one Play Mode tests passed. A separate test loaded both genuine v0.15 endings, talked to Senn and reloaded the new checkpoint on a copy of each record. The controller tests used injected gamepad input. The [2:16 gameplay recording](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/v0.16.0/lantern-steps.mp4) contains 3,261 rendered 1080p frames at 24 fps and stereo game audio. A separate audio check compared 15 spoken cues to their dry recordings.

[Two outcomes](docs/media/lantern-steps.jpg) · [Low preset fix](docs/media/lantern-depth.jpg) · [Route assertions](docs/validation/lantern-playthrough.json) · [Build, suite and capture checks](docs/validation/lantern-validation.json) · [Performance](PERFORMANCE_BUDGET.md) · [Package integrity](docs/validation/lantern-package.json) · [Source scan](docs/validation/lantern-source-security-summary.json) · [Player scan](docs/validation/lantern-app-security-summary.json)

| Changed area | Files |
|---|---|
| Missions, voice, carrying and camera | `FirstLightVoyage.cs`, `FirstLight{Flight,Game,HUD}.cs`, `Voyager{Game,UI}.cs`, `Lantern{StepsGame,StepsHUD,Dialogue,Optics,Cargo,Performance}.cs` and `Resources/LanternVoices` |
| District, light and market | `FirstLightQuayLantern*.cs`, `FirstLightQuayAftermath*.cs`, `StoryLanding.cs`, `FirstLightLighting.cs`, `OrbitRenderer.asset`, `BuildDemo.cs`, `LanternPaving.hlsl`, port shaders and the three new printed atlases |
| Residents and animation | `Lantern{Residents,Crop,Wardrobe,Workwear}.cs`, `Dawnport{Crowd,Footing,Expression,Game,Workwear}.cs`, `DawnportPeople.shader`, `FirstLightCivic*.cs` and `SennCounter.cs` |
| Reproduction | `FirstLightRouteTests.cs`, `FirstLightChecks.cs`, `LanternChecks.cs`, `StormbreakFilmAudio.cs`, `tools/check_first_light.py`, `tools/check_lantern_*.py` and the [asset generators](ASSET_REQUIREMENTS.md) |

## Tide Service · v0.15.0

The opening apartment now has an upholstered settee, reading chair, plants, fitted throw, woven keel-pattern rug and a cabinet of hydrophone records. Its windows look across a photographed dawn sky, real water and the rebuilt Needle Gate. Pelagos' eastern shoulder has field-scanned rock, drainage marks and wind-shaped trees placed at native terrain heights.

Daybreak Quay now has a fish exchange, net loft, ship chandler, pottery shop, bakery, repair shed, tide clock and cargo crane. Workers attend counters and deliveries. Freight carts carry either an insulated box or a cable drum. Visiting Senn with E or R1 frames an interruptible in-game performance. The recorder, hands, gaze, replay click and hydrophone share the beat clock. Looking or moving restores the ordinary camera.

Four crewmates wear articulated pressure suits. The pilot’s coat of arms shows the tide-survey tern. Survey 06 has a glazed four-seat cabin, mechanical suspension, rain wiper, lamps, service markings, and six tyres driven by the existing contact simulation. Right-stick orbit and R3 expose the side and driver's seat in ordinary play. Shop boundaries constrain the walking, driving and chase cameras. [Before and after](docs/media/harbour-before-after.jpg) · [Gameplay recording](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/v0.15.0/tide-service-tour.mp4)

The 0.15.0 Apple Silicon package passed 44 First Light checks and 864 established gameplay checks, plus 5 Unity Edit Mode tests and 1 Play Mode test. The same package supplied 941 frames of 1080p gameplay and stereo audio across 18 camera views and story beats. On the M4, the apartment and café averaged 33.4 and 33.5 FPS on Ultra, and 46.3 and 50.2 on Low.

The release’s verification counts, measurements and asset identities are in the [validation report](docs/validation/harbour-validation.json), [individual route checks](docs/validation/harbour-playthrough.json), [performance budget](PERFORMANCE_BUDGET.md) and [known issues](KNOWN_ISSUES.md). The previous release’s [v0.14 results](docs/validation/firstlight-validation.json) remain available.

### Source map

| Implemented change | Main files |
|---|---|
| Port architecture and working streets | `FirstLightQuay{Trades,Market,Clock,Dockyard,StreetCraft,Harbour}.cs`, `FirstLightCivicCarriers.cs`, `QuayAsphalt.shader` and `TradeDistrict.shader` |
| Saltglass furnishings, textile art and daylight | `FirstLightQuay{Furnishings,House}.cs`, `FirstLightLighting.cs`, `TidePortSky.hlsl`, `Atmosphere.shader`, `CoastalWater.shader`, `NeedleGateStone.shader`, and the meshes and maps in `Resources/FirstLight` |
| Hillside and coast | `DawnportHeadlandView.cs`, `DawnportHeadland.hlsl`, `PlanetSurface.shader`, `DawnportLayout.cs`, `PlanetExpedition.cs`, and `tools/build_dawnport_headland.py` |
| Senn, protection suits and movement | `SennCounter.cs`, `SennCoils.cs`, `SennTextiles.cs`, `SennWorkwear.cs`, `DawnportExpression.cs`, `FirstLightCivicHands.cs`, `FirstLightSound.cs`, `PelagosSurveySuit.cs`, `PelagosSuit{Shell,Limbs}.cs`, and `DawnportCrowd.cs` |
| Vehicles and controls | `RoverField{Coach,Wheel,Equipment}.cs`, `RoverView.cs`, `RoverGame.cs`, `FirstLightQuay.cs`, and `DawnportGame.cs` |
| Reproduction and review | `FirstLightChecks.cs`, `tools/check_first_light.py`, `tools/compare_first_light.py`, and the corresponding asset-generation scripts under `tools/` |
