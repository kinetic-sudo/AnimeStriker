using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;
using static AnimeStriker.Gfx;
namespace AnimeStriker;

/// <summary>Large close-ups for the menus, the special-shot cut-in and goal scenes: your own picture if there is one, otherwise the 3D model.</summary>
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
        World3D.Bust(d, t, c, s, mood, gk, flip, burn);
    }
}
