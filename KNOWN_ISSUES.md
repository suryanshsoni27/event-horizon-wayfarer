# Known issues and scope

- The three road cars, postal float and two quay work vehicles follow assigned routes. They have no boarding or ownership interaction. Passenger seats remain unoccupied. The automated service pods use opaque sensor glazing.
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
