# Dawnport

Dawnport is a walkable coastal spaceport on **Pelagos**, the opening planet in Wayfarer. Six habitat buildings, an elevated skybridge, a flight-control tower, an exchange and an open rover garage frame the main street. Port lighting, window reflections and weathered pavement use the same real-time Unity renderer as the rest of the campaign.

![Approach over the arrivals gate, with the coast and courier drones behind the skyline](media/dawnport-approach.jpg)

## Land and explore

1. Start a new campaign above the Dawnport landing pad. Let VTOL bring the ship to rest. From an existing save, return to **Pelagos / Dawnport** in the stellar atlas. After cruise stops above the pad, press **K** or **D-pad up** to engage VTOL.
2. Deploy the rover wheels with **6** or **D-pad down**, or step out of the landed ship with **J** or **Triangle**. Use **Shift** to run on keyboard or **L3** to toggle running on DualSense.
3. Walk through Arrivals and hold **E** or **R1** at Dispatch. The HUD points to the active objective. Release the button before each new interaction. Hold the same input near a resident to talk.
4. Visit the rover garage for suit, carbine and ship service for **12 alloy**. Follow the distress beacon outside town to continue the opening story. Dawnport is a civilian district and the crew stows weapons on its streets.

The port has **24 residents on Performance, 36 on Balanced and 48 on Ultra**. Six walking routes serve residents with different jobs and dialogue. Their paths, stops and reactions use authored routines. Four freight haulers yield to pedestrians and keep their distance from one another. Three courier drones follow separate flight paths.

| Job | Work |
|---|---|
| First shipment | Fetch a manifest and take it to the exchange |
| Keep the lights on | Synchronize two solar power panels |
| Clear channel | Align the ridge relay and verify it at the receiver |
| Ground freight | Pick up a cargo seal and drive the rover through two checkpoints |

Return to Dispatch for payment after each job. Campaign checkpoints store job progress and payouts.

![Residents walking beside the covered market and planted beds](media/dawnport-market.jpg)

![The crew walking in Dawnport with the campaign HUD visible](media/dawnport-play.jpg)

These images are rendered by the packaged Unity player. The first two use staged cameras. The final image shows the normal third-person camera after the four dispatch jobs.

## Artwork

The pavement and arrivals mural were generated with the built-in OpenAI ImageGen tool. Both are in `UnityProject/Assets/Resources/Surfaces/` and appear in the playable port. Dawnport’s buildings, vehicles, layout and street furniture are authored in Unity code. Residents reuse the credited Quaternius humanoid meshes and authored performance clips with new workwear materials. [Asset credits](../THIRD_PARTY_ASSETS.txt).

**`dawnport_pavement_v1.png`**

> Use case: photorealistic-natural. Asset: square tileable base color texture for the walkable pavement of an original frontier spaceport in a Unity PC game. Perfectly top-down full bleed view of close-grained graphite basalt aggregate mixed into charcoal-gray poured concrete. Subtle tonal variety, tiny dark pits, very small pale aggregate flecks, naturally worn matte mineral texture. Uniform diffuse white illumination, flat albedo, neutral dark gray from edge to edge. The entire image should look like the same single material at one consistent scale, with no objects, no seams, no joints, no grid, no large cracks, no directional shadow, no specular highlights, no perspective, no labels or border. Intended to tile every 3 metres, keep features fine-grained and repeatable on all four edges. Original PBR material source.

**`dawnport_transit_v1.png`**

> Use case: stylized-concept, graphic surface asset for an original playable Unity sci-fi spaceport. Design a flat rectangular weathered transit station wall graphic, wide landscape 3:2, as though silk-screened onto an aluminum panel. The only headline text, exactly: 'DAWNPORT'. Secondary line exactly: 'PELAGOS TRANSIT AUTHORITY'. Typography like modern airport wayfinding in clean condensed cream white sans-serif. Deep charcoal teal ground, small amber safety stripes at the ends, a thin perspective-free illustration of a pale orbital arc above a green blue planet and a sunrise at the horizon. Strong clear type at middle distance. Crisp full bleed artwork, no border, no physical frame, no perspective, no objects or people, no logos from existing games or brands, no watermark. Visible slight wear in the ink, professionally designed.

## Validation

The packaged Apple Silicon build passed **683 automated checks**, including 41 for Dawnport. The port checks cover the opening VTOL descent, wheel deployment, running and interaction, all four payouts and their checkpoint state, street and camera collision, and the atlas route from the far side of Pelagos. The campaign regressions load a checkpoint produced by v0.3 and verify ship and crew positions. Automated checks use virtual gamepads and place the crew at some mission stops to exercise the interactions. [Release validation](validation/dawnport-validation.json).

| Preset | Resolution | Residents | Mean FPS | 95th-percentile frame time |
| --- | --- | ---: | ---: | ---: |
| Balanced | 1280 × 800 | 36 | 59.0 | 17.5 ms |
| Ultra | 1920 × 1080 | 48 | 59.7 | 17.0 ms |

Both samples use an Apple M4, a 60 FPS target, and 360 measured frames after warmup. The crew walks along the street while residents and traffic move. These short runs cover local port performance. [Dawnport checks](validation/dawnport-runtime-checks.json) · [Balanced report](validation/dawnport-performance-balanced.json) · [Ultra report](validation/dawnport-performance-ultra.json).

Build the player and close its window before running these validation commands.

```sh
python3 tools/check_dawnport.py
python3 tools/check_dawnport.py --benchmark balanced --output evidence/dawnport-balanced
python3 tools/check_dawnport.py --benchmark ultra --output evidence/dawnport-ultra
```
