using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Raylib_cs;
using static Raylib_cs.Raylib;
using static AnimeStriker.Gfx;
namespace AnimeStriker;

/// <summary>What each part of the stadium is made of. The numbers are used by assets/shaders/scene.fs.</summary>
enum Slot
{
    skin, kit, trim, shorts, sock, arm, hand, boot, sole, hair, brow, white, iris, ink, mouth, band, scarf, ball, balld,
    concrete, step, wall, roof, under, truss, glass, lamp, led, rail, post, flag, pole, seat, shirt, face, fhair, stripe, board, net, COUNT
}

/// <summary>
/// The 3D view. People come from assets/actors.bin, the stadium from assets/models.glb; materials, light and lens are shaders in assets/shaders.
/// Everything uses the match's own axes: x along the pitch, y away from the camera, z up. Light is computed in linear, high-range colour and
/// only turned into screen colours by the last step (lens.fs), the way a camera would.
/// </summary>
static unsafe class World3D
{
    struct Mesh { public uint Vao; public int Count; }
    static readonly Dictionary<string, Mesh> meshes = new(); static readonly Dictionary<string, uint> tex = new(); static readonly Dictionary<(uint, string), int> locs = new();
    static uint actor, actorD, scene, crowd, pitch, blade, sky, ao, blur, lens, fieldTex, shFbo, shTex, textTex, seatBuf, seatVao, empty; static string assets;
    const int ShSize = 4096; static readonly Vector4[] vp = new Vector4[4], lp = new Vector4[4], bones = new Vector4[63], pal = new Vector4[39];
    struct Seat { public Vector3 P; public float Yaw, Seed; public int Row; public bool Up; }
    static Seat[] seats; static Vector3 cam, sunD, sunC, hazeC; static float px, shSoft = 1.2f / ShSize;
    static Target view, half, half2, bust, crowdPic; static readonly Target[] glow = new Target[5];
    /// <summary>How sharp the 3D picture is compared with the window: 1 = every pixel. Lower is faster.</summary>
    public static float Sharp = .75f; static int slow, seen;
    /// <summary>If most of the last 90 frames missed 60 a second, the 3D picture is drawn a little smaller. Menus and text stay sharp.</summary>
    static void Pace() { if (GetFrameTime() > .0177f) slow++; if (++seen < 90) return; if (slow > 55 && Sharp > .5f) Sharp = MathF.Max(.5f, Sharp - .07f); slow = seen = 0; }

    // ---------------------------------------------------------------- loading
    public static void Load()
    {
        assets = Path.Combine(AppContext.BaseDirectory, "assets"); string sd = Path.Combine(assets, "shaders"); GL.Init(); string R(string f) => File.ReadAllText(Path.Combine(sd, f)); string common = R("common.glsl"), light = R("light.glsl");
        uint Sh(string v, string f, bool lit = true) { var s = LoadShaderFromMemory("#version 330\n" + common + R(v), "#version 330\n" + common + (lit ? light : "") + R(f)); if (s.Id == Rlgl.GetShaderIdDefault()) throw new Exception($"shader {v}/{f} failed to compile"); return s.Id; }
        actor = Sh("actor.vs", "actor.fs"); actorD = Sh("actor.vs", "depth.fs", false); scene = Sh("scene.vs", "scene.fs"); crowd = Sh("crowd.vs", "crowd.fs"); pitch = Sh("ground.vs", "pitch.fs"); blade = Sh("blade.vs", "blade.fs"); sky = Sh("sky.vs", "sky.fs"); ao = Sh("full.vs", "ao.fs", false); blur = Sh("full.vs", "blur.fs", false); lens = Sh("full.vs", "lens.fs", false);
        shTex = GL.Gen(GL.GenTextures); GL.BindTexture(GL.TEX2D, shTex); GL.TexImage2D(GL.TEX2D, 0, (int)GL.DEPTH32F, ShSize, ShSize, 0, GL.DEPTHC, GL.FLOAT, null); foreach (var (k, v) in new[] { (0x2801u, GL.LINEAR), (0x2800u, GL.LINEAR), (0x2802u, GL.CLAMP), (0x2803u, GL.CLAMP), (0x884Cu, 0x884Eu), (0x884Du, GL.LEQUAL) }) GL.TexParameteri(GL.TEX2D, k, (int)v);
        shFbo = GL.Gen(GL.GenFramebuffers); GL.BindFramebuffer(GL.FBO, shFbo); GL.FramebufferTexture2D(GL.FBO, GL.DEPTHA, GL.TEX2D, shTex, 0); GL.DrawBuffer(0); GL.ReadBuffer(0); GL.BindFramebuffer(GL.FBO, 0); empty = GL.Gen(GL.GenVertexArrays);
        LoadActors(Path.Combine(assets, "actors.bin")); Rig.Load(Path.Combine(assets, "motion.bin")); LoadGlb(Path.Combine(assets, "models.glb")); MakeGround(); MakeNet(); MakeSeats(); MakeBall(); MakeText(); GL.BindVertexArray(0); MakeField(Sh("full.vs", "field.fs", false));
        foreach (var f in Directory.GetFiles(Path.Combine(assets, "tex"))) Tex(Path.GetFileName(f)); // all pictures now, so nothing loads in the middle of a match
    }

    // one vertex: position 3f, normal + scalp 4 bytes, uv 2f, joy morph 3 shorts + slot, effort morph 3 shorts, four bones, four weights
    const int VSize = 48;
    static Mesh Upload(ReadOnlySpan<byte> v, ReadOnlySpan<byte> ix)
    {
        uint vao = GL.Gen(GL.GenVertexArrays), vb = GL.Gen(GL.GenBuffers), ib = GL.Gen(GL.GenBuffers); GL.BindVertexArray(vao); GL.BindBuffer(GL.ARRAY, vb); fixed (byte* p = v) GL.BufferData(GL.ARRAY, v.Length, p, GL.STATIC); GL.BindBuffer(GL.ELEMENT, ib); fixed (byte* p = ix) GL.BufferData(GL.ELEMENT, ix.Length, p, GL.STATIC);
        void A(uint i, int n, uint t, bool norm, int off) { GL.EnableVertexAttribArray(i); GL.VertexAttribPointer(i, n, t, (byte)(norm ? 1 : 0), VSize, (void*)off); }
        A(0, 3, GL.FLOAT, false, 0); A(1, 4, GL.BYTE, true, 12); A(2, 2, GL.FLOAT, false, 16); A(3, 4, GL.SHORT, true, 24); A(4, 4, GL.SHORT, true, 32); GL.EnableVertexAttribArray(5); GL.VertexAttribIPointer(5, 4, GL.UBYTE, VSize, (void*)40); A(6, 4, GL.UBYTE, true, 44); GL.BindVertexArray(0); return new Mesh { Vao = vao, Count = ix.Length / 4 };
    }
    static void LoadActors(string file)
    {
        var d = File.ReadAllBytes(file); int hl = BitConverter.ToInt32(d, 4), b = 8 + hl; using var doc = JsonDocument.Parse(d.AsMemory(8, hl)); var r = doc.RootElement; int I(JsonElement e, string k) => e.GetProperty(k).GetInt32();
        foreach (var e in r.GetProperty("meshes").EnumerateObject()) meshes[e.Name] = Upload(d.AsSpan(b + I(e.Value, "v"), I(e.Value, "vc") * VSize), d.AsSpan(b + I(e.Value, "i"), I(e.Value, "ic") * 4));
        var j = r.GetProperty("joints"); Rig.SetRest(n => { var a = j.GetProperty(n); return new(a[0].GetSingle(), a[1].GetSingle(), a[2].GetSingle()); }); foreach (var h in r.GetProperty("heads").EnumerateArray()) Look.Skins[h[0].GetString()] = h[1].GetString();
    }
    /// <summary>Reads the stadium, goals and flags exported from Blender. Each named object becomes one mesh; the material name picks its slot.</summary>
    static void LoadGlb(string path)
    {
        var d = File.ReadAllBytes(path); int jl = BitConverter.ToInt32(d, 12), bin = 20 + jl + 8; using var doc = JsonDocument.Parse(d.AsMemory(20, jl)); var j = doc.RootElement;
        var acc = j.GetProperty("accessors"); var views = j.GetProperty("bufferViews"); int Opt(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.GetInt32() : 0;
        float[] F(int id, int comps) { var a = acc[id]; var v = views[a.GetProperty("bufferView").GetInt32()]; int n = a.GetProperty("count").GetInt32(), at = bin + Opt(v, "byteOffset") + Opt(a, "byteOffset"), st = Opt(v, "byteStride"); if (st == 0) st = comps * 4; var o = new float[n * comps]; for (int i = 0; i < n; i++) for (int c = 0; c < comps; c++) o[i * comps + c] = BitConverter.ToSingle(d, at + i * st + c * 4); return o; }
        foreach (var node in j.GetProperty("nodes").EnumerateArray())
        {
            string name = node.GetProperty("name").GetString(); if (name is not ("STADIUM" or "GOAL" or "FLAG" or "DUGOUT")) continue; var pos = new List<float>(); var nor = new List<float>(); var uv = new List<float>(); var uv2 = new List<float>(); var idx = new List<int>();
            foreach (var pr in j.GetProperty("meshes")[node.GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                var at = pr.GetProperty("attributes"); int b = pos.Count / 3; var p = F(at.GetProperty("POSITION").GetInt32(), 3); var q = F(at.GetProperty("NORMAL").GetInt32(), 3); string mat = j.GetProperty("materials")[pr.GetProperty("material").GetInt32()].GetProperty("name").GetString(); if (!Enum.TryParse<Slot>(mat, out var slot)) throw new Exception($"unknown material '{mat}' in models.glb");
                for (int i = 0; i < p.Length / 3; i++) { pos.AddRange(new[] { p[i * 3], -p[i * 3 + 2], p[i * 3 + 1] }); nor.AddRange(new[] { q[i * 3], -q[i * 3 + 2], q[i * 3 + 1] }); uv.Add(0); uv.Add(0); uv2.Add(0); uv2.Add((int)slot); } // glTF is y-up; turn it back to z-up
                var ia = acc[pr.GetProperty("indices").GetInt32()]; var iv = views[ia.GetProperty("bufferView").GetInt32()]; int io = bin + Opt(iv, "byteOffset") + Opt(ia, "byteOffset"), ct = ia.GetProperty("componentType").GetInt32();
                for (int i = 0; i < ia.GetProperty("count").GetInt32(); i++) idx.Add(b + (ct == 5123 ? BitConverter.ToUInt16(d, io + i * 2) : ct == 5121 ? d[io + i] : BitConverter.ToInt32(d, io + i * 4)));
            }
            meshes[name] = Build(pos, nor, uv, uv2, idx);
        }
    }
    static Mesh Build(List<float> p, List<float> n, List<float> uv, List<float> uv2, List<int> ix)
    {
        int c = p.Count / 3; var b = new byte[c * VSize]; var ib = new byte[ix.Count * 4]; Buffer.BlockCopy(ix.ToArray(), 0, ib, 0, ib.Length);
        for (int i = 0; i < c; i++) { var v = b.AsSpan(i * VSize, VSize); for (int k = 0; k < 3; k++) { BitConverter.TryWriteBytes(v[(k * 4)..], p[i * 3 + k]); v[12 + k] = (byte)(sbyte)MathF.Round(Math.Clamp(n[i * 3 + k], -1, 1) * 127); } BitConverter.TryWriteBytes(v[16..], uv[i * 2]); BitConverter.TryWriteBytes(v[20..], uv[i * 2 + 1]); BitConverter.TryWriteBytes(v[30..], (short)uv2[i * 2 + 1]); v[44] = 255; }
        return Upload(b, ib);
    }
    static void QuadTo(List<float> p, List<float> n, List<float> uv, List<float> uv2, List<int> ix, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 u, Slot s)
    {
        int o = p.Count / 3; var nn = Vector3.Normalize(Vector3.Cross(b - a, c - a)); foreach (var v in new[] { a, b, c, d }) { p.AddRange(new[] { v.X, v.Y, v.Z }); n.AddRange(new[] { nn.X, nn.Y, nn.Z }); uv2.Add(0); uv2.Add((int)s); }
        uv.AddRange(new[] { u.X, u.Y, u.Z, u.Y, u.Z, u.W, u.X, u.W }); ix.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
    }
    static void MakeGround()
    {
        var (p, n, uv, uv2, ix) = (new List<float>(), new List<float>(), new List<float>(), new List<float>(), new List<int>()); QuadTo(p, n, uv, uv2, ix, new(-75, -90, 0), new(75, -90, 0), new(75, 46, 0), new(-75, 46, 0), default, Slot.concrete); meshes["GROUND"] = Build(p, n, uv, uv2, ix);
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
    static void MakeField(uint prog) { var t = new Target(1536, 1024, false, false, GL.RGBA8); State(false); GL.Disable(GL.DEPTH_TEST); GL.Disable(GL.CULL); t.Bind(); Use(prog); Full(); fieldTex = t.Tex; GL.BindTexture(GL.TEX2D, fieldTex); GL.GenerateMipmap(GL.TEX2D); GL.TexParameteri(GL.TEX2D, 0x2801, (int)GL.LINMIP); Restore(); }
    static void MakeBall()
    {
        var (p, n, uv, uv2, ix) = (new List<float>(), new List<float>(), new List<float>(), new List<float>(), new List<int>()); const int U = 48, V = 24; for (int j = 0; j <= V; j++) for (int i = 0; i <= U; i++) { float a = i * MathF.Tau / U, b = j * MathF.PI / V; var q = new Vector3(MathF.Sin(b) * MathF.Cos(a), MathF.Sin(b) * MathF.Sin(a), MathF.Cos(b)); p.AddRange(new[] { q.X, q.Y, q.Z }); n.AddRange(new[] { q.X, q.Y, q.Z }); uv.Add(0); uv.Add(0); uv2.Add(0); uv2.Add(14); }
        for (int j = 0; j < V; j++) for (int i = 0; i < U; i++) { int a = j * (U + 1) + i; ix.AddRange(new[] { a, a + U + 1, a + U + 2, a, a + U + 2, a + 1 }); } meshes["BALL"] = Build(p, n, uv, uv2, ix);
    }
    static readonly string[] sponsors = { "KAZE AIR", "HOMURA GRILL", "RAIJIN ENERGY", "MOUNTAIN MINT", "TSUKI AUDIO", "SANGO SHIPPING" };
    /// <summary>Shirt names, sponsors and digits, drawn once with the game font. The layout matches actor.fs.</summary>
    static void MakeText()
    {
        const int S = 2048; var rt = LoadRenderTexture(S, S); BeginTextureMode(rt); ClearBackground(Color.Black); void Fit(string t, float x, float y, float w, float h) { float sz = h * 1.12f; var m = MeasureTextEx(Gfx.Bold, t, sz, 0); if (m.X > w) { sz *= w / m.X; m = MeasureTextEx(Gfx.Bold, t, sz, 0); } DrawTextEx(Gfx.Bold, t, new(x + (w - m.X) / 2, y + (h - m.Y) / 2), sz, 0, White); }
        int k = 0; foreach (var t in Data.Teams) foreach (var d in t.Squad) { Fit(d.Name, k / 33 * S / 2, k % 33 * S / 60f, S / 2, S / 60f); k++; } for (int i = 0; i < 6; i++) Fit(sponsors[i], 0, (.55f + i * .0416f) * S, S / 2, .0416f * S); for (int i = 0; i < 10; i++) Fit(i.ToString(), i * S / 10f, .8f * S, S / 10f, .2f * S);
        EndTextureMode(); var im = LoadImageFromTexture(rt.Texture); UnloadRenderTexture(rt); ImageFlipVertical(ref im); ImageFormat(ref im, PixelFormat.UncompressedGrayscale); var tx = LoadTextureFromImage(im); UnloadImage(im); GenTextureMipmaps(ref tx); SetTextureFilter(tx, TextureFilter.Anisotropic8X); textTex = tx.Id;
        // advertising boards
        string[] ads = { "KAZE COLA", "RAMEN BOLT", "MOON BOOTS", "NEKO MART", "HYPER TEA", "STAR RAIL TOYS" }; Color[] cs = { C(170, 14, 34), C(12, 34, 104), C(16, 18, 24), C(4, 92, 78), C(66, 22, 120), C(196, 84, 12) }; rt = LoadRenderTexture(1024, 768); BeginTextureMode(rt); for (int i = 0; i < 6; i++) { DrawRectangle(0, i * 128, 1024, 128, cs[i]); Fit(ads[i], 60, i * 128 + 14, 904, 100); } EndTextureMode(); im = LoadImageFromTexture(rt.Texture); UnloadRenderTexture(rt); ImageFlipVertical(ref im); tx = LoadTextureFromImage(im); UnloadImage(im); GenTextureMipmaps(ref tx); SetTextureFilter(tx, TextureFilter.Anisotropic8X); tex["boards"] = tx.Id;
    }
    static uint Tex(string file) { if (tex.TryGetValue(file, out var id)) return id; var t = LoadTexture(Path.Combine(assets, "tex", file)); if (t.Id == 0) throw new Exception("missing picture assets/tex/" + file); GenTextureMipmaps(ref t); SetTextureFilter(t, file.StartsWith("grass") ? TextureFilter.Anisotropic4X : TextureFilter.Anisotropic8X); return tex[file] = t.Id; }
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
    static uint cur; static void Use(uint p) { cur = p; GL.UseProgram(p); }
    static int L(string n) { if (!locs.TryGetValue((cur, n), out int v)) locs[(cur, n)] = v = GL.Loc(cur, n); return v; }
    static void U(string n, float v) { int l = L(n); if (l >= 0) GL.Uniform1f(l, v); }
    static void U(string n, Vector3 v) { int l = L(n); if (l >= 0) GL.Uniform3f(l, v.X, v.Y, v.Z); }
    static void U(string n, Vector4 v) { int l = L(n); if (l >= 0) GL.Uniform4f(l, v.X, v.Y, v.Z, v.W); }
    static void U(string n, Vector4[] v) { int l = L(n); if (l >= 0) fixed (Vector4* p = v) GL.Uniform4fv(l, v.Length, (float*)p); }
    static void T(string n, int unit, uint id) { int l = L(n); if (l < 0) return; GL.Uniform1i(l, unit); GL.ActiveTexture(0x84C0 + (uint)unit); GL.BindTexture(GL.TEX2D, id); }
    static void Go(Mesh m) { GL.BindVertexArray(m.Vao); GL.DrawElements(GL.TRIS, m.Count, GL.UINT, null); }
    static void Full() { GL.BindVertexArray(empty); GL.DrawArrays(GL.TRIS, 0, 3); }
    static float Lin(byte b) => MathF.Pow(b / 255f, 2.2f); static Vector3 Lin(Color c) => new(Lin(c.R), Lin(c.G), Lin(c.B)); static Vector4 Lin4(Color c, float a = 1) => new(Lin(c), a); static Vector4 V4(Color c) => new(c.R / 255f, c.G / 255f, c.B / 255f, 1);
    /// <summary>A kit colour as dyed cloth: even the brightest fabric gives back only part of the light and never a pure hue.</summary>
    static Vector4 Dye(Color c) { var v = Lin(c); float l = Vector3.Dot(v, new(.3f, .6f, .1f)); v = Vector3.Lerp(new(l), v, .86f) * .72f + new Vector3(.008f); return new(v, 1); }
    static void Pal(Slot s, Color c) => pal[(int)s] = V4(c);

    // ---------------------------------------------------------------- light
    class Env { public uint Tex; public Vector4[] Sh = new Vector4[9]; public float K, SunU; }
    static readonly Env[] envs = new Env[3]; static readonly Vector3[] l2D = new Vector3[3]; static Vector3 l2C; static float exposure, night;
    /// <summary>Reads a Radiance .hdr picture: a text header, then rows of red, green, blue and a shared exponent, each packed as runs.</summary>
    static (float[], int, int) Hdr(string file)
    {
        var d = File.ReadAllBytes(file); int at = 0; string Line() { int s = at; while (d[at] != 10) at++; return Encoding.ASCII.GetString(d, s, at++ - s); } while (Line() != "") { } var size = Line().Split(' '); int h = int.Parse(size[1]), w = int.Parse(size[3]); if (size[0] != "-Y" || size[2] != "+X" || w is < 8 or > 32767) throw new Exception("unexpected layout in " + file); var o = new float[w * h * 3]; var row = new byte[w * 4];
        for (int y = 0; y < h; y++)
        {
            if (d[at] != 2 || d[at + 1] != 2 || (d[at + 2] << 8 | d[at + 3]) != w) throw new Exception("unexpected packing in " + file); at += 4; for (int c = 0; c < 4; c++) for (int x = 0; x < w;) { int n = d[at++]; if (n > 128) { byte v = d[at++]; for (n -= 128; n > 0; n--) row[x++ + c * w] = v; } else for (; n > 0; n--) row[x++ + c * w] = d[at++]; }
            for (int x = 0; x < w; x++) { int e = row[x + 3 * w]; float f = e == 0 ? 0 : MathF.ScaleB(1, e - 136); for (int c = 0; c < 3; c++) o[(y * w + x) * 3 + c] = row[x + c * w] * f; }
        }
        return (o, w, h);
    }
    /// <summary>Loads a photographed sky and works out how much light it sends from every direction.</summary>
    static Env Sky3(int k)
    {
        if (envs[k] != null) return envs[k]; var e = new Env(); const int w = 64, h = 32; var c = new Vector3[w * h];
        if (k < 2)
        {
            var (p, W, H) = Hdr(Path.Combine(assets, "sky", k == 0 ? "day.hdr" : "sunset.hdr")); int best = 0; float top = 0; var cnt = new int[w * h];
            for (int i = 0; i < W * H; i++) { float l = p[i * 3] + p[i * 3 + 1] + p[i * 3 + 2]; if (l > top) { top = l; best = i; } for (int q = 0; q < 3; q++) p[i * 3 + q] = MathF.Min(p[i * 3 + q], 24); int b = i / W * h / H * w + i % W * w / W; c[b] += new Vector3(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]); cnt[b]++; } for (int i = 0; i < c.Length; i++) c[i] /= cnt[i]; e.SunU = (best % W + .5f) / W;
            e.Tex = GL.Gen(GL.GenTextures); GL.BindTexture(GL.TEX2D, e.Tex); fixed (float* q = p) GL.TexImage2D(GL.TEX2D, 0, 0x881B, W, H, 0, 0x1907, GL.FLOAT, q); GL.GenerateMipmap(GL.TEX2D); GL.TexParameteri(GL.TEX2D, 0x2801, (int)GL.LINMIP); GL.TexParameteri(GL.TEX2D, 0x2800, (int)GL.LINEAR); GL.TexParameteri(GL.TEX2D, 0x2802, (int)GL.REPEAT); GL.TexParameteri(GL.TEX2D, 0x2803, (int)GL.CLAMP);
        }
        else
        {
            var p = new float[256 * 128 * 3]; for (int y = 0; y < 128; y++) for (int x = 0; x < 256; x++) { float el = (y + .5f) / 128, az = (x + .5f) / 256; bool lampRow = MathF.Abs(el - .36f) < .018f && MathF.Abs((az * 8) % 1 - .5f) < .24f; float v = el < .33f ? .05f : el < .5f ? .5f : .1f; int o = (y * 256 + x) * 3; p[o] = lampRow ? 20 : v; p[o + 1] = lampRow ? 21 : v * 1.02f; p[o + 2] = lampRow ? 23 : v * 1.12f; c[y / 4 * w + x / 4] += new Vector3(p[o], p[o + 1], p[o + 2]) / 16; }
            e.Tex = GL.Gen(GL.GenTextures); GL.BindTexture(GL.TEX2D, e.Tex); fixed (float* q = p) GL.TexImage2D(GL.TEX2D, 0, 0x881B, 256, 128, 0, 0x1907, GL.FLOAT, q); GL.GenerateMipmap(GL.TEX2D); GL.TexParameteri(GL.TEX2D, 0x2801, (int)GL.LINMIP); GL.TexParameteri(GL.TEX2D, 0x2800, (int)GL.LINEAR); GL.TexParameteri(GL.TEX2D, 0x2802, (int)GL.REPEAT);
        }
        // average brightness of the sky becomes 1, then the light from all round is fitted with nine numbers per colour
        Vector3 Dir(int i) { float t = (i / w + .5f) / h * MathF.PI, a = (i % w + .5f) / w * MathF.Tau; return new(MathF.Sin(t) * MathF.Cos(a), MathF.Sin(t) * MathF.Sin(a), MathF.Cos(t)); } float Area(int i) => MathF.Sin((i / w + .5f) / h * MathF.PI); float sum = 0, ar = 0; for (int i = 0; i < w * h / 2; i++) { sum += Vector3.Dot(c[i], new(.3f, .6f, .1f)) * Area(i); ar += Area(i); } e.K = 1 / (sum / ar); if (k == 2) e.K *= .55f;
        float[] B(Vector3 n) => new[] { 1, n.Y, n.Z, n.X, n.X * n.Y, n.Y * n.Z, 3 * n.Z * n.Z - 1, n.X * n.Z, n.X * n.X - n.Y * n.Y }; var A = new double[9, 12]; var r = new Random(1);
        for (int s = 0; s < 160; s++)
        {
            float z = 1 - 2 * (s + .5f) / 160, a = s * 2.39996f, q = MathF.Sqrt(1 - z * z); var n = new Vector3(q * MathF.Cos(a), q * MathF.Sin(a), z); Vector3 E = default; float ws = 0;
            for (int i = 0; i < w * h; i++) { var d = Dir(i); float nl = Vector3.Dot(n, d); if (nl <= 0) continue; float ww = nl * Area(i); ws += ww; E += (d.Z > 0 ? c[i] * e.K : new Vector3(.16f, .24f, .075f) * (k == 0 ? 2.6f : k == 1 ? 1.2f : 1.5f)) * ww; } E /= ws; var b = B(n); for (int i = 0; i < 9; i++) { for (int j = 0; j < 9; j++) A[i, j] += b[i] * b[j]; A[i, 9] += b[i] * E.X; A[i, 10] += b[i] * E.Y; A[i, 11] += b[i] * E.Z; }
        }
        for (int i = 0; i < 9; i++) { double v = A[i, i]; for (int j = 0; j < 12; j++) A[i, j] /= v; for (int m = 0; m < 9; m++) if (m != i) { double f = A[m, i]; for (int j = 0; j < 12; j++) A[m, j] -= f * A[i, j]; } } for (int i = 0; i < 9; i++) e.Sh[i] = new((float)A[i, 9], (float)A[i, 10], (float)A[i, 11], 0); return envs[k] = e;
    }
    static Env env; static Vector4 stand; static float envRot;
    static void Weather()
    {
        env = Sky3((int)Stadium.Sky); night = Stadium.Sky == AnimeStriker.Sky.Night ? 1 : 0; (sunD, sunC, exposure, hazeC) = Stadium.Sky switch { AnimeStriker.Sky.Day => (new Vector3(-.52f, -.50f, .92f), new Vector3(1, .94f, .85f) * 13.5f, .54f, new Vector3(.85f, .98f, 1.15f)), AnimeStriker.Sky.Sunset => (new Vector3(.95f, -.42f, .46f), new Vector3(1, .86f, .70f) * 15, .74f, new Vector3(1.15f, .85f, .62f)), _ => (new Vector3(-.75f, -.60f, .85f), new Vector3(1, 1.01f, 1.05f) * 5.2f, .82f, new Vector3(.10f, .115f, .15f)) };
        sunD = Vector3.Normalize(sunD); l2D[0] = Vector3.Normalize(new(.75f, -.60f, .85f)); l2D[1] = Vector3.Normalize(new(-.7f, .7f, .8f)); l2D[2] = Vector3.Normalize(new(.7f, .7f, .8f)); l2C = new Vector3(1, 1.01f, 1.05f) * 2.6f; envRot = env.SunU - MathF.Atan2(sunD.Y, sunD.X) / MathF.Tau; stand = new(Stadium.Sky == AnimeStriker.Sky.Day ? 1 : 0, 25, Stadium.Sky == AnimeStriker.Sky.Night ? .0012f : .0016f, shSoft);
    }
    /// <summary>Everything a program needs to know about the camera and the light.</summary>
    static void Common(uint prog, float hz = 1)
    {
        Use(prog); U("uVP", vp); U("uLP", lp); U("uCam", cam); U("uSunD", sunD); U("uSunC", sunC); U("uTime", Time % 1000); U("uSky", (float)Stadium.Sky); U("uPx", px); U("uSH", env.Sh); U("uNight", night); U("uEnvMip", night > 0 ? 5 : 7.5f); U("uEnvK", env.K); U("uEnvRot", envRot); U("uHaze", hazeC); U("uStand", new Vector4(stand.X, stand.Y, stand.Z * hz, stand.W)); for (int i = 0; i < 3; i++) { U($"uL2D[{i}]", l2D[i]); U($"uL2C[{i}]", l2C); } T("uEnv", 6, env.Tex); T("uShadow", 7, shTex);
    }

    // ---------------------------------------------------------------- people
    static void Bones(in Pose s) => Rig.Bones(s, bones);
    static void Outfit(PlayerDef d, TeamDef t, bool gk, float fan = 0)
    {
        var k = Look.Of(d); var kit = gk ? t.GkKit : t.Kit; var trim = gk ? Mix(kit, Ink, .8f) : t.Trim; U("uKit", Dye(kit)); U("uTrim", Dye(trim)); U("uShorts", Dye(gk ? Mix(kit, Ink, .75f) : t.Shorts)); U("uSock", Dye(gk ? kit : t.Sock)); int b = d.Number % 5; U("uBoot", b == 0 ? new Vector4(.75f, .06f, .03f, 1) : b == 1 ? new Vector4(.012f, .012f, .015f, 1) : b == 2 ? new Vector4(.72f, .72f, .72f, 0) : b == 3 ? new Vector4(.55f, .75f, .05f, 0) : new Vector4(.02f, .10f, .55f, 1));
        U("uHair", new Vector4(k.HairCol, k.Mesh == null ? .92f : .95f)); U("uIris", new Vector4(k.Eye, k.EyeMix)); U("uSkin", new Vector4(k.Tone, 1)); U("uBeard", k.Beard); int ti = Array.IndexOf(Data.Teams, t), id = Array.IndexOf(t.Squad, d); U("uNum", new Vector4(d.Number >= 10 ? d.Number / 10 : -1, d.Number % 10, ti * 11 + id, ti)); U("uDesign", gk ? 4 : ti); U("uLong", gk ? 1 : 0); U("uFan", fan);
    }
    /// <summary>Draws one person with the bones already set. Far away, lighter models are used.</summary>
    static void Person(PlayerDef d, bool gk, bool far, bool depth)
    {
        var k = Look.Of(d); string l = far ? "_1" : ""; void Skin(string n) { if (!depth) T("uTex", 0, Tex("skin_" + Look.Skins[k.Head] + ".jpg")); Go(meshes[n + l]); }
        if (!depth) { T("uCloth", 1, Tex("cloth_nor.jpg")); T("uText", 2, textTex); } else T("uTex", 0, Tex("face.png")); Go(meshes[(gk ? "KITGK" : "KIT") + l]); Skin(gk ? "LIMBSGK" : "LIMBS"); Skin("HEAD_" + k.Head);
        if (!depth) { T("uTex", 0, Tex("face.png")); Go(meshes["FACE_" + k.Head + l]); } if (k.Mesh != null) { T("uTex", 0, Tex("hair_" + k.Mesh + ".png")); if (!depth) { U("uCover", far ? 1 : 0); GL.Disable(GL.CULL); } Go(meshes[$"HAIR_{k.Head}_{k.Mesh}"]); if (!depth) GL.Enable(GL.CULL); }
    }
    static Vector3 Mood(in Pose s, int mood) => mood == 2 || mood < 0 && s.Act == Act.Cheer ? new(.6f, 0, 0) : mood == 1 ? new(0, .55f, 0) : mood < 0 && s.Act is Act.Kick or Act.Slide or Act.Header or Act.Dive ? new(0, 1, 0) : new(0, mood < 0 ? Math.Clamp(s.Spd / 9, 0, .5f) : 0, 0);
    static Matrix4x4 spin = Matrix4x4.Identity; static Vector3 lastBall;
    static void BallBones(Vector3 b) { const float r = .118f; var q = spin; bones[0] = new(q.M11 * r, q.M21 * r, q.M31 * r, b.X); bones[1] = new(q.M12 * r, q.M22 * r, q.M32 * r, b.Y); bones[2] = new(q.M13 * r, q.M23 * r, q.M33 * r, b.Z + r - Match.R); }
    static void Static(string name, Vector3 at = default, float yaw = 0) { U("uAt", new Vector4(at, yaw)); Go(meshes[name]); }
    static void State(bool alpha) { GL.Disable(GL.BLEND); GL.Enable(GL.DEPTH_TEST); GL.DepthFunc(GL.LEQUAL); GL.DepthMask(1); GL.Enable(GL.CULL); GL.CullFace(GL.BACK); if (alpha) { GL.Enable(GL.A2C); GL.Enable(0x809F); } else { GL.Disable(GL.A2C); GL.Disable(0x809F); } }
    /// <summary>Gives the graphics card back to raylib the way it expects to find it.</summary>
    static void Restore() { GL.BindFramebuffer(GL.FBO, 0); GL.Viewport(0, 0, GetRenderWidth(), GetRenderHeight()); GL.Disable(GL.DEPTH_TEST); GL.DepthMask(1); GL.Disable(GL.A2C); GL.Disable(0x809F); GL.Enable(GL.BLEND); GL.BlendFunc(0x302, 0x303); GL.Enable(GL.CULL); GL.CullFace(GL.BACK); for (uint i = 0; i < 8; i++) { GL.ActiveTexture(0x84C0 + i); GL.BindTexture(GL.TEX2D, 0); } GL.ActiveTexture(0x84C0); GL.BindVertexArray(0); GL.UseProgram(0); }

    // ---------------------------------------------------------------- the match
    const float Near = .3f, Far = 600;
    static void Lens(Vector2 focus)
    {
        // the same projection as Stadium.P, written as four rows, so that 2D markers and effects still land in the right place
        float cs = Stadium.CosE, sn = Stadium.SinE, F = Stadium.F; var c = cam = Stadium.Cam; var sk = Stadium.ShakeOff; var dep = new Vector4(0, cs, -sn, -c.Y * cs + c.Z * sn); var ud = new Vector4(0, sn, cs, -c.Y * sn - c.Z * cs);
        vp[0] = new Vector4(1, 0, 0, -c.X) * (2 * F / W) + dep * (2 * sk.X / W); vp[1] = ud * (2 * F / H) - dep * (2 * sk.Y / H); vp[2] = dep * ((Far + Near) / (Far - Near)); vp[2].W -= 2 * Far * Near / (Far - Near); vp[3] = dep; px = W / (F * view.W);
        // the shadow camera covers just what the lens can see, so close-ups get finer shadows
        float reach = Stadium.Depth(focus.Y, 0), size = Math.Clamp(reach * W / F * .62f + 3, 9, 40); var right = Vector3.Normalize(Vector3.Cross(sunD, Vector3.UnitY)); var up = Vector3.Cross(right, sunD); var o = new Vector3(focus, 0); float tx = 2 * size / ShSize, ox = MathF.Round(Vector3.Dot(o, right) / tx) * tx, oy = MathF.Round(Vector3.Dot(o, up) / tx) * tx, oz = Vector3.Dot(o, sunD);
        lp[0] = new(right / size, -ox / size); lp[1] = new(up / size, -oy / size); lp[2] = new(-sunD / 60, oz / 60); lp[3] = new(0, 0, 0, 1); shSoft = (night > 0 ? .045f : .022f) / (2 * size);
    }
    static void Resize()
    {
        int w = Math.Max(320, (int)(GetRenderWidth() * Sharp)), h = Math.Max(200, (int)(GetRenderHeight() * Sharp)); if (view != null && view.W == w && view.H == h) return; view?.Free(); half?.Free(); half2?.Free(); foreach (var g in glow) g?.Free();
        view = new(w, h, true, true, GL.R11G11B10); half = new(w / 2, h / 2, false, false); half2 = new(w / 2, h / 2, false, false); for (int i = 0; i < 5; i++) glow[i] = new(Math.Max(8, w >> i + 2), Math.Max(8, h >> i + 2), false, false, GL.R11G11B10);
    }
    /// <param name="blurK">how strongly things away from the focus blur: 0 for the match camera, about 1 for close-ups</param>
    public static void Draw(Match m, ReadOnlySpan<Pose> ps, Vector3 ball, float cheer, float bulge, int bulgeSide, Player mark, Player recv, float blurK, float focusD, float flash)
    {
        var mv = ball - lastBall; lastBall = ball; float ml = mv.Length(); if (ml is > .0005f and < 3) { var ax = Vector3.Cross(Vector3.UnitZ, mv); if (ax.LengthSquared() > 1e-8f) spin *= Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(ax), MathF.Min(ml / .118f, .9f)); }
        Rlgl.DrawRenderBatchActive(); Pace(); Resize(); Weather(); float ta = MathF.Max(.10f, Stadium.Tilt); var focus = new Vector2(Stadium.Cam.X, Math.Clamp(Stadium.Cam.Y + MathF.Min(Stadium.Cam.Z / MathF.Tan(ta), 50), -28, 28)); Lens(focus); stand.W = shSoft; CrowdPictures(m);
        // 1. what the key light can see
        State(false); GL.BindFramebuffer(GL.FBO, shFbo); GL.Viewport(0, 0, ShSize, ShSize); GL.Clear(GL.DBIT); GL.Disable(GL.CULL); Use(actorD); U("uLP", lp); U("uDepthOnly", 1); U("uFace", Vector3.Zero); for (int i = 0; i < ps.Length; i++) { if (Vector2.Distance(ps[i].Pos, focus) > 48) continue; Bones(ps[i]); U("uBone", bones); Person(m.All[i].Def, m.All[i].Gk, cam.Z > 9 || !Close(ps[i].Pos), true); } // from the match camera nobody can tell that the shadows use lighter models
        BallBones(ball); U("uBone", bones); Go(meshes["BALL"]); Use(scene); U("uLP", lp); U("uDepthOnly", 1); U("uTime", Time % 1000); U("uBulge", Vector4.Zero); foreach (int s in new[] { -1, 1 }) { Static("GOAL", new(s * Match.HX, 0, 0), s < 0 ? MathF.PI : 0); foreach (int t in new[] { -1, 1 }) Static("FLAG", new(s * Match.HX, t * Match.HY, 0)); }
        // 2. the picture, nearest things first so that hidden grass and crowd are never shaded
        view.Begin(); State(true); Common(actor); U("uDepthOnly", 0); U("uWet", night > 0 ? .7f : .5f); U("uEncode", 0);
        for (int i = 0; i < ps.Length; i++) { if (!OnScreen(ps[i].Pos)) continue; var p = m.All[i]; Bones(ps[i]); U("uBone", bones); U("uFace", Mood(ps[i], -1)); Outfit(p.Def, p.Team, p.Gk); Person(p.Def, p.Gk, !Close(ps[i].Pos), false); }
        BallBones(ball); U("uBone", bones); U("uFace", Vector3.Zero); U("uKit", new Vector4(.02f, .12f, .42f, 1)); Go(meshes["BALL"]); GL.Disable(GL.A2C); GL.Disable(0x809F);
        Common(scene); U("uDepthOnly", 0); var a = m.Teams[0]; var b = m.Teams[1]; for (int i = 0; i < pal.Length; i++) pal[i] = Vector4.One; Pal(Slot.concrete, C(132, 134, 138)); Pal(Slot.step, C(94, 97, 104)); Pal(Slot.wall, C(52, 57, 70)); Pal(Slot.roof, C(206, 210, 216)); Pal(Slot.under, C(120, 126, 138)); Pal(Slot.truss, C(170, 176, 186)); Pal(Slot.glass, C(60, 90, 116)); Pal(Slot.rail, C(150, 154, 160)); Pal(Slot.post, C(236, 238, 240)); Pal(Slot.flag, C(214, 34, 42)); Pal(Slot.pole, C(236, 214, 70)); Pal(Slot.seat, C(24, 34, 74)); Pal(Slot.stripe, a.Kit); Pal(Slot.led, C(10, 10, 16)); U("uPal", pal); U("uKitA", V4(a.Kit)); U("uKitB", V4(b.Kit)); U("uBulge", Vector4.Zero); T("uTex", 0, tex["boards"]);
        GL.Disable(GL.CULL); foreach (int s in new[] { -1, 1 }) { Static("GOAL", new(s * Match.HX, 0, 0), s < 0 ? MathF.PI : 0); foreach (int t in new[] { -1, 1 }) Static("FLAG", new(s * Match.HX, t * Match.HY, 0)); } Static("BOARDS"); Static("DUGOUT");
        if (Stadium.Cam.Z < 9) { Common(blade); float hs = Math.Clamp(focusD * .55f, 3, 11); U("uPatch", new Vector4(focus.X, Math.Clamp(cam.Y + focusD * .98f, -31, 31), hs, 260)); GL.BindVertexArray(empty); GL.DrawArraysInstanced(GL.STRIP, 0, 5, 260 * 260); }
        Common(pitch); T("uTex", 0, Tex("grass_col.jpg")); T("uCloth", 1, Tex("grass_nor.jpg")); T("uField", 2, fieldTex); Vector4 Mk(Player p, float r) => p == null ? default : new(p.Pos, r, 1); U("uMarkA", Mk(mark, .62f)); U("uMarkB", Mk(recv, .5f)); Go(meshes["GROUND"]);
        GL.Enable(GL.A2C); GL.Enable(0x809F); Crowd(cheer); GL.Disable(GL.A2C); GL.Disable(0x809F); Use(scene); Static("STADIUM"); Common(sky); T("uTex", 0, env.Tex); GL.DepthMask(0); Full();
        Use(scene); GL.Enable(GL.BLEND); GL.BlendFuncSeparate(0x302, 0x303, 0, 1); foreach (int s in new[] { -1, 1 }) { U("uBulge", new Vector4(ball, s == bulgeSide ? bulge : 0)); Static("NET", new(s * Match.HX, 0, 0), s < 0 ? MathF.PI : 0); } GL.Disable(GL.BLEND); view.Resolve();
        // 3. contact shadows, glow round bright things, focus, film
        GL.Disable(GL.DEPTH_TEST); GL.Disable(GL.CULL); var ln = new Vector4(Near, Far, 2 * Stadium.F / W, 2 * Stadium.F / H); half.Bind(); Use(ao); T("uTex", 0, view.Depth); U("uLens", ln); Full(); half2.Bind(); Use(blur); T("uTex", 0, half.Tex); U("uStep", new Vector4(1f / half.W, 1f / half.H, 0, 0)); Full();
        void Step(Target to, Target from, float mode, float k) { to.Bind(); T("uTex", 0, from.Tex); U("uStep", new Vector4(1f / from.W, 1f / from.H, mode, k)); Full(); } Step(glow[0], view, 3, 0); for (int i = 1; i < 5; i++) Step(glow[i], glow[i - 1], 1, 0); GL.Enable(GL.BLEND); GL.BlendFunc(1, 1); for (int i = 4; i > 0; i--) Step(glow[i - 1], glow[i], 2, .8f); GL.Disable(GL.BLEND);
        GL.BindFramebuffer(GL.FBO, 0); GL.Viewport(0, 0, GetRenderWidth(), GetRenderHeight()); Use(lens); T("uTex", 0, view.Tex); T("uAO", 1, half2.Tex); T("uGlowT", 2, glow[0].Tex); T("uDepth", 3, view.Depth); U("uLens", ln); U("uDof", new Vector4(focusD, blurK, 1.2f, 0)); U("uGrade", new Vector4(exposure, night > 0 ? .10f : .05f, .55f, flash)); U("uTime", Time % 1000); U("uCut", 0); Full(); Restore();
    }
    static bool Close(Vector2 p) => Stadium.Scale(p.Y, 1) * Zoom * GetWindowScaleDPI().X * Sharp > 150;
    static bool OnScreen(Vector2 p) { if (Stadium.Depth(p.Y, 1) < .5f) return false; var q = Stadium.P(p.X, p.Y, 1); float s = Stadium.Scale(p.Y, 1) * 2.2f; return q.X > -s && q.X < W + s && q.Y > -s && q.Y < H + s; }

    // ---------------------------------------------------------------- close-ups
    /// <summary>A studio portrait painted onto the 2D screen: head, shoulders and chest.</summary>
    /// <param name="s">half the face width in pixels</param><param name="mood">0 calm, 1 fierce, 2 shouting with joy</param>
    public static void Bust(PlayerDef d, TeamDef t, Vector2 c, float s, int mood, bool gk, bool flip)
    {
        const int BW = 1200, BH = 1500; const float Tall = 1.5f, D = 3.2f; Rlgl.DrawRenderBatchActive(); int cut; GL.GetIntegerv(0xC11, &cut); GL.Disable(0xC11); bust ??= new(BW, BH, true, true); var keep = Stadium.Sky; Stadium.Sky = AnimeStriker.Sky.Sunset; Weather(); Stadium.Sky = keep; exposure = .62f; night = 1; // one key light from the side, two cool rim lights and a dark room
        sunD = Vector3.Normalize(new Vector3(flip ? .95f : -.95f, -.72f, .70f)); sunC = new Vector3(1, .94f, .86f) * 6.2f; l2D[0] = Vector3.Normalize(new(flip ? -.9f : .9f, .45f, .35f)); l2D[1] = Vector3.Normalize(new(flip ? .8f : -.8f, .7f, .5f)); l2D[2] = Vector3.Normalize(new(flip ? -.6f : .6f, -.8f, .1f)); l2C = new Vector3(1.0f, 1.1f, 1.3f) * 2.2f; l2D[2] = l2D[1];
        var pose = new Pose { Face = -MathF.PI / 2 + (flip ? -.38f : .38f), Mix = 1, Pos = new(0, 0) }; Bones(pose); var h = Rig.Head; cam = new(h.X, h.Y - D, h.Z - .02f); float top = h.Z + .34f, mid = top - Tall / 2, k = 2 * D / Tall, kx = k * BH / BW; px = Tall / (D * BH);
        vp[0] = new(kx, 0, 0, -cam.X * kx); vp[3] = new(0, 1, 0, -cam.Y); vp[1] = new Vector4(0, 0, k, -cam.Z * k) + vp[3] * ((cam.Z - mid) * k / D); vp[2] = vp[3] * (20.1f / 19.9f); vp[2].W -= 2 * 20 * .1f / 19.9f;
        // its own small shadow, so the chin and sleeves shade the body
        var right = Vector3.Normalize(Vector3.Cross(sunD, Vector3.UnitY)); var up = Vector3.Cross(right, sunD); var o = new Vector3(0, 0, 1.4f); const float z = 1.0f; lp[0] = new(right / z, -Vector3.Dot(o, right) / z); lp[1] = new(up / z, -Vector3.Dot(o, up) / z); lp[2] = new(-sunD / 4, Vector3.Dot(o, sunD) / 4); lp[3] = new(0, 0, 0, 1); stand.W = .012f / (2 * z);
        State(false); GL.BindFramebuffer(GL.FBO, shFbo); GL.Viewport(0, 0, ShSize, ShSize); GL.Clear(GL.DBIT); GL.Disable(GL.CULL); Use(actorD); U("uLP", lp); U("uDepthOnly", 1); U("uBone", bones); U("uFace", Mood(pose, mood)); Person(d, gk, false, true);
        bust.Begin(); State(true); Common(actor, 0); U("uSH", env.Sh.Select(v => v * .42f).ToArray()); U("uEnvK", env.K * .5f); U("uDepthOnly", 0); U("uWet", .45f); U("uEncode", 0); U("uBone", bones); U("uFace", Mood(pose, mood)); Outfit(d, t, gk); Person(d, gk, false, false); bust.Resolve();
        // through the film curve into an ordinary picture, then onto the screen
        bustOut ??= new(BW, BH, false, false, GL.RGBA8); GL.Disable(GL.DEPTH_TEST); GL.Disable(GL.A2C); GL.Disable(0x809F); GL.Disable(GL.CULL); bustOut.Bind(); Use(lens); T("uTex", 0, bust.Tex); U("uGrade", new Vector4(exposure, 0, 0, 0)); U("uTime", 0); U("uCut", 1); T("uDepth", 3, bust.Depth); Full(); Restore(); if (cut != 0) GL.Enable(0xC11);
        float u = s / .082f, hh = Tall * u, ww = hh * BW / BH; var tx = new Texture2D { Id = bustOut.Tex, Width = BW, Height = BH, Mipmaps = 1, Format = PixelFormat.UncompressedR8G8B8A8 }; DrawTexturePro(tx, new Rectangle(0, 0, BW, -BH), new Rectangle(c.X - ww / 2, c.Y - (top - h.Z - .06f) * u, ww, hh), default, 0, White); Rlgl.DrawRenderBatchActive();
    }
    static Target bustOut;

    // ---------------------------------------------------------------- supporters
    static (TeamDef, TeamDef, AnimeStriker.Sky) crowdFor; const int CW = 128, CH = 256;
    /// <summary>
    /// Photographs 32 fans in 4 poses, from the front and from the side, whenever the clubs or the light change.
    /// The thousands of people in the stands are these pictures, so each one has the detail of a real model at the cost of two triangles.
    /// </summary>
    static void CrowdPictures(Match m)
    {
        var key = (m.Teams[0], m.Teams[1], Stadium.Sky); if (crowdPic != null && key == crowdFor) return; crowdFor = key; crowdPic ??= new(CW * 32, CH * 8, false, false, GL.RGBA8); var band = new Target(CW * 32, CH, true, true, GL.RGBA8); var (kc, kp, k0, k1, kl) = (cam, px, (Vector4[])vp.Clone(), (Vector4[])lp.Clone(), sunC);
        lp[0] = new(0, 0, 0, 5); sunC = night > 0 ? new Vector3(3) : new Vector3(1.2f); px = 2.2f / CH; var kd = sunD; sunD = Vector3.Normalize(new(.3f, -.8f, .6f));
        var all = Data.Teams.SelectMany(t => t.Squad).ToArray(); Color[] plain = { C(60, 66, 78), C(190, 190, 186), C(30, 34, 46), C(120, 40, 44), C(70, 90, 66), C(150, 130, 100), C(44, 70, 110), C(24, 24, 26) }; var fan = new TeamDef { Shorts = C(40, 46, 60), Sock = C(30, 30, 34), Trim = White };
        for (int r = 0; r < 8; r++)
        {
            band.Begin(); State(true);
            for (int i = 0; i < 32; i++)
            {
                var d = all[(i * 23 + 5) % all.Length]; int p = r % 4; float yaw = r < 4 ? (Hash(i) - .5f) * .7f : MathF.PI / 2 * .75f; var pose = new Pose { Face = -MathF.PI / 2 + yaw, Mix = 1, Pos = new(i * 1.7f, 0) }; float kt = Time; Time = i * .77f; if (p >= 2) { pose.Act = Act.Cheer; pose.ActT = p == 2 ? .17f : .52f; } else if (p == 1) pose.Hold = true; Rig.Bones(pose, bones); Time = kt; for (int b = 0; b < 21; b++) bones[b * 3].W -= pose.Pos.X;
                float x0 = (i + .5f) / 16 - 1; vp[0] = new(2 / 1.1f / 32, 0, 0, x0); vp[1] = new(0, 0, 2 / 2.2f, -1); vp[2] = new(0, .2f, 0, 0); vp[3] = new(0, 0, 0, 1); cam = new(0, -30, 1.4f); GL.Viewport(0, 0, CW * 32, CH); Common(actor, 0); U("uDepthOnly", 0); U("uEncode", 1); U("uWet", 0); U("uBone", bones); U("uFace", p >= 2 ? new Vector3(1, 0, 0) : Vector3.Zero);
                var club = i < 11 ? m.Teams[0] : i < 22 ? m.Teams[1] : null; if (club != null) Outfit(d, club, false, 1); else { fan.Kit = plain[i % 8]; Outfit(d, m.Teams[0], false, 1); U("uKit", Lin4(fan.Kit)); U("uTrim", Lin4(Mix(fan.Kit, White, .2f))); U("uDesign", 0); } Person(d, false, true, false);
            }
            GL.BindFramebuffer(GL.READ, band.MsFbo); GL.BindFramebuffer(GL.DRAW, band.Fbo); GL.BlitFramebuffer(0, 0, band.W, CH, 0, 0, band.W, CH, GL.CBIT, GL.NEAREST); GL.BindFramebuffer(GL.READ, band.Fbo); GL.BindFramebuffer(GL.DRAW, crowdPic.Fbo); GL.BlitFramebuffer(0, 0, band.W, CH, 0, r * CH, band.W, r * CH + CH, GL.CBIT, GL.NEAREST);
        }
        band.Free(); GL.BindTexture(GL.TEX2D, crowdPic.Tex); GL.GenerateMipmap(GL.TEX2D); GL.TexParameteri(GL.TEX2D, 0x2801, (int)GL.LINMIP); GL.TexParameteri(GL.TEX2D, 0x813D, 4); (cam, px, sunC, sunD) = (kc, kp, kl, kd); k0.CopyTo(vp, 0); k1.CopyTo(lp, 0);
        // who sits where: home fans on the left, visitors on the right, a mixture in the middle
        var f = new float[seats.Length * 8]; for (int i = 0; i < seats.Length; i++) { ref var s = ref seats[i]; float h = s.Seed * 13.7f % 1, side = s.P.X + (s.Seed * 5.1f % 1 - .5f) * 40; int who = h < .46f ? (side < 0 ? 0 : 11) + (int)(s.Seed * 97) % 11 : 22 + (int)(s.Seed * 57) % 10; float roof = s.Row >= 18 ? .50f : Gfx.Lerp(.95f, .62f, s.Row / 18f); new[] { s.P.X, s.P.Y, s.P.Z, s.Yaw, s.Seed, who, roof * (night > 0 ? .8f : 1.05f), s.Row }.CopyTo(f, i * 8); }
        if (seatVao == 0) { seatVao = GL.Gen(GL.GenVertexArrays); seatBuf = GL.Gen(GL.GenBuffers); } GL.BindVertexArray(seatVao); GL.BindBuffer(GL.ARRAY, seatBuf); fixed (float* q = f) GL.BufferData(GL.ARRAY, f.Length * 4, q, GL.STATIC); for (uint i = 0; i < 2; i++) { GL.EnableVertexAttribArray(i); GL.VertexAttribPointer(i, 4, GL.FLOAT, 0, 32, (void*)(i * 16)); GL.VertexAttribDivisor(i, 1); } GL.BindVertexArray(0);
    }
    static void Crowd(float cheer) { Common(crowd); U("uCheer", cheer); T("uTex", 0, crowdPic.Tex); GL.BindVertexArray(seatVao); GL.DrawArraysInstanced(GL.STRIP, 0, 4, seats.Length); }
}

/// <summary>Turns a player's entry in Data.cs into a face, a haircut and natural colours.</summary>
class Look
{
    public static readonly Dictionary<string, string> Skins = new(); static readonly Dictionary<PlayerDef, Look> all = new();
    public string Head, Mesh; public Vector3 HairCol, Eye, Tone = Vector3.One; public float EyeMix = .8f, Beard;
    // players not listed here get a face that suits their skin tone
    static readonly Dictionary<string, string> faces = new() { ["LEON"] = "eu1", ["LUCA"] = "eu3", ["EIRIK"] = "eu2", ["NEIL"] = "eu1", ["SAM"] = "eu3", ["BRAM"] = "eu2", ["HANK"] = "eu1", ["MARCO"] = "la1", ["DIEGO"] = "la1", ["TEO"] = "la1", ["TIAGO"] = "la1", ["ELIO"] = "eu3", ["KOFI"] = "af1", ["OKORO"] = "af2", ["SEFA"] = "af2", ["PIPPA"] = "fe2", ["MARISOL"] = "fe3", ["SAYO"] = "fe1", ["MIKA"] = "fe1", ["KABIR"] = "in1", ["ARJUN"] = "in2", ["NIKHIL"] = "in1", ["RAZA"] = "in2", ["SURAJ"] = "in1", ["VIKRAM"] = "in2", ["AMAR"] = "in1", ["ROHAN"] = "in1", ["DEV"] = "in2", ["ZAIN"] = "in2", ["ISHAN"] = "in1", ["JAYA"] = "in1", ["NOOR"] = "in2", ["HAYATE"] = "jp3", ["KAGURA"] = "jp2", ["RAIDEN"] = "jp4", ["FUYUKI"] = "jp1", ["SHION"] = "jp1" };
    public static Look Of(PlayerDef d)
    {
        if (all.TryGetValue(d, out var k)) return k; k = new(); int h = 0; foreach (char c in d.Name) h = h * 31 + c; h &= 0xffff; bool dark = d.Skin.R < 200, deep = d.Skin.R < 150; string[] jp = { "jp1", "jp2", "jp3", "jp4" }; k.Head = faces.TryGetValue(d.Name, out var f) ? f : deep ? "af1" : dark ? "in1" : jp[h % 4]; bool woman = k.Head.StartsWith("fe");
        k.Mesh = d.Hair switch { Hair.Spiky => "short01", Hair.Swept => "short04", Hair.Long => woman ? "long01" : "ponytail01", Hair.Curly => h % 2 == 0 ? null : "short01", Hair.Tail => "ponytail01", _ => null };
        // keep the character's own hair colour, but as natural or dyed hair rather than paint
        var c0 = new Vector3(d.HairCol.R, d.HairCol.G, d.HairCol.B) / 255; float l = Vector3.Dot(c0, new(.3f, .6f, .1f)), cold = Math.Clamp((c0.Z - c0.X) * 4, 0, 1); var g = Vector3.Lerp(new Vector3(l), c0, Gfx.Lerp(.82f, .62f, cold)) * (l > .7f ? .84f : Gfx.Lerp(.68f, .62f, cold)); k.HairCol = Vector3.Max(new Vector3(MathF.Pow(g.X, 2.2f), MathF.Pow(g.Y, 2.2f), MathF.Pow(g.Z, 2.2f)) * .8f, new Vector3(.006f, .005f, .005f));
        var e = new Vector3(d.Eye.R, d.Eye.G, d.Eye.B) / 255; k.Eye = Vector3.Lerp(new(.10f, .045f, .02f), new Vector3(MathF.Pow(e.X, 2.2f), MathF.Pow(e.Y, 2.2f), MathF.Pow(e.Z, 2.2f)) * .75f, .8f); k.Tone = new Vector3(1, .985f, .97f) * (.92f + .12f * (h % 7) / 6f); k.Beard = woman || h % 5 < 2 ? 0 : .10f + .5f * (h % 11) / 10f * (dark ? 1 : .6f); return all[d] = k;
    }
}
