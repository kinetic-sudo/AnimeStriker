# Anime Striker

An 11-a-side anime football (soccer) game in C#, drawn in real-time 3D with raylib through the Raylib-cs package. The players, stadium, goals and crowd were modelled in Blender and are shaded to look like anime.

## Run it on your Mac

1. Install the .NET SDK from https://dotnet.microsoft.com/download. Choose macOS, **Arm64** (that is the M1 version).
2. Unzip this folder, open Terminal, type `cd ` with a space after it, drag the folder into the window and press Enter.
3. Run:

       dotnet run -c Release

The first start needs internet, because it downloads Raylib-cs. After that the game works offline.

## Controls

| Action | Keys | Gamepad |
|---|---|---|
| Move and aim | Arrows or WASD | Left stick |
| Sprint | Shift | RB / RT |
| Pass / switch player when defending (press early for a one-touch pass) | J or Z | A |
| Shoot (hold) / slide tackle when defending | K or X | B or X |
| Lob or cross | L or C | Y |
| Special shot when SPIRIT is full | Space | LT |
| Pause | Esc or P | Start |
| Music / all sound | M / N | |

## Where things are

| File | What it does |
|---|---|
| `src/Data.cs` | Teams, players, stats, kits. Start here to make it yours. |
| `src/Match.cs` | Ball physics, rules, computer players |
| `src/World3D.cs` | The 3D view: loads the models, places the crowd, casts shadows, draws everything |
| `src/Rig.cs` | The skeleton and all player animations |
| `src/Portrait.cs` | Close-ups in the menus and cut-ins |
| `src/Stadium.cs` | The match camera |
| `src/Game.cs` | Menus, scoreboard, cut-ins, replay |
| `src/Audio.cs` | Sound effects and music |
| `assets/models.glb` | The Blender models |
| `assets/shaders/` | Anime lighting, ink outlines, kits (`player.fs`), grass and lines (`pitch.fs`), sky |

`dotnet run -c Release -- --sim` plays computer matches without a window and prints statistics, which helps when you change the balance. `-- --bench` measures the frame time.

## Your own character art

Put a PNG named after the player in `assets/portraits`, for example `assets/portraits/SHION.png`, and the menus and cut-ins use it in place of the 3D close-up. Use a transparent background, a head-and-shoulders pose facing the viewer, the face centred left to right, and the eyes about a third of the way down. It does not change the players on the pitch.

## Your own music

Put `menu.mp3` and `match.mp3` (or `.ogg`, `.wav`) in `assets/music`. Without a menu song the game plays its own built-in tune; without a match song you hear only the crowd.

## Changing the models

Material names in Blender choose the colours: anything using the material `kit` takes the shirt colour, `hair` the hair colour, and so on (see `Slot` in `src/World3D.cs`). Objects are found by name, such as `BODY` or `HAIR_Spiky`. The bone numbers and weights are stored in the two UV maps, `W0` and `W1`, so keep those when you edit `BODY`.

## Rules left out

No offside, cards or penalties. A foul from behind outside the box gives a free kick.

The font is Dela Gothic One, under the SIL Open Font License (see `assets`).
