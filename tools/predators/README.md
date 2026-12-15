# Sculpting Wayfarer wildlife

The Mac build loads the checked-in resources. Rebuilding the art is optional. Run these commands from the repository root with Python 3.13.

```sh
python3.13 -m venv .venv
.venv/bin/python -m pip install -r tools/predators/requirements.txt
.venv/bin/python tools/predators/hide.py
.venv/bin/python tools/predators/bake.py --jobs 2
.venv/bin/python tools/predators/verify.py
.venv/bin/python tools/predators/verify_fascia.py
```

Ground crowns live in `skull.titan`. `lineages.py` sculpts the airborne head displays and shapes both halves of each bite around the jaw pivot. Use `bake.py 2 5 8` to regenerate just the three large families. IDs follow `SurfaceEcology`. Each group of three has a tracker, a ranged animal and a giant. The ranged pack includes sentry fins. The giant pack includes dragon parts.

* `skull.py` and `anatomy.py` carve smooth unions and recesses. They add shaped cross-sections along the ridges, individual teeth, ventral plates and foot joints. Bind space looks along +Z. Keep the moving cheek web and jaw hinge aligned at (0, −0.143, 1.02).
* `wings.py` builds articulated drake spars, double-sided sails, rudder links and separate fins for rays. The distal wing reuses the same bend in all three shader passes.
* `sculpt.py` bakes multi-radius occlusion, reduces loft grid density for distant views and packs each mesh. `hide.py` creates a seamless, seeded 1024² linear relief map. Unity generates its mip chain.
* `PredatorSkin.cs` reads WFB2 in a single species load. Each 32-byte vertex holds three float positions, four signed normalized 16-bit normal components, four normalized color bytes and four half floats for surface coordinates, tissue ID and deformation weight. Index buffers use unsigned 16-bit triangles with four-byte alignment. IDs 16–31 are reduced versions of IDs 0–15. Giant packs use slots 13–15 for the airborne torso, skull and jaw. `verify.py` checks both sets, the material channels, geometry bounds, orientation and actual triangle budgets.
* Model changes belong in this directory. Preserve Unity’s existing meta files. The game shares the relief map and caches meshes per surface-art instance. Derived sky forms retain the native planet and role identifiers.

## Blender body sculpts

The [twelve .blend files](../../ArtSource/Predators/Bodies) are editable sources. Open the matching species in Blender 5.3.1. Each scene has a skeleton, a detailed skin, a hidden distance tier and an assembly reference. The lower-detail heads, jaws, wing membranes, tails and pincers in the reference collection help check proportions. Unity attaches the animated parts from their own resources. Editing that collection has no effect in the player.

* Edit the two visible mesh groups in mesh space, switching the collection visibility to work on one tier at a time. Keep a single connected `Musculature` mesh in each tier. Preserve the armature, bone names, deformation groups, point attributes and object properties. Apply sculpt edits to the mesh data before export. Object offsets and unapplied modifiers are ignored.
* The `Pigment` attribute stores color. Preserve `Tissue`, `Follow`, `Limb` and `Compliance` for material identity, tip motion and the three pressure responses. Keep the four strongest influences meaningful. The exporter normalizes them to sum to 255.
* The armature has a root, four bones per leg and five animated controls. Edit the action on Pelvis, Mantle, Sternum and Scapula.L/R. Keep the resting endpoints on frames 1 and 81 and the contact marker on 33. Export samples every fourth frame. Leg lengths and bend planes come from the rest pose. Unity controls the stepping, planting and toe rotations against live terrain.
* Compile saved changes using the commands below. An optional list of form keys after `--export-only` limits the work. For example, `8 8d` rebuilds Glacier Titan and Veilfrost. Keep the existing Unity meta files.

```sh
.venv/bin/python -m pip install -r tools/predators/atelier/requirements.txt
.venv/bin/python tools/predators/atelier/bodies.py --export-only
.venv/bin/python tools/predators/verify_fascia.py
```

Use `bodies.py --check` to compare an in-memory export to the checked-in bytes without writing either file. **Reauthoring replaces the .blend files.** Use `bodies.py --author` only when deliberately regenerating those sources. `body_plan.py` sets the silhouettes, sockets and limb dimensions. `body_clay.py` sweeps the anatomical sections, voxel-remeshes the union in Blender and decimates each tier. `body_skin.py` builds the weights and pressure fields. `body_scutes.py` projects overlapping scales onto the skin. `body_shell.py` constructs toes, quills, fur and armor. `body_rig.py` keys the armature. The old `fascia.py` generator writes WFS1 and overwrites the current runtime resources if invoked directly.

Each resource begins with the uncompressed byte count and a gzip stream. WFS2 stores species, flight flag, joint count and seven rest floats per joint. It adds the sample count, contact index and five translation/quaternion channels per sample before the two tiers. Each tier starts with vertex, index, organic vertex and organic index counts. A vertex is 48 bytes including four joint indices, four weights and four half floats for the limb index and signed deformations. Indices are 32-bit little-endian. The WFS1 loader remains available for earlier packs.

`PredatorRig.cs` loads both tiers once per form. `PredatorPerformance.cs` interpolates the action. `PredatorWeights.hlsl` uses the same deformation in the color, depth and shadow passes. `verify_fascia.py` checks connectivity, paired oriented edges, weights, joint coverage, clip data and detail levels. Its assembled triangle counts include the separate head resources.

## Blender portraits and breakable props

The editable sources are in [ArtSource/Predators](../../ArtSource/Predators). Unity loads the corresponding geometry from `Assets/Resources/Predators`. Blender is an offline dependency. A clean game build uses the committed bytes.

To compile existing art, use the tested standalone Blender module with Python 3.13 in a separate environment. Run from the repository root.

```sh
python3.13 -m venv .venv
.venv/bin/python -m pip install -r tools/predators/atelier/requirements.txt
.venv/bin/python tools/predators/atelier/forge.py --export-only
.venv/bin/python tools/predators/atelier/pack_faces.py --export-only
.venv/bin/python tools/predators/atelier/outcrop.py --export-only
.venv/bin/python tools/predators/atelier/verify_faces.py
.venv/bin/python tools/predators/atelier/verify_outcrops.py
```

The three boss face files each contain four head and jaw pairs. Ground and flight models sit side by side. The second row has lighter meshes. Edit the basis and the relative `Snarl` and `Blink` keys in object space. The exporter ignores display offsets, reads point attributes and evaluates subdivision at each pose. Keep vertex correspondence, the object properties for species and part, and the original jaw pivot. The motion field stores hinge or phase and a tip lag weight. The visible Blender pigment is a preview. Unity supplies the final skin, membranes, lighting and eye material.

The six [pack portraits](../../ArtSource/Predators/Pack) each have a head and jaw at two detail levels. `pack_faces.py` changes skull profiles in a common hinge space and adds lids, cheek structures, sensory hairs and throat tufts. Use `--export-only` after artist edits. The `--author` mode replaces the six pack files and exports their evaluated shape keys. `verify_faces.py` covers both sets.

**Regeneration overwrites the corresponding Blender source.** Back up edited art before omitting `--export-only`. Run `forge.py 8` to recreate only the ice pair from the legacy WFB2 source. Run `outcrop.py` to regenerate all nine props. Each cut plane must match its neighbor at the same coordinates. Apply object transforms in edit space and keep the region, variant and index metadata. Validate both outputs after changes.

* WFF1 starts with an ASCII magic, species ID and part count. Boss packs hold eight blocks and small predators have four. A block holds a part number, vertex count and index count as little-endian unsigned 32-bit words. Vertices extend the 32-byte WFB2 layout with half4 snarl and blink channels. The fourth components hold inertia and corneal lift. Indices are 16-bit with four-byte alignment.
* WFO1 stores the region, three variants and four fragments after its magic. Each section has vertex and index counts, float3 positions, float2 material and shade, then 32-bit triangle indices. The scene retains its original local anchors. Fracture geometry shares the existing transform palette and mesh.

## The forest clearing

`BasinForest.cs` builds the timber and crowns. `BasinMeadow.cs` samples the actual walkable triangles for ferns, blossoms and grasses. `BasinGrove.cs` partitions the vegetation in the landing frame. `BasinLight.cs` projects crown samples onto a shared 512² field and supplies the forest mist pass on supported tiers. `BasinBriar.cs` builds the twisting impact mesh once per arena. `RiftMineral.shader` deforms the coils in sync with the existing pooled eruptions. Only the ember willow is part of the breakable Blender kit. The large trees use generated geometry.

## Player verification

Set `BH_EVIDENCE` to a **fresh directory per run** and launch the built executable with `--voyager-qa` plus one of these switches. The test harness isolates the campaign and best score.

| Switch | Coverage |
|---|---|
| `--momentum-check` | Tests three staged finishers, buffering, four input rates, misses, guard and retarget cancels, rim motion and all six attack paths. Add `--momentum-film` to record 216 frames and effects. |
| `--hunt-watch` | Ten simulated minutes of movement in realm seven with an invulnerable pilot and both pairs of escorts present from the start. Add `--watch-short` for a 32-second probe. |
| `--rift-check` | Scripted fights, fleet HUD, input, save isolation, vegetation budgets and light restoration on reaching orbit |
| `--realm-check` | Menu, pause, loss, retry, three controller clears, both pacts, exit |
| `--realm-sweep` | Thirty planetary landings and two repeat stops, forced interruption, grounded recovery, escort detail swaps and campaign restoration |
| `--rig-check` | Checks both mesh tiers and compares two control frames against a neutral joint palette in six live hunts, isolates the five torso controls, then isolates snarl and blink on a fixed face camera |
| `--body-check` | Loads all twelve live forms, exercises both detail tiers and checks leg lengths, planted ankle targets and boss motion over 576 simulation ticks, then evaluates the six pack portraits in frozen poses |
| `--hunt-profile --hunt-counters` | Runs the three dragon openings and records optional frame timing and profiler counters |
| `--ecology-qa` | Species, finite meshes, native surface contacts and saves |
| `--cinematic-art-qa` | Connected sculpts, face orientation, actual texture binding and rendered pixel response |

Use `python3 tools/record_rift.py --game "Build/Wayfarer 0.33.0/Event Horizon.app" --volume 6 --work evidence/new-roosts --out archive/new-roosts` to generate the 34.5-second reel. Each chapter retains the first 276 gameplay frames. The game finishes each fight off camera before advancing. Music is disabled. Use a separate output folder to preserve a previous video.

## Six Hunts

Use a fresh directory for each run. Replace the app path if needed. This exports the six encounters from the QA player, checks the outcomes, and interleaves six seconds per creature in a 1080p video. Requires Python 3, FFmpeg and ffprobe.

```sh
app="$PWD/Build/Wayfarer 0.33.0/Event Horizon.app/Contents/MacOS/Event Horizon"
out="$PWD/evidence/new-six-hunts"
mkdir -p "$out/air" "$out/earth"
BH_EVIDENCE="$out/air" "$app" --voyager-qa --realm-check --realm-film -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile "$out/air/player.log"
BH_EVIDENCE="$out/earth" "$app" --voyager-qa --rift-check --boss-reel -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile "$out/earth/player.log"
python3 tools/predators/cut_hunts.py "$out" "$out/six-hunts.mp4"
```

The ground recording keeps 144 ticks from the first locked signature windup in each planetary round and continues through the orbital battle. Each dragon segment uses frames 12–155 from its longer capture. The player alternates clean and HUD views. Audio is captured from Unity with music off. Camera, actor positions and scenery come from the fight.

The cutter decodes the finished file and checks the center of every daylight frame. Four consecutive dark, low-contrast frames stop export. This caught the camera entering a rock during the Caldera Rex approach. Inspect the footage manually as well.

## Twelve forms

Use a fresh directory and the executable from Six Hunts. The inspection camera follows live AI in the trial scenes. Its 24-second reel includes the complete 576 frames with one chapter per form and no audio. Remove `--body-film` to save only three stills per actor and the checks.

```sh
mkdir -p "$out/body"
BH_EVIDENCE="$out/body" "$app" --voyager-qa --body-check --body-film -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile "$out/body/player.log"
python3 tools/predators/cut_bodies.py "$out/body" "$out/twelve-forms.mp4"
```

## Moving combat timings

Use a fresh evidence folder and launch the same player with `--voyager-qa --hunt-profile`. This is a separate run with frame capture and the fixed clock off. Give the window focus and leave input alone. The pilot moves after the opening dive. Run `python3 tools/predators/analyze_hunts.py "$BH_EVIDENCE/hunt-profile.csv"` to summarize the end-of-frame intervals. It drops the first 1.5 seconds of simulation per roost. Quantiles use nearest rank. The 1% low is the reciprocal mean frame time of the slowest 1%, rounded up to a whole number of samples. The one-second window helps locate spikes around the first impact. Use longer runs for hardware comparisons.


## Before and after

Use `python3 tools/predators/compare_hunts.py PREVIOUS CURRENT comparison.mp4` with two validated capture directories produced as above. This optional tool uses Pillow for typography and FFmpeg for the two 24 Hz streams. On other systems use `--font path/to/font.ttf`. Each pair starts on the same tick relative to the locked ground attack or the dragon spawn. The clip is silent. The gameplay camera, reactions and effects can differ across builds.
