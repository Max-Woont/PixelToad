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
    Dragged2
}

internal static class SpriteArt
{
    public const int Width = 24;
    public const int Height = 20;

    // Mouth origin in right-facing sprite pixel coordinates
    public const float MouthX = 18.5f;
    public const float MouthY = 10.5f;

    // Color palette (rich pixel-art toad colors)
    private static readonly Dictionary<char, Color> Palette = new()
    {
        ['.'] = Color.FromArgb(0, 0, 0, 0),          // Transparent
        ['K'] = Color.FromArgb(255, 22, 38, 24),     // Deep forest outline
        ['G'] = Color.FromArgb(255, 76, 166, 62),    // Main toad green
        ['L'] = Color.FromArgb(255, 122, 212, 86),   // Light highlight green
        ['H'] = Color.FromArgb(255, 166, 236, 118),  // Brightest top highlight
        ['D'] = Color.FromArgb(255, 45, 108, 43),    // Deep green shadow
        ['W'] = Color.FromArgb(255, 58, 132, 50),    // Cute toad wart bump
        ['B'] = Color.FromArgb(255, 230, 242, 174),  // Cream belly
        ['S'] = Color.FromArgb(255, 188, 212, 126),  // Shaded belly
        ['E'] = Color.FromArgb(255, 248, 252, 242),  // Eye sclera white
        ['P'] = Color.FromArgb(255, 20, 28, 22),     // Eye pupil dark
        ['Q'] = Color.FromArgb(255, 255, 255, 255),  // Eye sparkle glint
        ['C'] = Color.FromArgb(255, 242, 126, 152),  // Rosy cheek
        ['M'] = Color.FromArgb(255, 126, 28, 54),    // Open mouth dark interior
        ['R'] = Color.FromArgb(255, 206, 64, 102),   // Open mouth inner pink
        ['T'] = Color.FromArgb(255, 246, 102, 148),  // Tongue pink
        ['X'] = Color.FromArgb(255, 255, 244, 168),  // Scratch / motion sparkle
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

        // Breathing frame: throat & belly subtly puffed out, slight 1px bounce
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
            "...KGGGWGGGGGGGBBBBBBK..", // 10 (puffed throat!)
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
            ".......KGGGKKKGGGK......", // 04 (eyelids lowered halfway)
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
            ".......KKKKKGKKKKK......", // 05 (eyes fully closed!)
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

        // Happy / smug ^ ^ eyes after catching cursor or being petted!
        [ToadPose.Happy] = new[]
        {
            "........................", // 00
            "........................", // 01
            "........KKK...KKK.......", // 02
            ".......KLLLK.KLLLK......", // 03
            ".......KLKLKKKLKLK......", // 04 (cute ^ ^ eyes!)
            ".......KKHKKGKKHKK......", // 05 (bright inner arc!)
            "......KGLGGGLGGGLGGK....", // 06
            ".....KHLGGGGGGGGGGGLK...", // 07
            "....KHLGWGGLGGCCGGGGGK..", // 08
            "....KLGGGGGGGGGKKKKKK...", // 09 (extra happy grin!)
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

        // Head scratching frame 1: bent arm reaches up over face to scratch top of head!
        [ToadPose.Scratch1] = new[]
        {
            "............X....X......", // 00 (cute scratch sparkles)
            "..............KKKK......", // 01 (raised webbed paw on top of head!)
            "........KKK..KLLLKK.....", // 02 (paw resting on eye dome)
            ".......KLLLK.KGGGLKK....", // 03 (wrist curving out right)
            ".......KGGGKKKGGGKGGK...", // 04 (content squinting eyes + bent arm)
            ".......KKKKKGKKKK.KGGK..", // 05 (1px gap keeps face & smile super clear!)
            "......KGLGGGLGGGLKKGGK..", // 06
            ".....KHLGGGGGGGGGGKGGK..", // 07
            "....KHLGWGGLGGCCGGKGGK..", // 08 (rosy cheek visible!)
            "....KLGGGGGGGGGGKKKGGK..", // 09 (smile visible!)
            "...KGGGWGGGGGGGBBBKGGK..", // 10
            "...KGGGGGGGGGDGBBBKGGK..", // 11
            "...KGGDDGGGGDGBBBBKGGK..", // 12
            "...KGDDGGDDGGBBBBBKGGK..", // 13 (arm joins shoulder cleanly)
            "...KGDGGGDGGBBBBSBGGK...", // 14
            "....KDDGGDDKBBBSSKGGK...", // 15
            "....KGGGGDDKKSSSKGDK....", // 16
            "...KKDDGDDKK.KKKKKK.....", // 17
            "...KKKKKKK..............", // 18
            "........................", // 19
        },

        // Head scratching frame 2: paw rubs left across the top of its head!
        [ToadPose.Scratch2] = new[]
        {
            "...........X............", // 00
            "............KKKK..X.....", // 01 (paw shifted 2px left, scrubbing head!)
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

        // Crouch anticipation before a hop (squashed 2px lower, coiled!)
        [ToadPose.Crouch] = new[]
        {
            "........................", // 00
            "........................", // 01
            "........................", // 02
            "........................", // 03
            "........KKK...KKK.......", // 04 (lowered eyes!)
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
            "..KKDDGGDDKK.KKKKKDDKK..", // 17 (wider stance!)
            "..KKKKKKKK......KKKKKK..", // 18
            "........................", // 19
        },

        // Mid-air launch upward: stretched diagonally up-right, hind legs kicking out behind!
        [ToadPose.JumpUp] = new[]
        {
            "...........KKK...KKK....", // 00 (high up!)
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
            "..KGDGGDDGGKBBSSK.KK....", // 12 (front paws tucked!)
            ".KGDG..KDDGKKKK.........", // 13
            ".KDDK...KDDK............", // 14 (hind legs kicking back!)
            "KDDK....KGDK............", // 15
            "KKK....KKDDK............", // 16
            ".......KKKK.............", // 17
            "........................", // 18
            "........................", // 19
        },

        // Airborne descending: front legs reaching forward-down ready to land!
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
            "..KGDG..KDDGKBBSSK.KGGK.", // 13 (front legs reaching down!)
            "..KDDK...KDDKKSSK...KDGK", // 14
            ".KKDK.....KKKKKK....KDDK", // 15
            ".KKK.................KKK", // 16
            "........................", // 17
            "........................", // 18
            "........................", // 19
        },

        // Squash frame on landing
        [ToadPose.Land] = new[]
        {
            "........................", // 00
            "........................", // 01
            "........................", // 02
            "........................", // 03
            "........KKK...KKK.......", // 04
            ".......KLLLK.KLLLK......", // 05
            ".......KGGGKKKGGGK......", // 06 (brief blink-squash on impact!)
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

        // Alert / locking onto nearby cursor (leaning slightly forward, eager eyes!)
        [ToadPose.Alert] = new[]
        {
            "........................", // 00
            "........................", // 01
            ".........KKK...KKK......", // 02 (shifted 1px forward!)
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

        // Mouth wide open attacking with tongue!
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
            ".....KHLGWGGLGGCCKKKKK..", // 08 (upper jaw lifted!)
            ".....KLGGGGGGGGKMMMRRK..", // 09 (wide open mouth!)
            "....KGGGWGGGGGGKMMTTT...", // 10 (tongue base launching!)
            "...KGGGGGGGGGGGKMMRRK...", // 11
            "...KGGDDGGGGGDGKKKKKK...", // 12 (lower jaw!)
            "...KGDDGGDDGGBBBBBBGK...", // 13
            "...KGDGGGDGGBBBBSBGGK...", // 14
            "....KDDGGDDKBBBSSKGGK...", // 15
            "....KGGGGDDKKSSSKGDGK...", // 16
            "...KKDDGDDKK.KKKKKDDKK..", // 17
            "...KKKKKKK......KKKKK...", // 18
            "........................", // 19
        },

        // Picked up by mouse frame 1 (surprised wide eyes, dangling legs kicking!)
        [ToadPose.Dragged1] = new[]
        {
            "........................", // 00
            "........KKK...KKK.......", // 01
            ".......KLLLK.KLLLK......", // 02
            ".......KEQEK.KEQEK......", // 03 (wide surprised eyes!)
            ".......KEPEKGKEPEK......", // 04
            "......KGLKKGLGKKLGGK....", // 05
            ".....KHLGGGGGGGGGGGLK...", // 06
            "....KHLGWGGLGGCCGGGGGK..", // 07
            "....KLGGGGGGGGGGKKMK....", // 08 (tiny surprised 'o' mouth!)
            "....KGGGWGGGGGGGBKKKK...", // 09
            "....KGGGGGGGGGGGBBBBBK..", // 10
            "....KGGGGGGGGGGGBBBBBK..", // 11
            "....KGGDDGGGGGGGBBBBGK..", // 12
            "....KGDDGKKGGGGGBBSGGK..", // 13
            "...KGDGK..KBBBBBBK.KGGK.", // 14 (dangling legs!)
            "..KGDGK....KSSSSK...KDGK", // 15
            "..KDDK.....KKKKKK...KDDK", // 16
            ".KKDK................KKK", // 17
            ".KKK....................", // 18
            "........................", // 19
        },

        // Picked up by mouse frame 2 (legs kicking the opposite way!)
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
            "....KDDK...KSSSSK..KDGK.", // 15 (legs kicked inward!)
            "....KGDK...KKKKKK..KDDK.", // 16
            "....KKDK...........KKK..", // 17
            ".....KKK................", // 18
            "........................", // 19
        },
    };

    // Parsed ARGB color grids for fast blitting
    private static readonly Dictionary<ToadPose, Color[,]> Parsed = new();

    static SpriteArt()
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
                    grid[x, y] = Palette.TryGetValue(c, out var col) ? col : Color.Transparent;
                }
            }
            Parsed[pose] = grid;
        }
    }

    /// <summary>
    /// Draws a pixel-art toad sprite onto a 32bpp ARGB bitmap buffer at integer pixel coordinates.
    /// Supports horizontal flip and optional eye pupil gaze offset (-1..+1 in X and Y).
    /// </summary>
    public static void DrawToad(
        PixelCanvas canvas,
        ToadPose pose,
        int destX,
        int destY,
        int scale,
        bool facingRight,
        int lookDx = 0,
        int lookDy = 0)
    {
        Color[,] grid = Parsed[pose];

        // Determine if pose has standard open 3x2 eyes we can subtly shift for gaze tracking
        (int eyeY, int leftEyeX, int rightEyeX)? eyeBoxes = pose switch
        {
            ToadPose.Idle1 or ToadPose.Idle2 => (4, 8, 14),
            ToadPose.Crouch => (6, 8, 14),
            ToadPose.Alert or ToadPose.AttackOpen => (4, 9, 15),
            _ => null
        };

        // Clamp gaze in local right-facing space
        int localDx = facingRight ? lookDx : -lookDx;
        localDx = Math.Clamp(localDx, -1, 1);
        int localDy = Math.Clamp(lookDy, -1, 0);

        for (int sy = 0; sy < Height; sy++)
        {
            for (int sx = 0; sx < Width; sx++)
            {
                Color c = grid[sx, sy];

                // Apply dynamic pupil gaze inside the 3x2 eye boxes when looking elsewhere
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
                            int relY = sy - ey; // 0 or 1
                            // Default pupil occupies x=[1..2], y=[0..1] (looking right)
                            // If looking left (localDx < 0), pupil shifts to x=[0..1]
                            int pStart = localDx < 0 ? 0 : 1;
                            int pEnd = pStart + 1;

                            if (relX >= pStart && relX <= pEnd)
                            {
                                // Top-left pixel of pupil gets crisp white glint unless looking sharply up
                                bool isGlint = (relX == pStart && relY == 0);
                                if (localDy < 0 && relY == 1)
                                    c = Palette['E']; // Looking up shows white beneath pupil!
                                else
                                    c = isGlint ? Palette['Q'] : Palette['P'];
                            }
                            else
                            {
                                c = Palette['E'];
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

    /// <summary>
    /// Creates a crisp 32x32 tray icon directly from our Idle1 pixel toad!
    /// </summary>
    public static Icon CreateTrayIcon()
    {
        using var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);

        var grid = Parsed[ToadPose.Idle1];
        // Center 24x20 inside 32x32 (x+4, y+6)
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
        return Icon.FromHandle(hIcon);
    }

    /// <summary>
    /// Exports a labeled visual preview sheet of all poses (for inspection & debugging).
    /// </summary>
    public static void ExportPreviewSheet(string filePath, int scale = 4)
    {
        var poses = Enum.GetValues<ToadPose>();
        int cols = 5;
        int rows = (poses.Length + cols - 1) / cols;
        int cellW = Width * scale + 24;
        int cellH = Height * scale + 36;
        int imgW = cols * cellW + 16;
        int imgH = rows * cellH + 16;

        using var canvas = new PixelCanvas(imgW, imgH);
        canvas.Clear(Color.FromArgb(255, 34, 38, 46)); // Dark slate background like Windows taskbar

        for (int i = 0; i < poses.Length; i++)
        {
            int col = i % cols;
            int row = i / cols;
            int cx = 12 + col * cellW;
            int cy = 12 + row * cellH;

            // Subtle floor strip
            canvas.FillRect(cx, cy + Height * scale - scale, Width * scale, scale * 2, Color.FromArgb(255, 52, 58, 70));
            DrawToad(canvas, poses[i], cx, cy, scale, facingRight: true);
        }

        // Draw pose labels on top with GDI+
        using var bmp = canvas.ToBitmapCopy();
        using var g = Graphics.FromImage(bmp);
        using var font = new Font("Consolas", 9f, FontStyle.Bold);
        using var brush = new SolidBrush(Color.WhiteSmoke);
        for (int i = 0; i < poses.Length; i++)
        {
            int col = i % cols;
            int row = i / cols;
            int cx = 12 + col * cellW;
            int cy = 12 + row * cellH + Height * scale + 6;
            g.DrawString(poses[i].ToString(), font, brush, cx, cy);
        }

        bmp.Save(filePath, ImageFormat.Png);
    }
}
