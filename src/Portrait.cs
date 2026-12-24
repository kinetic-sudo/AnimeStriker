using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;
using static AnimeStriker.Gfx;
namespace AnimeStriker;

/// <summary>Large hand-shaped anime busts for the menus, the special-shot cut-in and goal scenes.</summary>
static class Portrait
{
    static readonly Dictionary<string, Texture2D> art = new();
    /// <summary>Your own picture for a player, if assets/portraits/NAME.png exists. Id 0 means there is none.</summary>
    static Texture2D Art(string name)
    {
        if (art.TryGetValue(name, out var t)) return t; var f = Path.Combine(AppContext.BaseDirectory, "assets", "portraits", name + ".png");
        if (File.Exists(f)) { t = LoadTexture(f); GenTextureMipmaps(ref t); SetTextureFilter(t, TextureFilter.Trilinear); } return art[name] = t;
    }
    /// <param name="s">half the face width in pixels</param>
    /// <param name="mood">0 calm smirk, 1 fierce, 2 shouting with joy</param>
    public static void Draw(PlayerDef d, TeamDef t, Vector2 c, float s, int mood, bool gk = false, bool flip = false, float burn = 0)
    {
        var tex = Art(d.Name);
        if (tex.Id != 0) { float w = s * 5, h = w * tex.Height / tex.Width; DrawTexturePro(tex, new Rectangle(0, 0, flip ? -tex.Width : tex.Width, tex.Height), new Rectangle(c.X, c.Y + MathF.Sin(Time * 2.2f) * .012f * s, w, h), new(w / 2, h * .36f), 0, White); return; }
        float m = flip ? -1 : 1, bob = MathF.Sin(Time * 2.2f) * .012f, ink = s * .034f, wind = MathF.Sin(Time * (3 + burn * 9)) * (.03f + burn * .05f);
        Vector2 V(float x, float y) => c + new Vector2(x * m, y + bob) * s; Vector2[] M(params float[] a) { var o = new Vector2[a.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = V(a[i * 2], a[i * 2 + 1]); return o; }
        void Fill(IReadOnlyList<Vector2> p, Color f, float w = 1) { if (w > 0) Stroke(p, ink * 2 * w, Ink); Poly(p, f); }
        Color hair = d.HairCol, hd = Shade(hair), hl = Mix(hair, White, .45f), skin = d.Skin, sd = Mix(skin, C(190, 80, 100), .34f), kit = gk ? t.GkKit : t.Kit, trim = gk ? Ink : t.Trim;

        // ---- hair behind the head
        void Spike(float x, float y, float tx, float ty, float w, Color col, bool line = true)
        {
            tx += wind * (MathF.Abs(tx) + 1); var a = V(x, y); var b = V(tx, ty); var n = Vector2.Normalize(new Vector2(-(b - a).Y, (b - a).X)) * w * s; var mid = (a + b) / 2;
            var p = Smooth(new[] { a + n, mid + n * .8f, b }, false, 6); p.AddRange(Smooth(new[] { b, mid - n * .5f, a - n }, false, 6)); if (line) for (int i = 0; i < p.Count - 1; i++) { float k = 1 - MathF.Abs(i - p.Count / 2f) / (p.Count / 2f), w0 = ink * 2 * (1 - .55f * k); DrawLineEx(p[i], p[i + 1], w0, Ink); if (k < .85f) Disc(p[i], w0 / 2, Ink); } Poly(p, col);
        }
        switch (d.Hair)
        {
            case Hair.Spiky: float[][] sp = { new[]{ -.6f,-.6f,-1.42f,-1.02f,.42f }, new[]{ .6f,-.6f,1.62f,-1.0f,.42f }, new[]{ -.75f,-.1f,-1.32f,-.3f,.34f }, new[]{ .75f,-.1f,1.42f,-.24f,.34f }, new[]{ -.45f,-.9f,-.86f,-1.72f,.46f }, new[]{ .45f,-.9f,1.3f,-1.66f,.46f }, new[]{ 0f,-1f,.38f,-1.98f,.5f }, new[]{ -.8f,.3f,-1.3f,.55f,.24f }, new[]{ .8f,.3f,1.32f,.6f,.24f } }; foreach (var q in sp) Spike(q[0], q[1], q[2], q[3], q[4], hd); break;
            case Hair.Swept: Spike(.2f, -.8f, 1.75f, -1.45f, .5f, hd); Spike(.5f, -.5f, 1.75f, -.75f, .45f, hd); Spike(.7f, 0, 1.4f, .2f, .3f, hd); Spike(-.6f, -.4f, -1.35f, -.2f, .35f, hd); Spike(-.1f, -.9f, .9f, -1.95f, .45f, hd); break;
            case Hair.Long: for (int i = -3; i <= 3; i++) Spike(i * .3f, .1f, i * .5f, 2.3f - MathF.Abs(i) * .18f, .36f, hd); Spike(-.7f, -.3f, -1.4f, 1.1f, .3f, hd); Spike(.7f, -.3f, 1.4f, 1.1f, .3f, hd); break;
            case Hair.Tail: Spike(.3f, -.8f, 2.1f, .3f, .4f, hd); Spike(.3f, -.9f, 2.2f, -.6f, .34f, hd); Spike(-.7f, -.2f, -1.2f, .5f, .22f, hd); break;
            case Hair.Curly: for (int i = 0; i < 13; i++) { float a = MathF.PI * (.92f + i * .0975f); Disc(V(MathF.Cos(a) * 1.02f, MathF.Sin(a) * 1.12f - .12f), s * .36f + ink, Ink); } for (int i = 0; i < 13; i++) { float a = MathF.PI * (.92f + i * .0975f); Disc(V(MathF.Cos(a) * 1.02f, MathF.Sin(a) * 1.12f - .12f), s * .36f, hd); } break;
        }
        // ---- neck and shirt
        Fill(M(-.34f, .8f, .34f, .8f, .4f, 1.75f, -.4f, 1.75f), sd); var body = Smooth(M(-.42f, 1.42f, -1.2f, 1.72f, -1.95f, 1.98f, -2.3f, 2.9f, -2.4f, 4.4f, 2.4f, 4.4f, 2.3f, 2.9f, 1.95f, 1.98f, 1.2f, 1.72f, .42f, 1.42f, 0, 2f), true, 5); Fill(body, kit);
        Poly(M(1.25f, 1.75f, 1.95f, 1.98f, 2.3f, 2.9f, 2.4f, 4.4f, .95f, 4.4f, 1.15f, 3f), Shade(kit)); Poly(M(-1.95f, 1.98f, -1.62f, 1.86f, -1.72f, 4.4f, -2.38f, 4.4f, -2.3f, 2.9f), trim); Poly(M(1.95f, 1.98f, 1.62f, 1.86f, 1.72f, 4.4f, 2.38f, 4.4f, 2.3f, 2.9f), Shade(trim));
        Fill(M(-.5f, 1.38f, -.34f, 1.3f, 0, 1.92f, .34f, 1.3f, .5f, 1.38f, .06f, 2.2f, -.06f, 2.2f), trim, .7f); Text(d.Number.ToString(), V(0, 2.85f).X, V(0, 2.85f).Y, s * 1.25f, trim, .5f, s * .03f, 0, Shade(kit));
        // ---- ears, face
        foreach (int e in new[] { -1, 1 }) { Fill(Smooth(M(e * .92f, -.05f, e * 1.14f, -.14f, e * 1.16f, .18f, e * .98f, .42f, e * .86f, .3f), true, 4), skin); DrawLineEx(V(e * 1.06f, 0), V(e * .98f, .24f), ink, sd); }
        float jaw = mood == 2 ? .1f : 0; var face = Smooth(M(-.95f, -.5f, -.97f, .05f, -.88f, .5f, -.56f, .96f + jaw, -.13f, 1.24f + jaw, .13f, 1.24f + jaw, .56f, .96f + jaw, .88f, .5f, .97f, .05f, .95f, -.5f, .6f, -1.02f, 0, -1.16f, -.6f, -1.02f), true, 6); Fill(face, skin);
        Poly(Smooth(M(.97f, .05f, .88f, .5f, .56f, .96f + jaw, .13f, 1.24f + jaw, -.1f, 1.23f + jaw, .4f, .9f + jaw, .68f, .5f, .74f, 0, .86f, -.3f), true, 4), sd); Poly(M(-.93f, -.45f, .93f, -.45f, .9f, -.18f, .6f, -.28f, .35f, -.12f, .1f, -.3f, -.2f, -.12f, -.5f, -.28f, -.9f, -.16f), sd);
        // ---- eyes
        foreach (int e in new[] { -1, 1 })
        {
            float ex = e * .46f; bool joy = mood == 2; if (joy) { Stroke(Smooth(M(ex - .27f, .16f, ex - .12f, -.06f, ex + .12f, -.06f, ex + .27f, .16f), false, 6), ink * 2.6f, Ink, false); }
            else
            {
                float inn = -e, sq = mood == 1 ? .1f : 0; var wh = Smooth(M(ex + inn * .27f, .2f, ex + inn * .22f, -.02f + sq, ex, -.12f + sq * .6f, ex - inn * .28f, -.14f, ex - inn * .31f, .06f, ex - inn * .18f, .32f, ex + inn * .1f, .36f), true, 5); Poly(wh, White);
                var ic = V(ex + inn * .02f, .12f); float iw = s * .165f, ih = s * .225f; DrawEllipse((int)ic.X, (int)ic.Y, iw, ih, Ink); DrawEllipse((int)ic.X, (int)(ic.Y + ih * .06f), iw * .86f, ih * .84f, Mix(d.Eye, Ink, .4f)); DrawEllipse((int)ic.X, (int)(ic.Y + ih * .34f), iw * .72f, ih * .52f, Mix(d.Eye, White, burn * .4f)); DrawEllipse((int)ic.X, (int)(ic.Y + ih * .62f), iw * .42f, ih * .2f, Mix(d.Eye, White, .55f)); DrawEllipse((int)ic.X, (int)ic.Y, iw * .36f, ih * .4f, Ink); Disc(ic + new Vector2(-iw * .38f, -ih * .42f), iw * .34f, White); Disc(ic + new Vector2(iw * .42f, ih * .36f), iw * .16f, White);
                Poly(M(ex + inn * .3f, .2f, ex + inn * .24f, -.08f + sq, ex, -.2f + sq * .6f, ex - inn * .3f, -.22f, ex - inn * .42f, -.28f, ex - inn * .33f, -.02f, ex - inn * .24f, -.1f, ex, -.09f + sq * .6f, ex + inn * .2f, .02f + sq), Ink); DrawLineEx(V(ex - inn * .2f, .34f), V(ex + inn * .08f, .38f), ink * .9f, Mix(Ink, skin, .25f));
                if (burn > 0) { Disc(ic, iw * 1.7f, A(t.Glow, .22f * burn)); for (int k = 0; k < 3; k++) { var w = V(ex - inn * (.35f + k * .16f), -.1f - k * .16f - .05f * MathF.Sin(Time * 20 + k)); Tri(V(ex - inn * .24f, .06f), V(ex - inn * .3f, -.14f), w, A(t.Glow, .55f * burn)); } }
            }
            float a = mood == 1 ? .2f : mood == 2 ? -.12f : .06f; Poly(M(ex - e * .32f, -.3f + a, ex - e * .3f, -.4f + a, ex + e * .1f, -.5f - a * .3f, ex + e * .42f, -.44f - a * .5f, ex + e * .1f, -.38f - a * .3f), Mix(hair, Ink, .55f));
        }
        // ---- nose, mouth, marks
        Poly(M(.02f, .42f, .1f, .56f, -.03f, .6f), sd); if (mood == 0) { Stroke(Smooth(M(-.2f, .82f, 0, .87f, .18f, .82f, .27f, .74f), false, 5), ink * 1.3f, C(110, 40, 50), false); }
        else { float w = mood == 2 ? .36f : .27f, h = mood == 2 ? .36f : .2f; var mo = Smooth(M(-w, .72f, 0, mood == 2 ? .74f : .7f, w, .72f, w * .72f, .72f + h, 0, .74f + h * 1.15f, -w * .72f, .72f + h), true, 5); Fill(mo, C(140, 30, 48), .55f); Poly(M(-w * .86f, .745f, w * .86f, .745f, w * .74f, .745f + h * .32f, -w * .74f, .745f + h * .32f), White); if (mood == 2) { var tg = V(0, .7f + h); DrawEllipse((int)tg.X, (int)tg.Y, s * .16f, s * .08f, C(240, 110, 120)); } }
        if (d.Number % 5 == 4 || d.Number == 9) { DrawLineEx(V(-.78f, .42f), V(-.52f, .54f), s * .09f, C(255, 240, 215)); DrawLineEx(V(-.7f, .5f), V(-.6f, .44f), s * .02f, C(210, 160, 140)); }
        if (mood == 2) foreach (int e in new[] { -1, 1 }) for (int k = 0; k < 3; k++) DrawLineEx(V(e * (.56f + k * .1f), .38f), V(e * (.52f + k * .1f), .5f), ink * .7f, C(240, 110, 110));
        // ---- skull hair + fringe
        void Fringe(params float[][] q) { foreach (var f in q) Spike(f[0], f[1], f[2], f[3], f[4], hair); }
        var top = Smooth(M(-1.02f, -.12f, -1.12f, -.62f, -.86f, -1.18f, -.3f, -1.46f, .3f, -1.46f, .86f, -1.18f, 1.12f, -.62f, 1.02f, -.12f, .9f, -.52f, .55f, -.78f, 0, -.84f, -.55f, -.78f, -.9f, -.52f), true, 5);
        if (d.Hair == Hair.Buzz) { Fill(Smooth(M(-.98f, -.2f, -1.02f, -.62f, -.74f, -1.1f, 0, -1.3f, .74f, -1.1f, 1.02f, -.62f, .98f, -.2f, .84f, -.62f, .4f, -.72f, -.4f, -.72f, -.84f, -.62f), true, 5), hair); }
        else
        {
            Fill(top, hair);
            if (d.Hair is Hair.Spiky) Fringe(new[] { -.75f, -.85f, -.98f, .22f, .24f }, new[] { .75f, -.85f, 1f, .22f, .24f }, new[] { -.5f, -.95f, -.52f, -.12f, .26f }, new[] { .48f, -.95f, .56f, -.1f, .26f }, new[] { 0f, -1f, .08f, .06f, .28f });
            else if (d.Hair is Hair.Swept) Fringe(new[] { .85f, -.75f, 1.02f, .3f, .2f }, new[] { -.8f, -.75f, -1f, .2f, .2f }, new[] { -.55f, -1f, .1f, -.16f, .3f }, new[] { -.2f, -1.05f, .55f, -.06f, .32f }, new[] { .25f, -1.05f, .95f, -.1f, .3f });
            else if (d.Hair is Hair.Long) Fringe(new[] { -.82f, -.8f, -1.04f, .95f, .2f }, new[] { .82f, -.8f, 1.04f, .95f, .2f }, new[] { -.45f, -1f, -.62f, -.04f, .28f }, new[] { .15f, -1f, .3f, 0f, .3f }, new[] { .5f, -1f, .74f, -.02f, .24f });
            else if (d.Hair is Hair.Tail) Fringe(new[] { -.82f, -.8f, -1.02f, .55f, .16f }, new[] { .82f, -.8f, 1.02f, .55f, .16f }, new[] { -.1f, -1.05f, -.68f, -.14f, .26f }, new[] { .15f, -1.05f, .66f, -.12f, .26f });
            else { for (int i = -3; i <= 3; i++) Disc(V(i * .29f, -.74f - (i % 2 == 0 ? .1f : 0)), s * .24f + ink * .7f, Ink); for (int i = -3; i <= 3; i++) Disc(V(i * .29f, -.74f - (i % 2 == 0 ? .1f : 0)), s * .24f, hair); }
            Fill(Smooth(M(-.8f, -1f, -.3f, -1.4f, .3f, -1.4f, .8f, -1f, .3f, -.9f, -.3f, -.9f), true, 5), hair, 0);
        }
        if (d.Hair != Hair.Curly) for (int i = 0; i < 5; i++) { float x = -.62f + i * .3f, y = -1.06f + MathF.Abs(i - 2) * .09f; Tri(V(x, y - .1f), V(x + .2f, y - .12f), V(x + .1f, y + .16f), hl); }
        if (d.Gear == Gear.Scarf) // scarf, and a crescent painted on the cheek
        {
            Fill(Smooth(M(-.95f, 1.5f, -.5f, 1.22f, 0, 1.42f, .5f, 1.22f, .95f, 1.5f, .8f, 1.95f, 0, 2.2f, -.8f, 1.95f), true, 5), t.Glow); Stroke(Smooth(M(-.75f, 1.62f, 0, 1.86f, .75f, 1.6f), false, 6), ink, Shade(t.Glow), false);
            Fill(Smooth(M(.55f, 1.8f, 1.05f, 1.75f, 1.25f + wind, 2.7f, 1.1f + wind * 2, 3.5f, .7f + wind * 2, 3.4f, .75f, 2.6f), true, 5), Shade(t.Glow)); Poly(Smooth(M(-.62f, .4f, -.74f, .56f, -.6f, .74f, -.64f, .57f), true, 5), t.Glow);
        }
        if (d.Gear == Gear.Patch) // navy bandana and an eyepatch
        {
            var navy = C(34, 52, 110); Stroke(M(-.95f, -.42f, .46f, .1f, .97f, .3f), ink * 2.2f, Ink, false); Fill(Smooth(M(.16f, -.14f, .46f, -.22f, .78f, -.12f, .74f, .26f, .48f, .46f, .2f, .28f), true, 5), Ink);
            Fill(Smooth(M(-1.12f, -.5f, -1.02f, -1.05f, -.5f, -1.52f, .1f, -1.6f, .7f, -1.42f, 1.08f, -.98f, 1.12f, -.5f, .6f, -.8f, 0, -.9f, -.6f, -.8f), true, 5), navy); Stroke(Smooth(M(-1.05f, -.68f, -.55f, -.98f, 0, -1.07f, .55f, -.98f, 1.05f, -.68f), false, 6), ink * 1.6f, t.Trim, false);
            Fill(Smooth(M(1.02f, -.72f, 1.5f, -.95f + wind, 1.72f, -.62f + wind, 1.3f, -.5f), true, 5), navy); Fill(Smooth(M(1.02f, -.6f, 1.42f, -.3f + wind, 1.5f, .1f + wind, 1.12f, -.2f), true, 5), Shade(navy));
        }
        if (d.Band) { Fill(Smooth(M(-1.08f, -.66f, -.6f, -.98f, 0, -1.08f, .6f, -.98f, 1.08f, -.66f, 1.1f, -.44f, .6f, -.76f, 0, -.86f, -.6f, -.76f, -1.1f, -.44f), true, 5), C(240, 58, 62), .7f); }
    }
}
