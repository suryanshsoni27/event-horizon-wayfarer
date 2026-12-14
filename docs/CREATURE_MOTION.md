# Creature motion · Wayfarer 0.29

[Compare v0.28 and v0.29 in 24 seconds](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.29.0/Wayfarer-v0.29-Creature-Motion-Compare.mp4) · [Watch all six attacks in 1080p](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.29.0/Wayfarer-v0.29-Creature-Motion.mp4) · [720p download](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.29.0/Wayfarer-v0.29-Creature-Motion-Mobile.mp4)

## In the game

Open **Rift Trials** for the three ground encounters or **Dragon Realms** for the aerial hunts. The [attack guide and controls](AFTERSHOCK.md) still apply. In Twin Fall, watch the change in weight through the front wrists as both forelegs lift. For the clearest view of the landing, move sideways after the twin circles appear.

| 0.28 | 0.29 |
| --- | --- |
| ![The older Glacier Titan lifts its paws](media/motion/glacier-previous.jpg) | ![The new Glacier Titan curls the toes and rolls its forearms](media/motion/glacier.jpg) |
| ![Caldera Rex approaching the old basin](media/motion/caldera-previous.jpg) | ![Caldera Rex over the revised basin](media/motion/caldera.jpg) |

These are Mac gameplay frames from the corresponding attack ticks. The portrait comparison pairs four seconds per boss with the old build above the new. Timing starts at the committed ground attack or at a fixed offset from dragon spawn. The game controls the camera. Differences in movement, lighting and effects remain visible. The 36-second film uses six seconds of consecutive gameplay per creature and game audio with music off. Inputs use the Unity gamepad harness.

## What changed

The nine walking forms and three dragons have a continuous surface from the torso through every paw. Between 17 and 33 joints drive each body. The plates ride on the skeleton while the flesh underneath blends between joints. The neck, head, jaw, wings and tails retain separate articulations. Ray sentries retain their fin rigs.

A planted paw holds its world position. Shoulder travel absorbs small height changes. When it runs out of reach the animal lifts and replants the foot. Each attack has a different point of maximum preparation. The chest follows the head into recoil, the toes curl on lift, and the wrists turn towards the sampled surface at contact. Dragons gather the rear membrane on landing and flare their wings around the body centerline.

| Inspection camera | Combat camera |
| --- | --- |
| ![Glacier Titan under the inspection camera](media/motion/shoulder-2.jpg) | ![The impact when the Titan lands](media/motion/slam.jpg) |
| ![Thorn Matriarch from one side](media/motion/shoulder-0.jpg) | ![The sweeping attack](media/motion/thorn.jpg) |
| ![Caldera Rex banking against the sun](media/motion/shoulder-4.jpg) | ![Caldera Rex during Cinder Fan](media/motion/fan.jpg) |

The left column uses a diagnostic camera pointed at the live boss. The right column uses normal combat framing.

Arena fragments now move on the GPU from rigid poses computed against the rendered floor. Later impacts can kick settled debris back into motion. The basin replaces duplicate terrain rendering only while the fight is active. The campaign terrain, gravity, saves and native contacts keep their original representation. Health drops use a luminous reservoir within a protective cage and retain their 18-point heal.

## Evidence and limitations

[Player and Unity checks](validation/motion/report.json) · [Timing comparisons](../PERFORMANCE_BUDGET.md) · [Build and capture instructions](../tools/predators/README.md)

The mesh verifier checks both detail levels for a continuous, sealed skin and valid weights. The six visual tests hold the pose and camera, measure normal changes between two frames and then neutralize only the skin palette. The difference confirms rendered motion. It cannot establish anatomical realism. Published frames show the live pose.

This is a procedural rig with authored corrective deformations. Claws can still intersect steep terrain, the largest horns can leave the frame, and extreme folds can pinch the surface. The rubble uses terrain contacts and does not obstruct navigation or persist across sessions. A physical gamepad test and long-duration thermal measurements remain open.
