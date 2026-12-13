# Performance budget

The Apple M4 standalone player ran on Metal in a 1920 × 1080 window with a 60 FPS cap. Each cell uses 180 measured frames after 45 warm-up frames. Both releases ran on the same desktop in this session with other applications and the previously open players left running.

| Camera | Preset | v0.14 FPS | v0.15 FPS | v0.14 p95 | v0.15 p95 | v0.15 p99 | v0.15 mean CPU | v0.15 mean GPU |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| Saltglass apartment | Low | 46.6 | 46.3 | 33.58 ms | 33.84 ms | 49.87 ms | 21.86 ms | 22.53 ms (32/180) |
| Saltglass apartment | Ultra | 33.3 | 33.4 | 65.82 ms | 66.63 ms | 82.83 ms | 30.09 ms | Unavailable |
| Daybreak café | Low | 51.4 | 50.2 | 33.22 ms | 33.30 ms | 49.88 ms | 19.81 ms | Unavailable |
| Daybreak café | Ultra | 32.7 | 33.5 | 66.52 ms | 66.64 ms | 83.38 ms | 29.63 ms | Unavailable |

Performance mode targets 16.67 ms per frame. Quality targets 33.33 ms. The measured p95 times on this machine still exceed the target in both Ultra views. Additional runs in a quiet desktop session, a moving congested crossing profile, per-frame allocations, Frame Debugger draw counts and a second hardware tier are outstanding.

Low uses 0.75× internal render scale, Medium 0.90×, High and Ultra 1.00×, and Cinematic 1.15×. Shadow reach, crowds, terrain and black-hole sampling scale with preset. Separate controls include anti-aliasing, bloom, motion, FOV and FPS cap.

The headland's static rock and pine batches use two renderers and receive shadows. Native contacts are active near the ridge. Port obstacle sweeps query 12-metre spatial cells. Off-screen crowd residents continue following schedules and movement paths between lower-frequency skeletal updates. Survey suits share meshes between crewmates. The shoreline and port use a cheaper short-path atmosphere integral indoors and nearby.

[All frame distributions and sampling coverage](docs/validation/harbour-performance.json) · [Archived v0.14 measurements](docs/validation/firstlight-performance.json)
