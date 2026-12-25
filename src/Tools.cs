using Raylib_cs;
using static Raylib_cs.Raylib;
namespace AnimeStriker;

/// <summary>Developer helpers: "dotnet run -- --sim" plays computer matches and prints statistics.</summary>
static class Tools
{
    /// <param name="n">matches per setting</param><param name="only">run just one of the six settings (0-5), so they can run side by side</param>
    public static void Simulate(int n = 40, int only = -1)
    {
        int T = Data.Teams.Length, cfg = 0;
        foreach (int hum in new[] { -1, 0 }) foreach (float d in new[] { .15f, .5f, .95f })
        {
            if (only >= 0 && only != cfg++) continue; float g = 0, sh = 0, ot = 0, own = 0, g0 = 0; int stuck = 0, spec = 0; var kinds = new Dictionary<string, int>(); int[] wins = new int[3];
            for (int i = 0; i < n; i++)
            {
                var m = new Match(Data.Teams[i % T], Data.Teams[(i + 1 + i / T % (T - 1)) % T], hum, d, 150, false) { Quiet = true }; int guard = 0; bool held = false; var ph = m.Phase; bool cut = false;
                while (m.Phase != Phase.FullTime && guard++ < 60 * 900) { m.Update(1 / 60f, hum < 0 ? default : Bot(m, guard, ref held)); Gfx.Time += 1 / 60f; if (m.Phase != ph) { ph = m.Phase; var k = ph + (ph == Phase.Restart ? ":" + m.Kind : ""); kinds[k] = kinds.GetValueOrDefault(k) + 1; } if (m.CutT >= 0 && !cut) spec++; cut = m.CutT >= 0; if (m.Phase == Phase.HalfTime && m.Wipe < 0 && m.PhaseT > .1f) m.NextHalf(); if (float.IsNaN(m.Ball.X)) throw new Exception("NaN ball"); }
                if (guard >= 60 * 900) stuck++; g += m.Score[0] + m.Score[1]; g0 += m.Score[0]; sh += m.Shots.Sum(); ot += m.OnTarget.Sum(); own += m.Goals.Count(x => x.name.EndsWith("(OG)")); wins[m.Score[0] > m.Score[1] ? 0 : m.Score[0] < m.Score[1] ? 2 : 1]++;
            }
            Console.WriteLine($"{(hum < 0 ? "cpu-cpu" : "bot-cpu")} diff {d}: goals/match {g / n:0.0} (left {g0 / n:0.0}) shots {sh / n:0.0} on target {ot / n:0.0} specials {spec / (float)n:0.0} own {own / n:0.00} stuck {stuck} W/D/L {string.Join("/", wins)}  " + string.Join(" ", kinds.Select(k => $"{k.Key}={k.Value / (float)n:0.0}")));
        }
    }
    /// <summary>A simple scripted player, to exercise the human controls without a keyboard.</summary>
    static Input Bot(Match m, int f, ref bool held)
    {
        var i = new Input(); var c = m.Ctrl; if (c == null) return i; var b = new System.Numerics.Vector2(m.Ball.X, m.Ball.Y); bool own = m.Owner == c; float dg = System.Numerics.Vector2.Distance(c.Pos, m.OppGoal(0));
        var to = own ? m.OppGoal(0) - c.Pos : b - c.Pos; if (to.Length() > .2f) i.Move = System.Numerics.Vector2.Normalize(to); i.Sprint = !own;
        if (own && dg < 15) { if (!held) { i.ShootDown = true; held = true; } i.ShootHeld = f % 30 != 0; if (!i.ShootHeld) { i.ShootUp = true; held = false; } i.Move = new(1, f % 200 < 100 ? 1 : -1); } else { held = false; if (f % 70 == 0) i.Pass = i.Switch = true; if (own && m.Spirit[0] >= 1) i.Special = true; if (!own && f % 240 == 0) i.ShootDown = true; }
        return i;
    }
    /// <summary>Saves pictures of every screen: "--shots FOLDER [part]", where part is 0 (menus), 1 (a whole match), 2 or 3 (the other clubs), or 4 (a portrait of every player). Without a part, 0 to 3.</summary>
    public static void Shots(string dir, int part = -1)
    {
        var g = new Game(); int n = Math.Max(0, part) * 20;
        if (part == 4) { foreach (var t in Data.Teams) { for (int f = 0; f < 2; f++) { BeginDrawing(); ClearBackground(Gfx.Mix(t.Kit, Gfx.Ink, .75f)); Gfx.BeginFrame(); Gfx.Time = 2; for (int i = 0; i < 11; i++) { var at = new System.Numerics.Vector2(120 + i % 6 * 208, i < 6 ? 170 : 570); BeginScissorMode((int)((at.X - 102) * Gfx.Zoom), i < 6 ? 0 : (int)(400 * Gfx.Zoom), (int)(204 * Gfx.Zoom), (int)(398 * Gfx.Zoom)); Portrait.Draw(t.Squad[i], t, at, 62, i % 3, i == 0, i % 2 == 1); EndScissorMode(); Gfx.Text(t.Squad[i].Name, at.X, at.Y + 210, 20, Gfx.White, .5f); } EndMode2D(); EndDrawing(); } var im = LoadImageFromScreen(); ExportImage(im, Path.Combine(dir, $"{n++:00}_squad_{t.Short}.png")); UnloadImage(im); } return; }
        void Snap(string name) { for (int i = 0; i < 2; i++) { BeginDrawing(); ClearBackground(Gfx.Ink); Gfx.BeginFrame(); g.Draw(); EndMode2D(); EndDrawing(); } var im = LoadImageFromScreen(); ExportImage(im, Path.Combine(dir, $"{n++:00}_{name}.png")); UnloadImage(im); }
        Gfx.BeginFrame(); EndMode2D(); Gfx.Time = 2; if (part <= 0) { for (int i = 0; i < 400; i++) { g.M.Update(1 / 60f, default); g.Camera(1 / 60f); } Snap("title"); g.Force(Screen.Teams); Snap("teams"); g.Force(Screen.Versus, null, 2, 3); Snap("versus"); g.Force(Screen.Help); Snap("help");
        g.ForceCup(1); g.Force(Screen.Bracket, null, 0, 2); Snap("bracket"); g.ForceCup(2); Snap("champions"); g.ForceCup(0); }
        var m = new Match(Data.Teams[0], Data.Teams[1], -1, .6f, 1200, false); g.Force(Screen.Play, m); m.Ctrl = m.All[Match.Last];
        void Run(Func<bool> until, int max = 40000) { for (int i = 0; i < max && !until(); i++) { m.Update(1 / 60f, default); Gfx.Time += 1 / 60f; g.Camera(1 / 60f); if (m.Phase == Phase.HalfTime && m.Wipe < 0) m.NextHalf(); } }
        int c = 0; if (part is -1 or 1) {
        Run(() => m.Phase == Phase.Restart && m.PhaseT > .9f); Snap("kickoff"); Run(() => c++ > 420 && m.Phase == Phase.Play); Snap("play"); Run(() => m.All.Any(p => p.S.Act == Act.Slide && p.S.ActT > .25f)); Snap("slide"); Run(() => m.CutT > .95f); Snap("cutin"); Run(() => m.CutT < 0 && m.Spec >= 0 && m.SpecT > .16f); Snap("special"); Run(() => m.All[0].S.Act == Act.Dive && m.All[0].S.ActT > .25f || m.All[Match.N].S.Act == Act.Dive && m.All[Match.N].S.ActT > .25f); Snap("dive");
        Run(() => m.Phase == Phase.Goal && m.PhaseT > .4f); Snap("goal"); Run(() => m.Phase == Phase.Goal && m.PhaseT > 2f); Snap("celebrate"); Run(() => m.Phase == Phase.Replay && m.PhaseT > 1.5f); Snap("replay"); g.Force(Screen.Play, m, 0, 1, 1); Run(() => m.Phase == Phase.Restart && m.Kind == Restart.Corner && m.PhaseT > .8f); Snap("sunset_corner"); g.Force(Screen.Play, m, 0, 1, 2); c = 0; Run(() => c++ > 300 && m.Phase == Phase.Play); Snap("night"); Run(() => m.Phase == Phase.FullTime && m.PhaseT > 2, 400000); Snap("fulltime"); }
        // the other clubs, and close-ups
        int club = 2; foreach (var (a, b, sk) in new[] { (2, 3, 0), (4, 5, 1) }) { if (part != -1 && part != club++) continue; m = new Match(Data.Teams[a], Data.Teams[b], -1, .6f, 1200, false); g.Force(Screen.Play, m, a, b, sk); m.Ctrl = m.All[Match.Last]; Run(() => m.Phase == Phase.Goal && m.PhaseT > 2f); Snap("celebrate_" + m.Scorer.Def.Name); Run(() => m.Phase == Phase.Play && m.PhaseT > 5); Snap("play_" + m.Teams[0].Short); }
    }
    /// <summary>Plays with drawing on and reports the frame time: "--bench".</summary>
    public static void Bench()
    {
        var g = new Game(); SetTargetFPS(0); var m = new Match(Data.Teams[0], Data.Teams[1], -1, .6f, 300, false) { Quiet = true }; g.Force(Screen.Play, m); var t = new List<double>(); var w = new System.Diagnostics.Stopwatch();
        for (int i = 0; i < 420; i++) { w.Restart(); m.Update(1 / 60f, default); Gfx.Time += 1 / 60f; g.Camera(1 / 60f); BeginDrawing(); ClearBackground(Gfx.Ink); Gfx.BeginFrame(); g.Draw(); EndMode2D(); EndDrawing(); if (i > 60) t.Add(w.Elapsed.TotalMilliseconds); }
        t.Sort(); Console.WriteLine($"sharpness {World3D.Sharp:0.00}, {GetRenderWidth()}x{GetRenderHeight()}: median {t[t.Count / 2]:0.0} ms, 95% {t[(int)(t.Count * .95)]:0.0} ms, worst {t[^1]:0.0} ms");
    }
}
