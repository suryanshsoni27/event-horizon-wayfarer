# Development roadmap

## Momentum · v0.33

The next experiment is to split forest entry into measured mesh generation, resource loading and first-frame work. Then reuse immutable data while keeping scars, vegetation movement and attack state isolated between retries. Verify on the same Mac with both a cold start and a retry.

## Wild Canopy · v0.32

The first forest arena, six small creature faces, three regional ground treatments and hunt instruments are integrated. Next, profile encounter entry and sustained combat. Separate the forest into reusable terrain patches and author a recognizable setting outside the circular arena. Record a player-controlled approach and exit as part of the next acceptance run.

## Creature Atlas · v0.31

Twelve legged forms now run from Blender sources. Next, record prolonged mixed encounters across slopes. Use those recordings to correct claw penetration at the individual toe tips and test leg silhouettes at the LOD switch. Then give the smaller packs a dedicated facial and asymmetry pass.

## After Primal Visages

1. Record the playable chase camera from both sides of Twin Fall and the interrupted dive. Measure occlusion at the narrowest supported FOV.
2. Replace the most conspicuous shared shoulder, paw and chest shapes with creature-specific sculpts. Test silhouette and contact in mixed fights.
3. Profile a long encounter on Metal with GPU timing available. Budget the wing, translucent effects and nearby fur against the slowest frame intervals.

## After v0.29

1. Run an extended controller session on the seventh roost and two later mixed packs. Review slope contact, occlusion, lock switching and long stalls.
2. Author asymmetric shoulder and membrane correctives at the limits of each species' range. Check close-up silhouette and jaw contact through a stagger.
3. Profile first-use decompression and skin upload separately from sustained combat. Budget preloading against memory on the M4.

## Next combat milestone

1. Replace the segmented shoulder and wrist transitions on Glacier Titan with a continuous skinned forequarter and two corrective poses. Recheck Twin Fall from front, flank and below.
2. Keep a physical DualSense run through the full ice encounter and a grounded dragon interrupt. Measure frame pacing on an idle M4 during both.
3. Extend breakable habitat assets into selected expedition sites after defining how damage should persist between landings.

## After Six Hunts

Record the seventh hunt on an idle machine with a physical controller. Inspect contact through a turn, cross-target camera recovery and the upstroke near a cliff. Prioritize gait-specific forelimb rigs, acoustic signatures and individual hit reactions before adding more regional variants.

## After Titans

Play a late hunt on a physical controller. Check lock changes when a second monster crosses in front of a giant, then tune foot planting and camera clearance on steep ground. Capture frame timings on the busiest overlapping attacks.

## After the last meridian

Measure completion rates on a physical controller, specifically when the last four sectors change the target path. Profile the full swarm on approach.

## After the timing test

Check evasion along arena edges and on steep ground with a physical controller. Compare hit and dodge rates for each creature family in ordinary fights before extending the learner to other moves.

## After Dragon Realms

First profile the new close views on an idle M4 and bring down long frames. Then test a physical DualSense through a late, crowded hunt. Add distinct nesting landmarks and attack patterns for later circuits. Review wing intersections near steep ridges and crowding during recovery.

| Priority | Playable milestone | Acceptance condition |
|---|---|---|
| Local v0.22 | Rift Trials and field atlas | Three two-wave hunts, an orbital finale, loss and retry, four planet volumes and one battle film |
| Next | Creature motion and contact | Review planted feet, shoulder reach and attack clearance on slopes. Profile the largest joint rigs and dense pulse geometry. |
| Local v0.21 | Sunward | Launch Petrel with Aurora, retrieve the clock on a tether, survey Umbra after restoring from orbit and replay independently |
| Next | Approach and docking | Give the pilot an optional manual approach, moving clamps and an abort path. Verify cockpit sightlines, manual landing and save recovery on DualSense. |
| Local v0.20 | Field locker and Bell Line | Change clothes, cross the bell, land on the quay and recover the saved time and outfit |
| Next | Moving flight and interaction polish | Profile an uninterrupted flight, validate on DualSense, test the edges of tower and deck bounds, then verify people react to landings |
| Earlier v0.19 | Glass Coast and Echo Point | Complete a bridge delivery, switch cars, use all five live views and reload independently. |
| Next | Distinct inland destinations | Give Solstice and White Salt walkable interiors and different jobs. Test street-to-building contact and frame time at speed. |
| Shipped | First Light on Pelagos | The packaged game completes both endings from the apartment via the lift, café, rover, cutter, relay and Umbra. A saved lift resumes in motion. Measurements and captures are linked from the implementation status. |
| Shipped | Tide Service waterfront | Play the face-to-face handoff, visit the market and drive the rebuilt Survey 06 through the port. Compare the published frames on both releases. |
| Shipped | Lantern Steps | Return on both decisions, carry the cell or reel, restore the clinic or receiver, talk to Senn, and reload to hear the local response. |
| Local build | Meridian 06 | Inspect six Dawnport traffic models, enter the 6×6, confirm all six tire contacts, drive from the cockpit and stop at the cutter. |
| Previous build | Needle Strait | Ride from Lantern Steps to the glassworks, cold-load the car, cast a lens, see it on the return platform and rejoin the rover mission. |
| 1 | Movement and frame pacing | Follow a speaker from the tram stop to the exchange through a moving crowd. Measure skeletal updates, material passes and frame-time outliers during the walk. Verify the route on a physical DualSense. |
| 2 | Life off shift | Verify both post-Umbra glass variants. Give Daya an end-of-shift routine and a second encounter. Replace the shared head and refine the complete exchange with actor reference. |
| 3 | Regional travel | Extend station boarding, additional interiors, a landable moon and companion routines. Test re-entry, docking, save/load and camera collision in each reference frame. |
| 4 | Expansion | Introduce a second flagship world and faction economy after the first district sustains the target hardware budget. Expand the galaxy maps, district streaming and simulation levels around verified play loops. |

An additional rendering pipeline, ECS population or large-scale addressable content streaming needs a measured bottleneck and a demonstrable improvement on the supported machine.
