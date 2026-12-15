# Asset requirements

## Momentum · v0.33

This pass reuses the Blender bodies, existing pilot skeleton and fracture kit. Specialist work remains on finger articulation, authored whole-body attack and recovery clips, independent digit contacts and more breakable tree and rock silhouettes. [Foot placement and strike tests](docs/MOMENTUM.md)

## Wild Canopy · v0.32

Six [pack portraits](ArtSource/Predators/Pack) and a rebuilt [ember willow](ArtSource/Predators/RiftBotany.blend) are editable in Blender. Branches, roots, ground cover and impact coils are generated as meshes in the player. Further production work needs individual creature retopology, distinct bark and botanical scans or hand-painted equivalents, authored cliff assemblies and performance animation. The forest kit currently belongs to the two hunt modes.

## Creature assets · v0.31

The [12 body files](ArtSource/Predators/Bodies) contain armatures, painted weights, a torso performance, shell parts and two mesh tiers. The head and flight references are for fitting only. Artist work still needed includes hand-shaped facial variants for the smaller species, individual claw contacts, production retopology around compressed shoulders and regional wear maps. The gliding sentries retain their fin meshes.

## Primal Visages · v0.30

Four [Blender files](ArtSource/Predators) contain six ground and flight portraits and nine breakable designs. The [export tools](tools/predators/atelier) generate the runtime resources. Specialist work remains on creature-specific body topology, anatomical attachment of the wing roots, facial wrinkle and fur maps, physical grooming, and authored damage variants. The current mane uses mesh locks.

## Creature motion · v0.29

Twelve new compressed WFS1 resources contain the connected skin and armor at two detail levels. Their source lives in `tools/predators/fascia.py`. The medical pickup uses two shared procedural meshes. Remaining high-value artist work includes species-specific shoulder folds, compression around the paw pads, membrane contact correctives, close-up material variation and bespoke keyframed transitions.

## Aftershock · v0.28

The original WFB2 meshes remain in use. New breakable branches, sandstone and ice sections, terrain marks and airborne dust are procedural. First specialist priority is a continuous shoulder, elbow, wrist and paw skin with artist-authored corrective shapes. Next come separate membrane fold corrections for the three dragon silhouettes, terrain contact animations, textured splinter interiors and recorded creature performances.

## Six Hunts

Original airborne skulls, mandibles, chest meshes, frills and membrane markings ship in the three existing giant resource packs. The arena uses the existing rock, riverbed, grass and snow textures. No reference art or footage is packaged. Production gaps include individual leg and shoulder skeletons, muscle correctives, surface scars, authored movement clips, terrain contact work and recorded creature voices.

## Titan anatomy

The new skulls have forked antler palms, spiral horns and split ice crests. The next art pass needs individual torso and pelvis sculpts for the six bosses, muscle and tendon deformation, authored ground turns, and species-specific vocal performances.

## Stellar reference views

Current comparisons reuse the crew, hull and rocket art. The globe is a diameter reference. A textured, georeferenced Earth and close-range maintenance interiors remain art work.

## Evasive movement

Orion reuses the crew suit and an articulated floating pose. Sunbreaker needs a planted sidestep animation with body compression and foot contact. The current dodge moves the existing rig over terrain.

## Wildlife

Checked in nine original anatomy packs, six additional flying forms built from those packs, a seeded relief field and the URP skin shader. [Source and regeneration](tools/predators/README.md) use local offline tools. Specialist work remains on hand-painted tissue and scars, species-specific muscle deformation, wing contact cleanup and distinct nest environments. The three dragon families share parts with the regional giants.

| In the playable slice | Next production asset |
|---|---|
| Thorn Matriarch, Sunbreaker, Glacier Titan and fracture basins | Individually sculpted musculature, corrective joint deformations, weight-shift and collapse performances, and region-specific weathered cliff textures |
| Petrel, Breakwater pad, Aurora attachment and clock recovery | Hinged launch cradle, cockpit with a seated pilot, gloved latch interaction and a recorded performance of Senn’s reply |
| Skyray, Quay jacket and Tide Service on one humanoid | Production face and hair groom, joint correctives, bespoke launch, bank and landing performances |
| Kestrel Sound and Calder Exchange | Authored shop interiors, additional tree and pedestrian silhouettes, detailed ferry cabins, material-specific foot contact and splash effects |
| Glass Coast towers, piers, porters and cars | District-specific storefronts, street props, four-seat car interiors, close-up driver poses and animated unloading. |
| Echo Point, Nivalis, Umbra and Pelagos | Artist-directed orbital cloud volumes, sunlit ring particles and more detailed eclipse shadows. |
| Meridian shell, running gear, four-place cab and six working traffic designs | Sculpted door returns, compression boots, underside wiring and baked wear at service edges. Add seated passenger variants for the city fleet. |
| Saltglass terrace, ferry galleries, tide towers, glazed tram, foundry and press | Artist-authored waterfront transitions, service entrances and worker animations |
| Fitted grooms and clothes, tinted visor, shared cell grips and time-aligned mouth curves | Unique actor head sculpts with corrective shapes, groom and cloth LODs, matched two-person performance capture and finger polish |
| Cutter heat exchangers, hatch, roof and instrument housings | Aerospace material trim sheet, fitted hatches, more interior equipment and wear masks |
| Authored room, lift, glazed sea view, photographed sky, imported upholstered furniture and houseplants, fitted wool throw and tidal rock | Exterior city skyline silhouettes and carefully dressed adjacent interiors for views from residential windows |
| Modular original cutter hull, panels, articulated landing hardware, observation panes, gauges, passage and crew work areas | Camera-close cockpit control animations, dedicated docking umbilical and additional view-dependent wear and surface decals |
| Crew pressure suits, Senn’s recorder handoff, original apron and hair treatment, skinned crowd workwear and carried cargo | Bespoke civilian and crew faces, licensed or original voice performances, facial rig, close-range cloth and hand animation |
| Six shops and market buildings, tide clock, traffic crossings, working waterfront, six-wheel Survey 06 with a four-person cockpit | Distinct everyday traffic models, background civilian faces, varied pedestrian clothing and furnishings for the remaining commercial interiors |
| Lantern Steps, signal-office vest, station timetables, branch-specific clinic, hydrophone and receiver crews | Additional civilian heads, improved hands and a motion-captured transfer |
| 145 caption cards across 20 local voice tracks, 50 Hz speech envelopes | Directed human performances, recording clearance and localized subtitles |
| Existing terrain/planet/black-hole shaders, real-time orbital relay, cratered moonlet, native Umbral orbit | Landable moon terrain, a walkable orbital station, and additional signature anomalies |

The mesh builders, grid samplers, print and livery sources are maintained with the game. The Saltglass scan names, creators and licenses appear in [third-party credits](THIRD_PARTY_ASSETS.txt).

Rebuilding the Saltglass furniture from its original glTFs uses Python, Pillow, NumPy and the offline Node package `meshoptimizer@0.23.0`. Place the module on `NODE_PATH` and run `python3 tools/build_saltglass_furnishings.py`. The shipped player uses the imported OBJ meshes and baked material atlases. The keel-pattern rug reuses the linen scan credited with Saltglass House.

## Lantern Steps source art

The assets are already in the repository. The atlas sources are `tools/build_lantern_prints.py`, `tools/build_market_aftermath.py` and `tools/build_oran_vest.py` with Pillow, NumPy and the project's existing fonts. Original voices use `tools/build_lantern_voice.py <model-directory>` with kokoro-onnx 0.6.1, NumPy, SciPy and SoundFile. The offline directory contains `kokoro-v1.0.onnx` and `voices-v1.0.bin`. The game and its distribution omit these model files. Recheck the baked content with `python3 tools/check_lantern_voice.py`.

## Needle Strait source art

The room and foundry atlases come from `tools/build_saltglass_paper.py` and `tools/build_glassworks_prints.py`. `tools/build_harbour_visemes.py` accepts an external CMUdict lexicon to rebuild mouth motion. `tools/check_harbour_visemes.py` validates the packaged curves without requiring the dictionary. All these assets use the existing project and local tools.
