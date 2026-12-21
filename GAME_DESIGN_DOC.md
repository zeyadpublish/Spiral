# GAME DESIGN DOC — Spiral Nightmares (working title)

> Phase 0 capture from the project brief. Room-by-room blueprints are planned one Act at a time in later phases; the chapter plan below is taken from the brief.

## 1. Concept
- Complete, playable **3D co-op atmospheric horror puzzle-platformer** modeled on the physics, mechanics, tone, boss design and story structure of *Little Nightmares 3*.
- Modes: co-op (two playable children) and Solo with an AI companion.
- Campaign length target: **8 hours minimum** (>= 480 minutes), verified by a `PlaytimeAuditor`.

## 2. Engine & hardware (Phase 0, locked)
| Item | Value |
|---|---|
| Machine | Grok Bot Linux box (`grok-bot-vm-614342065`), Debian 13 (trixie), x86_64 — the user's Windows PC was not reachable, user chose this computer |
| CPU | Intel Xeon Processor, 8 vCPUs |
| GPU | **None.** No DRM device (`/dev/dri` absent), no NVIDIA driver; OpenGL via Mesa **llvmpipe** (software renderer, GL 4.5) on Xvfb :1 |
| RAM | 15.6 GiB (16,002 MB), no swap |
| Disk | `/` 128 GB total / 122 GB free; `/workspace` 125 GB total / 119 GB free (before installs) |
| **Chosen engine** | **Unity 6 LTS (URP)** |

Decision against the brief's rule: Unreal Engine 5.8 requires a dedicated GPU with >= 8 GB VRAM, >= 16 GB RAM and >= 120 GB free SSD. This machine has **no GPU** and **< 16 GB RAM**, so two of the three conditions fail, which means Unity 6 LTS (URP).

Installed toolchain:
- Blender **5.3.1** — `/home/box/apps/blender-5.3.1-linux-x64/blender`
- Unity **6000.7.1f1** (Unity 6 LTS, Linux) — `/home/box/apps/unity-6000.7.1f1/Editor/Unity`. **Unity Personal license activated** (via Unity Hub); editor runs.
- Blender MCP `mcp-for-blender` 2.6.7 (add-on 2.9) on port 9876
- MCP for Unity (CoplayDev) server 10.3.0 on port 8080; Unity-side editor package 10.3.1-beta.13 added to the project and **connected** (verified via mcpforunity://instances, instance_count 1)

Project:
- Unity project: /workspace/spiral-nightmares/UnityProject (URP Blank template, Unity 6000.7.1f1)
- Packages: URP 17.7.0, Input System 6.7.0, Splines 2.9.2, Cinemachine 6.7.0 (built-in), Netcode for GameObjects 3.3.1, AI Navigation 2.0.17, MCP for Unity 10.3.1-beta.13
- Note: the GUI editor currently stops at a "Unity Editor Software Terms" acceptance dialog, which the user needs to accept. Batchmode works.

## 3. Asset law (summary)
- Every visual 3D asset and animation must come from **Mixamo** or **free, downloadable Sketchfab** models. No scratch modeling, no graybox/primitive placeholder geometry in delivered levels (Zero-Primitive rule).
- Mixamo: primary source for characters and all humanoid animations (FBX for Unity).
- Sketchfab: maps, props, monsters, and characters only when clearly more Little-Nightmares-accurate than Mixamo.

## 4. Chapter plan
Structure: **6 chapters × 4 acts × 8 rooms = 192 rooms**. Chapters are built one Act (8 rooms) at a time; each Act ends with a `PlaytimeAuditor` PASS (incl. Zero-Primitive) and screenshots, then waits for approval.

Each chapter targets 80–95 minutes. Acts are `ChX_Act1_Arrival`, `ChX_Act2_Mechanisms`, `ChX_Act3_Gauntlet`, `ChX_Act4_BossAndMirror`.

| # | Chapter | Theme | Boss | Acts | Rooms | Auditor |
|---|---|---|---|---|---|---|
| 1 | The Sunken Necropolis | Sandstone ruins, viaducts, statues, canyon bridges | The Giant Doll | 4 | 32 | pending |
| 2 | The Candy Factory | Factory interiors, conveyors, boiler shafts, cellars | The Multi-Armed Overseer | 4 | 32 | pending |
| 3 | The Floating Carnevale | Circus tents, airship decks, carnival booths, puppet workshops | The Ringmaster & The Dummy | 4 | 32 | pending |
| 4 | The Abandoned Institute | Asylum corridors, hydrotherapy wards, mirror halls | The Elongated Hypnotist | 4 | 32 | pending |
| 5 | The Foundry of Hollows (bonus) | Iron foundry, smelting pits, hanging cages, clockwork gears | The Furnace Warden | 4 | 32 | pending |
| 6 | The Mirror Lighthouse & True Finale (bonus) | Gothic lighthouse merging rooms from the prior chapters | The Reflected Shadow | 4 | 32 | pending |

## 4a. Per-chapter quotas
- 8–10 multi-step co-op physics puzzles
- 5–6 stealth and tension arenas
- 2–3 scripted chase sequences
- 1 multi-phase boss with 3 phases
- 5 hidden side rooms / secret collectibles
- 1,600–2,000 m of camera-rail spline
- Playtime >= 80 min per chapter and >= 480 min total
- Zero visible engine primitives

Protagonists: The Archer (bow) and The Tinkerer (wrench). Shared tools: flashlight, umbrella, callout, co-op boost, throwables.

## 5. Core systems (planned, Phase 1)
- Input System, spline/cinematic camera, multiplayer netcode/replication, navigation/AI (Solo companion).
- Tools/props referenced in the brief: bow & arrow, wrench, umbrella (glide), flashlight, lantern, crate, cart, lever, valve, bottle, mirror portal, Spiral Statue.
- `PlaytimeAuditor`: campaign >= 480 min and Zero-Primitive check.

## 6. Phase roadmap
- Phase 0 — hardware, engine, installs, MCP, scaffold, tracker files (current)
- Phase 1 — core starter pack + co-op vertical slice + Auditor
- Phases 2–5 — main Chapters 1–4, one Act at a time
- Phases 6–7 — bonus Chapters 5–6, one Act at a time
- Phase 8 — menus, co-op lobby, performance pass, final build

## Push and pull rules (from Zeyad, 2026-12-21)

- Pushables have NO handle. A chest or spool is pushed with flat palms on the panel, body leaning in, one leg braced behind, head down, in a slow grind at a fraction of walk speed. The partner stays free. Pushables also work as mobile cover.
- Pullables HAVE handles: hatch ring, drawer handle, plank end, rope loop. The child leans back, braces, and uses body weight. This is the only backward movement in the whole game: pulling while facing the object.
- Prompt: one tiny white hand icon on approach, which vanishes once grabbed. Nothing else.
- Most things do NOT move. Suitcases (even with handles), chairs, beds, baskets, and statues are static scenery. Placement teaches what moves, not highlighting.

## Locomotion and walls (from Zeyad, 2026-12-21)

- Locomotion: always face the movement direction. No backward walking and no strafing. Smooth small-radius turns. Posture scales with speed. Slope lean. Arms-out balance on narrow footing.
- Walls: soft sliding and channeling, no bump recoil. Furniture channels movement. Crouch gaps and under-object spaces are stealth routes.

## مرجع الإحساس الكامل (من زياد، 2026-12-21، بالنص)

الكاميرا والتكوين
- كاميرا ديوراما سينمائية من الجنب بزاوية 3/4، بتتحرك ببطء، اللاعب ما بيتحكمش فيها.
- لقطات واسعة جداً العيال فيها أقل من 5% من الشاشة — الإحساس بالضآلة هو الهوية.
- عناصر ضخمة برا التركيز في المقدمة (راس وحش، حلقة نفق، أثاث) عشان العمق.
- جري في العمق ناحية الكاميرا وبعيد عنها، ولقطات قريبة للعيال بس في لحظات القصة.

الحجم والحركة
- عيال صغيرين جداً في عالم عملاق، كل واحد ليه شكل واضح يتعرف من بعيد.
- مشي تقيل ومتعثر شوية زي العيال الحقيقيين، جري بميل لقدام، تسلق بالجسم كله، رجلين بتتدلى وهما قاعدين.
- دايماً وشهم في اتجاه الحركة — مفيش مشي لورا ولا مشي جانبي. اللف ناعم ونص قطره صغير.
- الوقفة بتتغير مع السرعة: مشي، جري، زحف/تسلل، توازن بدراعات مفتوحة على أماكن ضيقة، ميل على المنحدرات.

الدفع والسحب
- اللي بيتدفع مالوش مقبض: كفوف مفتوحة على السطح، جسم مايل لقدام، رجل ورا للسند، راس لتحت، وحركة بطيئة جداً أبطأ من المشي. الشريك حر يتحرك.
- اللي بيُسحب ليه مقبض: حلقة باب أرضي، مقبض درج، طرف لوح، حلقة حبل. الجسم مايل لورا وبيستخدم وزنه. دي الحركة الوحيدة لورا في اللعبة كلها.
- أيقونة إيد صغيرة بيضا بتظهر عند الاقتراب بس وبتختفي أول ما يمسك. مفيش واجهة تانية خالص.
- أغلب الحاجات ما بتتحركش: شنط (حتى لو ليها مقبض)، كراسي، سراير، سلال، تماثيل. مكان الحاجة في اللغز هو اللي بيعلمك إنها بتتحرك، مش تلميع ولا علامات.

الحيطان والاختباء
- مفيش خبطة ولا ارتداد من الحيطة — انزلاق ناعم وتوجيه.
- الأثاث بيوجّه الحركة، والعيال بيعدوا قدام وورا الحاجات.
- أماكن واطية للزحف تحتها هي طرق التسلل، والاختباء ورا الحاجات هو نظام التخفي نفسه.

الأعداء والرعب
- مفيش قتال. اختباء، تجميد، تسلل، هروب. التهديد بالحجم والضبابية والسكون.
- كل منطقة ليها لون واحد مهيمن، ضباب في كل حتة، مصدر نور عملي واحد، والعالم باهت والعيال فيهم لون.

الصوت والقصة
- صمت شبه كامل، أصوات بيئة، نداءات عيال لبعض بدل الحوار.
- قصة من غير كلام: انفصال ولمّ شمل، لحظات هدوء مشتركة بين الخطر.
