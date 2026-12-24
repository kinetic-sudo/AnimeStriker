using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;
namespace AnimeStriker;

/// <summary>Drawing helpers: colours, text and flat shapes for the menus and the television graphics.</summary>
static class Gfx
{
    // The game draws on a virtual canvas 1280 wide; the height follows the window shape (16:9, 16:10 ...).
    public const float W = 1280;
    public static float H = 720;
    public static float Zoom = 1;
    public static Font Font;
    public static float Time;
    public static readonly Random Rng = new();

    public static readonly Color Ink = C(11, 14, 20);
    public static readonly Color White = C(255, 255, 255);
    public static readonly Color Red = C(235, 52, 52);
    public static readonly Color Gold = C(214, 176, 92);

    public static Color C(int r, int g, int b, int a = 255) => new((byte)r, (byte)g, (byte)b, (byte)a);
    public static Color A(Color c, float a) => new(c.R, c.G, c.B, (byte)(Math.Clamp(a, 0, 1) * 255));
    public static Color Mix(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0, 1);
        return new((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t), (byte)(a.A + (b.A - a.A) * t));
    }
    public static float Rand(float a, float b) => a + (float)Rng.NextDouble() * (b - a);
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;
    public static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    public static float Hash(int n) { unchecked { uint x = (uint)n * 374761393u; x = (x ^ (x >> 13)) * 1274126177u; return ((x ^ (x >> 16)) & 0xffffff) / 16777216f; } }

    public static void BeginFrame()
    {
        Zoom = GetScreenWidth() / W;
        H = GetScreenHeight() / Zoom;
        BeginMode2D(new Camera2D { Zoom = Zoom });
    }

    public static Font Bold;
    public static void LoadFont()
    {
        Font Get(string f) { var t = LoadFontEx(Path.Combine(AppContext.BaseDirectory, "assets", f), 128, null, 0); GenTextureMipmaps(ref t.Texture); SetTextureFilter(t.Texture, TextureFilter.Trilinear); return t; }
        Font = Get("BarlowCondensed-SemiBold.ttf"); Bold = Get("BarlowCondensed-ExtraBold.ttf");
    }

    // ---------------------------------------------------------------- text
    public static float TextW(string s, float size, bool bold = false) => MeasureTextEx(bold ? Bold : Font, s, size, 0).X;
    /// <param name="ax">0 = left aligned, .5 = centred, 1 = right aligned</param>
    public static void Text(string s, float x, float y, float size, Color c, float ax = 0, bool bold = false)
    {
        var f = bold ? Bold : Font; var m = MeasureTextEx(f, s, size, 0); DrawTextEx(f, s, new Vector2(x - m.X * ax, y - m.Y * .5f), size, 0, c);
    }

    // ---------------------------------------------------------------- shapes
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
    public static void GradV(float x, float y, float w, float h, Color a, Color b) => DrawRectangleGradientEx(new Rectangle(x, y, w, h), a, b, b, a);
}
