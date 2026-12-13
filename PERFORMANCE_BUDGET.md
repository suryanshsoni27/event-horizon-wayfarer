# Performance budget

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
