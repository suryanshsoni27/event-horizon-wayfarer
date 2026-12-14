# Sculpting Wayfarer wildlife

The Mac build loads the checked-in resources. Rebuilding the art is optional. Run these commands from the repository root with Python 3.13.

```sh
python3.13 -m venv .venv
.venv/bin/python -m pip install -r tools/predators/requirements.txt
.venv/bin/python tools/predators/hide.py
.venv/bin/python tools/predators/bake.py --jobs 2
.venv/bin/python tools/predators/verify.py
```

The three giant skulls include the regional crowns in `skull.titan`. Use `bake.py 2 5 8` to regenerate just the three large families. IDs follow `SurfaceEcology`. Each group of three has a tracker, a ranged animal and a giant. The ranged pack includes sentry fins. The giant pack includes dragon parts.

* `skull.py` and `anatomy.py` carve smooth unions and recesses. They add shaped cross-sections along the ridges, individual teeth, ventral plates and foot joints. Bind space looks along +Z. Keep the moving cheek web and jaw hinge aligned at (0, −0.143, 1.02).
* `wings.py` builds articulated drake spars, double-sided sails, rudder links and separate fins for rays. The distal wing reuses the same bend in all three shader passes.
* `sculpt.py` bakes multi-radius occlusion, reduces loft grid density for distant views and packs each mesh. `hide.py` creates a seamless, seeded 1024² linear relief map. Unity generates its mip chain.
* `PredatorSkin.cs` reads WFB2 in a single species load. Each 32-byte vertex holds three float positions, four signed normalized 16-bit normal components, four normalized color bytes and four half floats for surface coordinates, tissue ID and deformation weight. Index buffers use unsigned 16-bit triangles with four-byte alignment. IDs 16–29 are reduced versions of IDs 0–13. `verify.py` checks both sets, the material channels, geometry bounds, orientation and actual triangle budgets.
* Model changes belong in this directory. Preserve Unity’s existing meta files. The game shares one material and caches each mesh once per surface-art instance. Derived sky forms retain the native planet and role identifiers.

## Player verification

Set `BH_EVIDENCE` to a **fresh directory per run** and launch the built executable with `--voyager-qa` plus one of these switches. The test harness isolates the campaign and best score.

| Switch | Coverage |
|---|---|
| `--rift-check` | Original scripted fights and fleet HUD, input, save isolation, runtime exceptions |
| `--realm-check` | Menu, pause, loss, retry, three controller clears, both pacts, exit |
| `--realm-sweep` | Thirty planetary landings and two repeat stops, forced interruption, grounded recovery, escort detail swaps and campaign restoration |
| `--ecology-qa` | Species, finite meshes, native surface contacts and saves |
| `--cinematic-art-qa` | Connected sculpts, face orientation, actual texture binding and rendered pixel response |

Use `python3 tools/record_rift.py --game "Build/Wayfarer 0.26.0 Titans/Event Horizon.app" --volume 6 --work evidence/new-roosts --out archive/new-roosts` to generate the 34.5-second reel. Each chapter retains the first 276 gameplay frames. The game finishes each fight off camera before advancing. Music is disabled. Use a separate output folder to preserve a previous video.
