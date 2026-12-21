# PROGRESS TRACKER

Status as of 2026-12-21 00:56 (UTC+4): Phase 1 step 2 built and verified on the Grok Bot Linux box. Phase 1 step 1 downloads were done on the box after the user said "download them yourself".

Phase 0 notes:
- Blender MCP re-tested: port 9876 listening (Blender pid 10007); MCP handshake OK, get_scene_info returned the default scene.
- Unity GUI editor shows a "Unity Editor Software Terms" dialog (updated Nov 17, 2026) that must be accepted by the user; not accepted on the user's behalf. Batchmode is unaffected.
- The MCP package skips auto-connect in batchmode unless UNITY_MCP_ALLOW_BATCH is set. The connected editor runs in batchmode with that variable.
- /dev/shm was 1 GiB and Unity's data store needs 1 GiB shared memory, so the first project creation aborted; /dev/shm was remounted to 2 GiB (resets if the box restarts).
- Phase 1 not started; no Mixamo/Sketchfab assets downloaded.

## Phase 0 — Setup
- [x] Hardware audit (no GPU / llvmpipe software rendering, 8 vCPU Xeon, 15.6 GiB RAM, 122 GB free on /, 119 GB free on /workspace)
- [x] Engine decision locked: **Unity 6 LTS (URP)**
- [x] Blender installed — 5.3.1 at `/home/box/apps/blender-5.3.1-linux-x64/`
- [x] Unity 6 LTS editor installed — 6000.7.1f1 at `/home/box/apps/unity-6000.7.1f1/`
- [x] **Unity license activated** — Unity Personal (via Unity Hub sign-in by the user); batchmode launches exit 0
- [x] Blender MCP add-on installed and enabled (`~/.config/blender/5.3/scripts/addons/blender_mcp.py`)
- [x] Blender MCP connection tested — port 9876 listening; MCP client handshake + `get_scene_info` returned the scene
- [x] MCP for Unity server installed and running on `http://127.0.0.1:8080/mcp` (MCP initialize OK)
- [x] MCP for Unity to Unity Editor bridge — CONNECTED. Editor package com.coplaydev.unity-mcp 10.3.1-beta.13 added from local clone _install/unity-mcp/MCPForUnity. Editor (batchmode, UNITY_MCP_ALLOW_BATCH=1) logged "MCP-FOR-UNITY: Session connected"; server resource mcpforunity://instances returned instance_count 1 (UnityProject@07b2ca577c1e2e56, Unity 6000.7.1f1, connected 21:23 Dubai time); manage_scene load + get_hierarchy on Assets/Scenes/SampleScene.unity succeeded through the bridge.
- [x] Unity project created (URP) — /workspace/spiral-nightmares/UnityProject, template Universal 3D / URP Blank (com.unity.template.urp-blank-17.3.2), Unity 6000.7.1f1. Kept in a subfolder so the root tracker files, Assets_Raw/ and the planned root folders stay untouched.
- [x] Project packages resolved: Input System 6.7.0, URP 17.7.0, Splines 2.9.2, Cinemachine 6.7.0 (built-in Unity 6.7 package; manifest asks for 3.1.8), Netcode for GameObjects 3.3.1, AI Navigation 2.0.17, MCP for Unity 10.3.1-beta.13. 0 compile errors.
- [x] Folder tree created: `Assets_Raw/Mixamo/`, `Assets_Raw/Sketchfab/Core/`, `Assets_Raw/Sketchfab/Chapter1..6/`, `Models/`, `Animations/`, `Scripts/`, `Prefabs/`, `Scenes/`
- [x] `GAME_DESIGN_DOC.md`, `ASSET_MANIFEST.md`, `PROGRESS_TRACKER.md` written

## Phase 1 — Core starter pack + co-op vertical slice
- [x] Phase 1 asset download manifest sent — `PHASE1_ASSET_MANIFEST.md`
- [x] itch.io free starter assets downloaded into `Assets_Raw/itchio/Core/` — 13 archives
- [x] Mixamo and Sketchfab downloads received — downloaded on the box per the user's "download them yourself": Timmy + Kaya, 27 animation FBX, Sketchfab Magic Mirror and DarkTemple
- [x] Assets processed in Blender (via Blender MCP) — characters checked (Timmy 1.61 m, Kaya ~2.0 m, Mixamo rigs); DarkTemple scaled to ~12 x 14 m and upright; mirror and itch.io props scaled to metres; `Carry_Move` made in place (it had no In Place option, 1.53 m root travel removed). Output in `Models/` and `Animations/`, copied to `UnityProject/Assets/SpiralNightmares/`
- [x] Assets imported into Unity — characters Humanoid and valid; 27 clips imported as Humanoid with root motion baked into pose; map and props imported with textures
- [x] Mixamo animator — `SN_Character.controller` with 23 states referencing all 27 clips. Phase 1 motor drives idle/walk/run/crouch/jump/fall/land/carry/push/pull/aim/shoot/pickup/throw/death; sneak, crouch-to-stand, ledge/ladder climb, hanging, bow equip/draw and running jump are in the controller but not yet driven by gameplay
- [x] Core physics / platforming — CharacterController motor `SNPlayerMotor` (walk, run, crouch, jump, fall, glide hook), interaction `SNInteractor` (pick up / carry / throw, push crate/cart, use lever/valve)
- [x] Co-op — `SNCoopSession` local co-op (P2 keyboard on Kaya) and `SNNetworkPlayer` with Netcode for GameObjects host start
- [x] Solo AI companion — `SNCompanionAI` follows the archer (run-to-catch-up / follow / wait)
- [x] Level streaming — `SNLevelStreamer` loads/unloads additive `SN_Phase1_StreamAnnex` by distance/trigger
- [x] `PlaytimeAuditor` built — runtime playtime recording plus editor audit `Logs/PlaytimeAuditor_Phase1.json`
- [x] Screenshots + Play Mode verification — Play Mode test 24/24 PASS (2026-12-21 00:54 UTC+4), report `Logs/PlayModeTest_Phase1.txt`. Unity renders (OpenGL Core on Xvfb, software GL): `Screenshots/unity_phase1_final_temple_play.png`, `Screenshots/unity_phase1_final_characters_close.png`, `Screenshots/unity_phase1_final_annex_streamed.png`
- [x] Phase 1 Auditor PASS — zero visible primitives PASS (0 of 71 visible renderers), no missing scripts, both characters Humanoid, 27 clips in controller

Phase 1 fixes made during step 2:
- Pickup colliders were sized in world units on scaled roots, so bottle/umbrella/flashlight fell through the floor. Colliders are now fitted in local space.
- Throw input was cleared by the motor before the interactor read it.
- Push used the vertical-only velocity, so crates never moved.
- CharacterController minMoveDistance set to 0 (batch frames are ~1 ms).
- Characters rendered plain white: Mixamo textures were lost on embedded FBX materials; they now live in external material assets.
- Streamed annex showed pale patches: Mossback `MR_MossGrown` had no albedo; the pack albedo is assigned via external materials, and hanging moss uses alpha clipping.
- Known notes: Walk clip is "Walking With A Swagger"; `Jump_Running` is the same motion as `Jump`; no Mixamo glide clip exists (Hanging Idle used); Spiral Statue uses the itch.io Jizo stand-in. Online co-op was only tested as a local host start, not with two machines. Keyboard play by a person was not tested; the Play Mode test drives input through the external-input path.

## Phases 2–7 — Chapters (4 acts each, 8 rooms per act)

### Chapter 1
- [ ] Act 1 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 2 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 3 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 4 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Chapter 1 complete

### Chapter 2
- [ ] Act 1 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 2 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 3 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 4 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Chapter 2 complete

### Chapter 3
- [ ] Act 1 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 2 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 3 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 4 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Chapter 3 complete

### Chapter 4
- [ ] Act 1 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 2 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 3 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 4 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Chapter 4 complete

### Chapter 5 — The Foundry of Hollows (Bonus)
- [ ] Act 1 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 2 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 3 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 4 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Chapter 5 complete

### Chapter 6 — The Mirror Lighthouse & True Finale (Bonus)
- [ ] Act 1 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 2 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 3 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Act 4 (8 rooms): planned · assets received · Blender processed · assembled · Auditor PASS
- [ ] Chapter 6 complete

## Phase 8 — Menus, lobby, performance, final build
- [ ] Main menu (live 3D diorama)
- [ ] Main + Bonus chapter select
- [ ] Solo/Co-op lobby UI
- [ ] Settings, Pause, Credits
- [ ] Secret epilogue unlock
- [ ] LODs, occlusion culling, lighting bake
- [ ] Audio pass
- [ ] Full-campaign Auditor PASS (>= 480 minutes)
- [ ] Zero-Primitive PASS (full campaign)
- [ ] Standalone build verified
