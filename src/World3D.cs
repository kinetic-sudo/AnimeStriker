using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Raylib_cs;
using static Raylib_cs.Raylib;
using static AnimeStriker.Gfx;
namespace AnimeStriker;

/// <summary>What each part of a model is made of. Players get their own colour for every slot.</summary>
enum Slot
{
    skin, kit, trim, shorts, sock, arm, hand, boot, sole, hair, brow, white, iris, ink, mouth, band, scarf, ball, balld,
    concrete, step, wall, roof, under, truss, glass, lamp, led, rail, post, flag, pole, seat, shirt, face, fhair, stripe, board, net, COUNT
}

/// <summary>
/// The 3D view. Models come from Blender (assets/models.glb); light, ink outlines, grass and crowd are shaders in assets/shaders.
/// Everything uses the match's own axes: x along the pitch, y away from the camera, z up.
/// </summary>
static unsafe class World3D
{
    public static bool Ready { get; private set; }
    static readonly Dictionary<string, Mesh> meshes = new();
    static Shader chr, stat, crowd, pitch, sky; static Material mChr, mStat, mCrowd, mPitch, mSky; static uint shFbo; static Texture2D shTex, digits, boards;
    const int ShSize = 4096, FanMax = 9000; const float Big = 1.16f;
    static readonly Vector4[] vp = new Vector4[4], lp = new Vector4[4], bones = new Vector4[45], pal = new Vector4[(int)Slot.COUNT];
    static Vector3 sun, sunC, shadeC; static readonly Dictionary<(uint, string), int> locs = new();
    struct Seat { public Vector3 P; public float Yaw, Seed; public int Row; public bool Up; }
    static Seat[] seats;

    // ---------------------------------------------------------------- loading
    public static void Load()
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "assets"), sd = Path.Combine(dir, "shaders"); LoadGlb(Path.Combine(dir, "models.glb"));
        string common = File.ReadAllText(Path.Combine(sd, "common.glsl")); string Src(string f) => "#version 330\n" + common + File.ReadAllText(Path.Combine(sd, f));
        Shader Sh(string v, string f) { var s = LoadShaderFromMemory(Src(v), Src(f)); if (s.Id == Rlgl.GetShaderIdDefault()) throw new Exception($"shader {v}/{f} failed to compile"); return s; }
        chr = Sh("player.vs", "player.fs"); stat = Sh("static.vs", "static.fs"); crowd = Sh("crowd.vs", "static.fs"); pitch = Sh("ground.vs", "pitch.fs"); sky = Sh("sky.vs", "sky.fs");
        crowd.Locs[(int)ShaderLocationIndex.MatrixModel] = GetShaderLocationAttrib(crowd, "instanceTransform");
        // depth-only framebuffer for the sun's shadows
        shFbo = Rlgl.LoadFramebuffer(); Rlgl.EnableFramebuffer(shFbo); uint dt = Rlgl.LoadTextureDepth(ShSize, ShSize, false); Rlgl.FramebufferAttach(shFbo, dt, FramebufferAttachType.Depth, FramebufferAttachTextureType.Texture2D, 0); Rlgl.DisableFramebuffer();
        shTex = new Texture2D { Id = dt, Width = ShSize, Height = ShSize, Mipmaps = 1, Format = PixelFormat.UncompressedGrayscale };
        MakeDigits(); MakeBoards(); MakeGround(); MakeNet(); MakeSeats();
        Material Mt(Shader s, Texture2D t0) { var m = LoadMaterialDefault(); m.Shader = s; m.Maps[0].Texture = t0; m.Maps[1].Texture = shTex; return m; }
        mChr = Mt(chr, digits); mStat = Mt(stat, boards); mCrowd = Mt(crowd, boards); mPitch = Mt(pitch, digits); mSky = Mt(sky, digits);
        Rlgl.SetClipPlanes(.5, 900); Ready = true;
    }

    /// <summary>Reads the Blender export. Each named object becomes one mesh; the material name of each part picks its colour slot.</summary>
    static void LoadGlb(string path)
    {
        var d = File.ReadAllBytes(path); int jl = BitConverter.ToInt32(d, 12), bin = 20 + jl + 8; using var doc = JsonDocument.Parse(d.AsMemory(20, jl)); var j = doc.RootElement;
        var acc = j.GetProperty("accessors"); var views = j.GetProperty("bufferViews"); int Opt(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.GetInt32() : 0;
        float[] F(int id, int comps) { var a = acc[id]; var v = views[a.GetProperty("bufferView").GetInt32()]; int n = a.GetProperty("count").GetInt32(), at = bin + Opt(v, "byteOffset") + Opt(a, "byteOffset"), st = Opt(v, "byteStride"); if (st == 0) st = comps * 4; var o = new float[n * comps]; for (int i = 0; i < n; i++) for (int c = 0; c < comps; c++) o[i * comps + c] = BitConverter.ToSingle(d, at + i * st + c * 4); return o; }
        foreach (var node in j.GetProperty("nodes").EnumerateArray())
        {
            if (!node.TryGetProperty("mesh", out var mi)) continue; var pos = new List<float>(); var nor = new List<float>(); var uv = new List<float>(); var uv2 = new List<float>(); var idx = new List<int>();
            foreach (var pr in j.GetProperty("meshes")[mi.GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                var at = pr.GetProperty("attributes"); int b = pos.Count / 3; var p = F(at.GetProperty("POSITION").GetInt32(), 3); var q = F(at.GetProperty("NORMAL").GetInt32(), 3);
                bool w = at.TryGetProperty("TEXCOORD_0", out var t0); var a0 = w ? F(t0.GetInt32(), 2) : null; var a1 = w ? F(at.GetProperty("TEXCOORD_1").GetInt32(), 2) : null;
                string mat = j.GetProperty("materials")[pr.GetProperty("material").GetInt32()].GetProperty("name").GetString(); if (!Enum.TryParse<Slot>(mat, out var slot)) throw new Exception($"unknown material '{mat}' in models.glb");
                for (int i = 0; i < p.Length / 3; i++) // glTF is y-up; turn it back to z-up. The bone pair and weight travel in the UVs.
                {
                    pos.AddRange(new[] { p[i * 3], -p[i * 3 + 2], p[i * 3 + 1] }); nor.AddRange(new[] { q[i * 3], -q[i * 3 + 2], q[i * 3 + 1] });
                    uv.Add(w ? MathF.Round(a0[i * 2] * 32) : 0); uv.Add(w ? MathF.Round((1 - a0[i * 2 + 1]) * 32) : 0); uv2.Add(w ? a1[i * 2] : 0); uv2.Add((int)slot);
                }
                var ia = acc[pr.GetProperty("indices").GetInt32()]; var iv = views[ia.GetProperty("bufferView").GetInt32()]; int io = bin + Opt(iv, "byteOffset") + Opt(ia, "byteOffset"), ct = ia.GetProperty("componentType").GetInt32();
                for (int i = 0; i < ia.GetProperty("count").GetInt32(); i++) idx.Add(b + (ct == 5123 ? BitConverter.ToUInt16(d, io + i * 2) : ct == 5121 ? d[io + i] : BitConverter.ToInt32(d, io + i * 4)));
            }
            meshes[node.GetProperty("name").GetString()] = Build(pos, nor, uv, uv2, idx);
        }
    }
    static Mesh Build(List<float> p, List<float> n, List<float> uv, List<float> uv2, List<int> ix)
    {
        int vc = p.Count / 3; if (vc > 65535) throw new Exception("mesh too large for 16-bit indices"); var m = new Mesh(vc, ix.Count / 3); m.AllocVertices(); m.AllocNormals(); m.AllocTexCoords(); m.AllocTexCoords2(); m.AllocIndices();
        for (int i = 0; i < p.Count; i++) { m.Vertices[i] = p[i]; m.Normals[i] = n[i]; } for (int i = 0; i < uv.Count; i++) { m.TexCoords[i] = uv[i]; m.TexCoords2[i] = uv2[i]; } for (int i = 0; i < ix.Count; i++) m.Indices[i] = (ushort)ix[i];
        UploadMesh(ref m, false); return m;
    }
    static void QuadTo(List<float> p, List<float> n, List<float> uv, List<float> uv2, List<int> ix, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 u, Slot s)
    {
        int o = p.Count / 3; var nn = Vector3.Normalize(Vector3.Cross(b - a, c - a)); foreach (var v in new[] { a, b, c, d }) { p.AddRange(new[] { v.X, v.Y, v.Z }); n.AddRange(new[] { nn.X, nn.Y, nn.Z }); uv2.Add(0); uv2.Add((int)s); }
        uv.AddRange(new[] { u.X, u.Y, u.Z, u.Y, u.Z, u.W, u.X, u.W }); ix.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
    }
    static void MakeGround()
    {
        var (p, n, uv, uv2, ix) = (new List<float>(), new List<float>(), new List<float>(), new List<float>(), new List<int>()); QuadTo(p, n, uv, uv2, ix, new(-75, -90, 0), new(75, -90, 0), new(75, 46, 0), new(-75, 46, 0), default, Slot.concrete); meshes["GROUND"] = Build(p, n, uv, uv2, ix);
        // a big box round the camera for the sky
        (p, n, uv, uv2, ix) = (new(), new(), new(), new(), new()); foreach (var (x, y) in new[] { (0f, 1f), (1f, 0f), (0f, -1f), (-1f, 0f) }) { var f = new Vector3(x, y, 0); var r = new Vector3(y, -x, 0); QuadTo(p, n, uv, uv2, ix, f - r - Vector3.UnitZ, f + r - Vector3.UnitZ, f + r + Vector3.UnitZ, f - r + Vector3.UnitZ, default, Slot.concrete); }
        QuadTo(p, n, uv, uv2, ix, new(-1, -1, 1), new(1, -1, 1), new(1, 1, 1), new(-1, 1, 1), default, Slot.concrete); meshes["SKY"] = Build(p, n, uv, uv2, ix);
        // advertising boards behind the far touchline and both goal lines
        (p, n, uv, uv2, ix) = (new(), new(), new(), new(), new()); int k = 0; void Board(Vector3 a, Vector3 b) { float v = k++ % 6 / 6f; var h = new Vector3(0, 0, .95f); QuadTo(p, n, uv, uv2, ix, a, b, b + h, a + h, new(0, v + 1 / 6f, 1, v), Slot.board); }
        for (int i = 0; i < 14; i++) Board(new(-52.5f + i * 7.5f, 34.3f, .05f), new(-45.1f + i * 7.5f, 34.3f, .05f));
        foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 8; i++) { float y = -31 + i * 8; var a = new Vector3(s * 54.6f, y, .05f); var b = new Vector3(s * 54.6f, y + 7.9f, .05f); if (s < 0) Board(a, b); else Board(b, a); }
        meshes["BOARDS"] = Build(p, n, uv, uv2, ix);
    }
    static void MakeNet()
    {
        var (p, n, uv, uv2, ix) = (new List<float>(), new List<float>(), new List<float>(), new List<float>(), new List<int>()); const float G = Match.GW, h = Match.GH; // finely divided, so that the ball can push it
        void Sheet(Func<float, float, Vector3> f, float lu, float lv, int nu, int nv) { for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++) { float a = i / (float)nu, b = (i + 1f) / nu, c = j / (float)nv, d = (j + 1f) / nv; QuadTo(p, n, uv, uv2, ix, f(a, c), f(b, c), f(b, d), f(a, d), new(a * lu, c * lv, b * lu, d * lv), Slot.net); } }
        Sheet((u, v) => new(2.1f - 1.1f * v, -G + 2 * G * u, h * v), 2 * G, 2.68f, 28, 10); Sheet((u, v) => new(1f * v, -G + 2 * G * u, h + .02f), 2 * G, 1, 28, 4);
        foreach (int s in new[] { -1, 1 }) Sheet((u, v) => new((2.1f - 1.1f * v) * u, s * G, h * v), 1.7f, h, 6, 8); meshes["NET"] = Build(p, n, uv, uv2, ix);
    }
    static void Print(ref Image im, string s, Vector2 at, float size, Color c) { var b = System.Text.Encoding.UTF8.GetBytes(s + "\0"); fixed (Image* i = &im) fixed (byte* t = b) ImageDrawTextEx(i, Gfx.Font, (sbyte*)t, at, size, 0, c); }
    static void MakeDigits()
    {
        var im = GenImageColor(1280, 160, C(0, 0, 0, 255)); for (int i = 0; i < 10; i++) { var m = MeasureTextEx(Gfx.Font, i.ToString(), 150, 0); Print(ref im, i.ToString(), new(i * 128 + 64 - m.X / 2, 80 - m.Y / 2), 150, White); }
        digits = LoadTextureFromImage(im); UnloadImage(im); GenTextureMipmaps(ref digits); SetTextureFilter(digits, TextureFilter.Trilinear);
    }
    static void MakeBoards()
    {
        string[] ads = { "KAZE COLA", "RAMEN BOLT", "MOON BOOTS", "NEKO MART", "HYPER TEA", "STAR RAIL TOYS" }; Color[] cs = { C(230, 50, 70), C(30, 60, 150), C(250, 180, 30), C(20, 150, 130), C(120, 60, 180), C(240, 110, 40) };
        var im = GenImageColor(1024, 768, Ink); for (int i = 0; i < 6; i++) { ImageDrawRectangle(ref im, 0, i * 128, 1024, 128, cs[i]); ImageDrawRectangle(ref im, 0, i * 128 + 104, 1024, 10, Mix(cs[i], White, .55f)); float sz = 92; var m = MeasureTextEx(Gfx.Font, ads[i], sz, 0); Print(ref im, ads[i], new(512 - m.X / 2, i * 128 + 54 - m.Y / 2), sz, White); }
        boards = LoadTextureFromImage(im); UnloadImage(im); GenTextureMipmaps(ref boards); SetTextureFilter(boards, TextureFilter.Anisotropic8X);
    }
    /// <summary>One seat per supporter, following the same U-shaped bowl that was modelled in Blender.</summary>
    static void MakeSeats()
    {
        const float X0 = 58, Y0 = 37.5f, RC = 10, YN = -46; var l = new List<Seat>(); var r = new Random(5);
        for (int row = 0; row < 32; row++)
        {
            bool top = row >= 18; int q = top ? row - 18 : row; float d = (top ? 14.7f : 0) + .85f * q + .45f, z = top ? 13.08f + .62f * q : 1.3f + .46f * q; float s1 = Y0 - RC - YN, arc = (RC + d) * MathF.PI / 2, s2 = 2 * (X0 - RC), len = 2 * s1 + 2 * arc + s2;
            for (float s = .4f; s < len; s += .74f)
            {
                if (r.NextDouble() < .07) continue; float t = s; Vector2 p, n;
                if (t < s1) { n = new(1, 0); p = new(X0 + d, YN + t); } else if ((t -= s1) < arc) { float a = t / (RC + d); n = new(MathF.Cos(a), MathF.Sin(a)); p = new Vector2(X0 - RC, Y0 - RC) + n * (RC + d); } else if ((t -= arc) < s2) { n = new(0, 1); p = new(X0 - RC - t, Y0 + d); }
                else if ((t -= s2) < arc) { float a = MathF.PI / 2 + t / (RC + d); n = new(MathF.Cos(a), MathF.Sin(a)); p = new Vector2(RC - X0, Y0 - RC) + n * (RC + d); } else { t -= arc; n = new(-1, 0); p = new(-X0 - d, Y0 - RC - t); }
                l.Add(new Seat { P = new(p.X, p.Y, z), Yaw = MathF.Atan2(n.Y, n.X) - MathF.PI / 2, Seed = (float)r.NextDouble() * 100, Row = row, Up = r.NextDouble() < .35 });
            }
        }
        seats = l.ToArray();
    }

    // ---------------------------------------------------------------- uniforms
    static int L(Shader s, string n) { if (!locs.TryGetValue((s.Id, n), out int v)) locs[(s.Id, n)] = v = GetShaderLocation(s, n); return v; }
    static void U(Shader s, string n, float v) { int l = L(s, n); if (l >= 0) SetShaderValue(s, l, v, ShaderUniformDataType.Float); }
    static void U(Shader s, string n, Vector3 v) { int l = L(s, n); if (l >= 0) SetShaderValue(s, l, v, ShaderUniformDataType.Vec3); }
    static void U(Shader s, string n, Vector4 v) { int l = L(s, n); if (l >= 0) SetShaderValue(s, l, v, ShaderUniformDataType.Vec4); }
    static void U(Shader s, string n, Vector4[] v, int c) { int l = L(s, n); if (l >= 0) fixed (Vector4* p = v) SetShaderValueV(s, l, p, ShaderUniformDataType.Vec4, c); }
    static Vector3 V3(Color c) => new(c.R / 255f, c.G / 255f, c.B / 255f); static Vector4 V4(Color c, float a = 1) => new(V3(c), a);
    static void Pal(Slot s, Color c) => pal[(int)s] = V4(c);

    static void Frame(Vector2 focus, Match m, float cheer)
    {
        var (dir, sc, sh) = Stadium.Sky switch { Sky.Day => (new Vector3(-.42f, -.48f, 1), new Vector3(1.06f, 1.03f, .97f), new Vector3(.60f, .64f, .86f)), Sky.Sunset => (new Vector3(.95f, -.42f, .72f), new Vector3(1.10f, .90f, .74f), new Vector3(.62f, .48f, .72f)), _ => (new Vector3(-.35f, -.35f, 1), new Vector3(.93f, .97f, 1.08f), new Vector3(.38f, .42f, .74f)) };
        sun = Vector3.Normalize(dir); sunC = sc; shadeC = sh; const float n = .5f, f = 900;
        // the same projection as Stadium.P, written as four rows, so that 2D markers and effects still land in the right place
        float cs = Stadium.CosE, sn = Stadium.SinE, F = Stadium.F; var c = Stadium.Cam; var sk = Stadium.ShakeOff; var dep = new Vector4(0, cs, -sn, -c.Y * cs + c.Z * sn); var ud = new Vector4(0, sn, cs, -c.Y * sn - c.Z * cs);
        vp[0] = new Vector4(1, 0, 0, -c.X) * (2 * F / W) + dep * (2 * sk.X / W); vp[1] = ud * (2 * F / H) - dep * (2 * sk.Y / H); vp[2] = dep * ((f + n) / (f - n)); vp[2].W -= 2 * f * n / (f - n); vp[3] = dep;
        // sun camera: a square of the pitch round the action
        const float half = 38; var right = Vector3.Normalize(Vector3.Cross(sun, Vector3.UnitY)); var up = Vector3.Cross(right, sun); var o = new Vector3(focus, 0); float tx = 2 * half / ShSize, ox = MathF.Round(Vector3.Dot(o, right) / tx) * tx, oy = MathF.Round(Vector3.Dot(o, up) / tx) * tx, oz = Vector3.Dot(o, sun);
        lp[0] = new(right / half, -ox / half); lp[1] = new(up / half, -oy / half); lp[2] = new(-sun / 60, oz / 60); lp[3] = new(0, 0, 0, 1);
        foreach (var s in new[] { chr, stat, crowd, pitch, sky }) { U(s, "uVP", vp, 4); U(s, "uLP", lp, 4); U(s, "uSun", sun); U(s, "uSunC", sunC); U(s, "uShade", shadeC); U(s, "uCam", c); U(s, "uTime", Time); U(s, "uSky", (float)Stadium.Sky); }
        U(chr, "uInk", 1.15f);
        for (int i = (int)Slot.concrete; i < pal.Length; i++) pal[i] = Vector4.One;
        var a = m.Teams[0]; var b = m.Teams[1]; Pal(Slot.concrete, C(150, 158, 182)); Pal(Slot.step, C(74, 84, 128)); Pal(Slot.wall, C(46, 52, 92)); Pal(Slot.roof, C(236, 240, 250)); Pal(Slot.under, C(150, 164, 200)); Pal(Slot.truss, C(206, 214, 234)); Pal(Slot.glass, C(86, 140, 196)); Pal(Slot.lamp, C(255, 250, 224)); Pal(Slot.led, C(20, 20, 44)); Pal(Slot.rail, C(196, 202, 220)); Pal(Slot.flag, C(240, 48, 62)); Pal(Slot.pole, C(255, 236, 120)); Pal(Slot.seat, C(36, 46, 90)); Pal(Slot.face, C(255, 206, 176)); Pal(Slot.fhair, C(56, 42, 58)); Pal(Slot.stripe, a.Kit); Pal(Slot.net, White); Pal(Slot.board, White);
        foreach (var s in new[] { stat, crowd }) { U(s, "uPal", pal, pal.Length); U(s, "uKitA", V4(a.Kit)); U(s, "uKitB", V4(b.Kit)); U(s, "uGlowA", V4(a.Glow)); U(s, "uGlowB", V4(b.Glow)); U(s, "uCheer", cheer); }
    }

    // ---------------------------------------------------------------- drawing
    static readonly Matrix4x4 I = Matrix4x4.Identity;
    static void Static(string name, Vector3 at = default, float yaw = 0, bool shadow = false) { U(stat, "uAt", new Vector4(at, yaw)); U(stat, "uPass", shadow ? 2f : 0f); DrawMesh(meshes[name], mStat, I); }
    /// <param name="pass">0 colour, 1 ink outline, 2 shadow depth</param>
    static void Player(in Pose s, PlayerDef d, TeamDef t, bool gk, float glow, bool colour, int mood = -1)
    {
        Rig.Bones(s, bones, Big); U(chr, "uBone", bones, 45); var hair = meshes["HAIR_" + d.Hair]; string g = d.Gear == Gear.Scarf ? "GEAR_Scarf" : d.Gear == Gear.Patch ? "GEAR_Patch" : null;
        void All() { DrawMesh(meshes["BODY"], mChr, I); DrawMesh(hair, mChr, I); if (g != null) DrawMesh(meshes[g], mChr, I); if (d.Band) DrawMesh(meshes["GEAR_Band"], mChr, I); }
        if (!colour) { U(chr, "uPass", 2f); All(); return; }
        var kit = gk ? t.GkKit : t.Kit; Pal(Slot.skin, d.Skin); Pal(Slot.kit, kit); Pal(Slot.trim, gk ? Mix(kit, Ink, .75f) : t.Trim); Pal(Slot.shorts, gk ? Mix(kit, Ink, .55f) : t.Shorts); Pal(Slot.sock, gk ? kit : t.Sock); Pal(Slot.arm, gk ? kit : d.Skin); Pal(Slot.hand, gk ? C(246, 248, 252) : d.Skin);
        Pal(Slot.boot, d.Number % 3 == 0 ? C(255, 84, 52) : d.Number % 3 == 1 ? C(40, 38, 60) : C(238, 245, 80)); Pal(Slot.sole, C(236, 238, 244)); Pal(Slot.hair, d.HairCol); Pal(Slot.brow, Mix(d.HairCol, Ink, .45f)); Pal(Slot.white, White); Pal(Slot.iris, d.Eye); Pal(Slot.ink, Ink); Pal(Slot.mouth, C(150, 52, 58)); Pal(Slot.band, d.Gear == Gear.Patch ? C(34, 52, 110) : C(236, 56, 58)); Pal(Slot.scarf, t.Glow);
        U(chr, "uPal", pal, 19); U(chr, "uNum", new Vector4(d.Number >= 10 ? d.Number / 10 : -1, d.Number % 10, (int)t.El, gk ? 1 : 0)); U(chr, "uGlow", new Vector4(V3(t.Glow), glow));
        U(chr, "uMood", (float)(mood >= 0 ? mood : s.Act switch { Act.Cheer => 2, Act.Kick or Act.Slide or Act.Header or Act.Dive => 1, Act.Sad => 3, _ => 0 }));
        U(chr, "uPass", 0f); All(); Rlgl.SetCullFace(0); U(chr, "uPass", 1f); All(); Rlgl.SetCullFace(1);
    }
    static void Ball(Vector3 b, bool colour, int spec, Color glow)
    {
        const float r = .16f; var q = spin; void Row(int i, float x, float y, float z, float w) => bones[i] = new(x * r, y * r, z * r, w); Row(0, q.M11, q.M21, q.M31, b.X); Row(1, q.M12, q.M22, q.M32, b.Y); Row(2, q.M13, q.M23, q.M33, b.Z + r - Match.R); U(chr, "uBone", bones, 3);
        if (!colour) { U(chr, "uPass", 2f); DrawMesh(meshes["BALL"], mChr, I); return; }
        Pal(Slot.ball, C(252, 252, 255)); Pal(Slot.balld, C(34, 32, 54)); U(chr, "uPal", pal, 19); U(chr, "uGlow", new Vector4(V3(glow), spec >= 0 ? 1 : 0)); U(chr, "uPass", 0f); DrawMesh(meshes["BALL"], mChr, I); Rlgl.SetCullFace(0); U(chr, "uPass", 1f); DrawMesh(meshes["BALL"], mChr, I); Rlgl.SetCullFace(1);
    }
    static Matrix4x4 spin = Matrix4x4.Identity; static Vector3 lastBall;

    /// <summary>Draws the whole scene. Call inside the normal 2D frame; menus and HUD are painted on top afterwards.</summary>
    public static void Draw(Match m, ReadOnlySpan<Pose> ps, Vector3 ball, int spec, float cheer, float bulge, int bulgeSide, Player mark, Player recv, Func<Player, float> glow)
    {
        var mv = ball - lastBall; lastBall = ball; float ml = mv.Length(); if (ml is > .0005f and < 3) { var ax = Vector3.Cross(Vector3.UnitZ, mv); if (ax.LengthSquared() > 1e-8f) spin *= Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(ax), MathF.Min(ml / .16f, .9f)); }
        // where the middle of the screen meets the grass
        float ta = MathF.Max(.16f, Stadium.Tilt); var focus = new Vector2(Stadium.Cam.X, Math.Clamp(Stadium.Cam.Y + MathF.Min(Stadium.Cam.Z / MathF.Tan(ta), 50), -28, 28)); Frame(focus, m, cheer);
        Rlgl.DrawRenderBatchActive(); int fw = GetRenderWidth(), fh = GetRenderHeight(); Rlgl.EnableDepthTest(); Rlgl.EnableDepthMask();
        // 1. depth as the sun sees it
        Rlgl.ActiveTextureSlot(1); Rlgl.DisableTexture(); Rlgl.ActiveTextureSlot(0); mChr.Maps[1].Texture = digits; mStat.Maps[1].Texture = digits;
        Rlgl.EnableFramebuffer(shFbo); Rlgl.Viewport(0, 0, ShSize, ShSize); Rlgl.ClearScreenBuffers(); for (int i = 0; i < ps.Length; i++) Player(ps[i], m.All[i].Def, m.All[i].Team, m.All[i].Gk, 0, false); Ball(ball, false, -1, White);
        Rlgl.DisableBackfaceCulling(); foreach (int s in new[] { -1, 1 }) { Static("GOAL", new(s * Match.HX, 0, 0), s < 0 ? MathF.PI : 0, true); foreach (int t in new[] { -1, 1 }) Static("FLAG", new(s * Match.HX, t * Match.HY, 0), 0, true); } Static("DUGOUT", default, 0, true);
        Rlgl.DisableFramebuffer(); Rlgl.Viewport(0, 0, fw, fh); mChr.Maps[1].Texture = shTex; mStat.Maps[1].Texture = shTex;
        // 2. colour, nearest things first so that hidden grass and crowd are never shaded
        Rlgl.EnableBackfaceCulling(); for (int i = 0; i < ps.Length; i++) { var p = m.All[i]; if (OnScreen(ps[i].Pos)) Player(ps[i], p.Def, p.Team, p.Gk, glow(p), true); } Ball(ball, true, spec, m.Teams[m.LastSide].Glow); Rlgl.DisableBackfaceCulling();
        foreach (int s in new[] { -1, 1 }) { Static("GOAL", new(s * Match.HX, 0, 0), s < 0 ? MathF.PI : 0); foreach (int t in new[] { -1, 1 }) Static("FLAG", new(s * Match.HX, t * Match.HY, 0)); }
        Vector4 Mk(Player p, float r) => p == null ? new(0, 0, 0, 0) : new(p.Pos, r, 1); U(pitch, "uMarkA", Mk(mark, .85f)); U(pitch, "uMarkB", Mk(recv, .7f)); Static("BOARDS"); Static("DUGOUT"); DrawMesh(meshes["GROUND"], mPitch, I);
        Rlgl.EnableBackfaceCulling(); Crowd(cheer); Rlgl.DisableBackfaceCulling(); Static("STADIUM"); Rlgl.DisableDepthMask(); DrawMesh(meshes["SKY"], mSky, I); Rlgl.EnableDepthMask();
        Rlgl.DisableBackfaceCulling(); Rlgl.DisableDepthMask(); foreach (int s in new[] { -1, 1 }) { U(stat, "uBulge", new Vector4(ball, s == bulgeSide ? bulge : 0)); Static("NET", new(s * Match.HX, 0, 0), s < 0 ? MathF.PI : 0); }
        Rlgl.EnableDepthMask(); Rlgl.EnableBackfaceCulling(); Rlgl.DisableDepthTest();
    }
    /// <summary>A head-and-shoulders close-up painted straight onto the 2D screen.</summary>
    /// <param name="s">half the face width in pixels</param><param name="mood">0 calm, 1 fierce, 2 shouting with joy</param>
    public static void Bust(PlayerDef d, TeamDef t, Vector2 c, float s, int mood, bool gk, bool flip, float burn)
    {
        var pose = new Pose { Face = -MathF.PI / 2 + (flip ? -.42f : .42f), Mix = 1, Tilt = new(0, mood == 1 ? -.05f : 0) }; Rig.Bones(pose, bones, Big); var h = Rig.Head; float k = s / .172f;
        vp[0] = new(2 * k / W, 0, 0, (c.X - h.X * k) * 2 / W - 1); vp[1] = new(0, 0, 2 * k / H, 1 - (c.Y + (h.Z - .03f) * k) * 2 / H); vp[2] = new(0, .004f, 0, -.985f); vp[3] = new(0, 0, 0, 1); for (int i = 0; i < 4; i++) lp[i] = new(0, 0, 0, 5);
        U(chr, "uVP", vp, 4); U(chr, "uLP", lp, 4); U(chr, "uSun", Vector3.Normalize(new Vector3(flip ? .75f : -.75f, -.75f, .62f))); U(chr, "uSunC", new Vector3(1.05f, 1.03f, 1)); U(chr, "uShade", new Vector3(.66f, .62f, .86f)); U(chr, "uCam", new Vector3(0, -40, h.Z)); U(chr, "uSky", 0f); U(chr, "uTime", Time); U(chr, "uInk", 2.6f);
        Rlgl.DrawRenderBatchActive(); Rlgl.EnableDepthTest(); Rlgl.EnableDepthMask(); Player(pose, d, t, gk, burn * (.55f + .25f * MathF.Sin(Time * 14)), true, mood); Rlgl.DisableDepthTest();
    }
    static bool OnScreen(Vector2 p) { if (Stadium.Depth(p.Y, 1) < 1) return false; var q = Stadium.P(p.X, p.Y, 1); float s = Stadium.Scale(p.Y) * 2.5f; return q.X > -s && q.X < W + s && q.Y > -s && q.Y < H + s; }
    /// <summary>Supporters are drawn as instances, in four groups: near or far, arms down or up. Far ones use a simpler model.</summary>
    static void Crowd(float cheer)
    {
        Array.Clear(count); foreach (ref var s in seats.AsSpan())
        {
            float d = Stadium.Depth(s.P.Y, s.P.Z); if (d < 2) continue; var q = Stadium.P(s.P); float k = Stadium.F / d * 1.6f; if (q.X < -k || q.X > W + k || q.Y < -k || q.Y > H + k * 1.5f) continue; int g = (k < 52 ? 2 : 0) + (s.Up ? 1 : 0); if (count[g] >= FanMax) continue;
            ref var t = ref inst[g][count[g]++]; t = default; t.M11 = s.P.X; t.M21 = s.P.Y; t.M31 = s.P.Z; t.M41 = s.Yaw; t.M12 = s.Seed; t.M22 = s.Row; t.M32 = s.Up ? 1 : 0;
        }
        for (int g = 0; g < 4; g++) if (count[g] > 0) fixed (Matrix4x4* p = inst[g]) DrawMeshInstanced(meshes[fans[g]], mCrowd, p, count[g]);
    }
    static readonly string[] fans = { "FAN", "FANUP", "FANLO", "FANLOUP" }; static readonly int[] count = new int[4]; static readonly Matrix4x4[][] inst = { new Matrix4x4[FanMax], new Matrix4x4[FanMax], new Matrix4x4[FanMax], new Matrix4x4[FanMax] };
}
