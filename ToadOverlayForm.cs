using System.Diagnostics;

namespace PixelToad;

internal sealed class ToadOverlayForm : Form
{
    private const int CanvasWidth = 860;
    private const int CanvasHeight = 640;

    private readonly UserSettings _settings;
    private readonly RetroAudio _audio;
    private readonly ToadEntity _toad;
    private readonly PixelCanvas _canvas;
    private readonly System.Windows.Forms.Timer _frameTimer;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _lastTimeSec;
    private double _lastBoundsRefreshSec;
    private double _lastFullscreenCheckSec;

    private readonly NotifyIcon _trayIcon;
    private ContextMenuStrip _menu = null!;
    private Icon _icon;
    private bool _menuOpen;
    private bool _inGameMode;
    private bool _reassertingZOrder;

    private int _winLeft;
    private int _winTop;

    private bool _mouseDown;
    private bool _isDragging;
    private bool _isTongueSwinging;
    private Point _mouseDownScreen;

    public ToadOverlayForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(CanvasWidth, CanvasHeight);

        _settings = UserSettings.Load();

        _audio = new RetroAudio { Enabled = _settings.SoundEnabled };
        _toad = new ToadEntity(_audio)
        {
            Palette = _settings.Palette,
            Scale = _settings.Scale,
            PerchMode = _settings.PerchMode,
            TongueAttackEnabled = _settings.TongueAttackEnabled,
            NudgeCursorOnHit = _settings.NudgeCursorOnHit
        };
        _toad.RefreshBounds();

        _canvas = new PixelCanvas(CanvasWidth, CanvasHeight);
        _icon = SpriteArt.CreateTrayIcon(_toad.Palette);

        _trayIcon = new NotifyIcon
        {
            Icon = _icon,
            Text = Localization.TrayTooltip(_settings.Language),
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => _toad.TriggerHopNow();

        RebuildMenu();

        MouseDown += OnOverlayMouseDown;
        MouseMove += OnOverlayMouseMove;
        MouseUp += OnOverlayMouseUp;

        _frameTimer = new System.Windows.Forms.Timer { Interval = 16 };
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

        // Immediately reclaim Z-order above the taskbar if Shell_TrayWnd bumped in front on icon hover/update
        if (m.Msg == NativeMethods.WM_WINDOWPOSCHANGED
            && IsHandleCreated
            && !_menuOpen
            && !_inGameMode
            && !_reassertingZOrder)
        {
            EnsureAboveTaskbar();
        }
    }

    private void EnsureAboveTaskbar()
    {
        if (_reassertingZOrder || _menuOpen || _inGameMode || !IsHandleCreated) return;
        if (!NativeMethods.IsTaskbarAboveWindow(Handle)) return;

        _reassertingZOrder = true;
        try
        {
            NativeMethods.SetWindowPos(
                Handle,
                NativeMethods.HWND_TOPMOST,
                0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
        }
        finally
        {
            _reassertingZOrder = false;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _lastTimeSec = _clock.Elapsed.TotalSeconds;
        RenderFrame();
        _frameTimer.Start();
    }

    private void RebuildMenu()
    {
        var oldMenu = _menu;
        var lang = _settings.Language;

        var menu = new ContextMenuStrip { ShowItemToolTips = true };
        menu.Opened += (_, _) => _menuOpen = true;
        menu.Closed += (_, _) =>
        {
            _menuOpen = false;
            EnsureAboveTaskbar();
        };

        menu.Items.Add(new ToolStripMenuItem(Localization.MenuTitle(lang)) { Enabled = false });
        menu.Items.Add(new ToolStripSeparator());

        var pauseItem = new ToolStripMenuItem(Localization.MenuPause(lang))
        {
            CheckOnClick = true,
            Checked = _toad.Paused
        };
        pauseItem.CheckedChanged += (_, _) => _toad.Paused = pauseItem.Checked;
        menu.Items.Add(pauseItem);

        var gameModeItem = new ToolStripMenuItem(Localization.MenuGameMode(lang))
        {
            CheckOnClick = true,
            Checked = _settings.GameModeEnabled,
            ToolTipText = Localization.MenuGameModeTip(lang)
        };
        gameModeItem.CheckedChanged += (_, _) =>
        {
            _settings.GameModeEnabled = gameModeItem.Checked;
            _settings.Save();
            if (!_settings.GameModeEnabled && _inGameMode)
                SetGameModeActive(false);
        };
        menu.Items.Add(gameModeItem);

        var tongueItem = new ToolStripMenuItem(Localization.MenuTongueAttack(lang))
        {
            CheckOnClick = true,
            Checked = _toad.TongueAttackEnabled
        };
        tongueItem.CheckedChanged += (_, _) =>
        {
            _toad.TongueAttackEnabled = tongueItem.Checked;
            _settings.TongueAttackEnabled = tongueItem.Checked;
            _settings.Save();
        };
        menu.Items.Add(tongueItem);

        var nudgeItem = new ToolStripMenuItem(Localization.MenuNudgeCursor(lang))
        {
            CheckOnClick = true,
            Checked = _toad.NudgeCursorOnHit,
            ToolTipText = Localization.MenuNudgeCursorTip(lang)
        };
        nudgeItem.CheckedChanged += (_, _) =>
        {
            _toad.NudgeCursorOnHit = nudgeItem.Checked;
            _settings.NudgeCursorOnHit = nudgeItem.Checked;
            _settings.Save();
        };
        menu.Items.Add(nudgeItem);

        var soundItem = new ToolStripMenuItem(Localization.MenuSound(lang))
        {
            CheckOnClick = true,
            Checked = _audio.Enabled
        };
        soundItem.CheckedChanged += (_, _) =>
        {
            _audio.Enabled = soundItem.Checked;
            _settings.SoundEnabled = soundItem.Checked;
            _settings.Save();
        };
        menu.Items.Add(soundItem);

        var autostartItem = new ToolStripMenuItem(Localization.MenuAutostart(lang))
        {
            CheckOnClick = true,
            Checked = AutostartManager.IsEnabled()
        };
        autostartItem.CheckedChanged += (_, _) =>
        {
            if (!AutostartManager.SetEnabled(autostartItem.Checked))
                autostartItem.Checked = AutostartManager.IsEnabled();
        };
        menu.Items.Add(autostartItem);

        menu.Items.Add(new ToolStripSeparator());

        // Toad color palette submenu
        var paletteMenu = new ToolStripMenuItem(Localization.MenuPalette(lang));
        var paletteItems = new List<ToolStripMenuItem>();
        foreach (var pal in Enum.GetValues<ToadPalette>())
        {
            var p = pal;
            var item = new ToolStripMenuItem(Localization.PaletteName(p, lang))
            {
                Checked = (_toad.Palette == p)
            };
            item.Click += (_, _) =>
            {
                _toad.Palette = p;
                _settings.Palette = p;
                _settings.Save();
                foreach (var pi in paletteItems) pi.Checked = false;
                item.Checked = true;
                UpdateTrayIcon(p);
            };
            paletteItems.Add(item);
            paletteMenu.DropDownItems.Add(item);
        }
        menu.Items.Add(paletteMenu);

        // Perch position submenu
        var posMenu = new ToolStripMenuItem(Localization.MenuPosition(lang));
        var topEdgeItem = new ToolStripMenuItem(Localization.MenuPosTopEdge(lang))
        {
            Checked = _toad.PerchMode == TaskbarPerchMode.TopEdge
        };
        var onBarItem = new ToolStripMenuItem(Localization.MenuPosOnBar(lang))
        {
            Checked = _toad.PerchMode == TaskbarPerchMode.OnTaskbar
        };
        topEdgeItem.Click += (_, _) =>
        {
            _toad.PerchMode = TaskbarPerchMode.TopEdge;
            _settings.PerchMode = TaskbarPerchMode.TopEdge;
            _settings.Save();
            _toad.RefreshBounds();
            topEdgeItem.Checked = true;
            onBarItem.Checked = false;
        };
        onBarItem.Click += (_, _) =>
        {
            _toad.PerchMode = TaskbarPerchMode.OnTaskbar;
            _settings.PerchMode = TaskbarPerchMode.OnTaskbar;
            _settings.Save();
            _toad.RefreshBounds();
            topEdgeItem.Checked = false;
            onBarItem.Checked = true;
        };
        posMenu.DropDownItems.Add(topEdgeItem);
        posMenu.DropDownItems.Add(onBarItem);
        menu.Items.Add(posMenu);

        // Scale submenu
        var scaleMenu = new ToolStripMenuItem(Localization.MenuScale(lang));
        int[] scales = { 2, 3, 4, 5 };
        var scaleItems = new List<ToolStripMenuItem>();
        foreach (int s in scales)
        {
            int chosen = s;
            var item = new ToolStripMenuItem(Localization.ScaleLabel(chosen, lang))
            {
                Checked = (_toad.Scale == chosen)
            };
            item.Click += (_, _) =>
            {
                _toad.Scale = chosen;
                _settings.Scale = chosen;
                _settings.Save();
                _toad.RefreshBounds();
                foreach (var si in scaleItems) si.Checked = false;
                item.Checked = true;
            };
            scaleItems.Add(item);
            scaleMenu.DropDownItems.Add(item);
        }
        menu.Items.Add(scaleMenu);

        // Language submenu
        var langMenu = new ToolStripMenuItem(Localization.MenuLanguage(lang));
        var ruItem = new ToolStripMenuItem("Русский") { Checked = lang == AppLanguage.Ru };
        var enItem = new ToolStripMenuItem("English") { Checked = lang == AppLanguage.En };
        ruItem.Click += (_, _) => SetLanguage(AppLanguage.Ru);
        enItem.Click += (_, _) => SetLanguage(AppLanguage.En);
        langMenu.DropDownItems.Add(ruItem);
        langMenu.DropDownItems.Add(enItem);
        menu.Items.Add(langMenu);

        menu.Items.Add(new ToolStripSeparator());

        var scratchNow = new ToolStripMenuItem(Localization.MenuScratchNow(lang));
        scratchNow.Click += (_, _) => _toad.TriggerScratchNow();
        menu.Items.Add(scratchNow);

        var yawnNow = new ToolStripMenuItem(Localization.MenuYawnNow(lang));
        yawnNow.Click += (_, _) => _toad.TriggerYawnNow();
        menu.Items.Add(yawnNow);

        var hopNow = new ToolStripMenuItem(Localization.MenuHopNow(lang));
        hopNow.Click += (_, _) => _toad.TriggerHopNow();
        menu.Items.Add(hopNow);

        var adviceItem = new ToolStripMenuItem(Localization.MenuGamingAdvice(lang));
        adviceItem.Click += (_, _) => MessageBox.Show(
            Localization.GamingAdviceBody(_settings.Language),
            Localization.GamingAdviceTitle(_settings.Language),
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
        menu.Items.Add(adviceItem);

        menu.Items.Add(new ToolStripSeparator());

        var exitItem = new ToolStripMenuItem(Localization.MenuExit(lang));
        exitItem.Click += (_, _) => Close();
        menu.Items.Add(exitItem);

        _menu = menu;
        _trayIcon.ContextMenuStrip = _menu;
        _trayIcon.Text = Localization.TrayTooltip(lang);

        oldMenu?.Dispose();
    }

    private void SetLanguage(AppLanguage language)
    {
        if (_settings.Language == language) return;
        _settings.Language = language;
        _settings.Save();
        BeginInvoke(RebuildMenu);
    }

    private void UpdateTrayIcon(ToadPalette palette)
    {
        var oldIcon = _icon;
        _icon = SpriteArt.CreateTrayIcon(palette);
        _trayIcon.Icon = _icon;
        oldIcon.Dispose();
    }

    private void SetGameModeActive(bool active)
    {
        if (_inGameMode == active) return;
        _inGameMode = active;

        if (_inGameMode)
        {
            // Hide completely and throttle polling while fullscreen game/video runs
            NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE);
            _frameTimer.Interval = 450;
        }
        else
        {
            _lastTimeSec = _clock.Elapsed.TotalSeconds;
            _frameTimer.Interval = 16;
            _toad.RefreshBounds();
            NativeMethods.ShowWindow(Handle, NativeMethods.SW_SHOWNOACTIVATE);
            NativeMethods.SetWindowPos(
                Handle,
                NativeMethods.HWND_TOPMOST,
                0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
            RenderFrame();
        }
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
            var cur = Cursor.Position;

            // Whenever the tongue is out, clicking catches the tongue (never accidentally grabs the toad body!)
            if (_toad.TongueVisible)
            {
                _mouseDown = true;
                _isDragging = false;
                _isTongueSwinging = true;
                _toad.BeginTongueSwing(cur.X, cur.Y);
                return;
            }

            _mouseDown = true;
            _isDragging = false;
            _isTongueSwinging = false;
            _mouseDownScreen = cur;
        }
    }

    private void OnOverlayMouseMove(object? sender, MouseEventArgs e)
    {
        if (!_mouseDown) return;

        var cur = Cursor.Position;
        if (_isTongueSwinging)
        {
            _toad.UpdateTongueSwingAnchor(cur.X, cur.Y);
            return;
        }

        double now = _clock.Elapsed.TotalSeconds;

        if (!_isDragging)
        {
            if (Math.Abs(cur.X - _mouseDownScreen.X) > 6 || Math.Abs(cur.Y - _mouseDownScreen.Y) > 6)
            {
                _isDragging = true;
                _toad.BeginDrag(now);
            }
        }

        if (_isDragging)
        {
            _toad.DragTo(cur.X, cur.Y, now);
        }
    }

    private void OnOverlayMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || !_mouseDown) return;
        _mouseDown = false;

        if (_isTongueSwinging)
        {
            _isTongueSwinging = false;
            _toad.EndTongueSwing();
            return;
        }

        if (_isDragging)
        {
            _isDragging = false;
            _toad.EndDrag(_clock.Elapsed.TotalSeconds);
        }
        else
        {
            _toad.Pet();
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        double now = _clock.Elapsed.TotalSeconds;

        // Check fullscreen state for Game Mode (~every 0.45s)
        if (_settings.GameModeEnabled && !_isDragging && !_isTongueSwinging && now - _lastFullscreenCheckSec >= 0.45)
        {
            _lastFullscreenCheckSec = now;
            bool fullscreen = NativeMethods.IsFullscreenAppActive(Handle);
            if (fullscreen != _inGameMode)
                SetGameModeActive(fullscreen);
        }

        // Completely dormant while fullscreen Game Mode is active (zero overlay, zero input/cursor calls)
        if (_inGameMode)
            return;

        float dt = (float)Math.Clamp(now - _lastTimeSec, 0.001, 0.05);
        _lastTimeSec = now;

        if (now - _lastBoundsRefreshSec > 2.0)
        {
            _lastBoundsRefreshSec = now;
            _toad.RefreshBounds();
        }

        // Fast Z-order guard every frame (~1µs check): prevents taskbar icon hover flicker!
        EnsureAboveTaskbar();

        NativeMethods.GetCursorPos(out var pt);

        // Keep tongue swing anchor synced smoothly; if toad detached (e.g. splatted onto ceiling!) release swing state
        if (_isTongueSwinging)
        {
            if (_toad.State != ToadState.TongueSwing)
            {
                _isTongueSwinging = false;
                _mouseDown = false;
            }
            else if ((NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) == 0)
            {
                _isTongueSwinging = false;
                _mouseDown = false;
                _toad.EndTongueSwing();
            }
            else
            {
                _toad.UpdateTongueSwingAnchor(pt.X, pt.Y);
            }
        }

        _toad.Update(dt, new Point(pt.X, pt.Y));

        if (_isTongueSwinging && _toad.State != ToadState.TongueSwing)
        {
            _isTongueSwinging = false;
            _mouseDown = false;
        }

        RenderFrame();
    }

    private void RenderFrame()
    {
        var screen = Screen.PrimaryScreen ?? Screen.AllScreens[0];
        var spriteRect = _toad.GetSpriteScreenRect();

        int desiredLeft;
        int desiredTop;
        if (_toad.State == ToadState.TongueSwing)
        {
            // Center layered canvas on midpoint between toad and cursor so stretched tongue NEVER clips!
            float midX = (_toad.X + _toad.TongueTipX) * 0.5f;
            float midY = ((_toad.Y - _toad.SpriteHeightPx * 0.5f) + _toad.TongueTipY) * 0.5f;
            desiredLeft = (int)MathF.Round(midX - CanvasWidth / 2f);
            desiredTop = (int)MathF.Round(midY - CanvasHeight / 2f);
        }
        else
        {
            desiredLeft = (int)MathF.Round(_toad.X - CanvasWidth / 2f);
            desiredTop = Math.Min(
                screen.Bounds.Bottom - CanvasHeight,
                spriteRect.Top - 120);
        }

        _winLeft = Math.Clamp(desiredLeft, screen.Bounds.Left - 120, screen.Bounds.Right - CanvasWidth + 120);
        _winTop = Math.Clamp(desiredTop, screen.Bounds.Top - 120, screen.Bounds.Bottom - CanvasHeight + 40);

        _canvas.Clear();

        // 1. Pixel-art shadow on taskbar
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

        // 2. Toad sprite in selected palette
        int localSpriteX = spriteRect.Left - _winLeft;
        int localSpriteY = spriteRect.Top - _winTop;
        SpriteArt.DrawToad(
            _canvas,
            _toad.CurrentPose,
            _toad.Palette,
            localSpriteX,
            localSpriteY,
            _toad.Scale,
            _toad.FacingRight,
            _toad.LookDx,
            _toad.LookDy);

        // 3. Elastic pixel-art tongue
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

        // 4. Particles (dust, sparkles, hearts)
        foreach (var p in _toad.Particles)
        {
            float alphaRatio = Math.Clamp(p.Life / p.MaxLife, 0f, 1f);
            int a = (int)(p.Color.A * alphaRatio);
            if (a <= 4) continue;

            int px = (int)MathF.Round(p.X) - _winLeft;
            int py = (int)MathF.Round(p.Y) - _winTop;
            var col = Color.FromArgb(a, p.Color.R, p.Color.G, p.Color.B);

            if (p.IsHeart)
                DrawPixelHeart(px, py, p.PixelSize, col);
            else
                _canvas.FillRect(px, py, p.PixelSize, p.PixelSize, col);
        }

        PushLayeredBitmap();
    }

    private void DrawPixelHeart(int cx, int cy, int s, Color c)
    {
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
