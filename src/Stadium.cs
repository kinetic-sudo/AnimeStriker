using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;
using static AnimeStriker.Gfx;
namespace AnimeStriker;

enum Sky { Day, Sunset, Night }

/// <summary>Perspective camera plus everything that is not a player: sky, stands, crowd, grass, goals.</summary>
static class Stadium
{
    public static Vector3 Cam = new(0, -30, 13); public static float Tilt = .42f, F = 1300;
    static float cs, sn, shx, shy; public static float CosE => cs; public static float SinE => sn; public static Vector2 ShakeOff => new(shx, shy);
    public static Sky Sky = Sky.Day;
    static Texture2D fans, cloud, turf; static float cloudT;

    public static void Aim(Vector3 cam, float tilt, float f, float shake = 0)
    {
        Cam = cam; Tilt = tilt; F = f; cs = MathF.Cos(tilt); sn = MathF.Sin(tilt); shx = Rand(-1, 1) * shake * 16; shy = Rand(-1, 1) * shake * 12;
    }
    public static float Depth(float y, float z) => (y - Cam.Y) * cs + (Cam.Z - z) * sn;
    public static float Scale(float y, float z = 0) => F / MathF.Max(1, Depth(y, z));
    public static Vector2 P(float x, float y, float z = 0)
    {
        float d = MathF.Max(1, Depth(y, z)), u = (y - Cam.Y) * sn - (Cam.Z - z) * cs; return new(W / 2 + shx + (x - Cam.X) * F / d, H / 2 + shy - u * F / d);
    }
    public static Vector2 P(Vector3 v) => P(v.X, v.Y, v.Z);

    public static void Load()
    {
        // a strip of 16 little anime supporters, tinted per row when drawn
        var img = GenImageColor(16 * 48, 64, C(0, 0, 0, 0)); var r = new Random(9);
        Color[] hair = { C(50, 40, 60), C(80, 55, 45), C(210, 80, 60), C(70, 110, 200), C(235, 205, 120), C(120, 90, 170), C(30, 26, 40), C(230, 140, 170) };
        for (int i = 0; i < 16; i++)
        {
            int x = i * 48 + 24; var sh = i % 4 == 3 ? C(255, 225, 120) : i % 3 == 0 ? C(225, 230, 240) : C(255, 255, 255); var skin = i % 3 == 1 ? C(200, 145, 110) : C(255, 218, 190); var hc = hair[r.Next(hair.Length)];
            ImageDrawCircle(ref img, x, 62, 17, sh); ImageDrawRectangle(ref img, x - 17, 60, 34, 4, sh);
            if (i % 5 == 2) { ImageDrawRectangle(ref img, x - 22, 14, 7, 40, sh); ImageDrawRectangle(ref img, x + 15, 14, 7, 40, sh); ImageDrawCircle(ref img, x - 19, 13, 5, skin); ImageDrawCircle(ref img, x + 18, 13, 5, skin); }
            ImageDrawCircle(ref img, x, 27, 15, hc); ImageDrawCircle(ref img, x, 32, 11, skin); ImageDrawRectangle(ref img, x - 11, 20, 22, 7, hc);
            ImageDrawRectangle(ref img, x - 6, 30, 3, 5, C(40, 30, 50)); ImageDrawRectangle(ref img, x + 4, 30, 3, 5, C(40, 30, 50));
        }
        fans = LoadTextureFromImage(img); UnloadImage(img); GenTextureMipmaps(ref fans); SetTextureFilter(fans, TextureFilter.Trilinear); SetTextureWrap(fans, TextureWrap.Repeat);
        // turf: fine upright blades, laid over the mowing stripes
        img = GenImageColor(512, 512, C(0, 0, 0, 0)); for (int i = 0; i < 60000; i++) { int x = r.Next(512), y = r.Next(512), l = 2 + r.Next(6); var c = r.Next(2) == 0 ? C(12, 40, 14, 30 + r.Next(50)) : C(196, 224, 130, 16 + r.Next(38)); for (int j = 0; j < l; j++) ImageDrawPixel(ref img, x, (y + j) & 511, c); }
        turf = LoadTextureFromImage(img); UnloadImage(img); GenTextureMipmaps(ref turf); SetTextureFilter(turf, TextureFilter.Trilinear); SetTextureWrap(turf, TextureWrap.Repeat);
        // soft flat-shaded cumulus
        img = GenImageColor(512, 256, C(0, 0, 0, 0)); (int x, int y, int rad)[] puff = { (110, 190, 50), (170, 150, 62), (240, 115, 78), (315, 135, 66), (380, 175, 54), (430, 200, 36), (70, 212, 32) };
        foreach (var (x, y, q) in puff) ImageDrawCircle(ref img, x, y, q, C(190, 205, 235)); foreach (var (x, y, q) in puff) ImageDrawCircle(ref img, x - 6, y - 9, (int)(q * .86f), C(255, 255, 255));
        ImageDrawRectangle(ref img, 0, 222, 512, 34, C(0, 0, 0, 0)); cloud = LoadTextureFromImage(img); UnloadImage(img); GenTextureMipmaps(ref cloud); SetTextureFilter(cloud, TextureFilter.Trilinear);
    }

    public static (Color top, Color bot, Color cloud) SkyCols() => Sky switch
    {
        Sky.Day => (C(34, 120, 230), C(170, 228, 255), White), Sky.Sunset => (C(82, 60, 160), C(255, 170, 110), C(255, 205, 190)), _ => (C(12, 14, 52), C(62, 58, 130), C(110, 110, 180)),
    };
    public static void DrawSky(float horizon)
    {
        var (a, b, cl) = SkyCols(); GradV(0, -20, W, horizon + 40, a, b); cloudT = Time * 5;
        if (Sky == Sky.Night) for (int i = 0; i < 90; i++) Disc(new(Hash(i) * W, Hash(i + 500) * horizon), .6f + Hash(i + 90) * 1.4f, A(White, .4f + .5f * MathF.Abs(MathF.Sin(Time * (.5f + Hash(i)) + i))));
        if (Sky == Sky.Sunset) { Disc(new(930, horizon - 60), 90, C(255, 236, 180, 60)); Disc(new(930, horizon - 60), 58, C(255, 240, 200)); }
        for (int i = 0; i < 7; i++)
        {
            float s = .5f + Hash(i * 3) * .9f, w = 512 * s, h = 256 * s, x = (Hash(i * 7 + 1) * 1900 + cloudT * s * 1.5f - Cam.X * 2) % 1900; if (x < 0) x += 1900; x -= 500;
            DrawTexturePro(cloud, new Rectangle(0, 0, 512, 256), new Rectangle(x, horizon - h * .62f - Hash(i * 5) * horizon * .6f, w, h), default, 0, A(cl, .95f));
        }
    }

    public static Color Lit(Color c) => Sky switch { Sky.Day => c, Sky.Sunset => Mix(c, C(255, 120, 70), .16f), _ => Mix(c, C(40, 40, 130), .12f) };

    /// <summary>Draws the whole ground and the stands behind it.</summary>
    public static void Draw(Match m, float cheer)
    {
        float hz = Math.Clamp(P(0, 400, 0).Y, 0, H); if (P(0, 60, 17).Y > -10) DrawSky(MathF.Max(hz, 40));
        // far stand: back wall, roof, rows of fans
        const float HX = Match.HX, HY = Match.HY; float y0 = HY + 7, x0 = -90, x1 = 90;
        void Wall(float xa, float xb, float y, float za, float zb, Color c) { var a = P(xa, y, zb); var b = P(xb, y, za); Rect(a.X, a.Y, b.X - a.X, b.Y - a.Y, c); }
        Wall(x0, x1, y0 + 17, 0, 17, Lit(C(70, 78, 120))); Wall(x0, x1, y0 + 15, 16.4f, 17.8f, Lit(C(235, 240, 250))); for (int i = -8; i <= 8; i++) Wall(i * 10 - .2f, i * 10 + .2f, y0 + 14.5f, 9, 17, Lit(C(200, 208, 228)));
        for (int r = 11; r >= 0; r--) Row(x0, x1, y0 + 2 + r * 1.15f, 1.7f + r * .82f, r, cheer, m);
        // side stands
        foreach (int sd in new[] { -1, 1 }) for (int k = 0; k < 11; k++)
            {
                int r = 10 - k; float xa = sd * (HX + 9 + r * 1.3f), z = 1.2f + r * .8f; var c = Lit(Mix(C(66, 74, 118), C(92, 102, 150), r % 2)); var a = P(xa, y0 + 6, z); var b = P(xa, -HY - 9, z);
                if (MathF.Min(a.X, b.X) > W + 80 || MathF.Max(a.X, b.X) < -80) continue; Quad(a, b, P(xa, -HY - 9, 0), P(xa, y0 + 6, 0), c);
                for (int q = 26; q >= 0; q--) { float yy = -HY - 6 + q * 2.4f; Fan(new(xa + sd * .5f, yy, z), q * 7 + r * 5, r, cheer, m); }
            }
        // ground
        var g1 = Lit(Sky == Sky.Night ? C(52, 122, 66) : C(92, 146, 62)); var g2 = Lit(Sky == Sky.Night ? C(44, 108, 58) : C(78, 130, 54)); var run = Lit(C(58, 82, 62));
        Quad(P(-HX - 9, y0 + .3f), P(HX + 9, y0 + .3f), P(HX + 9, -HY - 14), P(-HX - 9, -HY - 14), run); Quad(P(-HX - 4.5f, HY + 4), P(HX + 4.5f, HY + 4), P(HX + 4.5f, -HY - 4), P(-HX - 4.5f, -HY - 4), g2);
        for (int i = 0; i < 20; i++) { float a = -HX + i * 5; Quad(P(a, HY + 4), P(a + 5, HY + 4), P(a + 5, -HY - 4), P(a, -HY - 4), i % 2 == 0 ? g1 : g2); }
        Turf(P(0, HY + 4).Y); Lines(); Boards(y0 - 1.5f);
    }
    /// <summary>The camera never turns sideways, so each screen row shows one distance: grass is laid down as thin rows, each at its own scale.</summary>
    static void Turf(float top)
    {
        const float step = 2, ppm = 34; float G(float sy) { float u = (H / 2 + shy - sy) / F; return Cam.Y + Cam.Z * (cs + u * sn) / (sn - u * cs); }
        for (float sy = MathF.Max(0, top); sy < H; sy += step) { float y = G(sy), y2 = G(sy + step), s = Scale(y); DrawTexturePro(turf, new Rectangle((Cam.X - W / 2 / s) * ppm, -y * ppm, W / s * ppm, (y - y2) * ppm), new Rectangle(shx, sy, W, step), default, 0, White); }
    }
    static readonly Color[] rowTint = { C(255, 235, 235), C(230, 240, 255), C(255, 250, 220) };
    static Color Tint(int r, int k, Match m) { var kit = Hash(k * 31 + r * 7) < .5f ? m.Teams[Hash(k / 6 * 3) < .5f ? 0 : 1].Kit : rowTint[(r + k) % 3]; return Lit(Mix(kit, Mix(C(70, 60, 130), White, .15f), .42f + r * .03f)); }
    static void Row(float xa, float xb, float y, float z, int r, float cheer, Match m)
    {
        var a = P(xa, y, z); var b = P(xb, y, 0); if (a.Y > H || P(0, y, z + 1.6f).Y < -400) { } Rect(a.X, a.Y, b.X - a.X, MathF.Max(2, P(0, y, z - 1.1f).Y - a.Y), Lit(Mix(C(66, 74, 118), C(92, 102, 150), r % 2)));
        for (int k = 0; k < 190; k++) { float x = xa + (k + .5f * (r % 2)) * .95f; var p = P(x, y, z); if (p.X < -40 || p.X > W + 40) continue; Fan(new(x, y, z), k * 3 + r * 11, r, cheer, m); }
    }
    static void Fan(Vector3 at, int k, int r, float cheer, Match m)
    {
        if (Hash(k * 17 + r) < .06f) return; float hop = MathF.Max(0, MathF.Sin(Time * (5 + Hash(k) * 4) + k * 1.7f)) * (.04f + cheer * .4f); var p = P(at.X, at.Y, at.Z + hop); float s = Scale(at.Y, at.Z), w = .92f * s, h = 1.25f * s; if (p.X < -w || p.X > W + w || p.Y < 0 || p.Y - h > H) return;
        int id = (int)(Hash(k * 5 + r * 3) * 16) % 16; DrawTexturePro(fans, new Rectangle(id * 48, 0, 48, 64), new Rectangle(p.X - w / 2, p.Y - h, w, h), default, 0, Tint(r, k, m));
    }
    static void Boards(float y)
    {
        string[] ads = { "KAZE COLA", "RAMEN BOLT", "MOON BOOTS", "NEKO MART", "HYPER TEA", "STAR RAIL TOYS" }; Color[] cs = { C(230, 50, 70), C(30, 60, 150), C(250, 190, 40), C(30, 150, 130), C(120, 60, 180), C(240, 110, 40) };
        for (int i = 0; i < 12; i++) { float a = -60 + i * 10; var p = P(a, y, 1.15f); var q = P(a + 9.9f, y, 0); if (q.X < 0 || p.X > W) continue; int k = (i + (int)(Time / 6)) % 6; Rect(p.X, p.Y, q.X - p.X, q.Y - p.Y, Lit(cs[k])); Rect(p.X, p.Y, q.X - p.X, 2, A(White, .6f)); Text(ads[k], (p.X + q.X) / 2, (p.Y + q.Y) / 2, (q.Y - p.Y) * .8f, Lit(White), .5f); }
    }
    static void Seg(float xa, float ya, float xb, float yb, float w = .13f)
    {
        var d = Vector2.Normalize(new Vector2(xb - xa, yb - ya)); var n = new Vector2(-d.Y, d.X) * w / 2; Quad(P(xa + n.X, ya + n.Y), P(xb + n.X, yb + n.Y), P(xb - n.X, yb - n.Y), P(xa - n.X, ya - n.Y), Lit(C(250, 255, 245)));
    }
    static void Arc(float x, float y, float r, float a0, float a1) { int n = 40; for (int i = 0; i < n; i++) { float a = a0 + (a1 - a0) * i / n, b = a0 + (a1 - a0) * (i + 1) / n; Seg(x + r * MathF.Cos(a), y + r * MathF.Sin(a), x + r * MathF.Cos(b), y + r * MathF.Sin(b)); } }
    static void Lines()
    {
        const float X = Match.HX, Y = Match.HY, B = Match.Box; void Spot(float x) { var o = P(x, 0); float s = Scale(0); DrawEllipse((int)o.X, (int)o.Y, .2f * s, .1f * s, White); }
        Seg(-X, Y, X, Y); Seg(-X, -Y, X, -Y); Seg(-X, -Y, -X, Y); Seg(X, -Y, X, Y); Seg(0, -Y, 0, Y); Arc(0, 0, 9.15f, 0, MathF.Tau); Spot(0);
        foreach (int d in new[] { -1, 1 })
        {
            Seg(d * X, -20.16f, d * (X - B), -20.16f); Seg(d * X, 20.16f, d * (X - B), 20.16f); Seg(d * (X - B), -20.16f, d * (X - B), 20.16f); Seg(d * X, -9.16f, d * (X - 5.5f), -9.16f); Seg(d * X, 9.16f, d * (X - 5.5f), 9.16f); Seg(d * (X - 5.5f), -9.16f, d * (X - 5.5f), 9.16f);
            float c = d > 0 ? MathF.PI : 0; Spot(d * (X - 11)); Arc(d * (X - 11), 0, 9.15f, c - .926f, c + .926f); foreach (int e in new[] { -1, 1 }) Arc(d * X, e * Y, 1, d > 0 ? (e > 0 ? MathF.PI : MathF.PI / 2) : (e > 0 ? -MathF.PI / 2 : 0), d > 0 ? (e > 0 ? MathF.PI * 1.5f : MathF.PI) : (e > 0 ? 0 : MathF.PI / 2));
        }
    }
    public static void CornerFlags(bool far)
    {
        foreach (int d in new[] { -1, 1 }) { float y = far ? Match.HY : -Match.HY; var a = P(d * Match.HX, y, 0); var b = P(d * Match.HX, y, 1.6f); float s = Scale(y); DrawLineEx(a, b, MathF.Max(2, .07f * s), Lit(C(250, 240, 200))); float w = MathF.Sin(Time * 6) * .08f; Tri(b, b + new Vector2(.65f * s, (.2f + w) * s), b + new Vector2(0, .42f * s), Lit(C(240, 60, 70))); }
    }
    /// <param name="front">the near post and near side netting are drawn after the players</param>
    public static void Goal(int d, bool front, float bulge)
    {
        const float G = Match.GW, h = Match.GH; float x = d * Match.HX, bx = d * (Match.HX + 2.1f + bulge * .5f), tx = d * (Match.HX + 1); var net = A(Lit(White), .42f); if (P(x, 0, 1).X < -300 || P(x, 0, 1).X > W + 300) return;
        void L(Vector3 a, Vector3 b, float w, Color c) => DrawLineEx(P(a), P(b), w, c); float s = Scale(front ? -G : G), pw = MathF.Max(2.5f, .15f * s);
        void Side(float y) { for (int i = 0; i <= 7; i++) { float k = i / 7f; L(new(x + (bx - x) * k, y, 0), new(x + (tx - x) * k, y, h), 1, net); L(new(x, y, h * k), new(bx + (tx - bx) * k, y, h * k), 1, net); } }
        if (!front)
        {
            for (int i = 0; i <= 16; i++) { float y = -G + 2 * G * i / 16; L(new(bx, y, 0), new(tx, y, h), 1, net); L(new(tx, y, h), new(x, y, h), 1, net); }
            for (int i = 0; i <= 7; i++) { float k = i / 7f; float xx = bx + (tx - bx) * k; L(new(xx, -G, h * k), new(xx, G, h * k), 1, net); } for (int i = 1; i < 4; i++) { float xx = x + (tx - x) * i / 4; L(new(xx, -G, h), new(xx, G, h), 1, net); }
            Side(G); Post(G);
        }
        else { Side(-G); Post(-G); var a = P(x, -G, h); var b = P(x, G, h); DrawLineEx(a, b, pw + 3, Ink); DrawLineEx(a, b, pw, Lit(White)); }
        void Post(float y) { var a = P(x, y, 0); var b = P(x, y, h); Capsule(a, b, pw / 2 + 1.5f, pw / 2 + 1.5f, Ink); Capsule(a, b, pw / 2, pw / 2, Lit(White)); }
    }
}
