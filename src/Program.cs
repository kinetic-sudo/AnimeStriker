using AnimeStriker;
using static Raylib_cs.Raylib;
using Raylib_cs;

if (args.Contains("--sim")) { int at = Array.IndexOf(args, "--sim"); int Arg(int i, int d) => args.Length > at + i && int.TryParse(args[at + i], out int v) ? v : d; Tools.Simulate(Arg(1, 40), Arg(2, -1)); return; }
int wi = 1280, hi = 800;
SetTraceLogLevel(TraceLogLevel.Warning);
bool bench = args.Contains("--bench");
SetConfigFlags(ConfigFlags.Msaa4xHint | (bench ? 0 : ConfigFlags.VSyncHint) | ConfigFlags.HighDpiWindow | ConfigFlags.ResizableWindow);
InitWindow(wi, hi, "Anime Striker");
SetWindowMinSize(960, 540); SetExitKey(KeyboardKey.Null); SetTargetFPS(60);
Gfx.LoadFont(); World3D.Load();
if (args.Contains("--shots")) { int at = Array.IndexOf(args, "--shots"); Tools.Shots(args[at + 1], args.Length > at + 2 && int.TryParse(args[at + 2], out int part) ? part : -1); CloseWindow(); return; }
if (bench) { Tools.Bench(); CloseWindow(); return; }
Audio.Init();
var game = new Game();
while (!WindowShouldClose() && !game.Quit)
{
    game.Update(MathF.Min(GetFrameTime(), 1 / 30f)); BeginDrawing(); ClearBackground(Gfx.Ink); Gfx.BeginFrame(); game.Draw(); EndMode2D(); EndDrawing();
}
CloseWindow();
