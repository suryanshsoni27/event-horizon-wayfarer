# Architecture

## Momentum · v0.33

`RiftArts` buffers a single input. `TidalChain` stores a target and tangent and resolves contact after movement and `TidalPose` arm IK. The final impulse enters the existing native step. `SkidContact` tests the resulting segment against intact formations. `HuntRead` tracks per-actor displacement on missed attacks. `HuntStrike` owns the immutable warning geometry and contact clock. `PredatorContact` takes three rigid support vertices per foot from WFS and adjusts ankle pitch against the rendered triangle mesh. No save schema, package or native ABI changes.

## Wild Canopy · v0.32

`RiftBasin` owns the local light, depth-based mist pass and static vegetation sectors. The basin projects the generated tree crowns onto a 512² map along its sun direction. Leaves, stone, soil and the mist pass share that map. Only the forest uses the extra pass, beginning at display preset 2. The previous light orientation, color and shadow distance are restored on basin disposal. Vegetation uses a private random stream for new details. Ground contact uses the surface triangle cache.

`PredatorSkin` now uses WFF1 for all animal faces. Pack faces have four parts. Boss packs include four more for their flying forms. Both use Blender shape keys and per-actor animation weights. [Art pipeline](tools/predators/README.md) · [In-game comparison](docs/WILD_CANOPY.md). No save format change.

## Full body rigs · v0.31

[Blender body sources](ArtSource/Predators/Bodies) contain two skin tiers and one action per form. [The exporter](tools/predators/README.md#blender-body-sculpts) packs rest landmarks, weights and five animation channels into WFS2. The runtime accepts the previous WFS1 format. Cached body meshes retain the existing resource paths and GUIDs.

`CreatureArt` reads the sockets, `PredatorGait` maintains stance and `PredatorPerformance` follows combat timing. `PredatorWeights.hlsl` blends the 22, 30 or 38 joints in the same pose for lighting, depth and shadows. Heads and flight membranes retain their existing animation paths. No scene, save schema or native physics migration is required.

## Creature portraits and breakable scenery · v0.30

The [Blender pipeline](tools/predators/README.md#blender-portraits-and-breakable-props) evaluates six heads and jaws at two detail levels. `PredatorSkin` selects the WFF1 pair for the requested form. `CreatureArt` attaches it to the existing cervical pivot and mandible. `PredatorPortrait` drives the shared material with per-actor values. Color, depth and shadow passes use the same shape keys.

`BasinFracture` loads the WFO1 kit for the region, stamps the sections into its existing mesh and keeps the original fracture anchors. `BasinCurrent` reads the strike clock and mouth pose. A dedicated random stream seeds one immutable mesh for ambient particles and the intake. Both paths are visual and add no persistent state.

## Creature motion · v0.29

The shared WFB2 sculpts supply head, wing, armor and tail geometry. The offline WFS1 bake assembles a connected torso and limbs plus rigid plates. The player decodes and caches each form on first use. `PredatorRig.cs` feeds up to 33 rib-relative dual quaternions and per-limb loads to `PredatorWeights.hlsl`. All three render passes share the pose. `PredatorGait.cs` updates contact, toe rotation, lift, shoulder travel and recovery around the existing analytical IK. Save data does not depend on the renderer.

The enclosed arena suspends its planet's visible terrain patches. `EndRiftArt` restores the patches and the original far plane. `RiftBasin` samples a floor height grid once. Each frame of active debris needs two vectors per piece for the shader. The fragment mesh and its normals stay immutable.

## Aftershock · v0.28

`HuntStrike` snapshots a planet-local area when a predator commits. Warnings, posing, the camera and damage sample its clock. A resolved strike deals at most one primary hit. `TitanPowers` owns the delayed wave and its own hit limit. A stagger cancels a pending cast. Reload recreates the visual rig and starts with no pending cast. The existing native integrator still moves ground predators.

`HuntMotion` maps each renderer to the joint it follows. The shared skin shader uses the same deformation in color, depth and shadow passes. `HuntSound` caches generated noise effects for each species and cue. `RiftBasin` owns a dynamic fracture mesh, a local scar mask, a camera clearance query and one pooled sediment draw. All are discarded on departure. No scene replacement or save schema change.

## Six hunts

Giants keep their species ID, save data and joint hierarchy. In each giant mesh pack, parts 0/8/4 belong to the ground torso, skull and jaw. Parts 13/14/15 hold the airborne equivalents. Adding 16 selects distant geometry. `lineages.py` warps both halves of the mouth around the same pivot. `BillReach` feeds the dive endpoint, arena clearance and close-range allowance.

`RiftBasin` builds the hunt scenery at the existing landing site. `BasinForest` fills the temperate perimeter. `BasinImpacts` uses the same event positions as `TrialHazards` and `TitanPowers`, with a pool of 16 renderers sharing one regional mesh. They cannot inflict damage. Near-camera effects shrink vertically to keep the pilot in view. The underlying terrain, native physics solver and campaign routes remain in place.

## Titan encounters

`HuntSize` drives the rig, thorax, contact height, targeting, approach clearance and reach. Native movement stays on the original planetary surface. `SurfaceArt` converts velocity into stride phase. `DragonFlight` controls approach arcs and `DragonRig` poses the wings, neck and tail. `TitanFootfalls` shares one 112-particle pool per expedition.

`TitanPowers` stores up to eight planet-relative points per active boss. Both the warning and the damage test use the same points. A stagger cancels the remaining strikes. Detach clears the pattern and loading never restores pending hits. The effect does not write to a campaign slot.

## Stellar commissioning

`DysonProject.cs` owns payment gates, stored links and the transient tracking simulation. Zero pending links preserves older paid construction. The console updates while the command screen pauses the economy. `StellarScaleView` uses the existing isolated preview camera. The orbital swarm reuses batched panel meshes across twelve longitudes.

## Prediction in flight and on foot

The [native simulator](native/blackhole.cpp) produces the training data. [Free-flight regression](tools/train.py) supplies acceleration to the space planner outside atmospheres. The planner scores 15 constant-thrust trajectories over 32 steps of 75 ms. A [logistic danger estimate](tools/train_defense.py) updates after observed encounters. The playback comparison removes only that cost term from the second rollout. The controller, world, initial state and decision interval are shared.

In Rift Trials and Dragon Realms, `RiftAnticipation` observes movement after charging begins. Each non-humanoid foe keeps two transient estimates of release time, split by lateral direction. Two consistent samples can trigger a sidestep up to 0.36–0.64 seconds before the predicted release, depending on body size. The ray misses only if the timing matches and the creature actually clears its previous aim line. A late release reacquires the target. Existing behaviors still control ordinary attacks. No save schema or trained resources changed.

## Wildlife and Dragon Realms

[The sculpt pipeline](tools/predators/README.md) bakes original WFB2 meshes into Resources. PredatorSkin caches shared articulated parts, swaps detail using size, field of view and distance with hysteresis, and deforms the cheek lining and wings consistently for light, depth and shadow. No scene or prefab migration is required. The existing bootstrap builds these rigs.

DragonAtlas determines which planetary roles fly. DragonFlight and NestSentries advance those actors in the surface step using planet-local coordinates and terrain clearance. A load preserves health and location, then resets the attack warning. The rig, flight phase and pending strike are transient. The challenge reuses Trial input and isolated world setup. Only the best cleared depth persists in PlayerPrefs.

## Planet hunts and the orbital front

`RiftTrials` enters through the existing home menu and runs a temporary campaign using shared field arrivals, foot physics, player animation, ecosystem foes, fleet units and victory checks. `SaveCampaign` excludes the trial and the title action starts with saving disabled. Victory advances the run, loss permits a retry, and exiting discards the temporary world. `RiftArts` resolves the seven inputs. `RiftHazards` locks each hazard to announced positions and uses those positions again for impact.

`RiftFauna` builds cached parts on the existing articulated creature rig. `RiftThreats` implements field windups, interrupts and lunges. `RiftBasin` samples the same ground elevations as the pilot. `RiftEffects` batches short-lived filament and impact geometry with a fixed capacity and shifts its active paths during origin changes. `FieldAtlas` and `RiftChecks` are opt-in Mac player capture and verification paths.

## Sunward

The Orbit bootstrap still owns the only playable world. The Sunward home action calls `StageBridge(true)`. `SunwardRun` records four chapters as ten flight states in an optional part of the existing checkpoint. `SunwardGame` directs the existing suit, native 100 Hz ship step, origin shifts, sectors and survey. It owns flight controls only between boarding Petrel and replay. `SunwardOrbit` constrains tether motion in the relay frame, poses the pilot and composes the chase and telescope views.

`SunwardWorld` owns the launch platforms, `SunwardPlane` meshes, rocket, relay, instrument and cable. It positions them relative to live anchors after shifts. The original Aurora booster animation, Spindle gates, lens integration and survey conditions remain shared. `SunwardSound` caches mechanical effects on the existing pooled mixer.

A checkpoint restore can set the cell origin without shifting already loaded systems. `StreamExpanse` now derives each resident hole from its catalog entry and the current cell before updating the native field. This keeps gravity, the ray material and the far proxy aligned when reloading mid-flight.

## Skyray and Kestrel Sound

The Orbit bootstrap builds equipment in the neutral pose before creating the existing humanoid graph. `PlayerWardrobe`, `SkyrayShell` and `SkyrayTailoring` attach to the player only. Outfit zero preserves Tide Service on older records. `PersonalFlight` drives the same native surface state and uses gravity, density, curvature and deck grade to compute thrust. The flight pose is constrained after animation evaluation. `SkyrayWake` uses a fixed history rebased with the player.

`SuitGame` and `SuitHUD` handle grounded fitting, controls and preview. Only the dedicated entry uses `wayfarer-skyray-v1.json`. `BellLine` measures movement in the planetary frame and tests the aperture plane at the bell. `SkyraySound`, `QuayFrontage` and `CalderExchange` add the blocks. `SkyrayQuay`, `SkyrayHarbour` and `SkyrayTransit` animate their occupants and traffic. `SkylineContact` spatially indexes the structures. `SoundReflections` projects their heights into a 512 × 512 R8 texture for the coastal shader. Low quality skips the water ray steps. No pipeline, scene GUID or native ABI migration.

## Glass Coast and Echo Point

The existing Orbit scene loads the new systems at runtime. `GlassCoast` owns chart coordinates, cubic road spans, a cell index and shortest-path distances. `CoastViaduct` samples native-matched heights on the spherical planet and grades deck sections from both ends. `RoverGame`, wheel sampling, skid marks, traffic and the map share these positions. The motion integrator remains native. `CoastLandmarks`, `CoastExchanges` and `CoastTraffic` own the structures, worker pool and lane traffic.

`GlassDrive` uses the existing checkpoint envelope and a separate `wayfarer-glass-coast-v1.json` for its home-menu entry. The optional CoastLog in VoyagerState stores the vehicle, discoveries, freight and payout. `GlassObservatory` parks the car, repositions the active camera and restores its previous view. `Sidereal.hlsl` projects a periodic field from `tools/build_sidereal_flow.py` in angular or planet coordinates. Both texture axes must repeat. Orbital height compression applies only to rendering. Nivalis owns a tilted annulus. The Schwarzschild integrator still determines the lensed background direction, depth and disk crossings.

## Meridian 06

The Orbit bootstrap still assembles vehicles at runtime. The lander, First Light and Coast Cup resolve the player body through `RoverVehicleArt`. `RoverFieldCoach`, `RoverMeridian`, `RoverFieldWheel` and `RoverCabin` build the shell, openings, running gear and four seats in metres. The vehicle library owns shared meshes and materials. `RoverView` keeps steering and spin on separate pivots, feeds the instruments with a material property block and checks wheel travel against the active road sampler before falling back to planetary terrain. Steering limits, controller bindings, native physics and saves retain their existing contracts.

`DawnportFleet` builds four traffic bodies. `DawnportBodywork` cuts the two wheel openings into each side. `DawnportCanopy` builds glass, seats, trim and lamps. Wheel rotation follows route distance and chassis lean follows the change of heading. The quay carriers use their existing crossing controller and cargo references. Both fleets dispose of their generated assets with the district.

`MotorPanels` supplies the shared pressed panels, finish tags and decals. Run `python3 tools/build_motor_print.py` to regenerate the atlas with the repository’s Barlow font. `MotorFootprint` projects occlusion onto the opaque depth buffer enabled by OrbitPipeline. Its volume only bounds the shader. The effect has no collider or simulation authority.

## Needle Strait

The existing Orbit scene still creates the game. The district and its characters are runtime meshes and rigs. There are no additional showcase scenes or prefab copies. The C++ simulation, world coordinates and URP version are unchanged.

- `FirstLightQuayBalcony` drives the swept door bounds and visible glass from one actuator. `Residence`, `Facade`, `Roastery`, `Backbar` and `Landings` build the room, shop and pier kits. `Strait` and `Traffic` build the distant banks and animate reused aircraft and train meshes.
- `GlassworksGame` and the quay’s `Line`, `LineCoach`, `Viaduct`, `Glassworks`, `GlassLab` and `GlassSeal` partials run Line 03 on the existing rotating quay. `FirstLightVoyage` tracks the riding leg, coach time, workbench and three lens bits. `FirstLightCampaign` adds the apartment storm toggle and fade. Older slots start off the line in clear weather. Trip recovery leaves the main mission intact.
- `PlanetWater` refines a six-by-six group of cells in the home planet’s north face. Its boundary uses the neighbouring chords. A conservative horizon test restricts the ocean index range near the north pole. The remaining faces return for orbit. `CoastalWater` evaluates three wave scales, existing wind, ferry displacement and shore foam. Water displacement is visual. Roof volumes mask nearby rain. Wet street, visor and sea reflections use analytic approximations.
- `DawnportExpression`, the `Harbour` mesh builders, `DawnportPeople` and the hair shader reuse the humanoid skeletons. `LanternDialogue` samples four channels at 50 Hz, fitted offline from captions, pronunciation estimates and existing recordings. The dialogue clock also drives Oran’s shared load. The same cell follows the clerk, then both pairs of hands, then the pilot. Input can break the shot. Normal carry and campaign state still support immediate departure.
- `PelagosSurveyOptics` and `FirstLightVesselDorsal` extend the shared equipment and hull meshes. `Accretion.hlsl` changes radiation along the existing numerical paths without changing flight forces.
- `GlassCapture` writes real player frames plus camera marks and timing counters. `NeedleChecks`, `GlassworksChecks` and `LanternChecks` exercise the new routes. The suite runs only under explicit diagnostic arguments.

Unity 6000.6.10f1 uses URP 17.6 on Metal with a single bootstrap scene, `Orbit.unity`. The existing Orbit URP asset, custom shaders, stellar numerical ray renderer and Input System serve the shipping Apple Silicon player. An HDRP conversion would require equivalent render passes and new material imports across the existing game. The current slice keeps those working systems and its before-and-after performance baseline.

| System | Owner and integration |
|---|---|
| Universe and physics | Expanse catalogue, planet seeds, double-precision catalogue coordinates, native C++ gravity/contact integration and local floating origin. Port geometry follows the planet. |
| Story | `FirstLightVoyage` and the route ScriptableObject hold progress and engineering parameters. `FirstLightGame` handles interior navigation and handoffs. `FirstLightFlight` applies control forces through the existing native solver. |
| Waterfront | `FirstLightQuay*` batches room, moving lift, café, promenade, harbor road and props into material families. Shared samplers supply floor height, camera sweeps and rover chassis support. |
| Population | `Dawnport` owns the ordinary crowd and freight loop. `FirstLightCivic*` uses part of the established quality-dependent visualization budget for scheduled residents, queued customers and signalled service traffic. |
| Cutter and relay | `FirstLightVessel*` supplies the walkable deck, crew, ship, corridor, moonlet and transfer point. Feet are saved in the local deck frame. The relay is positioned relative to Pelagos across origin shifts. |
| Rendering and audio | Saltglass materials combine photographic color, roughness and surface detail. The existing coastal weather, water, audio mixer and skinned animation graph share the current scene, camera and accessibility settings. |
| Saves | The optional, versioned First Light record lives inside the existing verified campaign envelope. It stores the local pose, lift travel, storm clock, route gates, crew state and final decision. Legacy slots load with the journey unstarted. |
| Tools | The Wayfarer / First Light Editor menu opens the route asset or a Play Mode location, weather and telemetry panel. Preview slots use Unity's temporary cache. The independent packaged acceptance run uses an isolated evidence directory. |

Most original geometry in this project is created at runtime. The new route uses the shipped scene and controllers directly. The separate First Light assembly contains data and math consumed by both gameplay and Unity Test Framework.

## Tide Service

- The quay shares one local frame for floors, shopfronts, the rover and the camera. Static obstacle bounds are indexed in 12-metre cells. The market, trade quarter, clock and dockyard have separate mesh builders. The moving clock, awnings and workers update independently of the static batches.
- Survey 06 uses the original six-wheel contact and propulsion simulation. Its coach body, cockpit, markings and wheel meshes follow those same contact transforms. The Pelagos suit mounts shared shells on the existing skinned crew rig and releases its shared resources when the last suit is disposed.
- Senn's exchange uses the campaign beat clock. Head, eyes, wrists, apron and recorder follow the actor in the working café. The mechanical switch and hydrophone start at finger contact. A second spatial cue follows the recorder onto the counter. Movement or look input returns to the player camera. Distant off-screen crowd members keep their position and schedule while their skeletal poses update less often.
- The coastal sunrise and water sample the same solar-aligned panorama. The atmosphere uses a bounded surface extinction model near the port and full column integration from orbit. A drainage and rock map derived from the native Pelagos heightfield supplies terrain-scale material variation.
- The furniture, upholstery maps, sky and signage have offline import or generation tools under `tools/`. Prebuilt meshes and textures ship in the player. Asset sources are recorded in [the credits](THIRD_PARTY_ASSETS.txt).

## Lantern Steps

- `FirstLightVoyage` keeps a completed Umbra decision and an independent shore visit in the v1 campaign envelope. Old records default to the first conversation. The console tracks three connections and one dial, saving at transitions. Only the transition from a live circuit to a closed visit pays a reward.
- `LanternStepsGame` and `LanternStepsHUD` share the existing pilot, input, campaign and camera. `FirstLightQuayLantern*` adds the 5.1 m upper terrace in the quay's local frame, using the same floor tests and collision sweeps as the waterfront. `FirstLightQuayAftermath*` switches the props, crews, light circuits and wire reel at the saved phase. The Pelagos archive uses its updated marker to avoid the ramp.
- `LanternResidents` advances a bounded set of named local paths, paired interactions and shelter decisions. It fits at most two new rigs per update after leaving the apartment. `DawnportFooting`, `LanternWorkwear` and `LanternCargo` place feet, gestures and handles against the geometry. Shared skinned meshes carry blink and speech shapes.
- `LanternDialogue` selects a story clip or the resident's indexed section of one of five speech banks. Captions and 50 Hz facial tracks follow the audio playhead. A silent clock keeps the story accessible without sound. Speech ships as game resources and needs no model or network at runtime.
- `LanternOptics` scopes local fill, contrast and conversation focus to the streamed quay. Wet paving uses an approximate projected reflection. URP copies depth after opaque geometry so the atmosphere, rain and water can sample it before transparency finishes, including when Low disables contact occlusion.
- `tools/check_lantern_voice.py` validates assets against the cast. `python3 tools/check_first_light.py --lantern --profile --output <empty-directory>` runs both journeys. Add `--performance` for Low. For footage use `--lantern-film` in place of the profile flags, then `python3 tools/check_lantern_mix.py <capture-directory>` with NumPy, SciPy and SoundFile.
- `python3 tools/check_lantern_legacy.py <completed-v0.15-record.json>` tests the saved outcome on a copy in a fresh evidence directory. The runner checks the original file afterward. Leave the private record and generated slots outside the source snapshot.
- The capture writer retains full audio buffers across frames. At 48 kHz and 24 fps each picture represents 2,000 samples, while Unity delivers blocks of 1,024 or 2,048. Aligning only at cuts and the final picture prevents recurring silence in long spoken lines.
