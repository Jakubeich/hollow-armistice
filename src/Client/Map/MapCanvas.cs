using System;
using Godot;

namespace HollowArmistice.Client.Map;

/// <summary>Camera and mouse handling shared by all maps. World is the transformed layer, _Draw of subclasses is the screen layer.</summary>
public abstract partial class MapCanvas : Control
{
    public Vector2 Center; public float Zoom = 1, TargetZoom = 1;
    public float MinZoom = 0.2f, MaxZoom = 40; public Rect2 Bounds; public bool WrapX;
    protected readonly Node2D World = new();
    Vector2? _dragFrom; Vector2 _zoomAnchor; bool _panning; Vector2 _panLast; Vector2 _keyVelocity;
    public Rect2? SelectionBox;
    public Action<Vector2, bool>? Clicked; public Action<Vector2>? RightClicked; public Action<Rect2, bool>? BoxSelected; public Action<Vector2>? DoubleClicked; public Action? CameraMoved;
    /// <summary>Drawing with the right button: called for every point of the way (start, moving, end). While it is set, a plain right click fires on release.</summary>
    public Action<Vector2, int>? RightDragged; Vector2? _rightFrom; bool _rightMoved;
    /// <summary>Keys held during the last click.</summary>
    public bool Shift, Ctrl, Alt; protected bool Tracking;
    /// <summary>Last place of the pointer over the map.</summary>
    public Vector2 Pointer;
    Vector2? _flyTo;

    public override void _Ready() { ClipContents = true; FocusMode = FocusModeEnum.Click; MouseFilter = MouseFilterEnum.Stop; AddChild(World); World.ShowBehindParent = true; TargetZoom = Zoom; }
    public Vector2 ToScreen(Vector2 w) { var d = w - Center; if (WrapX) d.X -= Bounds.Size.X * MathF.Round(d.X / Bounds.Size.X); return d * Zoom + Size / 2; }
    public Vector2 ToWorld(Vector2 s) { var w = (s - Size / 2) / Zoom + Center; if (WrapX) w.X = Mathf.PosMod(w.X - Bounds.Position.X, Bounds.Size.X) + Bounds.Position.X; return w; }
    public void FlyTo(Vector2 w, float zoom = 0) { if (App.I.Settings.ReducedMotion) { Center = w; if (zoom > 0) Zoom = zoom; } else _flyTo = w; if (zoom > 0) { TargetZoom = zoom; _zoomAnchor = Size / 2; } CameraMoved?.Invoke(); QueueRedraw(); }
    public void ZoomAt(Vector2 p, float f) { _zoomAnchor = p; TargetZoom = Mathf.Clamp(TargetZoom * f, MinZoom, MaxZoom); _flyTo = null; }

    public override void _Process(double dt)
    {
        var s = App.I.Settings; float t = (float)dt; bool moved = false;
        if (IsVisibleInTree() && !App.I.Typing && !App.I.DialogOpen && GetWindow().HasFocus())
        {
            bool Held(string act, Key arrow) => !Input.IsKeyPressed(Key.Shift) && Input.IsKeyPressed(s.KeyFor(act)) || Input.IsKeyPressed(arrow) && GetViewport().GuiGetFocusOwner() == null; int D(bool on) => on ? 1 : 0;
            var v = new Vector2(D(Held("cam_right", Key.Right)) - D(Held("cam_left", Key.Left)), D(Held("cam_down", Key.Down)) - D(Held("cam_up", Key.Up)));
            _keyVelocity = _keyVelocity.Lerp(v * 900 * (float)s.CameraSpeed, Math.Min(1, t * 10));
            if (_keyVelocity.LengthSquared() > 4) { Center += _keyVelocity * t / Zoom; _flyTo = null; moved = true; }
        }
        if (_flyTo is { } f) { var d = f - Center; if (WrapX) d.X -= Bounds.Size.X * MathF.Round(d.X / Bounds.Size.X); if (d.Length() * Zoom < 1) _flyTo = null; else Center += d * Math.Min(1, t * 7); moved = true; }
        if (Math.Abs(TargetZoom - Zoom) > Zoom * 0.001f)
        {
            var before = (_zoomAnchor - Size / 2) / Zoom + Center;
            Zoom = s.ReducedMotion ? TargetZoom : Mathf.Lerp(Zoom, TargetZoom, Math.Min(1, t * 12));
            Center += before - ((_zoomAnchor - Size / 2) / Zoom + Center); moved = true;
        }
        if (moved) Clamp();
    }
    public void Clamp()
    {
        var half = Size / 2 / Zoom;
        if (WrapX) Center.X = Mathf.PosMod(Center.X - Bounds.Position.X, Bounds.Size.X) + Bounds.Position.X;
        else Center.X = half.X * 2 >= Bounds.Size.X ? Bounds.GetCenter().X : Mathf.Clamp(Center.X, Bounds.Position.X + half.X, Bounds.End.X - half.X);
        Center.Y = half.Y * 2 >= Bounds.Size.Y ? Bounds.GetCenter().Y : Mathf.Clamp(Center.Y, Bounds.Position.Y + half.Y, Bounds.End.Y - half.Y);
        CameraMoved?.Invoke(); QueueRedraw();
    }
    public override void _GuiInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton b:
                Shift = b.ShiftPressed; Ctrl = b.CtrlPressed || b.MetaPressed; Alt = b.AltPressed; Pointer = b.Position;
                if (b.ButtonIndex == MouseButton.WheelUp && b.Pressed) { ZoomAt(b.Position, 1 + 0.18f * Math.Max(0.2f, b.Factor)); AcceptEvent(); }
                else if (b.ButtonIndex == MouseButton.WheelDown && b.Pressed) { ZoomAt(b.Position, 1 / (1 + 0.18f * Math.Max(0.2f, b.Factor))); AcceptEvent(); }
                else if (b.ButtonIndex == MouseButton.Middle) { _panning = b.Pressed; _panLast = b.Position; }
                else if (b.ButtonIndex == MouseButton.Left)
                {
                    if (b.Pressed) { GrabFocus(); if (b.DoubleClick) DoubleClicked?.Invoke(b.Position); _dragFrom = b.Position; }
                    else
                    {
                        if (SelectionBox is { } r) BoxSelected?.Invoke(r, b.ShiftPressed); else if (_dragFrom != null) Clicked?.Invoke(b.Position, b.ShiftPressed);
                        _dragFrom = null; SelectionBox = null; QueueRedraw();
                    }
                }
                else if (b.ButtonIndex == MouseButton.Right && RightDragged == null) { if (b.Pressed) RightClicked?.Invoke(b.Position); }
                else if (b.ButtonIndex == MouseButton.Right && b.Pressed) { GrabFocus(); _rightFrom = b.Position; _rightMoved = false; }
                else if (b.ButtonIndex == MouseButton.Right && _rightFrom != null) { _rightFrom = null; if (_rightMoved) RightDragged!(b.Position, 2); else RightClicked?.Invoke(b.Position); QueueRedraw(); }
                break;
            case InputEventMouseMotion m:
                Pointer = m.Position;
                if (_panning) { Center -= (m.Position - _panLast) / Zoom; _panLast = m.Position; _flyTo = null; Clamp(); }
                else if (_rightFrom is { } g0 && RightDragged != null) { if (!_rightMoved && (m.Position - g0).Length() > 7) { _rightMoved = true; RightDragged(g0, 0); } if (_rightMoved) { RightDragged(m.Position, 1); QueueRedraw(); } }
                else if (_dragFrom is { } f && (m.Position - f).Length() > 7) { SelectionBox = new Rect2(f, m.Position - f).Abs(); QueueRedraw(); }
                else if (Tracking) QueueRedraw();
                break;
            case InputEventMagnifyGesture g: ZoomAt(g.Position, g.Factor); AcceptEvent(); break;
            case InputEventPanGesture p: Center += p.Delta * 18 / Zoom; _flyTo = null; Clamp(); AcceptEvent(); break;
        }
    }
    public override void _Notification(int what) { if (what == NotificationResized && Bounds.Size.X > 0) Clamp(); }
    protected void DrawSelectionBox() { if (SelectionBox is { } r) { DrawRect(r, new Color(UI.Ui.Accent, 0.15f)); DrawRect(r, UI.Ui.Accent, false, 1.5f); } }
}
