# Next session

The current local build is Meridian 06 v0.18.0. The pre-vehicle checkpoint is `checkpoint/needle-v017-ddcd259`. Open `archive/Wayfarer-v0.18.0-Motors.html` and repeat `python3 tools/check_motors.py --profile` against the current player.

First follow a full Coast Cup lap in the driver’s seat, then review the outside front wheel at full steering lock and maximum travel. Record a close view of the back of each city vehicle in a turn. Check the cockpit scale on a physical controller and inspect the live brake and reverse lamps. Continue the waterfront and character work below.

Open [the current status](IMPLEMENTATION_STATUS.md), [known issues](KNOWN_ISSUES.md) and [M4 timings](PERFORMANCE_BUDGET.md). The untouched base for the visual pass is `checkpoint/lantern-v016-f625724`. Keep the live Orbit game and existing save slots.

1. Walk from Daybreak to Line 03 after each Umbra outcome, outside the cargo and console stages. Verify Daya’s response, cast the corresponding lens and confirm all saved station mounts independently after a cold restart.
2. Profile that moving route with only one game running. Include the tram window, disembark and a turn back toward the sea. Capture CPU and GPU timelines around the slowest frames. Inspect shoreline continuity, shadow cost and facial LOD changes before increasing crowd density.
3. Replace the shared close-up heads with distinct commissioned sculpts and corrective expressions. Record a matched handover and check both palm and fingertip contact frame by frame. Keep camera cancellation and the accessible low-motion path.
4. Keep the locked comparison views in `GlassCapture`. A prior shader passed the route but overexposed the visor. The pilot, café and contact frames have a dedicated check in `tools/compare_needle_strait.py`.

Allow enough free space before running the planetary movie harness. The 1080p movie exhausted the remaining local disk during the last session. Use the stills pass separately and check free space before committing to a full movie. Keep the campaign captures and signed local build.
