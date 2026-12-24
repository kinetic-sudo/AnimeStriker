using Raylib_cs;
using static Raylib_cs.Raylib;
namespace AnimeStriker;

/// <summary>Sound effects are synthesised at start-up. Music is too, unless you add assets/music/menu.mp3 or match.mp3 (.ogg and .wav also work).</summary>
static class Audio
{
    const int SR = 32000;
    static readonly Dictionary<string, Sound> bank = new();
    public static bool Muted, MusicOff; static bool ok; static float crowd = .3f, crowdTarget = .3f;

    static readonly Music?[] songs = new Music?[2]; static readonly float[] songVol = new float[2]; // 0 menu, 1 match
    static void LoadSongs()
    {
        string[] names = { "menu", "match" }; for (int i = 0; i < 2; i++) foreach (var ext in new[] { ".mp3", ".ogg", ".wav" })
        {
            var f = Path.Combine(AppContext.BaseDirectory, "assets", "music", names[i] + ext); if (songs[i] != null || !File.Exists(f)) continue; var m = LoadMusicStream(f); if (!IsMusicValid(m)) { Console.WriteLine($"Could not read {f}"); continue; }
            m.Looping = true; SetMusicVolume(m, 0); PlayMusicStream(m); songs[i] = m;
        }
    }
    public static string Songs => $"menu {(songs[0] == null ? "built-in" : "file")}, match {(songs[1] == null ? "none" : "file")}";
    public static void Init()
    {
        InitAudioDevice(); ok = IsAudioDeviceReady(); if (!ok) return;
        var r = new Random(5); float N() => (float)r.NextDouble() * 2 - 1;
        const float T = MathF.Tau; float S(float x) => MathF.Sin(x * T);
        Add("kick", .16f, t => (S(150 * t - 260 * t * t) * .9f + N() * .35f * MathF.Exp(-t * 90)) * MathF.Exp(-t * 26));
        Add("pass", .12f, t => (S(190 * t - 300 * t * t) * .6f + N() * .2f * MathF.Exp(-t * 110)) * MathF.Exp(-t * 34));
        Add("post", .6f, t => (S(820 * t) + .6f * S(1310 * t) + .4f * S(2290 * t)) * .4f * MathF.Exp(-t * 8));
        Add("catch", .15f, t => N() * MathF.Exp(-t * 40) * .5f + S(110 * t) * MathF.Exp(-t * 30) * .5f);
        Add("tackle", .28f, t => N() * .5f * MathF.Exp(-t * 14) * (1 - MathF.Exp(-t * 200)));
        float Wh(float t) => (S(2350 * t + .9f * S(38 * t) ) * .3f + S(2480 * t) * .16f) * MathF.Min(1, t * 60);
        Add("whistle", .45f, t => Wh(t) * MathF.Min(1, (.45f - t) * 30));
        Add("whistle3", 1.7f, t => { float u = t % .42f; bool last = t > .84f; if (last) u = t - .84f; float d = last ? .8f : .3f; return u < d ? Wh(u) * MathF.Min(1, (d - u) * 30) : 0; });
        Add("move", .06f, t => S(880 * t) * .25f * MathF.Exp(-t * 50));
        Add("ok", .2f, t => S((t < .06f ? 660 : 990) * t) * .3f * MathF.Exp(-t * 14));
        float ph = 0, lp = 0;
        Add("charge", 1.3f, t => { ph += (90 + 700 * t * t) / SR; lp += (N() - lp) * (.05f + .4f * t); return (S(ph) * .3f + lp * .5f) * MathF.Min(1, t * 6) * MathF.Min(1, (1.3f - t) * 12); });
        lp = 0;
        Add("boom", 1.2f, t => { lp += (N() - lp) * (.5f * MathF.Exp(-t * 4) + .02f); return MathF.Tanh((S(70 * t - 22 * t * t) * 1.2f + lp * 1.6f) * MathF.Exp(-t * 3.6f) * 1.4f) * .85f; });
        lp = 0; float lp2 = 0;
        Add("cheer", 3.4f, t => { lp += (N() - lp) * .22f; lp2 += (lp - lp2) * .03f; float e = MathF.Min(1, t * 5) * MathF.Min(1, (3.4f - t) * .7f); return (lp - lp2) * e * 1.2f * (.8f + .2f * S(5 * t)); });
        lp = lp2 = 0;
        Add("ooh", 1.3f, t => { lp += (N() - lp) * .09f; float e = MathF.Sin(MathF.PI * MathF.Min(1, t / 1.3f)); return lp * e * 1.6f; });
        // seamless crowd bed
        int n = SR * 4; var bed = new float[n + SR]; lp = lp2 = 0;
        for (int i = 0; i < bed.Length; i++) { lp += (N() - lp) * .11f; lp2 += (lp - lp2) * .012f; bed[i] = (lp - lp2) * (.85f + .15f * S(i / (float)SR * .5f)); }
        for (int i = 0; i < SR; i++) { float k = i / (float)SR; bed[i] = bed[i] * k + bed[n + i] * (1 - k); }
        bank["crowd"] = Make(bed.AsSpan(0, n).ToArray());
        bank["music"] = Make(Song()); SetSoundVolume(bank["music"], .32f); LoadSongs();
    }

    /// <summary>A 16-bar J-rock style loop on the classic IV-V-iii-vi progression.</summary>
    static float[] Song()
    {
        const float bpm = 150; float beat = 60 / bpm; int len = (int)(SR * beat * 64); var o = new float[len]; var r = new Random(2);
        float F(int m) => 440 * MathF.Pow(2, (m - 69) / 12f);
        void Note(float b, float d, int m, float v, int kind)
        {
            int s = (int)(b * beat * SR), n = (int)(d * beat * SR); float f = F(m), ph = 0, y = 0;
            for (int i = 0; i < n + 1500; i++)
            {
                float t = i / (float)SR; ph += f * (kind == 2 ? 1 + .004f * MathF.Sin(t * 36) * MathF.Min(1, t * 4) : 1) / SR; ph %= 1;
                float w = kind == 0 ? 2 * ph - 1 : kind == 1 ? (ph < .5f ? 1 : -1) * .7f : (ph < .3f ? 1 : -1) * .6f + (2 * ph - 1) * .3f;
                float e = MathF.Min(1, i / 60f) * (i > n ? 1 - (i - n) / 1500f : 1) * MathF.Exp(-t * (kind == 1 ? 7 : 2.2f));
                y += (w - y) * (kind == 0 ? .1f : .28f); o[(s + i) % len] += y * e * v;
            }
        }
        int[] root = { 41, 43, 40, 45 }; int[][] ch = { new[] { 65, 69, 72 }, new[] { 67, 71, 74 }, new[] { 64, 67, 71 }, new[] { 69, 72, 76 } };
        (float, float, int)[] mel = { (0,1.5f,76),(1.5f,.5f,77),(2,1,79),(3,1,76),(4,1.5f,74),(5.5f,.5f,76),(6,2,74),(8,1,71),(9,1,74),(10,1.5f,76),(11.5f,.5f,74),(12,3,72),(15,.5f,72),(15.5f,.5f,74),
            (16,1.5f,76),(17.5f,.5f,77),(18,1,79),(19,1,81),(20,1.5f,83),(21.5f,.5f,81),(22,2,79),(24,1,76),(25,1,79),(26,1,83),(27,1,79),(28,4,81) };
        for (int bar = 0; bar < 16; bar++)
        {
            int c = bar % 4; float b0 = bar * 4;
            for (int k = 0; k < 8; k++) Note(b0 + k * .5f, .42f, root[c] + (k % 4 == 3 ? 12 : 0), .42f, 0);
            for (int k = 0; k < 8; k++) if (k is 0 or 3 or 6 || bar >= 8) foreach (int m in ch[c]) Note(b0 + k * .5f, .3f, m, .07f, 1);
            for (int k = 0; k < 4; k++)
            {
                int s = (int)((b0 + k) * beat * SR); bool sn = k % 2 == 1;
                for (int i = 0; i < 5200; i++) { float t = i / (float)SR; o[(s + i) % len] += sn ? ((float)r.NextDouble() * 2 - 1) * MathF.Exp(-t * 24) * .32f : MathF.Sin(MathF.Tau * (120 * t - 260 * t * t)) * MathF.Exp(-t * 20) * .6f; }
                for (int h = 0; h < 2; h++) { int s2 = s + (int)(h * beat * .5f * SR); for (int i = 0; i < 1200; i++) o[(s2 + i) % len] += ((float)r.NextDouble() * 2 - 1) * MathF.Exp(-i / 260f) * .1f; }
            }
        }
        for (int rep = 0; rep < 2; rep++) foreach (var (b, d, m) in mel) Note(b + rep * 32, d * .92f, m - (rep == 0 ? 12 : 0), .3f, 2);
        for (int i = 0; i < len; i++) o[i] = MathF.Tanh(o[i] * .9f);
        return o;
    }

    static void Add(string id, float dur, Func<float, float> f)
    {
        var d = new float[(int)(dur * SR)]; for (int i = 0; i < d.Length; i++) d[i] = f(i / (float)SR);
        bank[id] = Make(d);
    }
    static Sound Make(float[] d)
    {
        using var ms = new MemoryStream(); using var w = new BinaryWriter(ms);
        w.Write("RIFF"u8); w.Write(36 + d.Length * 2); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(SR); w.Write(SR * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(d.Length * 2);
        foreach (float x in d) w.Write((short)(Math.Clamp(x, -1, 1) * 32000));
        var wave = LoadWaveFromMemory(".wav", ms.ToArray()); var s = LoadSoundFromWave(wave); UnloadWave(wave); return s;
    }

    public static void Play(string id, float vol = 1, float pitch = 1)
    {
        if (!ok || Muted) return; var s = bank[id]; SetSoundVolume(s, vol); SetSoundPitch(s, pitch); PlaySound(s);
    }
    public static void Excite(float level) => crowdTarget = MathF.Max(crowdTarget, level);
    public static void Update(float dt, bool music, float crowdBase)
    {
        if (!ok) return;
        crowdTarget += (crowdBase - crowdTarget) * MathF.Min(1, dt * .6f); crowd += (crowdTarget - crowd) * MathF.Min(1, dt * 3);
        var c = bank["crowd"]; SetSoundVolume(c, Muted ? 0 : crowd); if (!IsSoundPlaying(c)) PlaySound(c);
        for (int i = 0; i < 2; i++) if (songs[i] is { } g) // fade between the menu and match songs
        {
            float to = MusicOff || Muted || music != (i == 0) ? 0 : i == 0 ? .55f : .28f; songVol[i] += (to - songVol[i]) * MathF.Min(1, dt * 2.5f); SetMusicVolume(g, songVol[i]); UpdateMusicStream(g);
        }
        var m = bank["music"]; bool want = music && !MusicOff && !Muted && songs[0] == null;
        if (want && !IsSoundPlaying(m)) PlaySound(m); if (!want && IsSoundPlaying(m)) StopSound(m);
    }
}
