using Raylib_cs;
using static AnimeStriker.Gfx;
namespace AnimeStriker;

enum Element { Wind, Fire, Thunder, Ice }
enum Hair { Spiky, Swept, Long, Curly, Tail, Buzz }

/// <summary>One footballer. Stats run from 0 to 1.</summary>
class PlayerDef
{
    public string Name; public int Number; public Hair Hair; public Color HairCol, Eye, Skin;
    public float Speed, Shot, Tech, Def; public bool Band;
}
class TeamDef
{
    public string Name, Short, Special, SpecialJp, Motto; public Element El;
    public Color Kit, Trim, Shorts, Sock, GkKit, Glow;
    public PlayerDef[] Squad; // 0 keeper, 1-2 defenders, 3-5 midfield, 6 striker (captain)
}

/// <summary>Edit this file to rename players, change kits, or make your own team.</summary>
static class Data
{
    static readonly Color Fair = C(255, 224, 196), Tan = C(240, 190, 150), Brown = C(186, 125, 88), Deep = C(128, 80, 58);

    static PlayerDef P(string n, int no, Hair h, Color hc, Color eye, Color skin, float sp, float sh, float te, float de, bool band = false) =>
        new() { Name = n, Number = no, Hair = h, HairCol = hc, Eye = eye, Skin = skin, Speed = sp, Shot = sh, Tech = te, Def = de, Band = band };

    public static readonly TeamDef[] Teams =
    {
        new() { Name = "SORA FC", Short = "SOR", Special = "GALE PIERCER", SpecialJp = "疾風一閃", El = Element.Wind, Motto = "Fast feet, faster wind",
            Kit = C(38,120,235), Trim = C(255,255,255), Shorts = C(245,248,255), Sock = C(38,120,235), GkKit = C(255,170,40), Glow = C(120,255,225),
            Squad = new[] {
                P("GOTO", 1, Hair.Buzz, C(60,50,60), C(90,60,40), Tan, .5f,.3f,.5f,.8f),
                P("ISHII", 4, Hair.Swept, C(90,60,50), C(80,120,60), Fair, .6f,.4f,.5f,.8f),
                P("KABIR", 5, Hair.Curly, C(40,30,40), C(110,60,30), Brown, .65f,.4f,.55f,.8f),
                P("RIKU", 7, Hair.Long, C(150,205,255), C(60,120,220), Fair, .85f,.6f,.7f,.5f),
                P("ARJUN", 8, Hair.Spiky, C(50,35,45), C(200,110,30), Brown, .75f,.7f,.85f,.6f),
                P("MINATO", 11, Hair.Tail, C(235,200,110), C(60,160,110), Fair, .9f,.6f,.75f,.4f),
                P("HAYATE", 10, Hair.Spiky, C(40,95,215), C(40,190,235), Fair, .95f,.9f,.9f,.4f, true) } },
        new() { Name = "HOMURA SC", Short = "HOM", Special = "CRIMSON COMET", SpecialJp = "紅蓮一閃", El = Element.Fire, Motto = "Burn until the whistle",
            Kit = C(222,40,48), Trim = C(30,24,34), Shorts = C(34,28,40), Sock = C(222,40,48), GkKit = C(90,200,90), Glow = C(255,130,40),
            Squad = new[] {
                P("BANDO", 1, Hair.Curly, C(110,50,40), C(90,60,40), Tan, .5f,.4f,.4f,.85f),
                P("ODA", 3, Hair.Buzz, C(50,40,50), C(70,60,60), Tan, .55f,.5f,.45f,.9f),
                P("KOFI", 5, Hair.Buzz, C(30,24,30), C(110,60,30), Deep, .75f,.5f,.55f,.85f),
                P("SHIN", 6, Hair.Swept, C(240,130,50), C(220,90,40), Fair, .7f,.75f,.65f,.65f),
                P("RAZA", 8, Hair.Long, C(60,36,40), C(150,80,40), Brown, .7f,.75f,.7f,.6f),
                P("TETSU", 11, Hair.Spiky, C(250,215,120), C(200,70,50), Fair, .8f,.75f,.6f,.5f),
                P("KAGURA", 9, Hair.Spiky, C(215,45,40), C(255,150,30), Tan, .85f,1f,.75f,.5f) } },
        new() { Name = "NARUKAMI UTD", Short = "NAR", Special = "THUNDER LANCE", SpecialJp = "雷槍一閃", El = Element.Thunder, Motto = "Strike once, strike first",
            Kit = C(250,205,40), Trim = C(40,34,70), Shorts = C(44,38,78), Sock = C(250,205,40), GkKit = C(200,205,220), Glow = C(200,140,255),
            Squad = new[] {
                P("ENDO", 1, Hair.Tail, C(70,60,90), C(90,80,160), Fair, .55f,.3f,.5f,.85f),
                P("MORI", 2, Hair.Curly, C(120,80,60), C(80,120,60), Tan, .7f,.4f,.55f,.75f),
                P("DIEGO", 4, Hair.Swept, C(50,36,40), C(110,60,30), Tan, .7f,.45f,.6f,.8f),
                P("YUTO", 7, Hair.Spiky, C(170,130,230), C(140,80,210), Fair, .8f,.65f,.8f,.5f),
                P("VIKRAM", 10, Hair.Tail, C(36,30,44), C(170,120,40), Brown, .75f,.75f,.9f,.55f),
                P("LUCA", 11, Hair.Long, C(245,225,150), C(80,160,220), Fair, .85f,.65f,.75f,.45f),
                P("RAIDEN", 9, Hair.Swept, C(245,220,80), C(160,90,240), Fair, .92f,.92f,.85f,.45f) } },
        new() { Name = "YUKIHANA", Short = "YUK", Special = "GLACIER BLOOM", SpecialJp = "氷華一閃", El = Element.Ice, Motto = "Cold heads win matches",
            Kit = C(240,246,255), Trim = C(100,80,200), Shorts = C(100,80,200), Sock = C(240,246,255), GkKit = C(240,110,150), Glow = C(150,220,255),
            Squad = new[] {
                P("SHIRO", 1, Hair.Long, C(235,240,250), C(100,140,200), Fair, .55f,.3f,.6f,.95f),
                P("NEIL", 3, Hair.Swept, C(120,90,70), C(80,130,170), Fair, .65f,.45f,.6f,.85f),
                P("KENTA", 5, Hair.Buzz, C(70,80,110), C(80,80,110), Tan, .6f,.45f,.6f,.9f),
                P("AOI", 6, Hair.Tail, C(100,130,210), C(90,120,220), Fair, .75f,.6f,.85f,.65f),
                P("DEV", 8, Hair.Spiky, C(40,34,50), C(90,160,200), Brown, .75f,.7f,.85f,.65f),
                P("SAM", 11, Hair.Curly, C(200,120,70), C(90,150,110), Fair, .8f,.7f,.75f,.55f),
                P("FUYUKI", 10, Hair.Long, C(190,215,250), C(110,90,230), Fair, .88f,.92f,.95f,.55f) } },
    };
}
