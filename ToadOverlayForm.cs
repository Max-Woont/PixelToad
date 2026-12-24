using System.Diagnostics;

namespace PixelToad;

internal sealed class ToadOverlayForm : Form
{
    private const int CanvasWidth = 720;
    private const int CanvasHeight = 480;

    private readonly RetroAudio _audio;
    private readonly ToadEntity _toad;
    private readonly PixelCanvas _canvas;
    private readonly System.Windows.Forms.Timer _frameTimer;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _lastTimeSec;
    private double _lastTopmostRefreshSec;
    private double _lastBoundsRefreshSec;

    private readonly NotifyIcon _trayIcon;
    private readonly ContextMenuStrip _menu;
    private readonly Icon _icon;
    private bool _menuOpen;

    // Window origin in screen coords (updated atomically via UpdateLayeredWindow)
    private int _winLeft;
    private int _winTop;

    // Drag vs click tracking
    private bool _mouseDown;
    private bool _isDragging;
    private Point _mouseDownScreen;

    public ToadOverlayForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(CanvasWidth, CanvasHeight);

        _audio = new RetroAudio();
        _toad = new ToadEntity(_audio);
        _canvas = new PixelCanvas(CanvasWidth, CanvasHeight);
        _icon = SpriteArt.CreateTrayIcon();

        _menu = BuildContextMenu();
        _menu.Opened += (_, _) => _menuOpen = true;
        _menu.Closed += (_, _) => _menuOpen = false;

        _trayIcon = new NotifyIcon
        {
            Icon = _icon,
            Text = "Пиксельная жаба (ПКМ — меню)",
            ContextMenuStrip = _menu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => _toad.TriggerHopNow();

        MouseDown += OnOverlayMouseDown;
        MouseMove += OnOverlayMouseMove;
        MouseUp += OnOverlayMouseUp;

        _frameTimer = new System.Windows.Forms.Timer { Interval = 16 }; // ~60 FPS
        _frameTimer.Tick += OnTick;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= NativeMethods.WS_EX_LAYERED
                        | NativeMethods.WS_EX_TOOLWINDOW
                        | NativeMethods.WS_EX_TOPMOST
                        | NativeMethods.WS_EX_NOACTIVATE;
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_MOUSEACTIVATE)
        {
            m.Result = (IntPtr)NativeMethods.MA_NOACTIVATE;
            return;
        }
        base.WndProc(ref m);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _lastTimeSec = _clock.Elapsed.TotalSeconds;
        RenderFrame();
        _frameTimer.Start();
    }

    private ContextMenuStrip BuildContextMenu()
    {
        var menu = new ContextMenuStrip();

        var titleItem = new ToolStripMenuItem("🐸 Пиксельная жаба") { Enabled = false };
        menu.Items.Add(titleItem);
        menu.Items.Add(new ToolStripSeparator());

        var pauseItem = new ToolStripMenuItem("Пауза (спать)") { CheckOnClick = true };
        pauseItem.CheckedChanged += (_, _) => _toad.Paused = pauseItem.Checked;
        menu.Items.Add(pauseItem);

        var tongueItem = new ToolStripMenuItem("Атаковать курсор языком") { CheckOnClick = true, Checked = true };
        tongueItem.CheckedChanged += (_, _) => _toad.TongueAttackEnabled = tongueItem.Checked;
        menu.Items.Add(tongueItem);

        var nudgeItem = new ToolStripMenuItem("Дёргать курсор при попадании") { CheckOnClick = true, Checked = true };
        nudgeItem.CheckedChanged += (_, _) => _toad.NudgeCursorOnHit = nudgeItem.Checked;
        menu.Items.Add(nudgeItem);

        var soundItem = new ToolStripMenuItem("Звуки (8-bit)") { CheckOnClick = true, Checked = true };
        soundItem.CheckedChanged += (_, _) => _audio.Enabled = soundItem.Checked;
        menu.Items.Add(soundItem);

        menu.Items.Add(new ToolStripSeparator());

        // Perch mode submenu
        var posMenu = new ToolStripMenuItem("Позиция на панели задач");
        var topEdgeItem = new ToolStripMenuItem("Поверх края панели (не мешает иконкам)") { Checked = true };
        var onBarItem = new ToolStripMenuItem("Прямо внутри панели задач");

        topEdgeItem.Click += (_, _) =>
        {
            _toad.PerchMode = TaskbarPerchMode.TopEdge;
            _toad.RefreshBounds();
            topEdgeItem.Checked = true;
            onBarItem.Checked = false;
        };
        onBarItem.Click += (_, _) =>
        {
            _toad.PerchMode = TaskbarPerchMode.OnTaskbar;
            _toad.RefreshBounds();
            topEdgeItem.Checked = false;
            onBarItem.Checked = true;
        };
        posMenu.DropDownItems.Add(topEdgeItem);
        posMenu.DropDownItems.Add(onBarItem);
        menu.Items.Add(posMenu);

        // Scale submenu
        var scaleMenu = new ToolStripMenuItem("Размер жабы");
        int[] scales = { 2, 3, 4, 5 };
        string[] labels = { "2x (Маленькая)", "3x (Средняя)", "4x (Крупная)", "5x (Гигантская)" };
        var scaleItems = new List<ToolStripMenuItem>();

        for (int i = 0; i < scales.Length; i++)
        {
            int s = scales[i];
            var item = new ToolStripMenuItem(labels[i]) { Checked = (s == _toad.Scale) };
            item.Click += (_, _) =>
            {
                _toad.Scale = s;
                _toad.RefreshBounds();
                foreach (var si in scaleItems) si.Checked = false;
                item.Checked = true;
            };
            scaleItems.Add(item);
            scaleMenu.DropDownItems.Add(item);
        }
        menu.Items.Add(scaleMenu);

        menu.Items.Add(new ToolStripSeparator());

        var scratchNow = new ToolStripMenuItem("Почесать голову");
        scratchNow.Click += (_, _) => _toad.TriggerScratchNow();
        menu.Items.Add(scratchNow);

        var hopNow = new ToolStripMenuItem("Прыгнуть!");
        hopNow.Click += (_, _) => _toad.TriggerHopNow();
        menu.Items.Add(hopNow);

        menu.Items.Add(new ToolStripSeparator());

        var exitItem = new ToolStripMenuItem("Выход");
        exitItem.Click += (_, _) => Close();
        menu.Items.Add(exitItem);

        return menu;
    }

    private void OnOverlayMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            _menu.Show(Cursor.Position);
            return;
        }

        if (e.Button == MouseButtons.Left)
        {
            _mouseDown = true;
            _isDragging = false;
            _mouseDownScreen = Cursor.Position;
        }
    }

    private void OnOverlayMouseMove(object? sender, MouseEventArgs e)
    {
        if (!_mouseDown) return;

        var cur = Cursor.Position;
        if (!_isDragging)
        {
            if (Math.Abs(cur.X - _mouseDownScreen.X) > 6 || Math.Abs(cur.Y - _mouseDownScreen.Y) > 6)
            {
                _isDragging = true;
                _toad.BeginDrag();
            }
        }

        if (_isDragging)
        {
            _toad.DragTo(cur.X, cur.Y);
        }
    }

    private void OnOverlayMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || !_mouseDown) return;
        _mouseDown = false;

        if (_isDragging)
        {
            _isDragging = false;
            _toad.EndDrag();
        }
        else
        {
            // Quick click on the toad -> pet it!
            _toad.Pet();
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        double now = _clock.Elapsed.TotalSeconds;
        float dt = (float)Math.Clamp(now - _lastTimeSec, 0.001, 0.05);
        _lastTimeSec = now;

        // Periodically refresh taskbar position in case resolution/taskbar changed
        if (now - _lastBoundsRefreshSec > 2.0)
        {
            _lastBoundsRefreshSec = now;
            _toad.RefreshBounds();
        }

        // Periodically re-assert topmost over the Windows taskbar without stealing focus
        if (!_menuOpen && now - _lastTopmostRefreshSec > 0.35)
        {
            _lastTopmostRefreshSec = now;
            NativeMethods.SetWindowPos(
                Handle,
                NativeMethods.HWND_TOPMOST,
                0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
        }

        NativeMethods.GetCursorPos(out var pt);
        _toad.Update(dt, new Point(pt.X, pt.Y));

        RenderFrame();
    }

    private void RenderFrame()
    {
        var screen = Screen.PrimaryScreen ?? Screen.AllScreens[0];
        var spriteRect = _toad.GetSpriteScreenRect();

        // Keep the compact layered window centered around the toad, clamped to screen bounds
        int desiredLeft = (int)MathF.Round(_toad.X - CanvasWidth / 2f);
        int desiredTop = Math.Min(
            screen.Bounds.Bottom - CanvasHeight,
            spriteRect.Top - 120);

        _winLeft = Math.Clamp(desiredLeft, screen.Bounds.Left - 80, screen.Bounds.Right - CanvasWidth + 80);
        _winTop = Math.Clamp(desiredTop, screen.Bounds.Top - 80, screen.Bounds.Bottom - CanvasHeight);

        _canvas.Clear();

        // 1. Subtle pixel-art shadow on the taskbar right below the toad
        float altitude = MathF.Max(0f, _toad.GroundY - _toad.Y);
        float shadowScale = Math.Clamp(1f - altitude / 260f, 0.35f, 1f);
        int shadowAlpha = (int)(78 * shadowScale);
        if (shadowAlpha > 8)
        {
            int sw = (int)(16 * _toad.Scale * shadowScale);
            int sh = Math.Max(2, _toad.Scale);
            int sx = (int)MathF.Round(_toad.X - sw / 2f) - _winLeft;
            int sy = (int)MathF.Round(_toad.GroundY - sh / 2f) - _winTop;
            _canvas.FillRect(sx, sy, sw, sh, Color.FromArgb(shadowAlpha, 0, 0, 0));
            _canvas.FillRect(sx + _toad.Scale, sy + sh, Math.Max(0, sw - _toad.Scale * 2), Math.Max(1, sh / 2), Color.FromArgb(shadowAlpha / 2, 0, 0, 0));
        }

        // 2. Pixel toad sprite
        int localSpriteX = spriteRect.Left - _winLeft;
        int localSpriteY = spriteRect.Top - _winTop;
        SpriteArt.DrawToad(
            _canvas,
            _toad.CurrentPose,
            localSpriteX,
            localSpriteY,
            _toad.Scale,
            _toad.FacingRight,
            _toad.LookDx,
            _toad.LookDy);

        // 3. Elastic pixel-art tongue when attacking!
        if (_toad.TongueVisible)
        {
            var (mx, my) = _toad.GetMouthScreenPos();
            _canvas.DrawPixelTongue(
                (int)MathF.Round(mx) - _winLeft,
                (int)MathF.Round(my) - _winTop,
                (int)MathF.Round(_toad.TongueTipX) - _winLeft,
                (int)MathF.Round(_toad.TongueTipY) - _winTop,
                _toad.Scale);
        }

        // 4. Particles (landing dust, tongue-slap sparkles, pet hearts!)
        foreach (var p in _toad.Particles)
        {
            float alphaRatio = Math.Clamp(p.Life / p.MaxLife, 0f, 1f);
            int a = (int)(p.Color.A * alphaRatio);
            if (a <= 4) continue;

            int px = (int)MathF.Round(p.X) - _winLeft;
            int py = (int)MathF.Round(p.Y) - _winTop;
            var col = Color.FromArgb(a, p.Color.R, p.Color.G, p.Color.B);

            if (p.IsHeart)
            {
                DrawPixelHeart(px, py, p.PixelSize, col);
            }
            else
            {
                _canvas.FillRect(px, py, p.PixelSize, p.PixelSize, col);
            }
        }

        PushLayeredBitmap();
    }

    private void DrawPixelHeart(int cx, int cy, int s, Color c)
    {
        // Cute 5x5 pixel heart
        ReadOnlySpan<string> heart =
        [
            ".X.X.",
            "XXXXX",
            "XXXXX",
            ".XXX.",
            "..X.."
        ];
        int ox = cx - (5 * s) / 2;
        int oy = cy - (5 * s) / 2;
        for (int y = 0; y < 5; y++)
            for (int x = 0; x < 5; x++)
                if (heart[y][x] == 'X')
                    _canvas.FillRect(ox + x * s, oy + y * s, s, s, c);
    }

    private void PushLayeredBitmap()
    {
        IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
        IntPtr memDc = NativeMethods.CreateCompatibleDC(screenDc);
        IntPtr hBitmap = IntPtr.Zero;
        IntPtr oldBitmap = IntPtr.Zero;

        try
        {
            hBitmap = _canvas.Bitmap.GetHbitmap(Color.FromArgb(0));
            oldBitmap = NativeMethods.SelectObject(memDc, hBitmap);

            var size = new NativeMethods.SIZE(CanvasWidth, CanvasHeight);
            var pointSource = new NativeMethods.POINT(0, 0);
            var topPos = new NativeMethods.POINT(_winLeft, _winTop);
            var blend = new NativeMethods.BLENDFUNCTION
            {
                BlendOp = NativeMethods.AC_SRC_OVER,
                BlendFlags = 0,
                SourceConstantAlpha = 255,
                AlphaFormat = NativeMethods.AC_SRC_ALPHA
            };

            NativeMethods.UpdateLayeredWindow(
                Handle,
                screenDc,
                ref topPos,
                ref size,
                memDc,
                ref pointSource,
                0,
                ref blend,
                NativeMethods.ULW_ALPHA);
        }
        finally
        {
            if (oldBitmap != IntPtr.Zero)
                NativeMethods.SelectObject(memDc, oldBitmap);
            if (hBitmap != IntPtr.Zero)
                NativeMethods.DeleteObject(hBitmap);
            NativeMethods.DeleteDC(memDc);
            NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _frameTimer.Stop();
            _frameTimer.Dispose();
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _menu.Dispose();
            _icon.Dispose();
            _canvas.Dispose();
            _audio.Dispose();
        }
        base.Dispose(disposing);
    }
}
