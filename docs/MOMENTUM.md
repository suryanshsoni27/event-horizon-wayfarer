# Momentum · Wayfarer 0.33

[Three finishers in nine seconds](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.33.0/Wayfarer-v0.33-Momentum-Combo-Mobile.mp4) · [Six fights](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.33.0/Wayfarer-v0.33-Momentum-Mobile.mp4) · [1080p](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.33.0/Wayfarer-v0.33-Momentum.mp4) · [Compare with 0.32](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.33.0/Wayfarer-v0.33-Momentum-Compare.mp4)

![Second hit against a Moss Stalker](media/momentum/arc.jpg)

## Try it on Brindle

Open **Rift Trials**. Move close to the Moss Stalker and circle until an intact formation is behind it. Tap **Square** or **J** three times. The first two blows come from opposite sides. On the third, the pilot braces and drives both hands forward. The burst starts at the hands and bridges the gap to the shell. Back up to see the gap closer instead.

The three short marks above Vitals count landed hits. Amber shows a queued input. A hit keeps the chain open for 0.94 seconds. The last 170 ms of recovery accept one early tap. Switching targets, stepping or guarding can interrupt the swing. The original fleet combo is unchanged.

A grounded creature that survives the third hit can skid into scenery. **Fault Break** shatters the formation, deals another 18 damage and gives 12 flux. Survivors stagger for at least 0.78 seconds. Larger creatures move less. Flying creatures and people do not slide into props. Only the authored breakable formations count. Rocks along the outside of the basin are scenery.

| Brindle · two-hand strike | Cinder · collision | Nivalis · collision |
| --- | --- | --- |
| ![Finisher on the stalker](media/momentum/break.jpg) | ![Desert outcrop](media/momentum/cinder.jpg) | ![Icy outcrop](media/momentum/ice.jpg) |

## Read the warning

Crown Rake and Wing Shear travel across a crescent and a diagonal. Ram Run travels down a lane. Twin Fall has two contacts separated by 230 ms. Cinder Fan starts at the centre and fans out. Sky Drop hits one circle. A moving sweep checks each ring when it erupts and can connect only once. The later echo remains a separate hazard.

When the boss misses twice and sees you escape to the same side, **INTERCEPT** warns that it has shifted its next attack toward that exit. Change direction after the rings appear. The prediction is capped at 3.65 m and the rings stay fixed in planet coordinates. This is a short-lived estimate of observed movement. It has no access to controller buttons. It is separate from charge-release timing and requires no model training or saved profile.

## Matched captures

Both columns come from the standalone Mac game at 1920 × 1080. Each pair uses the same input routine and frame offset from attack commitment or spawn. The ground camera is higher in the new build, and attack timing and movement can diverge. The nine-second close-range clip stages the starting positions and briefly holds the opponents for a repeatable collision. The six-fight movie uses the combat camera and normal encounters. All movie runs use scripted input, a 24 Hz recording clock and music off. The comparison is silent.

| Encounter | 0.32 | 0.33 |
| --- | --- | --- |
| Crown Rake | ![Previous Crown Rake](media/grove/thorn.jpg) | ![Current Crown Rake](media/momentum/thorn.jpg) |
| Wing Shear | ![Previous Wing Shear](media/grove/briarwing.jpg) | ![Current Wing Shear](media/momentum/briarwing.jpg) |
| Ram Run | ![Previous Ram Run](media/grove/sunbreaker.jpg) | ![Current Ram Run](media/momentum/sunbreaker.jpg) |
| Cinder Fan | ![Previous Cinder Fan](media/grove/caldera.jpg) | ![Current Cinder Fan](media/momentum/caldera.jpg) |
| Twin Fall | ![Previous Twin Fall](media/grove/glacier.jpg) | ![Current Twin Fall](media/momentum/glacier.jpg) |
| Sky Drop | ![Previous Sky Drop](media/grove/veilfrost.jpg) | ![Current Sky Drop](media/momentum/veilfrost.jpg) |

## Verification

[Player checks and frame counters](validation/momentum/report.json) · [Performance runs](../PERFORMANCE_BUDGET.md) · [Reproduction commands](../tools/predators/README.md#player-verification)

The five-creature stress route in realm seven holds the pilot invulnerable, starts the dragon at the reinforcement threshold and supplies ten minutes of movement. It advances ten 50 ms input ticks per displayed frame. At each fourth tick the check projects helmet and boots into the viewport and samples three rigid support vertices per planted paw against the floor triangles. A viewport test cannot identify every occluder, and a sampled vertex cannot establish clearance for the entire mesh.

The normal campaign save format, native integrator and Blender source meshes are unchanged. These are procedural poses and corrections on the existing rigs. Some lifted toes, abrupt turns after target changes and brief overlap with foreground debris remain possible. Physical DualSense testing and capture of individual fingers gripping or releasing are outstanding.
