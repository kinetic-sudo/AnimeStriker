# Anime Striker

An 11-a-side anime football (soccer) game in C#, drawn with raylib through the Raylib-cs package.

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
| `src/Rig.cs` | Jointed players and their animations |
| `src/Portrait.cs` | Large anime portraits |
| `src/Stadium.cs` | Camera, pitch, crowd, sky |
| `src/Game.cs` | Menus, scoreboard, cut-ins, replay |
| `src/Audio.cs` | Sound effects and music, generated in code |

`dotnet run -c Release -- --sim` plays computer matches without a window and prints statistics, which helps when you change the balance.

## Your own character art

Put a PNG named after the player in `assets/portraits`, for example `assets/portraits/SHION.png`, and the menus and cut-ins use it in place of the drawn portrait. Use a transparent background, a head-and-shoulders pose facing the viewer, the face centred left to right, and the eyes about a third of the way down. The players on the pitch are still drawn by `src/Rig.cs`.

## Rules left out

No offside, cards or penalties. A foul from behind outside the box gives a free kick.

The font is Dela Gothic One, under the SIL Open Font License (see `assets`).
