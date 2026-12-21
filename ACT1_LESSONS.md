# Act 1 lessons (written 2026-12-21 11:05 PM Dubai)

Apply these from the start of every later act so the same mistakes are not repeated.

1. **Bow placement.** The bow ended up on the red-haired child (Kaya) instead of the hooded Archer (Timmy). Check which character is which by render, not by object name, and confirm on frames who carries the bow. (Zeyad later said to leave the bow as it is.)
2. **Gray / untextured models.** Plain gray boxes, crates, pedestals, blocky tombs and a gray mausoleum stayed in the scene for a long time. Before recording, list every renderer and flag any material with no base texture or a flat gray color.
3. **Crosses.** No crosses anywhere, including cross-shaped windows on mausoleum/crypt models and cross headstones (e.g. OG_Headstone_Cross). Check each downloaded graveyard model for crosses before placing it. In the gb15r frames (f_00760-f_00850) a gray mausoleum on the right still shows a cross-shaped side window. It was not fixed because Act 1 work was stopped at 11:02 PM.
4. **Crates / boxes.** Plain boxes and crates must be replaced with good textured crate models (wooden crate stacks), not recolored cubes.
5. **Torches / candles / lanterns.** Plain candles and torches, and lantern parts with no texture, must be replaced with textured downloaded models.
6. **Props.** The foreground skeleton prop and the small pale doll needed better textured models or removal. Replace weak props early.
7. **Black empty space.** Frames showed black voids beyond walls/roofs. Fill backgrounds (walls, distant geometry, fog) so no black empty areas show.
8. **Roof holes.** Gaps in roofs showed through to black. Close holes or cover them with textured geometry.
9. **Glitches.** Flicker, broken textures, dark speckles (headstone inscription decals with bad alpha), and untextured decals. Inspect frames for these.
10. **Mirror.** The mirror must show a blurry reflection of the next world. Earlier versions showed a pale blur with no clear next world, later ones showed the next world but fairly sharp. The blur radius was under ~3 texels. Use a strong enough blur that it is clearly blurry while the next world stays recognizable.
11. **Hand-holding entry.** The two children must hold hands and walk into the mirror together, like Little Nightmares 3, and the clasp must be clearly visible from the gameplay camera (not hidden behind a body, bag or pillar).
12. **Opening story.** It comes before gameplay and uses only downloaded textured models and animations.
13. **Repeated full re-recordings.** Many full Act 1 recordings (gb15a through gb15r, ~3180 frames each) were used for checks and burned a lot of usage. Use snapshot sheets of key frames for checks, and record one full take per act only when it is ready.
14. **Sources.** Use the best free textured models from any free 3D model website. Record each source URL in ASSET_MANIFEST.md. No scratch modeling, no visible primitives. If a needed non-map model cannot be found, write a Gemini Nano Banana prompt instead of inventing it.
15. **Do not push to GitHub** until Zeyad approves.

## Zeyad's review of the 11:02 PM Act 1 recording (11:06 PM Dubai)
He accepted Act 1 with these remaining issues. Note them, do NOT fix them, and keep Act 1 as it is:
- Some glitches on the floor.
- Some displacement.
- 2 or 3 bad models.
Avoid these in every later act: no floor glitches, no displaced or misplaced objects, and no weak models.
