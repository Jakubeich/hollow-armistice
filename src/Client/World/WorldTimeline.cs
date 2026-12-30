using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Past events and known dates ahead on one axis. The wheel moves in time, with Shift it changes the scale.</summary>
public partial class WorldTimeline : Control
{
    public WorldScreen Host = null!; public double Shift; float _day = 9; readonly List<(Rect2 r, string tip, Action go)> _hot = [];
    sealed record Mark(double Day, string Icon, Color Color, string Text, Action Go, bool Big = false);
    long _built = -1; List<Mark> _marks = [];
    WorldSim W => Host.W;
    public WorldTimeline() { ClipContents = true; CustomMinimumSize = new(300, 60); MouseDefaultCursorShape = CursorShape.PointingHand; }

    void Collect()
    {
        if (_built == W.Hour / 6) return; _built = W.Hour / 6; var l = new List<Mark>(); var c = Host.C; int me = Host.Me; void A(long hour, string icon, Color col, string text, Action go, bool big = false) { if (hour >= 0) l.Add(new(hour / 24.0, icon, col, text, go, big)); }
        foreach (var x in W.S.Log) if ((x.Country == me || x.Other == me) && x.Level >= 3 || x.Level >= 4) A(x.Hour, x.Kind switch { "war" or "battle" => "sword", "politics" => "gov", "navy" => "ship", "build" => "hammer", "research" => "flask", "promise" => "promise", _ => "mail" }, x.Level >= 4 ? Ui.Bad : Ui.Soft, Tx.T(x.Text), () => Host.GoLog(x));
        foreach (var j in c.Research.Take(W.Research.Slots(c))) A(W.Hour + 24L * W.Research.DaysLeft(c, j), "flask", Ui.Accent, App.T("tl.research", App.T("tech." + W.Rules.Techs[j.Tech].Id)), () => Host.OpenBook("eco", "research"));
        foreach (var p in W.S.Projects) if (p.Country == me && p.Work > 0 && p.Blocked == "" && !p.Paused) { double done = (double)p.Work / Math.Max(1, W.Hour - p.Started); if (done > 0) A(W.Hour + (long)((p.Need - p.Work) / done), "hammer", Ui.Gold, App.T("tl.build", Tx.Bld(p.Building), Tx.Region(p.Region)), () => Host.OpenBook("eco", "construction")); }
        foreach (var p in W.S.Promises) if (p.Country == me && p.State == PromiseState.Agreed) A(p.Deadline, "promise", p.Done < p.Amount && p.Deadline - W.Hour < 336 ? Ui.Bad : Ui.Accent, App.T("tl.promise", Host.PromiseLine(p)), () => Host.OpenBook("gov", "promises"), true);
        if (c.NextElection > 0) A(c.NextElection, "podium", Ui.Accent, App.T("gov.next_election", Tx.Date(c.NextElection)), () => Host.OpenBook("gov", "politics"), true); foreach (var q in c.Laws) if (q.Pending >= 0) A(q.DoneAt, "law", Ui.Accent, App.T("law." + W.Rules.Laws[q.Pending].Id), () => Host.OpenBook("gov", "laws"));
        foreach (var t in W.S.Treaties) if (t.Active && (t.A == me || t.B == me) && t.Kind != TreatyKind.Trade) A(t.Until, "diplo", Ui.Soft, App.T("tl.treaty", App.T("treaty." + t.Kind), Tx.Name(t.A == me ? t.B : t.A)), () => { Host.Partner = t.A == me ? t.B : t.A; Host.OpenBook("diplo", "relations"); }); foreach (var e in W.S.Events) if (e.Country == me) A(e.Expires, "mail", Ui.Bad, Host.EventTitle(e), () => Host.OpenBook("records", "history"), true);
        foreach (var o in W.S.Operations) if (o.Country == me && o.State is < OpState.Done and not OpState.Draft) A(o.Created, "target", Ui.Red, o.Name, () => Host.Select(new("op", o.Id))); A(W.S.Clock.HourOf(new DateTime(1949, 12, 31)), "target", Ui.Red, App.T("tl.evaluation"), () => Host.OpenBook("gov", "goals"), true); _marks = l.OrderBy(m => m.Day).ToList();
    }
    public override void _Draw()
    {
        Collect(); _hot.Clear(); float w = Size.X, h = Size.Y, mid = h - 22; double now = W.Hour / 24.0, left = now + Shift - w * 0.28 / _day; float X(double d) => (float)((d - left) * _day); int fs = Ui.Fs(11); DrawStyleBox(Skin.Slot(0), new(0, 0, w, h)); DrawRect(new(1, 1, Math.Clamp(X(now), 0, w - 2), h - 2), new Color(Ui.Lit, 0.45f)); DrawLine(new(0, mid), new(w, mid), new Color(Ui.Text, 0.6f), 1.5f);
        var d0 = W.S.Clock.At((long)Math.Max(0, Math.Floor(left)) * 24).Date; double off = (d0 - W.S.Clock.At(0).Date).TotalDays; for (int i = 0; X(off + i) < w; i++) { var d = d0.AddDays(i); float x = X(off + i); bool month = d.Day == 1, week = _day >= 6 && d.DayOfWeek == DayOfWeek.Monday; if (month) { DrawLine(new(x, mid - 5), new(x, h), new Color(Ui.Text, 0.6f), 1.5f); if (_day > 1 || d.Month % 3 == 1) DrawString(Ui.Bold, new(x + 3, h - 5), _day > 3 ? App.T("monthn." + d.Month) + " " + d.Year : d.Month == 1 ? d.Year.ToString() : d.Month.ToString(), HorizontalAlignment.Left, -1, fs, Ui.Text); } else if (week) { DrawLine(new(x, mid - 2), new(x, mid + 5), new Color(Ui.Text, 0.35f)); } }
        var rows = new float[3] { -99, -99, -99 }; foreach (var m in _marks) { float x = X(m.Day); if (x < -10 || x > w + 10) continue; int row = Array.FindIndex(rows, r => x - r > 17); if (row < 0) continue; rows[row] = x; float y = mid - 12 - row * 15; if (y < 6) continue; var r0 = new Rect2(x - 8, y - 8, 16, 16); if (m.Big) DrawCircle(new(x, y), 9, new Color(m.Color, 0.28f)); DrawTextureRect(Icons.Get(m.Icon, 15, m.Color), r0, false); DrawLine(new(x, y + 8), new(x, mid), new Color(m.Color, 0.35f)); _hot.Add((r0, Tx.Date(W.S.Clock.At((long)(m.Day * 24))) + " – " + m.Text, m.Go)); }
        float nx = X(now); if (nx > 0 && nx < w) { DrawLine(new(nx, 0), new(nx, h), Ui.Red, 2); DrawColoredPolygon([new(nx - 5, 0), new(nx + 5, 0), new(nx, 7)], Ui.Red); }
    }
    public override string _GetTooltip(Vector2 p) { foreach (var (r, t, _) in _hot) if (r.Grow(2).HasPoint(p)) return t; return App.T("tl.help"); }
    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } b)
        {
            if (b.ButtonIndex == MouseButton.Left) { foreach (var (r, _, go) in _hot) if (r.Grow(2).HasPoint(b.Position)) { go(); break; } } else if (b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown) { int s = b.ButtonIndex == MouseButton.WheelUp ? -1 : 1; if (b.ShiftPressed) _day = Mathf.Clamp(_day * (s < 0 ? 1.25f : 0.8f), 0.12f, 24); else Shift += s * 40 / _day; QueueRedraw(); } AcceptEvent();
        }
        else if (e is InputEventPanGesture g) { Shift += (g.Delta.X + g.Delta.Y) * 12 / _day; QueueRedraw(); AcceptEvent(); } else if (e is InputEventMouseMotion { ButtonMask: MouseButtonMask.Left } m) { Shift -= m.Relative.X / _day; QueueRedraw(); }
    }
}
