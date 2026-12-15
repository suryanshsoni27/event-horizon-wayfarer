# Known issues and scope

## Momentum · v0.33

Only designated outcrops split on creature contact. Chain attacks use a timed reach and angle check with a hand-to-shell energy effect. Toe fitting uses one ankle pitch, so some individual toes still float on broken ground. Foreground roots can obscure the pilot despite the viewport checks. Forest entry still blocks and Ultra misses some 33 ms frames. The stress route uses simulated time and synthetic input. Physical DualSense testing remains open.

## Wild Canopy · v0.32

The forest still has repeated tree forms and distant cliff silhouettes. The crowns use a soft projected light mask. The ground cover bends and clips away over damage, without physical collisions. Bright sky and foreground vegetation can still obscure a passing wing. The natural motion is procedural and shares the existing jaw hinge. Check individual claw contacts on long, steep traversals. The evidence covers staged Mac runs with simulated gamepad input. Other hardware, sustained sessions and a physical controller remain unverified.

## Creature Atlas · v0.31

Ankle targets and limb lengths pass the short live inspection. Individual toe tips can still intersect steep terrain and overlapping plates can intersect under deep flexion. Similar facial structures remain visible in the smaller packs. Wing tips and other creatures can pass across the inspection frame. The tests cover the scripted sightlines and short dragon openings. Physical controller testing, long mixed fights and sustained GPU timing remain open.

## Primal Visages · v0.30

* The Titan’s shorter central ruff clears the pilot in the tested Twin Fall opening. Extreme jaw poses can still intersect the chest or ground. Side cameras and narrow FOV need more coverage.
* The three arena families reuse a small number of prop silhouettes. Debris does not block navigation. Weather particles and the companion moons are local visual effects.
* The fixed-step footage cannot demonstrate frame pacing. The available Metal counter run has no reliable GPU frame duration. The controller checks use synthetic input.

## Creature motion · v0.29

The poses use anatomical approximations. Extreme twists can pinch the hide, armor can overlap, and some toe tips penetrate sloped ground. The camera can crop wings and horns. The visual test measures motion. Artistic quality still needs human review. Hands-on DualSense play, sustained frame pacing and first-load profiling remain open. The new rig decodes compressed geometry synchronously on first use. Debris stays cosmetic and resets with its arena.

## Aftershock · v0.28

Joint-driven bulging and recoil only approximate tissue. Shoulder seams, sliding claws and overlapping wing membranes can still appear on extreme poses. Distant outcrops can look detached from the ridge. Huge horns can cross the HUD. Arena debris bounces against sampled terrain only. The pilot can cross rubble, scars reset on retry and free-roam terrain has no persistent fracture state. A passing daylight occlusion test cannot rule out every camera obstruction. Physical controller play and idle-machine frame pacing remain unverified.

## Six Hunts

The two forms of each family still share some limbs and procedural posing. Claws can slide on abrupt turns and intersect sloped terrain. Wings and large horns can leave the frame or cross the HUD. The new eruption meshes track each strike visually and subside without leaving physical obstacles. Some shots still show repeated foliage, angular ridgelines or overlapping creatures. Frame times on an idle Mac and a physical gamepad remain unverified.

## Titans

At close range horns or wing tips can extend past the frame and health bars can overlap the crown. Feet can slide on abrupt turns or reach their IK limit on steep slopes. Large silhouettes still share simplified body hit regions. Wild bosses are smaller than arena bosses. Controller checks use virtual input.

## Stellar project

The scale plates and stellar shell preserve specific ratios. Travel remains compressed. The capture uses virtual controls and a staged final-sector economy. A full manual campaign and hardware DualSense balance test are outstanding. The command desk silences game audio during the alignment.

## Scope of adaptation

The creature estimate lasts one encounter and covers charged Aurora Ray attempts in trials and realms. Sunbreaker's five scripted attempts and Orion's one approach establish specific behaviors. They do not estimate dodge rates across levels. The [risk test](docs/validation/defense-learning-checks.json) shows a small increase in error on shifted data after online updates. Live updates can help or hurt.

## Dragon Realms

The 30 nest worlds use three visual families. Fliers follow authored motion and terrain clearance. Wing tips can overlap other creatures or scenery, especially during recovery. Leaving the challenge ends the run. A campaign load restarts the approach of a saved dragon. Controller tests use synthetic input. Ultra missed its frame budget in the [loaded-machine comparison](PERFORMANCE_BUDGET.md#dragon-realms--apple-m4).

The general Voyager checks reproduce the pre-existing flagship hit-area failure in both v0.22.0 and v0.23.0. The separate Rift controller run clears the orbital fight and checks that the target panel repaints without exceptions.

## Rift Trials

The hunt basins are localized to the three arenas. The wider atlas still uses the established three biome families and repeats landmark forms. Its six-second stops are a survey of the named worlds. Giant animation uses procedural joints and planted limbs, with some possible contact overlap on steep terrain. Individual horns and vanes have no independent damage volumes. Petrel uses assisted target tracking. The arcade run has retries and no mid-run save. A real DualSense, console build and idle-machine frame pacing remain unverified.

## Sunward

The jet and rocket fly assisted corridors. Trim and throttle work inside the route. At Breakwater a docking cut attaches the jet to the stack. Umbra uses an orbital transfer after the pilot returns with the clock. The spacewalk stays within 16 metres of Petrel. The service deck supports boarding from the air. It has no walkable ship interior. The clock recovery uses a posed reach, and Senn’s final transmission is text.

The bridge guide is intended for the starting corridor. If exploring beyond it, clear the roofs before re-engaging guidance. Physical controller handling and uncapped performance on an idle Mac still need verification.

## Skyray

- The new city detail is concentrated in Kestrel Sound on Pelagos. Pedestrians follow local circuits and nearby pilots see a bounded cast. Shops have modeled fronts. They do not have walkable shop interiors or full daily schedules.
- Tower contact uses tiered bounds. Narrow trims, cables, lamps, air traffic and moving decks lack complete physical contact. The water interlock keeps the pilot airborne and the ferries deflect the pilot. The water reflection traces static building heights and omits moving craft.
- The three outfits reuse one humanoid. Some joint intersections remain possible in extreme poses. The powered kit is for traversal. Story interiors and the staged First Light walk keep flight disabled.
- Input tests use a software gamepad. Physical DualSense, headset input and low-end hardware remain unverified. The local Mac app is ad-hoc signed.

- The road expansion is on Pelagos. The 14.55 km figure is the sum of unique centreline distances in the chart. Driving between apron markers covered 13.94 km over 20 separately staged runs. Freestanding buildings repeat modules and most are scenery. The freight transfer uses a stop interaction. Six animated workers serve the closest gallery. The other locations do not each run a full population simulation.
- The three playable road cars share the native rover controller with different speeds, acceleration and wheel geometry. They use exterior, roof and nose views. The Meridian retains its detailed driver cabin. The postal float and quay vehicles remain automated. The following assist cannot prevent every collision or traffic overlap.
- Nivalis’s ice bands are optical. Cloud layers, city lights and spiral dust are shader approximations. The parked telescope suspends the driving simulation. Frame-time spikes still need work.
- The Mac app uses a local ad hoc signature. Use a temporary QA output folder when starting via Launch Services. A run writing a backup link in Desktop stalled. The same test passed with system temporary storage. Ordinary play uses Unity’s application data folder.
- The rover’s corner trim, glass highlights and tire contact darkening remain approximations. The shadow uses the scene depth buffer. The cockpit steering lines show steering input and do not predict obstacles. At rally speed the existing tire spray can break into visible dots. Extreme compression, fast tight turns and distant reflections need additional motion review.
- The short stationary vehicle samples do not establish sustained performance across an entire lap. No physical gamepad was used in the Meridian automated checks.

- The shore beyond the tram still shows a sharp transition. Distant offices are exterior geometry. The elevated wheel is a visible landmark. It has no docking interior.
- The hero faces share base anatomy. Close-ups reveal collar and sleeve intersections, stylized hair, variable gaze and occasional exaggerated leans. The two-hand test samples palm targets during the transfer. It cannot establish collision-free fingers on every frame.
- Rain exclusion uses bounded canopies. Waves, street and visor reflections approximate nearby lights, with no full scene reflection or hydrodynamic boat solver. The weather switch is available at home. The flight forecast takes over outside the apartment.
- Long traversal, sunlight transitions, off-axis tram views and large crowds need additional frame-time traces. The two return missions are tested. Casting both later lens variants still needs its own end-to-end playthrough.

- The automated route uses a synthetic Unity gamepad. A physical DualSense, a living-room television and a console development kit need separate hardware testing. The downloadable build targets Apple Silicon macOS.
- The macOS player has a verified local ad-hoc signature. It has yet to receive Apple Developer ID signing or notarization, and Gatekeeper may prompt on first launch.
- Spindle Relay supports a flight approach, transfer and a walk around the player's docked cutter. The station's rooms and a descent onto the visible moonlet are future work.
- The interstellar crossing uses a prompted, cancellable transfer between local physics frames. Built-in flight and atmosphere traversal connect the cutter and the relay.
- The playable route covers the waterfront, Lantern Steps, the Signal Exchange and the Line 03 trip to Daybreak Glass. Most upper homes and shops have exterior detail only. The new residents run authored routines, with dialogue determined by the story. A full city economy, persistent jobs and a connected transit network remain open.
- Senn, Oran, Nell and 23 locals use synthetic English voices. Some other crew lines remain text only. Gestures, blinks, speech shapes and carried props use the game rigs. Shared faces, occasional boot and sleeve clipping and limited contact at the handoff remain visible.
- The archive on Pelagos moved west to clear the stair entrance. A legacy save beside the old site keeps its saved coordinates and survey progress. Follow the updated marker. A legacy slot parked at that exact spot still needs an in-game test.
- Some ridge silhouettes repeat. Reflections under the lights are approximations. The measured frame-time targets remain open on the shared desktop. See [performance](PERFORMANCE_BUDGET.md) for hardware, coverage and outliers.
- The build succeeds with Unity deprecation warnings. These include the portrait volume refresh flag and older scene-query calls. Review them before upgrading Unity.
