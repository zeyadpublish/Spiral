OP STUDIOS - Playground and Park Kit (free, low poly)
=========================================================
Slide tower, swing set, seesaw, merry-go-round, spring rider, monkey bars, climbing dome, sandbox, play tower with climbing wall, picnic table, drinking fountain, park gazebo and stepping stumps for playground, park, family roleplay and obby maps.

WHAT IS INSIDE
- FBX/   one .fbx per prop, with simple collision (UCX_ meshes: boxes, plus convex hulls on sloped or round parts) for Unreal Engine and UEFN
- GLB/   one .glb per prop (Godot, web, Blender; texture embedded; no collision meshes)
- OBJ/   one .obj + .mtl per prop
- Textures/   One shared 512 x 512 colour palette texture (Textures/OP_Palette.png) for every prop: one material, everything batches together.
- Previews/   a picture of every prop

DETAILS
- 13 props, 168 to 1056 triangles each (6822 in total; collision meshes not counted)
- Real-world size: 1 Blender metre = 100 cm in Unreal / UEFN, so the props import at the right size
- Pivot at the bottom centre of every prop, clean names (SM_OP_<Name>)
- Flat shaded low poly

IMPORT INTO UEFN / UNREAL
1. Content Browser > Import > pick the files in FBX/.
2. In the FBX import options keep "Generate Missing Collision" OFF: the UCX_ shapes in each file become the collision.
3. Import Textures/OP_Palette.png, set its Filter to Nearest, and plug it into the material's Base Color.
4. LODs: the props are light, so no LOD meshes are included. If UEFN adds automatic LODs on import, open the mesh in the
   Static Mesh Editor, set the number of LODs to 1 and LOD For Collision to 0, so players on low graphics settings still
   see the full shape.
- Unity: drag the FBX folder in and set the material's Albedo to the texture.
- Godot / web: use the GLB files, the texture is already inside.

PROPS
- Slide                     372 triangles  1.3 x 4.88 x 2.96 m
- Swing_Set                 364 triangles  3.9 x 1.92 x 2.48 m
- Seesaw                    192 triangles  3.3 x 0.6 x 1.18 m
- Merry_Go_Round            728 triangles  2.46 x 2.46 x 1.11 m
- Spring_Rider              992 triangles  0.7 x 0.86 x 1.0 m
- Monkey_Bars               556 triangles  2.94 x 0.74 x 2.04 m
- Climbing_Dome            1056 triangles  3.08 x 2.97 x 1.6 m
- Sandbox                   246 triangles  2.4 x 2.4 x 0.71 m
- Play_Tower                602 triangles  2.13 x 2.77 x 3.42 m
- Picnic_Table              168 triangles  1.9 x 1.6 x 0.82 m
- Drinking_Fountain         228 triangles  0.6 x 0.89 x 1.11 m
- Park_Gazebo               598 triangles  4.9 x 4.34 x 4.45 m
- Stepping_Stumps           720 triangles  3.87 x 1.16 x 1.07 m

LICENCE (short version, full text in LICENSE.txt)
Free for personal and commercial use in your own islands and games. No resale or redistribution as an asset pack.
Credit optional.

Need it built into your map? OP Studios does custom UEFN work, and the island health check is free:
https://opstudios.net/hq?utm_source=readme-PlaygroundKit

MORE FROM OP STUDIOS
- Discord (free files, updates, help): https://discord.com/invite/fZyuVxASsU
- YouTube: https://www.youtube.com/@opstudiosofficial
