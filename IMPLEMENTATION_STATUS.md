# Implementation status

First Light begins from the title screen or through the pause menu of an existing campaign. It adds a furnished walkable apartment, opening shutters, recoverable lift ride, café, signalled harbor crossing, six-wheel rover approach, cutter boarding, two named crew, a native-physics climb and a guided or manually piloted relay approach. At Umbra, the receiver compares the ship's local clock with the harbor carrier. The public warning changes garage prices and faction reputation. Keeping the recording changes the science reward.

The project includes a configurable route asset, two Unity test assemblies, isolated packaged controller acceptance, frame capture with the game mix and an Editor location panel. Saved journeys preserve the bridge, lift, approach and ending. The cutter becomes a selectable free-flight hull after either ending. Returning to the café changes Senn’s response. The quay’s wake, ferry, fabric and shader response share the port setting with the original expedition and colony campaign.

## Lantern Steps · v0.16.0

Choose **Return to Senn / Lantern Steps** from Pause on a completed First Light record, or accept the call at Umbra. A player can step away from the console, save, reload, return to the rover and revisit the result. A different flight record retains its own ending.

| Route | Gameplay and consequence |
|---|---|
| Nine Minutes of Light | The public warning saved Ferry Nine. Go up the stairs to collect Oran's cell and carry it to the market clinic. Restore the lamps, ward heat and cold storage. Talk to Senn to earn 30 alloy. |
| The Last Ferry | The private recording brings Senn to work after hours. Retrieve the wire from the pier, follow the lamps up to the exchange and lock all three carriers. Let Senn know what you heard to earn 45 science. |

The plaza, freight ramp and Signal Exchange share the walkable quay. The district adds up to 24 named residents including Oran. Paired conversations, photography, shift work, shelter and stair traversal run alongside a passing tram, moving laundry and the rotating brass instrument in the square. Street replies change after the job. Local synthetic voices for Senn, Oran, Nell and 23 residents ship with 145 timed caption cards. The performance rig drives the mouth from speech and places hands at the cell handles.

The Apple Silicon build passed **91 route checks and 864 established checks**. The 91 checks ran on both Low and Ultra. The total counts them once. All eight Edit Mode and one Play Mode tests passed. A separate test loaded both genuine v0.15 endings, talked to Senn and reloaded the new checkpoint on a copy of each record. The controller tests used injected gamepad input. The [2:16 gameplay recording](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/v0.16.0/lantern-steps.mp4) contains 3,261 rendered 1080p frames at 24 fps and stereo game audio. A separate audio check compared 15 spoken cues to their dry recordings.

[Two outcomes](docs/media/lantern-steps.jpg) · [Low preset fix](docs/media/lantern-depth.jpg) · [Route assertions](docs/validation/lantern-playthrough.json) · [Build, suite and capture checks](docs/validation/lantern-validation.json) · [Performance](PERFORMANCE_BUDGET.md) · [Package integrity](docs/validation/lantern-package.json) · [Source scan](docs/validation/lantern-source-security-summary.json) · [Player scan](docs/validation/lantern-app-security-summary.json)

| Changed area | Files |
|---|---|
| Missions, voice, carrying and camera | `FirstLightVoyage.cs`, `FirstLight{Flight,Game,HUD}.cs`, `Voyager{Game,UI}.cs`, `Lantern{StepsGame,StepsHUD,Dialogue,Optics,Cargo,Performance}.cs` and `Resources/LanternVoices` |
| District, light and market | `FirstLightQuayLantern*.cs`, `FirstLightQuayAftermath*.cs`, `StoryLanding.cs`, `FirstLightLighting.cs`, `OrbitRenderer.asset`, `BuildDemo.cs`, `LanternPaving.hlsl`, port shaders and the three new printed atlases |
| Residents and animation | `Lantern{Residents,Crop,Wardrobe,Workwear}.cs`, `Dawnport{Crowd,Footing,Expression,Game,Workwear}.cs`, `DawnportPeople.shader`, `FirstLightCivic*.cs` and `SennCounter.cs` |
| Reproduction | `FirstLightRouteTests.cs`, `FirstLightChecks.cs`, `LanternChecks.cs`, `StormbreakFilmAudio.cs`, `tools/check_first_light.py`, `tools/check_lantern_*.py` and the [asset generators](ASSET_REQUIREMENTS.md) |

## Tide Service · v0.15.0

The opening apartment now has an upholstered settee, reading chair, plants, fitted throw, woven keel-pattern rug and a cabinet of hydrophone records. Its windows look across a photographed dawn sky, real water and the rebuilt Needle Gate. Pelagos' eastern shoulder has field-scanned rock, drainage marks and wind-shaped trees placed at native terrain heights.

Daybreak Quay now has a fish exchange, net loft, ship chandler, pottery shop, bakery, repair shed, tide clock and cargo crane. Workers attend counters and deliveries. Freight carts carry either an insulated box or a cable drum. Visiting Senn with E or R1 frames an interruptible in-game performance. The recorder, hands, gaze, replay click and hydrophone share the beat clock. Looking or moving restores the ordinary camera.

Four crewmates wear articulated pressure suits. The pilot’s coat of arms shows the tide-survey tern. Survey 06 has a glazed four-seat cabin, mechanical suspension, rain wiper, lamps, service markings, and six tyres driven by the existing contact simulation. Right-stick orbit and R3 expose the side and driver's seat in ordinary play. Shop boundaries constrain the walking, driving and chase cameras. [Before and after](docs/media/harbour-before-after.jpg) · [Gameplay recording](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/v0.15.0/tide-service-tour.mp4)

The 0.15.0 Apple Silicon package passed 44 First Light checks and 864 established gameplay checks, plus 5 Unity Edit Mode tests and 1 Play Mode test. The same package supplied 941 frames of 1080p gameplay and stereo audio across 18 camera views and story beats. On the M4, the apartment and café averaged 33.4 and 33.5 FPS on Ultra, and 46.3 and 50.2 on Low.

The release’s verification counts, measurements and asset identities are in the [validation report](docs/validation/harbour-validation.json), [individual route checks](docs/validation/harbour-playthrough.json), [performance budget](PERFORMANCE_BUDGET.md) and [known issues](KNOWN_ISSUES.md). The previous release’s [v0.14 results](docs/validation/firstlight-validation.json) remain available.

### Source map

| Implemented change | Main files |
|---|---|
| Port architecture and working streets | `FirstLightQuay{Trades,Market,Clock,Dockyard,StreetCraft,Harbour}.cs`, `FirstLightCivicCarriers.cs`, `QuayAsphalt.shader` and `TradeDistrict.shader` |
| Saltglass furnishings, textile art and daylight | `FirstLightQuay{Furnishings,House}.cs`, `FirstLightLighting.cs`, `TidePortSky.hlsl`, `Atmosphere.shader`, `CoastalWater.shader`, `NeedleGateStone.shader`, and the meshes and maps in `Resources/FirstLight` |
| Hillside and coast | `DawnportHeadlandView.cs`, `DawnportHeadland.hlsl`, `PlanetSurface.shader`, `DawnportLayout.cs`, `PlanetExpedition.cs`, and `tools/build_dawnport_headland.py` |
| Senn, protection suits and movement | `SennCounter.cs`, `SennCoils.cs`, `SennTextiles.cs`, `SennWorkwear.cs`, `DawnportExpression.cs`, `FirstLightCivicHands.cs`, `FirstLightSound.cs`, `PelagosSurveySuit.cs`, `PelagosSuit{Shell,Limbs}.cs`, and `DawnportCrowd.cs` |
| Vehicles and controls | `RoverField{Coach,Wheel,Equipment}.cs`, `RoverView.cs`, `RoverGame.cs`, `FirstLightQuay.cs`, and `DawnportGame.cs` |
| Reproduction and review | `FirstLightChecks.cs`, `tools/check_first_light.py`, `tools/compare_first_light.py`, and the corresponding asset-generation scripts under `tools/` |
