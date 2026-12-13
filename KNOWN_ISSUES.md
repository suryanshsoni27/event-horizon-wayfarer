# Known issues and scope

- The automated route uses a synthetic Unity gamepad. A physical DualSense, a living-room television and a console development kit need separate hardware testing. The downloadable build targets Apple Silicon macOS.
- The macOS player has a verified local ad-hoc signature. It has yet to receive Apple Developer ID signing or notarization, and Gatekeeper may prompt on first launch.
- Spindle Relay supports a flight approach, transfer and a walk around the player's docked cutter. The station's rooms and a descent onto the visible moonlet are future work.
- The interstellar crossing uses a prompted, cancellable transfer between local physics frames. Built-in flight and atmosphere traversal connect the cutter and the relay.
- The walkable city slice reaches from the waterfront to Lantern Steps and its Signal Exchange. The elevated tram is scenery. Most upper homes and shops have exterior detail only. The new residents run authored routines, with dialogue determined by the story. A full city economy, persistent jobs and a rideable transit network remain open.
- Senn, Oran, Nell and 23 locals use synthetic English voices. Some other crew lines remain text only. Gestures, blinks, speech shapes and carried props use the game rigs. Shared faces, occasional boot and sleeve clipping and limited contact at the handoff remain visible.
- The archive on Pelagos moved west to clear the stair entrance. A legacy save beside the old site keeps its saved coordinates and survey progress. Follow the updated marker. A legacy slot parked at that exact spot still needs an in-game test.
- Some ridge silhouettes repeat. Reflections under the lights are approximations. The measured frame-time targets remain open on the shared desktop. See [performance](PERFORMANCE_BUDGET.md) for hardware, coverage and outliers.
- The build succeeds with Unity deprecation warnings. These include the portrait volume refresh flag and older scene-query calls. Review them before upgrading Unity.
