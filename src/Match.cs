using System.Numerics;
using static AnimeStriker.Gfx;
namespace AnimeStriker;

enum Act : byte { None, Kick, Slide, Fall, Dive, Cheer, Sad, Header, Stagger }
enum Phase { Restart, Play, Dead, Goal, Replay, HalfTime, FullTime }
enum Restart { KickOff, ThrowIn, Corner, GoalKick, FreeKick }

/// <summary>Everything needed to draw a player; the goal replay stores these.</summary>
struct Pose
{
    public Vector2 Pos, Tilt; public float Face, Run, Spd, ActT, Roll; public Act Act; public bool Hold, Throw, Ready;
    // the action being left behind: Rig blends from it to the current one while Mix goes from 0 to 1
    public Act From; public float FromT, Mix;
    public void To(Act a) { From = Act; FromT = ActT; Mix = 0; Act = a; ActT = 0; }
}

class Player
{
    public TeamDef Team; public PlayerDef Def; public int Side, Idx; public Pose S;
    public Vector2 Vel, ActDir, Goal; public float Busy, TackleCd, Think, Safe, Stam = 1; public bool Sprint, HitDone;
    public bool Gk => Idx == 0;
    public Vector2 Pos { get => S.Pos; set => S.Pos = value; }
    public void Do(Act a, float busy) { S.To(a); Busy = busy; HitDone = false; }
}
struct Input
{
    public Vector2 Move; public bool Sprint, Pass, Lob, ShootDown, ShootHeld, ShootUp, Special, Switch;
}
struct Snap { public Pose[] P; public Vector3 Ball; public int Spec; }
struct Fx { public Vector3 P, V; public Raylib_cs.Color C; public float Life, Max, Size, Grav; public int Kind; }

/// <summary>The football simulation: physics, rules and computer players. Contains no drawing code.</summary>
class Match
{
    // pitch, in metres (half sizes: 100 x 64). Team 0 attacks to the right.
    public const int N = 11, Last = N - 1; public const float HX = 50, HY = 32, GW = 3.66f, GH = 2.44f, R = .13f, Box = 16.5f;
    public readonly TeamDef[] Teams; public readonly Player[] All = new Player[N * 2];
    public readonly int Human; // 0, or -1 when the computer plays both sides
    public float Diff, HalfLen; public bool NeedWinner;

    public Vector3 Ball, BV; public Player Owner, LastKick, Receiver, Ctrl; public int LastSide, Spec = -1;
    public float KickT, Curl, SpecT; public readonly List<Vector3> Trail = new();
    public int[] Score = new int[2]; public int[] Shots = new int[2], OnTarget = new int[2]; public float[] Poss = new float[2]; public float[] Spirit = { .35f, .35f };
    public Phase Phase; public Restart Kind; public int KSide; public Vector2 Spot; public Player Taker; public float PhaseT, Clock; public int Half = 1;
    public float Charge; public bool Charging; float shotBuf, passBuf, ctrlCd; bool lobBuf; Vector2 stick;
    public Player Scorer; public bool OwnGoal; public List<(int side, string name, int min)> Goals = new();
    public float CutT = -1; public Player CutP; Vector3 cutTarget;
    public float Wipe = -1; bool wiped; Action onWipe;
    public string Banner = ""; public float BannerT; public float Shake, HitStop, Flash;
    public readonly List<Fx> Fxs = new(); public readonly List<Snap> Rec = new(); public int RepI; public float RepF;
    public bool Quiet; float recAcc;

    public Match(TeamDef a, TeamDef b, int human, float diff, float halfLen, bool needWinner)
    {
        Teams = new[] { a, b }; Human = human; Diff = diff; HalfLen = halfLen; NeedWinner = needWinner;
        for (int i = 0; i < N * 2; i++) { int s = i / N; All[i] = new Player { Team = Teams[s], Def = Teams[s].Squad[i % N], Side = s, Idx = i % N }; }
        Place(Restart.KickOff, 0, Vector2.Zero);
    }
    public static float Dir(int side) => side == 0 ? 1 : -1;
    Player Keeper(int s) => All[s * N];
    IEnumerable<Player> Side(int s) { for (int i = 0; i < N; i++) yield return All[s * N + i]; }
    static Vector2 XY(Vector3 v) => new(v.X, v.Y);
    static Vector2 Norm(Vector2 v) { float l = v.Length(); return l < 1e-4f ? Vector2.Zero : v / l; }
    static Vector2 Rot(Vector2 v, float a) => new(v.X * MathF.Cos(a) - v.Y * MathF.Sin(a), v.X * MathF.Sin(a) + v.Y * MathF.Cos(a));
    void Snd(string s, float v = 1, float p = 1) { if (!Quiet) Audio.Play(s, v, p); }
    public int Minute => Math.Min(Half == 3 ? 120 : Half * 45, (int)((Half - 1) * 45 + Clock / HalfLen * (Half == 3 ? 30 : 45)) + 1);
    public Vector2 OppGoal(int side) => new(Dir(side) * HX, 0);
    (float d, Player p) Nearest(Vector2 at, int side, bool gk = false, Player not = null)
    {
        float b = 1e9f; Player r = null;
        foreach (var p in Side(side)) { if (p == not || (p.Gk && !gk) || p.S.Act == Act.Fall) continue; float d = Vector2.Distance(p.Pos, at); if (d < b) { b = d; r = p; } }
        return (b, r);
    }

    // ------------------------------------------------------------------ formation: 4-3-3. 0 keeper, 1-4 defence, 5-7 midfield, 8-9 wings, 10 striker
    static readonly Vector2[] Form = { new(-.95f, 0), new(-.55f, -.66f), new(-.62f, -.21f), new(-.62f, .21f), new(-.55f, .66f), new(-.32f, 0), new(-.18f, -.36f), new(-.18f, .36f), new(.16f, -.7f), new(.16f, .7f), new(.24f, 0) };
    Vector2 Home(Player p)
    {
        var f = Form[p.Idx]; float d = Dir(p.Side), bx = Ball.X * d / HX; bool att = LastSide == p.Side;
        float x = f.X + bx * .52f + (att ? .16f + (p.Idx >= 5 ? .1f : 0) : -.06f), y = f.Y * (att ? 1.05f : .72f) + Ball.Y / HY * (att ? .14f : .34f);
        x = Math.Clamp(x, -.84f, p.Idx >= 8 ? .84f : p.Idx >= 5 ? .66f : p.Idx is 1 or 4 ? .45f : .12f);
        float w = Time * .5f + p.Idx * 2.1f + p.Side;
        return new Vector2(x * HX * d + MathF.Sin(w) * 1.8f, Math.Clamp(y * HY + MathF.Cos(w * .8f) * 1.8f, -HY + 2, HY - 2));
    }

    // ------------------------------------------------------------------ restarts
    void Transition(Action a) { Wipe = 0; wiped = false; onWipe = a; }
    void Place(Restart k, int side, Vector2 spot)
    {
        Kind = k; KSide = side; Spot = spot; Phase = Phase.Restart; PhaseT = 0; LastSide = side; Spec = -1; Receiver = null; BV = default; Curl = 0; Charging = false; Trail.Clear(); Rec.Clear();
        Ball = new(spot, R);
        foreach (var p in All)
        {
            p.Vel = default; p.Do(Act.None, 0); p.S.Hold = p.S.Throw = p.S.Ready = false; p.Safe = 0; p.TackleCd = 0;
            var h = p.Gk ? new Vector2(-Dir(p.Side) * (HX - 1), 0) : Home(p);
            if (k == Restart.KickOff) { h = new(Form[p.Idx].X * HX * Dir(p.Side) * .8f, Form[p.Idx].Y * HY * .9f); if (h.X * Dir(p.Side) > -1) h.X = -Dir(p.Side) * 3; if (p.Idx == Last && p.Side != side) h.X = -Dir(p.Side) * 10; }
            if (k == Restart.Corner && !p.Gk && p.Idx >= 1 && (p.Side != side || p.Idx is > 4 or 2))
                h = new(Dir(side) * (HX - 4 - 2.4f * (p.Idx % 5) - (p.Side == side ? 1.5f : 0)), (p.Idx - 5.5f) * 2.1f + (p.Side == side ? 1 : 0));
            p.Pos = h; p.S.Face = Dir(p.Side) > 0 ? 0 : MathF.PI; p.S.Mix = 1; p.S.Tilt = default; p.Stam = MathF.Min(1, p.Stam + .12f);
        }
        Taker = k == Restart.GoalKick ? Keeper(side) : k == Restart.KickOff ? All[side * N + Last] : k == Restart.Corner ? All[side * N + (spot.Y > 0 ? 9 : 8)] : Nearest(spot, side).p;
        var inward = k switch { Restart.KickOff => new Vector2(-Dir(side), 0), Restart.ThrowIn => new Vector2(0, -MathF.Sign(spot.Y)), Restart.Corner => Norm(OppGoal(side) - new Vector2(Dir(side) * 7, 0) - spot), _ => new Vector2(Dir(side), 0) };
        Taker.Pos = spot - inward * .55f; Taker.S.Face = MathF.Atan2(inward.Y, inward.X); Taker.S.Throw = k == Restart.ThrowIn;
        Owner = Taker; Separate(true);
        if (Human == side) Ctrl = Taker; else if (Human >= 0) Ctrl = Nearest(spot, Human).p;
        string[] names = { "KICK OFF", "THROW IN", "CORNER KICK", "GOAL KICK", "FREE KICK" };
        Say(names[(int)k]); if (k is Restart.KickOff or Restart.FreeKick) Snd("whistle", .4f);
    }
    void Separate(bool instant)
    {
        float gap = Kind == Restart.ThrowIn ? 3 : 9.15f; foreach (var p in Side(1 - KSide)) { var d = p.Pos - Spot; float l = d.Length(); if (l < gap && !p.Gk) p.Pos = Spot + (l < .1f ? new Vector2(-Dir(p.Side), 0) : d / l) * gap; }
    }
    public void Say(string s) { Banner = s; BannerT = 1.5f; }
    void OutOfPlay(Restart k, int side, Vector2 spot)
    {
        Phase = Phase.Dead; PhaseT = 0; Owner = null; Spec = -1; Charging = false; Snd("whistle", .3f);
        onWipe = () => Place(k, side, spot); wiped = false;
    }

    // ------------------------------------------------------------------ main update
    public void Update(float dt, Input inp)
    {
        // the keys only know 8 directions: ease between them so runs curve and releasing a diagonal does not twist the player
        stick = inp.Move == default ? stick * MathF.Exp(-dt * 30) : stick + (inp.Move - stick) * (1 - MathF.Exp(-dt * 20)); if (stick.LengthSquared() < .01f) stick = default;
        BannerT -= dt; Shake = MathF.Max(0, Shake - dt * 2.2f); Flash = MathF.Max(0, Flash - dt * 2.5f);
        UpdateFx(dt);
        if (Wipe >= 0) { Wipe += dt / .55f; if (Wipe > .5f && !wiped) { wiped = true; onWipe?.Invoke(); } if (Wipe >= 1) Wipe = -1; if (!wiped) return; }
        if (CutT >= 0) { CutT += dt; if (CutT > 1.75f) { CutT = -1; ReleaseSpecial(); } return; }
        if (HitStop > 0) { HitStop -= dt; return; }
        PhaseT += dt;
        switch (Phase)
        {
            case Phase.Restart: Players(dt, inp); RestartTick(dt, inp); break;
            case Phase.Play: Clock += dt; Poss[LastSide] += dt; PlayTick(dt, inp); break;
            case Phase.Dead: Players(dt, default); BallPhysics(dt); if (PhaseT > .7f && Wipe < 0) Transition(onWipe); break;
            case Phase.Goal: Players(dt, default); BallPhysics(dt); if (PhaseT > 3.6f && Wipe < 0) { int s = Scorer.Side; int conc = 1 - goalSide; if (Rec.Count > 40) Transition(() => { Phase = Phase.Replay; PhaseT = 0; RepI = 0; RepF = 0; }); else Transition(() => AfterGoal(conc)); } break;
            case Phase.Replay:
                RepF += dt * 60 * (Rec.Count - RepF < 70 ? .4f : .85f); RepI = Math.Min(Rec.Count - 1, (int)RepF);
                if ((RepF >= Rec.Count + 12 || inp.Pass || inp.ShootDown || inp.Special) && Wipe < 0) { int conc = 1 - goalSide; Transition(() => AfterGoal(conc)); }
                break;
            case Phase.HalfTime: Players(dt, default); break;
            case Phase.FullTime: Players(dt, default); break;
        }
        if (Phase == Phase.Play || (Phase == Phase.Goal && PhaseT < 1.1f))
        {
            recAcc += dt; if (recAcc >= 1 / 60f)
            {
                recAcc = 0; if (Rec.Count > 260) Rec.RemoveAt(0);
                Rec.Add(new Snap { P = All.Select(p => p.S).ToArray(), Ball = Ball, Spec = Spec });
            }
        }
    }
    int goalSide;
    void AfterGoal(int conceded)
    {
        if (Half == 3) { EndMatch(); return; }
        Place(Restart.KickOff, conceded, Vector2.Zero);
    }
    void EndMatch() { Phase = Phase.FullTime; PhaseT = 0; Owner = null; BV = default; Snd("whistle3", .5f); Say("FULL TIME"); Audio.Excite(1); foreach (var p in All) { bool win = Score[p.Side] > Score[1 - p.Side]; p.Do(win ? Act.Cheer : Score[0] == Score[1] ? Act.None : Act.Sad, 99); } }
    public void NextHalf()
    {
        int h = Half + 1; Transition(() => { Half = h; Clock = 0; Place(Restart.KickOff, h == 2 ? 1 : Rng.Next(2), Vector2.Zero); });
    }
    void RestartTick(float dt, Input inp)
    {
        Separate(false); Owner = Taker; Taker.Vel = default;
        var f = new Vector2(MathF.Cos(Taker.S.Face), MathF.Sin(Taker.S.Face));
        if (Taker.S.Throw) { Taker.Pos = Spot - f * .1f; Ball = new(Taker.Pos + f * .1f, 2.35f); } else { Taker.Pos = Spot - f * .6f; Ball = new(Spot, R); }
        if (PhaseT < .6f) return;
        bool go = false;
        if (Taker.Side == Human)
        {
            if (inp.Move.LengthSquared() > .1f) Taker.S.Face = Turn(Taker.S.Face, MathF.Atan2(inp.Move.Y, inp.Move.X), .12f);
            if (inp.Pass) go = PassTo(Taker, PickReceiver(Taker, inp.Move), false);
            else if (inp.Lob || (inp.ShootDown && Kind != Restart.FreeKick)) go = PassTo(Taker, PickReceiver(Taker, inp.Move), true);
            else if (Kind == Restart.FreeKick) { ChargeInput(inp, dt); go = Owner == null; }
        }
        else if (PhaseT > 1.5f)
        {
            if (Kind == Restart.FreeKick && Vector2.Distance(Spot, OppGoal(Taker.Side)) < 27) { Shoot(Taker, .6f, AimY(Taker, 0)); go = true; }
            else { var m = Kind == Restart.Corner ? All[Taker.Side * N + Rng.Next(5, N)] : BestPass(Taker, out _); if (m == Taker) m = All[Taker.Side * N + Last]; m ??= Nearest(Taker.Pos, Taker.Side, false, Taker).p; go = PassTo(Taker, m, Kind is Restart.Corner or Restart.GoalKick || Vector2.Distance(m.Pos, Spot) > 20); }
        }
        if (go || Owner == null) { Phase = Phase.Play; PhaseT = 0; Taker.S.Throw = false; }
    }
    void PlayTick(float dt, Input inp)
    {
        Spirit[0] = MathF.Min(1, Spirit[0] + dt * .0035f); Spirit[1] = MathF.Min(1, Spirit[1] + dt * .0035f);
        Players(dt, inp); HumanActions(dt, inp); BallPhysics(dt); if (Phase != Phase.Play) return;
        Control(); Steals(dt); Bounds();
        if (Phase == Phase.Play && Clock >= HalfLen && Spec < 0 && !(MathF.Abs(BV.X) > 12 && Owner == null))
        {
            if (Half == 1) { Phase = Phase.HalfTime; PhaseT = 0; Owner = null; BV *= .2f; Snd("whistle3", .5f); Say("HALF TIME"); }
            else if (Half == 2 && NeedWinner && Score[0] == Score[1]) { Half = 2; Phase = Phase.HalfTime; PhaseT = 0; Owner = null; Snd("whistle3", .5f); Say("GOLDEN GOAL"); }
            else if (Half == 3 && Score[0] == Score[1]) Clock = HalfLen - .01f;
            else EndMatch();
        }
    }

    // ------------------------------------------------------------------ human control
    void HumanActions(float dt, Input inp)
    {
        if (Human < 0) return; shotBuf -= dt; passBuf -= dt; ctrlCd -= dt;
        if (Owner != null && Owner.Side == Human) { if (Ctrl != Owner && !Owner.Gk) { Ctrl = Owner; Charging = false; } }
        else if (Receiver != null && Receiver.Side == Human && !Receiver.Gk) Ctrl = Receiver;
        else
        {
            var at = XY(Ball) + XY(BV) * .35f; var (d, p) = Nearest(at, Human);
            if (p != null && p != Ctrl && (inp.Switch || Ctrl.S.Act == Act.Fall || (ctrlCd <= 0 && Vector2.Distance(Ctrl.Pos, at) > d + (inp.Move == default ? 6 : 14))))
            {
                if (inp.Switch && p == Ctrl) p = Nearest(at, Human, false, Ctrl).p; Ctrl = p; ctrlCd = 1; if (inp.Switch) Snd("move", .4f);
            }
            else if (inp.Switch && p == Ctrl) { var q = Nearest(at, Human, false, Ctrl).p; if (q != null) { Ctrl = q; ctrlCd = 1.5f; Snd("move", .4f); } }
        }
        var c = Ctrl; if (c == null) return;
        if ((inp.Pass || inp.Lob) && LastSide == Human && (Owner != c || c.Busy > 0)) { passBuf = .45f; lobBuf = inp.Lob; } // pressed early: play it as soon as the ball arrives
        if (c.Busy > 0) return;
        if (Owner == c)
        {
            if (shotBuf > 0) { shotBuf = 0; Shoot(c, .55f, AimY(c, inp.Move.Y)); return; }
            if (passBuf > 0) { passBuf = 0; PassTo(c, PickReceiver(c, inp.Move), lobBuf); return; }
            if (inp.Pass) PassTo(c, PickReceiver(c, inp.Move), false);
            else if (inp.Lob) PassTo(c, PickReceiver(c, inp.Move), true);
            else if (inp.Special && Spirit[c.Side] >= 1 && c.Pos.X * Dir(c.Side) > -2) StartSpecial(c);
            else ChargeInput(inp, dt);
        }
        else
        {
            Charging = false;
            if (inp.ShootDown)
            {
                float d = Vector2.Distance(c.Pos, XY(Ball));
                if (Owner == null && LastSide == Human) { if (d < 1.9f && Ball.Z < 2.6f && LastKick != c) FirstTime(c, inp.Move.Y); else shotBuf = .8f; }
                else Slide(c, inp.Move.LengthSquared() > .1f && d > 5 ? inp.Move : XY(Ball) + XY(BV) * .2f - c.Pos);
            }
        }
    }
    void ChargeInput(Input inp, float dt)
    {
        var c = Owner; if (inp.ShootDown) { Charging = true; Charge = 0; }
        if (!Charging) return;
        if (inp.ShootHeld) Charge = MathF.Min(1, Charge + dt / .75f);
        if (inp.ShootUp || !inp.ShootHeld || Charge >= 1) { Charging = false; Shoot(c, MathF.Max(.12f, Charge), AimY(c, inp.Move.Y)); }
    }
    float AimY(Player p, float input)
    {
        if (MathF.Abs(input) > .25f) return MathF.Sign(input) * GW * .8f;
        var k = Keeper(1 - p.Side); float s = k.Pos.Y > p.Pos.Y * .1f ? -1 : 1; return s * GW * Rand(.45f, .85f);
    }
    Player PickReceiver(Player p, Vector2 aim)
    {
        var dir = aim.LengthSquared() > .1f ? Norm(aim) : new Vector2(MathF.Cos(p.S.Face), MathF.Sin(p.S.Face));
        Player best = null; float bs = -1e9f;
        foreach (var m in Side(p.Side)) { if (m == p) continue; var d = m.Pos - p.Pos; float l = d.Length(); float s = Vector2.Dot(d / MathF.Max(l, .1f), dir) * 26 - l * .5f - (m.Gk ? 8 : 0) - (l < 4 ? 8 : 0); if (s > bs) { bs = s; best = m; } }
        return best;
    }

    // ------------------------------------------------------------------ ball actions
    void Release(Player p, Act a, float busy) { Owner = null; LastKick = p; LastSide = p.Side; KickT = 0; Receiver = null; Spec = -1; Curl = 0; Charging = false; p.S.Hold = false; p.Do(a, busy); }
    bool PassTo(Player p, Player m, bool lob)
    {
        if (m == null) return false; bool thr = p.S.Throw;
        float d0 = Vector2.Distance(m.Pos, p.Pos), sp = lob ? 15 : 7.5f + d0 * .62f; float tt = d0 / sp;
        var tgt = m.Pos + m.Vel * tt * .75f; tgt.X = Math.Clamp(tgt.X, -HX + 1, HX - 1); tgt.Y = Math.Clamp(tgt.Y, -HY + 1, HY - 1);
        var d = tgt - XY(Ball); float l = MathF.Max(1, d.Length()); d /= l; p.S.Face = MathF.Atan2(d.Y, d.X);
        float err = (1.1f - p.Def.Tech) * .07f * (p.Side == Human ? .5f : 1); d = Rot(d, Rand(-err, err));
        Release(p, thr ? Act.None : Act.Kick, .28f);
        if (lob || thr) { float t = Math.Clamp(l / 14, .5f, 2f); if (thr) t = Math.Clamp(l / 12, .3f, 1.2f); float z0 = Ball.Z; BV = new(d * l / t * 1.06f, (.4f - z0 + 5.6f * t * t) / t); }
        else BV = new(d * MathF.Min(24, 7.5f + l * .68f), 0);
        Receiver = m; m.Goal = tgt; Spirit[p.Side] = MathF.Min(1, Spirit[p.Side] + .009f); Snd(lob ? "kick" : "pass", .55f, Rand(.92f, 1.08f)); Dust(XY(Ball), 4); return true;
    }
    void Shoot(Player p, float pow, float aimY)
    {
        var g = OppGoal(p.Side); var from = XY(Ball); float dist = Vector2.Distance(g, from), near = Nearest(p.Pos, 1 - p.Side).d;
        float err = (.028f + (1.05f - p.Def.Shot) * .06f) * (1 + (near < 1.8f ? .7f : 0) + MathF.Max(0, pow - .85f) * 5) * (p.Side == Human ? .75f : 1.75f - Diff * .5f);
        var tgt = new Vector2(g.X, aimY); var d = Rot(Norm(tgt - from), Rand(-err, err)); p.S.Face = MathF.Atan2(d.Y, d.X);
        float sp = 19 + 11 * pow + p.Def.Shot * 3, t = dist / (sp * .93f), h = .25f + pow * 2.1f + Rand(-.5f, .5f) * (1 + dist / 25) * .6f; if (pow > .93f) h += Rand(0, 1.6f);
        Release(p, Act.Kick, .4f); BV = new(d * sp, (MathF.Max(.1f, h) - Ball.Z + 5.6f * t * t) / t); Curl = Rand(-1.5f, 1.5f);
        Shots[p.Side]++; Spirit[p.Side] = MathF.Min(1, Spirit[p.Side] + .035f); Snd("kick", .9f, Rand(.9f, 1.05f)); Audio.Excite(.6f); Shake = MathF.Max(Shake, .12f); Dust(from, 9);
        foreach (var k in All) k.HitDone = false; keeperRoll[1 - p.Side] = Rand(0, 1);
    }
    readonly float[] keeperRoll = { .5f, .5f };
    void FirstTime(Player p, float iy)
    {
        bool head = Ball.Z > 1.2f; p.Pos = Vector2.Lerp(p.Pos, XY(Ball), .5f); Shoot(p, head ? .35f : .5f, AimY(p, iy)); if (head) p.Do(Act.Header, .55f); Say(head ? "HEADER!" : "VOLLEY!");
    }
    void Slide(Player p, Vector2 dir) { if (p.Busy > 0) return; dir = Norm(dir); p.ActDir = dir; p.S.Face = MathF.Atan2(dir.Y, dir.X); p.Do(Act.Slide, .95f); Snd("tackle", .5f); }
    void StartSpecial(Player p)
    {
        Spirit[p.Side] = 0; CutT = 0; CutP = p; Charging = false; cutTarget = new(OppGoal(p.Side).X, AimY(p, 0), 0); Snd("charge", .9f); Audio.Excite(.8f);
        p.S.Face = MathF.Atan2(cutTarget.Y - p.Pos.Y, cutTarget.X - p.Pos.X); for (int i = 0; i < 40; i++) Spark(new(p.Pos, 1), p.Team.Glow, 6, .9f);
    }
    void ReleaseSpecial()
    {
        var p = CutP; if (Owner != p) return; var d = Norm(XY(cutTarget) - XY(Ball)); float dist = Vector2.Distance(XY(cutTarget), XY(Ball));
        Release(p, Act.Kick, .7f); Spec = (int)p.Team.El; SpecT = 0; float t = dist / 36f; BV = new(d * 38, (Rand(.7f, 1.9f) - Ball.Z) / t); Shots[p.Side]++; Ball.Z += .1f;
        Snd("boom", 1); Shake = 1; Flash = .8f; HitStop = .06f; keeperRoll[1 - p.Side] = Rand(0, 1); foreach (var q in Side(1 - p.Side)) if (Vector2.Distance(q.Pos, p.Pos) < 3.5f) { q.Do(Act.Fall, 1.5f); q.ActDir = Norm(q.Pos - p.Pos); q.Vel = q.ActDir * 6; }
        for (int i = 0; i < 70; i++) Spark(Ball, p.Team.Glow, 11, .9f); Fxs.Add(new Fx { P = Ball, C = p.Team.Glow, Life = .5f, Max = .5f, Size = 5, Kind = 2 });
    }

    void BallPhysics(float dt)
    {
        KickT += dt; Trail.Add(Ball); if (Trail.Count > 22) Trail.RemoveAt(0);
        if (Owner != null)
        {
            var p = Owner; var f = new Vector2(MathF.Cos(p.S.Face), MathF.Sin(p.S.Face));
            if (p.S.Hold) { Ball = new(p.Pos + f * .4f, 1.25f); BV = default; return; }
            float reach = .48f + p.S.Spd * (p.Sprint ? .085f : .05f) * (1 + .45f * MathF.Sin(p.S.Run)); // a touch every stride, longer when sprinting
            var t = p.Pos + f * reach;
            var old = Ball; var n = Vector2.Lerp(XY(Ball), t, 1 - MathF.Exp(-dt * 18)); Ball = new(n, R + (Ball.Z - R) * MathF.Exp(-dt * 12)); BV = (Ball - old) / MathF.Max(dt, .001f); return;
        }
        if (Spec >= 0)
        {
            SpecT += dt; var el = Teams[LastSide].Glow; var perp = Norm(new Vector2(-BV.Y, BV.X)); float w = (Element)Spec == Element.Thunder ? MathF.Sign(MathF.Sin(SpecT * 34)) * .5f : MathF.Sin(SpecT * 22) * .3f;
            for (int i = 0; i < 4; i++) { float a = SpecT * 40 + i * MathF.PI / 2; Fxs.Add(new Fx { P = Ball + new Vector3(perp * MathF.Cos(a) * .55f + perp * w, MathF.Sin(a) * .55f), V = new Vector3(Rand(-1, 1), Rand(-1, 1), Rand(0, 2)), C = i % 2 == 0 ? el : Mix(el, White, .6f), Life = .5f, Max = .5f, Size = Rand(.14f, .34f) }); }
            Shake = MathF.Max(Shake, .25f);
        }
        else BV.Z -= 11.2f * dt;
        var v = XY(BV); if (Ball.Z > R + .05f) { v *= MathF.Exp(-dt * .12f); var side = new Vector2(-v.Y, v.X); v += side * Curl * dt * .05f; }
        else { float s = v.Length(); s = MathF.Max(0, s - (s * .5f + 1.2f) * dt); v = Norm(v) * s; }
        BV.X = v.X; BV.Y = v.Y; var prev = Ball; Ball += BV * dt;
        if (Ball.Z < R) { Ball.Z = R; if (BV.Z < -1.5f) { BV.Z *= -.55f; BV.X *= .82f; BV.Y *= .82f; if (BV.Z > 2) { Snd("pass", .25f, .8f); Dust(XY(Ball), 3); } } else BV.Z = 0; }
        // frame of the goal
        if (Phase == Phase.Play && MathF.Abs(prev.X) < HX && MathF.Abs(Ball.X) >= HX)
        {
            float k = (HX - MathF.Abs(prev.X)) / MathF.Max(.001f, MathF.Abs(Ball.X) - MathF.Abs(prev.X)), y = prev.Y + (Ball.Y - prev.Y) * k, z = prev.Z + (Ball.Z - prev.Z) * k; int s = Ball.X > 0 ? 0 : 1;
            bool post = MathF.Abs(MathF.Abs(y) - GW) < .17f && z < GH + .1f, bar = MathF.Abs(z - GH) < .15f && MathF.Abs(y) < GW + .1f;
            if (post || bar) { Ball = new(MathF.Sign(Ball.X) * (HX - .1f), y, z); BV.X *= -.5f; if (post) BV.Y += Rand(-3, 3); else BV.Z = Rand(-3, 3); Spec = -1; Snd("post", .9f); Snd("ooh", .8f); Shake = .35f; Say("OFF THE WOODWORK!"); for (int i = 0; i < 14; i++) Spark(Ball, White, 5, .4f); }
            else if (MathF.Abs(y) < GW && z < GH) ScoreGoal(s);
        }
        if (Phase is Phase.Goal && MathF.Abs(Ball.X) > HX) // caught by the net
        {
            float sx = MathF.Sign(Ball.X); if (MathF.Abs(Ball.X) > HX + 2) { Ball.X = sx * (HX + 2); BV *= .12f; Spec = -1; }
            if (MathF.Abs(Ball.Y) > GW - .2f) { Ball.Y = MathF.Sign(Ball.Y) * (GW - .2f); BV.Y *= -.1f; } if (Ball.Z > GH - .2f) { Ball.Z = GH - .2f; BV.Z = 0; }
        }
    }
    void ScoreGoal(int side)
    {
        Score[side]++; OnTarget[side]++; goalSide = side; OwnGoal = LastKick != null && LastKick.Side != side; Scorer = LastKick ?? All[side * N + Last]; Goals.Add((side, Scorer.Def.Name + (OwnGoal ? " (OG)" : ""), Minute));
        Phase = Phase.Goal; PhaseT = 0; Owner = null; Charging = false; Shake = .9f; Flash = .7f; HitStop = .12f; Snd("cheer", 1); Snd("boom", .5f, 1.3f); Snd("whistle", .4f); Audio.Excite(1);
        foreach (var p in All) if (p.S.Act != Act.Dive) p.Do(p.Side == side ? Act.Cheer : Act.Sad, 9);
        for (int i = 0; i < 170; i++) Fxs.Add(new Fx { P = new(Ball.X - Dir(side) * Rand(0, 24), Rand(-14, 16), Rand(5, 14)), V = new(Rand(-2, 2), Rand(-2, 2), Rand(-1, 3)), C = i % 3 == 0 ? Teams[side].Kit : i % 3 == 1 ? Teams[side].Glow : Gold, Life = 4, Max = 4, Size = Rand(.1f, .2f), Grav = 2.2f, Kind = 1 });
    }

    // ------------------------------------------------------------------ winning the ball
    void Gain(Player p)
    {
        bool turn = LastSide != p.Side; Owner = p; Receiver = null; LastSide = p.Side; Spec = -1; p.Safe = turn ? .6f : .3f; p.Think = Rand(.15f, .4f) + (1 - Diff) * .25f; Curl = 0;
        if (p.Gk && MathF.Abs(p.Pos.X) > HX - 10) { p.S.Hold = true; p.Think = 1.1f; }
        if (p.Side == Human && !p.Gk) Ctrl = p;
    }
    void Control()
    {
        if (Owner != null) return; Player best = null; float bd = 9;
        foreach (var p in All)
        {
            if (p.S.Act is Act.Fall or Act.Slide or Act.Stagger || (p == LastKick && KickT < .45f)) continue;
            float d = Vector2.Distance(p.Pos, XY(Ball)); float sp = XY(BV).Length();
            if (p.Gk && MathF.Abs(p.Pos.X) > HX - 9)
            {
                bool diving = p.S.Act == Act.Dive; float r = diving ? 1.4f : 1.05f; if (d > r || Ball.Z > (diving ? 2.5f : 2.6f) || p.HitDone) continue;
                p.HitDone = true; bool threat = BV.X * Dir(p.Side) < -6;
                if (Spec >= 0)
                {
                    if (keeperRoll[p.Side] < .1f + p.Def.Def * .3f + (p.Side == Human ? 0 : Diff * .08f)) { Parry(p); Say("INCREDIBLE SAVE!"); Shake = .8f; }
                    else { p.Do(Act.Fall, 1.6f); p.ActDir = Norm(XY(BV)); p.Vel = p.ActDir * 7; Shake = .8f; for (int i = 0; i < 30; i++) Spark(Ball, Teams[1 - p.Side].Glow, 9, .6f); }
                    return;
                }
                if (sp < 19 || !threat) { Gain(p); p.S.Hold = true; Snd("catch", .7f); if (threat && sp > 11) { OnTarget[1 - p.Side]++; Say("SAVED!"); Snd("ooh", .6f); } return; }
                if (keeperRoll[p.Side] < .7f + p.Def.Def * .32f - (sp - 19) * .012f + (Human >= 0 ? (p.Side == Human ? 1 : -1) * (.5f - Diff) * .2f : 0)) { if (sp < 25 && Rng.Next(3) == 0) { OnTarget[1 - p.Side]++; Gain(p); p.S.Hold = true; Snd("catch", .8f); Say("SAVED!"); Snd("ooh", .6f); } else Parry(p); return; }
                continue;
            }
            if (d > .85f || Ball.Z > 2.1f) continue;
            if (Spec >= 0) { if (p.Side != LastSide && !p.HitDone) { p.HitDone = true; p.Do(Act.Fall, 1.5f); p.ActDir = Norm(XY(BV)); p.Vel = p.ActDir * 6; for (int i = 0; i < 16; i++) Spark(Ball, Teams[LastSide].Glow, 7, .5f); } continue; }
            if (d < bd) { bd = d; best = p; }
        }
        if (best == null) return; float s = XY(BV).Length();
        if (s > 17 && best.Side != LastSide) // blocked by the body
        {
            if (best.HitDone) return; best.HitDone = true; if (Rand(0, 1) > .55f) return;
            BV = new(Rot(XY(BV), Rand(-1.6f, 1.6f)) * .35f, Rand(1, 5)); LastSide = best.Side; LastKick = best; KickT = .2f; Receiver = null; Snd("pass", .7f); Dust(XY(Ball), 6); return;
        }
        if (s > 17 && best != Receiver && best.Side == LastSide) return;
        // aerial balls close to goal are headed by computer players
        if (Ball.Z > 1.15f && best.Side != Human | best != Ctrl && KickT > .3f && Vector2.Distance(best.Pos, OppGoal(best.Side)) < 13) { if (best.Def.Shot > .5f) { FirstTime(best, 0); return; } }
        if (best.Side == Human && best == Ctrl && shotBuf > 0 && KickT > .15f) { shotBuf = 0; FirstTime(best, 0); return; }
        Gain(best); Snd("pass", .25f, 1.2f);
    }
    void Parry(Player p)
    {
        OnTarget[1 - p.Side]++; float a = Rand(.5f, 1.2f) * (Ball.Y >= p.Pos.Y ? 1 : -1); BV = Rng.Next(5) < 2 ? new(-Dir(p.Side) * Rand(4, 8), MathF.Sign(Ball.Y + .01f) * Rand(9, 13), Rand(4, 7)) : new(Dir(p.Side) * Rand(4, 9), MathF.Sign(Ball.Y + .01f) * Rand(9, 14), Rand(2, 6)); LastSide = p.Side; LastKick = p; KickT = 0; Spec = -1; Receiver = null;
        Snd("catch", .9f); Snd("ooh", .9f); Say("WHAT A SAVE!"); Spirit[p.Side] = MathF.Min(1, Spirit[p.Side] + .1f); Shake = .3f; for (int i = 0; i < 12; i++) Spark(Ball, White, 5, .4f);
    }
    void Steals(float dt)
    {
        foreach (var p in All)
        {
            p.TackleCd -= dt;
            if (p.S.Act == Act.Slide && p.S.ActT < .55f && !p.HitDone && !(Owner != null && (Owner.Side == p.Side || Owner.S.Hold)))
            {
                float d = Vector2.Distance(p.Pos + p.ActDir * .7f, XY(Ball));
                if (d < 1.05f && Ball.Z < .8f && Spec < 0)
                {
                    p.HitDone = true; var o = Owner; bool behind = o != null && Vector2.Dot(new(MathF.Cos(o.S.Face), MathF.Sin(o.S.Face)), p.ActDir) > .55f; bool box = o != null && Vector2.Distance(o.Pos, OppGoal(o.Side)) < Box;
                    if (o != null) { o.Do(Act.Fall, 1.25f); o.ActDir = p.ActDir; o.Vel = p.ActDir * 3.5f; }
                    Dust(XY(Ball), 14); Snd("kick", .6f); Shake = .25f; HitStop = .05f;
                    if (behind && !box && Rand(0, 1) < .5f) { Say("FOUL!"); var at = o.Pos; int s = o.Side; OutOfPlay(Restart.FreeKick, s, at); return; }
                    Owner = null; LastSide = p.Side; LastKick = o; KickT = 0; Receiver = null; Charging = false; BV = new(p.ActDir * 6.5f + Norm(new Vector2(-p.ActDir.Y, p.ActDir.X)) * Rand(-2, 2), 1.2f); Spirit[p.Side] = MathF.Min(1, Spirit[p.Side] + .07f);
                }
            }
            var ow = Owner; if (ow == null || ow.Side == p.Side || ow.S.Hold || p.Gk && Vector2.Distance(p.Pos, XY(Ball)) > 1.3f || p.Busy > 0 || p.TackleCd > 0 || ow.Safe > 0) continue;
            if (Vector2.Distance(p.Pos, XY(Ball)) < 1.0f)
            {
                bool hum = p == Ctrl && p.Side == Human; p.TackleCd = hum ? .5f : .85f - Diff * .2f; float c = .3f + (p.Def.Def - ow.Def.Tech) * .3f + (ow.Sprint ? .1f : 0) + (p.Gk ? .3f : 0) + (hum ? .2f : p.Side == Human ? 0 : Human >= 0 ? (Diff - .6f) * .34f : 0);
                if (Rand(0, 1) < c) { ow.Do(Act.Stagger, .55f); ow.Vel *= .2f; Spirit[p.Side] = MathF.Min(1, Spirit[p.Side] + .03f); Gain(p); Snd("tackle", .35f); Snd("pass", .5f); Dust(XY(Ball), 6); }
            }
        }
    }
    void Bounds()
    {
        if (Phase != Phase.Play) return; int s = LastSide;
        if (MathF.Abs(Ball.X) > HX + .15f) { int def = Ball.X > 0 ? 1 : 0; if (s == def) OutOfPlay(Restart.Corner, 1 - def, new(MathF.Sign(Ball.X) * (HX - .5f), MathF.Sign(Ball.Y) * (HY - .5f))); else { if (MathF.Abs(BV.X) > 12) Snd("ooh", .8f); OutOfPlay(Restart.GoalKick, def, new(MathF.Sign(Ball.X) * (HX - 5), MathF.Sign(Ball.Y) * 3)); } }
        else if (MathF.Abs(Ball.Y) > HY + .15f) OutOfPlay(Restart.ThrowIn, 1 - s, new(Math.Clamp(Ball.X, -HX + 2, HX - 2), MathF.Sign(Ball.Y) * HY));
    }

    // ------------------------------------------------------------------ player movement and AI
    static float Turn(float a, float b, float m) { float d = MathF.IEEERemainder(b - a, MathF.Tau); return a + Math.Clamp(d, -m, m); }
    void Players(float dt, Input inp)
    {
        Player press0 = null, press1 = null; bool play = Phase == Phase.Play; var bp = XY(Ball); var lead = Owner == null ? bp + XY(BV) * .45f : bp;
        if (play) { press0 = Nearest(lead, 0).p; press1 = Nearest(lead, 1).p; }
        foreach (var p in All)
        {
            p.S.ActT += dt; p.S.FromT += dt; p.S.Mix = MathF.Min(1, p.S.Mix + dt / .16f); p.S.Tilt *= MathF.Exp(-dt * 9); p.Busy = MathF.Max(0, p.Busy - dt); p.Safe -= dt; if (p.Busy <= 0 && p.S.Act != Act.None) p.S.To(Act.None);
            Vector2 want = default; bool sprint = false; float top = 5.3f + p.Def.Speed * 1.2f;
            if (p.S.Act == Act.Slide) { p.Vel = p.ActDir * 9.5f * MathF.Max(0, 1 - p.S.ActT / .8f); Go(p, dt); if (Rng.Next(3) == 0) Dust(p.Pos, 1); continue; }
            if (p.S.Act is Act.Fall or Act.Dive) { p.Vel *= MathF.Exp(-dt * (p.S.Act == Act.Dive ? (p.S.ActT > .4f ? 7 : .5f) : 4)); Go(p, dt); continue; }
            if (p.S.Act == Act.Cheer) { if (Phase == Phase.Goal && p.S.ActT > .4f) { var t = Scorer.Side == p.Side ? (p == Scorer ? new Vector2(Dir(goalSide) * (HX - 6), MathF.Sign(Ball.Y + .1f) * 14) : Scorer.Pos + new Vector2(MathF.Cos(p.Idx * 1.1f), MathF.Sin(p.Idx * 1.1f)) * 2.2f) : p.Pos; var d = t - p.Pos; if (d.Length() > .6f) want = Norm(d) * top; } }
            else if (p.S.Act == Act.Sad) { }
            else if (!play) { if (Phase == Phase.Restart && p != Taker && PhaseT > .4f) { var h = p.Gk ? new Vector2(-Dir(p.Side) * (HX - 1), 0) : p.Pos; if (p == Ctrl && p.Side == Human) want = inp.Move * top * .7f; else want = Limit((h - p.Pos) * 2, 2); if (Kind == Restart.KickOff && (p.Pos.X + want.X * .2f) * Dir(p.Side) > -.5f) want.X = 0; } }
            else if (p == Ctrl && p.Side == Human)
            {
                want = stick; sprint = inp.Sprint; if (want.LengthSquared() > 1) want = Norm(want);
                if (want.LengthSquared() < .05f && Owner == null && (Receiver == p || (LastSide == Human && Receiver == null && Vector2.Distance(p.Pos, bp) < 5))) want = Norm(Chase(p) - p.Pos);
                // running on to a pass: bend the player's own input towards the ball so a held key does not miss it
                else if (Receiver == p && Owner == null) want = Norm(want * .4f + Norm(Chase(p) - p.Pos));
                want *= top;
            }
            else if (p.Gk) want = KeeperAI(p, top, ref sprint, dt);
            else if (p == Owner) want = CarrierAI(p, top, ref sprint, dt);
            else if (Owner == null && (Receiver == p || (p == (p.Side == 0 ? press0 : press1) && !(Receiver != null && Receiver.Side == p.Side)))) { want = Norm(Chase(p) - p.Pos) * top; sprint = true; }
            else if (Owner == null && Receiver == null && p.Side == Human && Nearest(lead, Human, false, Ctrl).p == p) { want = Norm(Chase(p) - p.Pos) * top; }
            else want = OffBall(p, top, p == (p.Side == 0 ? press0 : press1), ref sprint);
            if (p.Side != Human && Human >= 0) want *= .82f + Diff * .19f;
            if (p == Owner) want *= .9f; if (sprint && want.LengthSquared() > 4) { p.Stam = MathF.Max(0, p.Stam - dt * .1f); want *= 1.1f + .22f * MathF.Min(1, p.Stam * 3); } else p.Stam = MathF.Min(1, p.Stam + dt * .06f); if (p.Busy > 0 && p.S.Act is Act.Kick or Act.Header or Act.Stagger) want *= p.S.Act == Act.Stagger ? .15f : .5f;
            p.Sprint = sprint; var was = p.Vel; p.Vel = Steer(p.Vel, want, p == Owner, dt, p == Ctrl && p.Side == Human ? 1.45f : 1); float v = p.Vel.Length();
            p.S.Tilt += Limit((p.Vel - was) / MathF.Max(dt, .001f) * .016f, .3f) * (1 - MathF.Exp(-dt * 9)); // lean into starts, stops and turns
            bool act = p.S.Act is Act.Kick or Act.Header;
            if (!act) { if (v > .7f) p.S.Face = Turn(p.S.Face, MathF.Atan2(p.Vel.Y, p.Vel.X), dt * (p == Owner ? 10 : 11)); else if (p != Taker || Phase != Phase.Restart) { if (Phase is Phase.FullTime or Phase.HalfTime) p.S.Face = Turn(p.S.Face, -MathF.PI / 2, dt * 5); else if (!p.S.Hold) p.S.Face = Turn(p.S.Face, MathF.Atan2(bp.Y - p.Pos.Y, bp.X - p.Pos.X), dt * 8); } }
            if (sprint && v > 6.5f && Rng.Next(9) == 0) Dust(p.Pos, 1);
            Go(p, dt);
        }
        // keep bodies apart
        for (int i = 0; i < N * 2; i++) for (int j = i + 1; j < N * 2; j++) { var d = All[j].Pos - All[i].Pos; float l = d.Length(); if (l < .8f && l > .001f) { var m = d / l * (.8f - l) * .5f; if (All[i] != Taker || Phase != Phase.Restart) All[i].Pos -= m; if (All[j] != Taker || Phase != Phase.Restart) All[j].Pos += m; } }
    }
    /// <summary>Momentum. Quick off the mark but slower to gain top speed, firm braking, and turns that get wider the faster you run.</summary>
    static Vector2 Steer(Vector2 vel, Vector2 want, bool ball, float dt, float sharp)
    {
        float v = vel.Length(); if (v < .6f) return vel + Limit(want - vel, 17 * sharp * dt);
        var f = vel / v; var side = new Vector2(-f.Y, f.X); float fast = Math.Clamp(v / 8.5f, 0, 1), along = Vector2.Dot(want, f) - v, across = Vector2.Dot(want, side);
        float gain = Lerp(17, 6, fast), brake = ball ? 19 : 22, grip = Lerp(30, ball ? 15 : 18, fast); gain *= sharp; brake *= sharp; grip *= sharp;
        return vel + f * Math.Clamp(along, -brake * dt, gain * dt) + side * Math.Clamp(across, -grip * dt, grip * dt);
    }
    /// <summary>Metres covered by one full left-right running cycle. Rig uses the same number, so feet do not skate.</summary>
    public static float Stride(float speed) => 1.25f + .33f * speed;
    static Vector2 Limit(Vector2 v, float m) { float l = v.Length(); return l > m ? v / l * m : v; }
    void Go(Player p, float dt)
    {
        p.Pos += p.Vel * dt; p.Pos = new(Math.Clamp(p.Pos.X, -HX - 2, HX + 2), Math.Clamp(p.Pos.Y, -HY - 1.5f, HY + 1.5f)); p.S.Spd = p.Vel.Length(); p.S.Run += MathF.Tau * p.S.Spd * dt / Stride(p.S.Spd);
    }
    /// <summary>Where this player can meet a loose ball.</summary>
    Vector2 Chase(Player p)
    {
        var b = XY(Ball); var v = XY(BV); float top = 6.5f;
        for (float t = 0; t < 2.6f; t += .1f)
        {
            float k = (1 - MathF.Exp(-.5f * t)) / .5f; var at = b + v * k; float z = Ball.Z + BV.Z * t - 5.6f * t * t; if (z > 2 && t > 0) continue;
            if (Vector2.Distance(p.Pos, at) < top * t + .5f) return Vector2.Clamp(at, new(-HX - .5f, -HY - .5f), new(HX + .5f, HY + .5f));
        }
        return Vector2.Clamp(b + v * 1.4f, new(-HX, -HY), new(HX, HY));
    }
    Vector2 OffBall(Player p, float top, bool presser, ref bool sprint)
    {
        var bp = XY(Ball); var own = OppGoal(1 - p.Side); bool def = LastSide != p.Side; var h = Home(p);
        if (def && Owner != null && !Owner.S.Hold)
        {
            float dc = p.Side == Human && Ctrl != null ? Vector2.Distance(Ctrl.Pos, bp) : 99;
            if (presser && dc > 3.5f || (p.Side == Human && dc > 6 && Nearest(bp, Human, false, Ctrl).p == p)) { sprint = Vector2.Distance(p.Pos, bp) > 3 || Diff > .6f; var t = bp + Norm(own - bp) * .35f; if (p.Side != Human && p.TackleCd <= 0 && p.Busy <= 0 && Rand(0, 1) < .0012f + Diff * .002f && Vector2.Distance(p.Pos, bp) is > 1.4f and < 2.6f) Slide(p, XY(Ball) + Owner.Vel * .25f - p.Pos); return Norm(t - p.Pos) * top; }
            if (p.Idx is 2 or 3 && Vector2.Distance(bp, own) < 24 && Nearest(bp, p.Side).p != p) h = Vector2.Lerp(bp, own, .42f) + new Vector2(0, (p.Idx - 2.5f) * 4);
            else { var (d, m) = Nearest(h, 1 - p.Side); if (p.Idx <= 7 && bp.X * Dir(p.Side) < 0) h = Vector2.Lerp(h, own, .12f); if (m != null && d < 9 && m != Owner) h = Vector2.Lerp(h, m.Pos + Norm(own - m.Pos) * 1.6f, .3f + Diff * .4f); }
        }
        else if (!def && p.Idx >= 8 && Owner != null) { float line = -1e9f; foreach (var o in Side(1 - p.Side)) if (!o.Gk) line = MathF.Max(line, o.Pos.X * Dir(p.Side)); h.X = Dir(p.Side) * Math.Clamp(MathF.Max(h.X * Dir(p.Side), line - .5f), -5, HX - 6); }
        var dd = h - p.Pos; float l = dd.Length(); sprint = l > 9; return l < .7f ? default : Norm(dd) * top * Math.Clamp(l / 3.5f, .25f, 1);
    }
    float Lane(Vector2 a, Vector2 b, int opp)
    {
        float m = 9; var ab = b - a; float L = ab.LengthSquared(); foreach (var o in Side(opp)) { float t = Math.Clamp(Vector2.Dot(o.Pos - a, ab) / MathF.Max(L, .1f), .08f, 1); float d = Vector2.Distance(o.Pos, a + ab * t) - (1 - t) * .4f; m = MathF.Min(m, d); } return m;
    }
    Player BestPass(Player p, out float score)
    {
        Player best = null; score = -99; foreach (var m in Side(p.Side)) { if (m == p || m.Gk) continue; float d = Vector2.Distance(p.Pos, m.Pos); if (d < 5 || d > 36) continue; float fwd = (m.Pos.X - p.Pos.X) * Dir(p.Side); float s = MathF.Min(Lane(p.Pos, m.Pos, 1 - p.Side), 4) * 2.2f + fwd * .22f - MathF.Abs(d - 14) * .08f + Rand(0, 1.5f); if (Vector2.Distance(m.Pos, OppGoal(p.Side)) < 16) s += 2; if (s > score) { score = s; best = m; } } return best;
    }
    Vector2 CarrierAI(Player p, float top, ref bool sprint, float dt)
    {
        var g = OppGoal(p.Side); float dg = Vector2.Distance(p.Pos, g), dir = Dir(p.Side); var (near, opp) = Nearest(p.Pos, 1 - p.Side); p.Think -= dt;
        if (p.Think <= 0 && p.Busy <= 0)
        {
            p.Think = .22f + (1 - Diff) * .2f; bool ai = p.Side != Human;
            if (ai && Spirit[p.Side] >= 1 && dg < 30 && p.Pos.X * dir > 10 && Rand(0, 1) < .3f + Diff * .4f) { StartSpecial(p); return default; }
            float ang = MathF.Abs(p.Pos.Y) / MathF.Max(1, HX - p.Pos.X * dir); float lane = Lane(p.Pos, g, 1 - p.Side);
            float will = ai && Human >= 0 ? .4f + .6f * Diff : 1; if (dg < 25 && ang < 1.4f && (lane > .8f || dg < 7) && Rand(0, 1) < will * (dg < 11 ? .42f : dg < 18 ? .1f : .02f) * (.6f + p.Def.Shot * .5f)) { Shoot(p, Rand(.3f, .75f), AimY(p, 0)); return default; }
            var m = BestPass(p, out float s); bool pressed = near < 2.4f; if (m != null && (pressed ? Rand(0, 1) < .42f + Diff * .2f && s > 2 : s > 8.5f && Rand(0, 1) < .22f)) { PassTo(p, m, Lane(p.Pos, m.Pos, 1 - p.Side) < 1.3f && Vector2.Distance(p.Pos, m.Pos) > 10); return default; }
        }
        var w = Norm(g - new Vector2(dir * 5, 0) - p.Pos); if (dg < 8) w = Norm(g - p.Pos);
        foreach (var o in Side(1 - p.Side)) { var d = p.Pos - o.Pos; float l = d.Length(); if (l < 5.5f && Vector2.Dot(-d, w) > -.5f) { var perp = new Vector2(-w.Y, w.X); w += (perp * MathF.Sign(Vector2.Dot(perp, d) + .001f) * .85f + d / MathF.Max(l, .1f) * .25f) * (1 - l / 5.5f); } }
        if (MathF.Abs(p.Pos.Y) > HY - 3) w.Y -= MathF.Sign(p.Pos.Y) * 1.2f; sprint = near > 3.5f && dg > 12; return Norm(w) * top;
    }
    Vector2 KeeperAI(Player p, float top, ref bool sprint, float dt)
    {
        var bp = XY(Ball); float dir = Dir(p.Side), gx = -dir * HX; p.S.Ready = LastSide != p.Side && Vector2.Distance(bp, new(gx, 0)) < 22;
        if (Owner == p)
        {
            p.Think -= dt; p.S.Face = Turn(p.S.Face, dir > 0 ? 0 : MathF.PI, dt * 6); if (p.Think > 0) return default;
            var m = BestPass(p, out float s) ?? All[p.Side * N + 5]; p.S.Hold = false; Ball.Z = .5f; PassTo(p, m, s < 5 || Vector2.Distance(m.Pos, p.Pos) > 18); return default;
        }
        // shot coming in: predict where it crosses and dive
        if (Owner == null && BV.X * dir < -8 && p.Busy <= 0)
        {
            float t = (p.Pos.X - Ball.X) / BV.X;
            if (t is > 0 and < 1.3f)
            {
                float y = Ball.Y + BV.Y * t * .97f, z = Ball.Z + BV.Z * t - (Spec >= 0 ? 0 : 5.6f * t * t), dy = y - p.Pos.Y;
                if (MathF.Abs(y) < GW + 1.2f && z < GH + .7f)
                {
                    float react = Spec >= 0 ? .1f : .07f + (1 - p.Def.Def) * .1f + (p.Side == Human ? 0 : (1 - Diff) * .08f); if (KickT < react) return default;
                    if (MathF.Abs(dy) > .7f && t < .55f) { p.ActDir = new(0, MathF.Sign(dy)); p.Do(Act.Dive, 1.15f); p.S.Roll = MathF.Sign(dy); p.S.Face = dir > 0 ? 0 : MathF.PI; p.Vel = new(0, Math.Clamp(dy / MathF.Max(t, .12f), -8.2f, 8.2f)); return default; }
                    return new Vector2(0, Math.Clamp(dy * 8, -top, top));
                }
            }
        }
        // come out for loose balls near goal
        if (Owner == null && MathF.Abs(bp.X - gx) < 9 && MathF.Abs(bp.Y) < 10 && XY(BV).Length() < 14 && Vector2.Distance(p.Pos, bp) < Nearest(bp, 1 - p.Side).d + 1) { sprint = true; return Norm(Chase(p) - p.Pos) * top; }
        if (Owner != null && Owner.Side != p.Side && Vector2.Distance(bp, new(gx, 0)) < 8 && Vector2.Distance(p.Pos, bp) < 5) { return Norm(bp - p.Pos) * top; }
        float d = Vector2.Distance(bp, new(gx, 0)), off = Math.Clamp(d * .1f, .6f, 3.4f); var to = new Vector2(gx, 0) + Norm(bp - new Vector2(gx, 0)) * off; to.Y = Math.Clamp(to.Y, -GW + .5f, GW - .5f); return Limit((to - p.Pos) * 5, top * .8f);
    }

    // ------------------------------------------------------------------ particles
    public void Dust(Vector2 p, int n) { if (Quiet) return; for (int i = 0; i < n; i++) Fxs.Add(new Fx { P = new(p.X + Rand(-.2f, .2f), p.Y + Rand(-.2f, .2f), .05f), V = new(Rand(-1.5f, 1.5f), Rand(-1.5f, 1.5f), Rand(.5f, 2.8f)), C = i % 2 == 0 ? C(120, 200, 80) : C(235, 245, 215, 190), Life = .45f, Max = .45f, Size = Rand(.05f, .13f), Grav = 8 }); }
    public void Spark(Vector3 p, Raylib_cs.Color c, float sp, float life) { if (Quiet) return; var v = Vector3.Normalize(new(Rand(-1, 1), Rand(-1, 1), Rand(-.4f, 1.2f))) * Rand(.3f, 1) * sp; Fxs.Add(new Fx { P = p, V = v, C = Rng.Next(3) == 0 ? White : c, Life = life, Max = life, Size = Rand(.06f, .2f), Grav = 3 }); }
    void UpdateFx(float dt)
    {
        for (int i = Fxs.Count - 1; i >= 0; i--) { var f = Fxs[i]; f.Life -= dt; if (f.Life <= 0) { Fxs[i] = Fxs[^1]; Fxs.RemoveAt(Fxs.Count - 1); continue; } f.V.Z -= f.Grav * dt; if (f.Kind == 1) f.V *= MathF.Exp(-dt * 1.2f); f.P += f.V * dt; if (f.P.Z < .02f) { f.P.Z = .02f; f.V *= .5f; } Fxs[i] = f; }
        if (Quiet) Fxs.Clear();
    }
}
