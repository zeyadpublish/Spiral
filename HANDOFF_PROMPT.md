# Master Handoff Prompt — Spiral Nightmares (for another AI using GitHub repo `zeyadpublish/Spiral`)

You are taking over development of **Spiral Nightmares**, a 3D co-op atmospheric horror puzzle-platformer in **Unity 6 LTS (URP 6000.7.1f1)** modeled closely on *Little Nightmares 3*, with my own original story, characters, and bosses.

Repository: `https://github.com/zeyadpublish/Spiral`
Before changing anything, read these files inside the repo:
- `GAME_DESIGN_DOC.md`
- `_acts/PROGRESS.md`
- `_acts/LN3_FULL_REVIEW.md`
- `_acts/REWORK_PLAN.md`
- `_acts/CGTRADER_FREE_MODELS.md` (6,532 free CGTrader listings)
- `_acts/OTHER_FREE_MAPS.md` (itch.io, Kenney, Quaternius, Poly Haven, OpenGameArt packs)
- `design_refs/main_menu_ui_reference.png` (Main Menu UI target)

---

## 1. Non-Negotiable Rules (Follow Strictly)
1. **Free 3D assets only — NO scratch modeling, NO primitives, NO gray models:**
   - Every visual 3D model and animation must come from free downloadable sources (CGTrader free models preferred, plus itch.io, Sketchfab free, Mixamo, Kenney, Quaternius, Poly Haven, OpenGameArt — any free 3D site for the best quality).
   - Zero visible engine primitives (cubes, planes, spheres, cylinders) in delivered levels.
   - Zero gray/untextured models — every single material slot on every mesh must have a real texture.
   - **Zero crosses anywhere** (no cross meshes, no objects with "cross" in the name).
   - When you obtain replacement 3D models, list the names of the models you are putting in.
   - If a non-map 3D model cannot be found free anywhere, give me a **Gemini Nano Banana prompt** so I can generate a photo of it and turn it into a 3D model myself.
2. **Maps & Bosses:**
   - Every act must have a **different map/environment** (distinct layout, color palette, fog, lighting, and assets), and every chapter must have completely different maps, statues, and assets.
   - **Chapter 1 Act 3 (`SN_Ch1_Act3_SunkenNecropolis.unity`) is APPROVED — keep it as-is.**
   - **Never make statues move as bosses.** Statues stay static decoration only. Right now unrigged `DOLL_ichimatsu.fbx` is a temporary placeholder enemy driven by `SNGiantDoll` / `SNBossFight`; I will upload custom Mixamo-animated bosses (and some maps) for you to swap in.
   - Leave the bow as it currently is (do not rework the bow-on-back/R2 mechanic).
3. **UI, Builds & Order of Work:**
   - Main Menu UI must match `design_refs/main_menu_ui_reference.png` and use the same background photo, built cleanly like a real engineer made it (no AI slop).
   - Finish all playable acts first, then opening story, UI rework, **Windows `.exe` build**, and **multiplayer (Netcode for GameObjects)** last.
   - Follow *Little Nightmares 3* structure and pacing closely ("typical copy paste" of pacing, scale, puzzles, chases, and horror feel) while keeping our own story, characters, and bosses.

---

## 2. Game Design, Camera, Locomotion & Horror Spec
- **Campaign scope:** 6 chapters × 4 acts × 8 rooms = 192 rooms, targeting **8+ hours (>= 480 min)** across 4 main chapters + 2 bonus Spiral chapters.
  - Ch1: **The Sunken Necropolis** (Sandstone ruins, viaducts, crypts, doll gravefield — Boss: The Giant Doll)
  - Ch2: **The Candy Factory** (Loading yard, conveyors, boiler shafts, cellars, vat hall — Boss: The Multi-Armed Overseer)
  - Ch3: **The Floating Carnevale** (Midway, big-top circus, mirror maze/backstage, ringmaster arena — Boss: The Ringmaster & The Dummy)
  - Ch4: **The Abandoned Institute** (Hospital/asylum entrance, hydrotherapy wards, padded corridors, mirror halls — Boss: The Elongated Hypnotist)
  - Ch5 (Bonus): **The Foundry of Hollows** (Foundry yard, smelting pits, hanging cages, clockwork gear hall — Boss: The Furnace Warden)
  - Ch6 (Bonus): **The Mirror Lighthouse & True Finale** (Flooded coastal town & docks, lighthouse stairs, lantern gallery, finale mirror room — Boss: The Reflected Shadow)
- **Act rhythm per chapter:** Act 1 Arrival → Act 2 Mechanisms (co-op puzzles) → Act 3 Gauntlet (stealth & chases) → Act 4 Boss & Mirror.
- **Camera & composition:**
  - Fixed cinematic 2.5D side diorama camera at 3/4 angle, moving slowly; player never controls camera.
  - Very wide shots where the two children are <5% of screen height — feeling tiny in a giant world is the core identity.
  - Large out-of-focus foreground framing elements for depth; running in depth toward/away from camera; close-ups only for story moments.
- **Children & locomotion (Timmy & Kaya / Mira & Ren — Archer with bow & Tinkerer with wrench):**
  - Slightly heavy, clumsy real-child walk/run; leaning forward on run; full-body climb; legs dangling when seated.
  - **Always face movement direction** — NO backward walking, NO strafing. Smooth small-radius turns. Posture scales with speed (walk, run, crouch/stealth, arms-out balance on narrow beams, slope lean).
  - **Soft wall sliding & channeling** — no bump recoil. Furniture channels movement; crouch gaps and under-object spaces are stealth routes.
- **Push & Pull rules:**
  - **Pushables have NO handle:** flat palms on panel, body leaning forward, one leg braced behind, head down, slow grind slower than walk speed. Partner stays free. Pushables double as mobile cover.
  - **Pullables HAVE handles** (hatch ring, drawer handle, plank end, rope loop): child leans back and uses body weight. Pulling while facing the object is the **only backward movement in the entire game**.
  - **UI prompt:** One tiny white hand icon on approach, which disappears once grabbed. Zero other HUD/highlights.
  - Most props (suitcases even with handles, chairs, beds, baskets, statues) are static scenery; placement teaches what moves.
- **Horror, lighting, sound & mirrors:**
  - **No combat.** Survive by hiding, freezing, sneaking, and fleeing. Threat comes from scale, fog, and stillness.
  - Each zone has **one dominant color**, fog everywhere, one practical light source; desaturated world while the children carry color.
  - Near silence, ambient sounds, child callouts instead of dialogue; wordless story (separation, reunion, quiet shared moments).
  - **Mirrors:** Real blurry mirror portals showing a soft/blurred view of the next act's world; children hold hands at mirrors before transitioning.

---

## 3. Full *Little Nightmares 3* Walkthrough Notes (4h40m video `https://youtu.be/NdxM4G-rUMI`)
- **Structure seen in LN3:**
  1. **Necropolis & Doll House (0:00–0:40):** Warm orange desert sun → dusty yellow doll house. Giant seated puppets, giant hand bursting through ceiling searching blindly, giant baby peering through walls using its eye as a spotlight, mirror portal.
  2. **The Institute (0:40–1:40):** Cold green fluorescent offices + industrial pipes, fans, machinery, hanging hooks, box on rails, TV room. Tall multi-armed matron sorting files, crawling giant with neck tube, multi-armed baby-doll tearing walls, giant mechanical claw in bone cavern.
  3. **The Carnival (1:40–2:16):** Blue-grey rain + warm string lights, tents, stalls, rollercoaster, boardwalk, stage, balloon flight bridge. Giant masked guests at a trough, mallet-wielding giant boardwalk chase, chained stage monster bursting from crate, TV watcher, old doll maker.
  4. **Balloon Ride & Asylum/Hospital (2:16–3:50):** Pale clinical green-grey padded cells, medical rooms, paper stacks. Dentist monster, fleshy plant spotlight, giant hand with eye in palm, lanky mannequin with eye-stalk (bow stuns it), giant baby-face boss with square glasses smashing walls (sprint toward camera), large doll woman in dress.
  5. **Flooded Coastal Town & Lighthouse (3:51–4:40):** Teal underwater fog, flooded town, docks, lighthouse, circular finale room with glowing spiral/eye shapes, glowing mirror, colossal pot-shaped entity with many glowing blue eyes → credits.
- **Co-op actions & puzzles to replicate:**
  - Hold hands & move together; combined weight lowers drawbridge; paired pry of suitcase/barricade; push heavy double doors & medical carts; boost partner to ledge & pull up; synchronised jump breaks trapdoor.
  - Wrench smashes brittle brick walls, turns cranks while partner rides moving platform, pries planks, hits switches, passes crank handle between kids.
  - Bow shoots distant switches/targets to drop crate bridges, ropes, or shadow shields; stuns mannequin; zipline across string lights.
  - Umbrella glide on vertical updrafts; hanging levers pulled by body weight; light/eye-beam tool shorts glowing eye-lights; seesaw catapult; swimming/diving & two-handed throwables in final chapter.
- **Chases to replicate:**
  - Giant hand searching after breaking ceiling; enraged giant chase through pipes & elevator updrafts; hallway chase with multi-armed boss tearing walls; chase across slowing debris/pills; boardwalk mallet chase; sprint toward camera from wall-smashing boss; coastal giant waking chase.

---

## 4. Technical Lessons Learned & Unity 6 Gotchas (Do Not Repeat These!)
1. **Unity 6 LTS (`6000.7.1f1`) batchmode & hangs:**
   - On Linux, stale `/dev/shm/mono.*` and `/dev/shm/sem.*` files cause "Insufficient shared memory" on subsequent Unity runs — move them aside before every batch run.
   - Always wrap Unity batchmode runs with `timeout 300`, always call `EditorApplication.Exit(0)` at the end, and wrap any callbacks in `try/catch` calling `EditorApplication.Exit(1)` so an exception never leaves Unity hanging.
   - **Never call `EditorSceneManager.OpenScene` during Play mode** (throws `InvalidOperationException` and hangs batchmode). Do structural verification + preview renders synchronously in **Edit mode** via `cam.Render()` into a `RenderTexture` (10x faster, zero hangs; see `Editor/SNCh3Verify.cs`).
   - Do not accept Unity Editor Software Terms in GUI; batchmode runs without it.
2. **Texture & material fixes:**
   - Palette-mapped packs (`CandyFactory`, `CartoonFactory`) **must have Mipmaps OFF and FilterMode = Point** in Unity, otherwise mip bleeding creates black dash artifacts.
   - Flat-color / vertex-color FBX packs (`WanderingFairSampler`, `CarnivalPack`, `CircusPack`) need their material/vertex colors **baked to PNG textures in Blender** first (already done in `Models/OtherMaps/CarnivalBaked`, `CircusBaked`, `_maps2/fair_baked`) so every material slot has a real texture and passes the 0-untextured-slots check.
3. **Scene file size & modularity:**
   - Don't lay thousands of tiny floor tiles (Ch2 scenes bloated to 32–44 MB each). Use larger scaled textured floor/wall meshes like `SNCh3CarnivalActsBuilder.cs` did (Ch3 scenes are only 1.0–5.1 MB each!).
4. **Asset pack notes:**
   - `Assets_Raw/CGTrader/UserPicks/Hospital_F07`: 76 FBX + 283 PNG textures, ready for Unity (used for Chapter 4).
   - `Assets_Raw/CGTrader/UserPicks/Post_apocalypse_kitbash_free`: only 1 building (`Fbx/12.fbx`), textures separate.
   - `Assets_Raw/CGTrader/UserPicks/Warehouse/FreePropWarehouse_VOL1`: UE 5.5 editor-only `.uasset` — cannot be converted with `umodel` or `CUE4Parse` without Unreal Engine.
   - Verified free packs already in `Assets_Raw/` and/or `UnityProject/Assets/`: itch.io (`AbandonedIndustrialSampler`, `CandyFactory`, `CarnivalPack`, `CartoonFactory`, `CircusPack`, `KenneyConveyorKit`, `LighthouseCoastPack`, `MillFloorSampler`, `WanderingFairSampler`, `WarehouseDeliveryKit`), Kenney (8 kits), Quaternius (5 packs), Poly Haven (4 modular sets), OpenGameArt (~14 packs).
5. **Existing Unity gameplay architecture (reuse this pattern):**
   - Look at `Editor/SNCh3CarnivalActsBuilder.cs`, `Editor/SNCh2CandyActsBuilder.cs`, and `Editor/SNCh3Verify.cs` for the exact component wiring: Timmy, Kaya, `MainCamera`, Mirror + `SNMirrorTransition`, gates, levers, pressure plates, pushables (no handle), pullables (with handle), 8 room markers per act, `SNGiantDoll` (patrol/search/chase), `SNBossFight` (3-phase boss + exit gate lock), and `EditorBuildSettings`.
   - Every act verification must pass: 0 CS errors, 0 missing scripts, 0 missing materials, 0 untextured material slots, 0 primitives, 0 cross-named objects/meshes, all pullables have handles, all gates valid, all mirrors chained, and visual inspection of `contact_sheet.png` (0 magenta, 0 black voids).

---

## 5. What To Do Next
1. Check `_acts/PROGRESS.md` and `UnityProject/Assets/SpiralNightmares/Scenes/` to see which chapters/acts are already built and verified.
2. Finish building and verifying any remaining acts across Chapters 2–6 (keeping Ch1 Act 3 untouched).
3. When I upload my custom Mixamo-animated bosses and any custom maps, swap out the `DOLL_ichimatsu` placeholders and wire the Mixamo animations cleanly.
4. Build the Opening Story, rework the Main Menu UI to match `design_refs/main_menu_ui_reference.png`, run the `PlaytimeAuditor` (>= 480 min, 0 primitives), then build the Windows `.exe` and add Netcode for GameObjects multiplayer last.

---

## 6. Final Snapshot at GitHub Push (Dec 22, 2026)
- **All 24 playable acts across Chapters 1–6 are built and in `EditorBuildSettings`:**
  - Ch1 (`SN_Ch1_Act1..4_SunkenNecropolis.unity`): intact, Act 3 approved.
  - Ch2 (`SN_Ch2_Act1..4_CandyFactory.unity`): built & verified (`_acts/ch2_preview/contact_sheet.png`, `verify.txt`).
  - Ch3 (`SN_Ch3_Act1..4_FloatingCarnevale.unity`): built & verified (`_acts/ch3_preview/contact_sheet.png`, `verify.txt`). Baked flat-color Carnival/Circus packs into `Models/OtherMaps/CarnivalBaked` & `CircusBaked`.
  - Ch4 (`SN_Ch4_Act1..4_AbandonedInstitute.unity`): built & verified (`_acts/ch4_preview/contact_sheet.png`, `verify.txt`), using `Hospital_F07`.
  - Ch5 (`SN_Ch5_Act1..4_FoundryOfHollows.unity`): built & verified (`_acts/ch5_preview/contact_sheet.png`, `verify.txt`).
  - Ch6 (`SN_Ch6_Act1..4_MirrorLighthouse.unity`): built & verified (`_acts/ch6_preview/contact_sheet.png`, `verify.txt`). Baked flat-color LighthouseCoast pack into `Models/OtherMaps/LighthouseCoastBaked`.
- **Main Menu UI (`SN_MainMenu.unity`):** Built by `Editor/SNMainMenuBuilder.cs` + `Scripts/UI/SNMainMenuController.cs` (127 objects, 0 missing scripts, `ScreenSpaceCamera` 1920×1080, `InputSystemUIInputModule`, 6 main buttons `[Continue, New Game, Chapter Select, Multiplayer, Settings, Quit]`, 24 chapter/act select buttons). Stopped right at 98% usage during `SNMainMenuBuilder.Verify()` (line 583 hit a small `NullReferenceException` when checking `EditorBuildSettings` before rendering `main_menu.png`) — fix line 583 in `SNMainMenuBuilder.cs`, render & visually verify `main_menu.png` against `design_refs/main_menu_ui_reference.png`, and ensure `SN_MainMenu.unity` is index 0 in `EditorBuildSettings`.
