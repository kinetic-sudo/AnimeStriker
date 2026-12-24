using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;
using static AnimeStriker.Gfx;
namespace AnimeStriker;

enum Sky { Day, Sunset, Night }

/// <summary>The match camera. World3D draws with it, and P() finds the screen position of a point for markers and effects.</summary>
static class Stadium
{
    public static Vector3 Cam = new(0, -30, 13); public static float Tilt = .42f, F = 1300;
    static float cs, sn, shx, shy; public static float CosE => cs; public static float SinE => sn; public static Vector2 ShakeOff => new(shx, shy);
    public static Sky Sky = Sky.Day;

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
}
