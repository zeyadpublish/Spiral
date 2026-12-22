# Acts progress (updated 1:12 AM Dubai, Dec 22)

## Done
- Act 1: unchanged (scene last saved 10:39 PM Dec 21).
- Acts 2-4 scene fixes (before the recordings): Act 1 backdrop copied in (no black empty space), DividerUpper hidden, Foreground_OutOfFocus hidden, broken Water_ layers hidden, Act 2 small crypt swapped to HK_crypt (GB_Crypt_A2R4), mirror transition added to Acts 2-4, each mirror shows the next act's world.
- No cross models in Acts 1-4.
- Act 2 full recording: _acts/rec/Ch1_Act2_take1.mp4 (183 s, 5,500 frames). All gameplay checks pass; only the bow check fails (bow left as Zeyad asked).
- Act 3 full recording: _acts/rec/Ch1_Act3_take1.mp4 (145 s, 4,341 frames). 9 checks pass, only bow fails. Frames: textured rooms, giant dolls, no black empty space seen, no gray models seen. Mirror shows the next world softly; children hold hands at the mirror (f4225).
- Act 4: SN_NextWorld_Act4.png blurred more (extra Gaussian 7) at 12:42 AM before recording. Previous version in _acts/nw_backup2/.
- Act 4 full recording: _acts/rec/Ch1_Act4_take1.mp4 (313 s, 9,384 frames). 10 checks pass (boss phases, gate, rooms, mirror), only bow fails. Children hold hands at the mirror (f9260). Mirror is still only softly blurred; the next world stays readable.
- Review sheets: _acts/rec/a3_sheet.png, a3_mirror.png, a4_sheet.png, a4_mirror.png.

## Notes from frames
- Mirror blur: Acts 2-4 mirrors show the next world but are hazy, not strongly blurry. Making them blurrier would change the shared mirror shader/script (also used by Act 1) or need re-recording, so left as is.
- Act 4 boss hall has a long dark channel in the floor (looks like a designed drain, dark inside).

## Left
- Later chapters (2-6): no scenes and no downloaded assets exist yet (Assets_Raw/Sketchfab/Chapter2-6 are empty). Building them means sourcing models and building 8 rooms per act.
- Opening story (queued).

## Chapter 2 - Candy Factory, Acts 1-4 (updated 11:40 AM Dubai, Dec 22)
Built and batch-verified (builder: UnityProject/Assets/SpiralNightmares/Editor/SNCh2CandyActsBuilder.cs, verifier: SNCh2Verify.cs):
- SN_Ch2_Act1_CandyFactory.unity - Arrival: loading yard & candy halls, warm pink-slate dusk. Gates 5, levers 3, plates 3, pushables 4, pullables 1. Mirror -> Act 2.
- SN_Ch2_Act2_CandyFactory.unity - Mechanisms: conveyor & boiler rooms, caramel amber. Gates 5, levers 3, plates 3, pushables 3, pullables 1. Mirror -> Act 3.
- SN_Ch2_Act3_CandyFactory.unity - Gauntlet: cellars & pipe shafts, cold dark blue-grey. 3 giant dolls (patrol, search, chase wake), push 1, pull 1, lever gate. Mirror -> Act 4.
- SN_Ch2_Act4_CandyFactory.unity - Boss & Mirror: Overseer's vat hall, deep cherry. SNBossFight 3-phase (3 pull locks, push block, plate), exit gate locked by boss, final mirror (end of chapter).
- All 4: Timmy, Kaya, camera, mirror + transition, 8 room markers, 0 missing scripts/materials, 0 untextured slots, 0 cross-named objects, all in EditorBuildSettings.
- Previews: _acts/ch2_preview/ (start/mid/mirror per act, act4_boss_*, contact_sheet.png), verify.txt.
- Chapter 1 scenes md5 unchanged. Nothing pushed to GitHub.
- Known: Act 3/4 boss figures are the Ichimatsu doll placeholders until Zeyad's custom bosses arrive; Act 4 boss hall is fairly sparse; divider walls are dark.

## Chapter 3 - Floating Carnevale, Acts 1-4 (updated 11:50 AM Dubai, Dec 22)
Built and batch-verified in edit mode (builder: UnityProject/Assets/SpiralNightmares/Editor/SNCh3CarnivalActsBuilder.cs, verifier: SNCh3Verify.cs, cam.Render to RenderTexture, no play mode):
- SN_Ch3_Act1_FloatingCarnevale.unity - Arrival: Ticket Plaza & Midway, twilight indigo-gold, dirt fair-row floor, booths, stalls, carousel, ferris wheel backdrop. Gates 5, levers 3, plates 3, pushables 4, pullables 1. Mirror -> Act 2. 5.1 MB.
- SN_Ch3_Act2_FloatingCarnevale.unity - Mechanisms: Big Top & Clockwork Rides, warm crimson-amber, cobble floor, big tops, lion cages, trapeze. Gates 5, levers 3, plates 3, pushables 3, pullables 1. Mirror -> Act 3. 1.0 MB.
- SN_Ch3_Act3_FloatingCarnevale.unity - Gauntlet: Mirror Maze & Backstage Tents, eerie teal-violet, slab floor, mirror maze fronts. 3 giant dolls (patrol, search, chase wake), push 1, pull 1, lever gate. Mirror -> Act 4. 1.6 MB.
- SN_Ch3_Act4_FloatingCarnevale.unity - Boss & Mirror: Ringmaster's Arena, deep oxblood-gold. SNBossFight (3 cage-lock pullables, push ball, plate), exit gate locked by boss, final mirror (end of chapter). 1.4 MB.
- All 4: Timmy, Kaya, MainCamera, mirror + SNMirrorTransition, 8 room markers, all pullables have handles, 0 missing scripts/materials, 0 untextured material slots, 0 primitives, 0 cross-named objects/meshes, all in EditorBuildSettings. Previews: 0 magenta, 0 black pixels.
- The already-imported Carnival and Circus packs (flat colours) were re-baked locally with Blender so their own colours are stored in textures (Models/OtherMaps/CarnivalBaked, CircusBaked). No new downloads.
- Chapter 1 and Chapter 2 scenes md5 unchanged. Nothing pushed to GitHub.
- Previews: _acts/ch3_preview/ (start/mid/mirror per act, act4_boss, contact_sheet.png, verify.txt).
- Known: Act 1 dirt floor and Act 3 slab floor look fairly plain/flat; dolls are Ichimatsu placeholders; Act 2 and Act 4 share the cobble texture (different tint).

## Chapter 4 - Abandoned Institute / Hospital, Acts 1-4 (updated 11:55 AM Dubai, Dec 22)
Built and batch-verified in edit mode (builder: UnityProject/Assets/SpiralNightmares/Editor/SNCh4InstituteActsBuilder.cs, verifier: SNCh4Verify.cs, cam.Render to RenderTexture, no play mode). 2 Unity runs total. Uses only the already-imported Hospital F07 pack (dollhouse cutaway meshes from SN_Test_Hospital) plus the shared Lever, MagicMirror_Portal and PolyHaven iron gate. No new downloads.
- SN_Ch4_Act1_AbandonedInstitute.unity - Arrival: Asylum Entrance & Offices, corridor + ward wings, pale clinical green-grey. Gates 5, levers 3, plates 3, pushables 4, pullables 1. Mirror -> Act 2. 3.4 MB.
- SN_Ch4_Act2_AbandonedInstitute.unity - Mechanisms: Hydrotherapy & Medical Wards, ward halls only (moved forward, open to camera), cold fluorescent cyan-slate. Gates 5, levers 3, plates 3, pushables 3, pullables 1. Mirror -> Act 3. 2.3 MB.
- SN_Ch4_Act3_AbandonedInstitute.unity - Gauntlet: Padded Corridors & Basement Wards, corridor only, sickly olive-ochre dim. 3 giant dolls (patrol, search, chase wake), push 1, pull 1, lever gate. Mirror -> Act 4. 2.9 MB.
- SN_Ch4_Act4_AbandonedInstitute.unity - Boss & Mirror: The Hypnotist's Mirror Hall, corridor + wards, deep surgical crimson-teal. SNBossFight (3 cabinet-lock pullables, push crash cart, plate), exit gate locked by boss, final mirror (end of chapter). 3.0 MB.
- All 4: Timmy, Kaya, MainCamera (camera on the open +Z side of the hospital set), mirror + SNMirrorTransition, 8 room markers, all pullables have handles, 0 missing scripts/materials, 0 untextured material slots, 0 primitives, 0 cross-named objects/meshes/materials, all in EditorBuildSettings. Previews: 0 magenta, ~0 black pixels.
- Chapter 1, 2, 3 and SN_Test_Hospital scenes md5 unchanged. Nothing pushed to GitHub.
- Previews: _acts/ch4_preview/ (start/mid/mirror per act, act4_boss, contact_sheet.png, verify.txt).
- Known: dolls/boss are Ichimatsu placeholders; the gaps between ward wings and the foreground floor read fairly plain; Act 3 corridor is narrow so the giant dolls fill it; no play-mode playthrough was run (edit-mode structural checks only).

## Chapter 5 - Foundry of Hollows, Acts 1-4 (updated 12:00 PM Dubai, Dec 22)
Built and batch-verified in edit mode (builder: UnityProject/Assets/SpiralNightmares/Editor/SNCh5FoundryActsBuilder.cs, verifier: SNCh5Verify.cs, cam.Render to RenderTexture, no play mode). 3 Unity runs (run 2 and 3 fixed the Act 2 back wall: the AIK brick shutter piece is an open door frame, replaced by solid derelict mill wall panels). Uses only the already-imported foundry packs from SN_Test_Foundry (MillFloor, Facade, AIK, OGAIndustrial, Warehouse, CartoonFactory, PolyHaven) plus the shared Lever, MagicMirror_Portal and PolyHaven iron gate. No new downloads. PolyHaven modular_pipes_1k avoided (it has crossover pipe meshes).
- SN_Ch5_Act1_FoundryOfHollows.unity - Arrival: Foundry Yard & Warehouses, brick facades, containers, pallet racks, forklift, dusty soot-amber dusk. Gates 5, levers 3, plates 3, pushables 4, pullables 1. Mirror -> Act 2. 3.5 MB.
- SN_Ch5_Act2_FoundryOfHollows.unity - Mechanisms: Smelting Pits & Conveyor Bays, mill wall, smelting tanks, conveyors, anvil, drill press, molten orange-iron glow. Gates 5, levers 3, plates 3, pushables 4, pullables 1. Mirror -> Act 3. 3.5 MB.
- SN_Ch5_Act3_FoundryOfHollows.unity - Gauntlet: Hanging Cages & Pipe Catwalks, mill walls, back catwalk, hanging roll cages, pipe runs, cold slag-slate & steel-blue. 3 giant dolls (patrol, search, chase wake), push 1, pull 1, lever gate. Mirror -> Act 4. 2.3 MB.
- SN_Ch5_Act4_FoundryOfHollows.unity - Boss & Mirror: The Furnace Warden's Clockwork Gear Hall, giant wall gears, furnace tanks, deep ember-crimson. SNBossFight (3 cage-lock pullables, push roll cage, plate), exit gate locked by boss, final mirror (end of chapter). 3.2 MB.
- All 4: Timmy, Kaya, MainCamera, mirror + SNMirrorTransition, 8 room markers, all pullables have handles, 0 missing scripts/materials, 0 untextured material slots, 0 primitives, 0 cross-named objects/meshes/materials, all in EditorBuildSettings. Previews: 0 magenta, 0 black pixels.
- Chapter 1, 2, 3, 4 and test scenes md5 unchanged (37 files). Nothing pushed to GitHub.
- Previews: _acts/ch5_preview/ (start/mid/mirror per act, act4_boss, contact_sheet.png, verify.txt).
- Known: dolls/boss are Ichimatsu placeholders; Act 2 back wall is dark; Act 3 is dim and fairly sparse; pullable handles are child transforms on hand trucks / pallet jacks / roll cages; no play-mode playthrough was run (edit-mode structural checks only).

## Chapter 6 - Mirror Lighthouse & True Finale, Acts 1-4 (2026-12-22, ~12:10 PM Dubai)
- SN_Ch6_Act1_MirrorLighthouse.unity - Arrival: Flooded Coastal Town & Docks, village houses, cobbled quay, Kenney boats, quay lamps, cold blue-slate mist. Gates 5, levers 3, plates 3, pushables 4, pullables 1. Mirror -> Act 2. 3.9 MB.
- SN_Ch6_Act2_MirrorLighthouse.unity - Mechanisms: Lighthouse Base, Piers & Storm Locks, wooden pier deck, tall lighthouse, breakwater rocks, village houses, stormy teal-emerald. Gates 5, levers 3, plates 3, pushables 4, pullables 1. Mirror -> Act 3. 2.1 MB.
- SN_Ch6_Act3_MirrorLighthouse.unity - Gauntlet: Lantern Gallery & Flooded Causeway, cliff wall, signal lamp posts, small lighthouses, sea rocks, eerie abyssal indigo-amber. 3 giant dolls (patrol, search, chase wake), push 1, pull 1, lever gate. Mirror -> Act 4. 2.1 MB.
- SN_Ch6_Act4_MirrorLighthouse.unity - Boss & Mirror: The Reflected Shadow's Finale Mirror Room, fort walls, stone columns, standing mirrors, cobble floor, moonlit silver-violet & obsidian. SNBossFight (3 reflection-lock pullables, push crate, plate), exit gate locked by boss, true-finale mirror (end of chapter). 2.6 MB.
- All 4: Timmy, Kaya, MainCamera, mirror + SNMirrorTransition, 8 room markers, all pullables have handles, 0 missing scripts/materials, 0 untextured material slots, 0 primitives, 0 cross-named objects/meshes/materials, all in EditorBuildSettings. Previews: 0 magenta, ~0 pure black pixels.
- Models used (already imported, nothing downloaded): KenneyCoast (water, dock-side, dock-corner, boats, buoy, ship-small), Village (houses, Floor_UnevenBrick, Prop_Crate, Prop_Wagon, fence), Pier (pier sections/planks), PolyHaven (coastal cliffs, coast rocks, rock face, dutch ship, fort, iron gate), LighthouseCoastBaked (new copy of LighthouseCoast: flat colours baked to PNG textures, UVs unwrapped) - lighthouse_tall, lighthouse_small, signal_lamp_post, sea_rock_large/small, cliff_chunk, sea_stack, lobster_crate, anchor, fishing/row boats, nets, bollards, life ring, fog horn, telescope, driftwood, kelp; KN_column_large; Lever and MagicMirror_Portal props.
- Fixed after first build: LighthouseCoast keeper_house / beach_hut / treasure_chest roofs and lids rendered pure black (degenerate UVs) -> replaced by village houses, rock faces and crates/wagons. KenneyCastle ground is a flat palette swatch -> Act 4 floor switched to village cobbles.
- Chapter 1-5 scenes, test scenes and earlier editor scripts md5 unchanged (157 files). Nothing pushed to GitHub.
- Previews: _acts/ch6_preview/ (start/mid/mirror per act, act4_boss, contact_sheet.png, verify.txt). Builder: Editor/SNCh6LighthouseActsBuilder.cs, verifier: Editor/SNCh6Verify.cs.
- Known: dolls/boss are Ichimatsu placeholders; Act 3 is dim by design; pullable handles are child transforms on wagons/lobster crates; no play-mode playthrough was run (edit-mode structural checks only).
