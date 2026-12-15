# Performance budget

## Momentum · v0.33

Apple M4, windowed 1920 × 1080, Metal, Ultra, full render scale, uncapped. Each build ran the same three scripted dragon openings twice. Five other historical game instances were suspended only during sampling and resumed after each run. Each pair shows run 1 and run 2. Samples are end-of-frame wall intervals after 1.5 seconds of warmup. Bursty submission makes these intervals different from displayed frame cadence. The separate 24 Hz video capture is excluded.

| Encounter | Build | Median ms | P95 ms | P99 ms | 1% low FPS |
| --- | --- | ---: | ---: | ---: | ---: |
| Briarwing | 0.32 | 1.10 / 1.06 | 39.20 / 39.15 | 45.24 / 44.04 | 20.53 / 21.68 |
| Briarwing | 0.33 | 1.06 / 1.05 | 38.77 / 39.08 | 46.17 / 46.22 | 21.04 / 21.27 |
| Caldera Rex | 0.32 | 3.09 / 2.09 | 36.56 / 40.57 | 44.81 / 47.84 | 20.48 / 20.37 |
| Caldera Rex | 0.33 | 1.25 / 3.16 | 40.76 / 35.26 | 43.91 / 45.31 | 21.23 / 20.63 |
| Veilfrost | 0.32 | 2.40 / 1.61 | 30.01 / 32.75 | 38.88 / 36.58 | 24.90 / 24.44 |
| Veilfrost | 0.33 | 2.48 / 1.19 | 29.40 / 32.85 | 38.87 / 39.59 | 24.48 / 24.43 |

[v0.32 run 1](docs/validation/momentum/prior-1.csv) · [v0.32 run 2](docs/validation/momentum/prior-2.csv) · [v0.33 run 1](docs/validation/momentum/current-1.csv) · [v0.33 run 2](docs/validation/momentum/current-2.csv) · [Checks and counters](docs/validation/momentum/report.json)

An additional v0.33 run sampled CPU timing and render counters. Averages use only frames with a reported value. The GPU and per-frame allocation counters returned no samples. The ten-minute accelerated route measures correctness. Sustained display cadence needs a real-time trace.

| Encounter | Mean CPU ms | Draw calls | SetPass | Triangles |
| --- | ---: | ---: | ---: | ---: |
| Briarwing | 9.68 | 244 | 114 | 3,654,595 |
| Caldera Rex | 9.44 | 269 | 125 | 1,750,092 |
| Veilfrost | 7.38 | 243 | 120 | 1,558,311 |

The following durations use the wall clock around StartTrial and the end of its first frame. The first forest visit in each player includes initialization shared with later visits. These values exclude application startup.

| Encounter | Setup ms | Through first frame ms |
| --- | ---: | ---: |
| Briarwing | 469.89 / 464.74 | 521.63 / 509.62 |
| Caldera Rex | 198.17 / 197.88 | 232.83 / 232.44 |
| Veilfrost | 279.44 / 288.18 | 312.95 / 321.19 |

The previous player did not record entry timing. The first forest visit remains the slowest setup in these short runs.

## Wild Canopy · v0.32

Apple M4, windowed 1920 × 1080, Metal, Ultra, full render scale, uncapped. Each build ran the same three scripted dragon openings twice. Five other historical game instances were suspended only during sampling and resumed after each run. Each pair shows run 1 and run 2. Samples are end-of-frame wall intervals after 1.5 seconds of warmup. Bursty submission makes these intervals different from displayed frame cadence. The separate 24 Hz video capture is excluded.

| Encounter | Build | Median ms | P95 ms | P99 ms | 1% low FPS |
| --- | --- | ---: | ---: | ---: | ---: |
| Briarwing | 0.31 | 1.09 / 1.03 | 32.35 / 32.06 | 39.64 / 39.95 | 25.00 / 24.27 |
| Briarwing | 0.32 | 1.10 / 1.06 | 39.20 / 39.15 | 45.24 / 44.04 | 20.53 / 21.68 |
| Caldera Rex | 0.31 | 1.30 / 2.78 | 39.94 / 37.79 | 45.37 / 47.35 | 21.28 / 20.58 |
| Caldera Rex | 0.32 | 3.09 / 2.09 | 36.56 / 40.57 | 44.81 / 47.84 | 20.48 / 20.37 |
| Veilfrost | 0.31 | 2.38 / 1.22 | 27.17 / 32.04 | 36.50 / 37.97 | 25.93 / 25.29 |
| Veilfrost | 0.32 | 2.40 / 1.61 | 30.01 / 32.75 | 38.88 / 36.58 | 24.90 / 24.44 |

[v0.31 run 1](docs/validation/grove/prior-1.csv) · [v0.31 run 2](docs/validation/grove/prior-2.csv) · [v0.32 run 1](docs/validation/grove/current-1.csv) · [v0.32 run 2](docs/validation/grove/current-2.csv) · [Checks and counters](docs/validation/grove/report.json)

An additional v0.32 run sampled CPU timing and render counters. Averages use only frames with a reported value. The GPU and per-frame allocation counters returned no samples. Long fights, loading spikes and sustained frame rates remain unmeasured.

| Encounter | Mean CPU ms | Draw calls | SetPass | Triangles |
| --- | ---: | ---: | ---: | ---: |
| Briarwing | 9.50 | 244 | 114 | 3,660,856 |
| Caldera Rex | 9.38 | 268 | 125 | 1,750,804 |
| Veilfrost | 7.44 | 243 | 121 | 1,559,515 |

The forest has the clearest regression. Briarwing P95 rose from 32.35 / 32.06 ms to 39.20 / 39.15 ms. The new canopy, ground cover, shadow pass and lighting changed together. These measurements cannot isolate their individual costs.

A separate [culling experiment](docs/validation/grove/experimental-sectors.csv) increased the forest from 12 to at most 52 sectors. In one instrumented run, mean triangles fell from 3.66 million to 3.55 million, but draw calls rose from 244 to 272. P95 moved from 39.18 to 39.09 ms. That small difference did not justify the extra draw calls, so the release keeps 12 sectors. Measure the cost of the depth pass and vegetation overdraw separately next.

## Creature Atlas · v0.31

Apple M4, windowed 1920 × 1080, Metal, Ultra, full render scale, uncapped. Each build ran the same three scripted dragon openings twice. Five other historical game instances were suspended only during sampling and resumed after each run. Each pair shows run 1 and run 2. Samples are end-of-frame wall intervals after 1.5 seconds of warmup. Bursty submission makes these intervals different from displayed frame cadence. The separate 24 Hz video capture is excluded.

| Encounter | Build | Median ms | P95 ms | P99 ms | 1% low FPS |
| --- | --- | ---: | ---: | ---: | ---: |
| Briarwing | 0.30 | 0.98 / 1.01 | 33.44 / 32.75 | 39.45 / 40.03 | 24.39 / 24.52 |
| Briarwing | 0.31 | 2.41 / 2.49 | 31.50 / 30.52 | 39.71 / 39.56 | 23.69 / 24.02 |
| Caldera Rex | 0.30 | 3.00 / 3.24 | 34.85 / 34.69 | 46.03 / 44.64 | 20.78 / 20.66 |
| Caldera Rex | 0.31 | 3.05 / 2.89 | 33.70 / 35.76 | 43.14 / 41.83 | 21.39 / 21.97 |
| Veilfrost | 0.30 | 2.42 / 1.99 | 29.64 / 31.08 | 37.82 / 37.47 | 25.73 / 25.13 |
| Veilfrost | 0.31 | 2.41 / 1.55 | 30.30 / 31.36 | 37.07 / 37.74 | 25.92 / 24.46 |

[v0.30 run 1](docs/validation/bodies/prior-1.csv) · [v0.30 run 2](docs/validation/bodies/prior-2.csv) · [v0.31 run 1](docs/validation/bodies/current-1.csv) · [v0.31 run 2](docs/validation/bodies/current-2.csv) · [Checks and counters](docs/validation/bodies/report.json)

An additional v0.31 run sampled CPU timing and render counters. Averages use only frames with a reported value. The GPU and per-frame allocation counters returned no samples. Long fights, loading spikes and sustained frame rates remain unmeasured.

| Encounter | Mean CPU ms | Draw calls | SetPass | Triangles |
| --- | ---: | ---: | ---: | ---: |
| Briarwing | 7.72 | 194 | 85 | 2,501,813 |
| Caldera Rex | 9.00 | 221 | 96 | 1,711,995 |
| Veilfrost | 7.26 | 202 | 93 | 1,500,357 |

## Primal Visages · v0.30

Apple M4, windowed 1920 × 1080, Metal, Ultra, full render scale, uncapped. Each build ran the same three scripted dragon openings twice. Five other historical game instances were suspended only during sampling and resumed after each run. Each pair shows run 1 and run 2. Samples are end-of-frame wall intervals after 1.5 seconds of warmup. Bursty submission makes these intervals different from displayed frame cadence. The separate 24 Hz video capture is excluded.

| Encounter | Build | Median ms | P95 ms | P99 ms | 1% low FPS |
| --- | --- | ---: | ---: | ---: | ---: |
| Briarwing | 0.29 | 1.04 / 1.02 | 32.57 / 32.23 | 39.69 / 38.55 | 24.96 / 25.40 |
| Briarwing | 0.30 | 1.04 / 1.10 | 32.38 / 31.81 | 39.14 / 39.18 | 24.81 / 25.18 |
| Caldera Rex | 0.29 | 1.29 / 2.91 | 39.62 / 34.85 | 44.26 / 42.53 | 21.39 / 22.11 |
| Caldera Rex | 0.30 | 2.84 / 1.28 | 36.43 / 38.85 | 44.12 / 44.90 | 21.12 / 21.18 |
| Veilfrost | 0.29 | 2.36 / 2.28 | 27.54 / 27.62 | 36.95 / 37.19 | 26.03 / 25.40 |
| Veilfrost | 0.30 | 2.31 / 2.30 | 27.99 / 27.58 | 36.52 / 36.09 | 25.54 / 26.12 |

[v0.29 run 1](docs/validation/visages/prior-1.csv) · [v0.29 run 2](docs/validation/visages/prior-2.csv) · [v0.30 run 1](docs/validation/visages/current-1.csv) · [v0.30 run 2](docs/validation/visages/current-2.csv) · [Checks and counters](docs/validation/visages/report.json)

An additional v0.30 run sampled CPU timing and render counters. Averages use only frames with a reported value. The GPU and per-frame allocation counters returned no samples. Long fights, loading spikes and sustained frame rates remain unmeasured.

| Encounter | Mean CPU ms | Draw calls | SetPass | Triangles |
| --- | ---: | ---: | ---: | ---: |
| Briarwing | 7.69 | 194 | 85 | 2,515,743 |
| Caldera Rex | 8.98 | 222 | 96 | 1,753,952 |
| Veilfrost | 7.09 | 202 | 93 | 1,500,772 |

## Creature motion · v0.29

Two passes per build on the same Apple M4, windowed 1920 × 1080 Metal player, Ultra, full scale, uncapped. Five older players were temporarily suspended and resumed for each run. The three openings used the same simulated controller timeline, no recording, and a 1.5 second warmup per encounter. They span flight, first impact, recovery and a short sidestep. The samples are end-of-frame wall intervals. They can arrive in bursts and do not measure display cadence.

| Encounter | Build | Median ms | P95 ms | P99 ms | 1% low FPS |
| --- | --- | ---: | ---: | ---: | ---: |
| Briarwing | 0.28 | 3.22 / 3.27 | 40.10 / 39.46 | 52.59 / 50.49 | 18.76 / 19.32 |
| Briarwing | 0.29 | 2.38 / 2.38 | 30.51 / 31.63 | 37.16 / 38.23 | 25.74 / 24.28 |
| Caldera Rex | 0.28 | 3.43 / 3.50 | 42.42 / 39.60 | 52.83 / 47.75 | 17.71 / 18.84 |
| Caldera Rex | 0.29 | 3.00 / 2.95 | 34.13 / 32.98 | 42.89 / 43.02 | 21.62 / 21.54 |
| Veilfrost | 0.28 | 2.75 / 2.65 | 31.19 / 29.95 | 36.95 / 36.25 | 24.65 / 25.39 |
| Veilfrost | 0.29 | 2.22 / 2.29 | 28.55 / 26.91 | 35.72 / 34.19 | 26.45 / 26.62 |

Each cell lists the first and second run. All six P95 comparisons improved. Caldera Rex still exceeded 33.33 ms at P95 once, and every P99 exceeded that budget. This does not establish sustained 30 or 60 FPS. The fixed 24 Hz videos are separate.

[0.28 run 1](docs/validation/motion/prior-1.csv) · [0.28 run 2](docs/validation/motion/prior-2.csv) · [0.29 run 1](docs/validation/motion/current-1.csv) · [0.29 run 2](docs/validation/motion/current-2.csv) · [Method](tools/predators/README.md)

### Separate v0.29 profiler pass

| Encounter | CPU ms | Draw calls | SetPass calls | Triangles | Shadow casters |
| --- | ---: | ---: | ---: | ---: | ---: |
| Briarwing | 7.73 | 192.8 | 84.1 | 2,283,544 | 77.7 |
| Caldera Rex | 8.96 | 220.0 | 94.8 | 1,543,422 | 93.6 |
| Veilfrost | 6.99 | 200.9 | 90.8 | 1,292,439 | 83.7 |

The table reports per-frame means from a separate pass with counters enabled. GPU duration, GC allocations, batch count and render thread time were unavailable. [Counter totals](docs/validation/motion/report.json) · [Instrumented intervals](docs/validation/motion/instrumented.csv)

The twelve WFS1 resources add 17,767,445 bytes before app packaging. One body renderer replaces the torso plus three pieces per leg. Its new geometry can increase near triangle count. Later impacts reuse the immutable fragment mesh with one rotation and translation per piece. The enclosed arena suspends overlapping planetary detail and restores it on departure.

## Aftershock · v0.28

A separate run on the Apple M4 used the windowed 1920 × 1080 Metal player at Ultra, full render scale, with the frame cap and capture disabled. Five older game instances were still open. Each timed sequence covers the opening flight, strike and recovery with movement after 5.3 simulated seconds. Sampling skips the first 1.5 simulated seconds.

| Dragon | Samples | Median ms | P95 ms | P99 ms | 1% low FPS | Over 33.33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Briarwing | 198 | 2.71 | 241.5 | 285.07 | 3.49 | 80 |
| Caldera Rex | 199 | 3.53 | 252.93 | 291.27 | 3.37 | 79 |
| Veilfrost | 226 | 3.28 | 175.41 | 218.47 | 4.35 | 78 |

Frame pacing failed the 30 FPS budget on this loaded machine. The [raw intervals](docs/validation/aftershock-frames.csv) alternate between very short frames and long stalls. These end-of-frame timestamps cannot establish GPU duration, display cadence or an idle-machine baseline. The 24 Hz recording is separate. The older benchmark used different scenes and cannot support a before/after speed comparison.

The fracture simulation caps lifetime at 3.2 seconds for moving pieces, with 80 structural sections and 96 pooled chips. Sleeping pieces stay in the mesh. One 384 × 384 R8 map tracks damage. Up to 96 sediment patches share one mesh. Profile mesh updates, height queries and overdraw during impacts in an isolated player before increasing those budgets.

## Six Hunts · v0.27

Near ground giants have 153,340–186,808 triangles. Near dragons have 183,944–191,188. Distant equivalents have 60,784–69,968. The three packs total about 27 MB on disk. A species load currently prepares both forms and both detail levels. Measure memory and first-encounter hitches before expanding the pack layout. Capture runs use a fixed 24 Hz clock and provide no real-time FPS comparison.

## Titan encounters · v0.26

Offline mesh checks count 142,684–174,712 triangles per near ground boss and 181,104–187,304 per near dragon. Distant forms use 58,240–68,876. Each echo holds at most eight points and one cast can damage the pilot once. Dust is capped at 112 particles per expedition. The 24 Hz capture clock gives no real-time performance estimate. Profile crowds, overdraw under the wings and foot IK on an idle Mac.

## v0.25 stellar shell

The 21,504 rafts share three procedural meshes per display radius. The recording clock is fixed. No new real-time FPS figures are claimed.

## Prediction capture

The local v0.24.0 recording uses a fixed 24 fps clock for export and a slowed physics replay. It gives no measure of real-time frame rate. Candidate logs, comparison rollouts and frame readback run only during the diagnostic capture.

## Dragon Realms · Apple M4

The [paired staged benchmark](docs/validation/dragon-realms.json) ran each Ultra view for 360 samples after 90 warmup frames at 1920 × 1080, render scale 1.0 and SMAA. Five older players stayed open. GPU timings were unavailable. The v0.23.0 run preceded the orbital HUD correction.

| Creature view | v0.22 mean ms | v0.23 mean ms | v0.23 P95 ms | v0.23 P99 ms |
|---|---:|---:|---:|---:|
| Temperate | 41.71 | 45.37 | 116.09 | 132.54 |
| Arid | 40.70 | 43.57 | 100.35 | 132.98 |
| Frozen | 35.51 | 39.54 | 99.95 | 116.86 |

All three views exceeded the 33.33 ms budget. Close-up cost rose by 2.87–4.03 ms in these runs. Recheck on an idle machine before attributing the difference. Dragon rigs range from 178,476 to 182,728 triangles near the camera and 66,708 to 67,828 at distance. The 24 fps video uses a fixed simulation step.

## Rift Trials · local v0.22.0

The plasma renderer has 128 event slots, a 24,576-vertex ceiling and one dynamic mesh. Low quality reduces ring, spark and coil subdivisions. The recording pass logged a high of 17,900 vertices in that batch. These figures exclude the rest of the scene. Fixed-rate 1280 × 720 captures ran alongside other players and cannot establish live FPS. Profile the terrain warmup and simultaneous enemy pulses without a recorder.

## Sunward · local build

The replay records 1600 × 900 frames using a fixed 1/30 second simulation interval. The verification pass can feed four input steps per display frame. Neither measures live FPS. Several Mac players were running during development. Profile launch, stage release, Spindle and the close lens in an uncapped single player with capture disabled before assigning a frame budget.

## Skyray · Apple M4, Metal, 1600 × 900, quality index 2

[Player timings](docs/validation/skyray.json) cover two stationary hovers, each with 45 warmup frames and 180 timed frames. The capture time override was off. Five earlier player processes remained open. These numbers cannot establish moving-flight performance or a stable frame rate. The frame timing API returned no GPU samples. The 1% low column uses the mean duration of the two slowest frames.

| View | Mean FPS | Median ms | P95 ms | P99 ms | 1% low FPS | Mean draws | Mean triangles |
|---|---|---|---|---|---|---|---|
| skyray-tidegate | 38.57 | 17.11 | 49.83 | 66.70 | 14.99 | 826 | 2.03 M |
| skyray-quay | 34.07 | 17.28 | 66.48 | 83.25 | 12.00 | 542 | 1.36 M |

Repeat the full route while moving on an idle machine before drawing conclusions about individual bottlenecks. The 30 Hz recording uses a fixed simulation step.

## Glass Coast · M4, Metal, 1600 × 900, quality index 2

Five older game processes were open during the [measurement](docs/validation/glass-coast.json). Each stationary view has 180 samples after 45 warmup frames. These numbers describe a loaded Mac. They cannot establish an idle-machine baseline or continuous driving performance.

| View | Mean FPS | Median ms | P95 ms | P99 ms | 1% low FPS |
|---|---:|---:|---:|---:|---:|
| Tidegate | 36.49 | 32.09 | 50.15 | 50.74 | 19.68 |
| Pelagos | 43.20 | 16.76 | 49.76 | 50.19 | 17.12 |
| Umbra | 29.92 | 17.26 | 83.19 | 100.03 | 9.97 |

Tidegate averaged 976 draws and 1.87 million rendered triangles per frame. Only 22 GPU samples were available there and none in the sky views. Recheck on an idle machine before drawing conclusions about GPU cost. Profile distant shadows, city batches, first-load construction and per-ray step cost in motion.

## Meridian 06 · M4 vehicle checks

Apple M4, Metal, Ultra (quality 2), 1920 × 1080, 60 FPS cap. The control is the prior checkout with the capture path added. Both players ran the same scripted route with the other five game processes paused for measurement. Each stop used 45 warm-up frames and one 180-frame sample. The chase and cab measurements are parked. The separate moving capture exercises the instruments.

| Stop | Build | FPS | Median ms | p95 | p99 | 1% low FPS | CPU ms | GPU ms | Draws | SetPass | M tris | MiB |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Chase | v0.17 | 60.00 | 16.67 | 16.67 | 16.69 | 59.90 | 16.67 | 8.32 | 953 | 92 | 4.077 | 410.9 |
| Chase | v0.18 | 60.00 | 16.67 | 16.67 | 16.68 | 59.80 | 16.67 | 8.54 | 946 | 97 | 4.079 | 408.6 |
| Cab | v0.17 | 59.67 | 16.67 | 17.18 | 17.59 | 51.54 | 16.76 | 8.03 | 889 | 93 | 3.867 | 413.6 |
| Cab | v0.18 | 59.70 | 16.67 | 17.23 | 17.59 | 53.33 | 16.75 | 8.25 | 885 | 99 | 3.911 | 410.0 |
| Saltglass | v0.17 | 52.93 | 16.67 | 33.92 | 33.97 | 29.42 | 19.17 | 11.41 | 632 | 95 | 3.852 | 321.9 |
| Saltglass | v0.18 | 52.93 | 16.67 | 33.36 | 33.40 | 29.84 | 19.17 | 11.61 | 632 | 95 | 3.852 | 322.8 |
| Daybreak | v0.17 | 59.66 | 16.67 | 17.24 | 17.59 | 54.24 | 16.76 | 10.60 | 578 | 90 | 3.344 | 384.5 |
| Daybreak | v0.18 | 60.00 | 16.67 | 16.67 | 16.69 | 59.92 | 16.67 | 10.73 | 585 | 90 | 3.383 | 381.5 |

The detailed player vehicle grew from 40,848 to 45,060 triangles in the model counter. Both vehicle views cost about 0.22 ms more mean GPU time in this sample. Saltglass still missed the 16.67 ms budget regularly. These are single runs with live motion. The CPU sample includes pacing. Draws, SetPass and triangles are per-frame means for the whole scene. Memory is Unity’s allocated memory snapshot. The profiler reported no samples for GC or the render thread. See the [raw timing summaries](docs/validation/meridian-performance.json).

## Needle Strait · Apple M4

Five older game players were running when this session began. Their state during the earlier v0.16 report is unknown. For a more useful comparison we temporarily paused five other Wayfarer processes on the same M4 and restored them after each session. The desktop remained active. The instrumented v0.16 control uses the same camera and timing code as the new build. The captures request the same lighting, position, lens and weather. Motion and simulation continue in both. The timing windows follow the ordinary route cameras, separately from the comparison captures.

The 16 GB Mac ran macOS 26.5, Metal and a 1920 × 1080 window with a 60 FPS cap. Low uses 75% linear render scale, Balanced 90% and Ultra 100%. One 180-frame window follows 45 warm-up frames at each stop. The 1% low is the reciprocal of the average duration of the two slowest frames. CPU and GPU timings are FrameTimingManager means. Unity memory is allocated Unity memory at the end of the window. See [all timings, sample counts and raw counter means](docs/validation/needle-strait-performance.json).

| Stop | Build | Preset | FPS | Median ms | p95 | p99 | 1% low FPS | CPU ms | GPU ms | Draws | SetPass | M tris | MiB |
|---|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Saltglass | v0.16 | Low | 57.1 | 16.67 | 17.60 | 33.40 | 29.9 | 17.78 | 6.43 | 507 | 80 | 2.73 | 296 |
| Saltglass | v0.17 | Low | 57.4 | 16.67 | 16.71 | 33.37 | 30.0 | 17.69 | 7.03 | 541 | 83 | 2.73 | 306 |
| Saltglass | v0.17 | Balanced | 57.1 | 16.68 | 17.60 | 33.81 | 29.5 | 17.78 | 9.41 | 553 | 87 | 2.94 | 318 |
| Saltglass | v0.16 | Ultra | 57.4 | 16.67 | 16.77 | 33.82 | 29.5 | 17.69 | 10.44 | 528 | 84 | 3.06 | 315 |
| Saltglass | v0.17 | Ultra | 57.1 | 16.67 | 17.58 | 33.91 | 29.5 | 17.78 | 11.46 | 629 | 95 | 3.84 | 327 |
| Daybreak | v0.16 | Low | 60.0 | 16.67 | 16.70 | 16.73 | 59.0 | 16.67 | 5.95 | 465 | 74 | 2.46 | 329 |
| Daybreak | v0.17 | Low | 59.8 | 16.67 | 16.94 | 17.37 | 57.4 | 16.70 | 6.41 | 481 | 79 | 2.34 | 343 |
| Daybreak | v0.17 | Balanced | 59.7 | 16.67 | 17.24 | 17.60 | 53.2 | 16.76 | 8.68 | 498 | 83 | 2.57 | 364 |
| Daybreak | v0.16 | Ultra | 59.7 | 16.67 | 17.20 | 17.59 | 52.3 | 16.76 | 9.70 | 487 | 78 | 2.81 | 359 |
| Daybreak | v0.17 | Ultra | 59.7 | 16.67 | 17.31 | 17.58 | 53.0 | 16.76 | 10.64 | 573 | 90 | 3.34 | 383 |
| Plaza / relief | v0.16 | Low | 59.3 | 16.69 | 17.58 | 19.16 | 50.8 | 16.83 | 4.97 | 515 | 79 | 2.21 | 341 |
| Plaza / relief | v0.17 | Low | 59.7 | 16.67 | 17.23 | 17.59 | 51.7 | 16.76 | 4.95 | 502 | 80 | 2.04 | 361 |
| Plaza / relief | v0.17 | Balanced | 60.0 | 16.67 | 16.68 | 16.71 | 59.8 | 16.67 | 6.71 | 587 | 84 | 2.42 | 391 |
| Plaza / relief | v0.16 | Ultra | 59.7 | 16.67 | 17.18 | 17.59 | 52.2 | 16.76 | 7.75 | 699 | 82 | 2.86 | 382 |
| Plaza / relief | v0.17 | Ultra | 59.7 | 16.67 | 17.24 | 17.59 | 53.3 | 16.76 | 8.05 | 731 | 92 | 3.28 | 407 |
| Plaza / receivers | v0.16 | Low | 59.3 | 16.69 | 17.52 | 20.78 | 47.1 | 16.82 | 4.95 | 496 | 80 | 2.20 | 346 |
| Plaza / receivers | v0.17 | Low | 59.3 | 16.69 | 17.58 | 20.86 | 47.5 | 16.85 | 5.09 | 497 | 81 | 2.06 | 359 |
| Plaza / receivers | v0.17 | Balanced | 59.6 | 16.67 | 17.38 | 17.58 | 54.2 | 16.76 | 6.83 | 589 | 85 | 2.43 | 397 |
| Plaza / receivers | v0.16 | Ultra | 59.4 | 16.68 | 17.58 | 19.22 | 50.8 | 16.85 | 7.81 | 684 | 84 | 2.87 | 390 |
| Plaza / receivers | v0.17 | Ultra | 59.7 | 16.67 | 17.18 | 17.58 | 51.4 | 16.76 | 8.30 | 704 | 93 | 3.27 | 412 |

The additional geometry, clothing and shadow cascades raised the apartment’s Ultra draw count from 528 to 629 and mean triangles from 3.06 to 3.84 million. Sampled GPU time moved from 10.44 to 11.46 ms there. Median frame delivery held near the display cap, but the apartment p99 still exceeded the 33.33 ms quality budget. Treat the near-60 averages as short observations. The 16.67 ms performance target still needs work.

The desktop trace did not expose reliable GC allocations, batches or render-thread counters. A missing counter is unmeasured. The next measurement should capture CPU, GPU, allocations and shader warm-up while walking, crossing districts and riding the tram. High and Cinematic, hardware controller play and longer thermal runs remain unmeasured. Reduce repeated shadow work and profile skinned characters before increasing the crowd budget.

## Historical v0.16 measurements

Apple M4, Metal, macOS 26.5, 1920 × 1080 standalone window with a 60 FPS cap. The comparison player is the shipped v0.15 build rerun on the same desktop. Four older game windows and other applications stayed open. Each entry is a single 180-frame sample after 45 warm-up frames. These timings are useful for locating slow views. They do not establish a speedup.

| Camera | Preset | v0.15 FPS | v0.16 FPS | v0.16 p95 | v0.16 p99 | Mean CPU | Sampled GPU |
|---|---|---:|---:|---:|---:|---:|---:|
| Saltglass House | Low | 38.8 | 40.6 | 33.95 ms | 50.94 ms | 24.72 ms | 29.84 ms (27/180) |
| Saltglass House | Ultra | 26.0 | 27.6 | 82.84 ms | 99.10 ms | 36.11 ms | Unavailable |
| Daybreak café | Low | 40.9 | 39.0 | 50.00 ms | 66.32 ms | 25.46 ms | Unavailable |
| Daybreak café | Ultra | 25.4 | 26.1 | 99.04 ms | 116.02 ms | 37.87 ms | Unavailable |
| Clinic route plaza | Low | — | 46.8 | 33.34 ms | 33.85 ms | 21.30 ms | Unavailable |
| Clinic route plaza | Ultra | — | 32.1 | 66.10 ms | 82.85 ms | 30.93 ms | Unavailable |
| Ferry route plaza | Low | — | 47.2 | 33.36 ms | 49.81 ms | 21.30 ms | Unavailable |
| Ferry route plaza | Ultra | — | 32.2 | 66.05 ms | 66.70 ms | 30.93 ms | Unavailable |

The performance target is 16.67 ms per frame. Quality targets 33.33 ms. Neither is sustained in these samples. The v0.15 Low comparison had a [depth defect](docs/media/lantern-depth.jpg) that overpainted interior pixels. The plaza is new in v0.16. Timing coverage for the GPU was limited, so the slow frames still need a separate trace of rendering, animation and allocation costs.

Low renders at 0.75× internal scale, Medium at 0.90×, High and Ultra at 1.00× and Cinematic at 1.15×. Lantern Steps uses 12, 18 and 24 residents on the three underlying simulation tiers. High shares Medium's population budget. Crew fitting is staggered as the lift descends. The apartment skips the inland rigs behind its opaque wall. Wet paving uses projected light streaks and the conversation lens turns off on Low. The harbour retains batched terrain and the 12 m obstacle index.

[Raw timings, memory readings and sampling coverage](docs/validation/lantern-performance.json) · [v0.15 release measurements](docs/validation/harbour-performance.json)
