using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;
using static AnimeStriker.Gfx;
namespace AnimeStriker;

/// <summary>
/// The footballers' movement. Walking, running and kicking come from recordings of real people; slides, dives, headers
/// and throw-ins are posed by code. Bones() turns either into the matrices that bend the 3D model.
/// </summary>
static class Rig
{
    const int Pel = 0, Nek = 1, Hed = 2, ShA = 3, ElA = 5, HaA = 7, HiA = 9, KnA = 11, AnA = 13, ToA = 15, Cnt = 17;
    static readonly Vector3[] J = new Vector3[Cnt]; static Vector3 fwd, up;

    static readonly float[] Th = new float[2], Kn = new float[2], Ar = new float[2], El = new float[2], Sp = new float[2]; // reused joint angles
    static readonly Vector3[] Old = new Vector3[Cnt];
    /// <summary>Poses the skeleton, blending out of the previous action so that nothing snaps.</summary>
    static void Solve(in Pose s)
    {
        if (s.Mix < 1 && s.From != s.Act)
        {
            var q = s; q.Act = s.From; q.ActT = s.FromT; SolveRaw(q); Array.Copy(J, Old, Cnt); var of = fwd; var ou = up; SolveRaw(s); float k = Ease(s.Mix);
            for (int i = 0; i < Cnt; i++) J[i] = Vector3.Lerp(Old[i], J[i], k);
            fwd = Vector3.Normalize(Vector3.Lerp(of, fwd, k) + new Vector3(0, 0, 1e-4f)); up = Vector3.Normalize(Vector3.Lerp(ou, up, k) + new Vector3(1e-4f, 0, 0));
        }
        else SolveRaw(s);
        for (int i = 0; i < Cnt; i++) { J[i].X += s.Tilt.X * J[i].Z; J[i].Y += s.Tilt.Y * J[i].Z; }
    }
    static void SolveRaw(in Pose s)
    {
        bool still = s.Ready || s.Throw; if (s.Act is Act.None or Act.Kick or Act.Stagger or Act.Sad || s.Act == Act.Cheer && s.Spd >= 1.5f) { if (!still || s.Act != Act.None) { Recorded(s); return; } }
        ByHand(s);
    }

    // ---------------------------------------------------------------- recorded movement
    class Clip { public Vector3[] P; public int N; public float Stride; }
    static readonly Dictionary<string, Clip> clips = new(); const int Pts = 18; // the 17 joints below, then the top of the head
    /// <summary>Loads assets/motion.bin: real walks, runs and football kicks recorded by the CMU Graphics Lab.</summary>
    public static void Load(string file)
    {
        var d = File.ReadAllBytes(file); int hl = BitConverter.ToInt32(d, 4); using var doc = System.Text.Json.JsonDocument.Parse(d.AsMemory(8, hl)); int b = 8 + hl;
        foreach (var e in doc.RootElement.EnumerateObject())
        {
            int at = e.Value.GetProperty("at").GetInt32(), n = e.Value.GetProperty("n").GetInt32(); var c = new Clip { N = n, Stride = e.Value.GetProperty("stride").GetSingle(), P = new Vector3[n * Pts] };
            for (int i = 0; i < c.P.Length; i++) { int o = b + (at + i * 3) * 4; c.P[i] = new(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8)); } clips[e.Name] = c;
        }
    }
    static readonly Vector3[] Q = new Vector3[Pts];
    /// <summary>Adds one clip to Q with a weight. Leg swing is stretched so that the feet keep up with the ground.</summary>
    static void Add(string name, float frame, float w, bool loop, float stride = 0)
    {
        if (w <= .001f) return; var c = clips[name]; if (loop) frame = (frame % c.N + c.N) % c.N; else frame = Math.Clamp(frame, 0, c.N - 1.001f); int i = (int)frame, j = loop ? (i + 1) % c.N : i + 1; float f = frame - i, k = stride > 0 ? Math.Clamp(stride / (c.Stride * Leg), .7f, 1.5f) : 1;
        for (int p = 0; p < Pts; p++) { var v = Vector3.Lerp(c.P[i * Pts + p], c.P[j * Pts + p], f); if (p is KnA or KnA + 1) v.X *= 1 + (k - 1) * .6f; else if (p is >= AnA and < ToA + 2) { int a = p >= ToA ? p - 2 : p; v.X += (k - 1) * float.Lerp(c.P[i * Pts + a].X, c.P[j * Pts + a].X, f); } Q[p] += v * (w * Leg); }
    }
    static float Ramp(float a, float b, float x) => Math.Clamp((x - a) / (b - a), 0, 1);
    static void Recorded(in Pose s)
    {
        Array.Clear(Q); Lift = 0; float v = s.Spd, id = Ramp(1.0f, .25f, v), wa = Ramp(.25f, 1.0f, v) * Ramp(2.6f, 1.6f, v), ru = Ramp(3.2f, 4.6f, v), jo = MathF.Max(0, 1 - id - wa - ru), ph = s.Run / MathF.Tau, st = Match.Stride(v);
        float kick = s.Act == Act.Kick ? Ease(s.ActT / .03f + .35f) * (1 - Ease((s.ActT - .34f) / .22f)) : 0, m = 1 - kick;
        Add("idle", Time * 60 + s.Pos.X * 17 + s.Pos.Y * 31, id * m, true); Add("walk", ph * 32, wa * m, true, st); Add("jog", ph * 32, jo * m, true, st); Add("run", ph * 32, ru * m, true, st);
        if (kick > 0) Add(v < 2.5f ? "kick1" : s.Face > 0 ? "kick2" : "kick3", 15 + s.ActT * 62, kick, false);
        // sprinting: lean in, lift the knees, drive the arms
        float sp = Ramp(4.5f, 8, v) * m, lean = .16f * sp + (s.Act == Act.Sad ? .16f : s.Act == Act.Stagger ? MathF.Sin(MathF.Min(s.ActT * 5, 3.1f)) * .4f : 0); var o = Q[Pel];
        for (int p = 0; p < Pts; p++) if (p is Nek or Hed or >= ShA and < HiA or 17) { var d = Q[p] - o; float c = MathF.Cos(lean), n = MathF.Sin(lean); Q[p] = o + new Vector3(d.X * c + d.Z * n, d.Y, d.Z * c - d.X * n); }
        for (int i = 0; i < 2; i++) { float lift = MathF.Max(0, Q[KnA + i].X - o.X) * .28f * sp * Ramp(.13f, .30f, Q[AnA + i].Z); Q[KnA + i].Z += lift; Q[AnA + i].Z += lift; Q[ToA + i].Z += lift; var sh = Q[ShA + i]; Q[ElA + i].X += (Q[ElA + i].X - sh.X) * .35f * sp; Q[HaA + i].X += (Q[ElA + i].X - sh.X) * .3f * sp; Q[HaA + i].Z += .10f * sp; }
        if (s.Act == Act.Cheer) for (int i = 0; i < 2; i++) { float sd = i == 0 ? -1 : 1, w = Ease(s.ActT * 3), b = MathF.Sin(Time * 7) * .05f; Q[ElA + i] = Vector3.Lerp(Q[ElA + i], Q[ShA + i] + new Vector3(.02f, sd * .27f, .05f + b), w); Q[HaA + i] = Vector3.Lerp(Q[HaA + i], Q[ShA + i] + new Vector3(.08f, sd * .52f, .14f + b), w); }
        if (s.Act == Act.Sad) { var h = Q[Hed] - Q[Nek]; float w = Ease(s.ActT * 2); Q[17] += new Vector3(.10f, 0, -.03f) * w; Q[Hed] = Q[Nek] + h + new Vector3(.05f, 0, -.02f) * w; }
        if (s.Hold) for (int i = 0; i < 2; i++) { float sd = i == 0 ? -1 : 1; Q[ElA + i] = Q[ShA + i] + new Vector3(.08f, sd * .05f, -.26f); Q[HaA + i] = Q[ElA + i] + new Vector3(.24f, -sd * .10f, .05f); }
        float cf = MathF.Cos(s.Face), sf = MathF.Sin(s.Face); Vector3 Wd(Vector3 u) => new(cf * u.X - sf * u.Y, sf * u.X + cf * u.Y, u.Z); for (int p = 0; p < Cnt; p++) J[p] = Wd(Q[p]);
        up = Vector3.Normalize(Wd(Q[17] - Q[Hed]) + new Vector3(0, 0, .12f)); var fl = Wd(new Vector3(1, 0, s.Act == Act.Sad ? -.45f : 0)); fwd = Vector3.Normalize(fl - up * Vector3.Dot(fl, up));
    }

    // ---------------------------------------------------------------- movement written by hand: slides, dives, headers, throw-ins
    static void ByHand(in Pose s)
    {
        Lift = 0; float t = s.ActT, run = Math.Clamp(s.Spd / 7.8f, 0, 1.1f), amp = Match.Stride(s.Spd) / (MathF.Tau * Leg) * 1.35f * Math.Clamp(s.Spd / 1.5f, 0, 1), ph = s.Run; float br = MathF.Sin(Time * 2.4f + s.Pos.X) * .012f;
        float lean = .04f + .2f * run, hip = .97f - .05f * run + MathF.Abs(MathF.Sin(ph)) * .07f * run + br, roll = 0, lift = 0, torso = .55f;
        float[] th = Th, kn = Kn, ar = Ar, el = El, sp = Sp;
        for (int i = 0; i < 2; i++) { float p = ph + i * MathF.PI; th[i] = amp * MathF.Sin(p) + .26f * run; kn[i] = .1f + run * 1.75f * MathF.Pow(MathF.Max(0, MathF.Cos(p + .25f)), 1.3f) + amp * .3f; ar[i] = -amp * 1.1f * MathF.Sin(p); el[i] = .35f + 1.25f * run; sp[i] = .16f; }
        if (s.Ready && s.Act == Act.None) { hip -= .14f; for (int i = 0; i < 2; i++) { th[i] += .45f; kn[i] += .85f; ar[i] = .35f; el[i] = .9f; sp[i] = .75f; } lean += .22f; }
        if (s.Hold) for (int i = 0; i < 2; i++) { ar[i] = .75f; el[i] = .95f; sp[i] = -.12f; }
        if (s.Throw) { for (int i = 0; i < 2; i++) { ar[i] = 2.75f; el[i] = .5f; sp[i] = -.05f; } }
        switch (s.Act)
        {
            case Act.Kick: { float k = Math.Clamp(t / .15f, 0, 1); float e = 1 - MathF.Exp(-k * 4); float fo = Math.Clamp((t - .22f) / .3f, 0, 1); th[0] = Gfx.Lerp(Gfx.Lerp(-.6f, 1.35f, e), .3f, fo); kn[0] = Gfx.Lerp(1.5f, .08f, e); th[1] = -.12f; kn[1] = .25f; ar[1] = Gfx.Lerp(.9f, -.9f, e); ar[0] = Gfx.Lerp(-.9f, .8f, e); sp[0] = sp[1] = .6f; el[0] = el[1] = .5f; lean = Gfx.Lerp(.25f, -.22f, e) * (1 - fo); break; }
            case Act.Header: { float k = MathF.Sin(Math.Clamp(t / .5f, 0, 1) * MathF.PI); lift = k * .55f; lean = -.2f + t * 1.3f; th[0] = -.5f; th[1] = -.3f; kn[0] = kn[1] = 1.1f; ar[0] = ar[1] = .5f; sp[0] = sp[1] = .8f; break; }
            case Act.Slide: { float k = Math.Clamp(t / .14f, 0, 1), u = Math.Clamp((t - .68f) / .25f, 0, 1); k *= 1 - u; hip = Gfx.Lerp(hip, .2f, k); lean = Gfx.Lerp(lean, -.95f, k); th[0] = Gfx.Lerp(th[0], 1.5f, k); kn[0] = Gfx.Lerp(kn[0], .05f, k); th[1] = Gfx.Lerp(th[1], 1.75f, k); kn[1] = Gfx.Lerp(kn[1], 1.9f, k); ar[0] = -1.2f; ar[1] = -.5f; sp[0] = sp[1] = .7f; break; }
            case Act.Fall: { float k = Ease(t / .3f), u = Ease((t - .85f) / .35f); k *= 1 - u; hip = Gfx.Lerp(hip, .2f, k) + MathF.Sin(Math.Clamp(t / .35f, 0, 1) * MathF.PI) * .25f; lean = Gfx.Lerp(.3f, 1.5f, k); for (int i = 0; i < 2; i++) { th[i] = Gfx.Lerp(.1f, -1.35f + i * .3f, k); kn[i] = Gfx.Lerp(.5f, .2f + i * .7f, k); ar[i] = Gfx.Lerp(.8f, 2.2f, k); el[i] = .4f; sp[i] = .4f; } break; }
            case Act.Stagger: lean = -.25f + t * .4f; ar[0] = ar[1] = -.6f; sp[0] = sp[1] = .9f; break;
            case Act.Dive: { float k = Ease(t / .22f), u = Ease((t - .85f) / .3f); k *= 1 - u; roll = s.Roll * 1.35f * k; hip = Gfx.Lerp(.85f, .28f, k); lift = MathF.Sin(Math.Clamp(t / .5f, 0, 1) * MathF.PI) * .75f; ar[0] = ar[1] = Gfx.Lerp(.5f, 2.95f, k); el[0] = el[1] = .1f; sp[0] = sp[1] = .1f; th[0] = .5f * k; kn[0] = .9f * k; th[1] = -.15f; kn[1] = .3f; lean = .05f; break; }
            case Act.Cheer: { float w = MathF.Sin(t * 9); if (s.Spd < 1.5f) { lift = MathF.Max(0, w) * .35f; ar[0] = ar[1] = 2.8f + w * .15f; sp[0] = sp[1] = .3f; el[0] = el[1] = .2f; kn[0] = kn[1] = .3f + MathF.Max(0, w); lean = -.08f; } else { ar[0] = ar[1] = 1.55f; sp[0] = sp[1] = 1.35f; el[0] = el[1] = .05f; } break; }
            case Act.Sad: lean = .42f; hip = .86f; ar[0] = ar[1] = -.12f; el[0] = el[1] = .15f; kn[0] = kn[1] = .3f; th[0] = th[1] = .15f; break;
        }
        Lift = lift; float cf = MathF.Cos(s.Face), sf = MathF.Sin(s.Face), cr = MathF.Cos(roll), sr = MathF.Sin(roll);
        // local (forward, side, up) about the pelvis -> world offset. side = right-hand side of the player
        Vector3 Wd(float f, float r, float u) { float r2 = r * cr + u * -sr * MathF.Sign(1), u2 = u * cr + r * sr; return new(cf * f + sf * r2, sf * f - cf * r2, u2); }
        // dive direction is given on the world Y axis, keepers face along X, so convert
        if (roll != 0) { float q = cf > 0 ? 1 : -1; cr = MathF.Cos(roll * q); sr = MathF.Sin(roll * q); }
        var o = new Vector3(0, 0, hip + lift); float cl = MathF.Cos(lean), sl = MathF.Sin(lean); Vector3 T(float r, float h, float f = 0) => o + Wd(sl * h + cl * f, r, cl * h - sl * f);
        J[Pel] = o; J[Nek] = T(0, torso); float hl = lean * .35f; J[Hed] = J[Nek] + Wd(MathF.Sin(hl) * .245f + .02f, 0, MathF.Cos(hl) * .245f); fwd = Vector3.Normalize(Wd(MathF.Cos(hl), 0, -MathF.Sin(hl) - (s.Act == Act.Sad ? .5f : 0))); up = Vector3.Normalize(Wd(MathF.Sin(hl), 0, MathF.Cos(hl)));
        float tw = (th[1] - th[0]) * .13f;
        for (int i = 0; i < 2; i++)
        {
            float sd = i == 0 ? 1 : -1; J[ShA + i] = T(sd * .215f, torso - .05f, sd * tw); float a = ar[i] + lean * .5f, b = a + el[i];
            Vector3 Arm(float ang, float len) { float cs = MathF.Cos(sp[i]); return Wd(MathF.Sin(ang) * cs * len, sd * MathF.Sin(sp[i]) * len, -MathF.Cos(ang) * cs * len); }
            J[ElA + i] = J[ShA + i] + Arm(a, .27f); J[HaA + i] = J[ElA + i] + Arm(b, .27f);
            J[HiA + i] = o + Wd(-sd * tw * .6f, sd * .1f, 0); float kk = th[i] - kn[i]; J[KnA + i] = J[HiA + i] + Wd(MathF.Sin(th[i]) * .49f, sd * .02f, -MathF.Cos(th[i]) * .49f); J[AnA + i] = J[KnA + i] + Wd(MathF.Sin(kk) * .46f, 0, -MathF.Cos(kk) * .46f);
            float foot = kk * .75f; J[ToA + i] = J[AnA + i] + Wd(MathF.Cos(foot) * .2f, sd * .03f, MathF.Sin(foot) * .2f - .03f);
        }
        float min = 9; for (int i = AnA; i < Cnt; i++) min = MathF.Min(min, J[i].Z); float want = lift + .07f; if (s.Act is Act.None or Act.Kick or Act.Cheer or Act.Sad or Act.Stagger) { float fly = run > .4f ? MathF.Abs(MathF.Cos(ph)) * .06f * run : 0; var dz = new Vector3(0, 0, want + fly - min); for (int i = 0; i < Cnt; i++) J[i] += dz; }
    }

    // ---------------------------------------------------------------- skeleton -> model
    // 0 pelvis, 1 spine, 2 chest, 3 neck, 4 head, then right/left pairs: 5 collarbone, 7 upper arm, 9 forearm, 11 hand, 13 thigh, 15 shin, 17 foot, 19 toes
    public const int Count = 21;
    struct M3
    {
        public Vector3 X, Y, Z; public M3(Vector3 x, Vector3 y, Vector3 z) { X = x; Y = y; Z = z; } public static readonly M3 I = new(Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ);
        public readonly Vector3 On(Vector3 v) => X * v.X + Y * v.Y + Z * v.Z;
        /// <summary>The turn that carries frame a onto frame b.</summary>
        public static M3 Turn(in M3 a, in M3 b) { Vector3 R(in M3 a, in M3 b, Vector3 e) => b.X * Vector3.Dot(a.X, e) + b.Y * Vector3.Dot(a.Y, e) + b.Z * Vector3.Dot(a.Z, e); return new(R(a, b, Vector3.UnitX), R(a, b, Vector3.UnitY), R(a, b, Vector3.UnitZ)); }
        /// <summary>A frame along z that keeps y as close as it can to left.</summary>
        public static M3 Along(Vector3 z, Vector3 left) { z = Vector3.Normalize(z); var y = left - z * Vector3.Dot(left, z); y = y.LengthSquared() < 1e-8f ? Vector3.Normalize(Vector3.Cross(z, Vector3.UnitX)) : Vector3.Normalize(y); return new(Vector3.Cross(y, z), y, z); }
        public static M3 Mid(in M3 a, in M3 b, float t) => Along(Vector3.Lerp(a.Z, b.Z, t), Vector3.Lerp(a.Y, b.Y, t));
    }
    static readonly Vector3[] rest = new Vector3[Count + 5]; // where each bone starts in the model, then the head top, fingertips and toe tips
    static readonly M3[] rot = new M3[Count]; static readonly Vector3[] at = new Vector3[Count]; static readonly float[] sole = new float[2];
    public static void SetRest(Func<string, Vector3> joint) { string[] n = { "pelvis", "spine", "chest", "neck", "head", "clavR", "clavL", "armR", "armL", "foreR", "foreL", "handR", "handL", "thighR", "thighL", "shinR", "shinL", "footR", "footL", "toeR", "toeL", "top", "tipR", "tipL", "toetipR", "toetipL" }; for (int i = 0; i < n.Length; i++) rest[i] = joint(n[i]); }
    /// <summary>Works out the bone matrices (three rows each) that bend the model into this pose, in world space.</summary>
    public static void Bones(in Pose s, Vector4[] m)
    {
        Solve(s); var U = Vector3.UnitZ; var L = Vector3.UnitY; var hipL = Vector3.Normalize(J[HiA + 1] - J[HiA]); var shL = Vector3.Normalize(J[ShA + 1] - J[ShA]); var spine = Vector3.Normalize(J[Nek] - J[Pel]); var legs = Vector3.Normalize(J[HiA] + J[HiA + 1] - J[KnA] - J[KnA + 1] + new Vector3(0, 0, 1e-3f));
        var restSpine = M3.Along(rest[3] - rest[0], L); rot[0] = M3.Turn(M3.I, M3.Along(spine * .7f + legs * .3f, hipL)); rot[2] = M3.Turn(restSpine, M3.Along(spine, shL)); rot[1] = M3.Mid(rot[0], rot[2], .5f); rot[4] = M3.Turn(M3.I, M3.Along(up, Vector3.Cross(up, fwd))); rot[3] = M3.Mid(rot[2], rot[4], .5f);
        at[0] = J[Pel]; bool real = s.Act is Act.None or Act.Kick or Act.Stagger or Act.Sad or Act.Cheer; if (real) Settle(hipL); Vector3 From(int b, int parent) => at[parent] + rot[parent].On(rest[b] - rest[parent]); at[1] = From(1, 0); at[2] = From(2, 1); at[3] = From(3, 2); at[4] = From(4, 3); var chest = rot[2];
        for (int i = 0; i < 2; i++)
        {
            float sd = i == 0 ? -1 : 1; Vector3 ua = Vector3.Normalize(J[ElA + i] - J[ShA + i]), fa = Vector3.Normalize(J[HaA + i] - J[ElA + i]);
            // the collarbone lifts with a raised arm
            float raise = Math.Clamp(Vector3.Dot(ua, chest.Z) + .45f, 0, 1.2f) * .42f; var cl = rest[7 + i] - rest[5 + i]; var cd = chest.On(cl); rot[5 + i] = M3.Turn(M3.Along(cl * sd, U), M3.Along((cd + chest.Z * cl.Length() * raise) * sd, chest.Z)); at[5 + i] = From(5 + i, 2); at[7 + i] = From(7 + i, 5 + i);
            // the elbow's hinge sets how far the arm is twisted
            var hr = Vector3.Normalize(Vector3.Cross(rest[9 + i] - rest[7 + i], rest[11 + i] - rest[9 + i])); var cr = Vector3.Cross(ua, fa); float bend = cr.Length(); var fall = -chest.Y + chest.Z * (sd * Math.Clamp(MathF.Abs(Vector3.Dot(ua, chest.Y)) - .6f, 0, 1)); var hn = Vector3.Normalize(cr * MathF.Min(1, bend * 3) + fall * (.35f * (1 - MathF.Min(1, bend * 1.6f)) + .02f));
            rot[7 + i] = M3.Turn(M3.Along(rest[7 + i] - rest[9 + i], hr), M3.Along(-ua, hn)); at[9 + i] = From(9 + i, 7 + i); rot[9 + i] = M3.Turn(M3.Along(rest[9 + i] - rest[11 + i], hr), M3.Along(-fa, hn)); at[11 + i] = From(11 + i, 9 + i); rot[11 + i] = rot[9 + i];
            at[13 + i] = From(13 + i, 0); if (real) Reach(i); Vector3 th = J[HiA + i] - J[KnA + i], sn = J[KnA + i] - J[AnA + i]; rot[13 + i] = M3.Turn(M3.Along(rest[13 + i] - rest[15 + i], L), M3.Along(th, hipL)); at[15 + i] = From(15 + i, 13 + i); rot[15 + i] = M3.Turn(M3.Along(rest[15 + i] - rest[17 + i], L), M3.Along(sn, hipL)); at[17 + i] = From(17 + i, 15 + i);
            var ft = Vector3.Normalize(J[ToA + i] - J[AnA + i]); rot[17 + i] = M3.Turn(M3.Along(rest[19 + i] - rest[17 + i], L), M3.Along(ft, hipL)); at[19 + i] = From(19 + i, 17 + i);
            // toes stay flat while the heel comes up
            var fx = rot[17 + i].On(Vector3.UnitX); float down = Math.Clamp(-fx.Z, 0, .7f); rot[19 + i] = down > .02f && s.Act is Act.None or Act.Kick or Act.Cheer or Act.Sad ? M3.Along(Vector3.Cross(Vector3.Normalize(fx + new Vector3(0, 0, down * .8f)), rot[17 + i].Y), rot[17 + i].Y) : rot[17 + i];
        }
        // stand on the grass: the lowest point of the two boots decides the height
        float low = 9; for (int i = 0; i < 2; i++) { var heel = at[17 + i] + rot[17 + i].On(new Vector3(-.045f, 0, -rest[17 + i].Z)); var ball = at[19 + i] + rot[17 + i].On(new Vector3(0, 0, -rest[19 + i].Z)); low = MathF.Min(low, MathF.Min(heel.Z, ball.Z)); }
        float air = real ? 0 : s.Act switch { Act.Slide or Act.Fall or Act.Dive => MathF.Max(0, -low), Act.Header => J[Pel].Z - .97f - low + (.97f - J[Pel].Z) + Lift, _ => -low + Lift };
        var o = new Vector3(s.Pos, 0); Head = (at[4] + new Vector3(0, 0, air)) * Big;
        for (int b = 0; b < Count; b++) { ref var r = ref rot[b]; var t = at[b] - r.On(rest[b]) + new Vector3(0, 0, air); m[b * 3] = new(r.X.X * Big, r.Y.X * Big, r.Z.X * Big, t.X * Big + o.X); m[b * 3 + 1] = new(r.X.Y * Big, r.Y.Y * Big, r.Z.Y * Big, t.Y * Big + o.Y); m[b * 3 + 2] = new(r.X.Z * Big, r.Y.Z * Big, r.Z.Z * Big, t.Z * Big + o.Z); }
    }
    static float Thigh => Vector3.Distance(rest[13], rest[15]); static float Shin => Vector3.Distance(rest[15], rest[17]);
    /// <summary>Puts each ankle at the height that rests its boot on the grass, then lowers the hips if a leg would be too short to get there.</summary>
    static void Settle(Vector3 hipL)
    {
        float reach = (Thigh + Shin) * .995f, drop = 0; for (int i = 0; i < 2; i++)
        {
            var r = M3.Turn(M3.Along(rest[19 + i] - rest[17 + i], Vector3.UnitY), M3.Along(Vector3.Normalize(J[ToA + i] - J[AnA + i]), hipL)); float under = MathF.Min(r.On(new Vector3(-.045f, 0, -rest[17 + i].Z)).Z, (r.On(rest[19 + i] - rest[17 + i]) + r.On(new Vector3(0, 0, -rest[19 + i].Z))).Z);
            float sole = J[AnA + i].Z + under, z = sole <= 0 ? 0 : sole * Ramp(0, .022f, sole); J[ToA + i].Z += z - sole; J[AnA + i].Z += z - sole; var hip = at[0] + rot[0].On(rest[13 + i] - rest[0]); var d = J[AnA + i] - hip; float flat = MathF.Min(d.X * d.X + d.Y * d.Y, reach * reach * .9f); drop = MathF.Max(drop, -d.Z - MathF.Sqrt(reach * reach - flat));
        }
        at[0].Z -= drop;
    }
    /// <summary>Bends hip and knee so that the ankle ends up exactly where the recording has it.</summary>
    static void Reach(int i)
    {
        float a = Thigh, b = Shin; var h = at[13 + i]; var d = J[AnA + i] - h; float l = Math.Clamp(d.Length(), .25f, (a + b) * .999f); var u = Vector3.Normalize(d); var k = J[KnA + i] - J[HiA + i]; k -= u * Vector3.Dot(k, u); var f = new Vector3(fwd.X, fwd.Y, 0); f -= u * Vector3.Dot(f, u); k = Vector3.Normalize(k + f * .06f);
        float x = (a * a - b * b + l * l) / (2 * l); J[HiA + i] = h; J[KnA + i] = h + u * x + k * MathF.Sqrt(MathF.Max(0, a * a - x * x)); J[AnA + i] = h + u * l;
    }
    static float Lift; // how far the current action has left the ground
    /// <summary>Where the head ended up in the last pose given to Bones, relative to the player.</summary>
    public static Vector3 Head { get; private set; }
    const float Big = 1.0f, Leg = .97f; // the model is already life-size; leg length in metres
}
