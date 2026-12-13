# Architecture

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
