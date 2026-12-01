# Expanded Riphah Campus

Open `Assets/_Project/Scenes/Main.unity`, press Play and choose **Play Riphah Campus**. The free-for-all starts with one player and seven bots. Drive with WASD or the arrow keys, pass through a mystery box to collect a pickup and use it with Space.

Hold Tab for live standings. The scoreboard ranks drivers by kills, then by fewest deaths. Each elimination updates the killer and victim in the same simulation step. The final standings stay on screen between rounds, and the new round starts with fresh scores.

## Unity assets

The source models are in the workspace's `Blender Models/New Map` and `Blender Models/Game Assets` folders. Unity's FBX assets live under `Assets/_Project/Resources/Riphah`.

- `Map/ExpandedCampus.fbx` contains the visible map in spatial mesh batches.
- `Map/CampusCollision.fbx` contains the collision mesh tiles and match markers. `Ground_*` meshes provide drivable surfaces. `Solid_*` meshes block movement or projectiles. Separate elevations allow traffic beneath each crossing.
- `Spawn_*` markers use a child named `Heading` for the initial direction. `Loot_*` defines box positions and `Route_*` supplies the bot navigation graph.
- `Models/` holds the karts, mystery box, pickup props and projectiles. The runtime uses model pivots to orient karts, spin wheels and place pickup models.

Campus practice runs locally using Unity collision queries and the existing C# match simulation. Classic practice and the existing online server use Sunset Circuit. The Play Mode tests cover model import, both road levels and the scoreboard.
