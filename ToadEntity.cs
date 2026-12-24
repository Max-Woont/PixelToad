namespace PixelToad;

internal enum ToadState
{
    Idle,
    Blinking,
    Scratching,
    Yawning,
    CrouchHop,
    Airborne,
    WallSliding,
    CeilingStuck,
    Landing,
    AimingTongue,
    TongueExtending,
    TongueRetracting,
    TongueSwing,
    Satisfied,
    Dragged
}

internal enum TaskbarPerchMode
{
    TopEdge,     // Feet rest on top border of the taskbar (doesn't block icons)
    OnTaskbar    // Feet rest near bottom of the taskbar (hops right across the taskbar)
}

internal sealed class PixelParticle
{
    public float X;
    public float Y;
    public float Vx;
    public float Vy;
    public float Life;
    public float MaxLife;
    public Color Color;
    public int PixelSize;
    public bool IsHeart;
}

internal sealed class ToadEntity
{
    private readonly Random _rng = new();
    private readonly RetroAudio _audio;

    // Position in screen coordinates (bottom-center of the toad's feet!)
    public float X { get; set; }
    public float Y { get; set; }
    public float GroundY { get; private set; }

    public float Vx { get; private set; }
    public float Vy { get; private set; }
    public bool FacingRight { get; private set; } = true;

    public int Scale { get; set; } = 3;
    public ToadPalette Palette { get; set; } = ToadPalette.SwampToad;
    public TaskbarPerchMode PerchMode { get; set; } = TaskbarPerchMode.TopEdge;

    public bool Paused { get; set; }
    public bool TongueAttackEnabled { get; set; } = true;
    public bool NudgeCursorOnHit { get; set; } = true;

    public ToadState State { get; private set; } = ToadState.Idle;
    public ToadPose CurrentPose { get; private set; } = ToadPose.Idle1;

    // Eye tracking direction (-1..+1)
    public int LookDx { get; private set; }
    public int LookDy { get; private set; }

    // Tongue state in screen coordinates
    public bool TongueVisible => State is ToadState.TongueExtending
                                       or ToadState.TongueRetracting
                                       or ToadState.TongueSwing;
    public float TongueTipX { get; private set; }
    public float TongueTipY { get; private set; }
    private float _tongueTargetX;
    private float _tongueTargetY;
    private float _tongueProgress;
    private bool _tongueHitCursor;
    private float _swingRopeLength;
    private float _swingRelX;        // Toad center X relative to cursor anchor
    private float _swingRelY;        // Toad center Y relative to cursor anchor
    private float _swingRelVx;       // Toad velocity X relative to cursor anchor
    private float _swingRelVy;       // Toad velocity Y relative to cursor anchor
    private float _swingAnimTimer;
    private float _swingAnchorX;
    private float _swingAnchorY;
    private float _prevSwingAnchorX;
    private float _prevSwingAnchorY;
    private float _smoothAnchorVx;
    private float _smoothAnchorVy;

    // Drag & throw inertia tracking (ring buffer of recent drag samples)
    private readonly Queue<(float x, float y, double t)> _dragSamples = new();
    private bool _wasThrown;
    private bool _launchedFromTongue;
    private int _bounceCount;
    private float _midAirHappyTimer;
    private bool _wallOnRight;
    private float _slideDustTimer;

    // Timers & AI state
    private float _stateTimer;
    private float _breathTimer;
    private float _nextActionTimer = 1.4f;
    private float _nextBlinkTimer = 2.4f;
    private float _yawnCooldown = 12f;
    private float _tongueCooldown;
    private float _scratchAnimTimer;
    private int _scratchStep;
    private int _remainingHops;
    private int _hopDir = 1;
    private bool _doubleBlinkPending;
    private float _dragAnimTimer;

    // Screen/taskbar bounds
    private Rectangle _taskbarRect;
    private Rectangle _screenBounds;

    public List<PixelParticle> Particles { get; } = new();

    public int SpriteWidthPx => SpriteArt.Width * Scale;
    public int SpriteHeightPx => SpriteArt.Height * Scale;

    public ToadEntity(RetroAudio audio)
    {
        _audio = audio;
        RefreshBounds();
        X = _screenBounds.Left + _screenBounds.Width * 0.65f;
        Y = GroundY;
    }

    public void RefreshBounds()
    {
        var screen = Screen.PrimaryScreen ?? Screen.AllScreens[0];
        _screenBounds = screen.Bounds;
        _taskbarRect = NativeMethods.GetTaskbarRect();

        GroundY = PerchMode == TaskbarPerchMode.TopEdge
            ? _taskbarRect.Top + Scale * 2
            : _taskbarRect.Bottom - 2;

        if (State != ToadState.Airborne && State != ToadState.Dragged && State != ToadState.TongueSwing && State != ToadState.WallSliding && State != ToadState.CeilingStuck)
        {
            if (Y < GroundY - 4f)
            {
                // Never teleport down — fall naturally if above ground
                State = ToadState.Airborne;
                CurrentPose = ToadPose.JumpFall;
            }
            else
            {
                Y = GroundY;
            }
        }

        ClampHorizontal();
    }

    public Rectangle GetSpriteScreenRect()
    {
        int left = (int)MathF.Round(X - SpriteWidthPx / 2f);
        int top = (int)MathF.Round(Y - (SpriteArt.Height - 1) * Scale);
        return new Rectangle(left, top, SpriteWidthPx, SpriteHeightPx);
    }

    public (float x, float y) GetMouthScreenPos()
    {
        var rect = GetSpriteScreenRect();
        var (mxLocal, myLocal) = SpriteArt.GetLocalMouth(CurrentPose);
        float localX = FacingRight ? mxLocal : (SpriteArt.Width - mxLocal);
        return (rect.Left + localX * Scale, rect.Top + myLocal * Scale);
    }

    /// <summary>
    /// Returns true if a screen point is on or right next to the extended pink tongue (so clicking grabs it!).
    /// </summary>
    public bool IsPointOnTongue(int px, int py)
    {
        if (!TongueVisible) return false;
        var (mx, my) = GetMouthScreenPos();
        float tx = TongueTipX;
        float ty = TongueTipY;

        // Distance from point to tongue line segment
        float abx = tx - mx;
        float aby = ty - my;
        float lenSq = abx * abx + aby * aby;
        float t = lenSq > 1f ? Math.Clamp(((px - mx) * abx + (py - my) * aby) / lenSq, 0f, 1f) : 0f;
        float closestX = mx + abx * t;
        float closestY = my + aby * t;
        float dist = MathF.Sqrt((px - closestX) * (px - closestX) + (py - closestY) * (py - closestY));
        return dist <= Math.Max(22f, Scale * 8f);
    }

    public void BeginTongueSwing(float anchorX, float anchorY)
    {
        State = ToadState.TongueSwing;
        CurrentPose = ToadPose.TongueHang1;
        _swingAnchorX = anchorX;
        _swingAnchorY = anchorY;
        _prevSwingAnchorX = anchorX;
        _prevSwingAnchorY = anchorY;
        _smoothAnchorVx = 0f;
        _smoothAnchorVy = 0f;
        TongueTipX = anchorX;
        TongueTipY = anchorY;
        _swingAnimTimer = 0f;
        _wasThrown = true;
        _bounceCount = 0;

        // Preserve exact tongue length & relative position at the moment of grab!
        float halfH = SpriteHeightPx * 0.5f;
        _swingRelX = X - anchorX;
        _swingRelY = (Y - halfH) - anchorY;
        float dist = MathF.Sqrt(_swingRelX * _swingRelX + _swingRelY * _swingRelY);
        _swingRopeLength = Math.Clamp(dist, 58f, 250f);
        _swingRelVx = Vx;
        _swingRelVy = Vy;

        _audio.PlayCroak();
        SpawnSlapBurst(anchorX, anchorY);
    }

    public void UpdateTongueSwingAnchor(float anchorX, float anchorY)
    {
        if (State != ToadState.TongueSwing) return;
        _swingAnchorX = anchorX;
        _swingAnchorY = anchorY;
        TongueTipX = anchorX;
        TongueTipY = anchorY;
    }

    public void EndTongueSwing()
    {
        if (State != ToadState.TongueSwing) return;

        // Slingshot release: combine exact relative orbital velocity + moving cursor velocity!
        float launchVx = _swingRelVx * 1.08f + _smoothAnchorVx * 0.75f;
        float launchVy = _swingRelVy * 1.08f + _smoothAnchorVy * 0.75f;

        launchVx = Math.Clamp(launchVx, -2400f, 2400f);
        launchVy = Math.Clamp(launchVy, -1850f, 1400f);

        float speed = MathF.Sqrt(launchVx * launchVx + launchVy * launchVy);
        bool flung = speed > 130f;

        _tongueCooldown = 1.6f;

        if (flung || Y < GroundY - 2f)
        {
            State = ToadState.Airborne;
            Vx = flung ? launchVx : 0f;
            Vy = flung
                ? MathF.Min(launchVy, Y >= GroundY - 4f ? -MathF.Max(240f, MathF.Abs(launchVx) * 0.28f) : launchVy)
                : 40f;
            _wasThrown = flung;
            _launchedFromTongue = flung;
            _bounceCount = 0;
            if (MathF.Abs(Vx) > 25f)
                FacingRight = Vx > 0;
            CurrentPose = Vy < 30f ? ToadPose.JumpUp : ToadPose.JumpFall;
            if (flung)
            {
                _audio.PlayHop();
                SpawnDust(X, Y, 5);
            }
        }
        else
        {
            Y = GroundY;
            Vx = 0;
            Vy = 0;
            EnterLanding();
        }
    }

    public void TriggerScratchNow()
    {
        if (State is ToadState.Dragged or ToadState.Airborne or ToadState.TongueSwing or ToadState.WallSliding or ToadState.CeilingStuck) return;
        EnterScratch();
    }

    public void TriggerYawnNow()
    {
        if (State is ToadState.Dragged or ToadState.Airborne or ToadState.TongueSwing or ToadState.WallSliding or ToadState.CeilingStuck) return;
        EnterYawn();
    }

    public void TriggerHopNow()
    {
        if (State is ToadState.Dragged or ToadState.Airborne or ToadState.TongueSwing or ToadState.WallSliding or ToadState.CeilingStuck) return;
        _remainingHops = 1;
        _hopDir = FacingRight ? 1 : -1;
        EnterCrouchHop();
    }

    public void Pet()
    {
        if (State == ToadState.Dragged) return;

        _audio.PlayCroak();

        for (int i = 0; i < 3; i++)
        {
            Particles.Add(new PixelParticle
            {
                X = X + (i - 1) * 9 * Scale * 0.4f,
                Y = Y - SpriteHeightPx * 0.85f - i * 4,
                Vx = (float)(_rng.NextDouble() * 30 - 15),
                Vy = -35f - (float)_rng.NextDouble() * 25f,
                Life = 0.9f + i * 0.12f,
                MaxLife = 0.9f + i * 0.12f,
                Color = Color.FromArgb(255, 248, 96, 138),
                PixelSize = Math.Max(2, Scale - 1),
                IsHeart = true
            });
        }

        // If petted mid-air or stuck/sliding on a wall/ceiling, show happy expression briefly WITHOUT freezing physics!
        if (State is ToadState.Airborne or ToadState.WallSliding or ToadState.CeilingStuck)
        {
            _midAirHappyTimer = 0.45f;
            CurrentPose = ToadPose.Happy;
            return;
        }

        State = ToadState.Satisfied;
        CurrentPose = ToadPose.Happy;
        _stateTimer = 0.95f;
    }

    public void BeginDrag(double nowSec)
    {
        State = ToadState.Dragged;
        CurrentPose = ToadPose.Dragged1;
        Vx = 0;
        Vy = 0;
        _wasThrown = false;
        _bounceCount = 0;
        _dragAnimTimer = 0;
        _dragSamples.Clear();
        _dragSamples.Enqueue((X, Y, nowSec));
    }

    public void DragTo(float screenX, float screenY, double nowSec)
    {
        if (State != ToadState.Dragged) return;

        float halfW = SpriteWidthPx * 0.5f;
        float topMin = _screenBounds.Top + SpriteHeightPx;
        float newX = Math.Clamp(screenX, _screenBounds.Left + halfW, _screenBounds.Right - halfW);
        float newY = Math.Clamp(screenY + SpriteHeightPx * 0.4f, topMin, GroundY);

        if (MathF.Abs(newX - X) > 2f)
            FacingRight = newX >= X;

        X = newX;
        Y = newY;

        _dragSamples.Enqueue((X, Y, nowSec));
        // Keep ~95ms rolling window for responsive, natural flick velocity
        while (_dragSamples.Count > 2 && nowSec - _dragSamples.Peek().t > 0.095)
            _dragSamples.Dequeue();
    }

    public void EndDrag(double nowSec)
    {
        if (State != ToadState.Dragged) return;

        // Discard stale samples if user held the toad still before releasing
        while (_dragSamples.Count > 1 && nowSec - _dragSamples.Peek().t > 0.11)
            _dragSamples.Dequeue();

        float launchVx = 0f;
        float launchVy = 0f;

        if (_dragSamples.Count >= 2)
        {
            var oldest = _dragSamples.Peek();
            double elapsed = nowSec - oldest.t;
            if (elapsed > 0.008)
            {
                launchVx = (float)((X - oldest.x) / elapsed);
                launchVy = (float)((Y - oldest.y) / elapsed);
            }
        }
        _dragSamples.Clear();

        // Clamp to lively, juicy fling speeds
        launchVx = Math.Clamp(launchVx * 1.15f, -2100f, 2100f);
        launchVy = Math.Clamp(launchVy * 1.12f, -1600f, 1100f);

        float speed = MathF.Sqrt(launchVx * launchVx + launchVy * launchVy);
        bool flung = speed > 140f;

        if (flung || Y < GroundY - 2)
        {
            State = ToadState.Airborne;
            Vx = flung ? launchVx : 0f;
            Vy = flung ? MathF.Min(launchVy, Y >= GroundY - 4 ? -MathF.Max(220f, MathF.Abs(launchVx) * 0.25f) : launchVy) : 40f;
            _wasThrown = flung;
            _launchedFromTongue = false;
            _bounceCount = 0;
            if (MathF.Abs(Vx) > 25f)
                FacingRight = Vx > 0;
            CurrentPose = Vy < 30f ? ToadPose.JumpUp : ToadPose.JumpFall;
            if (flung)
            {
                _audio.PlayHop();
                SpawnDust(X, Y, 4);
            }
        }
        else
        {
            Y = GroundY;
            Vx = 0;
            Vy = 0;
            EnterLanding();
        }
    }

    public void Update(float dt, Point cursorPos)
    {
        UpdateParticles(dt);

        if (Paused && State != ToadState.Dragged)
        {
            CurrentPose = ToadPose.BlinkClosed;
            return;
        }

        _breathTimer += dt;
        if (_tongueCooldown > 0) _tongueCooldown -= dt;
        if (_yawnCooldown > 0) _yawnCooldown -= dt;

        UpdateEyeGaze(cursorPos);

        if (TongueAttackEnabled
            && _tongueCooldown <= 0
            && !NativeMethods.IsAnyMouseButtonDown()
            && State is ToadState.Idle or ToadState.Blinking or ToadState.Scratching or ToadState.Yawning)
        {
            if (IsCursorInAttackRange(cursorPos))
            {
                EnterAimingTongue(cursorPos);
                return;
            }
        }

        switch (State)
        {
            case ToadState.Idle:
                UpdateIdle(dt);
                break;

            case ToadState.Blinking:
                UpdateBlinking(dt);
                break;

            case ToadState.Scratching:
                UpdateScratching(dt);
                break;

            case ToadState.Yawning:
                UpdateYawning(dt);
                break;

            case ToadState.CrouchHop:
                UpdateCrouchHop(dt);
                break;

            case ToadState.Airborne:
                UpdateAirborne(dt);
                break;

            case ToadState.WallSliding:
                UpdateWallSliding(dt);
                break;

            case ToadState.CeilingStuck:
                UpdateCeilingStuck(dt);
                break;

            case ToadState.Landing:
                UpdateLanding(dt);
                break;

            case ToadState.AimingTongue:
                UpdateAimingTongue(dt, cursorPos);
                break;

            case ToadState.TongueExtending:
                UpdateTongueExtending(dt, cursorPos);
                break;

            case ToadState.TongueRetracting:
                UpdateTongueRetracting(dt);
                break;

            case ToadState.TongueSwing:
                UpdateTongueSwing(dt);
                break;

            case ToadState.Satisfied:
                UpdateSatisfied(dt);
                break;

            case ToadState.Dragged:
                _dragAnimTimer += dt;
                CurrentPose = ((int)(_dragAnimTimer * 8) % 2 == 0) ? ToadPose.Dragged1 : ToadPose.Dragged2;
                break;
        }
    }

    private void UpdateEyeGaze(Point cursorPos)
    {
        float cx = X;
        float cy = Y - SpriteHeightPx * 0.6f;
        float dx = cursorPos.X - cx;
        float dy = cursorPos.Y - cy;
        float dist = MathF.Sqrt(dx * dx + dy * dy);

        if (dist < 320f * (Scale / 3f))
        {
            LookDx = MathF.Abs(dx) < 18 ? 0 : (dx > 0 ? 1 : -1);
            LookDy = dy < -45 ? -1 : 0;

            if (State == ToadState.Idle && dist < 240f * (Scale / 3f) && MathF.Abs(dx) > 25)
            {
                FacingRight = dx > 0;
            }
        }
        else
        {
            LookDx = 0;
            LookDy = 0;
        }
    }

    private bool IsCursorInAttackRange(Point cursorPos)
    {
        var (mx, my) = GetMouthScreenPos();
        float dx = cursorPos.X - mx;
        float dy = cursorPos.Y - my;
        float dist = MathF.Sqrt(dx * dx + dy * dy);

        float minDist = 26f * (Scale / 3f);
        float maxDist = 215f * (Scale / 3f);
        bool reasonableVertical = cursorPos.Y <= GroundY + 25;
        return dist >= minDist && dist <= maxDist && reasonableVertical;
    }

    private void UpdateIdle(float dt)
    {
        CurrentPose = ((int)(_breathTimer * 1.4f) % 2 == 0) ? ToadPose.Idle1 : ToadPose.Idle2;

        _nextBlinkTimer -= dt;
        if (_nextBlinkTimer <= 0)
        {
            _doubleBlinkPending = _rng.NextDouble() < 0.30;
            State = ToadState.Blinking;
            _stateTimer = 0;
            CurrentPose = ToadPose.BlinkHalf;
            return;
        }

        _nextActionTimer -= dt;
        if (_nextActionTimer <= 0)
        {
            double roll = _rng.NextDouble();
            if (roll < 0.48)
            {
                _remainingHops = _rng.Next(1, 4);
                ChooseHopDirection();
                EnterCrouchHop();
            }
            else if (roll < 0.83)
            {
                EnterScratch();
            }
            else if (roll < 0.90 && _yawnCooldown <= 0f)
            {
                EnterYawn();
            }
            else
            {
                FacingRight = !FacingRight;
                if (_rng.NextDouble() < 0.35) _audio.PlayCroak();
                _nextActionTimer = 1.2f + (float)_rng.NextDouble() * 1.8f;
            }
        }
    }

    private void UpdateBlinking(float dt)
    {
        _stateTimer += dt;
        if (_stateTimer < 0.055f)
            CurrentPose = ToadPose.BlinkHalf;
        else if (_stateTimer < 0.175f)
            CurrentPose = ToadPose.BlinkClosed;
        else if (_stateTimer < 0.23f)
            CurrentPose = ToadPose.BlinkHalf;
        else
        {
            if (_doubleBlinkPending)
            {
                _doubleBlinkPending = false;
                _stateTimer = -0.06f;
                CurrentPose = ToadPose.Idle1;
            }
            else
            {
                State = ToadState.Idle;
                CurrentPose = ToadPose.Idle1;
                _nextBlinkTimer = 2.0f + (float)_rng.NextDouble() * 3.2f;
            }
        }
    }

    private void EnterScratch()
    {
        State = ToadState.Scratching;
        _stateTimer = 1.55f + (float)_rng.NextDouble() * 0.9f;
        _scratchAnimTimer = 0;
        _scratchStep = 0;
        CurrentPose = ToadPose.Scratch1;
        _audio.PlayScratch();
    }

    private void UpdateScratching(float dt)
    {
        _stateTimer -= dt;
        _scratchAnimTimer += dt;

        if (_scratchAnimTimer >= 0.16f)
        {
            _scratchAnimTimer = 0;
            _scratchStep++;
            CurrentPose = (_scratchStep % 2 == 0) ? ToadPose.Scratch1 : ToadPose.Scratch2;
            if (_scratchStep % 3 == 0)
                _audio.PlayScratch();
        }

        if (_stateTimer <= 0)
        {
            State = ToadState.Idle;
            CurrentPose = ToadPose.Idle1;
            _nextBlinkTimer = 0.35f;
            _nextActionTimer = 1.6f + (float)_rng.NextDouble() * 2.2f;
        }
    }

    private void EnterYawn()
    {
        State = ToadState.Yawning;
        _stateTimer = 0f;
        _yawnCooldown = 24f + (float)_rng.NextDouble() * 18f;
        CurrentPose = ToadPose.YawnStart;
        _audio.PlayYawn();
    }

    private void UpdateYawning(float dt)
    {
        _stateTimer += dt;
        if (_stateTimer < 0.24f)
            CurrentPose = ToadPose.YawnStart;
        else if (_stateTimer < 1.38f)
            CurrentPose = ToadPose.YawnBig;
        else if (_stateTimer < 1.64f)
            CurrentPose = ToadPose.YawnStart;
        else if (_stateTimer < 1.84f)
            CurrentPose = ToadPose.BlinkClosed;
        else
        {
            State = ToadState.Idle;
            CurrentPose = ToadPose.Idle1;
            _nextBlinkTimer = 1.4f + (float)_rng.NextDouble() * 2.0f;
            _nextActionTimer = 1.8f + (float)_rng.NextDouble() * 2.4f;
        }
    }

    private void ChooseHopDirection()
    {
        float margin = Math.Max(140f, SpriteWidthPx * 2.5f);
        if (X < _screenBounds.Left + margin)
            _hopDir = 1;
        else if (X > _screenBounds.Right - margin)
            _hopDir = -1;
        else
            _hopDir = _rng.NextDouble() < 0.72 ? (FacingRight ? 1 : -1) : (FacingRight ? -1 : 1);

        FacingRight = _hopDir > 0;
    }

    private void EnterCrouchHop()
    {
        State = ToadState.CrouchHop;
        CurrentPose = ToadPose.Crouch;
        _stateTimer = 0.12f;
    }

    private void UpdateCrouchHop(float dt)
    {
        _stateTimer -= dt;
        if (_stateTimer <= 0)
        {
            State = ToadState.Airborne;
            CurrentPose = ToadPose.JumpUp;
            _wasThrown = false;
            _launchedFromTongue = false;
            _bounceCount = 0;
            float scaleFactor = Scale / 3f;
            float speedX = (155f + (float)_rng.NextDouble() * 85f) * scaleFactor;
            float jumpSpeed = (340f + (float)_rng.NextDouble() * 110f) * scaleFactor;
            Vx = _hopDir * speedX;
            Vy = -jumpSpeed;
            _audio.PlayHop();
            SpawnDust(X, GroundY, 4);
        }
    }

    private void UpdateAirborne(float dt)
    {
        float gravity = _wasThrown ? 1400f : 1150f * (Scale / 3f);

        // Lighter air drag so throws & slingshots carry juicy inertia across the screen
        if (_wasThrown)
            Vx *= MathF.Pow(0.94f, dt);

        X += Vx * dt;
        Vy += gravity * dt;
        Y += Vy * dt;

        // Left / right screen wall impact:
        // - Slingshot throw from tongue -> splat & slow WallSlide down the screen edge!
        // - Direct cursor drag throw -> crisp bounce off the wall!
        float halfW = SpriteWidthPx * 0.5f + 2;
        if (X < _screenBounds.Left + halfW)
        {
            X = _screenBounds.Left + halfW;
            if (_launchedFromTongue && MathF.Abs(Vx) > 150f && Y < GroundY - 16f)
            {
                EnterWallSlide(onRightWall: false);
                return;
            }
            Vx = MathF.Abs(Vx) * (_wasThrown ? 0.55f : 0.55f);
            FacingRight = true;
            _hopDir = 1;
            if (_wasThrown && MathF.Abs(Vx) > 60f)
            {
                _audio.PlaySlap();
                SpawnDust(X - halfW * 0.6f, Y - SpriteHeightPx * 0.4f, 6);
            }
        }
        else if (X > _screenBounds.Right - halfW)
        {
            X = _screenBounds.Right - halfW;
            if (_launchedFromTongue && MathF.Abs(Vx) > 150f && Y < GroundY - 16f)
            {
                EnterWallSlide(onRightWall: true);
                return;
            }
            Vx = -MathF.Abs(Vx) * (_wasThrown ? 0.55f : 0.55f);
            FacingRight = false;
            _hopDir = -1;
            if (_wasThrown && MathF.Abs(Vx) > 60f)
            {
                _audio.PlaySlap();
                SpawnDust(X + halfW * 0.6f, Y - SpriteHeightPx * 0.4f, 6);
            }
        }

        // Top ceiling impact:
        // - Slingshot throw from tongue -> splat flat upside-down onto the top ceiling, cling, then drop!
        // - Direct cursor drag throw -> bounce/scrape down with dust!
        float ceilingY = _screenBounds.Top + (SpriteArt.Height - 1) * Scale;
        if (Y < ceilingY)
        {
            Y = ceilingY;
            if (_launchedFromTongue && Vy < -140f)
            {
                EnterCeilingStuck();
                return;
            }
            Vy = MathF.Abs(Vy) * 0.25f;
            Vx *= 0.55f;
            _audio.PlaySlap();
            SpawnDust(X, _screenBounds.Top + 6, 7);
        }

        if (_wasThrown && MathF.Abs(Vx) > 35f)
            FacingRight = Vx > 0;

        if (_midAirHappyTimer > 0f)
        {
            _midAirHappyTimer -= dt;
            CurrentPose = ToadPose.Happy;
        }
        else
        {
            CurrentPose = Vy < 30f ? ToadPose.JumpUp : ToadPose.JumpFall;
        }

        // Ground impact on taskbar
        if (Y >= GroundY)
        {
            Y = GroundY;
            _midAirHappyTimer = 0f;

            // Only bounce/skip when flung horizontally; vertical drops always do a solid splat!
            bool strongHorizontalThrow = _wasThrown && MathF.Abs(Vx) >= 260f;
            if (strongHorizontalThrow && _bounceCount < 1)
            {
                _bounceCount++;
                Vy = -Math.Clamp(Vy * 0.30f, 150f, 320f);
                Vx *= 0.55f;
                _audio.PlaySlap();
                SpawnDust(X, GroundY, 7);
                CurrentPose = ToadPose.Land;
                return;
            }

            // Solid vertical splat (or visible ground slide after horizontal throw)
            bool hardFall = Vy > 360f;
            Vy = 0;
            if (!_wasThrown || MathF.Abs(Vx) < 110f)
                Vx = 0;
            else
                Vx *= 0.62f;

            if (hardFall)
                _audio.PlaySlap();

            _wasThrown = false;
            _launchedFromTongue = false;
            EnterLanding(hardFall);
        }
    }

    private void EnterWallSlide(bool onRightWall)
    {
        State = ToadState.WallSliding;
        _wallOnRight = onRightWall;
        FacingRight = onRightWall; // Flat belly & paws pressed flush against the screen border!
        CurrentPose = ToadPose.WallSlide;

        // Strong impact slowdown: absorbs horizontal momentum & turns into a sticky downward slide
        Vx = 0f;
        Vy = Math.Clamp(Vy * 0.25f, -120f, 140f);
        _stateTimer = 0.72f;
        _slideDustTimer = 0f;
        _wasThrown = false;
        _launchedFromTongue = false;

        _audio.PlaySlap();
        float wallX = onRightWall ? _screenBounds.Right - 4 : _screenBounds.Left + 4;
        SpawnWallSlideDust(wallX, Y - SpriteHeightPx * 0.5f, onRightWall, 7);
    }

    private void UpdateWallSliding(float dt)
    {
        // Sticky slow gravity slide down the screen edge!
        Vy += 380f * dt;
        Vy *= MathF.Pow(0.18f, dt); // Heavy wall friction keeps slide slow & clearly visible
        Vy = Math.Clamp(Vy, -90f, 165f);
        Y += Vy * dt;

        float halfW = SpriteWidthPx * 0.5f + 2;
        X = _wallOnRight ? (_screenBounds.Right - halfW) : (_screenBounds.Left + halfW);
        FacingRight = _wallOnRight;

        if (_midAirHappyTimer > 0f)
        {
            _midAirHappyTimer -= dt;
            CurrentPose = ToadPose.Happy;
        }
        else
        {
            CurrentPose = ToadPose.WallSlide;
        }

        // Emit visible friction dust puffs along the wall as she slides down!
        _slideDustTimer -= dt;
        if (_slideDustTimer <= 0f)
        {
            _slideDustTimer = 0.065f;
            float wallX = _wallOnRight ? _screenBounds.Right - 4 : _screenBounds.Left + 4;
            SpawnWallSlideDust(wallX, Y - SpriteHeightPx * 0.35f, _wallOnRight, 2);
        }

        // Reached the taskbar while sliding down the wall!
        if (Y >= GroundY)
        {
            Y = GroundY;
            Vy = 0f;
            Vx = 0f;
            FacingRight = !_wallOnRight; // Turn back inward toward the screen
            EnterLanding(hardSplat: true);
            return;
        }

        // Peel softly off the wall after sliding for a moment
        _stateTimer -= dt;
        if (_stateTimer <= 0f)
        {
            State = ToadState.Airborne;
            Vx = _wallOnRight ? -115f : 115f;
            Vy = 60f;
            FacingRight = !_wallOnRight;
            CurrentPose = ToadPose.JumpFall;
        }
    }

    private void EnterCeilingStuck()
    {
        State = ToadState.CeilingStuck;
        CurrentPose = ToadPose.CeilingSplat;
        Y = _screenBounds.Top + (SpriteArt.Height - 1) * Scale;
        Vx = Math.Clamp(Vx * 0.12f, -40f, 40f);
        Vy = 0f;
        _wasThrown = false;
        _launchedFromTongue = false;
        _tongueCooldown = 1.6f;
        _stateTimer = 0.72f;
        _slideDustTimer = 0f;

        _audio.PlaySlap();
        SpawnDust(X, _screenBounds.Top + 8, 8);
    }

    private void UpdateCeilingStuck(float dt)
    {
        // Brief tiny slide friction along the top glass right after impact
        if (MathF.Abs(Vx) > 2f)
        {
            X += Vx * dt;
            Vx *= MathF.Pow(0.02f, dt);
            ClampHorizontal();
        }
        else
        {
            Vx = 0f;
        }

        float baseCeilingY = _screenBounds.Top + (SpriteArt.Height - 1) * Scale;

        if (_midAirHappyTimer > 0f)
        {
            _midAirHappyTimer -= dt;
            CurrentPose = ToadPose.Happy;
        }
        else
        {
            CurrentPose = ToadPose.CeilingSplat;
        }

        _stateTimer -= dt;

        // Comical suction-slipping quiver right before dropping off the ceiling!
        if (_stateTimer < 0.24f)
        {
            float slip = (0.24f - _stateTimer) / 0.24f;
            Y = baseCeilingY + slip * Scale * 2f;
            _slideDustTimer -= dt;
            if (_slideDustTimer <= 0f)
            {
                _slideDustTimer = 0.08f;
                SpawnDust(X, _screenBounds.Top + 10, 2);
            }
        }
        else
        {
            Y = baseCeilingY;
        }

        // Lost grip -> plummet straight down to a big splat on the taskbar!
        if (_stateTimer <= 0f)
        {
            State = ToadState.Airborne;
            Vx = 0f;
            Vy = 55f;
            _wasThrown = false;
            _launchedFromTongue = false;
            CurrentPose = ToadPose.JumpFall;
            _audio.PlayCroak();
        }
    }

    private void EnterLanding(bool hardSplat = false)
    {
        State = ToadState.Landing;
        CurrentPose = ToadPose.Land;
        _stateTimer = (hardSplat || MathF.Abs(Vx) > 80f) ? 0.24f : 0.11f;
        _slideDustTimer = 0f;
        SpawnDust(X, GroundY, hardSplat ? 8 : (MathF.Abs(Vx) > 80f ? 7 : 5));
    }

    private void UpdateLanding(float dt)
    {
        // Visible ground skid/slide to a halt with trailing dust puffs!
        if (MathF.Abs(Vx) > 8f)
        {
            X += Vx * dt;
            Vx *= MathF.Pow(0.035f, dt);

            _slideDustTimer -= dt;
            if (_slideDustTimer <= 0f && MathF.Abs(Vx) > 55f)
            {
                _slideDustTimer = 0.05f;
                SpawnDust(X, GroundY, 2);
            }

            float halfW = SpriteWidthPx * 0.5f + 4;
            if (X < _screenBounds.Left + halfW)
            {
                X = _screenBounds.Left + halfW;
                Vx = 0f;
            }
            else if (X > _screenBounds.Right - halfW)
            {
                X = _screenBounds.Right - halfW;
                Vx = 0f;
            }
        }
        else
        {
            Vx = 0;
        }

        _stateTimer -= dt;
        if (_stateTimer <= 0 && MathF.Abs(Vx) < 35f)
        {
            Vx = 0;
            _remainingHops--;
            if (_remainingHops > 0)
            {
                float margin = SpriteWidthPx * 1.8f;
                if (X < _screenBounds.Left + margin) _hopDir = 1;
                else if (X > _screenBounds.Right - margin) _hopDir = -1;
                FacingRight = _hopDir > 0;
                EnterCrouchHop();
            }
            else
            {
                State = ToadState.Idle;
                CurrentPose = ToadPose.Idle1;
                _nextActionTimer = 1.3f + (float)_rng.NextDouble() * 2.4f;
                _nextBlinkTimer = 0.8f + (float)_rng.NextDouble() * 1.8f;
            }
        }
    }

    private void EnterAimingTongue(Point cursorPos)
    {
        FacingRight = cursorPos.X >= X;
        State = ToadState.AimingTongue;
        CurrentPose = ToadPose.Alert;
        _stateTimer = 0.16f;
        _tongueHitCursor = false;
    }

    private void UpdateAimingTongue(float dt, Point cursorPos)
    {
        FacingRight = cursorPos.X >= X;
        _stateTimer -= dt;
        if (_stateTimer <= 0)
        {
            var (mx, my) = GetMouthScreenPos();
            float dx = cursorPos.X - mx;
            float dy = cursorPos.Y - my;
            float dist = MathF.Sqrt(dx * dx + dy * dy);
            float maxReach = 245f * (Scale / 3f);

            if (dist > maxReach && dist > 1f)
            {
                _tongueTargetX = mx + dx / dist * maxReach;
                _tongueTargetY = my + dy / dist * maxReach;
            }
            else
            {
                _tongueTargetX = cursorPos.X;
                _tongueTargetY = cursorPos.Y;
            }

            TongueTipX = mx;
            TongueTipY = my;
            _tongueProgress = 0;
            State = ToadState.TongueExtending;
            CurrentPose = ToadPose.AttackOpen;
            _audio.PlayTongue();
        }
    }

    private void UpdateTongueExtending(float dt, Point cursorPos)
    {
        CurrentPose = ToadPose.AttackOpen;
        var (mx, my) = GetMouthScreenPos();

        _tongueProgress += dt * 10.5f;
        if (_tongueProgress >= 1f)
        {
            _tongueProgress = 1f;
            TongueTipX = _tongueTargetX;
            TongueTipY = _tongueTargetY;

            float hitDx = cursorPos.X - TongueTipX;
            float hitDy = cursorPos.Y - TongueTipY;
            float hitDist = MathF.Sqrt(hitDx * hitDx + hitDy * hitDy);
            if (hitDist <= 38f)
            {
                _tongueHitCursor = true;
                _audio.PlaySlap();
                SpawnSlapBurst(TongueTipX, TongueTipY);

                if (NudgeCursorOnHit && !NativeMethods.IsAnyMouseButtonDown())
                {
                    float pullDx = mx - cursorPos.X;
                    float pullDy = my - cursorPos.Y;
                    float len = MathF.Max(1f, MathF.Sqrt(pullDx * pullDx + pullDy * pullDy));
                    int nudge = 16;
                    NativeMethods.SetCursorPos(
                        cursorPos.X + (int)MathF.Round(pullDx / len * nudge),
                        cursorPos.Y + (int)MathF.Round(pullDy / len * nudge));
                }
            }

            // Original snappy timing (no sticking): catching the tongue is a fun reaction skill trick!
            State = ToadState.TongueRetracting;
        }
        else
        {
            float ease = 1f - MathF.Pow(1f - _tongueProgress, 2.2f);
            TongueTipX = mx + (_tongueTargetX - mx) * ease;
            TongueTipY = my + (_tongueTargetY - my) * ease;
        }
    }

    private void UpdateTongueSwing(float dt)
    {
        _swingAnimTimer += dt;

        // 2-DOF Elastic Bungee / Yo-Yo Tongue in the cursor's moving reference frame:
        // - r > L: springy rubbery tension along radial axis ONLY (bounces up/down when shaken, NEVER kills 360° spin!)
        // - r <= L: slack string! Toad falls freely straight down under gravity when above the cursor without spin,
        //           then catches with a juicy elastic BOING at the bottom!
        float safeDt = MathF.Max(0.004f, dt);
        float rawAnchorVx = Math.Clamp((_swingAnchorX - _prevSwingAnchorX) / safeDt, -2800f, 2800f);
        float rawAnchorVy = Math.Clamp((_swingAnchorY - _prevSwingAnchorY) / safeDt, -2800f, 2800f);
        _prevSwingAnchorX = _swingAnchorX;
        _prevSwingAnchorY = _swingAnchorY;

        float prevSmoothVx = _smoothAnchorVx;
        float prevSmoothVy = _smoothAnchorVy;
        float velAlpha = 1f - MathF.Exp(-safeDt * 30f);
        _smoothAnchorVx += (rawAnchorVx - _smoothAnchorVx) * velAlpha;
        _smoothAnchorVy += (rawAnchorVy - _smoothAnchorVy) * velAlpha;

        // Pivot acceleration drives both vertical bungee shaking AND circular 360° spinning!
        float accX = Math.Clamp((_smoothAnchorVx - prevSmoothVx) / safeDt, -18000f, 18000f);
        float accY = Math.Clamp((_smoothAnchorVy - prevSmoothVy) / safeDt, -18000f, 18000f);

        const int subSteps = 8;
        float subDt = dt / subSteps;
        float gravity = 900f;
        float driveGain = 1.45f;
        float L = MathF.Max(48f, _swingRopeLength);
        float springK = 165f;              // Juicy rubbery bounce (~2 Hz) when shaking up/down
        float radialDamp = 3.8f;           // Applied strictly along the rope axis (zero drag on 360° spin!)
        float maxStretch = L + 68f;        // Elastic stretch cap so tongue stays cleanly inside canvas

        for (int s = 0; s < subSteps; s++)
        {
            // Effective acceleration in cursor's frame (gravity + inertial force from moving cursor)
            _swingRelVx += (-accX * driveGain) * subDt;
            _swingRelVy += (gravity - accY * driveGain) * subDt;

            float dist = MathF.Sqrt(_swingRelX * _swingRelX + _swingRelY * _swingRelY);
            if (dist > L && dist > 0.001f)
            {
                float nx = _swingRelX / dist;
                float ny = _swingRelY / dist;
                float stretch = dist - L;

                // Purely radial Hooke spring + radial damping (conserves tangential 360° spin momentum!)
                float vRad = _swingRelVx * nx + _swingRelVy * ny;
                float aRad = -springK * stretch - radialDamp * vRad;

                _swingRelVx += nx * aRad * subDt;
                _swingRelVy += ny * aRad * subDt;
            }

            // Very light air drag so 360° loops spin freely by inertia
            float airDrag = MathF.Pow(0.82f, subDt);
            _swingRelVx *= airDrag;
            _swingRelVy *= airDrag;

            // Cap relative speed for clean stability
            float spdSq = _swingRelVx * _swingRelVx + _swingRelVy * _swingRelVy;
            const float maxSpd = 2400f;
            if (spdSq > maxSpd * maxSpd)
            {
                float inv = maxSpd / MathF.Sqrt(spdSq);
                _swingRelVx *= inv;
                _swingRelVy *= inv;
            }

            _swingRelX += _swingRelVx * subDt;
            _swingRelY += _swingRelVy * subDt;

            // Soft elastic stretch ceiling so extreme spins stay on-canvas without killing tangential velocity
            float newDist = MathF.Sqrt(_swingRelX * _swingRelX + _swingRelY * _swingRelY);
            if (newDist > maxStretch && newDist > 0.001f)
            {
                float nx = _swingRelX / newDist;
                float ny = _swingRelY / newDist;
                _swingRelX = nx * maxStretch;
                _swingRelY = ny * maxStretch;

                float vOut = _swingRelVx * nx + _swingRelVy * ny;
                if (vOut > 0f)
                {
                    _swingRelVx -= nx * vOut * 1.15f;
                    _swingRelVy -= ny * vOut * 1.15f;
                }
            }
        }

        // Convert back to world screen coordinates & velocity
        float halfH = SpriteHeightPx * 0.5f;
        X = _swingAnchorX + _swingRelX;
        Y = _swingAnchorY + _swingRelY + halfH;
        Vx = _smoothAnchorVx + _swingRelVx;
        Vy = _smoothAnchorVy + _swingRelVy;

        // Strong friction & visible wall/edge scraping if swung against screen borders!
        float halfW = SpriteWidthPx * 0.5f + 2;
        float ceilingY = _screenBounds.Top + (SpriteArt.Height - 1) * Scale;
        float bottomMax = _screenBounds.Bottom;
        bool scrapingLeft = false;
        bool scrapingRight = false;
        bool scrapingHoriz = false;

        // If swung hard up into the top edge of the screen while spinning by the tongue -> SPLAT & STICK to ceiling, then drop!
        if (Y <= ceilingY)
        {
            Y = ceilingY;
            if (_swingRelVy < -240f || Vy < -240f)
            {
                EnterCeilingStuck();
                return;
            }
            _swingRelY = (Y - halfH) - _swingAnchorY;
            if (_swingRelVy < 0f) _swingRelVy = -_swingRelVy * 0.22f;
            _swingRelVx *= MathF.Pow(0.08f, dt);
            scrapingHoriz = true;
        }

        if (X < _screenBounds.Left + halfW)
        {
            X = _screenBounds.Left + halfW;
            _swingRelX = X - _swingAnchorX;
            if (_swingRelVx < 0f) _swingRelVx = -_swingRelVx * 0.22f;
            _swingRelVy *= MathF.Pow(0.06f, dt); // Strong wall-slide braking!
            scrapingLeft = true;
        }
        else if (X > _screenBounds.Right - halfW)
        {
            X = _screenBounds.Right - halfW;
            _swingRelX = X - _swingAnchorX;
            if (_swingRelVx > 0f) _swingRelVx = -_swingRelVx * 0.22f;
            _swingRelVy *= MathF.Pow(0.06f, dt); // Strong wall-slide braking!
            scrapingRight = true;
        }

        if (Y > bottomMax)
        {
            Y = bottomMax;
            _swingRelY = (Y - halfH) - _swingAnchorY;
            if (_swingRelVy > 0f) _swingRelVy = -_swingRelVy * 0.22f;
            _swingRelVx *= MathF.Pow(0.08f, dt); // Strong floor friction!
            scrapingHoriz = true;
        }

        Vx = _smoothAnchorVx + _swingRelVx;
        Vy = _smoothAnchorVy + _swingRelVy;

        TongueTipX = _swingAnchorX;
        TongueTipY = _swingAnchorY;

        // Visual wall-slide pose & friction dust puffs when scraping screen borders!
        if (scrapingLeft || scrapingRight)
        {
            CurrentPose = ToadPose.WallSlide;
            FacingRight = scrapingRight;
            _slideDustTimer -= dt;
            if (_slideDustTimer <= 0f && MathF.Abs(Vy) > 35f)
            {
                _slideDustTimer = 0.055f;
                float wx = scrapingRight ? _screenBounds.Right - 4 : _screenBounds.Left + 4;
                SpawnWallSlideDust(wx, Y - halfH, scrapingRight, 2);
            }
            return;
        }

        if (scrapingHoriz)
        {
            _slideDustTimer -= dt;
            if (_slideDustTimer <= 0f && MathF.Abs(Vx) > 55f)
            {
                _slideDustTimer = 0.055f;
                SpawnDust(X, Y <= ceilingY + 4 ? _screenBounds.Top + 6 : bottomMax - 2, 2);
            }
        }

        // Select 45-degree-stepped sprite orientation relative to the cursor!
        // When slack & falling straight down near/above the cursor, keep the upright kicking pose.
        float curDist = MathF.Sqrt(_swingRelX * _swingRelX + _swingRelY * _swingRelY);
        bool slackFalling = curDist < L * 0.85f && _swingRelVy > 80f;

        if (curDist < 16f || slackFalling)
        {
            CurrentPose = ((int)(_swingAnimTimer * 10f) % 2 == 0) ? ToadPose.TongueHang1 : ToadPose.TongueHang2;
            if (MathF.Abs(Vx) > 55f)
                FacingRight = Vx > 0;
            return;
        }

        float toCurX = -_swingRelX;
        float toCurY = -_swingRelY;
        float pitchDeg = MathF.Atan2(toCurY, MathF.Abs(toCurX)) * (180f / MathF.PI); // -90° (bottom) .. +90° (top/upside-down)

        if (pitchDeg <= -67.5f)
        {
            CurrentPose = ((int)(_swingAnimTimer * 10f) % 2 == 0) ? ToadPose.TongueHang1 : ToadPose.TongueHang2;
            if (MathF.Abs(Vx) > 55f)
                FacingRight = Vx > 0;
        }
        else if (pitchDeg <= -22.5f)
        {
            CurrentPose = ToadPose.TongueOrbit45;
            FacingRight = toCurX >= 0f;
        }
        else if (pitchDeg <= 22.5f)
        {
            CurrentPose = ToadPose.TongueOrbit90;
            FacingRight = toCurX >= 0f;
        }
        else if (pitchDeg <= 67.5f)
        {
            CurrentPose = ToadPose.TongueOrbit135;
            FacingRight = toCurX >= 0f;
        }
        else
        {
            CurrentPose = ToadPose.TongueOrbit180;
            if (MathF.Abs(Vx) > 55f)
                FacingRight = Vx > 0;
        }
    }

    private void UpdateTongueRetracting(float dt)
    {
        CurrentPose = ToadPose.AttackOpen;
        var (mx, my) = GetMouthScreenPos();

        _tongueProgress -= dt * 8.5f;
        if (_tongueProgress <= 0f)
        {
            _tongueProgress = 0f;
            TongueTipX = mx;
            TongueTipY = my;
            _tongueCooldown = 2.0f + (float)_rng.NextDouble() * 0.9f;

            if (_tongueHitCursor)
            {
                State = ToadState.Satisfied;
                CurrentPose = ToadPose.Happy;
                _stateTimer = 0.65f;
            }
            else
            {
                State = ToadState.Idle;
                CurrentPose = ToadPose.Idle1;
                _nextActionTimer = 1.1f + (float)_rng.NextDouble() * 1.5f;
            }
        }
        else
        {
            float ease = _tongueProgress * _tongueProgress;
            TongueTipX = mx + (_tongueTargetX - mx) * ease;
            TongueTipY = my + (_tongueTargetY - my) * ease;
        }
    }

    private void UpdateSatisfied(float dt)
    {
        CurrentPose = ToadPose.Happy;
        _stateTimer -= dt;
        if (_stateTimer <= 0)
        {
            State = ToadState.Idle;
            CurrentPose = ToadPose.Idle1;
            _nextActionTimer = 1.4f + (float)_rng.NextDouble() * 1.8f;
            _nextBlinkTimer = 1.5f;
        }
    }

    private void SpawnDust(float x, float y, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (float)(Math.PI + _rng.NextDouble() * Math.PI);
            float speed = 20f + (float)_rng.NextDouble() * 45f;
            Particles.Add(new PixelParticle
            {
                X = x + (float)(_rng.NextDouble() * 24 - 12),
                Y = y - 2,
                Vx = MathF.Cos(angle) * speed,
                Vy = MathF.Sin(angle) * speed * 0.55f - 10f,
                Life = 0.28f + (float)_rng.NextDouble() * 0.18f,
                MaxLife = 0.45f,
                Color = Color.FromArgb(200, 224, 232, 210),
                PixelSize = Math.Max(2, Scale - 1),
                IsHeart = false
            });
        }
    }

    private void SpawnWallSlideDust(float wallX, float y, bool onRightWall, int count)
    {
        float dirX = onRightWall ? -1f : 1f;
        for (int i = 0; i < count; i++)
        {
            Particles.Add(new PixelParticle
            {
                X = wallX + dirX * (float)(_rng.NextDouble() * 6),
                Y = y + (float)(_rng.NextDouble() * 22 - 11),
                Vx = dirX * (18f + (float)_rng.NextDouble() * 42f),
                Vy = -35f - (float)_rng.NextDouble() * 45f,
                Life = 0.25f + (float)_rng.NextDouble() * 0.16f,
                MaxLife = 0.42f,
                Color = Color.FromArgb(215, 230, 236, 216),
                PixelSize = Math.Max(2, Scale - 1),
                IsHeart = false
            });
        }
    }

    private void SpawnSlapBurst(float x, float y)
    {
        Color[] colors =
        {
            Color.FromArgb(255, 255, 244, 150),
            Color.FromArgb(255, 255, 128, 174),
            Color.FromArgb(255, 255, 255, 255)
        };

        for (int i = 0; i < 8; i++)
        {
            float angle = (float)(i * (Math.PI * 2 / 8) + _rng.NextDouble() * 0.3);
            float speed = 55f + (float)_rng.NextDouble() * 65f;
            Particles.Add(new PixelParticle
            {
                X = x,
                Y = y,
                Vx = MathF.Cos(angle) * speed,
                Vy = MathF.Sin(angle) * speed,
                Life = 0.26f + (float)_rng.NextDouble() * 0.12f,
                MaxLife = 0.38f,
                Color = colors[i % colors.Length],
                PixelSize = Math.Max(2, Scale),
                IsHeart = false
            });
        }
    }

    private void UpdateParticles(float dt)
    {
        for (int i = Particles.Count - 1; i >= 0; i--)
        {
            var p = Particles[i];
            p.Life -= dt;
            if (p.Life <= 0)
            {
                Particles.RemoveAt(i);
                continue;
            }
            p.X += p.Vx * dt;
            p.Y += p.Vy * dt;
            if (!p.IsHeart)
                p.Vy += 120f * dt;
        }
    }

    private void ClampHorizontal()
    {
        float halfW = SpriteWidthPx * 0.5f + 8;
        X = Math.Clamp(X, _screenBounds.Left + halfW, _screenBounds.Right - halfW);
    }
}
