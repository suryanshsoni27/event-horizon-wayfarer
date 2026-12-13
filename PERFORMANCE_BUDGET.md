# Performance budget

The release targets 16.67 ms per frame in Performance and 33.33 ms in Quality. The Apple M4 measurements below were taken on Metal from a 1920 × 1080 standalone window with a 60 FPS cap. Each new-location sample covers 180 frames following a 45-frame warm-up. The coast race covers 420 frames with visible competitors.

| Location | Preset | FPS | p95 | p99 | Mean CPU | Mean GPU |
|---|---|---:|---:|---:|---:|---:|
| Saltglass apartment | Low | 52.7 | 33.43 ms | 34.04 ms | 19.27 ms | 10.20 ms (180/180) |
| Daybreak café | Low | 59.7 | 17.31 ms | 17.58 ms | 16.76 ms | 9.47 ms (180/180) |
| Saltglass apartment | Ultra | 43.9 | 34.31 ms | 65.97 ms | 22.96 ms | 19.41 ms (30/180) |
| Daybreak café | Ultra | 46.0 | 33.34 ms | 33.86 ms | 21.66 ms | Unavailable |
| Coast race v0.13 baseline | Ultra | 51.1 | 33.58 ms | 61.58 ms | — | — |
| Coast race v0.14 | Ultra | 51.1 | 33.50 ms | 57.12 ms | — | — |

Low uses 0.75× internal render scale, Medium 0.90×, High and Ultra 1.00×, and Cinematic 1.15×. High increases shadow reach over Medium. Ultra also increases the crowd, geometry and black-hole integration budgets. Cinematic extends shadow reach. AA, shadows, bloom, FOV, motion and FPS limits can be adjusted separately. Older settings retain their original tier.

The sampled apartment and café exceed the 16.67 ms target at p95 on Low. The Ultra apartment also exceeds 33.33 ms at p95. GPU timing availability varied across runs. A static Unity allocation reading is included with each sample. The current telemetry does not measure per-frame managed allocation, total GPU memory or a full chapter run. [Raw measurements](docs/validation/firstlight-performance.json) · [Unity frame-timing reference](https://docs.unity3d.com/6000.0/Documentation/Manual/frame-timing-manager.html)

The next profiling pass should use a moving route from the apartment to the crossing, isolate crowd animation, shadow and glass costs in the Unity Profiler and Frame Debugger, and repeat the measurements on a second hardware tier.
