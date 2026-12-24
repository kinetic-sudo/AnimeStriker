using Raylib_cs;
using static AnimeStriker.Gfx;
namespace AnimeStriker;

enum Element { Wind, Fire, Thunder, Ice, Shadow, Tide }
enum Gear { None, Scarf, Patch }
enum Hair { Spiky, Swept, Long, Curly, Tail, Buzz }

/// <summary>One footballer. Stats run from 0 to 1.</summary>
class PlayerDef
{
    public string Name; public int Number; public Hair Hair; public Color HairCol, Eye, Skin;
    public float Speed, Shot, Tech, Def; public bool Band; public Gear Gear;
}
class TeamDef
{
    public string Name, Short, Special, SpecialJp, Motto; public Element El;
    public Color Kit, Trim, Shorts, Sock, GkKit, Glow;
    public PlayerDef[] Squad; // 0 keeper, 1-4 defenders, 5-7 midfield, 8-9 wingers, 10 striker (captain)
}

/// <summary>Edit this file to rename players, change kits, or make your own team.</summary>
static class Data
{
    static readonly Color Fair = C(255, 224, 196), Tan = C(240, 190, 150), Brown = C(186, 125, 88), Deep = C(128, 80, 58);

    static PlayerDef P(string n, int no, Hair h, Color hc, Color eye, Color skin, float sp, float sh, float te, float de, bool band = false, Gear gear = Gear.None) =>
        new() { Name = n, Number = no, Hair = h, HairCol = hc, Eye = eye, Skin = skin, Speed = sp, Shot = sh, Tech = te, Def = de, Band = band, Gear = gear };

    public static readonly TeamDef[] Teams =
    {
        new() { Name = "SORA FC", Short = "SOR", Special = "GALE PIERCER", SpecialJp = "疾風一閃", El = Element.Wind, Motto = "Fast feet, faster wind",
            Kit = C(38,120,235), Trim = C(255,255,255), Shorts = C(245,248,255), Sock = C(38,120,235), GkKit = C(255,170,40), Glow = C(120,255,225),
            Squad = new[] {
                P("GOTO", 1, Hair.Buzz, C(60,50,60), C(90,60,40), Tan, .5f,.3f,.5f,.8f),
                P("TARO", 2, Hair.Buzz, C(60,46,50), C(90,70,50), Tan, .75f,.4f,.55f,.75f),
                P("ISHII", 4, Hair.Swept, C(90,60,50), C(80,120,60), Fair, .6f,.4f,.5f,.8f),
                P("KABIR", 5, Hair.Curly, C(40,30,40), C(110,60,30), Brown, .65f,.4f,.55f,.8f),
                P("LEON", 3, Hair.Tail, C(180,120,70), C(80,130,90), Fair, .75f,.45f,.6f,.72f),
                P("OSAMU", 6, Hair.Swept, C(56,60,80), C(80,90,120), Fair, .65f,.55f,.7f,.75f),
                P("RIKU", 7, Hair.Long, C(150,205,255), C(60,120,220), Fair, .85f,.6f,.7f,.5f),
                P("ARJUN", 8, Hair.Spiky, C(50,35,45), C(200,110,30), Brown, .75f,.7f,.85f,.6f),
                P("NIKHIL", 9, Hair.Curly, C(36,28,36), C(120,80,40), Brown, .85f,.7f,.7f,.4f),
                P("MINATO", 11, Hair.Tail, C(235,200,110), C(60,160,110), Fair, .9f,.6f,.75f,.4f),
                P("HAYATE", 10, Hair.Spiky, C(40,95,215), C(40,190,235), Fair, .95f,.9f,.9f,.4f, true) } },
        new() { Name = "HOMURA SC", Short = "HOM", Special = "CRIMSON COMET", SpecialJp = "紅蓮一閃", El = Element.Fire, Motto = "Burn until the whistle",
            Kit = C(222,40,48), Trim = C(30,24,34), Shorts = C(34,28,40), Sock = C(222,40,48), GkKit = C(90,200,90), Glow = C(255,130,40),
            Squad = new[] {
                P("BANDO", 1, Hair.Curly, C(110,50,40), C(90,60,40), Tan, .5f,.4f,.4f,.85f),
                P("GENJI", 2, Hair.Swept, C(90,40,40), C(120,60,40), Tan, .65f,.45f,.5f,.82f),
                P("ODA", 3, Hair.Buzz, C(50,40,50), C(70,60,60), Tan, .55f,.5f,.45f,.9f),
                P("KOFI", 5, Hair.Buzz, C(30,24,30), C(110,60,30), Deep, .75f,.5f,.55f,.85f),
                P("MARCO", 4, Hair.Curly, C(70,46,40), C(90,110,60), Tan, .6f,.45f,.5f,.86f),
                P("IKKI", 7, Hair.Tail, C(200,80,50), C(190,90,40), Fair, .75f,.7f,.65f,.6f),
                P("SHIN", 6, Hair.Swept, C(240,130,50), C(220,90,40), Fair, .7f,.75f,.65f,.65f),
                P("RAZA", 8, Hair.Long, C(60,36,40), C(150,80,40), Brown, .7f,.75f,.7f,.6f),
                P("SURAJ", 10, Hair.Spiky, C(40,30,36), C(170,90,40), Brown, .85f,.75f,.75f,.45f),
                P("TETSU", 11, Hair.Spiky, C(250,215,120), C(200,70,50), Fair, .8f,.75f,.6f,.5f),
                P("KAGURA", 9, Hair.Spiky, C(215,45,40), C(255,150,30), Tan, .85f,1f,.75f,.5f) } },
        new() { Name = "NARUKAMI UTD", Short = "NAR", Special = "THUNDER LANCE", SpecialJp = "雷槍一閃", El = Element.Thunder, Motto = "Strike once, strike first",
            Kit = C(250,205,40), Trim = C(40,34,70), Shorts = C(44,38,78), Sock = C(250,205,40), GkKit = C(200,205,220), Glow = C(200,140,255),
            Squad = new[] {
                P("ENDO", 1, Hair.Tail, C(70,60,90), C(90,80,160), Fair, .55f,.3f,.5f,.85f),
                P("HIRO", 3, Hair.Buzz, C(80,70,60), C(90,80,60), Fair, .72f,.4f,.55f,.76f),
                P("MORI", 2, Hair.Curly, C(120,80,60), C(80,120,60), Tan, .7f,.4f,.55f,.75f),
                P("DIEGO", 4, Hair.Swept, C(50,36,40), C(110,60,30), Tan, .7f,.45f,.6f,.8f),
                P("AMAR", 5, Hair.Long, C(40,34,46), C(120,90,50), Brown, .68f,.45f,.6f,.8f),
                P("KAZUYA", 6, Hair.Swept, C(90,90,130), C(100,90,190), Fair, .7f,.6f,.75f,.65f),
                P("YUTO", 7, Hair.Spiky, C(170,130,230), C(140,80,210), Fair, .8f,.65f,.8f,.5f),
                P("VIKRAM", 10, Hair.Tail, C(36,30,44), C(170,120,40), Brown, .75f,.75f,.9f,.55f),
                P("TEO", 8, Hair.Curly, C(90,60,40), C(90,120,70), Tan, .86f,.7f,.72f,.42f),
                P("LUCA", 11, Hair.Long, C(245,225,150), C(80,160,220), Fair, .85f,.65f,.75f,.45f),
                P("RAIDEN", 9, Hair.Swept, C(245,220,80), C(160,90,240), Fair, .92f,.92f,.85f,.45f) } },
        new() { Name = "YUKIHANA", Short = "YUK", Special = "GLACIER BLOOM", SpecialJp = "氷華一閃", El = Element.Ice, Motto = "Cold heads win matches",
            Kit = C(240,246,255), Trim = C(100,80,200), Shorts = C(100,80,200), Sock = C(240,246,255), GkKit = C(240,110,150), Glow = C(150,220,255),
            Squad = new[] {
                P("SHIRO", 1, Hair.Long, C(235,240,250), C(100,140,200), Fair, .55f,.3f,.6f,.95f),
                P("ROHAN", 2, Hair.Tail, C(44,38,50), C(110,90,60), Brown, .72f,.45f,.65f,.8f),
                P("NEIL", 3, Hair.Swept, C(120,90,70), C(80,130,170), Fair, .65f,.45f,.6f,.85f),
                P("KENTA", 5, Hair.Buzz, C(70,80,110), C(80,80,110), Tan, .6f,.45f,.6f,.9f),
                P("EIRIK", 4, Hair.Long, C(230,215,170), C(100,150,200), Fair, .66f,.45f,.6f,.84f),
                P("YUMA", 7, Hair.Swept, C(120,140,180), C(90,130,190), Fair, .72f,.6f,.8f,.65f),
                P("AOI", 6, Hair.Tail, C(100,130,210), C(90,120,220), Fair, .75f,.6f,.85f,.65f),
                P("DEV", 8, Hair.Spiky, C(40,34,50), C(90,160,200), Brown, .75f,.7f,.85f,.65f),
                P("JUN", 9, Hair.Spiky, C(150,170,220), C(110,120,220), Tan, .85f,.72f,.75f,.45f),
                P("SAM", 11, Hair.Curly, C(200,120,70), C(90,150,110), Fair, .8f,.7f,.75f,.55f),
                P("FUYUKI", 10, Hair.Long, C(190,215,250), C(110,90,230), Fair, .88f,.92f,.95f,.55f) } },
        // a mountain-monastery club: night kits, long scarves, silent passing
        new() { Name = "TSUKIKAGE", Short = "TSU", Special = "ECLIPSE STEP", SpecialJp = "月影一閃", El = Element.Shadow, Motto = "Seen only after the goal",
            Kit = C(58,44,104), Trim = C(140,240,200), Shorts = C(34,28,58), Sock = C(58,44,104), GkKit = C(230,120,90), Glow = C(140,240,200),
            Squad = new[] {
                P("IWAO", 1, Hair.Buzz, C(70,64,80), C(100,90,120), Tan, .55f,.3f,.55f,.88f),
                P("SAYO", 2, Hair.Tail, C(60,70,60), C(90,150,110), Fair, .82f,.4f,.65f,.74f, gear: Gear.Scarf),
                P("GORO", 4, Hair.Curly, C(80,60,60), C(110,80,60), Tan, .6f,.4f,.5f,.86f),
                P("ZAIN", 5, Hair.Swept, C(40,34,44), C(130,90,50), Brown, .68f,.45f,.6f,.82f),
                P("NAGI", 3, Hair.Long, C(110,120,150), C(100,140,170), Fair, .84f,.45f,.65f,.7f),
                P("TOMA", 6, Hair.Swept, C(120,90,70), C(120,100,70), Fair, .7f,.55f,.8f,.68f),
                P("ISHAN", 8, Hair.Curly, C(38,32,44), C(140,100,60), Brown, .76f,.65f,.88f,.58f, gear: Gear.Scarf),
                P("REI", 14, Hair.Long, C(70,60,110), C(150,120,210), Fair, .78f,.62f,.84f,.55f),
                P("KOJI", 7, Hair.Spiky, C(90,80,70), C(150,110,60), Tan, .92f,.65f,.74f,.42f),
                P("MIKA", 11, Hair.Tail, C(170,110,130), C(170,90,130), Fair, .94f,.64f,.78f,.4f),
                P("SHION", 13, Hair.Tail, C(150,44,104), C(120,230,190), Tan, 1f,.84f,.94f,.42f, gear: Gear.Scarf) } },
        // a harbour-town club of sailors and dock workers
        new() { Name = "SANGO ROVERS", Short = "SAN", Special = "MAELSTROM DRIVE", SpecialJp = "海嵐一閃", El = Element.Tide, Motto = "No storm, no story",
            Kit = C(20,140,146), Trim = C(255,130,104), Shorts = C(248,240,222), Sock = C(20,140,146), GkKit = C(245,215,90), Glow = C(90,225,240),
            Squad = new[] {
                P("BRAM", 1, Hair.Buzz, C(150,90,60), C(90,120,130), Fair, .5f,.4f,.45f,.9f),
                P("TIAGO", 2, Hair.Curly, C(50,36,36), C(110,70,40), Brown, .76f,.45f,.6f,.76f),
                P("OKORO", 5, Hair.Buzz, C(28,24,30), C(100,60,40), Deep, .66f,.5f,.5f,.92f),
                P("HANK", 4, Hair.Long, C(200,170,110), C(90,140,170), Fair, .56f,.5f,.5f,.9f),
                P("JAYA", 3, Hair.Tail, C(44,34,42), C(120,80,50), Brown, .78f,.45f,.64f,.72f),
                P("KAITO", 6, Hair.Swept, C(60,80,110), C(70,130,170), Tan, .68f,.66f,.68f,.72f),
                P("ELIO", 8, Hair.Curly, C(140,80,50), C(110,140,80), Tan, .74f,.72f,.76f,.6f),
                P("NOOR", 18, Hair.Swept, C(40,30,40), C(130,90,50), Brown, .74f,.68f,.82f,.56f),
                P("PIPPA", 7, Hair.Tail, C(230,150,80), C(80,170,150), Fair, .9f,.68f,.72f,.42f),
                P("SEFA", 11, Hair.Spiky, C(34,28,36), C(100,70,50), Brown, .86f,.76f,.7f,.48f),
                P("MARISOL", 21, Hair.Long, C(232,104,84), C(60,190,180), Deep, .84f,.98f,.82f,.55f, gear: Gear.Patch) } },
    };
}
