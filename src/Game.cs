using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;
using static AnimeStriker.Gfx;
namespace AnimeStriker;

enum Screen { Title, Teams, Versus, Play, Pause, Help, Bracket }

/// <summary>Menus, camera, match presentation and the HUD.</summary>
class Game
{
    public Screen Scr = Screen.Title; public Match M; public bool Quit; int sel, mine = 0, opp = 1, row; int diff = 1, len = 1, sky = 0; bool cup; int round; int[] draw = { 0, 1, 2, 3 }; string semi = ""; float t; Screen helpBack; bool lost;
    Vector2 cam; float camZ = 18, tilt = .4f, foc = 1420; bool demo = true; string[] diffN = { "EASY", "NORMAL", "HARD" }, lenN = { "SHORT 2x1:30", "NORMAL 2x2:30", "LONG 2x4:00" }, skyN = { "DAY", "SUNSET", "NIGHT" };
    static int Cnt => Data.Teams.Length;
    static readonly float[] diffV = { .15f, .5f, .95f }, lenV = { 90, 150, 240 };
    public Game() => Demo();
    void Demo() { int a = Rng.Next(Cnt); M = new Match(Data.Teams[a], Data.Teams[(a + 1 + Rng.Next(Cnt - 1)) % Cnt], -1, .6f, 9999, false) { Quiet = false }; demo = true; }

    // ---------------------------------------------------------------- input
    static bool K(params KeyboardKey[] k) { foreach (var x in k) if (IsKeyPressed(x)) return true; return false; }
    static bool Pad(GamepadButton b) => IsGamepadAvailable(0) && IsGamepadButtonPressed(0, b);
    static bool Ok => K(KeyboardKey.Enter, KeyboardKey.Space, KeyboardKey.J, KeyboardKey.Z) || Pad(GamepadButton.RightFaceDown);
    static bool Back => K(KeyboardKey.Escape, KeyboardKey.Backspace) || Pad(GamepadButton.RightFaceRight);
    static int Nx => (K(KeyboardKey.Right, KeyboardKey.D) || Pad(GamepadButton.LeftFaceRight) ? 1 : 0) - (K(KeyboardKey.Left, KeyboardKey.A) || Pad(GamepadButton.LeftFaceLeft) ? 1 : 0);
    static int Ny => (K(KeyboardKey.Down, KeyboardKey.S) || Pad(GamepadButton.LeftFaceDown) ? 1 : 0) - (K(KeyboardKey.Up, KeyboardKey.W) || Pad(GamepadButton.LeftFaceUp) ? 1 : 0);
    static AnimeStriker.Input Read()
    {
        bool Dn(params KeyboardKey[] k) { foreach (var x in k) if (IsKeyDown(x)) return true; return false; } bool Up(params KeyboardKey[] k) { foreach (var x in k) if (IsKeyReleased(x)) return true; return false; }
        var v = new Vector2((Dn(KeyboardKey.Right, KeyboardKey.D) ? 1 : 0) - (Dn(KeyboardKey.Left, KeyboardKey.A) ? 1 : 0), (Dn(KeyboardKey.Up, KeyboardKey.W) ? 1 : 0) - (Dn(KeyboardKey.Down, KeyboardKey.S) ? 1 : 0)); if (v.LengthSquared() > 1) v = Vector2.Normalize(v);
        var i = new AnimeStriker.Input { Move = v, Sprint = Dn(KeyboardKey.LeftShift, KeyboardKey.RightShift), Pass = K(KeyboardKey.J, KeyboardKey.Z), Lob = K(KeyboardKey.L, KeyboardKey.C), ShootDown = K(KeyboardKey.K, KeyboardKey.X), ShootHeld = Dn(KeyboardKey.K, KeyboardKey.X), ShootUp = Up(KeyboardKey.K, KeyboardKey.X), Special = K(KeyboardKey.Space), Switch = K(KeyboardKey.J, KeyboardKey.Z, KeyboardKey.Q) };
        if (IsGamepadAvailable(0))
        {
            var g = new Vector2(GetGamepadAxisMovement(0, GamepadAxis.LeftX), -GetGamepadAxisMovement(0, GamepadAxis.LeftY)); if (g.Length() > .25f) i.Move = g; i.Sprint |= IsGamepadButtonDown(0, GamepadButton.RightTrigger1) || GetGamepadAxisMovement(0, GamepadAxis.RightTrigger) > .4f; i.Pass |= Pad(GamepadButton.RightFaceDown); i.Switch |= Pad(GamepadButton.RightFaceDown) || Pad(GamepadButton.LeftTrigger1); i.Lob |= Pad(GamepadButton.RightFaceUp);
            i.ShootDown |= Pad(GamepadButton.RightFaceRight) || Pad(GamepadButton.RightFaceLeft); i.ShootHeld |= IsGamepadButtonDown(0, GamepadButton.RightFaceRight) || IsGamepadButtonDown(0, GamepadButton.RightFaceLeft); i.ShootUp |= IsGamepadButtonReleased(0, GamepadButton.RightFaceRight) || IsGamepadButtonReleased(0, GamepadButton.RightFaceLeft); i.Special |= Pad(GamepadButton.RightTrigger1) && Pad(GamepadButton.RightFaceUp) || Pad(GamepadButton.LeftTrigger2);
        }
        return i;
    }

    // ---------------------------------------------------------------- flow
    void Go(Screen s) { Scr = s; t = 0; Audio.Play("ok", .5f); }
    public void Update(float dt)
    {
        Time += dt; t += dt; if (K(KeyboardKey.M)) Audio.MusicOff = !Audio.MusicOff; if (K(KeyboardKey.N)) Audio.Muted = !Audio.Muted;
        bool menu = Scr is not (Screen.Play or Screen.Pause) && !(Scr == Screen.Help && helpBack == Screen.Pause); Audio.Update(dt, menu, menu ? .05f : .22f);
        int nx = Nx, ny = Ny; if (menu && (nx != 0 || ny != 0)) Audio.Play("move", .5f);
        switch (Scr)
        {
            case Screen.Title: sel = (sel + ny + 4) % 4; if (Ok) { if (sel == 0) { cup = false; row = 0; Go(Screen.Teams); } else if (sel == 1) { cup = true; row = 0; Go(Screen.Teams); } else if (sel == 2) { helpBack = Screen.Title; Go(Screen.Help); } else Quit = true; } break;
            case Screen.Teams:
                int rows = cup ? 4 : 5; row = (row + ny + rows) % rows; int id = cup && row > 0 ? row + 1 : row;
                if (nx != 0) switch (id) { case 0: mine = (mine + nx + Cnt) % Cnt; if (opp == mine) opp = (opp + 1) % Cnt; break; case 1: do opp = (opp + nx + Cnt) % Cnt; while (opp == mine); break; case 2: diff = (diff + nx + 3) % 3; break; case 3: len = (len + nx + 3) % 3; break; case 4: sky = (sky + nx + 3) % 3; break; }
                if (Back) { Go(Screen.Title); break; } if (Ok) { if (cup) { round = 0; lost = false; var o = Enumerable.Range(0, Cnt).Where(i => i != mine).OrderBy(_ => Rng.Next()).ToArray(); draw = new[] { mine, o[0], o[1], o[2] }; semi = ""; opp = o[0]; Go(Screen.Bracket); } else Go(Screen.Versus); } break;
            case Screen.Bracket: if (t > .4f && Ok) { if (lost || round == 2) { Demo(); Go(Screen.Title); } else Go(Screen.Versus); } if (Back) { Demo(); Go(Screen.Title); } break;
            case Screen.Versus: if (t > 3.2f || t > .5f && Ok) StartMatch(); break;
            case Screen.Help: if (t > .2f && (Back || Ok)) { Scr = helpBack; t = 0; } break;
            case Screen.Pause: sel = (sel + ny + 3) % 3; if (Back || Ok && sel == 0) { Scr = Screen.Play; break; } if (Ok) { if (sel == 1) { helpBack = Screen.Pause; Go(Screen.Help); } else { Demo(); sel = 0; Go(Screen.Title); } } break;
            case Screen.Play:
                if (K(KeyboardKey.Escape, KeyboardKey.P) || Pad(GamepadButton.MiddleRight)) { if (M.Phase == Phase.FullTime) break; sel = 0; Go(Screen.Pause); break; }
                M.Update(dt, Read()); if (M.Phase == Phase.HalfTime && M.Wipe < 0 && M.PhaseT > 1.5f && Ok) M.NextHalf(); if (M.Phase == Phase.FullTime && M.PhaseT > 2 && Ok) Finish(); break;
        }
        if (menu && Scr is Screen.Title or Screen.Help) { var q = M; q.Quiet = true; q.Update(dt, default); q.Quiet = false; }
        Camera(dt);
    }
    void StartMatch() { Stadium.Sky = (Sky)sky; M = new Match(Data.Teams[mine], Data.Teams[opp], 0, diffV[diff], lenV[len], cup); demo = false; cam = default; Go(Screen.Play); }
    void Finish()
    {
        if (!cup) { Demo(); Go(Screen.Teams); return; } lost = M.Score[0] < M.Score[1]; if (!lost) { if (round == 0) { int w = Rng.Next(2, 4); opp = draw[w]; semi = Data.Teams[opp].Name; } round++; }
        else semi = Data.Teams[opp].Name; Demo(); Go(Screen.Bracket);
    }
    public void Camera(float dt, bool snap = false)
    {
        var b = M.Ball; float tx = b.X, ty = b.Y, z = 18, ti = .4f, f = 1420; if (M.Owner != null) tx += Match.Dir(M.Owner.Side) * 4 + M.Owner.Vel.X * .35f; bool cine = false;
        if (Scr is Screen.Title or Screen.Help && helpBack == Screen.Title) { z = 7.5f; ti = .1f; f = 1250; tx = b.X * .8f; ty = -4; }
        else if (M.CutT >= 0) { tx = M.CutP.Pos.X; ty = M.CutP.Pos.Y; f = 2300; }
        else if (M.Phase == Phase.Goal && M.PhaseT > .9f) { tx = M.Scorer.Pos.X + 4.5f; ty = M.Scorer.Pos.Y; z = 6.5f; ti = .2f; f = 1900; cine = true; }
        else if (M.Phase == Phase.Replay && M.Rec.Count > 0) { var r = M.Rec[Math.Clamp(M.RepI, 0, M.Rec.Count - 1)].Ball; tx = r.X; ty = r.Y; z = 6.5f; ti = .2f; f = 1750; cine = true; }
        else if (M.Spec >= 0) f = 1500; else if (M.Phase == Phase.FullTime || M.Phase == Phase.HalfTime) { z = 7; ti = .1f; f = 1250; ty = -3; tx = 0; }
        float k = snap ? 1 : 1 - MathF.Exp(-dt * (cine ? 4.5f : 3.4f)); if (snap) k = 1; cam += (new Vector2(tx, ty) - cam) * k; camZ += (z - camZ) * k; tilt += (ti - tilt) * k; foc += (f - foc) * k;
        float lim = Match.HX + 9 - W / 2 / (foc / 46); cam.X = Math.Clamp(cam.X, -MathF.Max(2, lim), MathF.Max(2, lim)); float back = camZ / MathF.Tan(tilt + (tilt < .3f ? .06f : .02f)); Stadium.Aim(new(cam.X, Math.Clamp(cam.Y, -Match.HY + 11, Match.HY - 11) - MathF.Min(back, 46), camZ), tilt, foc * (H / 760), M.Shake);
    }

    // ---------------------------------------------------------------- drawing
    public void Draw()
    {
        switch (Scr)
        {
            case Screen.Title: World(); Title(); break; case Screen.Teams: Teams(); break; case Screen.Versus: Versus(); break; case Screen.Bracket: Bracket(); break;
            case Screen.Help: World(); Help(); break; default: World(); Hud(); if (Scr == Screen.Pause) Pause(); break;
        }
    }
    static Color ElCol(Match m, int side) => m.Teams[side].Glow;
    void World()
    {
        bool rep = M.Phase == Phase.Replay && M.Rec.Count > 0; Snap sn = rep ? M.Rec[Math.Clamp(M.RepI, 0, M.Rec.Count - 1)] : default; var ball = rep ? sn.Ball : M.Ball; int spec = rep ? sn.Spec : M.Spec;
        float cheer = M.Phase is Phase.Goal or Phase.FullTime ? 1 : MathF.Abs(ball.X) > 34 ? .35f : .08f; Stadium.Draw(M, cheer);
        Span<Pose> ps = stackalloc Pose[Match.N * 2]; for (int i = 0; i < Match.N * 2; i++) ps[i] = rep ? sn.P[i] : M.All[i].S; for (int i = 0; i < Match.N * 2; i++) Rig.Shadow(ps[i]); Rig.BallShadow(ball);
        bool ingame = !demo && !rep && Scr is Screen.Play or Screen.Pause; if (ingame && M.Ctrl != null && M.Phase is Phase.Play or Phase.Restart) Marker(M.Ctrl);
        if (ingame && M.Receiver is { Side: 0 } rc && rc != M.Ctrl) Ring(rc.Pos, A(White, .5f), .8f); Stadium.CornerFlags(true); for (int d = -1; d <= 1; d += 2) Stadium.Goal(d, false, M.Phase == Phase.Goal && ball.X * d > Match.HX ? MathF.Exp(-M.PhaseT * 3) * 2 : 0);
        var ord = Enumerable.Range(0, Match.N * 2).ToArray(); var ys = new float[Match.N * 2]; for (int i = 0; i < Match.N * 2; i++) ys[i] = -ps[i].Pos.Y; Array.Sort(ys, ord); bool bd = false;
        foreach (int i in ord) { if (!bd && ps[i].Pos.Y < ball.Y) { Ball(ball, spec, rep); bd = true; } var p = M.All[i]; bool full = !rep && M.Spirit[p.Side] >= 1 && p == M.Owner && !p.Gk || M.CutT >= 0 && p == M.CutP; Rig.Draw(ps[i], p.Def, p.Team, p.Gk, full ? 1 : 0); }
        if (!bd) Ball(ball, spec, rep); for (int d = -1; d <= 1; d += 2) Stadium.Goal(d, true, 0); Stadium.CornerFlags(false);
        foreach (var f in M.Fxs) { var p = Stadium.P(f.P); float s = Stadium.Scale(f.P.Y, f.P.Z), k = f.Life / f.Max; if (f.Kind == 2) { DrawRing(p, (1 - k) * f.Size * s, (1 - k) * f.Size * s + k * 26, 0, 360, 48, A(f.C, k)); continue; } if (f.Kind == 1) { float a = f.Life * 7 + f.Size * 90; var u = new Vector2(MathF.Cos(a), MathF.Sin(a) * .7f) * f.Size * s; var w = new Vector2(-u.Y, u.X) * .6f; Quad(p + u, p + w, p - u, p - w, A(f.C, MathF.Min(1, k * 3))); } else Disc(p, f.Size * s * (.3f + .7f * k), A(f.C, MathF.Min(1, k * 1.6f))); }
        if (Scr == Screen.Title) for (int i = 0; i < 16; i++) { float a = Time * (.25f + Hash(i) * .2f) + i, x = (Hash(i * 3) * 1500 + Time * (40 + 50 * Hash(i + 5)) - Stadium.Cam.X * 14) % 1400; if (x < 0) x += 1400; float y = (Hash(i * 7) * 900 + Time * (30 + 30 * Hash(i))) % (H + 60) - 30; var u = new Vector2(MathF.Cos(a * 3), MathF.Sin(a * 2)) * (5 + 4 * Hash(i)); var w = new Vector2(-u.Y, u.X) * .5f; Quad(new Vector2(x - 60, y) + u, new Vector2(x - 60, y) + w, new Vector2(x - 60, y) - u, new Vector2(x - 60, y) - w, A(C(255, 200, 220), .75f)); }
        if (Stadium.Sky == Sky.Sunset) GradV(0, 0, W, H, C(255, 150, 60, 34), C(140, 50, 140, 26)); if (Stadium.Sky == Sky.Night) { GradV(0, 0, W, H * .3f, C(16, 14, 70, 90), C(16, 14, 70, 0)); GradV(0, H * .6f, W, H * .4f, C(10, 10, 60, 0), C(10, 10, 60, 70)); }
        if (spec >= 0 && M.CutT < 0) SpeedLines(Stadium.P(ball), 330, A(White, .5f), 80); if (M.Flash > 0) Rect(0, 0, W, H, A(White, M.Flash));
    }
    float spin; void Ball(Vector3 b, int spec, bool rep)
    {
        spin += M.BV.Length() * GetFrameTime() * 1.4f; var gl = M.Teams[M.LastSide].Glow; if (!rep) for (int i = 1; i < M.Trail.Count; i++) { float k = i / (float)M.Trail.Count; float sp = Vector3.Distance(M.Trail[i], M.Trail[i - 1]); if (M.Owner != null || sp < .24f) continue; float w = Stadium.Scale(M.Trail[i].Y) * (spec >= 0 ? .55f : .15f) * k; Capsule(Stadium.P(M.Trail[i - 1]), Stadium.P(M.Trail[i]), w * .9f, w, A(spec >= 0 ? gl : White, spec >= 0 ? .16f + .25f * k : .3f * k)); }
        Rig.Ball(b, spin, spec, gl);
    }
    static void Ring(Vector2 p, Color c, float r) { var q = Stadium.P(p.X, p.Y); float s = Stadium.Scale(p.Y) * r; for (int i = 0; i < 3; i++) DrawEllipseLines((int)q.X, (int)q.Y, s + i * .7f, s * .42f + i * .7f, c); }
    void Marker(Player p)
    {
        Ring(p.Pos, Gold, .95f); var top = Stadium.P(p.Pos.X, p.Pos.Y, 2.75f); float b = MathF.Sin(Time * 6) * 3; Tri(top + new Vector2(-11, -15 + b), top + new Vector2(11, -15 + b), top + new Vector2(0, 1 + b), Ink); Tri(top + new Vector2(-7, -13 + b), top + new Vector2(7, -13 + b), top + new Vector2(0, -3 + b), Gold);
        if (M.Charging) { var q = Stadium.P(p.Pos.X, p.Pos.Y) + new Vector2(0, 16); Slant(q.X - 44, q.Y, 88, 13, 5, Ink); Slant(q.X - 41, q.Y + 3, 82 * M.Charge, 7, 3, M.Charge > .85f ? C(255, 70, 60) : M.Charge > .5f ? Gold : C(120, 240, 140)); }
        if (M.Phase == Phase.Restart) { var f = new Vector2(MathF.Cos(p.S.Face), MathF.Sin(p.S.Face)); var a = p.Pos + f * 1.8f; var e = p.Pos + f * 4.4f; var n = new Vector2(-f.Y, f.X); Tri(Stadium.P(a.X + n.X * .45f, a.Y + n.Y * .45f), Stadium.P(a.X - n.X * .45f, a.Y - n.Y * .45f), Stadium.P(e.X, e.Y), A(Gold, .8f)); }
    }

    void Hud()
    {
        var a = M.Teams[0]; var b = M.Teams[1]; float al = M.CutT >= 0 || M.Phase == Phase.Replay ? 0 : 1;
        if (al > 0)
        {
            Slant(24, 20, 470, 46, 14, A(Ink, .88f)); Slant(30, 24, 10, 38, 11, a.Kit); Slant(476, 24, 10, 38, 11, b.Kit); Text(a.Short, 62, 43, 27, White); Text(b.Short, 400, 43, 27, White); Slant(150, 20, 170, 46, 14, Paper); Text($"{M.Score[0]} - {M.Score[1]}", 242, 43, 33, Ink, .5f); Text($"{M.Minute}'", 360, 43, 22, Gold, .5f);
            Gauge(24, H - 62, M.Spirit[0], a, false); Gauge(W - 324, H - 62, M.Spirit[1], b, true); Radar(); if (M.Ctrl != null && M.Phase is Phase.Play or Phase.Restart) { Text($"{M.Ctrl.Def.Number}  {M.Ctrl.Def.Name}", 40, H - 94, 21, White, 0, 2.5f); Rect(40, H - 76, 180, 6, A(Ink, .7f)); Rect(41, H - 75, 178 * M.Ctrl.Stam, 4, M.Ctrl.Stam < .25f ? C(255, 90, 70) : C(150, 235, 120)); }
            if (M.Phase == Phase.Restart && M.KSide == 0 && M.PhaseT > .8f) Text(M.Kind == Restart.FreeKick ? "J pass   L lob   hold K to shoot" : "Aim, then J pass or L lob", W / 2, H - 150, 20, White, .5f, 2.5f);
            else if (M.Clock < 14 && M.Half == 1 && M.Phase == Phase.Play) Text(M.Owner?.Side == 0 ? "J pass    K shoot (hold)    L lob    SHIFT sprint" : "J switch player    K slide tackle    SHIFT sprint", W / 2, H - 150, 20, White, .5f, 2.5f);
        }
        if (M.BannerT > 0 && M.Phase != Phase.Goal && al > 0) { float k = OutBack((1.5f - M.BannerT) * 5), o = MathF.Min(1, M.BannerT * 4); float y = H * .26f; Slant(W / 2 - 260 * k, y - 27, 520 * k, 54, 18, A(Ink, .82f * o)); Text(M.Banner, W / 2 + 8, y, 36, A(White, o), .5f); }
        if (M.CutT >= 0) CutIn(); if (M.Phase == Phase.Goal) GoalFx();
        if (M.Phase == Phase.Replay) { Rect(0, 0, W, 52, Ink); Rect(0, H - 52, W, 52, Ink); if ((int)(Time * 2) % 2 == 0) Disc(new(46, 27), 8, C(255, 60, 60)); Text("REPLAY", 64, 27, 26, White); Text("J to skip", W - 40, H - 26, 20, A(White, .8f), 1); }
        if (M.Phase == Phase.HalfTime && M.PhaseT > 1.4f) Board(M.Banner == "" ? "HALF TIME" : M.Half == 2 ? "GOLDEN GOAL" : "HALF TIME", M.Half == 2 ? "Next goal wins" : ""); if (M.Phase == Phase.FullTime && M.PhaseT > 1.8f) Board(M.Score[0] > M.Score[1] ? "VICTORY!" : M.Score[0] < M.Score[1] ? "DEFEAT" : "DRAW", M.Score[0] > M.Score[1] ? "勝利" : M.Score[0] < M.Score[1] ? "敗北" : "引分");
        Wipe();
    }
    void Wipe()
    {
        if (M.Wipe < 0) return; float k = M.Wipe; float x = -W * 1.6f + k * W * 3.2f; var t0 = M.Teams[M.Phase == Phase.Goal || M.Phase == Phase.Replay ? M.LastSide : M.KSide]; Quad(new(x - 60, -5), new(x + W * 1.6f, -5), new(x + W * 1.6f - 220, H + 5), new(x - 280, H + 5), Ink); Quad(new(x + W * 1.6f, -5), new(x + W * 1.6f + 50, -5), new(x + W * 1.6f - 170, H + 5), new(x + W * 1.6f - 220, H + 5), t0.Kit); Quad(new(x - 110, -5), new(x - 60, -5), new(x - 280, H + 5), new(x - 330, H + 5), t0.Kit);
    }
    void Gauge(float x, float y, float v, TeamDef t, bool right)
    {
        bool full = v >= 1; Slant(x, y, 300, 32, right ? -10 : 10, A(Ink, .88f)); float w = 288 * v; var c = full ? Mix(t.Glow, White, .4f + .4f * MathF.Sin(Time * 12)) : t.Glow; if (right) Slant(x + 6 + 288 - w, y + 5, w, 22, -7, c); else Slant(x + 6, y + 5, w, 22, 7, c); string s = full ? (right ? "DANGER!" : "SPACE: " + t.Special) : "SPIRIT"; Text(s, right ? x + 284 : x + 20, y + 16, 17, full ? Ink : White, right ? 1 : 0, full ? 0 : 2);
    }
    void Radar()
    {
        float w = 210, h = 118, x = W / 2 - w / 2, y = H - h - 14; Rect(x, y, w, h, C(20, 40, 40, 130)); DrawRectangleLinesEx(new Rectangle(x, y, w, h), 1.5f, A(White, .55f)); Rect(x + w / 2 - .5f, y, 1, h, A(White, .4f)); DrawCircleLinesV(new(x + w / 2, y + h / 2), 18, A(White, .4f)); Vector2 Q(Vector2 p) => new(x + w / 2 + p.X / Match.HX * w / 2, y + h / 2 - p.Y / Match.HY * h / 2);
        foreach (var p in M.All) { var q = Q(p.Pos); Disc(q, p == M.Ctrl ? 6 : 4.6f, p == M.Ctrl ? Gold : Ink); Disc(q, 3.5f, p.Gk ? p.Team.GkKit : p.Team.Kit); } var bq = Q(new(M.Ball.X, M.Ball.Y)); Disc(bq, 3.6f, Ink); Disc(bq, 2.6f, White);
    }
    void CutIn()
    {
        float k = M.CutT; var p = M.CutP; var tm = p.Team; bool fl = p.Side == 1; float ins = Ease(k * 5), o = Ease((k - 1.5f) * 5); Rect(0, 0, W, H, A(Ink, .62f * ins * (1 - o))); float hh = 340 * ins * (1 - o), cy = H * .47f; if (hh < 4) return; float y0 = cy - hh / 2, y1 = cy + hh / 2;
        GradV(0, y0, W, hh, Mix(tm.Kit, Ink, .55f), tm.Glow); BeginScissorMode((int)0, (int)(y0 * Zoom), GetScreenWidth(), (int)(hh * Zoom)); HorizLines(y0, y1, A(White, .75f), 46, fl ? 1 : -1); HorizLines(y0, y1, A(tm.Glow, .7f), 30, fl ? 1 : -1);
        float sx = fl ? 1 : -1, px = W / 2 + sx * (230 + 900 * (1 - OutBack(k * 3.2f)) - k * 26); Portrait.Draw(p.Def, tm, new(px, cy + 6), 172, 1, false, fl, Math.Clamp(k * 1.6f, 0, 1)); EndScissorMode();
        Rect(0, y0 - 7, W, 7, White); Rect(0, y1, W, 7, White); Rect(0, y0 - 13, W, 5, tm.Glow); Rect(0, y1 + 8, W, 5, tm.Glow);
        if (k > .3f) { float q = OutBack((k - .3f) * 5), tx = W / 2 - sx * 250; Text(tm.SpecialJp, tx, cy - 62, 96 * q, White, .5f, 6, -5 * sx * -1, Ink); Text(tm.Special, tx, cy + 48, 50 * q, tm.Glow, .5f, 5, -5 * sx * -1, Ink); Text(p.Def.Name + "'S SPECIAL SHOT", tx, cy + 104, 20 * q, White, .5f, 3); }
    }
    void GoalFx()
    {
        float k = M.PhaseT; var tm = M.Teams[M.Score[0] + M.Score[1] > 0 ? M.Goals[^1].side : 0]; if (k < .9f) { SpeedLines(new(W / 2, H * .45f), 380, A(Ink, .9f), 110, 1.3f); float q = OutBack(k * 3.6f); Text("GOAL!!", W / 2, H * .42f, 190 * q, Gold, .5f, 9, -6); Text("ゴール", W / 2 + 250, H * .42f + 118, 62 * q, White, .5f, 5, -6); return; }
        float s = Ease((k - .9f) * 3.5f), x = W + 420 - 640 * s; Quad(new(x - 250, 0), new(W + 10, 0), new(W + 10, H), new(x - 420, H), A(tm.Kit, .92f)); Quad(new(x - 262, 0), new(x - 250, 0), new(x - 420, H), new(x - 432, H), White); var who = M.Scorer; if (!M.OwnGoal) Portrait.Draw(who.Def, who.Team, new(x + 25, H * .43f), 128, 2, who.Gk);
        Slant(x - 330, H - 190, 700, 76, 24, A(Ink, .92f)); Text(M.Goals[^1].name, x - 280, H - 160, 42, White); Text($"{M.Goals[^1].min}'   {M.Teams[0].Short} {M.Score[0]} - {M.Score[1]} {M.Teams[1].Short}", x - 286, H - 128, 20, Gold);
    }
    void Board(string head, string sub)
    {
        Rect(0, 0, W, H, A(Ink, .5f)); float x = W / 2 - 330, y = H / 2 - 235; Slant(x - 10, y, 680, 470, 30, A(Ink, .95f)); Slant(x - 10, y, 680, 8, 0, M.Teams[0].Kit); Text(head, W / 2 + 10, y + 56, 54, Gold, .5f); if (sub != "") Text(sub, W / 2 + 10, y + 98, 22, White, .5f); Text(M.Teams[0].Short, x + 120, y + 150, 44, White, .5f, 3, 0, M.Teams[0].Kit); Text(M.Teams[1].Short, x + 550, y + 150, 44, White, .5f, 3, 0, Mix(M.Teams[1].Kit, Ink, .3f)); Text($"{M.Score[0]} - {M.Score[1]}", W / 2 + 5, y + 150, 66, White, .5f);
        float ps = M.Poss[0] / MathF.Max(1, M.Poss[0] + M.Poss[1]); (string, string, string)[] rows = { ("SHOTS", M.Shots[0] + "", M.Shots[1] + ""), ("ON TARGET", M.OnTarget[0] + "", M.OnTarget[1] + ""), ("POSSESSION", $"{ps * 100:0}%", $"{100 - MathF.Round(ps * 100):0}%") }; for (int i = 0; i < 3; i++) { float yy = y + 214 + i * 34; Text(rows[i].Item1, W / 2, yy, 20, A(White, .7f), .5f); Text(rows[i].Item2, x + 150, yy, 24, White, .5f); Text(rows[i].Item3, x + 510, yy, 24, White, .5f); }
        for (int sd = 0; sd < 2; sd++) { var g = M.Goals.Where(z => z.side == sd).TakeLast(4).ToList(); for (int i = 0; i < g.Count; i++) Text($"{g[i].name} {g[i].min}'", sd == 0 ? x + 60 : x + 590, y + 322 + i * 22, 16, Gold, sd); } Text("ENTER to continue", W / 2 - 8, y + 442, 20, A(White, .55f + .45f * MathF.Sin(Time * 4)), .5f);
    }

    // ---------------------------------------------------------------- menus
    static void Backdrop(Color a, Color b) { GradV(0, 0, W, H, a, b); for (int i = -2; i < Match.N * 2; i++) { float x = i * 130 + Time * 22 % 260; if ((i & 1) == 0) Quad(new(x + 160, 0), new(x + 230, 0), new(x - 20, H), new(x - 90, H), A(White, .06f)); } for (int y = 0; y < 9; y++) for (int x = 0; x < 9; x++) Disc(new(W - 20 - x * 26 - (y % 2) * 13, 18 + y * 24), 8 - (x + y) * .5f, A(White, .1f)); }
    static void Item(string s, float x, float y, float w, bool on, float size = 28) { if (on) { float p = MathF.Sin(Time * 7) * 3; Slant(x - 6 + p, y - 24, w, 48, 14, Gold); Text(s, x + 26 + p, y, size, Ink); } else { Slant(x, y - 22, w - 24, 44, 13, A(Ink, .8f)); Text(s, x + 26, y, size - 2, White); } }
    void Title()
    {
        GradV(0, 0, W * .62f, H, C(18, 16, 48, 0), C(18, 16, 48, 0)); DrawRectangleGradientEx(new Rectangle(0, 0, 760, H), A(C(20, 18, 56), .86f), A(C(20, 18, 56), .86f), A(C(20, 18, 56), 0), A(C(20, 18, 56), 0)); var cp = Data.Teams[(int)(Time / 7) % Cnt]; float k = OutBack((Time % 7) * 2.2f); Portrait.Draw(cp.Squad[^1], cp, new(990 + 500 * (1 - k), H * .43f), 146, (int)(Time / 7) % 2, false, true, .35f);
        Text("ANIME", 70, 118, 92, White, 0, 7, -4); Text("STRIKER", 84, 208, 122, Gold, 0, 8, -4, C(200, 40, 60)); string[] it = { "QUICK MATCH", "SAKURA CUP", "HOW TO PLAY", "QUIT" }; for (int i = 0; i < 4; i++) Item(it[i], 84 - i * 13, 352 + i * 58, 350, sel == i); Text("Arrows / WASD to choose    ENTER to confirm    M music    N mute", 48, H - 34, 17, A(White, .8f));
    }
    void Teams()
    {
        var a = Data.Teams[mine]; var b = Data.Teams[opp]; Backdrop(Mix(a.Kit, Ink, .35f), Mix(a.Kit, C(20, 16, 50), .8f)); Text(cup ? "SAKURA CUP" : "QUICK MATCH", 48, 50, 42, White, 0, 4); if (!cup) Portrait.Draw(b.Squad[^1], b, new(1085, H * .36f), 92, 0, false, true); Portrait.Draw(a.Squad[^1], a, new(cup ? 960 : 790, H * .4f), cup ? 142 : 122, 0);
        Rect(0, H - 216, W, 216, A(Ink, .9f)); Rect(0, H - 220, W, 4, Gold); string[] st = { "SPEED", "SHOOTING", "TECHNIQUE", "DEFENCE" }; float Av(TeamDef t, int s) => t.Squad.Average(p => s == 0 ? p.Speed : s == 1 ? p.Shot : s == 2 ? p.Tech : p.Def);
        void Stats(TeamDef t, float x) { Text(t.Name, x, H - 186, 30, White); Text(t.Motto, x, H - 156, 16, A(White, .7f)); for (int i = 0; i < 4; i++) { float y = H - 124 + i * 25; Text(st[i], x, y, 16, White); Rect(x + 112, y - 6, 170, 11, C(70, 64, 90)); Rect(x + 112, y - 6, 170 * Math.Clamp((Av(t, i) - .35f) / .5f, .08f, 1), 11, t.Glow); } }
        Stats(a, 640); if (!cup) Stats(b, 960); Text("SPECIAL SHOT", 48, H - 186, 16, A(White, .7f)); Text(a.Special, 48, H - 156, 32, a.Glow); Text($"Captain: {a.Squad[^1].Name}, number {a.Squad[^1].Number}", 48, H - 120, 18, White); Text("Arrows change    ENTER start    ESC back", 48, H - 36, 17, A(White, .7f));
        var l = new List<(string, string)> { ("YOUR TEAM", a.Name) }; if (!cup) l.Add(("RIVAL", b.Name)); l.Add(("LEVEL", diffN[diff])); l.Add(("LENGTH", lenN[len])); l.Add(("SKY", skyN[sky])); for (int i = 0; i < l.Count; i++) { float y = 122 + i * 62, x = 60 - i * 5; bool on = row == i; if (on) Slant(x - 8, y - 25, 500, 50, 14, Gold); else Slant(x, y - 23, 480, 46, 13, A(Ink, .75f)); var c = on ? Ink : White; Text(l[i].Item1, x + 24, y, 18, A(c, .75f)); Text((on ? "← " : "") + l[i].Item2 + (on ? " →" : ""), x + 325, y, 25, c, .5f); }
    }
    void Versus()
    {
        var a = Data.Teams[mine]; var b = Data.Teams[opp]; float k = Ease(t * 3), o = OutBack((t - .3f) * 3); Quad(new(0, 0), new(W * .56f * k, 0), new(W * .44f * k, H), new(0, H), Mix(a.Kit, Ink, .15f)); Quad(new(W - W * .44f * k, 0), new(W, 0), new(W, H), new(W - W * .56f * k, H), Mix(b.Kit, Ink, .15f)); HorizLines(0, H, A(White, .25f), 30, 1); Portrait.Draw(a.Squad[^1], a, new(300 - 700 * (1 - k), H * .42f), 140, 1); Portrait.Draw(b.Squad[^1], b, new(W - 300 + 700 * (1 - k), H * .42f), 140, 1, false, true);
        Quad(new(W * .56f - 6, 0), new(W * .56f + 6, 0), new(W * .44f + 6, H), new(W * .44f - 6, H), White); Text("VS", W / 2, H * .45f, 150 * MathF.Max(0, o), Gold, .5f, 9, -6); Rect(0, H - 130, W, 84, A(Ink, .9f)); Text(a.Name, 300, H - 88, 46, White, .5f); Text(b.Name, W - 300, H - 88, 46, White, .5f); if (cup) Text(round == 0 ? "SEMI-FINAL" : "FINAL", W / 2, 50, 36, White, .5f, 4);
    }
    void Bracket()
    {
        var a = Data.Teams[mine]; Backdrop(C(120, 60, 150), C(30, 22, 70)); if (round == 2) { Backdrop(Mix(a.Kit, Gold, .4f), Mix(a.Kit, Ink, .5f)); SpeedLines(new(W / 2, H * .4f), 420, A(White, .35f), 70); Portrait.Draw(a.Squad[^1], a, new(W / 2, H * .4f), 150, 2); for (int i = 0; i < 70; i++) { var p = new Vector2(Hash(i) * W, (Hash(i + 99) * H + Time * (90 + 90 * Hash(i * 3))) % H); Rect(p.X, p.Y, 9, 14 * MathF.Abs(MathF.Sin(Time * 4 + i)) + 2, i % 3 == 0 ? Gold : i % 3 == 1 ? a.Glow : White); } Text("CHAMPIONS!", W / 2, H - 170, 100, Gold, .5f, 8, -3); Text(a.Name + " win the Sakura Cup", W / 2, H - 88, 28, White, .5f, 3); Text("ENTER", W / 2, H - 40, 20, White, .5f, 2); return; }
        Text("SAKURA CUP", W / 2, 70, 56, White, .5f, 5); void Box(string n, float x, float y, Color c, bool on) { Slant(x - 160, y - 28, 320, 56, 14, Ink); Slant(x - 154, y - 23, 14, 46, 11, c); Text(n, x, y, 26, on ? Gold : White, .5f); } var li = A(White, .7f);
        DrawLineEx(new(420, 220), new(W / 2, H / 2), 4, li); DrawLineEx(new(420, 330), new(W / 2, H / 2), 4, li); DrawLineEx(new(420, H - 330), new(W / 2, H / 2), 4, li); DrawLineEx(new(420, H - 220), new(W / 2, H / 2), 4, li); float[] ys = { 220, 330, H - 330, H - 220 }; for (int i = 0; i < 4; i++) Box(Data.Teams[draw[i]].Name, 300, ys[i] + (i > 1 ? 0 : 0), Data.Teams[draw[i]].Kit, i == 0); Text("FINAL", 860, H / 2 - 92, 28, Gold, .5f, 3); if (round >= 1) { Box(a.Name, 860, H / 2 - 40, a.Kit, true); Box(Data.Teams[opp].Name, 860, H / 2 + 34, Data.Teams[opp].Kit, false); } else Box(lost ? semi : "?", 860, H / 2, C(120, 120, 140), false);
        Text(lost ? "Knocked out. Train hard and come back." : round == 0 ? $"Semi-final: beat {Data.Teams[draw[1]].Name}" : "One match from glory", W / 2, H - 120, 28, White, .5f, 3); Text(lost ? "ENTER for menu" : "ENTER to play", W / 2, H - 70, 20, White, .5f, 2);
    }
    void Help()
    {
        Rect(0, 0, W, H, A(C(16, 14, 40), .88f)); Text("HOW TO PLAY", 70, 62, 48, Gold); (string, string, string)[] r = { ("Arrows / WASD", "Move and aim", "Left stick"), ("Shift", "Sprint", "RB / RT"), ("J  or  Z", "Pass, or switch player when defending", "A"), ("K  or  X", "Hold to shoot, or slide tackle when defending", "B / X"), ("L  or  C", "Lob or cross", "Y"), ("SPACE", "Special shot, when the SPIRIT bar is full", "LT"), ("Esc  or  P", "Pause", "Start"), ("M / N", "Music / all sound", "") };
        Text("KEYS", 70, 122, 18, A(White, .6f)); Text("GAMEPAD", 1010, 122, 18, A(White, .6f)); for (int i = 0; i < r.Length; i++) { float y = 158 + i * 45; if (i % 2 == 0) Rect(56, y - 21, W - 112, 42, A(White, .07f)); Text(r[i].Item1, 70, y, 23, White); Text(r[i].Item2, 330, y, 21, White); Text(r[i].Item3, 1010, y, 21, C(150, 220, 255)); }
        string[] tips = { "The thin green bar is stamina, so sprint in bursts. You attack to the right. Hold up or down while you shoot to pick a corner of the goal.", "Tap K as a pass or cross reaches you for a first-time volley or header.", "Good passes, tackles and shots fill the SPIRIT bar. The special works once you are past halfway." }; for (int i = 0; i < 3; i++) Text(tips[i], 70, 542 + i * 30, 19, Paper); Text("ENTER to go back", W - 60, H - 36, 20, Gold, 1);
    }
    void Pause() { Rect(0, 0, W, H, A(Ink, .6f)); Text("PAUSED", W / 2, H * .28f, 70, White, .5f, 6); string[] it = { "RESUME", "HOW TO PLAY", "LEAVE MATCH" }; for (int i = 0; i < 3; i++) Item(it[i], W / 2 - 170, H * .42f + i * 58, 340, sel == i); }

    // used by the screenshot tool
    public void Force(Screen s, Match m = null, int a = 0, int b = 1, int sk = 0, float tt = 5) { Scr = s; t = tt; mine = a; opp = b; if (m != null) { M = m; demo = false; } Stadium.Sky = (Sky)sk; helpBack = Screen.Title; }
    public void ForceCup(int r) { cup = true; round = r; }
}
