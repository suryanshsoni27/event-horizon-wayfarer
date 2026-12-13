# Planet Chronicles

Pelagos has a bell that counts missing ferries. Cinder has a time clock that still pays a retired shift. Nivalis has a rescue signal under moving ice. Pick a story in the stellar atlas, bring your rover down, and find the object that started it.

[![Iona’s harbor bell beside the witness desk on Pelagos](media/chronicles-pelagos.jpg)](media/planet-chronicles-tour.mp4)

[Watch the in-game field tour](media/planet-chronicles-tour.mp4) · [Download for Apple Silicon Mac](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/tag/v0.11.0)

## Play an investigation

1. Open the atlas with **M** or the **DualSense touchpad click**. Left and right switch systems. Up and down select a destination. Each planet card shows the opening testimony, local geology, surface gravity, and landmark.
2. Once outside the atmosphere, use **Enter / Cross** to cruise. Planetary routes arrive above the survey landing area. On **Pelagos** you arrive at **Dawnport**. Lowwater Bell is a short walk along the coast from the port. The field journal gives surface distance and a bearing relative to your camera.
3. Start assisted descent with **K / D-pad up**. Once parked, deploy the six tires with **6 / D-pad down** and disembark with **J / Triangle**. You can also explore these places from an existing campaign.
4. At the witness desk, hold **E / R1** to inspect the exhibit. Visit the field launcher and send up a survey capsule. Watch its arc and recover the reading where it touches down.
5. Open your field journal with **O / L1**. The reading reveals two possible responses. Visit the terminal for the choice you want and sign it. You receive **25 science** once. Your journal, the station lights, the instrument, and the archivist remember that choice on return.

A witness entry, recovered reading, and signed decision each save immediately. Leaving mid-flight lets you launch another capsule. The earlier campaign chapters, settlement jobs, and combat expeditions run alongside the planet stories.

## A first trip through the atlas

| Planet | Field station | What drew you there |
| --- | --- | --- |
| Pelagos | Lowwater Bell | A harbor pilot hears a demolished bell announce a ferry nobody remembers building. |
| Cinder | Ninth Kiln | A kiln keeper has paid an unidentified night shift for eleven years. |
| Nivalis | Bellglass Array | A rescue worker hears the ice answer a test signal. |
| Alderwake | Graft Landing | A grove appears to change sides of a boundary. |
| Vitrane | Amberworks | Addresses survive in panes cast from desert sand. |
| Eirfold | Lantern Cairn | Someone has kept a room warm on an abandoned route. |

![Six planetary landmarks from the packaged game](media/chronicles-landmarks.jpg)

[See a field journal with recovered evidence](media/chronicles-journal.jpg) · [See a destination in the stellar atlas](media/chronicles-atlas.jpg)

## Terrain and physics

Each field station has an animated archivist, an exhibit built at hand scale, a survey launcher, and two decision terminals. Nine exhibit shapes represent the 96 pieces of local evidence, from a knotted cable to a pair of lenses. Six larger architectural families give the station a silhouette you can recognize from the rover. The nearby landscapes use twelve geological palettes and seeded mineral beds, ice streaks, or patches of lichen. Desert pillars have eroded necks and harder caprock. Pedestal footings extend to the downhill side of their sites.

The ground renderer projects diffuse scans and fine surface normals across slopes. Dry worlds expose a cracked riverbed, and ice worlds show wind-packed snow. Coastal slabs and granite boulders have separate close and distant meshes. A reduced scan supplies their walking surfaces and camera collision. The photographs and geometry are available under CC0. [Dry riverbed](https://polyhaven.com/a/mud_cracked_dry_riverbed_002), [snow](https://polyhaven.com/a/snow_02), [coastal rocks](https://polyhaven.com/a/coast_rocks_02), [granite boulder](https://polyhaven.com/a/namaqualand_boulder_04).

A survey capsule advances through the same C++ planet stepper that handles gravity, atmospheric drag, and terrain contact elsewhere in the game. The landing site samples the same radial height function as the terrain. The ship, station and capsule positions stay aligned when the simulation shifts its origin. New campaigns use the gravity shown on the atlas. Campaigns created before this update retain their original gravity and acquire the new names and stories when loaded.

## Design references

Mobius Digital describes building *Outer Wilds* around small worlds whose physical conditions help the player uncover a mystery. Wayfarer uses a local artifact and an experiment to carry each story. Epic’s *City Sample* documents the division of detail by viewing distance and the use of simulation alongside authored environments. Wayfarer streams one field station at a time and switches its rock meshes by screen size. Both games informed design decisions for this Unity prototype. [Mobius developer account](https://blog.playstation.com/2019/10/08/outer-wilds-launches-on-ps4-october-15/), [Epic technical overview](https://dev.epicgames.com/documentation/unreal-engine/city-sample-project-unreal-engine-demonstration?lang=en-US).

DRAMA’s *Unrecord* is another example from the search. Its developers use the perspective and movement of a body camera to make a rendered room feel like recorded footage. The field tour includes a ground-level pass by the exhibit so you can judge the scale and surface response in the playable build. [Developer description and footage](https://store.steampowered.com/app/2381520/Unrecord/).

## Charted worlds

Each planet below has a distinct opening, exhibit, field reading, and two authored resolutions. The systems also contain 32 black holes. Beyond the charted systems, sector coordinates supply stable names and select among six shorter frontier story templates. Returning to a sector restores its journal decision even when its atlas slot has changed.

| System | Temperate | Arid | Frozen |
| --- | --- | --- | --- |
| Solace | Pelagos | Cinder | Nivalis |
| Kestrel | Alderwake | Vitrane | Eirfold |
| Orison | Reedhaven | Saffra | Kestelune |
| Caldera | Brindle | Ossaline | Iscarra |
| Lyra | Velorum | Tarnis | Oriel Frost |
| Vantage | Mallowmere | Kharda | Paleweft |
| Vega Reach | Lanthe | Red Marrow | Veyglass |
| Sable | Selvara | Tessivar | Isen Reach |
| Iridia | Serewood | Ardesh | Mirrake |
| Talos | Tidelume | Copper Veil | Selkyr |
| Merope | Celand | Drylark | Hailmere |
| Aurelia | Dapplewick | Orchre | Oltine |
| Drifter | Tamarisk | Ravelin | Ilvath |
| Vesper | Aven Tor | Yarrow Ash | Thessa |
| Arcadia | Laurentis | Ruskara | Ilyon |
| Perseus | Sallowtide | Damaris | Winterlace |
| Solace II | Kelmora | Embera | Lethrim |
| Kestrel II | Ulwen | Coriven | Ambrice |
| Orison II | Finchwater | Orrusk | Vael Snow |
| Caldera II | Maravel | Basrel | Kirrith |
| Lyra II | Edevane | Sunshale | Vannic |
| Vantage II | Bramble Key | Vespera Dune | Nimru |
| Vega Reach II | Merroway | Caldris | Esker Vale |
| Sable II | Aurel Fen | Veyra | Orsa Blue |
| Iridia II | Viridian Weir | Rellun | Frosthollow |
| Talos II | Pellinor | Irith Sand | Quill Ice |
| Merope II | Belesse | Kesmar | Tova Rime |
| Aurelia II | Briar Shoal | Merdan | Ysil |
| Drifter II | Elowen Sound | Toravel | Nacre Fall |
| Vesper II | Lunebank | Quorath | Skeldra |
| Arcadia II | Mira Vale | Averoch | Cold Meridian |
| Perseus II | Estara | Ash Vela | Prynn |

## Packaged verification

The Apple Silicon release passed **757 automated checks**, including 74 specific to Planet Chronicles. The runtime checked all 96 charted stories and landing sites, exercised both endings across three full investigations with a simulated controller, reloaded checkpoints, and rendered six planetary landmarks. The tour uses a scripted camera in the real player. [Test summary](validation/chronicles-validation.json) · [Planet checks](validation/chronicles-runtime-checks.json).

A Apple M4 Mac ran three short on-foot routes at 1920 × 1080 on Ultra with a 60 FPS target. Each row includes 210 measured frames after 75 warmup frames. [Raw performance measurements](validation/chronicles-performance.json).

| Planet | Mean FPS | 95th-percentile frame time | Distance walked |
| --- | ---: | ---: | ---: |
| Pelagos | 59.4 | 17.5 ms | 6.6 m |
| Cinder | 59.4 | 17.5 ms | 6.5 m |
| Nivalis | 58.3 | 17.4 ms | 6.5 m |

Run the packaged checks or capture the same three performance routes from the repository root. Add `--film` to the first command to capture the field tour as a frame sequence.

```sh
python3 tools/check_chronicles.py --player "Build/Event Horizon.app"
python3 tools/check_chronicles.py --player "Build/Event Horizon.app" --benchmark --output evidence/planet-performance
```
