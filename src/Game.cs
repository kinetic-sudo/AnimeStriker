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
    Vector2 cam; float camZ = 14.5f, tilt = .30f, foc = 1520; bool demo = true; string[] diffN = { "Easy", "Normal", "Hard" }, lenN = { "2 x 1:30", "2 x 2:30", "2 x 4:00" }, skyN = { "Afternoon", "Sunset", "Night" };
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
        var b = M.Ball; float tx = b.X, ty = b.Y, z = 14.5f, ti = .30f, f = 1520; if (M.Owner != null) tx += Match.Dir(M.Owner.Side) * 4 + M.Owner.Vel.X * .35f; bool cine = false;
        if (Scr is Screen.Title or Screen.Help && helpBack == Screen.Title) { z = 7.5f; ti = .1f; f = 1250; tx = b.X * .8f; ty = -4; }
        else if (M.CutT >= 0) { tx = M.CutP.Pos.X; ty = M.CutP.Pos.Y; f = 2300; }
        else if (M.Phase == Phase.Goal && M.PhaseT > .9f) { tx = M.Scorer.Pos.X + 4.5f; ty = M.Scorer.Pos.Y; z = 6.5f; ti = .2f; f = 1900; cine = true; }
        else if (M.Phase == Phase.Replay && M.Rec.Count > 0) { var r = M.Rec[Math.Clamp(M.RepI, 0, M.Rec.Count - 1)].Ball; tx = r.X; ty = r.Y; z = 6.5f; ti = .2f; f = 1750; cine = true; }
        else if (M.Spec >= 0) f = 1620; else if (M.Phase == Phase.FullTime || M.Phase == Phase.HalfTime) { z = 7; ti = .1f; f = 1250; ty = -3; tx = 0; }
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
    void World()
    {
        bool rep = M.Phase == Phase.Replay && M.Rec.Count > 0; Snap sn = rep ? M.Rec[Math.Clamp(M.RepI, 0, M.Rec.Count - 1)] : default; var ball = rep ? sn.Ball : M.Ball; int spec = rep ? sn.Spec : M.Spec;
        float cheer = M.Phase is Phase.Goal or Phase.FullTime ? 1 : MathF.Abs(ball.X) > 34 ? .35f : .08f;
        Span<Pose> ps = stackalloc Pose[Match.N * 2]; for (int i = 0; i < Match.N * 2; i++) ps[i] = rep ? sn.P[i] : M.All[i].S;
        bool ingame = !demo && !rep && Scr is Screen.Play or Screen.Pause; var mark = ingame && M.Ctrl != null && M.Phase is Phase.Play or Phase.Restart ? M.Ctrl : null; var recv = ingame && M.Receiver is { Side: 0 } rc && rc != mark ? rc : null;
        // close-ups are focused on the person or ball the camera follows; the match camera keeps everything sharp
        bool goal = M.Phase == Phase.Goal && M.PhaseT > .9f, title = Scr is Screen.Title or Screen.Help && helpBack == Screen.Title; var at = M.CutT >= 0 ? M.CutP.Pos : goal ? M.Scorer.Pos : new Vector2(ball.X, ball.Y); float blur = M.CutT >= 0 ? 1 : goal || rep ? .8f : title ? .45f : 0;
        World3D.Draw(M, ps, ball, cheer, M.Phase == Phase.Goal ? MathF.Exp(-M.PhaseT * 3) * 2 : 0, MathF.Sign(ball.X), mark, recv, blur, MathF.Max(3, Stadium.Depth(at.Y, 1)), M.Flash * .5f);
        Trails(spec, rep); if (mark != null && M.CutT < 0) Marker(mark);
    }
    /// <summary>The faint streak a fast ball leaves in the camera's exposure.</summary>
    void Trails(int spec, bool rep)
    {
        if (rep || M.Owner != null) return; int n = M.Trail.Count, from = Math.Max(1, n - (spec >= 0 ? 7 : 4)); for (int i = from; i < n; i++) { float k = (i - from + 1) / (float)(n - from); if (Vector3.Distance(M.Trail[i], M.Trail[i - 1]) < .24f) continue; float w = Stadium.Scale(M.Trail[i].Y, M.Trail[i].Z) * .10f; DrawLineEx(Stadium.P(M.Trail[i - 1]), Stadium.P(M.Trail[i]), w * 2 * k, A(spec >= 0 ? Mix(M.Teams[M.LastSide].Glow, White, .35f) : White, (spec >= 0 ? .42f : .14f) * k)); }
    }
    void Marker(Player p)
    {
        var top = Stadium.P(p.Pos.X, p.Pos.Y, 2.35f); Tri(top + new Vector2(-8, -9), top + new Vector2(8, -9), top + new Vector2(0, 1), A(Ink, .55f)); Tri(top + new Vector2(-6.5f, -10), top + new Vector2(6.5f, -10), top + new Vector2(0, -1), White);
        if (M.Charging) { var q = Stadium.P(p.Pos.X, p.Pos.Y) + new Vector2(0, 14); Rect(q.X - 36, q.Y, 72, 6, A(Ink, .75f)); Rect(q.X - 35, q.Y + 1, 70 * M.Charge, 4, M.Charge > .85f ? Red : White); }
        if (M.Phase == Phase.Restart) { var f = new Vector2(MathF.Cos(p.S.Face), MathF.Sin(p.S.Face)); var n = new Vector2(-f.Y, f.X); for (int i = 0; i < 5; i++) { var a = p.Pos + f * (1.6f + i * .8f); var e = a + f * .42f; var h = n * .07f; Quad(Stadium.P(a.X + h.X, a.Y + h.Y), Stadium.P(e.X + h.X, e.Y + h.Y), Stadium.P(e.X - h.X, e.Y - h.Y), Stadium.P(a.X - h.X, a.Y - h.Y), A(White, .85f - i * .14f)); } }
    }

    // ---------------------------------------------------------------- television graphics
    static void Panel(float x, float y, float w, float h, float a = .88f) => Rect(x, y, w, h, A(Ink, a));
    /// <summary>A club's colour as a thin bar; very dark colours are lifted so that they show on the dark panels.</summary>
    static Color Tone(TeamDef t) => t.Kit.R + t.Kit.G + t.Kit.B < 260 ? Mix(t.Kit, t.Glow, .35f) : t.Kit;
    void Hud()
    {
        var a = M.Teams[0]; var b = M.Teams[1]; bool clean = M.CutT >= 0 || M.Phase == Phase.Replay || M.Phase == Phase.Goal && M.PhaseT > .9f;
        if (!clean)
        {
            Panel(32, 26, 62, 34); Text($"{M.Minute}:00", 63, 43, 22, White, .5f); Panel(96, 26, 96, 34); Rect(96, 26, 4, 34, Tone(a)); Text(a.Short, 148, 43, 24, White, .5f, true); Rect(192, 26, 74, 34, White); Text($"{M.Score[0]}  {M.Score[1]}", 229, 43, 27, Ink, .5f, true); Rect(228.5f, 34, 1, 18, A(Ink, .3f)); Panel(266, 26, 96, 34); Rect(358, 26, 4, 34, Tone(b)); Text(b.Short, 310, 43, 24, White, .5f, true); if (M.Half == 2) Text("GOLDEN GOAL", 32, 76, 16, White);
            Focus(32, 0); Focus(W - 252, 1); Radar();
            if (M.Phase == Phase.Restart && M.KSide == 0 && M.PhaseT > .8f) Hint(M.Kind == Restart.FreeKick ? "J  pass      L  lob      K  hold to shoot" : "Aim, then  J  pass  or  L  lob");
            else if (M.Clock < 14 && M.Half == 1 && M.Phase == Phase.Play) Hint(M.Owner?.Side == 0 ? "J  pass      K  hold to shoot      L  lob      SHIFT  sprint" : "J  switch player      K  slide tackle      SHIFT  sprint");
        }
        if (M.BannerT > 0 && M.Phase != Phase.Goal && !clean) { float k = Ease((1.5f - M.BannerT) * 5), o = MathF.Min(1, M.BannerT * 4), w = TextW(M.Banner, 26, true) + 56; Rect(32, 86, w * k, 40, A(Ink, .88f * o)); Rect(32, 86, 4, 40, A(White, o)); if (k > .9f) Text(M.Banner, 54, 106, 26, A(White, o), 0, true); }
        if (M.CutT >= 0) CutIn(); if (M.Phase == Phase.Goal) GoalFx();
        if (M.Phase == Phase.Replay) { Panel(32, 26, 104, 34); Disc(new(48, 43), 4.5f, Red); Text("REPLAY", 62, 43, 22, White, 0, true); Text("J  skip", W - 32, H - 34, 19, A(White, .8f), 1); }
        if (M.Phase == Phase.HalfTime && M.PhaseT > 1.4f) Board(M.Half == 2 ? "GOLDEN GOAL" : "HALF TIME", M.Half == 2 ? "Next goal wins" : ""); if (M.Phase == Phase.FullTime && M.PhaseT > 1.8f) Board("FULL TIME", M.Score[0] > M.Score[1] ? a.Name + " win" : M.Score[0] < M.Score[1] ? b.Name + " win" : "Honours even");
        Wipe();
    }
    static void Hint(string s) { float w = TextW(s, 19) + 40; Rect(W / 2 - w / 2, H - 186, w, 32, A(Ink, .72f)); Text(s, W / 2, H - 170, 19, White, .5f); }
    /// <summary>The plate in a bottom corner: who is on the ball, how fresh he is, and how close the special shot is.</summary>
    void Focus(float x, int side)
    {
        var t = M.Teams[side]; var p = side == 0 ? M.Ctrl : M.Owner is { Side: 1 } o ? o : null; float y = H - 88, v = M.Spirit[side]; Panel(x, y, 220, 56); Rect(side == 0 ? x : x + 216, y, 4, 56, Tone(t)); float l = side == 0 ? x + 16 : x + 12;
        if (p != null && M.Phase is Phase.Play or Phase.Restart) { Text(p.Def.Number.ToString(), l, y + 19, 26, A(White, .6f), 0, true); Text(p.Def.Name, l + 34, y + 19, 24, White, 0, true); if (side == 0) { Rect(x + 150, y + 17, 56, 4, A(White, .18f)); Rect(x + 150, y + 17, 56 * p.Stam, 4, p.Stam < .25f ? Red : White); } } else Text(t.Name, l, y + 19, 24, White, 0, true);
        bool full = v >= 1; Rect(l, y + 38, 192, 5, A(White, .18f)); Rect(l, y + 38, 192 * v, 5, full ? Mix(Tone(t), White, .5f + .5f * MathF.Sin(Time * 6)) : Tone(t)); if (full) { string s = side == 0 ? "SPACE  " + t.Special : t.Special + " READY"; Panel(x, y - 28, 220, 26); Text(s, x + 110, y - 15, 18, White, .5f, true); }
    }
    void Radar()
    {
        float w = 196, h = 124, x = W / 2 - w / 2, y = H - h - 24; Panel(x, y, w, h, .55f); var ln = A(White, .28f); DrawRectangleLinesEx(new Rectangle(x + 6, y + 6, w - 12, h - 12), 1, ln); Rect(W / 2 - .5f, y + 6, 1, h - 12, ln); DrawCircleLinesV(new(W / 2, y + h / 2), 16, ln); Vector2 Q(Vector2 p) => new(W / 2 + p.X / Match.HX * (w / 2 - 6), y + h / 2 - p.Y / Match.HY * (h / 2 - 6)); foreach (int s in new[] { -1, 1 }) DrawRectangleLinesEx(new Rectangle(s < 0 ? x + 6 : x + w - 36, y + h / 2 - 24, 30, 48), 1, ln);
        foreach (var p in M.All) { var q = Q(p.Pos); if (p == M.Ctrl) Disc(q, 5.5f, White); Disc(q, 3.4f, p.Gk ? p.Team.GkKit : Tone(p.Team)); } Disc(Q(new(M.Ball.X, M.Ball.Y)), 2.6f, White);
    }
    /// <summary>The club-coloured sweep that hides a cut to another camera.</summary>
    void Wipe()
    {
        if (M.Wipe < 0) return; float x = -W * 1.5f + M.Wipe * W * 3.1f; var t = M.Teams[M.Phase == Phase.Goal || M.Phase == Phase.Replay ? M.LastSide : M.KSide]; void Band(float a, float b, Color c) => Quad(new(x + a, 0), new(x + b, 0), new(x + b - 160, H), new(x + a - 160, H), c); Band(-70, 0, Tone(t)); Band(0, W * 1.45f, Ink); Band(W * 1.45f, W * 1.45f + 70, Tone(t)); Text(t.Name, x + W * .72f, H / 2, 70, White, .5f, true);
    }
    /// <summary>Darkens one side of the picture so that a person and text stand out from it.</summary>
    static void Side(bool right, float w, float a) { var c = A(Ink, a); var z = A(Ink, 0); if (right) DrawRectangleGradientEx(new Rectangle(W - w, 0, w, H), z, z, c, c); else DrawRectangleGradientEx(new Rectangle(0, 0, w, H), c, c, z, z); }
    void CutIn()
    {
        float k = M.CutT, o = Ease(k * 4) * (1 - Ease((k - 1.5f) * 5)); var p = M.CutP; var t = p.Team; bool r = p.Side == 1; Side(r, W * .85f, .92f * o); float bar = 46 * o; Rect(0, 0, W, bar, Ink); if (o > .3f) { float px = r ? W - 270 + 40 * (1 - Ease(k * 2)) - k * 10 : 270 - 40 * (1 - Ease(k * 2)) + k * 10; Portrait.Draw(p.Def, t, new(px, H * .40f), 118, 1, false, r); }
        float x = r ? W - 560 : 560, ax = r ? 1 : 0, q = Ease((k - .2f) * 3) * o; Text(p.Def.Name, x, H * .60f - 58, 26, A(White, .75f * q), ax); Text(t.Special, x, H * .60f, 84, A(White, q), ax, true); float w = TextW(t.Special, 84, true) * q; Rect(r ? x - w : x, H * .60f + 48, w, 5, Tone(t)); Rect(0, H - bar, W, bar, Ink);
    }
    void GoalFx()
    {
        float k = M.PhaseT; var t = M.Teams[M.Goals[^1].side]; if (k < .9f) { float w = W * Ease(k * 4); Rect(0, H * .5f - 62, w, 124, A(Ink, .86f)); Rect(0, H * .5f - 62, w, 5, Tone(t)); if (k > .15f) Text("GOAL", W / 2, H * .5f + 3, 128, A(White, Ease((k - .15f) * 5)), .5f, true); return; }
        float s = Ease((k - .9f) * 2.5f); Side(true, W * .7f, .85f * s); if (!M.OwnGoal) Portrait.Draw(M.Scorer.Def, M.Scorer.Team, new(W - 250 + 60 * (1 - s), H * .40f), 112, 2, M.Scorer.Gk);
        float y = H - 128, x = W - 640; Rect(x, y, 608 * s, 78, A(Ink, .94f)); Rect(x, y, 5, 78, Tone(t)); if (s < .8f) return; if (!M.OwnGoal) Text(M.Scorer.Def.Number.ToString(), x + 26, y + 40, 52, A(White, .5f), 0, true); float tx = x + (M.OwnGoal ? 26 : 92); Text(M.Goals[^1].name, tx, y + 28, 38, White, 0, true); Text($"{t.Name}   {M.Goals[^1].min}'", tx, y + 58, 20, A(White, .7f)); Text($"{M.Score[0]}  -  {M.Score[1]}", x + 584, y + 40, 50, White, 1, true);
    }
    void Board(string head, string sub)
    {
        Rect(0, 0, W, H, A(Ink, .62f)); const float w = 720; float x = W / 2 - w / 2, y = H / 2 - 240; Panel(x, y, w, 480, .94f); var a = M.Teams[0]; var b = M.Teams[1]; Rect(x, y, w / 2, 5, Tone(a)); Rect(W / 2, y, w / 2, 5, Tone(b)); Text(head, W / 2, y + 40, 24, A(White, .7f), .5f, true); Text(a.Name, x + 200, y + 104, 36, White, .5f, true); Text(b.Name, x + w - 200, y + 104, 36, White, .5f, true); Text($"{M.Score[0]} - {M.Score[1]}", W / 2, y + 104, 74, White, .5f, true); if (sub != "") Text(sub, W / 2, y + 160, 20, A(White, .7f), .5f);
        for (int sd = 0; sd < 2; sd++) { var g = M.Goals.Where(z => z.side == sd).TakeLast(4).ToList(); for (int i = 0; i < g.Count; i++) Text($"{g[i].name}  {g[i].min}'", sd == 0 ? x + 200 : x + w - 200, y + 144 + i * 22, 18, A(White, .7f), .5f); }
        float ps = M.Poss[0] / MathF.Max(1, M.Poss[0] + M.Poss[1]) * 100; var rows = new (string n, float a, float b, string u)[] { ("Possession", MathF.Round(ps), 100 - MathF.Round(ps), "%"), ("Shots", M.Shots[0], M.Shots[1], ""), ("On target", M.OnTarget[0], M.OnTarget[1], "") };
        for (int i = 0; i < 3; i++) { var (n, l, r, u) = rows[i]; float yy = y + 268 + i * 52, f = l + r > 0 ? l / (l + r) : .5f, bw = w - 200; Text(n, W / 2, yy, 20, A(White, .75f), .5f); Text(l + u, x + 100, yy, 26, White, 0, true); Text(r + u, x + w - 100, yy, 26, White, 1, true); Rect(x + 100, yy + 18, bw * f - 2, 4, Tone(a)); Rect(x + 100 + bw * f + 2, yy + 18, bw * (1 - f) - 2, 4, Tone(b)); }
        Text("ENTER  continue", W / 2, y + 448, 19, A(White, .8f), .5f);
    }

    // ---------------------------------------------------------------- menus
    /// <summary>A dark studio wall with one pool of coloured light.</summary>
    static void Stage(Color c, float x, float y, float r = 700) { Rect(0, 0, W, H, C(9, 11, 16)); DrawCircleGradient((int)x, (int)y, r, A(Mix(c, Ink, .35f), .85f), A(Mix(c, Ink, .5f), 0)); GradV(0, H * .55f, W, H * .45f, A(C(9, 11, 16), 0), C(9, 11, 16, 240)); }
    static void Item(string s, float x, float y, float w, bool on) { if (on) Rect(x, y - 24, w, 48, White); Text(s, x + 20, y + 1, 30, on ? Ink : A(White, .82f), 0, true); }
    static void Keys(string s) => Text(s, 72, H - 40, 18, A(White, .65f));
    void Title()
    {
        Side(false, W * .75f, .94f); var t = Data.Teams[(int)(Time / 8) % Cnt]; float k = Ease((Time % 8) * 1.6f) * Ease((8 - Time % 8) * 3); Side(true, W * .5f, .55f); if (k > .02f) Portrait.Draw(t.Squad[^1], t, new(965 + 40 * (1 - k), H * .37f), 118, 0, false, true); if (k > .5f) { Panel(W - 252, H - 100, 220, 56); Rect(W - 36, H - 100, 4, 56, Tone(t)); Text(t.Squad[^1].Name, W - 236, H - 81, 26, White, 0, true); Text(t.Name + "  captain", W - 236, H - 58, 17, A(White, .7f)); }
        Text("ANIME", 72, 128, 64, A(White, .85f), 0, true); Text("STRIKER", 70, 206, 128, White, 0, true); string[] it = { "Quick match", "Sakura Cup", "How to play", "Quit" }; for (int i = 0; i < 4; i++) Item(it[i], 72, 340 + i * 54, 330, sel == i); Keys("Arrows  choose      ENTER  confirm      M  music      N  mute");
    }
    void Teams()
    {
        var a = Data.Teams[mine]; var b = Data.Teams[opp]; Stage(Tone(a), cup ? 930 : 800, H * .35f); if (!cup) DrawCircleGradient(1130, (int)(H * .35f), 460, A(Mix(Tone(b), Ink, .4f), .7f), A(Mix(Tone(b), Ink, .5f), 0)); if (!cup) Portrait.Draw(b.Squad[^1], b, new(1090, H * .31f), 74, 0, false, true); Portrait.Draw(a.Squad[^1], a, new(cup ? 930 : 790, H * .33f), cup ? 104 : 92, 0);
        Text(cup ? "Sakura Cup" : "Quick match", 72, 72, 46, White, 0, true); Rect(0, H - 236, W, 236, C(9, 11, 16, 236)); Rect(0, H - 236, W, 1, A(White, .2f)); string[] st = { "Speed", "Shooting", "Technique", "Defence" }; float Av(TeamDef t, int s) => t.Squad.Average(p => s == 0 ? p.Speed : s == 1 ? p.Shot : s == 2 ? p.Tech : p.Def);
        void Stats(TeamDef t, float x) { Rect(x, H - 210, 4, 34, Tone(t)); Text(t.Name, x + 16, H - 192, 34, White, 0, true); for (int i = 0; i < 4; i++) { float y = H - 156 + i * 26, v = Math.Clamp((Av(t, i) - .35f) / .5f, .08f, 1); Text(st[i], x, y, 19, A(White, .8f)); Rect(x + 86, y - 2, 170, 4, A(White, .16f)); Rect(x + 86, y - 2, 170 * v, 4, White); } }
        Stats(a, 640); if (!cup) Stats(b, 952); Text(a.Special, 72, H - 192, 34, White, 0, true); Text("Special shot", 72, H - 164, 19, A(White, .7f)); Text($"Captain {a.Squad[^1].Name}, number {a.Squad[^1].Number}. {a.Motto}.", 72, H - 124, 20, A(White, .85f)); Keys("Arrows  change      ENTER  start      ESC  back");
        var l = new List<(string, string)> { ("Your team", a.Name) }; if (!cup) l.Add(("Opponent", b.Name)); l.Add(("Level", diffN[diff])); l.Add(("Length", lenN[len])); l.Add(("Time of day", skyN[sky])); for (int i = 0; i < l.Count; i++) { float y = 150 + i * 56; bool on = row == i; Rect(72, y - 24, 470, 48, on ? White : A(White, .07f)); var c = on ? Ink : White; Text(l[i].Item1, 92, y, 21, A(c, .7f)); Text(l[i].Item2, 384, y, 25, c, .5f, true); if (on) { Tri(new(248, y), new(257, y - 6), new(257, y + 6), Ink); Tri(new(520, y), new(511, y - 6), new(511, y + 6), Ink); } }
    }
    void Versus()
    {
        var a = Data.Teams[mine]; var b = Data.Teams[opp]; float k = Ease(t * 2); Stage(Tone(a), 280, H * .4f, 640); DrawCircleGradient((int)W - 280, (int)(H * .4f), 640, A(Mix(Tone(b), Ink, .35f), .85f), A(Mix(Tone(b), Ink, .5f), 0)); Portrait.Draw(a.Squad[^1], a, new(320 - 60 * (1 - k) + t * 5, H * .36f), 108, 0); Portrait.Draw(b.Squad[^1], b, new(W - 320 + 60 * (1 - k) - t * 5, H * .36f), 108, 0, false, true);
        Rect(0, H - 190, W, 190, C(9, 11, 16, 238)); Rect(0, H - 190, W / 2, 4, Tone(a)); Rect(W / 2, H - 190, W / 2, 4, Tone(b)); Text(a.Name, W / 2 - 70, H - 118, 56, A(White, k), 1, true); Text(b.Name, W / 2 + 70, H - 118, 56, A(White, k), 0, true); Text("v", W / 2, H - 118, 36, A(White, .6f), .5f); Text(cup ? round == 0 ? "Sakura Cup semi-final" : "Sakura Cup final" : skyN[sky] + " kick-off", W / 2, H - 58, 21, A(White, .75f), .5f);
    }
    void Bracket()
    {
        var a = Data.Teams[mine]; if (round == 2) { Stage(Tone(a), W / 2, H * .4f, 820); for (int i = 0; i < 90; i++) { float sp = 40 + 60 * Hash(i * 3), x = Hash(i) * W + MathF.Sin(Time * 1.3f + i) * 18, y = (Hash(i + 99) * (H + 40) + Time * sp) % (H + 40) - 20, s = 2 + 3 * Hash(i * 7); Rect(x, y, s, s * (.4f + 1.4f * MathF.Abs(MathF.Sin(Time * 3 + i))), A(i % 3 == 0 ? Tone(a) : i % 3 == 1 ? Gold : White, .75f)); } Portrait.Draw(a.Squad[^1], a, new(W / 2, H * .34f), 112, 2); Rect(0, H - 200, W, 200, C(9, 11, 16, 232)); Rect(0, H - 200, W, 4, Tone(a)); Text("Champions", W / 2, H - 132, 88, White, .5f, true); Text(a.Name + " win the Sakura Cup", W / 2, H - 72, 24, A(White, .8f), .5f); Text("ENTER  continue", W / 2, H - 32, 18, A(White, .65f), .5f); return; }
        Stage(Tone(a), W / 2, H * .45f); Text("Sakura Cup", 72, 72, 46, White, 0, true); void Box(string n, float x, float y, Color c, bool on) { Rect(x, y - 26, 340, 52, on ? White : A(White, .09f)); Rect(x, y - 26, 5, 52, c); Text(n, x + 24, y, 27, on ? Ink : White, 0, true); } var li = A(White, .35f); float m = H / 2;
        void Link(float y0, float y1) { Rect(500, y0, 60, 1.5f, li); Rect(500, y1, 60, 1.5f, li); Rect(560, y0, 1.5f, y1 - y0 + 1.5f, li); } float[] ys = { m - 150, m - 90, m + 90, m + 150 }; Link(ys[0], ys[1]); Link(ys[2], ys[3]); Rect(560, m - 120, 110, 1.5f, li); Rect(560, m + 120, 110, 1.5f, li); Rect(670, m - 120, 1.5f, 241.5f, li); Rect(670, m, 90, 1.5f, li); for (int i = 0; i < 4; i++) Box(Data.Teams[draw[i]].Name, 160, ys[i], Tone(Data.Teams[draw[i]]), i == 0); Text("Final", 760, m - 82, 22, A(White, .7f)); if (round >= 1) { Box(a.Name, 760, m - 32, Tone(a), true); Box(Data.Teams[opp].Name, 760, m + 32, Tone(Data.Teams[opp]), false); } else Box(lost ? semi : "To be decided", 760, m, C(120, 124, 134), false);
        Text(lost ? "Knocked out in the " + (round == 0 ? "semi-final" : "final") : round == 0 ? $"Semi-final against {Data.Teams[draw[1]].Name}" : $"Final against {Data.Teams[opp].Name}", 72, H - 92, 30, White, 0, true); Keys(lost ? "ENTER  menu" : "ENTER  play      ESC  leave the cup");
    }
    void Help()
    {
        Rect(0, 0, W, H, A(C(9, 11, 16), .86f)); Text("How to play", 72, 72, 46, White, 0, true); (string, string, string)[] r = { ("Arrows / WASD", "Move and aim", "Left stick"), ("Shift", "Sprint", "RB / RT"), ("J  or  Z", "Pass, or switch player when defending", "A"), ("K  or  X", "Hold to shoot, or slide tackle when defending", "B / X"), ("L  or  C", "Lob or cross", "Y"), ("Space", "Special shot, when your club's bar is full", "LT"), ("Esc  or  P", "Pause", "Start"), ("M / N", "Music / all sound", "") };
        Text("Keyboard", 72, 128, 18, A(White, .6f)); Text("Gamepad", 1040, 128, 18, A(White, .6f)); for (int i = 0; i < r.Length; i++) { float y = 164 + i * 44; Rect(72, y - 22, W - 144, 1, A(White, .14f)); Text(r[i].Item1, 72, y, 24, White, 0, true); Text(r[i].Item2, 330, y, 22, A(White, .9f)); Text(r[i].Item3, 1040, y, 22, White); }
        string[] tips = { "The thin bar beside your player's name is stamina, so sprint in bursts. You attack to the right. Hold up or down while shooting to pick a corner.", "Tap K as a pass or cross reaches you for a first-time volley or header.", "Good passes, tackles and shots fill the coloured bar under the name. The special shot works once you are past halfway." }; for (int i = 0; i < 3; i++) Text(tips[i], 72, 552 + i * 30, 20, A(White, .85f)); Keys("ENTER  back");
    }
    void Pause() { Rect(0, 0, W, H, A(Ink, .55f)); Side(false, W * .7f, .9f); Text("Paused", 72, 128, 72, White, 0, true); Text($"{M.Teams[0].Name}  {M.Score[0]} - {M.Score[1]}  {M.Teams[1].Name}", 74, 190, 24, A(White, .75f)); string[] it = { "Resume", "How to play", "Leave match" }; for (int i = 0; i < 3; i++) Item(it[i], 72, 280 + i * 54, 330, sel == i); }

    // used by the screenshot tool
    public void Force(Screen s, Match m = null, int a = 0, int b = 1, int sk = 0, float tt = 5) { Scr = s; t = tt; mine = a; opp = b; if (m != null) { M = m; demo = false; } Stadium.Sky = (Sky)sk; helpBack = Screen.Title; }
    public void ForceCup(int r) { cup = true; round = r; }
}
