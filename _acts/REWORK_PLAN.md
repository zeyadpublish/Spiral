# Spiral Nightmares rework plan (draft for Zeyad)

Written 22 Dec 2026, Dubai time. Nothing in the Unity project was changed for this plan.

## 1. Why "statues" move as bosses

Checked the four Chapter 1 act scenes and the scripts.

- No statue model is used as an enemy or boss. The jizo statue model (SpiralStatue_Jizo.fbx) is referenced 0 times in Acts 1-4, and the word "statue" does not appear in any of those scenes.
- The moving enemies and the boss are all the Ichimatsu doll model (DOLL_ichimatsu.fbx), scaled up and driven by the script SNGiantDoll. The script's own comment says the doll "is not rigged, so it moves as a stiff puppet: slow gliding steps with a small sway". So it slides and sways instead of walking with legs, which can look like a moving statue or exhibit.
- Where they are:
  - Act 1: a doll (Doll_R2_GB15) is placed as decoration, with no SNGiantDoll script, so it does not move.
  - Act 2: no doll enemies.
  - Act 3: three moving dolls: GiantDoll_Patrol_A3R2 (patrol), GiantDoll_Search_A3R4 (patrol), GiantDoll_Chase_A3R5 (dormant until the DollWake trigger starts a chase).
  - Act 4: GiantDoll_Boss, scale 7, controlled by SNBossFight (three phases: pull three case-locks, push the stone block onto the plate to drop the hanging weight and pin the doll, then reach the mirror).
- Fix that matches your request: keep statues as still decoration only. Replace the moving dolls with your custom animated bosses once you upload them. Until then the dolls stay as they are.

## 2. LN3 structure mapped to our chapters

The full LN3 review is in LN3_FULL_REVIEW.md. LN3 order: Necropolis and doll house, the Institute, the Carnival, asylum/hospital after a balloon ride, flooded coast and lighthouse.

| Our chapter (design doc) | Closest LN3 material to copy the structure from |
|---|---|
| 1 Sunken Necropolis | LN3 Necropolis: desert ruins, doll house, giant hand, giant baby, mirror portal |
| 2 Candy Factory | LN3 Institute industrial parts: pipes, fans, machinery, hanging hooks, box on rails, TV room |
| 3 Floating Carnevale | LN3 Carnival: rain, string lights, tents, stalls, coaster, mallet chase, stage, balloon |
| 4 Abandoned Institute | LN3 Institute offices plus asylum: paper stacks, matron, padded cells, medical rooms, doll woman |
| 5 Foundry of Hollows | LN3 industrial shafts, gears, hanging cages, plus the meat-hook and pipe areas |
| 6 Mirror Lighthouse | LN3 flooded coast, docks, lighthouse, many-eyed entity, glowing mirror room, credits |

LN3 pacing to copy: each chapter is one big themed place made of connected rooms; arrival and exploration, then mechanisms and co-op puzzles, then stealth and chases, then a boss or big threat and a mirror/transition to the next place. Our story, characters (Mira and Ren, the Archer and the Tinkerer) and bosses stay ours.

## 3. A different map for every act (proposal)

Chapter 1 keeps Act 3 as it is. Acts 1, 2 and 4 of Chapter 1 would get their own maps only if you want; you said Act 3 is good.

| Chapter | Act 1 Arrival | Act 2 Mechanisms | Act 3 Gauntlet | Act 4 Boss and Mirror |
|---|---|---|---|---|
| 1 Necropolis | Desert canyon and cliff ruins | Sunken crypt and pump halls | Doll gravefield and chase (kept) | Mirror hall of glass cases |
| 2 Candy Factory | Factory loading yard and halls | Conveyor and boiler rooms | Cellars and pipe shafts | Overseer's vat hall |
| 3 Carnevale | Carnival grounds and booths | Big-top circus tent | Airship decks | Puppet workshop and stage |
| 4 Institute | Asylum entrance and offices | Hydrotherapy wards | Padded corridors and chase | Mirror halls |
| 5 Foundry | Foundry yard and warehouses | Smelting pits | Hanging cages | Clockwork gear hall |
| 6 Lighthouse | Flooded coastal town and docks | Lighthouse base and stairs | Lantern gallery climb | Mirror room of the finale |

## 4. Free map candidates (shortlist, nothing downloaded)

Licences are as listed by the Sketchfab public search API (downloadable models only). Non-commercial licences were left out. Check each page before use; "Free Standard" is Sketchfab's own free licence.

Chapter 1 Necropolis
- Ancient Ruins (Modular), CC Attribution: https://sketchfab.com/3d-models/none-c277e5acad5849bc913e76d3fdbf32a3
- Temple Ruins Asset Pack, CC Attribution: https://sketchfab.com/3d-models/none-d1e25cdbe51e467a87baf94ead0afa63
- Ancient Ruins, Lost World Temple, CC Attribution: https://sketchfab.com/3d-models/none-597776bb09e940e8892a88c2cedb5dd6
- Brockley Hill Station Viaduct Ruin, CC Attribution: https://sketchfab.com/3d-models/none-343b80b27aba4ae2b4665b89e9b0b132

Chapter 2 Candy Factory
- Abandoned Factory Hall Scan, CC Attribution: https://sketchfab.com/3d-models/none-b7866279b7224c48a31b85fe7cedae59
- Unreal Tournament Outpost 23 Boiler Room, CC Attribution: https://sketchfab.com/3d-models/none-17f1b30df2c34518b7cb9e349055b7c4
- BOILER & MIXER ROOM, CC Attribution: https://sketchfab.com/3d-models/none-1ebb94f8a9114deca60776992fa980af
- Wine cellar, CC Attribution: https://sketchfab.com/3d-models/none-92ae1407e16b432ca053aa6b99bf8020
- old toy factory map, CC Attribution (low popularity): https://sketchfab.com/3d-models/none-2a67d2eec68540648e7c79f9f25d6e47
- CGTrader Candy Factory listing (price not checked): https://www.cgtrader.com/3d-models/architectural/decoration/candy-factory
- No free candy-themed factory map was found; factory, boiler and cellar maps would need candy props added.

Chapter 3 Floating Carnevale
- Carnival (environment), CC Attribution: https://sketchfab.com/3d-models/none-24ee5d6d930b499094e23b6e94f08714
- Creepy Circus Tent, CC Attribution: https://sketchfab.com/3d-models/none-54687a3046db4aa28978443d1740cd88
- Circus Tent, CC Attribution: https://sketchfab.com/3d-models/none-8908c5144b9349c4a98c89895bd3c26a
- Airship Port, CC Attribution: https://sketchfab.com/3d-models/none-f39ae98b98c04baca1fdbdfebdea47d4
- Airship restaurant, Lunapark, CC Attribution: https://sketchfab.com/3d-models/none-a7a6b1113a624e3b957c67d05dfe3e89
- Amusement park game attractions pack, Free Standard: https://sketchfab.com/3d-models/none-1fc28a3b9b674450b8dc9bc9c34217f2
- No free puppet workshop map was found in this search.

Chapter 4 Abandoned Institute
- Riverview Mental Hospital (Abandoned): https://sketchfab.com/3d-models/riverview-mental-hospital-abandoned-d4b3840 (licence not checked)
- Abandoned Hospital: part one, CC Attribution: https://sketchfab.com/3d-models/none-8461ff4cbf23429ebbc49388305a8b9d
- Abandoned Hospital: part two, CC Attribution: https://sketchfab.com/3d-models/none-c4c2546533fd4ee2a87ddd642f33f446
- Abandoned Hospital: part three, CC Attribution: https://sketchfab.com/3d-models/none-87554eadc3cb4d30be33cbd4fbdc19b3
- Hospital hall, Free Standard: https://sketchfab.com/3d-models/none-053b05a772a346a2bd3678a4dea89f75
- itch.io Abandoned Horror Hospital pack: search result only, licence not checked.

Chapter 5 Foundry of Hollows
- The Foundry, CC Attribution: https://sketchfab.com/3d-models/none-b1d78fffc0d543c5b58395cc8859e297
- Abandoned Warehouse, Interior Scene, CC Attribution: https://sketchfab.com/3d-models/none-1d5285f2e0fd4211a27c8042496d5959
- Abandoned Warehouse, CC Attribution: https://sketchfab.com/3d-models/none-698a34300af34095ac6593f348585daa
- Chains And Cages (game), CC Attribution: https://sketchfab.com/3d-models/none-f3304d7706384983b8c6f635fbb370ed
- Clockwork, CC Attribution: https://sketchfab.com/3d-models/none-cba0fdd0720d464ba19a678d0c8d1dd5

Chapter 6 Mirror Lighthouse
- The Lighthouse by cotman sam: https://sketchfab.com/3d-models/the-lighthouse-1a85945dd2a840f594bf6cb003176a54 (licence not checked)
- Hirtshals lighthouse interior, CC Attribution-ShareAlike: https://sketchfab.com/3d-models/none-02645b49503c40f7bd6941d683cd789f
- Flooded Belfry v2, CC Attribution: https://sketchfab.com/3d-models/none-6656a6757ac542e189b5e95f0c81d64f
- Modular Apocalyptic Water Settlement, CC Attribution: https://sketchfab.com/3d-models/none-83f61cfa875a4c2eb78b485f98f14e9c
- Dock Pier, CC Attribution: https://sketchfab.com/3d-models/none-9528bbe1ecb04ea8bae283c773e1fcb5

Notes: Sketchfab links above with "none-" in them come from the API and open the model by its id. Several candidates are 3D scans with very high polygon counts and will need cleanup. You said you will also bring maps yourself.

## 5. Next steps

1. You choose or approve maps per act (or send your own).
2. You upload the custom animated bosses; they replace the moving dolls, and statues stay still decoration.
3. Rebuild one act at a time with its own map, statues and assets, keeping Act 3 as it is, then record and wait for your OK before any GitHub push.
4. Opening story is still queued.
