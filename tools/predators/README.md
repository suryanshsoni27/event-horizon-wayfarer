# Sculpting Wayfarer wildlife

The Mac build loads the checked-in resources. Rebuilding the art is optional. Run these commands from the repository root with Python 3.13.

```sh
python3.13 -m venv .venv
.venv/bin/python -m pip install -r tools/predators/requirements.txt
.venv/bin/python tools/predators/hide.py
.venv/bin/python tools/predators/bake.py --jobs 2
.venv/bin/python tools/predators/verify.py
.venv/bin/python tools/predators/fascia.py --jobs 2
.venv/bin/python tools/predators/verify_fascia.py
```

Ground crowns live in `skull.titan`. `lineages.py` sculpts the airborne head displays and shapes both halves of each bite around the jaw pivot. Use `bake.py 2 5 8` to regenerate just the three large families. IDs follow `SurfaceEcology`. Each group of three has a tracker, a ranged animal and a giant. The ranged pack includes sentry fins. The giant pack includes dragon parts.

* `skull.py` and `anatomy.py` carve smooth unions and recesses. They add shaped cross-sections along the ridges, individual teeth, ventral plates and foot joints. Bind space looks along +Z. Keep the moving cheek web and jaw hinge aligned at (0, −0.143, 1.02).
* `wings.py` builds articulated drake spars, double-sided sails, rudder links and separate fins for rays. The distal wing reuses the same bend in all three shader passes.
* `sculpt.py` bakes multi-radius occlusion, reduces loft grid density for distant views and packs each mesh. `hide.py` creates a seamless, seeded 1024² linear relief map. Unity generates its mip chain.
* `PredatorSkin.cs` reads WFB2 in a single species load. Each 32-byte vertex holds three float positions, four signed normalized 16-bit normal components, four normalized color bytes and four half floats for surface coordinates, tissue ID and deformation weight. Index buffers use unsigned 16-bit triangles with four-byte alignment. IDs 16–31 are reduced versions of IDs 0–15. Giant packs use slots 13–15 for the airborne torso, skull and jaw. `verify.py` checks both sets, the material channels, geometry bounds, orientation and actual triangle budgets.
* Model changes belong in this directory. Preserve Unity’s existing meta files. The game shares the relief map and caches meshes per surface-art instance. Derived sky forms retain the native planet and role identifiers.

## Skin, joints and armor

Rebuild the WFB2 sources before generating a changed WFS1 skin. Use `fascia.py 8 8d` for the two ice giants, or omit the keys for all twelve forms. The other gliding animals keep their fin rigs. Preserve existing Unity meta files.

* `fascia.py` uses the shared chest sculpt and solves the game's neutral stance. It merges the limb volumes into the trunk, shapes toe pads and tendons, and binds the WFB2 plates to rigid joints. Index 0 is the chest. Subsequent groups of four indices represent shoulder, elbow, wrist and toe. Left comes first.
* Each resource begins with its uncompressed byte count and a gzip stream. WFS1 stores the species, air flag, joint count, seven rest floats per joint, then two mesh tiers. Each tier starts with vertex, index, organic vertex and organic index counts. Vertices are 48 bytes. The WFB2 channels occupy 32, followed by four joint bytes, four normalized weight bytes and four half floats for the limb index and signed normal displacements. Indices are little-endian unsigned 32-bit values.
* `PredatorRig.cs` loads both tiers for the requested form. `PredatorWeights.hlsl` applies the dual quaternion palette to the color, depth and shadow passes. Plate vertices have one rigid weight. `verify_fascia.py` checks the core for connectivity, paired oriented edges, normalized weights, complete joint coverage and sane detail levels. Use its triangle counts for the assembled models. `verify.py` counts the legacy source geometry.

## Blender portraits and breakable props

The editable sources are in [ArtSource/Predators](../../ArtSource/Predators). Unity loads the corresponding geometry from `Assets/Resources/Predators`. Blender is an offline dependency. A clean game build uses the committed bytes.

To compile existing art, use the tested standalone Blender module with Python 3.13 in a separate environment. Run from the repository root.

```sh
python3.13 -m venv .venv
.venv/bin/python -m pip install -r tools/predators/atelier/requirements.txt
.venv/bin/python tools/predators/atelier/forge.py --export-only
.venv/bin/python tools/predators/atelier/outcrop.py --export-only
.venv/bin/python tools/predators/atelier/verify_faces.py
.venv/bin/python tools/predators/atelier/verify_outcrops.py
```

Each creature file has four head and jaw pairs. Ground and flight models sit side by side. The second row has lighter meshes. Edit the basis and the relative `Snarl` and `Blink` keys in object space. The exporter ignores display offsets, reads point attributes and evaluates subdivision at each pose. Keep vertex correspondence, the object properties for species and part, and the original jaw pivot. The motion field stores hinge or phase and a tip lag weight. The visible Blender pigment is a preview. Unity supplies the final skin, membranes, lighting and eye material.

**Regeneration overwrites the corresponding Blender source.** Back up edited art before omitting `--export-only`. Run `forge.py 8` to recreate only the ice pair from the legacy WFB2 source. Run `outcrop.py` to regenerate all nine props. Each cut plane must match its neighbor at the same coordinates. Apply object transforms in edit space and keep the region, variant and index metadata. Validate both outputs after changes.

* WFF1 starts with an ASCII magic, species ID and eight blocks. A block holds a part number, vertex count and index count as little-endian unsigned 32-bit words. Vertices extend the 32-byte WFB2 layout with half4 snarl and blink channels. The fourth components hold inertia and corneal lift. Indices are 16-bit with four-byte alignment.
* WFO1 stores the region, three variants and four fragments after its magic. Each section has vertex and index counts, float3 positions, float2 material and shade, then 32-bit triangle indices. The scene retains its original local anchors. Fracture geometry shares the existing transform palette and mesh.

## Player verification

Set `BH_EVIDENCE` to a **fresh directory per run** and launch the built executable with `--voyager-qa` plus one of these switches. The test harness isolates the campaign and best score.

| Switch | Coverage |
|---|---|
| `--rift-check` | Original scripted fights and fleet HUD, input, save isolation, runtime exceptions |
| `--realm-check` | Menu, pause, loss, retry, three controller clears, both pacts, exit |
| `--realm-sweep` | Thirty planetary landings and two repeat stops, forced interruption, grounded recovery, escort detail swaps and campaign restoration |
| `--rig-check` | Checks both mesh tiers and compares two control frames against a neutral joint palette in six live hunts, then isolates snarl and blink on a fixed face camera |
| `--hunt-profile --hunt-counters` | Runs the three dragon openings and records optional frame timing and profiler counters |
| `--ecology-qa` | Species, finite meshes, native surface contacts and saves |
| `--cinematic-art-qa` | Connected sculpts, face orientation, actual texture binding and rendered pixel response |

Use `python3 tools/record_rift.py --game "Build/Wayfarer 0.30.0/Event Horizon.app" --volume 6 --work evidence/new-roosts --out archive/new-roosts` to generate the 34.5-second reel. Each chapter retains the first 276 gameplay frames. The game finishes each fight off camera before advancing. Music is disabled. Use a separate output folder to preserve a previous video.

## Six Hunts

Use a fresh directory for each run. Replace the app path if needed. This exports the six encounters from the QA player, checks the outcomes, and interleaves six seconds per creature in a 1080p video. Requires Python 3, FFmpeg and ffprobe.

```sh
app="$PWD/Build/Wayfarer 0.30.0/Event Horizon.app/Contents/MacOS/Event Horizon"
out="$PWD/evidence/new-six-hunts"
mkdir -p "$out/air" "$out/earth"
BH_EVIDENCE="$out/air" "$app" --voyager-qa --realm-check --realm-film -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile "$out/air/player.log"
BH_EVIDENCE="$out/earth" "$app" --voyager-qa --rift-check --boss-reel -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile "$out/earth/player.log"
python3 tools/predators/cut_hunts.py "$out" "$out/six-hunts.mp4"
```

The ground recording keeps 144 ticks from the first locked signature windup in each planetary round and continues through the orbital battle. Each dragon segment uses frames 12–155 from its longer capture. The player alternates clean and HUD views. Audio is captured from Unity with music off. Camera, actor positions and scenery come from the fight.

The cutter decodes the finished file and checks the center of every daylight frame. Four consecutive dark, low-contrast frames stop export. This caught the camera entering a rock during the Caldera Rex approach. Inspect the footage manually as well.

## Moving combat timings

Use a fresh evidence folder and launch the same player with `--voyager-qa --hunt-profile`. This is a separate run with frame capture and the fixed clock off. Give the window focus and leave input alone. The pilot moves after the opening dive. Run `python3 tools/predators/analyze_hunts.py "$BH_EVIDENCE/hunt-profile.csv"` to summarize the end-of-frame intervals. It drops the first 1.5 seconds of simulation per roost. Quantiles use nearest rank. The 1% low is the reciprocal mean frame time of the slowest 1%, rounded up to a whole number of samples. The one-second window helps locate spikes around the first impact. Use longer runs for hardware comparisons.


## Before and after

Use `python3 tools/predators/compare_hunts.py PREVIOUS CURRENT comparison.mp4` with two validated capture directories produced as above. This optional tool uses Pillow for typography and FFmpeg for the two 24 Hz streams. On other systems use `--font path/to/font.ttf`. Each pair starts on the same tick relative to the locked ground attack or the dragon spawn. The clip is silent. The gameplay camera, reactions and effects can differ across builds.
