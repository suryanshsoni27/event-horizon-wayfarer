# Next session

Start with `Build/Wayfarer 0.31.0/Event Horizon.app`, the [Creature Atlas](docs/CREATURE_ATLAS.md) and [timings](PERFORMANCE_BUDGET.md). The local recovery branch is `checkpoint/visages-119d0c6`. Run `bodies.py --check` before editing the sources. Export changes with `--export-only`. Recheck the two creature inspections and compare close shots with the [saved player results](docs/validation/bodies/report.json). Next, measure individual claw clearance during mixed fights on steep terrain.

Start with `Build/Wayfarer 0.30.0/Event Horizon.app`, [Primal Visages](docs/PRIMAL_VISAGES.md), [the validation report](docs/validation/visages/report.json) and [timing notes](PERFORMANCE_BUDGET.md). The recovery branch is `checkpoint/motion-b04914f`. Test the pilot sightline at multiple FOVs and capture a long mixed fight. The next art pass should separate the three shoulder and chest anatomies. Use `--export-only` when compiling artist edits from the Blender sources.

Start with `Build/Wayfarer 0.29.0/Event Horizon.app`, the [creature motion comparison](docs/CREATURE_MOTION.md), [test report](docs/validation/motion/report.json) and [performance notes](PERFORMANCE_BUDGET.md). The local recovery branch is `checkpoint/aftershock-c962936`. Test a long mixed-pack encounter and profile the first skin decode. Recheck the shoulder views with `--voyager-qa --rig-check`. Keep the pose comparison and frame pacing runs separate.

Open `Build/Wayfarer 0.28.0/Event Horizon.app`. Start at [Aftershock](docs/AFTERSHOCK.md), [the test report](docs/validation/aftershock.json) and [remaining issues](KNOWN_ISSUES.md). Local rollback point `checkpoint/wilds-4720e9e` preserves v0.27. Revisit Caldera Rex around air capture frames 358–377 after any camera change. Record the Glacier Titan's forelimbs through compression and push-off before replacing the forequarter rig. Check membrane crossing in Cinder Fan. Profile a single foreground player on an idle machine.

Start from `Build/Wayfarer 0.27.0/Event Horizon.app` and [Six Hunts](docs/SIX_HUNTS.md). The local recovery branch is `checkpoint/titans-4d52950`. Review [the recorded checks](docs/validation/six-hunts.json) and test the seventh hunt on a physical pad. Focus on foot sliding under load, foreground occlusion and dense-pack timing.

Open `Build/Wayfarer 0.26.0 Titans/Event Horizon.app`. Review [the six encounters](docs/TITANS.md) and [test results](docs/validation/titans.json). The local recovery branch is `checkpoint/pre-titans-5395f54`. The next priority is a crowded hunt on a physical controller with an idle-machine profile.

Start at `Build/Wayfarer 0.25.0/Event Horizon.app`. Check [stellar alignment](docs/validation/stellar.json) and the [gameplay chapter list](docs/media/wayfarer-v0.25-chapters.txt). Recovery point `checkpoint/pre-stellar-b4ac273`. The next test is a normal progression run through the last sector with a physical controller.

Start with `Build/Wayfarer 0.24.0/Event Horizon.app` and the [capture procedure](IMPLEMENTATION_STATUS.md#learning-to-dodge). The recovery point is `checkpoint/pre-prediction-24b430b`. GitHub main includes the v0.24 source and refreshed demo. The packaged development build remains local. Verify ordinary attacks during repeated charges and test the sidestep beside obstacles. The local export and training scripts for the short film are in `evidence/flightcut/` and `evidence/minds/`.

Previous milestone · `Build/Wayfarer 0.23.0/Event Horizon.app` and the [Dragon Realms results](docs/validation/dragon-realms.json). Recovery point `checkpoint/rift-v022-e2191e1` is the previous local release. The short film lives at `archive/Wayfarer-Dragon-Realms/Dragon-Realms.mp4`. Review the [before and after viewer](docs/media/realms/index.html) locally. Prioritize an idle M4 capture and a physical controller run on the seventh hunt. Check for wing overlaps and profile the larger packs. [Reproduction steps](tools/predators/README.md) cover meshes, player tests and movie export.

Previous milestone · `Build/Wayfarer 0.22.0/Event Horizon.app` and [Rift Trials](IMPLEMENTATION_STATUS.md#rift-trials). The previous release is preserved in `checkpoint/sunward-v021-42f91c2`. Inspect `archive/Wayfarer-Rift/Watch.html` on the original Mac. Check close contact on Brindle and the first five frames of each arrival. Test the controller on hardware and profile the biggest attacks before increasing the effect budget. Keep the standard campaign slots isolated.

The previous local player was `Build/Wayfarer 0.21.0/Event Horizon.app`. The recovery branch is `checkpoint/skyray-v020-aba902b`. Start with [Sunward](IMPLEMENTATION_STATUS.md#sunward--v0210-local-mac-build) and run `python3 tools/check_sunward.py`. Check the last seconds of ascent, both stage releases and the restored Umbra silhouette. Next, replace the docking cut with a playable alignment and clamp sequence. Test manual trim, braking, abort and off-route recovery on a physical pad.

The previous local player is `Build/Wayfarer 0.20.0/Event Horizon.app`. Recovery branch `checkpoint/glass-coast-v019-e52a44a` preserves the previous release. Read [Skyray status](IMPLEMENTATION_STATUS.md) and [verification](docs/validation/skyray.json). Run `python3 tools/check_skyray.py` and inspect the captured turn, bell, landing and post-load shots before changing controls.

Use a physical DualSense in the field locker, verify hover and abort a landing. Profile a moving run across the bridge and into the quays on an idle M4. Test upright and prone collision at a roof corner and the moving ferries. Prioritize pedestrian reactions, storefront interiors and hand and shoulder deformation in close-ups.

Open [the current status](IMPLEMENTATION_STATUS.md), [known issues](KNOWN_ISSUES.md) and [M4 timings](PERFORMANCE_BUDGET.md). The untouched base for the visual pass is `checkpoint/lantern-v016-f625724`. Keep the live Orbit game and existing save slots.

1. Walk from Daybreak to Line 03 after each Umbra outcome, outside the cargo and console stages. Verify Daya’s response, cast the corresponding lens and confirm all saved station mounts independently after a cold restart.
2. Profile that moving route with only one game running. Include the tram window, disembark and a turn back toward the sea. Capture CPU and GPU timelines around the slowest frames. Inspect shoreline continuity, shadow cost and facial LOD changes before increasing crowd density.
3. Replace the shared close-up heads with distinct commissioned sculpts and corrective expressions. Record a matched handover and check both palm and fingertip contact frame by frame. Keep camera cancellation and the accessible low-motion path.
4. Keep the locked comparison views in `GlassCapture`. A prior shader passed the route but overexposed the visor. The pilot, café and contact frames have a dedicated check in `tools/compare_needle_strait.py`.

Allow enough free space before running the planetary movie harness. The 1080p movie exhausted the remaining local disk during the last session. Use the stills pass separately and check free space before committing to a full movie. Keep the campaign captures and signed local build.
