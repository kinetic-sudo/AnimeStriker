using AnimeStriker;
using static Raylib_cs.Raylib;
using Raylib_cs;

if (args.Contains("--sim")) { Tools.Simulate(); return; }
int wi = 1280, hi = 800;
SetTraceLogLevel(TraceLogLevel.Warning);
SetConfigFlags(ConfigFlags.Msaa4xHint | ConfigFlags.VSyncHint | ConfigFlags.HighDpiWindow | ConfigFlags.ResizableWindow);
InitWindow(wi, hi, "Anime Striker");
SetWindowMinSize(960, 540); SetExitKey(KeyboardKey.Null); SetTargetFPS(60);
Gfx.LoadFont(); Stadium.Load();
if (args.Contains("--shots")) { Tools.Shots(args[Array.IndexOf(args, "--shots") + 1]); CloseWindow(); return; }
Audio.Init();
var game = new Game();
while (!WindowShouldClose() && !game.Quit)
{
    game.Update(MathF.Min(GetFrameTime(), 1 / 30f)); BeginDrawing(); ClearBackground(Gfx.Ink); Gfx.BeginFrame(); game.Draw(); EndMode2D(); EndDrawing();
}
CloseWindow();
