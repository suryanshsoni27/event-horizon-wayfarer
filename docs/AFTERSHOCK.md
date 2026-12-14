# Aftershock · Wayfarer 0.28

[Watch the 36-second gameplay cut](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.28.0/Wayfarer-v0.28-Aftershock.mp4) · [Smaller 720p file](https://github.com/suryanshsoni27/event-horizon-wayfarer/releases/download/gameplay-v0.28.0/Wayfarer-v0.28-Aftershock-Mobile.mp4) · [Player checks](validation/aftershock.json)

## Try the fights

Pick **Rift Trials** and clear the first wave of each round to face the giants. **Dragon Realms** opens directly on a hunt. Watch the shoulder or wing that moves first. The warning marks stay on the ground where the attack was aimed. Once you move clear, the delayed strike still matters.

| Time | Threat | What gives it away | Response |
| --- | --- | --- | --- |
| 0s | Thorn Matriarch · Crown Rake | Torso twists, one foreclaw lifts and the antlers swing back through a crescent. | Break away from the arc and watch the trailing roots. |
| 6s | Briarwing · Wing Shear | The dragon crosses the line of approach, rolls and flares one wing. | Cross the diagonal at right angles. Keep moving through the backdraft. |
| 12s | Sunbreaker · Ram Run | Shoulders drop as the hind legs load. The beast backs away before surging forward. | Leave the lane sideways. The delayed fault runs along the committed heading. |
| 18s | Caldera Rex · Cinder Fan | A low bank leads into a hooked pass and four branching discharges. | Step behind the fan. Check the flank for the nest guard. |
| 24s | Glacier Titan · Twin Fall | Both paws rise. The chest folds forward between two impact sites. | Move beyond both circles. Strike during the long recovery. |
| 30s | Veilfrost · Sky Drop | A high stall turns into a steep plunge. The wings spread at touchdown. | Leave the central impact, then find a gap in the ice cage. |

Hold **R2** or the left mouse button to charge. Release a strong charge during a warning to stagger the attacker. **Circle / Q** guards and **Cross / Space** dashes. **R1 / R** triggers Zenith Fall. With full flux, **L1 / F** releases Eclipse. Both can break nearby formations. Camera motion follows the motion preference. Control stays with the player.

## Watch the motion

| Ground | Air |
| --- | --- |
| ![Thorn Matriarch lifting a foreclaw](media/aftershock/thorn.jpg) | ![Briarwing driving through the clearing](media/aftershock/briarwing.jpg) |
| ![Sunbreaker in the ram lane](media/aftershock/sunbreaker.jpg) | ![Caldera Rex discharging the fan](media/aftershock/caldera.jpg) |
| ![Glacier Titan poised above both paws](media/aftershock/glacier.jpg) | ![Veilfrost at the ice impact](media/aftershock/whiteout.jpg) |

[Previous release](SIX_HUNTS.md) · [Briarwing’s aftermath](media/aftershock/lash.jpg) · [Veilfrost before touchdown](media/aftershock/veilfrost.jpg)

The film interleaves two scripted controller runs in the standalone Apple Silicon player. Each shot spans six consecutive seconds at the 24 Hz capture clock. Some shots use the game's HUD toggle. The sound comes from the game with music disabled. Timing, camera and actor positions differ from v0.27. These shots illustrate the changes to combat. They are unsuitable for a frame-matched rendering benchmark.

## Beyond the bosses

* Moss Stalkers lean into a shoulder feint and curve back. Dune Scorpions crouch and sprint along their mark. Rime Maws compress before a slower, heavier lunge.
* Sporebacks send one ballistic projectile. Glassbacks spread three. Rimecallers fire a crossing pair. Ray sentries use the regional firing pattern with different flight heights, turns and fin rates.
* Escorts can take a flank during a dive and close in after the landing. The existing dodge prediction is separate from this movement logic.

## Scope and reproduction

The existing jointed sculpts drive procedural muscle bulges, chest movement and recoil. The standing trees, sandstone and ice break into sections with limited terrain contacts. Scars last until leaving or restarting the arena. Rubble is visual and does not change navigation, collision, or campaign saves. Nearby wings, claws and horns can still overlap on slopes or in groups.

Use [the capture instructions](../tools/predators/README.md) to reproduce both playthroughs, then check the cut in motion. The automated visibility check flags sustained dark occlusion in these six daylight shots. It cannot certify composition, gait or anatomical quality. [Frame timing notes](../PERFORMANCE_BUDGET.md) cover a separate run.
