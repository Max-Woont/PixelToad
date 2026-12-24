namespace PixelToad;

internal enum ToadState
{
    Idle,
    Blinking,
    Scratching,
    CrouchHop,
    Airborne,
    Landing,
    AimingTongue,
    TongueExtending,
    TongueRetracting,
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
    public bool TongueVisible => State is ToadState.TongueExtending or ToadState.TongueRetracting;
    public float TongueTipX { get; private set; }
    public float TongueTipY { get; private set; }
    private float _tongueTargetX;
    private float _tongueTargetY;
    private float _tongueProgress;
    private bool _tongueHitCursor;

    // Timers & AI state
    private float _stateTimer;
    private float _breathTimer;
    private float _nextActionTimer = 1.4f;
    private float _nextBlinkTimer = 2.4f;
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

        // In sprite coords, feet sit at row 18 (out of 20), so bottom margin is 1 logical pixel
        GroundY = PerchMode == TaskbarPerchMode.TopEdge
            ? _taskbarRect.Top + Scale * 2   // Feet firmly perched right on the top ledge of the taskbar
            : _taskbarRect.Bottom - 2;        // Feet resting on the bottom of the taskbar

        if (State != ToadState.Airborne && State != ToadState.Dragged)
        {
            Y = GroundY;
        }

        ClampHorizontal();
    }

    public Rectangle GetSpriteScreenRect()
    {
        // Bottom-center anchor: row 18.5 aligns with Y
        int left = (int)MathF.Round(X - SpriteWidthPx / 2f);
        int top = (int)MathF.Round(Y - (SpriteArt.Height - 1) * Scale);
        return new Rectangle(left, top, SpriteWidthPx, SpriteHeightPx);
    }

    public (float x, float y) GetMouthScreenPos()
    {
        var rect = GetSpriteScreenRect();
        float localX = FacingRight ? SpriteArt.MouthX : (SpriteArt.Width - SpriteArt.MouthX);
        return (rect.Left + localX * Scale, rect.Top + SpriteArt.MouthY * Scale);
    }

    public void TriggerScratchNow()
    {
        if (State == ToadState.Dragged || State == ToadState.Airborne) return;
        EnterScratch();
    }

    public void TriggerHopNow()
    {
        if (State == ToadState.Dragged || State == ToadState.Airborne) return;
        _remainingHops = 1;
        _hopDir = FacingRight ? 1 : -1;
        EnterCrouchHop();
    }

    public void Pet()
    {
        if (State == ToadState.Dragged) return;
        State = ToadState.Satisfied;
        CurrentPose = ToadPose.Happy;
        _stateTimer = 0.95f;
        _audio.PlayCroak();

        // Spawn cute little pixel hearts!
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
    }

    public void BeginDrag()
    {
        State = ToadState.Dragged;
        CurrentPose = ToadPose.Dragged1;
        Vx = 0;
        Vy = 0;
        _dragAnimTimer = 0;
    }

    public void DragTo(float screenX, float screenY)
    {
        if (State != ToadState.Dragged) return;
        X = Math.Clamp(screenX, _screenBounds.Left + SpriteWidthPx / 2f, _screenBounds.Right - SpriteWidthPx / 2f);
        Y = Math.Min(screenY + SpriteHeightPx * 0.4f, GroundY);
    }

    public void EndDrag()
    {
        if (State != ToadState.Dragged) return;
        if (Y < GroundY - 2)
        {
            State = ToadState.Airborne;
            Vx = 0;
            Vy = 40f;
            CurrentPose = ToadPose.JumpFall;
        }
        else
        {
            Y = GroundY;
            EnterLanding();
        }
    }

    public void Update(float dt, Point cursorPos)
    {
        UpdateParticles(dt);

        if (Paused && State != ToadState.Dragged)
        {
            CurrentPose = ToadPose.BlinkClosed; // Sleeping peacefully while paused!
            return;
        }

        _breathTimer += dt;
        if (_tongueCooldown > 0) _tongueCooldown -= dt;

        UpdateEyeGaze(cursorPos);

        // Check for cursor tongue attack opportunity during calm ground states
        if (TongueAttackEnabled
            && _tongueCooldown <= 0
            && !NativeMethods.IsAnyMouseButtonDown()
            && State is ToadState.Idle or ToadState.Blinking or ToadState.Scratching)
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

            case ToadState.CrouchHop:
                UpdateCrouchHop(dt);
                break;

            case ToadState.Airborne:
                UpdateAirborne(dt);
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

            // Gently turn head toward close cursor when idle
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

        // Attack when cursor is within ~55..220px (scaled nicely with sprite size)
        float minDist = 26f * (Scale / 3f);
        float maxDist = 215f * (Scale / 3f);
        // Don't attack if cursor is below the frog's feet
        bool reasonableVertical = cursorPos.Y <= GroundY + 25;
        return dist >= minDist && dist <= maxDist && reasonableVertical;
    }

    private void UpdateIdle(float dt)
    {
        // Gentle breathing cycle (throat puff every ~1.8s)
        CurrentPose = ((int)(_breathTimer * 1.4f) % 2 == 0) ? ToadPose.Idle1 : ToadPose.Idle2;

        // Blink timer
        _nextBlinkTimer -= dt;
        if (_nextBlinkTimer <= 0)
        {
            _doubleBlinkPending = _rng.NextDouble() < 0.30;
            State = ToadState.Blinking;
            _stateTimer = 0;
            CurrentPose = ToadPose.BlinkHalf;
            return;
        }

        // Next autonomous behavior timer
        _nextActionTimer -= dt;
        if (_nextActionTimer <= 0)
        {
            double roll = _rng.NextDouble();
            if (roll < 0.54)
            {
                // Hop across the taskbar (1 to 3 hops in a row!)
                _remainingHops = _rng.Next(1, 4);
                ChooseHopDirection();
                EnterCrouchHop();
            }
            else if (roll < 0.86)
            {
                // Scratch head!
                EnterScratch();
            }
            else
            {
                // Turn around and look the other way, maybe croak softly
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
                _stateTimer = -0.06f; // Tiny pause before second blink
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
            _nextBlinkTimer = 0.35f; // Cute blink right after scratching!
            _nextActionTimer = 1.6f + (float)_rng.NextDouble() * 2.2f;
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
            // Launch!
            State = ToadState.Airborne;
            CurrentPose = ToadPose.JumpUp;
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
        float gravity = 1150f * (Scale / 3f);
        X += Vx * dt;
        Vy += gravity * dt;
        Y += Vy * dt;

        // Bounce gently off screen left/right edges
        float halfW = SpriteWidthPx * 0.5f + 8;
        if (X < _screenBounds.Left + halfW)
        {
            X = _screenBounds.Left + halfW;
            Vx = MathF.Abs(Vx) * 0.6f;
            FacingRight = true;
            _hopDir = 1;
        }
        else if (X > _screenBounds.Right - halfW)
        {
            X = _screenBounds.Right - halfW;
            Vx = -MathF.Abs(Vx) * 0.6f;
            FacingRight = false;
            _hopDir = -1;
        }

        CurrentPose = Vy < 30f ? ToadPose.JumpUp : ToadPose.JumpFall;

        if (Y >= GroundY)
        {
            Y = GroundY;
            Vx = 0;
            Vy = 0;
            EnterLanding();
        }
    }

    private void EnterLanding()
    {
        State = ToadState.Landing;
        CurrentPose = ToadPose.Land;
        _stateTimer = 0.11f;
        SpawnDust(X, GroundY, 5);
    }

    private void UpdateLanding(float dt)
    {
        _stateTimer -= dt;
        if (_stateTimer <= 0)
        {
            _remainingHops--;
            if (_remainingHops > 0)
            {
                // Chain another hop!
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
            // Lock target on cursor and FIRE tongue!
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

        // Fast snappy extension (~0.10s)
        _tongueProgress += dt * 10.5f;
        if (_tongueProgress >= 1f)
        {
            _tongueProgress = 1f;
            TongueTipX = _tongueTargetX;
            TongueTipY = _tongueTargetY;

            // Check if tongue tip actually caught the cursor!
            float hitDx = cursorPos.X - TongueTipX;
            float hitDy = cursorPos.Y - TongueTipY;
            float hitDist = MathF.Sqrt(hitDx * hitDx + hitDy * hitDy);
            if (hitDist <= 38f)
            {
                _tongueHitCursor = true;
                _audio.PlaySlap();
                SpawnSlapBurst(TongueTipX, TongueTipY);

                // Playful subtle cursor boop/tug toward the toad (only if user isn't pressing mouse buttons!)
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

            State = ToadState.TongueRetracting;
        }
        else
        {
            // Ease-out snappy whip curve
            float ease = 1f - MathF.Pow(1f - _tongueProgress, 2.2f);
            TongueTipX = mx + (_tongueTargetX - mx) * ease;
            TongueTipY = my + (_tongueTargetY - my) * ease;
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
            float angle = (float)(Math.PI + _rng.NextDouble() * Math.PI); // Upward spread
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
                p.Vy += 120f * dt; // Gentle gravity on dust/sparks
        }
    }

    private void ClampHorizontal()
    {
        float halfW = SpriteWidthPx * 0.5f + 8;
        X = Math.Clamp(X, _screenBounds.Left + halfW, _screenBounds.Right - halfW);
    }
}
