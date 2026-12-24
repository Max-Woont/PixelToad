using System.Drawing.Imaging;

namespace PixelToad;

internal enum ToadPose
{
    Idle1,
    Idle2,
    BlinkHalf,
    BlinkClosed,
    Happy,
    Scratch1,
    Scratch2,
    Crouch,
    JumpUp,
    JumpFall,
    Land,
    Alert,
    AttackOpen,
    Dragged1,
    Dragged2,
    TongueHang1,
    TongueHang2,
    TongueOrbit45,
    TongueOrbit90,
    TongueOrbit135,
    TongueOrbit180,
    WallSlide,
    CeilingSplat,
    YawnStart,
    YawnBig
}

internal enum ToadPalette
{
    ClassicGreen,
    SwampToad,
    FireBellied,
    DesertSand,
    GoldenToad
}

internal static class SpriteArt
{
    public const int Width = 24;
    public const int Height = 20;

    // Mouth origin in right-facing sprite pixel coordinates
    public const float MouthX = 18.5f;
    public const float MouthY = 10.5f;

    private static Dictionary<char, Color> MakePalette(
        Color outline, Color body, Color light, Color highlight, Color shadow, Color wart,
        Color belly, Color bellyShadow, Color sclera, Color pupil, Color glint, Color cheek) => new()
    {
        ['.'] = Color.FromArgb(0, 0, 0, 0),
        ['K'] = outline,
        ['G'] = body,
        ['L'] = light,
        ['H'] = highlight,
        ['D'] = shadow,
        ['W'] = wart,
        ['B'] = belly,
        ['S'] = bellyShadow,
        ['E'] = sclera,
        ['P'] = pupil,
        ['Q'] = glint,
        ['C'] = cheek,
        ['M'] = Color.FromArgb(255, 126, 28, 54),    // Open mouth dark interior
        ['R'] = Color.FromArgb(255, 206, 64, 102),   // Open mouth inner pink
        ['T'] = Color.FromArgb(255, 246, 102, 148),  // Tongue pink
        ['X'] = Color.FromArgb(255, 255, 244, 168),  // Scratch / motion sparkle
    };

    private static readonly Dictionary<ToadPalette, Dictionary<char, Color>> Palettes = new()
    {
        // Classic bright emerald pixel frog/toad
        [ToadPalette.ClassicGreen] = MakePalette(
            outline:     Color.FromArgb(255, 22, 38, 24),
            body:        Color.FromArgb(255, 76, 166, 62),
            light:       Color.FromArgb(255, 122, 212, 86),
            highlight:   Color.FromArgb(255, 166, 236, 118),
            shadow:      Color.FromArgb(255, 45, 108, 43),
            wart:        Color.FromArgb(255, 58, 132, 50),
            belly:       Color.FromArgb(255, 230, 242, 174),
            bellyShadow: Color.FromArgb(255, 188, 212, 126),
            sclera:      Color.FromArgb(255, 248, 252, 242),
            pupil:       Color.FromArgb(255, 20, 28, 22),
            glint:       Color.FromArgb(255, 255, 255, 255),
            cheek:       Color.FromArgb(255, 242, 126, 152)),

        // Swamp Toad (Bufo bufo) — earthy olive-brown, bumpy warts, oatmeal belly, copper-gold eyes!
        [ToadPalette.SwampToad] = MakePalette(
            outline:     Color.FromArgb(255, 38, 30, 20),
            body:        Color.FromArgb(255, 124, 106, 74),
            light:       Color.FromArgb(255, 164, 144, 104),
            highlight:   Color.FromArgb(255, 198, 180, 136),
            shadow:      Color.FromArgb(255, 78, 64, 42),
            wart:        Color.FromArgb(255, 92, 74, 48),
            belly:       Color.FromArgb(255, 226, 218, 188),
            bellyShadow: Color.FromArgb(255, 180, 168, 138),
            sclera:      Color.FromArgb(255, 238, 156, 62),   // Iconic Bufo bufo copper-amber iris!
            pupil:       Color.FromArgb(255, 22, 18, 16),
            glint:       Color.FromArgb(255, 255, 248, 228),
            cheek:       Color.FromArgb(255, 182, 124, 96)),

        // Fire-Bellied Toad (Bombina) — mossy swamp back + striking fiery orange-red belly!
        [ToadPalette.FireBellied] = MakePalette(
            outline:     Color.FromArgb(255, 24, 34, 24),
            body:        Color.FromArgb(255, 72, 110, 64),
            light:       Color.FromArgb(255, 106, 152, 88),
            highlight:   Color.FromArgb(255, 144, 188, 114),
            shadow:      Color.FromArgb(255, 42, 68, 38),
            wart:        Color.FromArgb(255, 36, 56, 34),
            belly:       Color.FromArgb(255, 242, 100, 44),   // Bright fire belly!
            bellyShadow: Color.FromArgb(255, 192, 58, 28),
            sclera:      Color.FromArgb(255, 246, 240, 210),
            pupil:       Color.FromArgb(255, 20, 22, 20),
            glint:       Color.FromArgb(255, 255, 255, 255),
            cheek:       Color.FromArgb(255, 232, 112, 72)),

        // Desert Sand Toad — warm ochre/sandstone back, pale dune belly, golden eyes
        [ToadPalette.DesertSand] = MakePalette(
            outline:     Color.FromArgb(255, 50, 36, 22),
            body:        Color.FromArgb(255, 194, 156, 104),
            light:       Color.FromArgb(255, 224, 190, 136),
            highlight:   Color.FromArgb(255, 244, 218, 174),
            shadow:      Color.FromArgb(255, 138, 102, 62),
            wart:        Color.FromArgb(255, 156, 116, 70),
            belly:       Color.FromArgb(255, 246, 236, 212),
            bellyShadow: Color.FromArgb(255, 214, 198, 162),
            sclera:      Color.FromArgb(255, 246, 220, 116),
            pupil:       Color.FromArgb(255, 28, 22, 16),
            glint:       Color.FromArgb(255, 255, 255, 255),
            cheek:       Color.FromArgb(255, 230, 142, 112)),

        // Golden Toad (Incilius periglenes) — vibrant golden-amber toad
        [ToadPalette.GoldenToad] = MakePalette(
            outline:     Color.FromArgb(255, 58, 30, 12),
            body:        Color.FromArgb(255, 236, 142, 36),
            light:       Color.FromArgb(255, 252, 184, 60),
            highlight:   Color.FromArgb(255, 255, 224, 120),
            shadow:      Color.FromArgb(255, 184, 90, 20),
            wart:        Color.FromArgb(255, 204, 108, 24),
            belly:       Color.FromArgb(255, 255, 240, 180),
            bellyShadow: Color.FromArgb(255, 230, 200, 118),
            sclera:      Color.FromArgb(255, 255, 252, 240),
            pupil:       Color.FromArgb(255, 32, 18, 12),
            glint:       Color.FromArgb(255, 255, 255, 255),
            cheek:       Color.FromArgb(255, 244, 110, 110)),
    };

    private static readonly Dictionary<ToadPose, string[]> RawSprites = new()
    {
        [ToadPose.Idle1] = new[]
        {
            "........................", // 00
            "........................", // 01
            "........KKK...KKK.......", // 02
            ".......KLLLK.KLLLK......", // 03
            ".......KEQPKKKEQPK......", // 04
            ".......KEPPKGKEPPK......", // 05
            "......KGLKKGLGKKLGGK....", // 06
            ".....KHLGGGGGGGGGGGLK...", // 07
            "....KHLGWGGLGGCCGGGGGK..", // 08
            "....KLGGGGGGGGGGKKKKK...", // 09
            "...KGGGWGGGGGGGBBBBBK...", // 10
            "...KGGGGGGGGGDGBBBBBK...", // 11
            "...KGGDDGGGGDGBBBBBBK...", // 12
            "...KGDDGGDDGGBBBBBBGK...", // 13
            "...KGDGGGDGGBBBBSBGGK...", // 14
            "....KDDGGDDKBBBSSKGGK...", // 15
            "....KGGGGDDKKSSSKGDGK...", // 16
            "...KKDDGDDKK.KKKKKDDKK..", // 17
            "...KKKKKKK......KKKKK...", // 18
            "........................", // 19
        },

        [ToadPose.Idle2] = new[]
        {
            "........................", // 00
            "........................", // 01
            "........KKK...KKK.......", // 02
            ".......KLLLK.KLLLK......", // 03
            ".......KEQPKKKEQPK......", // 04
            ".......KEPPKGKEPPK......", // 05
            "......KGLKKGLGKKLGGK....", // 06
            ".....KHLGGGGGGGGGGGLK...", // 07
            "....KHLGWGGLGGCCGGGGGK..", // 08
            "....KLGGGGGGGGGGKKKKK...", // 09
            "...KGGGWGGGGGGGBBBBBBK..", // 10
            "...KGGGGGGGGGDGBBBBBBK..", // 11
            "...KGGDDGGGGDGBBBBBBBK..", // 12
            "...KGDDGGDDGGBBBBBBBGK..", // 13
            "...KGDGGGDGGBBBBSBGGK...", // 14
            "....KDDGGDDKBBBSSKGGK...", // 15
            "....KGGGGDDKKSSSKGDGK...", // 16
            "...KKDDGDDKK.KKKKKDDKK..", // 17
            "...KKKKKKK......KKKKK...", // 18
            "........................", // 19
        },

        [ToadPose.BlinkHalf] = new[]
        {
            "........................", // 00
            "........................", // 01
            "........KKK...KKK.......", // 02
            ".......KLLLK.KLLLK......", // 03
            ".......KGGGKKKGGGK......", // 04
            ".......KEPPKGKEPPK......", // 05
            "......KGLKKGLGKKLGGK....", // 06
            ".....KHLGGGGGGGGGGGLK...", // 07
            "....KHLGWGGLGGCCGGGGGK..", // 08
            "....KLGGGGGGGGGGKKKKK...", // 09
            "...KGGGWGGGGGGGBBBBBK...", // 10
            "...KGGGGGGGGGDGBBBBBK...", // 11
            "...KGGDDGGGGDGBBBBBBK...", // 12
            "...KGDDGGDDGGBBBBBBGK...", // 13
            "...KGDGGGDGGBBBBSBGGK...", // 14
            "....KDDGGDDKBBBSSKGGK...", // 15
            "....KGGGGDDKKSSSKGDGK...", // 16
            "...KKDDGDDKK.KKKKKDDKK..", // 17
            "...KKKKKKK......KKKKK...", // 18
            "........................", // 19
        },

        [ToadPose.BlinkClosed] = new[]
        {
            "........................", // 00
            "........................", // 01
            "........KKK...KKK.......", // 02
            ".......KLLLK.KLLLK......", // 03
            ".......KGGGKKKGGGK......", // 04
            ".......KKKKKGKKKKK......", // 05
            "......KGLGGGLGGGLGGK....", // 06
            ".....KHLGGGGGGGGGGGLK...", // 07
            "....KHLGWGGLGGCCGGGGGK..", // 08
            "....KLGGGGGGGGGGKKKKK...", // 09
            "...KGGGWGGGGGGGBBBBBK...", // 10
            "...KGGGGGGGGGDGBBBBBK...", // 11
            "...KGGDDGGGGDGBBBBBBK...", // 12
            "...KGDDGGDDGGBBBBBBGK...", // 13
            "...KGDGGGDGGBBBBSBGGK...", // 14
            "....KDDGGDDKBBBSSKGGK...", // 15
            "....KGGGGDDKKSSSKGDGK...", // 16
            "...KKDDGDDKK.KKKKKDDKK..", // 17
            "...KKKKKKK......KKKKK...", // 18
            "........................", // 19
        },

        [ToadPose.Happy] = new[]
        {
            "........................", // 00
            "........................", // 01
            "........KKK...KKK.......", // 02
            ".......KLLLK.KLLLK......", // 03
            ".......KLKLKKKLKLK......", // 04
            ".......KKHKKGKKHKK......", // 05
            "......KGLGGGLGGGLGGK....", // 06
            ".....KHLGGGGGGGGGGGLK...", // 07
            "....KHLGWGGLGGCCGGGGGK..", // 08
            "....KLGGGGGGGGGKKKKKK...", // 09
            "...KGGGWGGGGGGGBBBBBBK..", // 10
            "...KGGGGGGGGGDGBBBBBBK..", // 11
            "...KGGDDGGGGDGBBBBBBK...", // 12
            "...KGDDGGDDGGBBBBBBGK...", // 13
            "...KGDGGGDGGBBBBSBGGK...", // 14
            "....KDDGGDDKBBBSSKGGK...", // 15
            "....KGGGGDDKKSSSKGDGK...", // 16
            "...KKDDGDDKK.KKKKKDDKK..", // 17
            "...KKKKKKK......KKKKK...", // 18
            "........................", // 19
        },

        [ToadPose.Scratch1] = new[]
        {
            "............X....X......", // 00
            "..............KKKK......", // 01
            "........KKK..KLLLKK.....", // 02
            ".......KLLLK.KGGGLKK....", // 03
            ".......KGGGKKKGGGKGGK...", // 04
            ".......KKKKKGKKKK.KGGK..", // 05
            "......KGLGGGLGGGLKKGGK..", // 06
            ".....KHLGGGGGGGGGGKGGK..", // 07
            "....KHLGWGGLGGCCGGKGGK..", // 08
            "....KLGGGGGGGGGGKKKGGK..", // 09
            "...KGGGWGGGGGGGBBBKGGK..", // 10
            "...KGGGGGGGGGDGBBBKGGK..", // 11
            "...KGGDDGGGGDGBBBBKGGK..", // 12
            "...KGDDGGDDGGBBBBBKGGK..", // 13
            "...KGDGGGDGGBBBBSBGGK...", // 14
            "....KDDGGDDKBBBSSKGGK...", // 15
            "....KGGGGDDKKSSSKGDK....", // 16
            "...KKDDGDDKK.KKKKKK.....", // 17
            "...KKKKKKK..............", // 18
            "........................", // 19
        },

        [ToadPose.Scratch2] = new[]
        {
            "...........X............", // 00
            "............KKKK..X.....", // 01
            "........KKKKLLLKK.......", // 02
            ".......KLLLKKGGGLKK.....", // 03
            ".......KGGGKKKGGGKGGK...", // 04
            ".......KKKKKGKKKK.KGGK..", // 05
            "......KGLGGGLGGGLKKGGK..", // 06
            ".....KHLGGGGGGGGGGKGGK..", // 07
            "....KHLGWGGLGGCCGGKGGK..", // 08
            "....KLGGGGGGGGGGKKKGGK..", // 09
            "...KGGGWGGGGGGGBBBKGGK..", // 10
            "...KGGGGGGGGGDGBBBKGGK..", // 11
            "...KGGDDGGGGDGBBBBKGGK..", // 12
            "...KGDDGGDDGGBBBBBKGGK..", // 13
            "...KGDGGGDGGBBBBSBGGK...", // 14
            "....KDDGGDDKBBBSSKGGK...", // 15
            "....KGGGGDDKKSSSKGDK....", // 16
            "...KKDDGDDKK.KKKKKK.....", // 17
            "...KKKKKKK..............", // 18
            "........................", // 19
        },

        [ToadPose.Crouch] = new[]
        {
            "........................", // 00
            "........................", // 01
            "........................", // 02
            "........................", // 03
            "........KKK...KKK.......", // 04
            ".......KLLLK.KLLLK......", // 05
            ".......KEQPKKKEQPK......", // 06
            ".......KEPPKGKEPPK......", // 07
            ".....KKGLKKGLGKKLGGK....", // 08
            "....KHLGGGGGGGGGGGGLK...", // 09
            "...KHLGWGGLGGGCCGGGGGK..", // 10
            "..KGGGGGGGGGGGGGKKKKK...", // 11
            "..KGGDDGGGGGGGBBBBBBK...", // 12
            "..KGDDGGDDGGBBBBBBBGK...", // 13
            "..KGDDDGGDGGBBBBSBGGK...", // 14
            "...KDDDDGDDKBBBSSKGGK...", // 15
            "...KGGGGDDDKKSSSKGDGK...", // 16
            "..KKDDGGDDKK.KKKKKDDKK..", // 17
            "..KKKKKKKK......KKKKKK..", // 18
            "........................", // 19
        },

        [ToadPose.JumpUp] = new[]
        {
            "...........KKK...KKK....", // 00
            "..........KLLLK.KLLLK...", // 01
            "..........KEQPKKKEQPK...", // 02
            "..........KEPPKGKEPPK...", // 03
            ".........KGLKKGLGKKLGK..", // 04
            "........KHLGGGGGGGGGGGK.", // 05
            ".......KHLGWGGLGGCCGGGK.", // 06
            "......KLGGGGGGGGGGKKKK..", // 07
            ".....KGGGWGGGGGBBBBBK...", // 08
            "....KGGGGGGGGGBBBBBGK...", // 09
            "...KGGGGGGGGGBBBBSGGK...", // 10
            "...KGGDDGGGGBBBSSKGGK...", // 11
            "..KGDGGDDGGKBBSSK.KK....", // 12
            ".KGDG..KDDGKKKK.........", // 13
            ".KDDK...KDDK............", // 14
            "KDDK....KGDK............", // 15
            "KKK....KKDDK............", // 16
            ".......KKKK.............", // 17
            "........................", // 18
            "........................", // 19
        },

        [ToadPose.JumpFall] = new[]
        {
            "........................", // 00
            "..........KKK...KKK.....", // 01
            ".........KLLLK.KLLLK....", // 02
            ".........KEQPKKKEQPK....", // 03
            ".........KEPPKGKEPPK....", // 04
            "........KGLKKGLGKKLGGK..", // 05
            ".......KHLGGGGGGGGGGGLK.", // 06
            "......KHLGWGGLGGCCGGGGK.", // 07
            ".....KLGGGGGGGGGGKKKKK..", // 08
            "....KGGGWGGGGGGGBBBBBK..", // 09
            "...KGGGGGGGGGGGBBBBBGK..", // 10
            "..KGGDDGGGGGGGBBBBBGGK..", // 11
            "..KGDDGGDDGGGBBBBSKGGK..", // 12
            "..KGDG..KDDGKBBSSK.KGGK.", // 13
            "..KDDK...KDDKKSSK...KDGK", // 14
            ".KKDK.....KKKKKK....KDDK", // 15
            ".KKK.................KKK", // 16
            "........................", // 17
            "........................", // 18
            "........................", // 19
        },

        [ToadPose.Land] = new[]
        {
            "........................", // 00
            "........................", // 01
            "........................", // 02
            "........................", // 03
            "........KKK...KKK.......", // 04
            ".......KLLLK.KLLLK......", // 05
            ".......KGGGKKKGGGK......", // 06
            ".......KKKKKGKKKKK......", // 07
            ".....KKGLGGGLGGGLGGK....", // 08
            "....KHLGGGGGGGGGGGGLK...", // 09
            "...KHLGWGGLGGGCCGGGGGK..", // 10
            "..KGGGGGGGGGGGGGKKKKK...", // 11
            "..KGGDDGGGGGGGBBBBBBBK..", // 12
            "..KGDDGGDDGGBBBBBBBBGK..", // 13
            "..KGDDDGGDGGBBBBSBBGGK..", // 14
            "...KDDDDGDDKBBBSSSKGGK..", // 15
            "...KGGGGDDDKKSSSSKGDGK..", // 16
            "..KKDDGGDDKK.KKKKKDDKK..", // 17
            "..KKKKKKKK......KKKKKK..", // 18
            "........................", // 19
        },

        [ToadPose.Alert] = new[]
        {
            "........................", // 00
            "........................", // 01
            ".........KKK...KKK......", // 02
            "........KLLLK.KLLLK.....", // 03
            "........KEQPKKKEQPK.....", // 04
            "........KEPPKGKEPPK.....", // 05
            ".......KGLKKGLGKKLGGK...", // 06
            "......KHLGGGGGGGGGGGLK..", // 07
            ".....KHLGWGGLGGCCGGGGGK.", // 08
            ".....KLGGGGGGGGGKKKKKK..", // 09
            "....KGGGWGGGGGGGBBBBBK..", // 10
            "...KGGGGGGGGGGDGBBBBBK..", // 11
            "...KGGDDGGGGGDGBBBBBBK..", // 12
            "...KGDDGGDDGGBBBBBBBGK..", // 13
            "...KGDGGGDGGBBBBSBGGK...", // 14
            "....KDDGGDDKBBBSSKGGK...", // 15
            "....KGGGGDDKKSSSKGDGK...", // 16
            "...KKDDGDDKK.KKKKKDDKK..", // 17
            "...KKKKKKK......KKKKK...", // 18
            "........................", // 19
        },

        [ToadPose.AttackOpen] = new[]
        {
            "........................", // 00
            "........................", // 01
            ".........KKK...KKK......", // 02
            "........KLLLK.KLLLK.....", // 03
            "........KEQPKKKEQPK.....", // 04
            "........KEPPKGKEPPK.....", // 05
            ".......KGLKKGLGKKLGGK...", // 06
            "......KHLGGGGGGGGGGGLK..", // 07
            ".....KHLGWGGLGGCCKKKKK..", // 08
            ".....KLGGGGGGGGKMMMRRK..", // 09
            "....KGGGWGGGGGGKMMTTT...", // 10
            "...KGGGGGGGGGGGKMMRRK...", // 11
            "...KGGDDGGGGGDGKKKKKK...", // 12
            "...KGDDGGDDGGBBBBBBGK...", // 13
            "...KGDGGGDGGBBBBSBGGK...", // 14
            "....KDDGGDDKBBBSSKGGK...", // 15
            "....KGGGGDDKKSSSKGDGK...", // 16
            "...KKDDGDDKK.KKKKKDDKK..", // 17
            "...KKKKKKK......KKKKK...", // 18
            "........................", // 19
        },

        [ToadPose.Dragged1] = new[]
        {
            "........................", // 00
            "........KKK...KKK.......", // 01
            ".......KLLLK.KLLLK......", // 02
            ".......KEQEK.KEQEK......", // 03
            ".......KEPEKGKEPEK......", // 04
            "......KGLKKGLGKKLGGK....", // 05
            ".....KHLGGGGGGGGGGGLK...", // 06
            "....KHLGWGGLGGCCGGGGGK..", // 07
            "....KLGGGGGGGGGGKKMK....", // 08
            "....KGGGWGGGGGGGBKKKK...", // 09
            "....KGGGGGGGGGGGBBBBBK..", // 10
            "....KGGGGGGGGGGGBBBBBK..", // 11
            "....KGGDDGGGGGGGBBBBGK..", // 12
            "....KGDDGKKGGGGGBBSGGK..", // 13
            "...KGDGK..KBBBBBBK.KGGK.", // 14
            "..KGDGK....KSSSSK...KDGK", // 15
            "..KDDK.....KKKKKK...KDDK", // 16
            ".KKDK................KKK", // 17
            ".KKK....................", // 18
            "........................", // 19
        },

        [ToadPose.Dragged2] = new[]
        {
            "........................", // 00
            "........KKK...KKK.......", // 01
            ".......KLLLK.KLLLK......", // 02
            ".......KEQEK.KEQEK......", // 03
            ".......KEPEKGKEPEK......", // 04
            "......KGLKKGLGKKLGGK....", // 05
            ".....KHLGGGGGGGGGGGLK...", // 06
            "....KHLGWGGLGGCCGGGGGK..", // 07
            "....KLGGGGGGGGGGKKMK....", // 08
            "....KGGGWGGGGGGGBKKKK...", // 09
            "....KGGGGGGGGGGGBBBBBK..", // 10
            "....KGGGGGGGGGGGBBBBBK..", // 11
            "....KGGDDGGGGGGGBBBBGK..", // 12
            "....KGDDGKKGGGGGBBSGGK..", // 13
            "....KGDGK.KBBBBBBK.KGGK.", // 14
            "....KDDK...KSSSSK..KDGK.", // 15
            "....KGDK...KKKKKK..KDDK.", // 16
            "....KKDK...........KKK..", // 17
            ".....KKK................", // 18
            "........................", // 19
        },

        [ToadPose.TongueHang1] = new[]
        {
            "........................", // 00
            "........KKK...KKK.......", // 01
            ".......KLLLK.KLLLK......", // 02
            ".......KEQEK.KEQEK......", // 03
            ".......KEPEKGKEPEK......", // 04
            "......KGLKKGLGKKLGGK....", // 05
            ".....KHLGGGGGGGGGGGLK...", // 06
            "....KHLGWGGLGGCCKKKKK...", // 07
            "....KLGGGGGGGGGKMMMRRK..", // 08
            "....KGGGWGGGGGGKMMTTT...", // 09
            "....KGGGGGGGGGGKMMRRK...", // 10
            "....KGGDDGGGGGGKKKKKK...", // 11
            "....KGDDGKKGGGGGBBBBGK..", // 12
            "...KGDGK..KBBBBBBBSGGK..", // 13
            "..KGDGK....KSSSSSK.KGGK.", // 14
            "..KDDK.....KKKKKK...KDGK", // 15
            ".KKDK...............KDDK", // 16
            ".KKK.................KKK", // 17
            "........................", // 18
            "........................", // 19
        },

        [ToadPose.TongueHang2] = new[]
        {
            "........................", // 00
            "........KKK...KKK.......", // 01
            ".......KLLLK.KLLLK......", // 02
            ".......KEQEK.KEQEK......", // 03
            ".......KEPEKGKEPEK......", // 04
            "......KGLKKGLGKKLGGK....", // 05
            ".....KHLGGGGGGGGGGGLK...", // 06
            "....KHLGWGGLGGCCKKKKK...", // 07
            "....KLGGGGGGGGGKMMMRRK..", // 08
            "....KGGGWGGGGGGKMMTTT...", // 09
            "....KGGGGGGGGGGKMMRRK...", // 10
            "....KGGDDGGGGGGKKKKKK...", // 11
            "....KGDDGKKGGGGGBBBBGK..", // 12
            "....KGDGK.KBBBBBBBSGGK..", // 13
            "....KDDK...KSSSSSK.KGGK.", // 14
            "....KGDK...KKKKKK..KDGK.", // 15
            "....KKDK...........KDDK.", // 16
            ".....KKK...........KKK..", // 17
            "........................", // 18
            "........................", // 19
        },

        // 45° lower-diagonal orbit: tilted back, mouth pointing UP-RIGHT toward cursor
        [ToadPose.TongueOrbit45] = new[]
        {
            ".............KKK........", // 00
            "............KLLLK.......", // 01
            "...........KKEQEK.KKK...", // 02
            "..........KGLKEPEKKRRK..", // 03
            ".........KHLGGGGGKMMTT..", // 04
            "........KHLGWGGLGKMMRK..", // 05
            ".......KHLGGGGGCCKKKK...", // 06
            "......KHLGGGGGGGGGBBK...", // 07
            ".....KHLGWGGLGGGBBBBK...", // 08
            "....KLGGGGGGGGGBBBBBK...", // 09
            "...KGGGWGGGGGGBBBBBSK...", // 10
            "...KGGGGDDGGGBBBBSSK....", // 11
            "..KGGDDGGDDKGBBBSSK.....", // 12
            "..KGDG..KDDGKBBSSKK.....", // 13
            ".KGDK....KDDKSSSK.KGK...", // 14
            ".KDDK....KGDKKKK..KDGK..", // 15
            "KDDK.....KDDK.....KDDK..", // 16
            "KKK.....KKDK.......KKK..", // 17
            "........KKK.............", // 18
            "........................", // 19
        },

        // 90° side orbit: stretched horizontally sideways, mouth pointing straight RIGHT
        [ToadPose.TongueOrbit90] = new[]
        {
            "........................", // 00
            "........................", // 01
            "........................", // 02
            ".............KKK..KKK...", // 03
            "............KLLLK.KLLLK.", // 04
            "...........KKEQEKKKEQEK.", // 05
            ".........KKGLKEPEKKEPEK.", // 06
            ".......KKHLGGGGGGGCCKKK.", // 07
            "......KHLGWGGLGGGGKMMTT.", // 08
            "....KKLGGGGGGGGGGGKMMRRK", // 09
            "..KKGGGWGGGGGGGGGGKKKKK.", // 10
            ".KGDGDDGGGGGGGGGBBBBBK..", // 11
            "KGDK..KDDGGDDGGBBBBBBK..", // 12
            "KKK....KDDK.KKGBBBSSK...", // 13
            ".......KGDK...KBBSSK....", // 14
            "......KKDDK...KSSKK.....", // 15
            "......KKKK....KKKK......", // 16
            "........................", // 17
            "........................", // 18
            "........................", // 19
        },

        // 135° upper-diagonal orbit: inverted diagonal, mouth pointing DOWN-RIGHT toward cursor
        [ToadPose.TongueOrbit135] = new[]
        {
            "........KKK.............", // 00
            "KKK.....KKDK.......KKK..", // 01
            "KDDK.....KDDK.....KDDK..", // 02
            ".KDDK....KGDKKKK..KDGK..", // 03
            ".KGDK....KDDKSSSK.KGK...", // 04
            "..KGDG..KDDGKBBSSKK.....", // 05
            "..KGGDDGGDDKGBBBSSK.....", // 06
            "...KGGGGDDGGGBBBBSSK....", // 07
            "...KGGGWGGGGGGBBBBBSK...", // 08
            "....KLGGGGGGGGGBBBBBK...", // 09
            ".....KHLGWGGLGGGBBBBK...", // 10
            "......KHLGGGGGGGGGBBK...", // 11
            ".......KHLGGGGGCCKKKK...", // 12
            "........KHLGWGGLGKMMRK..", // 13
            ".........KHLGGGGGKMMTT..", // 14
            "..........KGLKEPEKKRRK..", // 15
            "...........KKEQEK.KKK...", // 16
            "............KLLLK.......", // 17
            ".............KKK........", // 18
            "........................", // 19
        },

        // 180° top-of-loop orbit: completely upside-down over the cursor!
        [ToadPose.TongueOrbit180] = new[]
        {
            "........................", // 00
            ".KKK.................KKK", // 01
            ".KKDK...............KDDK", // 02
            "..KDDK.....KKKKKK...KDGK", // 03
            "..KGDGK....KSSSSSK.KGGK.", // 04
            "...KGDGK..KBBBBBBBSGGK..", // 05
            "....KGDDGKKGGGGGBBBBGK..", // 06
            "....KGGDDGGGGGGKKKKKK...", // 07
            "....KGGGGGGGGGGKMMRRK...", // 08
            "....KGGGWGGGGGGKMMTTT...", // 09
            "....KLGGGGGGGGGKMMMRRK..", // 10
            "....KHLGWGGLGGCCKKKKK...", // 11
            ".....KHLGGGGGGGGGGGLK...", // 12
            "......KGLKKGLGKKLGGK....", // 13
            ".......KEPEKGKEPEK......", // 14
            ".......KEQEK.KEQEK......", // 15
            ".......KLLLK.KLLLK......", // 16
            "........KKK...KKK.......", // 17
            "........................", // 18
            "........................", // 19
        },

        // Splat-sliding vertically against the right screen edge (mirrored for left edge!)
        [ToadPose.WallSlide] = new[]
        {
            "........................", // 00
            "................KKK.....", // 01
            "...............KGDGK....", // 02
            ".............KKGDGGK....", // 03
            "............KLLGKKDK....", // 04
            "...........KHLGKEQEK....", // 05
            "..........KHLGGKEPEK....", // 06
            ".........KHLGWGGLGGK....", // 07
            "........KHLGGGGGGCCK....", // 08
            "........KLGGGGGGGKKK....", // 09
            ".......KGGGWGGGGGBBK....", // 10
            ".......KGGGGGGGDGBBK....", // 11
            ".......KGGDDGGGDGBBK....", // 12
            ".......KGDDGGDDGBBSK....", // 13
            "........KDDGGDDKBSSK....", // 14
            ".........KGGGGDKKSSK....", // 15
            "..........KGGDDKGDGK....", // 16
            "...........KDDKKGDDK....", // 17
            "............KK..KDDK....", // 18
            ".................KKK....", // 19
        },

        // Splatted upside-down flat against the top ceiling edge of the screen!
        [ToadPose.CeilingSplat] = new[]
        {
            ".KKKK..............KKKK.", // 00
            "KDDGGKKKKKKKKKKKKKKGGDDK", // 01
            ".KKGGBBBBBBBBBBBBBBGGKK.", // 02
            "...KKGGGBBBBBBBBGGGKK...", // 03
            "....KGGGGGGDDGGGGGGK....", // 04
            ".....KHLGWGGLGGGLHK.....", // 05
            "......KHLGGGGGGGLK......", // 06
            "......KGLKKGLGKKLK......", // 07
            ".......KEPEKGKEPEK......", // 08
            ".......KEQEK.KEQEK......", // 09
            ".......KLLLK.KLLLK......", // 10
            "........KKK...KKK.......", // 11
            "........................", // 12
            "........................", // 13
            "........................", // 14
            "........................", // 15
            "........................", // 16
            "........................", // 17
            "........................", // 18
            "........................", // 19
        },

        // Sleepy yawn opening / closing frame
        [ToadPose.YawnStart] = new[]
        {
            "........................", // 00
            "........................", // 01
            "........................", // 02
            "........KKK...KKK.......", // 03
            ".......KLLLK.KLLLK......", // 04
            ".......KGGGKKKGGGK......", // 05
            ".......KEPPKGKEPPK......", // 06
            "......KGLKKGLGKKLGGK....", // 07
            ".....KHLGGGGGGGGGGGLK...", // 08
            "....KHLGWGGLGGCCKKKKK...", // 09
            "....KLGGGGGGGGGKMMRRK...", // 10
            "...KGGGWGGGGGGGKMRTTK...", // 11
            "...KGGGGGGGGGGDKKKKKK...", // 12
            "...KGGDDGGGGDGBBBBBBK...", // 13
            "...KGDDGGDDGGBBBBBBGK...", // 14
            "....KDDGGDDKBBBSSBGGK...", // 15
            "....KGGGGDDKKSSSKGDGK...", // 16
            "...KKDDGDDKK.KKKKKDDKK..", // 17
            "...KKKKKKK......KKKKK...", // 18
            "........................", // 19
        },

        // Peak big yawn: tightly shut sleepy eyes, round chubby body, huge open mouth with pink tongue!
        [ToadPose.YawnBig] = new[]
        {
            "........................", // 00
            "........................", // 01
            "........................", // 02
            "........KKK...KKK.......", // 03
            ".......KLLLK.KLLLK......", // 04
            ".......KGGGKKKGGGK......", // 05
            ".......KKKKKGKKKKK......", // 06
            ".....KKGLGGGLGGGLGGKK...", // 07
            "....KHLGGGGGGGGGGKKKKK..", // 08
            "...KHLGWGGLGGCCKMMMMMRK.", // 09
            "...KLGGGGGGGGGGKMMTTTRK.", // 10
            "..KGGGWGGGGGGGGKMTTTTRK.", // 11
            "..KGGGGGGGGGGGDKMRRRRK..", // 12
            "..KGGDDGGGGGGDGBKKKKK...", // 13
            "..KGDDGGDDGGBBBBBBBGK...", // 14
            "...KDDGGDDKBBBBSSBGGK...", // 15
            "...KGGGGDDKKSSSSKGDGK...", // 16
            "..KKDDGDDKK.KKKKKDDKK...", // 17
            "..KKKKKKKK......KKKKK...", // 18
            "........................", // 19
        },
    };

    // Cached parsed grids per (palette, pose)
    private static readonly Dictionary<(ToadPalette, ToadPose), Color[,]> Parsed = new();

    static SpriteArt()
    {
        foreach (var (paletteId, map) in Palettes)
        {
            foreach (var (pose, rows) in RawSprites)
            {
                if (rows.Length != Height)
                    throw new InvalidOperationException($"Sprite {pose} has {rows.Length} rows, expected {Height}.");

                var grid = new Color[Width, Height];
                for (int y = 0; y < Height; y++)
                {
                    if (rows[y].Length != Width)
                        throw new InvalidOperationException($"Sprite {pose} row {y} has length {rows[y].Length}, expected {Width}.");

                    for (int x = 0; x < Width; x++)
                    {
                        char c = rows[y][x];
                        grid[x, y] = map.TryGetValue(c, out var col) ? col : Color.Transparent;
                    }
                }
                Parsed[(paletteId, pose)] = grid;
            }
        }
    }

    public static void DrawToad(
        PixelCanvas canvas,
        ToadPose pose,
        ToadPalette palette,
        int destX,
        int destY,
        int scale,
        bool facingRight,
        int lookDx = 0,
        int lookDy = 0)
    {
        Color[,] grid = Parsed[(palette, pose)];
        var pal = Palettes[palette];

        (int eyeY, int leftEyeX, int rightEyeX)? eyeBoxes = pose switch
        {
            ToadPose.Idle1 or ToadPose.Idle2 => (4, 8, 14),
            ToadPose.Crouch => (6, 8, 14),
            ToadPose.Alert or ToadPose.AttackOpen => (4, 9, 15),
            _ => null
        };

        int localDx = facingRight ? lookDx : -lookDx;
        localDx = Math.Clamp(localDx, -1, 1);
        int localDy = Math.Clamp(lookDy, -1, 0);

        for (int sy = 0; sy < Height; sy++)
        {
            for (int sx = 0; sx < Width; sx++)
            {
                Color c = grid[sx, sy];

                if (eyeBoxes.HasValue && (localDx != 0 || localDy != 0))
                {
                    var (ey, lx, rx) = eyeBoxes.Value;
                    if (sy >= ey && sy <= ey + 1)
                    {
                        int relX = -1;
                        if (sx >= lx && sx <= lx + 2) relX = sx - lx;
                        else if (sx >= rx && sx <= rx + 2) relX = sx - rx;

                        if (relX >= 0)
                        {
                            int relY = sy - ey;
                            int pStart = localDx < 0 ? 0 : 1;
                            int pEnd = pStart + 1;

                            if (relX >= pStart && relX <= pEnd)
                            {
                                bool isGlint = (relX == pStart && relY == 0);
                                if (localDy < 0 && relY == 1)
                                    c = pal['E'];
                                else
                                    c = isGlint ? pal['Q'] : pal['P'];
                            }
                            else
                            {
                                c = pal['E'];
                            }
                        }
                    }
                }

                if (c.A == 0) continue;

                int drawCol = facingRight ? sx : (Width - 1 - sx);
                canvas.FillRect(destX + drawCol * scale, destY + sy * scale, scale, scale, c);
            }
        }
    }

    public static Icon CreateTrayIcon(ToadPalette palette)
    {
        using var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);

        var grid = Parsed[(palette, ToadPose.Idle1)];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                Color c = grid[x, y];
                if (c.A > 0)
                    bmp.SetPixel(x + 4, y + 6, c);
            }
        }

        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(hIcon);
        }
    }

    /// <summary>
    /// Returns the mouth pixel coordinates in right-facing local sprite space for any pose.
    /// </summary>
    public static (float x, float y) GetLocalMouth(ToadPose pose) => pose switch
    {
        ToadPose.TongueHang1 or ToadPose.TongueHang2 => (18.5f, 9.5f),
        ToadPose.TongueOrbit45 => (20.5f, 4.5f),
        ToadPose.TongueOrbit90 => (21.5f, 8.5f),
        ToadPose.TongueOrbit135 => (20.5f, 14.5f),
        ToadPose.TongueOrbit180 => (18.5f, 9.5f),
        ToadPose.WallSlide => (18.5f, 9.5f),
        _ => (MouthX, MouthY)
    };

    /// <summary>
    /// Exports a visual preview of the swinging/wall-slide poses for verification.
    /// </summary>
    public static void ExportOrbitPreview(string filePath)
    {
        ToadPose[] poses =
        {
            ToadPose.TongueHang1,
            ToadPose.TongueHang2,
            ToadPose.TongueOrbit45,
            ToadPose.TongueOrbit90,
            ToadPose.TongueOrbit135,
            ToadPose.TongueOrbit180,
            ToadPose.WallSlide,
            ToadPose.CeilingSplat,
            ToadPose.YawnStart,
            ToadPose.YawnBig
        };
        int scale = 4;
        int cellW = Width * scale + 32;
        int cellH = Height * scale + 40;
        int imgW = poses.Length * cellW + 16;
        int imgH = cellH + 16;

        using var canvas = new PixelCanvas(imgW, imgH);
        canvas.Clear(Color.FromArgb(255, 28, 32, 42));

        for (int i = 0; i < poses.Length; i++)
        {
            int cx = 16 + i * cellW;
            int cy = 12;
            DrawToad(canvas, poses[i], ToadPalette.SwampToad, cx, cy, scale, facingRight: true);
        }

        using var bmp = canvas.ToBitmapCopy();
        using var g = Graphics.FromImage(bmp);
        using var font = new Font("Consolas", 8.5f, FontStyle.Bold);
        using var brush = new SolidBrush(Color.WhiteSmoke);
        for (int i = 0; i < poses.Length; i++)
        {
            int cx = 16 + i * cellW;
            g.DrawString(poses[i].ToString().Replace("Tongue", ""), font, brush, cx, 12 + Height * scale + 8);
        }

        bmp.Save(filePath, ImageFormat.Png);
    }

    /// <summary>
    /// Renders clean documentation screenshots (palettes showcase + taskbar action scene).
    /// </summary>
    public static void ExportDocsScreenshots(string docsDir)
    {
        Directory.CreateDirectory(docsDir);
        ExportPalettesScreenshot(Path.Combine(docsDir, "palettes.png"));
        ExportActionScreenshot(Path.Combine(docsDir, "taskbar-action.png"));
    }

    private static void ExportPalettesScreenshot(string filePath)
    {
        var allPalettes = Enum.GetValues<ToadPalette>();
        int scale = 4;
        int cellW = Width * scale + 36;
        int cellH = Height * scale + 48;
        int imgW = allPalettes.Length * cellW + 24;
        int imgH = cellH + 30;

        using var canvas = new PixelCanvas(imgW, imgH);
        canvas.Clear(Color.FromArgb(255, 28, 32, 40));

        // Subtle taskbar-like ledge
        int floorY = 20 + (Height - 1) * scale;
        canvas.FillRect(0, floorY, imgW, imgH - floorY, Color.FromArgb(255, 38, 44, 56));
        canvas.FillRect(0, floorY, imgW, 2, Color.FromArgb(255, 62, 72, 92));

        for (int i = 0; i < allPalettes.Length; i++)
        {
            int cx = 24 + i * cellW;
            int cy = 20;
            // Ground shadow
            canvas.FillRect(cx + 4 * scale, floorY + 1, 16 * scale, scale, Color.FromArgb(80, 0, 0, 0));
            DrawToad(canvas, ToadPose.Idle1, allPalettes[i], cx, cy, scale, facingRight: true);
        }

        using var bmp = canvas.ToBitmapCopy();
        using var g = Graphics.FromImage(bmp);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        using var font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        using var brush = new SolidBrush(Color.FromArgb(235, 240, 248));

        string[] names = { "Classic Green", "Swamp (Bufo)", "Fire-Bellied", "Desert Sand", "Golden Toad" };
        for (int i = 0; i < allPalettes.Length; i++)
        {
            int cx = 24 + i * cellW;
            var sf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString(names[i], font, brush, cx + (Width * scale) / 2f, floorY + 14, sf);
        }

        bmp.Save(filePath, ImageFormat.Png);
    }

    private static void ExportActionScreenshot(string filePath)
    {
        int scale = 4;
        int imgW = 720;
        int imgH = 220;
        int taskbarH = 48;
        int floorY = imgH - taskbarH;

        using var canvas = new PixelCanvas(imgW, imgH);
        // Clean desktop wallpaper-like gradient backdrop
        for (int y = 0; y < floorY; y++)
        {
            int r = 24 + (y * 14) / floorY;
            int gr = 32 + (y * 22) / floorY;
            int b = 48 + (y * 28) / floorY;
            canvas.FillRect(0, y, imgW, 1, Color.FromArgb(255, r, gr, b));
        }

        // Mock Windows 11 taskbar strip
        canvas.FillRect(0, floorY, imgW, taskbarH, Color.FromArgb(255, 28, 32, 42));
        canvas.FillRect(0, floorY, imgW, 1, Color.FromArgb(255, 68, 76, 94));

        // Decorative subtle taskbar icon squares
        int[] iconXs = { 268, 310, 352, 394, 436 };
        Color[] iconCols =
        {
            Color.FromArgb(255, 56, 152, 236),
            Color.FromArgb(255, 232, 180, 62),
            Color.FromArgb(255, 86, 186, 114),
            Color.FromArgb(255, 168, 112, 224),
            Color.FromArgb(255, 224, 96, 118)
        };
        for (int i = 0; i < iconXs.Length; i++)
        {
            canvas.FillRect(iconXs[i], floorY + 12, 24, 24, Color.FromArgb(255, 44, 50, 64));
            canvas.FillRect(iconXs[i] + 5, floorY + 17, 14, 14, iconCols[i]);
        }

        // 1) Left: Swamp Toad scratching head on taskbar!
        int x1 = 44;
        int y1 = floorY - (Height - 2) * scale;
        canvas.FillRect(x1 + 3 * scale, floorY + 4, 15 * scale, scale, Color.FromArgb(85, 0, 0, 0));
        DrawToad(canvas, ToadPose.Scratch1, ToadPalette.SwampToad, x1, y1, scale, facingRight: true);

        // 2) Center: Classic Green Toad mid-hop above the taskbar!
        int x2 = 250;
        int y2 = floorY - (Height - 2) * scale - 46;
        canvas.FillRect(x2 + 6 * scale, floorY + 4, 11 * scale, scale, Color.FromArgb(55, 0, 0, 0));
        DrawToad(canvas, ToadPose.JumpUp, ToadPalette.ClassicGreen, x2, y2, scale, facingRight: true);

        // 3) Right: Fire-Bellied Toad attacking pixel cursor with its tongue!
        int x3 = 480;
        int y3 = floorY - (Height - 2) * scale;
        canvas.FillRect(x3 + 4 * scale, floorY + 4, 16 * scale, scale, Color.FromArgb(85, 0, 0, 0));
        DrawToad(canvas, ToadPose.AttackOpen, ToadPalette.FireBellied, x3, y3, scale, facingRight: true);

        int mouthX = x3 + (int)(MouthX * scale);
        int mouthY = y3 + (int)(MouthY * scale);
        int curX = 650;
        int curY = 58;
        canvas.DrawPixelTongue(mouthX, mouthY, curX, curY, scale);

        // Pixel slap sparkles around cursor
        canvas.FillRect(curX - 16, curY - 14, 4, 4, Color.FromArgb(255, 255, 244, 150));
        canvas.FillRect(curX + 14, curY - 12, 4, 4, Color.FromArgb(255, 255, 130, 176));
        canvas.FillRect(curX + 12, curY + 16, 4, 4, Color.FromArgb(255, 255, 255, 255));
        canvas.FillRect(curX - 18, curY + 12, 4, 4, Color.FromArgb(255, 255, 244, 150));

        // Crisp pixel mouse pointer right where the tongue strikes!
        ReadOnlySpan<string> cursor =
        [
            "K.......",
            "KK......",
            "KWK.....",
            "KWWK....",
            "KWWWK...",
            "KWWWWK..",
            "KWWWWWK.",
            "KWWKKKK.",
            "KWK.KWK.",
            "KK...KWK",
            "......KK"
        ];
        for (int cy = 0; cy < cursor.Length; cy++)
        {
            for (int cx = 0; cx < cursor[cy].Length; cx++)
            {
                char ch = cursor[cy][cx];
                if (ch == '.') continue;
                Color col = ch == 'K' ? Color.FromArgb(255, 20, 22, 26) : Color.White;
                canvas.FillRect(curX - 2 + cx * 2, curY - 4 + cy * 2, 2, 2, col);
            }
        }

        using var bmp = canvas.ToBitmapCopy();
        bmp.Save(filePath, ImageFormat.Png);
    }
}
