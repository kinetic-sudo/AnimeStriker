using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
namespace AnimeStriker;
#pragma warning disable CS0649 // the function pointers are filled in by Init

/// <summary>The few OpenGL calls that raylib does not wrap: floating-point multisampled targets, blits and packed vertex formats.</summary>
static unsafe class GL
{
    public const uint TEX2D = 0xDE1, FBO = 0x8D40, READ = 0x8CA8, DRAW = 0x8CA9, RBO = 0x8D41, COLOR0 = 0x8CE0, DEPTHA = 0x8D00, RGBA16F = 0x881A, RGBA8 = 0x8058, R11G11B10 = 0x8C3A, DEPTH32F = 0x8CAC, DEPTHC = 0x1902, RGBA = 0x1908, FLOAT = 0x1406, HALF = 0x140B, UBYTE = 0x1401, BYTE = 0x1400, SHORT = 0x1402, UINT = 0x1405,
        TRIS = 4, STRIP = 5, ARRAY = 0x8892, ELEMENT = 0x8893, STATIC = 0x88E4, STREAM = 0x88E0, CBIT = 0x4000, DBIT = 0x100, DEPTH_TEST = 0xB71, CULL = 0xB44, BLEND = 0xBE2, A2C = 0x809E, MSAA = 0x809D, FRONT = 0x404, BACK = 0x405, LINEAR = 0x2601, NEAREST = 0x2600, LINMIP = 0x2703, REPEAT = 0x2901, CLAMP = 0x812F, LEQUAL = 0x203, LESS = 0x201;
    static IntPtr lib; static delegate* unmanaged<byte*, IntPtr> getProc;
    static IntPtr P(string n)
    {
        IntPtr p = IntPtr.Zero; if (getProc != null) { var b = System.Text.Encoding.ASCII.GetBytes(n + "\0"); fixed (byte* q = b) p = getProc(q); }
        if (p == IntPtr.Zero && !NativeLibrary.TryGetExport(lib, n, out p)) throw new Exception("OpenGL function missing: " + n); return p;
    }
    public static delegate* unmanaged<int, uint*, void> GenFramebuffers, GenRenderbuffers, GenTextures, GenVertexArrays, GenBuffers, DeleteFramebuffers, DeleteRenderbuffers, DeleteTextures;
    public static delegate* unmanaged<uint, uint, void> BindFramebuffer, BindRenderbuffer, BindTexture, BindBuffer, BlendFunc;
    public static delegate* unmanaged<uint, int, uint, int, int, void> RenderbufferStorageMultisample; public static delegate* unmanaged<uint, uint, uint, uint, void> FramebufferRenderbuffer; public static delegate* unmanaged<uint, uint, uint, uint, int, void> FramebufferTexture2D;
    public static delegate* unmanaged<int, int, int, int, int, int, int, int, uint, uint, void> BlitFramebuffer; public static delegate* unmanaged<uint, uint> CheckFramebufferStatus; public static delegate* unmanaged<uint, void> DrawBuffer, ReadBuffer, ActiveTexture, GenerateMipmap, Enable, Disable, CullFace, DepthFunc, UseProgram, BindVertexArray, EnableVertexAttribArray, Clear;
    public static delegate* unmanaged<uint, int, int, int, int, int, uint, uint, void*, void> TexImage2D; public static delegate* unmanaged<uint, uint, int, void> TexParameteri; public static delegate* unmanaged<int, int, int, int, void> Viewport; public static delegate* unmanaged<float, float, float, float, void> ClearColor; public static delegate* unmanaged<byte, void> DepthMask; public static delegate* unmanaged<byte, byte, byte, byte, void> ColorMask;
    public static delegate* unmanaged<uint, nint, void*, uint, void> BufferData; public static delegate* unmanaged<uint, int, uint, byte, int, void*, void> VertexAttribPointer; public static delegate* unmanaged<uint, int, uint, int, void*, void> VertexAttribIPointer; public static delegate* unmanaged<uint, uint, void> VertexAttribDivisor;
    public static delegate* unmanaged<uint, int, uint, void*, void> DrawElements; public static delegate* unmanaged<uint, int, int, void> DrawArrays; public static delegate* unmanaged<uint, int, int, int, void> DrawArraysInstanced;
    public static delegate* unmanaged<int, int, float*, void> Uniform4fv; public static delegate* unmanaged<int, int, void> Uniform1i; public static delegate* unmanaged<int, float, void> Uniform1f; public static delegate* unmanaged<int, float, float, float, void> Uniform3f; public static delegate* unmanaged<int, float, float, float, float, void> Uniform4f; public static delegate* unmanaged<uint, byte*, int> GetUniformLocation; public static delegate* unmanaged<uint> GetError; public static delegate* unmanaged<uint, int*, void> GetIntegerv; public static delegate* unmanaged<uint, uint, uint, uint, void> BlendFuncSeparate;
    public static delegate* unmanaged<void> Finish;

    public static void Init()
    {
        if (OperatingSystem.IsMacOS()) lib = NativeLibrary.Load("/System/Library/Frameworks/OpenGL.framework/OpenGL");
        else if (OperatingSystem.IsWindows()) { lib = NativeLibrary.Load("opengl32.dll"); getProc = (delegate* unmanaged<byte*, IntPtr>)NativeLibrary.GetExport(lib, "wglGetProcAddress"); }
        else { lib = NativeLibrary.Load("libGL.so.1"); getProc = (delegate* unmanaged<byte*, IntPtr>)NativeLibrary.GetExport(lib, "glXGetProcAddressARB"); }
        foreach (var f in typeof(GL).GetFields()) if (!f.IsLiteral && f.FieldType.IsFunctionPointer) f.SetValue(null, P("gl" + f.Name));
    }
    public static int Loc(uint prog, string n) { var b = System.Text.Encoding.ASCII.GetBytes(n + "\0"); fixed (byte* p = b) return GetUniformLocation(prog, p); }
    public static uint Gen(delegate* unmanaged<int, uint*, void> f) { uint x; f(1, &x); return x; }
}

/// <summary>A picture the game can draw into. Optionally smooth-edged (4x multisampled) and with depth.</summary>
unsafe class Target
{
    public int W, H; public uint Fbo, Tex, Depth, MsFbo; uint msC, msD; readonly bool ms, depth; readonly uint fmt;
    public Target(int w, int h, bool ms, bool depth, uint fmt = GL.RGBA16F) { W = w; H = h; this.ms = ms; this.depth = depth; this.fmt = fmt; Make(); }
    static uint Tx(int w, int h, uint fmt, uint f, uint ty, uint filter) { uint t = GL.Gen(GL.GenTextures); GL.BindTexture(GL.TEX2D, t); GL.TexImage2D(GL.TEX2D, 0, (int)fmt, w, h, 0, f, ty, null); GL.TexParameteri(GL.TEX2D, 0x2801, (int)filter); GL.TexParameteri(GL.TEX2D, 0x2800, (int)filter); GL.TexParameteri(GL.TEX2D, 0x2802, (int)GL.CLAMP); GL.TexParameteri(GL.TEX2D, 0x2803, (int)GL.CLAMP); return t; }
    void Make()
    {
        Tex = Tx(W, H, fmt, GL.RGBA, fmt == GL.RGBA8 ? GL.UBYTE : GL.HALF, GL.LINEAR); Fbo = GL.Gen(GL.GenFramebuffers); GL.BindFramebuffer(GL.FBO, Fbo); GL.FramebufferTexture2D(GL.FBO, GL.COLOR0, GL.TEX2D, Tex, 0);
        if (depth) { Depth = Tx(W, H, GL.DEPTH32F, GL.DEPTHC, GL.FLOAT, GL.NEAREST); GL.FramebufferTexture2D(GL.FBO, GL.DEPTHA, GL.TEX2D, Depth, 0); }
        Check(); if (!ms) { GL.BindFramebuffer(GL.FBO, 0); return; }
        uint Rb(uint f) { uint r = GL.Gen(GL.GenRenderbuffers); GL.BindRenderbuffer(GL.RBO, r); GL.RenderbufferStorageMultisample(GL.RBO, 4, f, W, H); return r; }
        msC = Rb(fmt); msD = Rb(GL.DEPTH32F); MsFbo = GL.Gen(GL.GenFramebuffers); GL.BindFramebuffer(GL.FBO, MsFbo); GL.FramebufferRenderbuffer(GL.FBO, GL.COLOR0, GL.RBO, msC); GL.FramebufferRenderbuffer(GL.FBO, GL.DEPTHA, GL.RBO, msD); Check(); GL.BindFramebuffer(GL.FBO, 0);
    }
    static void Check() { uint s = GL.CheckFramebufferStatus(GL.FBO); if (s != 0x8CD5) throw new Exception($"this graphics card refused a drawing target ({s:X})"); }
    public void Begin(float r = 0, float g = 0, float b = 0, float a = 0) { GL.BindFramebuffer(GL.FBO, ms ? MsFbo : Fbo); GL.Viewport(0, 0, W, H); GL.ClearColor(r, g, b, a); GL.Clear(GL.CBIT | (depth || ms ? GL.DBIT : 0)); }
    public void Bind() { GL.BindFramebuffer(GL.FBO, Fbo); GL.Viewport(0, 0, W, H); }
    /// <summary>Turns the multisampled picture into an ordinary texture.</summary>
    public void Resolve() { if (!ms) return; GL.BindFramebuffer(GL.READ, MsFbo); GL.BindFramebuffer(GL.DRAW, Fbo); GL.BlitFramebuffer(0, 0, W, H, 0, 0, W, H, GL.CBIT | (depth ? GL.DBIT : 0), GL.NEAREST); }
    public void Free() { void D(delegate* unmanaged<int, uint*, void> f, uint x) { if (x != 0) f(1, &x); } D(GL.DeleteFramebuffers, Fbo); D(GL.DeleteFramebuffers, MsFbo); D(GL.DeleteTextures, Tex); D(GL.DeleteTextures, Depth); D(GL.DeleteRenderbuffers, msC); D(GL.DeleteRenderbuffers, msD); }
}
