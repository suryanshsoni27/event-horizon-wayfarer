# Primal Visages · Wayfarer 0.30

[Compare the two Mac builds in 24 seconds](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.30.0/Wayfarer-v0.30-Primal-Visages-Compare.mp4) · [Watch all six fights in 1080p](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.30.0/Wayfarer-v0.30-Primal-Visages.mp4) · [Smaller 720p video](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.30.0/Wayfarer-v0.30-Primal-Visages-Mobile.mp4)

Start **Dragon Realms** to see the flight forms. Watch Briarwing draw sparks toward its hooked bill just before Wing Shear. In **Rift Trials**, look under the Glacier Titan’s jaw as both front claws leave the ground. The hair parts over the warning circles. Move sideways before the claws come down. [Combat controls](AFTERSHOCK.md)

## Through the combat camera

These are standalone game captures with scripted controller input. Each pair uses the same frame number relative to the start of the encounter or the first committed attack. Both players ran at 1920 × 1080 with a 24 Hz capture clock. The two builds can differ in pose, camera response, lighting and effects.

| v0.29 | v0.30 |
| --- | --- |
| ![Veilfrost over the old ice basin](media/visages/veilfrost-previous.jpg) | ![Veilfrost banks with a ringed companion on the horizon](media/visages/veilfrost.jpg) |
| ![Briarwing approaching](media/visages/briarwing-previous.jpg) | ![Briarwing draws in air above the ember willows](media/visages/briarwing.jpg) |
| ![The Matriarch in the old grove](media/visages/thorn-previous.jpg) | ![The Matriarch spreads its mantle](media/visages/thorn.jpg) |
| ![Twin Fall before the portrait changes](media/visages/glacier-previous.jpg) | ![Split ruff over the pilot and the two impact circles](media/visages/glacier.jpg) |

| Sunbreaker charges | Caldera Rex opens its jaws | Twin Fall lands |
| --- | --- | --- |
| ![Ram Run](media/visages/sunbreaker.jpg) | ![Cinder Fan](media/visages/caldera.jpg) | ![Ice and airborne debris](media/visages/slam.jpg) |

## The six faces

The inspection camera holds the real actor during its first windup. These frames use the live expression. Separate diagnostic frames neutralize the upper face and close the lids to measure visible motion. All images come from the Unity player.

| Ground | Flight |
| --- | --- |
| ![Thorn Matriarch](media/visages/portrait-0.jpg) | ![Briarwing](media/visages/portrait-3.jpg) |
| ![Sunbreaker](media/visages/portrait-1.jpg) | ![Caldera Rex](media/visages/portrait-4.jpg) |
| ![Glacier Titan](media/visages/portrait-2.jpg) | ![Veilfrost](media/visages/portrait-5.jpg) |

The [Blender files](../ArtSource/Predators) contain the original game meshes reshaped in jaw space, new subdivision surfaces and relative shape keys. The game applies the expression to each boss individually and uses its head motion to drive the flexible tips. The gust around the mouth follows the committed strike and stops on cancellation. Each climate has three new breakable designs with four moving pieces per design. The existing hit timing, health, native collision surface and save format are unchanged.

## Checks and limits

[Validation report](validation/visages/report.json) · [Frame timings](../PERFORMANCE_BUDGET.md) · [Asset and capture instructions](../tools/predators/README.md)

The six encounters share a base skeleton. The hair uses tapered meshes and a damped follower. It can intersect armor or terrain. The membrane and throat shading approximate transmitted light. Rubble remains visual. The companion in the sky is a directionally shaded sphere and ring plane within the arena sky shader. It has no travel or gravity simulation. Event captures measure appearance and simulated gamepad behavior. They do not test a physical DualSense or establish sustained performance.
