# Frontier

The dock crews on Pelagos have opened their coastal service road for a two-lap cup. Farther out, the Umbra observatory is recruiting a pilot who can hold a spectrograph steady while orbiting a black hole. Both events are accessible from the title screen and the expedition pause menu.

[Download Frontier for Apple Silicon macOS](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/tag/v0.13.0) · [Watch the 1080p tour recorded in the player](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/v0.13.0/frontier-tour.mp4)

Extract the ZIP and open **Event Horizon.app** on an Apple Silicon Mac. This build is ad-hoc signed and has not been notarized by Apple. If macOS asks you to review the download on first launch, follow its per-app approval instructions. [Apple’s guide to opening downloaded apps](https://support.apple.com/en-us/102445).

## Drive the Pelagos coast

Choose **Race the Coast Cup** and enter the starting grid. There are three rival crews and eight timing sectors on a 794-metre lap. Entering corners too fast pushes the rover wide. Trail the brake before the apex, let it roll, then get back on the throttle. The map marks the next gate. The timing board keeps your fastest lap, race time and best place across sessions. Your first classified finish earns 50 alloy. Your first win adds 75 alloy and 20 science.

| Action | DualSense on Mac | Keyboard |
| --- | --- | --- |
| Accelerate | R2 | W |
| Brake, then reverse | L2 | S |
| Steer | Left stick | A / D |
| Handbrake | Cross | Space |
| Cycle chase, driver and hood cameras | R3 | V |
| Deploy or retract tires while parked | D-pad down | 6 |
| Leave or board the parked rover | Triangle | J |

![Six-wheel crew rover on the Pelagos coast](media/frontier-rover.jpg)

The route passes the turning tidal wheel, paddock and lighthouse. It stays open between races. The six wheel stations steer and move with the ground, the cabin rolls under cornering load, and the motor, tire noise, lamps and contact particles respond to braking and loss of grip. The C++ simulation integrates gravity, momentum and collision, with longitudinal and lateral tire forces provided by the driving model. The physics use a scaled planetary world.

![View through the windshield during a Coast Cup lap](media/frontier-cockpit.jpg)

## Fly the Umbra survey

Choose **Fly the Umbra survey**. Your ship starts in orbit. Use the flight stick or mouse to hold the reticle inside each gold target for 1.8 seconds. Capture the shadow centre, approaching limb and receding limb to archive the survey. The first publication earns 35 science. Individual completed exposures survive saving and loading.

![Umbra photographed from an inclined orbit](media/frontier-umbra.jpg)

The close renderer integrates light paths around a non-rotating black hole. Light from the far side of the disk bends above and below the shadow. Orbital motion shifts the two sides' brightness and color, and a periodic gas texture moves at different speeds across the disk. Distant black holes have a less expensive view-dependent renderer. The art uses an original gas field. [NASA’s visualization of black-hole disk light paths](https://science.nasa.gov/svs/black-hole-accretion-disk-visualization/).

## Explore the inhabited worlds

Dawnport supports up to 48 moving residents at high quality. A trader carries produce, a mechanic works a tool and surveyors check their equipment. Garments follow the character skeleton. People orient their hands toward their gear, pause to talk to one another and take shelter during a squall. Their dialogue and routes carry over from the campaign.

![A working resident in the Dawnport district](media/frontier-citizen.jpg)

Look for wind-cut arches and bands of exposed rock on Cinder, fractured blue ice on Nivalis and rooted plants along the Pelagos shore. Seeded formations and soil cover surround the story sites. Rock color, height relief and normals derive from field scans credited in the project. [Art credits](../THIRD_PARTY_ASSETS.txt).

![Field stations on Cinder and Nivalis, shown at the same scale](media/frontier-worlds.jpg)

## Launch an Aurora

In **Civilization Command**, build the **orbital launch complex** in a developed colony. Select it and use **Assemble Rocket** to spend 90 alloy, 60 energy and 12 science. Resume the world while assembly runs, then choose **Launch**. The five core engines and two strap-on motors ignite above the flame trench. Dust stays at the pad, and the boosters separate 6.4 seconds into powered flight as the core continues climbing.

![An Aurora leaves its service tower at ignition](media/frontier-launch.jpg)

## Playback and verification

The tour was captured in the standalone Unity player with its own audio. It combines ordinary driving views and HUD with positioned cameras for the launch, landscapes and character detail. The test pilot drives both laps by sending gamepad input. Its route, speed, standings and finish come from the running simulation. Gamepad coverage uses simulated Unity devices.

On an Apple M4, the moving Coast Cup race averaged **51.2 FPS** over 420 frames at 1920 × 1080 on Ultra, with full render scale. The 95th-percentile frame took 33.7 ms and the slowest took 69.9 ms. The packaged release passed 864 checks. This measurement covers the circuit on one machine.

[Packaged checks](validation/frontier-validation.json) · [Driving telemetry](validation/frontier-driving.json) · [Crowd sample](validation/frontier-citizens.json) · [Coast Cup performance](validation/frontier-performance.json)

To reproduce the race, capture both source reels and measure performance on your own Mac, substitute the path to your extracted app. Each command keeps its saves and captures in the output directory.

```sh
python3 tools/check_frontier.py race --game "/Applications/Event Horizon.app" --output evidence/race
python3 tools/check_frontier.py race-film --game "/Applications/Event Horizon.app" --output evidence/drive
python3 tools/check_frontier.py world-film --game "/Applications/Event Horizon.app" --output evidence/world
python3 tools/check_frontier.py benchmark --game "/Applications/Event Horizon.app" --output evidence/performance
python3 tools/make_frontier_tour.py --race evidence/drive/coast-film --world evidence/world/world-film --output evidence/frontier-tour.mp4
```
