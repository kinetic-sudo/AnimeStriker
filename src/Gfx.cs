using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;
namespace AnimeStriker;

/// <summary>Drawing helpers: colours, text, cel-shaded capsules, filled polygons, speed lines.</summary>
static class Gfx
{
    // The game draws on a virtual canvas 1280 wide; the height follows the window shape (16:9, 16:10 ...).
    public const float W = 1280;
    public static float H = 720;
    public static float Zoom = 1;
    public static Font Font;
    public static float Time;
    public static readonly Random Rng = new();

    public static readonly Color Ink = C(24, 18, 38);
    public static readonly Color White = C(255, 255, 255);
    public static readonly Color Paper = C(255, 250, 240);
    public static readonly Color Gold = C(255, 205, 60);

    public static Color C(int r, int g, int b, int a = 255) => new((byte)r, (byte)g, (byte)b, (byte)a);
    public static Color A(Color c, float a) => new(c.R, c.G, c.B, (byte)(Math.Clamp(a, 0, 1) * 255));
    public static Color Mix(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0, 1);
        return new((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t), (byte)(a.A + (b.A - a.A) * t));
    }
    public static Color Shade(Color c) => Mix(c, C(40, 20, 90), .36f);
    public static float Rand(float a, float b) => a + (float)Rng.NextDouble() * (b - a);
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;
    public static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    public static float OutBack(float t) { t = Math.Clamp(t, 0, 1) - 1; return 1 + 2.7f * t * t * t + 1.7f * t * t; }
    public static float Hash(int n) { unchecked { uint x = (uint)n * 374761393u; x = (x ^ (x >> 13)) * 1274126177u; return ((x ^ (x >> 16)) & 0xffffff) / 16777216f; } }

    public static void BeginFrame()
    {
        Zoom = GetScreenWidth() / W;
        H = GetScreenHeight() / Zoom;
        BeginMode2D(new Camera2D { Zoom = Zoom });
    }

    public static void LoadFont()
    {
        var cps = new List<int>();
        for (int i = 32; i < 127; i++) cps.Add(i);
        foreach (char ch in "疾風紅蓮雷槍氷華月影海嵐一閃必殺技ゴールー試合開始終了前半後延長勝利敗北引分準決勝優•–’←→↑↓") if (!cps.Contains(ch)) cps.Add(ch);
        Font = LoadFontEx(Path.Combine(AppContext.BaseDirectory, "assets", "BarlowCondensed-SemiBold.ttf"), 96, cps.ToArray(), cps.Count);
        GenTextureMipmaps(ref Font.Texture);
        SetTextureFilter(Font.Texture, TextureFilter.Trilinear);
    }

    // ---------------------------------------------------------------- text
    public static float TextW(string s, float size) => MeasureTextEx(Font, s, size, 0).X;
    /// <param name="ax">0 = left aligned, .5 = centred, 1 = right aligned</param>
    public static void Text(string s, float x, float y, float size, Color c, float ax = 0, float outline = 0, float rot = 0, Color? oc = null)
    {
        var m = MeasureTextEx(Font, s, size, 0);
        var org = new Vector2(m.X * ax, m.Y * .5f);
        if (outline > 0)
        {
            var o = A(oc ?? Ink, c.A / 255f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * MathF.PI / 6;
                DrawTextPro(Font, s, new Vector2(x + MathF.Cos(a) * outline, y + MathF.Sin(a) * outline), org, rot, size, 0, o);
            }
        }
        DrawTextPro(Font, s, new Vector2(x, y), org, rot, size, 0, c);
    }

    // ---------------------------------------------------------------- shapes
    public static void Capsule(Vector2 a, Vector2 b, float ra, float rb, Color c)
    {
        var d = b - a; float l = d.Length();
        if (l > .01f)
        {
            var n = new Vector2(-d.Y, d.X) / l;
            Quad(a + n * ra, b + n * rb, b - n * rb, a - n * ra, c);
        }
        Disc(a, ra, c); Disc(b, rb, c);
    }
    public static void Disc(Vector2 p, float r, Color c)
    {
        if (r <= 0) return;
        if (r * Zoom > 14) DrawCircleV(p, r, c); else DrawPoly(p, r * Zoom > 5 ? 16 : 10, r, 0, c);
    }
    public static void Tri(Vector2 a, Vector2 b, Vector2 c, Color col)
    {
        if ((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X) > 0) (b, c) = (c, b);
        DrawTriangle(a, b, c, col);
    }
    public static void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col) { Tri(a, b, c, col); Tri(a, c, d, col); }
    public static void Rect(float x, float y, float w, float h, Color c) => DrawRectangleV(new Vector2(x, y), new Vector2(w, h), c);
    /// <summary>Slanted panel, the basic shape of the whole UI.</summary>
    public static void Slant(float x, float y, float w, float h, float k, Color c) =>
        Quad(new(x + k, y), new(x + w + k, y), new(x + w, y + h), new(x, y + h), c);
    public static void GradV(float x, float y, float w, float h, Color a, Color b) => DrawRectangleGradientEx(new Rectangle(x, y, w, h), a, b, b, a);

    /// <summary>Fills any simple polygon (ear clipping).</summary>
    public static void Poly(IReadOnlyList<Vector2> p, Color c)
    {
        int n = p.Count; if (n < 3) return;
        float area = 0; for (int i = 0; i < n; i++) { var q = p[(i + 1) % n]; area += p[i].X * q.Y - q.X * p[i].Y; }
        var idx = new List<int>(n);
        if (area > 0) for (int i = 0; i < n; i++) idx.Add(i); else for (int i = n - 1; i >= 0; i--) idx.Add(i);
        int guard = 0;
        while (idx.Count > 2 && guard++ < 2000)
        {
            bool cut = false;
            for (int i = 0; i < idx.Count; i++)
            {
                Vector2 a = p[idx[(i + idx.Count - 1) % idx.Count]], b = p[idx[i]], d = p[idx[(i + 1) % idx.Count]];
                float cr = (b.X - a.X) * (d.Y - a.Y) - (b.Y - a.Y) * (d.X - a.X);
                if (cr < 0) continue;
                bool inside = false;
                foreach (int k in idx)
                {
                    var q = p[k]; if (q == a || q == b || q == d) continue;
                    if (Cross(a, b, q) > 0 && Cross(b, d, q) > 0 && Cross(d, a, q) > 0) { inside = true; break; }
                }
                if (inside) continue;
                Tri(a, b, d, c); idx.RemoveAt(i); cut = true; break;
            }
            if (!cut) break;
        }
    }
    static float Cross(Vector2 a, Vector2 b, Vector2 q) => (b.X - a.X) * (q.Y - a.Y) - (b.Y - a.Y) * (q.X - a.X);
    static Vector2 Catmull(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
    public static void Stroke(IReadOnlyList<Vector2> p, float w, Color c, bool closed = true)
    {
        for (int i = 0; i < p.Count - (closed ? 0 : 1); i++) { var q = p[(i + 1) % p.Count]; DrawLineEx(p[i], q, w, c); Disc(p[i], w / 2, c); }
        if (!closed) Disc(p[^1], w / 2, c);
    }
    /// <summary>Smooth closed or open curve through the given points (Catmull-Rom).</summary>
    public static List<Vector2> Smooth(Vector2[] p, bool closed = true, int seg = 6)
    {
        var o = new List<Vector2>(); int n = p.Length;
        Vector2 G(int i) => closed ? p[(i % n + n) % n] : p[Math.Clamp(i, 0, n - 1)];
        for (int i = 0; i < (closed ? n : n - 1); i++)
            for (int s = 0; s < seg; s++) o.Add(Catmull(G(i - 1), G(i), G(i + 1), G(i + 2), s / (float)seg));
        if (!closed) o.Add(p[^1]);
        return o;
    }

    /// <summary>Manga focus lines radiating from a point.</summary>
    public static void SpeedLines(Vector2 c, float inner, Color col, int count = 90, float width = 1)
    {
        int seed = (int)(Time * 16) * 977;
        for (int i = 0; i < count; i++)
        {
            float a = (i + Hash(seed + i)) / count * MathF.Tau, r0 = inner * (.8f + .9f * Hash(seed + i * 3 + 1));
            var d = new Vector2(MathF.Cos(a), MathF.Sin(a) * .7f); var n = new Vector2(-d.Y, d.X);
            float w = (4 + 16 * Hash(seed + i * 7)) * width;
            Tri(c + d * r0, c + d * 1100 + n * w, c + d * 1100 - n * w, col);
        }
    }
    public static void HorizLines(float y0, float y1, Color col, int count, float dir)
    {
        for (int i = 0; i < count; i++)
        {
            float sp = 1800 + 2400 * Hash(i * 5), len = 200 + 500 * Hash(i * 9 + 2);
            float x = (Hash(i * 13) * 3000 + Time * sp * dir) % (W + 1200); if (x < 0) x += W + 1200; x -= 800;
            float y = y0 + (y1 - y0) * Hash(i * 17 + 3), w = 1 + 5 * Hash(i * 3);
            Tri(new(x, y), new(x + len, y - w), new(x + len, y + w), col);
        }
    }
}
