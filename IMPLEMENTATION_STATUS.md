# Implementation status

First Light begins from the title screen or through the pause menu of an existing campaign. It adds a furnished walkable apartment, opening shutters, recoverable lift ride, café, signalled harbor crossing, six-wheel rover approach, cutter boarding, two named crew, a native-physics climb and a guided or manually piloted relay approach. At Umbra, the receiver compares the ship's local clock with the harbor carrier. The public warning changes garage prices and faction reputation. Keeping the recording changes the science reward.

The project includes a configurable route asset, two Unity test assemblies, isolated packaged controller acceptance, frame capture with the game mix and an Editor location panel. Saved journeys preserve the bridge, lift, approach and ending. The cutter becomes a selectable free-flight hull after either ending. Returning to the café changes Senn’s response. The quay’s wake, ferry, fabric and shader response share the port setting with the original expedition and colony campaign.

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
