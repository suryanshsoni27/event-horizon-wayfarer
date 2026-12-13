# Asset requirements

| In the playable slice | Next production asset |
|---|---|
| Authored room, lift, glazed sea view, photographed sky, imported upholstered furniture and houseplants, fitted wool throw and tidal rock | Exterior city skyline silhouettes and carefully dressed adjacent interiors for views from residential windows |
| Modular original cutter hull, panels, articulated landing hardware, observation panes, gauges, passage and crew work areas | Camera-close cockpit control animations, dedicated docking umbilical and additional view-dependent wear and surface decals |
| Crew pressure suits, Senn’s recorder handoff, original apron and hair treatment, skinned crowd workwear and carried cargo | Bespoke civilian and crew faces, licensed or original voice performances, facial rig, close-range cloth and hand animation |
| Six shops and market buildings, tide clock, traffic crossings, working waterfront, six-wheel Survey 06 with a four-person cockpit | Distinct everyday traffic models, background civilian faces, varied pedestrian clothing and furnishings for the remaining commercial interiors |
| Existing terrain/planet/black-hole shaders, real-time orbital relay, cratered moonlet, native Umbral orbit | Landable moon terrain, a walkable orbital station, and additional signature anomalies |

The mesh builders, grid samplers, print and livery sources are maintained with the game. The Saltglass scan names, creators and licenses appear in [third-party credits](THIRD_PARTY_ASSETS.txt).

Rebuilding the Saltglass furniture from its original glTFs uses Python, Pillow, NumPy and the offline Node package `meshoptimizer@0.23.0`. Place the module on `NODE_PATH` and run `python3 tools/build_saltglass_furnishings.py`. The shipped player uses the imported OBJ meshes and baked material atlases. The keel-pattern rug reuses the linen scan credited with Saltglass House.
