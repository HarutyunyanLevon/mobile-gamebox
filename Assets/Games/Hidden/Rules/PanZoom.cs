namespace Gamebox.Hidden.Rules;

// Which piece of the scene the play area shows. Places in the play area are dp from its top left, y down.
public class PanZoom
{
    readonly HiddenConfig _cfg;
    readonly Vector2 _size;
    readonly float _dp;
    Vector2 _speed; // of a glide, dp per second
    float _zoomTo; // 0 = it is there
    float _zoomFrom, _zoomAge;
    bool _evening;

    public PanZoom(HiddenConfig cfg, SceneData scene) => (_cfg, _size, _dp, Middle) = (cfg, scene.Size, scene.dp, scene.Size / 2);

    public Vector2 View { get; private set; } // size of the play area
    public Vector2 Middle { get; private set; } // of the play area, in pixels of the scene
    public float Zoom { get; private set; } = 1; // 1 = the widest

    // Never so wide that an empty edge is seen.
    float Widest => Math.Max(_dp / _size.X, Math.Max(View.X / _size.X, View.Y / _size.Y));
    public float DpPerPx => Widest * Zoom;
    public float PxPerDp => 1 / DpPerPx;
    public Vector2 ToScene(Vector2 at) => Middle + (at - View / 2) * PxPerDp;
    public Vector2 ToView(Vector2 px) => (px - Middle) * DpPerPx + View / 2;
    public bool IsClose => (_zoomTo > 0 ? _zoomTo : Zoom) > 1.01f; // what the zoom button would leave

    public bool Sees(Vector2 px)
    {
        var at = ToView(px);
        return at.X >= 0 && at.Y >= 0 && at.X <= View.X && at.Y <= View.Y;
    }

    // In the evening every edge can come to the middle, where the light is.
    public bool Evening
    {
        get => _evening;
        set { _evening = value; MoveTo(Middle); }
    }

    // Call it before anything else, and when the screen changes.
    public void Resize(Vector2 view)
    {
        View = view;
        MoveTo(Middle);
    }

    // At once, as near to the middle as the edges let it.
    public void LookAt(Vector2 px, float zoom)
    {
        Stop();
        Zoom = Math.Clamp(zoom, 1, _cfg.MaxZoom);
        MoveTo(px);
    }

    public void Drag(Vector2 by)
    {
        Stop();
        MoveTo(Middle - by * PxPerDp);
    }

    // What was between the fingers stays there.
    public void Pinch(Vector2 before, Vector2 now, float factor)
    {
        Stop();
        var held = ToScene(before);
        Zoom = Math.Clamp(Zoom * factor, 1, _cfg.MaxZoom);
        MoveTo(held - (now - View / 2) * PxPerDp);
    }

    public void Glide(Vector2 speed) => _speed = speed.Length() > _cfg.GlideStopDp ? speed : Vector2.Zero;
    public void Stop() => (_speed, _zoomTo) = (Vector2.Zero, 0);

    public void SwitchZoom()
    {
        float to = IsClose ? 1 : _cfg.ButtonZoom;
        Stop();
        (_zoomTo, _zoomFrom, _zoomAge) = (to, Zoom, 0);
    }

    // Once per frame. True = the view has moved.
    public bool Tick(float dt)
    {
        if (_zoomTo > 0)
        {
            // Quick at first and soft at the end, and by factors: so it looks as fast near as far.
            _zoomAge += dt;
            float rest = 1 - Math.Min(1, _zoomAge / Math.Max(0.001f, _cfg.ZoomSeconds));
            Zoom = _zoomFrom * MathF.Pow(_zoomTo / _zoomFrom, 1 - rest * rest * rest);
            if (rest == 0) (Zoom, _zoomTo) = (_zoomTo, 0);
            MoveTo(Middle);
            return true;
        }
        if (_speed == Vector2.Zero) return false;
        // Exact, so the way is the same at every frame rate.
        float left = MathF.Exp(-_cfg.GlideBrake * dt);
        var wanted = Middle - _speed * ((1 - left) / _cfg.GlideBrake) * PxPerDp;
        MoveTo(wanted);
        _speed *= left;
        if (Middle.X != wanted.X) _speed.X = 0;
        if (Middle.Y != wanted.Y) _speed.Y = 0;
        // Slower near an edge, so it does not run into a wall.
        var way = _evening ? Vector2.Zero : View / 2;
        float right = _size.X * DpPerPx - way.X, bottom = _size.Y * DpPerPx - way.Y;
        var at = Middle * DpPerPx;
        _speed = new(Slow(_speed.X, _speed.X > 0 ? at.X - way.X : right - at.X), Slow(_speed.Y, _speed.Y > 0 ? at.Y - way.Y : bottom - at.Y));
        if (_speed.Length() <= _cfg.GlideStopDp) _speed = Vector2.Zero;
        return true;
    }

    float Slow(float speed, float toEdge) => Math.Clamp(speed, -_cfg.GlideEdge * Math.Max(0, toEdge), _cfg.GlideEdge * Math.Max(0, toEdge));

    void MoveTo(Vector2 middle)
    {
        var edge = _evening ? Vector2.Zero : View / 2 * PxPerDp;
        Middle = new(Hold(middle.X, edge.X, _size.X), Hold(middle.Y, edge.Y, _size.Y));
    }

    static float Hold(float at, float edge, float size) => edge * 2 >= size ? size / 2 : Math.Clamp(at, edge, size - edge);
}

// Turns fingers on the scene into taps, drags and pinches. Places as in PanZoom, seconds of any clock.
public class Fingers
{
    readonly HiddenConfig _cfg;
    readonly PanZoom _view;
    (int Id, Vector2 At)? _first, _second; // more are ignored
    Vector2 _start, _speed;
    float _startTime, _time;
    bool _canTap, _drags;

    public Fingers(HiddenConfig cfg, PanZoom view) => (_cfg, _view) = (cfg, view);

    public bool IsDragging => _drags || _second != null;

    public void Down(int id, Vector2 at, float time)
    {
        if (_second != null || _first?.Id == id) return;
        if (_first != null)
        {
            _second = (id, at);
            (_canTap, _drags) = (false, true);
            return;
        }
        _view.Stop();
        _first = (id, at);
        (_start, _startTime, _time, _speed, _canTap, _drags) = (at, time, time, Vector2.Zero, true, false);
    }

    public void Move(int id, Vector2 at, float time)
    {
        if (_first is not { } first) return;
        if (_second is { } second)
        {
            if (id != first.Id && id != second.Id) return;
            var (a, b) = id == first.Id ? (at, second.At) : (first.At, at);
            float before = Vector2.Distance(first.At, second.At), now = Vector2.Distance(a, b);
            _view.Pinch((first.At + second.At) / 2, (a + b) / 2, before > 1 && now > 1 ? now / before : 1);
            (_first, _second) = ((first.Id, a), (second.Id, b));
            return;
        }
        if (id != first.Id) return;
        if (!_drags && Vector2.Distance(_start, at) < _cfg.TapDp) return;
        (_canTap, _drags) = (false, true);
        var by = at - first.At;
        _view.Drag(by);
        // A pause before the finger is lifted takes the speed away by itself.
        float dt = Math.Max(1 / 240f, time - _time);
        _speed = Vector2.Lerp(by / dt, _speed, MathF.Exp(-dt / _cfg.GlideSmooth));
        (_first, _time) = ((id, at), time);
    }

    // True = it was a tap. The last movement can come together with the end, so that counts too.
    public bool Up(int id, Vector2 at, float time)
    {
        if (_first?.Id != id && _second?.Id != id) return false;
        Move(id, at, time);
        if (_second != null)
        {
            _first = _first?.Id == id ? _second : _first;
            (_second, _speed, _time) = (null, Vector2.Zero, time);
            return false;
        }
        _first = null;
        if (_drags) _view.Glide(_speed);
        _drags = false;
        return _canTap && time - _startTime < _cfg.TapSeconds;
    }

    // The system took the fingers away, or a window opened.
    public void Cancel() => (_first, _second, _canTap, _drags) = (null, null, false, false);
}
