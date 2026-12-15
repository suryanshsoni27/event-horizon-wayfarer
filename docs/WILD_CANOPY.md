# Wild Canopy · Wayfarer 0.32

[24-second comparison](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.32.0/Wayfarer-v0.32-Wild-Canopy-Compare.mp4) · [Combat on mobile](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.32.0/Wayfarer-v0.32-Wild-Canopy-Mobile.mp4) · [1080p combat](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.32.0/Wayfarer-v0.32-Wild-Canopy.mp4) · [Twelve creatures](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.32.0/Wayfarer-v0.32-Wild-Canopy-Bodies-Mobile.mp4)

![Briarwing dives into the forest clearing](media/grove/briarwing.jpg)

Start **Dragon Realms** for the fastest way to see the new forest. Watch the ground as Briarwing descends. The grass moves under its body, the rings outline the danger zone and roots uncurl at impact. In **Rift Trials**, approach the Moss Stalker and Sporeback before fighting Thorn Matriarch. [Controls and encounter guide](AFTERSHOCK.md)

## The same encounters in both builds

These are frames from the standalone Mac game at 1920 × 1080. Both captures use the same location, capture settings and scripted controller input. Ground clips align at the first committed attack, flying clips at spawn. The updated camera tracks the dragon’s head, so the composition can change. Click an image to inspect the full frame.

| Moment | v0.31 | v0.32 |
| --- | --- | --- |
| Crown Rake | ![Crown Rake before](media/bodies/thorn.jpg) | ![Crown Rake after](media/grove/thorn.jpg) |
| Wing Shear | ![Wing Shear before](media/bodies/briarwing.jpg) | ![Wing Shear after](media/grove/briarwing.jpg) |
| Ram Run | ![Ram Run before](media/bodies/sunbreaker.jpg) | ![Ram Run after](media/grove/sunbreaker.jpg) |
| Cinder Fan | ![Cinder Fan before](media/bodies/caldera.jpg) | ![Cinder Fan after](media/grove/caldera.jpg) |
| Twin Fall | ![Twin Fall before](media/bodies/glacier.jpg) | ![Twin Fall after](media/grove/glacier.jpg) |
| Sky Drop | ![Sky Drop before](media/bodies/veilfrost.jpg) | ![Sky Drop after](media/grove/veilfrost.jpg) |
| Forest instruments | ![Forest instruments before](media/grove/forest-hud-before.jpg) | ![Forest instruments after](media/grove/forest-hud.jpg) |
| Flight framing | ![Flight framing before](media/grove/flight-before.jpg) | ![Flight framing after](media/grove/flight.jpg) |

## Six pack portraits

The tracking camera follows live creatures in their own habitats. Each close-up is a separate paused inspection of the in-game model at full facial tension. The inspector compares neutral, snarl and blink frames to check deformation. These portraits use the same material, meshes and lighting as combat.

| Editable head | v0.31 | v0.32 | Expression check |
| --- | --- | --- | --- |
| [Moss Stalker](../ArtSource/Predators/Pack/MossStalker.blend) | ![Moss Stalker before](media/bodies/form-0-18.jpg) | ![Moss Stalker after](media/grove/form-0-18.jpg) | ![Moss Stalker facial pose](media/grove/portrait-6.jpg) |
| [Sporeback](../ArtSource/Predators/Pack/Sporeback.blend) | ![Sporeback before](media/bodies/form-1-18.jpg) | ![Sporeback after](media/grove/form-1-18.jpg) | ![Sporeback facial pose](media/grove/portrait-7.jpg) |
| [Dune Scorpion](../ArtSource/Predators/Pack/DuneScorpion.blend) | ![Dune Scorpion before](media/bodies/form-3-18.jpg) | ![Dune Scorpion after](media/grove/form-3-18.jpg) | ![Dune Scorpion facial pose](media/grove/portrait-8.jpg) |
| [Glassback](../ArtSource/Predators/Pack/Glassback.blend) | ![Glassback before](media/bodies/form-4-18.jpg) | ![Glassback after](media/grove/form-4-18.jpg) | ![Glassback facial pose](media/grove/portrait-9.jpg) |
| [Rime Maw](../ArtSource/Predators/Pack/RimeMaw.blend) | ![Rime Maw before](media/bodies/form-6-18.jpg) | ![Rime Maw after](media/grove/form-6-18.jpg) | ![Rime Maw facial pose](media/grove/portrait-10.jpg) |
| [Rimecaller](../ArtSource/Predators/Pack/Rimecaller.blend) | ![Rimecaller before](media/bodies/form-7-18.jpg) | ![Rimecaller after](media/grove/form-7-18.jpg) | ![Rimecaller facial pose](media/grove/portrait-11.jpg) |

## What changed in play

* The original forest fight now has exposed roots, layered tree crowns, hanging vines, ferns, grass and flowering plants. The lighting pass projects the crowns along the local sun direction, then samples the projection through the depth of the clearing. Lower presets skip the extra mist pass.
* The six smaller creatures have new Blender facial shapes, blink and snarl motion, sensory hairs and moving cheek or throat growths. The separate head and jaw pieces still follow the original attack timings.
* The charge trails draw in from the sides. Ground circles, blast positions and damage timing are unchanged. The camera adjusts its distance and pitch during steep flyovers. The combat instruments use separate marks for the pilot and the target.
* The ice and desert arenas have their own treatment for wind-scoured snow, smooth ice, rippled sand and fractured rock. The forest had the largest geometry change.

The new forest is local to these encounters. Repeated cliff silhouettes, wing clipping at the frame edges, occasional foliage overlap and stylized materials still need work. The 24 Hz capture clock is independent of measured frame pacing.

[Art sources and capture instructions](../tools/predators/README.md) · [Scripted checks and hashes](validation/grove/report.json) · [M4 timings](../PERFORMANCE_BUDGET.md)
