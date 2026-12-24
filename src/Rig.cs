using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;
using static AnimeStriker.Gfx;
namespace AnimeStriker;

/// <summary>
/// The footballers. Each is a real 3D skeleton posed by code (run, shoot, slide, dive ...) and then
/// drawn as flat, ink-outlined, two-tone 2D shapes, so they can face any direction without sprite sheets.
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
        float t = s.ActT, run = Math.Clamp(s.Spd / 7.8f, 0, 1.1f), amp = Match.Stride(s.Spd) / (MathF.Tau * Leg * Big) * 1.35f * Math.Clamp(s.Spd / 1.5f, 0, 1), ph = s.Run; float br = MathF.Sin(Time * 2.4f + s.Pos.X) * .012f;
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
        float cf = MathF.Cos(s.Face), sf = MathF.Sin(s.Face), cr = MathF.Cos(roll), sr = MathF.Sin(roll);
        // local (forward, side, up) about the pelvis -> world offset. side = right-hand side of the player
        Vector3 Wd(float f, float r, float u) { float r2 = r * cr + u * -sr * MathF.Sign(1), u2 = u * cr + r * sr; return new(cf * f + sf * r2, sf * f - cf * r2, u2); }
        // dive direction is given on the world Y axis, keepers face along X, so convert
        if (roll != 0) { float q = cf > 0 ? 1 : -1; cr = MathF.Cos(roll * q); sr = MathF.Sin(roll * q); }
        var o = new Vector3(0, 0, hip + lift); float cl = MathF.Cos(lean), sl = MathF.Sin(lean); Vector3 T(float r, float h, float f = 0) => o + Wd(sl * h + cl * f, r, cl * h - sl * f);
        J[Pel] = o; J[Nek] = T(0, torso); float hl = lean * .35f; J[Hed] = J[Nek] + Wd(MathF.Sin(hl) * .27f + .02f, 0, MathF.Cos(hl) * .27f); fwd = Vector3.Normalize(Wd(MathF.Cos(hl), 0, -MathF.Sin(hl) - (s.Act == Act.Sad ? .5f : 0))); up = Vector3.Normalize(Wd(MathF.Sin(hl), 0, MathF.Cos(hl)));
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
    // Where each bone starts in the Blender model, which stands upright facing +x with its arms 0.5 rad out from the body.
    const float ArmOut = .5f; static readonly Vector3 HeadAt = new(0, 0, 1.79f), PelAt = new(0, 0, .97f);
    static (Vector3 x, Vector3 y, Vector3 z) Axes(Vector3 z, Vector3 left) { z = Vector3.Normalize(z); var y = Vector3.Normalize(left - z * Vector3.Dot(left, z)); return (Vector3.Cross(y, z), y, z); }
    /// <summary>Fifteen bone matrices (three rows each) that move the Blender model into this pose, in world space.</summary>
    /// <remarks>0 hips, 1 chest, 2 head, 3-4 upper arms, 5-6 forearms, 7-8 thighs, 9-10 shins, 11-12 feet, 13-14 scarf. The first of each pair is the right-hand side.</remarks>
    public static void Bones(in Pose s, Vector4[] m, float big)
    {
        Solve(s); var at = new Vector3(s.Pos, 0); var Y = Vector3.UnitY; var Z = Vector3.UnitZ; var hipL = J[HiA + 1] - J[HiA]; var shL = J[ShA + 1] - J[ShA];
        void Put(int b, Vector3 from, (Vector3 x, Vector3 y, Vector3 z) p, Vector3 to, (Vector3 x, Vector3 y, Vector3 z) q)
        {
            Vector3 R(Vector3 e) => q.x * Vector3.Dot(p.x, e) + q.y * Vector3.Dot(p.y, e) + q.z * Vector3.Dot(p.z, e); Vector3 a = R(Vector3.UnitX), c = R(Y), d = R(Z), t = to - (a * from.X + c * from.Y + d * from.Z);
            m[b * 3] = new(a.X * big, c.X * big, d.X * big, t.X * big + at.X); m[b * 3 + 1] = new(a.Y * big, c.Y * big, d.Y * big, t.Y * big + at.Y); m[b * 3 + 2] = new(a.Z * big, c.Z * big, d.Z * big, t.Z * big + at.Z);
        }
        var rest = Axes(Z, Y); var spine = Vector3.Normalize(J[Nek] - J[Pel]); var legs = Vector3.Normalize(J[HiA] + J[HiA + 1] - J[KnA] - J[KnA + 1] + new Vector3(0, 0, 1e-3f)); var chest = Axes(spine, shL);
        Put(0, PelAt, rest, J[Pel], Axes(spine * .65f + legs * .35f, hipL)); Put(1, PelAt, rest, J[Pel], chest); Put(2, HeadAt, rest, J[Hed], Axes(up, Vector3.Cross(up, fwd)));
        for (int i = 0; i < 2; i++)
        {
            float sd = i == 0 ? -1 : 1; var d = new Vector3(0, sd * MathF.Sin(ArmOut), -MathF.Cos(ArmOut)); var sh = new Vector3(0, sd * .215f, 1.47f); var arm = Axes(-d, Y);
            Put(3 + i, sh, arm, J[ShA + i], Axes(J[ShA + i] - J[ElA + i], shL)); Put(5 + i, sh + d * .27f, arm, J[ElA + i], Axes(J[ElA + i] - J[HaA + i], shL));
            Put(7 + i, new(0, sd * .1f, .97f), rest, J[HiA + i], Axes(J[HiA + i] - J[KnA + i], hipL)); Put(9 + i, new(0, sd * .1f, .48f), rest, J[KnA + i], Axes(J[KnA + i] - J[AnA + i], hipL));
            (Vector3, Vector3, Vector3) Foot(Vector3 toe, Vector3 left) { var x = Vector3.Normalize(toe); var y = Vector3.Normalize(left - x * Vector3.Dot(left, x)); return (x, y, Vector3.Cross(x, y)); }
            Put(11 + i, new(0, sd * .1f, .02f), Foot(new(.2f, 0, -.03f), Y), J[AnA + i], Foot(J[ToA + i] - J[AnA + i], hipL));
        }
        // scarf tails lift and ripple with speed
        float fly = Math.Clamp(s.Spd / 7, .06f, 1), wv = Time * 10 + s.Pos.X; var back = Vector3.Normalize(-new Vector3(chest.x.X, chest.x.Y, 0) + new Vector3(1e-4f, 0, 0)); var sd2 = Vector3.Normalize(shL + new Vector3(0, 1e-4f, 0));
        Vector3 Dir(float ph, float lift) => Vector3.Normalize(back * (fly * lift + .16f) - Z * (1.05f - fly * .85f) + sd2 * MathF.Sin(wv + ph) * .22f * fly + Z * MathF.Cos(wv * 1.3f + ph) * .10f * fly);
        var n0 = J[Pel] + chest.x * -.11f + chest.z * .53f; var d0 = Dir(0, 1.1f); var d1 = Dir(-1.3f, 1.35f); Put(13, new(-.11f, 0, 1.50f), rest, n0, Axes(-d0, shL)); Put(14, new(-.13f, 0, 1.25f), rest, n0 + d0 * .25f, Axes(-d1, shL));
    }

    const float Big = 1.16f, Leg = 1.02f; // slightly larger than life so they read well on screen; leg length in metres
    public static void Shadow(in Pose s)
    {
        Solve(s); var c = Stadium.Lit(Stadium.Sky == Sky.Night ? C(26, 72, 48) : C(38, 88, 42)); float lx = Stadium.Sky == Sky.Sunset ? -.95f : .4f, ly = Stadium.Sky == Sky.Night ? .12f : .3f; var o = s.Pos; float k = Stadium.Scale(o.Y) * Big;
        Vector2 G(int i) => Stadium.P(o.X + (J[i].X + J[i].Z * lx) * Big, o.Y + (J[i].Y + J[i].Z * ly) * Big);
        void L(int a, int b, float w) => Capsule(G(a), G(b), w * k * .8f, w * k * .8f, c);
        L(Pel, Nek, .15f); L(ShA, ShA + 1, .08f); for (int i = 0; i < 2; i++) { L(HiA + i, KnA + i, .09f); L(KnA + i, AnA + i, .07f); L(AnA + i, ToA + i, .06f); L(ShA + i, ElA + i, .055f); L(ElA + i, HaA + i, .05f); } Disc(G(Hed), .15f * k, c);
    }

    public static void Draw(in Pose s, PlayerDef d, TeamDef t, bool gk, float glow = 0)
    {
        Solve(s); var pose = s; var b0 = Stadium.P(s.Pos.X, s.Pos.Y); float k = Stadium.Scale(s.Pos.Y) * Big; if (b0.X < -90 || b0.X > W + 90) return;
        var kit = Stadium.Lit(gk ? t.GkKit : t.Kit); var trim = Stadium.Lit(gk ? Ink : t.Trim); var sho = Stadium.Lit(gk ? Mix(t.GkKit, Ink, .55f) : t.Shorts); var sock = Stadium.Lit(gk ? t.GkKit : t.Sock); var skin = Stadium.Lit(d.Skin); var hair = Stadium.Lit(d.HairCol); var boot = d.Number % 3 == 0 ? C(255, 90, 60) : d.Number % 3 == 1 ? C(40, 36, 54) : C(250, 250, 90); var glove = gk ? C(250, 250, 250) : skin;
        Vector2 Q(Vector3 v) => new(b0.X + v.X * k, b0.Y - (v.Z * Stadium.CosE + v.Y * Stadium.SinE) * k); Vector2 G(int i) => Q(J[i]); float ink = MathF.Max(.8f, k * .019f); var hi = new Vector2(-.3f, -.35f);
        if (glow > 0) for (int i = 0; i < 9; i++) { float a = Time * 3 + i * .7f, h = (Time * 1.7f + i * .37f) % 1; var p = b0 + new Vector2(MathF.Sin(a) * .5f * k * (1 - h * .5f), -h * 2.3f * k); Disc(p, (1 - h) * .34f * k * glow, A(t.Glow, .32f * (1 - h))); }
        void Limb(int a, int b, int c, float ra, float rb, float rc, Color ca, Color cb)
        {
            Vector2 A0 = G(a), B0 = G(b), C0 = G(c); Capsule(A0, B0, ra * k + ink, rb * k + ink, Ink); Capsule(B0, C0, rb * k + ink, rc * k + ink, Ink);
            Capsule(B0, C0, rb * k, rc * k, Shade(cb)); Capsule(B0 + hi * rb * k * .7f, C0 + hi * rc * k * .7f, rb * k * .68f, rc * k * .68f, cb); Capsule(A0, B0, ra * k, rb * k, Shade(ca)); Capsule(A0 + hi * ra * k * .7f, B0 + hi * rb * k * .7f, ra * k * .68f, rb * k * .68f, ca);
        }
        void Leg(int i)
        {
            Vector2 a = G(AnA + i), o = G(ToA + i), kn = G(KnA + i), hp = G(HiA + i); Capsule(a, o, .062f * k + ink, .055f * k + ink, Ink); Limb(HiA + i, KnA + i, AnA + i, .098f, .074f, .056f, skin, sock);
            Capsule(a, o, .062f * k, .055f * k, boot); var sk = Vector2.Lerp(kn, a, .22f); Capsule(kn, sk, .07f * k, .066f * k, skin); var se = Vector2.Lerp(hp, kn, .62f); Capsule(hp, se, .118f * k + ink, .125f * k + ink, Ink); Capsule(hp, se, .118f * k, .125f * k, Shade(sho)); Capsule(hp + hi * .05f * k, se + hi * .05f * k, .09f * k, .092f * k, sho);
        }
        void Arm(int i)
        {
            Limb(ShA + i, ElA + i, HaA + i, .068f, .05f, .044f, skin, gk ? kit : skin); Disc(G(HaA + i), (gk ? .078f : .056f) * k + ink * .6f, Ink); Disc(G(HaA + i), (gk ? .078f : .056f) * k, glove); Vector2 a = G(ShA + i), b = Vector2.Lerp(a, G(ElA + i), gk ? 1 : .68f); Capsule(a, b, .078f * k + ink, .078f * k + ink, Ink); Capsule(a, b, .078f * k, .078f * k, Shade(kit)); Capsule(a + hi * .04f * k, b + hi * .04f * k, .056f * k, .056f * k, kit); if (!gk) { Disc(b, .06f * k, trim); }
        }
        void Torso()
        {
            Vector2 s0 = G(ShA), s1 = G(ShA + 1), h0 = G(HiA), h1 = G(HiA + 1), n = G(Nek), p = G(Pel); var nk = Vector2.Lerp(n, G(Hed), .4f); Capsule(n, nk, .06f * k + ink, .06f * k + ink, Ink); Capsule(n, nk, .06f * k, .06f * k, Shade(skin));
            void Sh(float e, Color c, Vector2 o, float m) { Capsule(s0 + o, s1 + o, .085f * k * m + e, .085f * k * m + e, c); Capsule(h0 + o, h1 + o, .1f * k * m + e, .1f * k * m + e, c); Capsule(n + o, p + o, .13f * k * m + e, .125f * k * m + e, c); Quad(s0 + o, s1 + o, h1 + o, h0 + o, c); }
            Sh(ink, Ink, default, 1); Sh(0, Shade(kit), default, 1); Sh(0, kit, hi * .055f * k, .72f); var c = (n + p) / 2; float fy = fwd.Y;
            // sash + number
            if (MathF.Abs(fy) > .35f && k > 26) { string num = d.Number.ToString(); Text(num, c.X, c.Y - .05f * k, .36f * k, Mix(trim, kit, 0), .5f); }
            Capsule(Vector2.Lerp(n, s0, .5f), Vector2.Lerp(n, s1, .5f), .03f * k, .03f * k, trim);
        }
        void Scarf() // wrapped round the neck, with two tails that stream behind the runner
        {
            var n = Vector3.Lerp(J[Nek], J[Hed], .25f); var bk = -Vector3.Normalize(new Vector3(fwd.X, fwd.Y, 0) + new Vector3(1e-4f, 0, 0)); var sdv = new Vector3(-bk.Y, bk.X, 0); float fly = Math.Clamp(pose.Spd / 7, .12f, 1);
            for (int pass = 0; pass < 2; pass++)
            {
                float e = pass == 0 ? ink : 0; var col = pass == 0 ? Ink : t.Glow;
                for (int i = -1; i <= 1; i += 2) { var a = n + bk * .06f; for (int j = 1; j <= 5; j++) { float w = MathF.Sin(Time * 11 - j * 1.1f + i) * .05f * j * fly; var b = n + bk * (.06f + .17f * j * fly) + sdv * (i * .05f + w) + new Vector3(0, 0, -.13f * j * (1 - fly * .8f)); Capsule(Q(a), Q(b), .05f * k + e, .045f * k + e, col); a = b; } }
                Capsule(Q(n - sdv * .07f), Q(n + sdv * .07f), .075f * k + e, .075f * k + e, col);
            }
        }
        float D(int a, int b) => (J[a].Y + J[b].Y) / 2; Span<(float d, int id)> it = stackalloc (float, int)[6]; it[0] = (D(HiA, KnA) + .02f, 0); it[1] = (D(HiA + 1, KnA + 1) + .02f, 1); it[2] = (D(ShA, ElA), 2); it[3] = (D(ShA + 1, ElA + 1), 3); it[4] = (D(Pel, Nek), 4); it[5] = (J[Hed].Y - .32f, 5);
        for (int i = 1; i < 6; i++) for (int j = i; j > 0 && it[j].d > it[j - 1].d; j--) (it[j], it[j - 1]) = (it[j - 1], it[j]);
        foreach (var (_, id) in it) { if (id < 2) Leg(id); else if (id < 4) Arm(id - 2); else if (id == 4) { if (d.Gear == Gear.Scarf && fwd.Y < 0) Scarf(); Torso(); if (d.Gear == Gear.Scarf && fwd.Y >= 0) Scarf(); } else Head(Q(J[Hed]), k, ink, d, skin, hair, s); }
    }

    static void Head(Vector2 c, float k, float ink, PlayerDef d, Color skin, Color hair, in Pose s)
    {
        float r = .158f * k; var side = Vector3.Cross(fwd, up); float ce = Stadium.CosE, se = Stadium.SinE;
        Vector2 Pj(Vector3 v) => c + new Vector2(v.X, -(v.Z * ce + v.Y * se)) * r; Vector3 V(float f, float sd, float u) => fwd * f + side * sd + up * u; float Near(Vector3 v) => -(v.Y * ce - v.Z * se);
        float face = Near(fwd); var hd = Shade(hair); float wind = MathF.Sin(Time * 9 + s.Pos.Y) * .08f + s.Spd * .035f;
        Span<(float, float, float, float)> sp = stackalloc (float, float, float, float)[14]; int n = 0; // forward, side, up, length
        void Add(Span<(float, float, float, float)> q, float f, float sd, float u, float l) => q[n++] = (f, sd, u, l);
        switch (d.Hair)
        {
            case Hair.Spiky: Add(sp, .3f, 0, 1, 1.75f); Add(sp, -.1f, .55f, .9f, 1.7f); Add(sp, -.1f, -.55f, .9f, 1.7f); Add(sp, -.6f, 0, .85f, 1.85f); Add(sp, -.7f, .6f, .35f, 1.65f); Add(sp, -.7f, -.6f, .35f, 1.65f); Add(sp, -1, 0, .15f, 1.7f); Add(sp, -.8f, .3f, -.35f, 1.4f); Add(sp, -.8f, -.3f, -.35f, 1.4f); Add(sp, .1f, .95f, .35f, 1.35f); Add(sp, .1f, -.95f, .35f, 1.35f); break;
            case Hair.Swept: Add(sp, .5f, .5f, .9f, 1.5f); Add(sp, 0, .8f, .8f, 1.6f); Add(sp, -.4f, .5f, .8f, 1.55f); Add(sp, -.8f, 0, .5f, 1.45f); Add(sp, -.8f, .5f, 0, 1.4f); Add(sp, -.8f, -.5f, 0, 1.35f); Add(sp, .1f, -.7f, .7f, 1.25f); break;
            case Hair.Long: Add(sp, -.8f, 0, -.7f, 2.3f); Add(sp, -.7f, .5f, -.7f, 2.1f); Add(sp, -.7f, -.5f, -.7f, 2.1f); Add(sp, -.2f, .95f, -.5f, 1.7f); Add(sp, -.2f, -.95f, -.5f, 1.7f); Add(sp, -.9f, 0, .2f, 1.4f); Add(sp, 0, .3f, 1, 1.3f); break;
            case Hair.Tail: Add(sp, -1, 0, .45f, 2.5f); Add(sp, -1, .15f, .3f, 2.2f); Add(sp, -.3f, .4f, .9f, 1.3f); Add(sp, .1f, -.5f, .9f, 1.3f); break;
            case Hair.Curly: for (int i = 0; i < 10; i++) { float a = i * .63f; Add(sp, MathF.Cos(a) * .7f - .3f, MathF.Sin(a) * .8f, .55f + (i % 2) * .35f, 1.2f); } break;
        }
        void Lock((float f, float sd, float u, float l) q, float e, Color col)
        {
            var dir = Vector3.Normalize(V(q.f, q.sd, q.u)); var a = Pj(dir * .45f); var tp = dir * q.l + new Vector3(0, 0, 0) - fwd * wind * (q.l - 1); var b = Pj(tp); if (d.Hair == Hair.Curly) { Disc(Pj(dir * .95f), r * .42f + e, col); return; }
            var v = b - a; float l = v.Length(); if (l < 1) return; v /= l; var nn = new Vector2(-v.Y, v.X) * (r * .52f + e); Tri(a + nn, b + v * e * 2.4f, a - nn, col);
        }
        void Locks(Span<(float, float, float, float)> q, bool back)
        {
            for (int pass = 0; pass < 2; pass++) for (int i = 0; i < n; i++) { var (f, sd, u, l) = q[i]; bool bk = Near(Vector3.Normalize(V(f, sd, u))) < .12f || (face > .3f && f <= .3f && u < .8f); if (bk != back) continue; Lock(q[i], pass == 0 ? ink : 0, pass == 0 ? Ink : back ? hd : hair); }
        }
        Locks(sp, true); bool buzz = d.Hair == Hair.Buzz; float cap = buzz ? 1.03f : 1.13f;
        var hc = Pj(V(-.16f, 0, .16f)); var fc = Pj(V(.14f, 0, -.1f));
        void Skull() { Disc(fc, r * .93f + ink, Ink); Disc(fc, r * .93f, Shade(skin)); Disc(fc + new Vector2(-.05f, -.05f) * r, r * .85f, skin); }
        void Cap() { Disc(hc, r * cap + ink, Ink); Disc(hc, r * cap, hd); Disc(hc + new Vector2(-.12f, -.14f) * r, r * cap * .84f, hair); }
        if (face > -.15f) { Cap(); Skull(); } else { Skull(); Cap(); }
        if (face > -.35f)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                var e = V(.82f, i * .42f, -.12f); float vis = Near(e); if (vis < .12f) continue; var p = Pj(e); float ew = r * .17f * Math.Clamp(.45f + face * .7f, .4f, 1), eh = r * .27f;
                bool shut = s.Act == Act.Sad || (s.Act == Act.Cheer && MathF.Sin(s.ActT * 3 + s.Pos.X) > .2f); if (shut) { DrawLineEx(p + new Vector2(-ew, 0), p + new Vector2(ew, 0), MathF.Max(1.2f, r * .08f), Ink); continue; }
                if (r > 9) DrawEllipse((int)p.X, (int)p.Y, ew * 1.35f, eh * 1.1f, White); DrawEllipse((int)p.X, (int)p.Y, ew, eh, Ink); if (r > 9) { Disc(p + new Vector2(0, eh * .3f), ew * .75f, d.Eye); Disc(p + new Vector2(-ew * .3f, -eh * .4f), ew * .42f, White); }
                var q0 = Pj(V(.86f, i * .2f, .16f)); var q1 = Pj(V(.78f, i * .62f, .27f)); DrawLineEx(q0, q1, MathF.Max(1.2f, r * .09f), hd);
            }
            var mo = Pj(V(.9f, 0, -.58f)); if (Near(V(.9f, 0, -.58f)) > 0) { if (s.Act is Act.Cheer or Act.Kick or Act.Slide) { Disc(mo, r * .16f, C(150, 40, 50)); } else DrawLineEx(mo - new Vector2(r * .1f, 0), mo + new Vector2(r * .1f, 0), MathF.Max(1, r * .06f), C(120, 60, 60)); }
            if (!buzz) // fringe over the forehead
                for (int pass = 0; pass < 2; pass++) for (int i = -2; i <= 2; i++) { float o = i * .36f; Vector3 a = V(.52f, o - .24f, .8f), b = V(.52f, o + .24f, .8f), t = V(.98f, o * 1.15f + (d.Hair == Hair.Swept ? .25f : 0), .1f + MathF.Abs(i) * -.09f); if (Near(t) < -.15f) continue; float e = pass == 0 ? ink * .8f : 0; var pa = Pj(a); var pb = Pj(b); var pt = Pj(t); var m = (pa + pb + pt) / 3; Vector2 Ex(Vector2 v) => v + (e > 0 ? Vector2.Normalize(v - m + new Vector2(.001f, 0)) * e * 1.5f : default); Tri(Ex(pa), Ex(pb), Ex(pt), pass == 0 ? Ink : hair); }
        }
        if (d.Gear == Gear.Patch) { var e = V(.86f, .42f, -.1f); if (Near(e) > .1f) { DrawLineEx(Pj(V(.5f, -.6f, .62f)), Pj(e), MathF.Max(1, r * .12f), Ink); Disc(Pj(e), r * .3f, Ink); } }
        if (d.Band || d.Gear == Gear.Patch) { var bc = d.Gear == Gear.Patch ? C(34, 52, 110) : C(240, 60, 60); Vector2? pr = null; for (int i = 0; i <= 14; i++) { float a = -MathF.PI + i * MathF.Tau / 14; var v = V(MathF.Cos(a) * .98f, MathF.Sin(a) * .98f, .34f); var p = Pj(v); if (Near(v) > -.05f) { if (pr is { } q) DrawLineEx(q, p, r * .24f, bc); pr = p; } else pr = null; } }
        Locks(sp, false);
    }

    public static void Ball(Vector3 b, float spin, int spec, Color glow)
    {
        var p = Stadium.P(b); float r = MathF.Max(3.6f, .16f * Stadium.Scale(b.Y, b.Z)); if (spec >= 0) { for (int i = 4; i > 0; i--) Disc(p, r * (1 + i * .55f), A(glow, .2f)); }
        Disc(p, r + MathF.Max(1.2f, r * .14f), Ink); Disc(p, r, Shade(White)); Disc(p + new Vector2(-.12f, -.14f) * r, r * .84f, White);
        for (int i = 0; i < 3; i++) { float a = spin + i * 2.1f; var q = new Vector2(MathF.Cos(a), MathF.Sin(a * .8f + i)) * r * .5f; Disc(p + q, r * .22f, Ink); }
    }
    public static void BallShadow(Vector3 b) { var p = Stadium.P(b.X + b.Z * .25f, b.Y + b.Z * .1f); float r = .16f * Stadium.Scale(b.Y); DrawEllipse((int)p.X, (int)p.Y, r * 1.1f, r * .55f, C(20, 60, 40, 120)); }
}
