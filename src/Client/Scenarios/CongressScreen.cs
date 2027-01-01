using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.Map;
using HollowArmistice.Client.UI;
using HollowArmistice.Content;
using HollowArmistice.Simulation.Congress;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Training;

namespace HollowArmistice.Client.Scenarios;

public partial class CongressScreen : ShortScreen
{
    public CongressSim S = null!; PanelContainer _table = null!; int[] _draft = [0, 0, 0, 0];
    protected override List<TrainingLogEntry> Entries => S.S.Log; protected override string Prefix => "con"; protected override bool Won => S.S.Success == true; protected override double SpeedFactor => S.S.Signed ? 2 : 0.8;
    public CongressScreen(CongressSim s) { S = s; Sim = s; _draft = (int[])s.S.Draft.Clone(); } public CongressScreen() { }
    protected override object[] BriefArgs(int line) => line switch { 2 => [S.Def.Brigades], 3 => [S.Def.DurationDays, S.Def.PointsPerDay], 4 => [S.Def.FollowDays], _ => [] };
    protected override Control NewGame() => new CongressScreen(new CongressSim(S.Def));
    public static void Start() => ShortGames.Start("congress");
    protected override MapCanvas CreateMap() { var m = new CongressMap { Host = this }; m.Clicked = (p, _) => Select(m.Pick(p)); m.RightClicked = p => Select(m.Pick(p)); return m; }
    protected override Control CreateTimeline() => new CongressTimeline { Host = this };
    protected override void BuildTools()
    {
        void B(string icon, string key, Action a) => Tools.AddChild(Ui.IconButton(icon, T(key), a)); B("menu", "menu.game", GameMenu); B("flag", "isl.tool_goals", () => Select("table:")); B("diplo", "con.tool_table", () => { _table.Visible = !_table.Visible; MarkDirty(); }); foreach (var p in S.Def.Parties) { string id = p.Id; Tools.AddChild(Ui.IconButton(Face(id), T("con.party." + id), () => Select("party:" + id))); } B("map", "con.tool_area", () => Select("area:")); B("history", "lhota.tool_log", () => Select("log:")); B("book", "menu.encyclopedia", Encyclopedia.Open);
    }
    static string Face(string p) => p switch { "primori" => "anchor", "kordie" => "soldier", _ => "podium" };
    public override void _Ready()
    {
        base._Ready(); _table = new PanelContainer(); _table.AddThemeStyleboxOverride("panel", Skin.Window(11)); AddChild(_table); _table.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide); _table.OffsetBottom = -BottomEdge - 6; _table.GrowVertical = GrowDirection.Begin; Select("table:");
    }
    protected override void OnArrange() { base.OnArrange(); if (_table == null) return; _table.OffsetLeft = Math.Min(LeftEdge + 6, Math.Max(6, Size.X - 840)); _table.OffsetRight = -6; _table.OffsetBottom = -BottomEdge - 6; }
    protected override void OnRefresh() { base.OnRefresh(); BuildTable(); }
    public override void SaveTo(string slot, bool auto = false) => Save(slot, auto, "congress", S.S);
    string Opt(int i, int o) => T("con.opt." + S.Def.Issues[i].Options[o]); string TermsArg => string.Join(",", _draft);

    // ----------------------------------------------------------------- the table
    void BuildTable()
    {
        Ui.Clear(_table); if (S.S.Signed || S.Finished) { _table.AddChild(FollowTable()); return; }
        var cols = Ui.H(); for (int i = 0; i < S.Def.Issues.Count; i++) { int n = i; var issue = S.Def.Issues[i]; var v = Ui.V(Ui.H2(T("con.issue." + issue.Id)), Ui.Choice(issue.Options.Select(o => T("con.opt." + o)), _draft[i], o => { _draft[n] = o; Do(new Command("Draft", ("terms", TermsArg))); }), Ui.L(T("con.opt." + issue.Options[_draft[i]] + ".d"), 12, Ui.Soft, true)); cols.AddChild(v.Expand()); }
        var who = Ui.H(); foreach (var p in S.S.Parties) { string id = p.Id; string e = Estimate(id, out var col); who.AddChild(Ui.Card(Ui.V(Ui.H(Ui.Icon(Face(id), 20, Ui.Accent), Ui.L(T("con.party." + id), 14, null, false, true).Expand()), Ui.L(e, 13, col, true), Ui.B(T("con.ask"), () => Do(new Command("Ask", ("party", id), ("terms", TermsArg))), T("con.ask_tip"), "ear", false, S.S.Points >= 1 && p.AbsentUntil <= S.Day)), null, 6).Expand()); }
        _table.AddChild(Ui.V(Ui.H(Ui.L(T("con.draft"), 18, Ui.Text, false, false, true).Expand(), Ui.L(T("con.points", S.S.Points, S.Def.PointsPerDay), 15, S.S.Points > 0 ? Ui.Accent : Ui.Bad, false, true), Ui.B(T("con.calm"), () => Do(new Command("Calm")), T("con.calm_tip"), "dove", false, S.S.Points >= 1), Ui.B(T("con.propose"), () => Do(new Command("Propose", ("terms", TermsArg))), T("con.propose_tip"), "check", true, S.S.Points >= 1)), cols, who));
    }
    /// <summary>What the player can tell: only the interests already sounded out count, the rest stays a question mark.</summary>
    string Estimate(string id, out Color col)
    {
        var p = S.Party(id); if (p.AbsentUntil > S.Day) { col = Ui.Bad; return T("con.absent", p.AbsentUntil); } if (p.Last != null && p.Last.Terms.SequenceEqual(_draft) && S.Hour - p.Last.Hour < 48) { col = p.Last.Accept ? Ui.Good : Ui.Bad; return T(p.Last.Accept ? "con.est_yes" : "con.est_no"); }
        int known = 0; for (int i = 0; i < _draft.Length; i++) if (p.Known.Contains(S.Def.Issues[i].Id)) known++; if (known < _draft.Length) { col = Ui.Soft; return T("con.est_unknown", known, _draft.Length); } int v = S.Evaluate(id, _draft); col = v >= 0 ? Ui.Good : v > -12 ? Ui.Gold : Ui.Bad; return T(v >= 0 ? "con.est_good" : v > -12 ? "con.est_near" : "con.est_far");
    }
    Control FollowTable()
    {
        var goals = Ui.H(); foreach (var (id, have, need, ok) in S.Goals()) goals.AddChild(Ui.Card(Ui.V(Ui.L(T("con.goal." + id), 14, null, true, true), Ui.Meter(S.S.Signed ? Opt(S.Def.IssueIndex(id == "withdrawal" ? "supervision" : id), S.S.Terms[S.Def.IssueIndex(id == "withdrawal" ? "supervision" : id)]) : "–", have, need, ok ? Ui.Good : Ui.Gold, $"{have}/{need}")), null, 6).Expand());
        var focus = Ui.H(Ui.L(T("con.focus"), 14, null, false, true)); foreach (var f in new[] { "port", "rail", "area" }) focus.AddChild(Ui.B(T("con.focus." + f), () => Do(new Command("Focus", ("on", f))), T("con.focus_tip." + f), f == "port" ? "anchor" : f == "rail" ? "rail" : "gov", S.S.Focus == f, !S.Finished)); focus.AddChild(Ui.Spacer()); if (S.S.Found > 0) focus.AddChild(Ui.B(T("con.protest", S.S.Found), () => Do(new Command("Protest")), T("con.protest_tip"), "warn", true, !S.Finished));
        return Ui.V(Ui.H(Ui.L(T(S.S.Signed ? "con.follow" : "con.no_deal"), 18, Ui.Text, false, false, true).Expand(), S.S.Signed ? Ui.L(T("con.follow_day", S.FollowDay, S.Def.FollowDays), 15, Ui.Accent, false, true) : null), goals, S.S.Signed ? focus : null);
    }

    // ----------------------------------------------------------------- side panel
    protected override Inspection ViewOf(string key) => key.Split(':')[0] switch { "party" => PartyView(key[6..]), "area" or "port" => Area(), "log" => new() { Key = key, Title = T("lhota.tool_log"), Icon = "history", State = () => LogList() }, _ => TableView() };
    Inspection TableView() => new()
    {
        Key = "table:", Title = T("con.title"), Icon = "diplo", State = () => { var v = Ui.V(Ui.Row(T("con.day"), S.S.Signed ? T("con.follow_day", S.FollowDay, S.Def.FollowDays) : $"{Math.Min(S.Day, S.Def.DurationDays)}/{S.Def.DurationDays}"), Ui.Meter(T("con.tension"), S.S.Tension, 100, S.S.Tension > 60 ? Ui.Bad : null, $"{S.S.Tension}", T("con.tension_tip")), Ui.Row(T("con.treasury"), T("con.money", S.S.Treasury)), Ui.Line()); foreach (var (id, have, need, ok) in S.Goals()) v.AddChild(Ui.Meter(T("con.goal." + id), have, need, ok ? Ui.Good : null, $"{have}/{need}")); return v; },
        Causes = () => Ui.V(Ui.L(T("con.how1"), 14, null, true), Ui.L(T("con.how2"), 14, null, true), Ui.L(T("con.how3"), 14, null, true)), History = () => LogList(), Related = () => Related(S.Def.Parties.Select(p => (Face(p.Id), T("con.party." + p.Id), "party:" + p.Id)).Append(("map", T("con.tool_area"), "area:")).ToArray())
    };
    Inspection PartyView(string id)
    {
        var p = S.Party(id); var d = S.Def.Party(id); bool here = p.AbsentUntil <= S.Day, talk = !S.S.Signed && !S.Finished && here; return new()
        {
            Key = "party:" + id, Title = T("con.party." + id), Icon = Face(id), State = () =>
            {
                var v = Ui.V(Ui.L(T("con.party." + id + ".d"), 14, null, true), Ui.Meter(T("con.trust"), p.Trust, 1000, p.Trust < 400 ? Ui.Bad : null, $"{p.Trust / 10}"), Ui.Meter(T("con.patience"), p.Patience, 1000, p.Patience < 300 ? Ui.Bad : null, $"{p.Patience / 10}"), here ? null : Ui.L(T("con.absent", p.AbsentUntil), 14, Ui.Bad, true), Ui.H2(T("con.interests")));
                foreach (var i in S.Def.Issues) { if (!p.Known.Contains(i.Id)) { v.AddChild(Ui.Row(T("con.issue." + i.Id), T("con.unknown"), Ui.Soft)); continue; } v.AddChild(Ui.L(T("con.issue." + i.Id), 13, Ui.Accent, false, true)); for (int o = 0; o < i.Options.Length; o++) { int q = d.Values[i.Id][o]; v.AddChild(Ui.Row("   " + T("con.opt." + i.Options[o]), T(q >= 15 ? "con.v2" : q > 0 ? "con.v1" : q == 0 ? "con.v0" : q > -15 ? "con.v-1" : "con.v-2"), q > 0 ? Ui.Good : q < 0 ? Ui.Bad : null)); } } return v;
            },
            Causes = () => { if (p.Last == null) return Ui.L(T("con.no_reply"), 14, Ui.Soft, true); var v = Ui.V(Ui.L(T(p.Last.Accept ? "con.est_yes" : "con.est_no"), 15, p.Last.Accept ? Ui.Good : Ui.Bad, true, true)); foreach (var m in p.Last.Reasons) v.AddChild(Ui.L("• " + App.T(m), 13, null, true)); if (p.Last.Counter is { } c) { v.AddChild(Ui.H2(T("con.counter"))); for (int i = 0; i < c.Length; i++) if (c[i] != p.Last.Terms[i]) v.AddChild(Ui.L($"{T("con.issue." + S.Def.Issues[i].Id)}: {Opt(i, p.Last.Terms[i])} → {Opt(i, c[i])}", 14, null, true, true)); if (talk) v.AddChild(Ui.B(T("con.take_counter"), () => { _draft = (int[])c.Clone(); Do(new Command("Draft", ("terms", TermsArg))); }, "", "check")); } return v; },
            Options = () => { var v = Ui.V(Ui.L(T("con.points", S.S.Points, S.Def.PointsPerDay), 14, Ui.Accent, false, true)); foreach (var i in S.Def.Issues) if (!p.Known.Contains(i.Id)) v.AddChild(Ui.B(T("con.probe", "@con.issue." + i.Id), () => Do(new Command("Probe", ("party", id), ("issue", i.Id))), T("con.probe_tip"), "ear", false, talk && S.S.Points >= 1)); v.AddChild(Ui.B(T("con.talk"), () => Do(new Command("Talk", ("party", id))), T("con.talk_tip"), "diplo", false, talk && S.S.Points >= 1)); v.AddChild(Ui.B(T("con.concede", S.Def.ConcessionCost), () => Do(new Command("Concede", ("party", id))), T("con.concede_tip"), "coins", false, talk && S.S.Points >= 2 && p.Concessions < 2 && S.S.Treasury >= S.Def.ConcessionCost)); v.AddChild(Ui.B(T("con.press"), () => Do(new Command("Pressure", ("party", id))), T("con.press_tip"), "mail", false, talk && S.S.Points >= 2)); return v; },
            History = () => { var v = Ui.V(LogList(l => l.Focus == "party:" + id)); return v; }, Related = () => Related(("diplo", T("con.title"), "table:"), ("map", T("con.tool_area"), "area:"))
        };
    }
    Inspection Area() => new()
    {
        Key = "area:", Title = T("con.tool_area"), Icon = "map", State = () => { var s = S.S; var v = Ui.V(Ui.Meter(T("con.tension"), s.Tension, 100, s.Tension > 60 ? Ui.Bad : null, $"{s.Tension}"), Ui.Meter(T("con.goal.area"), s.Area, 100, null, $"{s.Area} %"), Ui.Row(T("con.brigades"), $"{S.Def.Brigades - s.Withdrawn}"), Ui.Row(T("con.port_work"), s.PortDay >= 0 ? T("con.port_day", s.PortDay) : $"{s.PortWork}/{S.Def.PortWork}")); if (s.Signed) { v.AddChild(Ui.Row(T("con.port_capacity"), T("isl.per_day", s.PortCapacity))); v.AddChild(Ui.Row(T("con.rail_capacity"), T("isl.per_day", s.Rail))); v.AddChild(Ui.Row(T("con.delivered_today"), s.DeliveredToday.ToString())); if (s.Found > 0) v.AddChild(Ui.Row(T("con.found"), s.Found.ToString(), Ui.Bad)); } return v; },
        Causes = () => { var v = Ui.V(); foreach (var f in S.S.Follow.AsEnumerable().Reverse().Take(14)) v.AddChild(Ui.L(T("con.follow_row", f.Day, f.Delivered, f.Port, f.Brigades, f.Area), 13, null, true)); if (S.S.Follow.Count == 0) v.AddChild(Ui.L(T("con.area_why"), 14, null, true)); return v; }, History = () => LogList(l => l.Focus is "area" or "port")
    };
    protected override Control ResultBody()
    {
        var s = S.S; var v = Ui.V(Ui.L(T(s.Outcome), 18, Won ? Ui.Good : Ui.Bad, true, true), Ui.Row(T("con.score"), $"{s.Score}/100")); if (s.Signed) { v.AddChild(Ui.H2(T("con.signed_terms"))); for (int i = 0; i < s.Terms.Length; i++) v.AddChild(Ui.Row(T("con.issue." + S.Def.Issues[i].Id), Opt(i, s.Terms[i]))); } v.AddChild(Ui.H2(T("con.kept"))); foreach (var (id, have, need, ok) in S.Goals()) v.AddChild(Ui.Meter(T("con.goal." + id), have, need, ok ? Ui.Good : Ui.Bad, $"{have}/{need}")); v.AddChild(Ui.Line()); v.AddChild(LogList(l => l.Level >= 2)); return v;
    }
}

/// <summary>The valley, its port and the disputed strip in winter. Troops, trains and port works are drawn from the simulation.</summary>
public partial class CongressMap : MapCanvas
{
    public CongressScreen Host = null!; CongressSim S => Host.S;
    static readonly Vector2 Port = new(24, 14), Town = new(60, 40), Junction = new(44, 26), Kord = new(98, 18), Border = new(76, 24);
    public override void _Ready() { base._Ready(); Bounds = new(-10, -20, 140, 100); MinZoom = 6; MaxZoom = 40; Zoom = TargetZoom = 11; Center = new(62, 36); World.AddChild(new Land()); AddChild(Models); Models.ShowBehindParent = false; }
    public override void _Process(double dt) { base._Process(dt); World.Position = Size / 2 - Center * Zoom; World.Scale = new(Zoom, Zoom); }
    partial class Land : Node2D
    {
        public override void _Draw()
        {
            DrawRect(new(-90, -90, 330, 270), new Color("646B45")); var coast = new List<Vector2>(); for (int i = 0; i <= 60; i++) { float y = -90 + i * 4.5f; coast.Add(new(18 + 5 * MathF.Sin(y * 0.11f) + 3 * MathF.Sin(y * 0.31f), y)); } DrawColoredPolygon([.. coast, new(-90, 180), new(-90, -90)], new Color("1F374C")); for (int k = 0; k < 4; k++) DrawPolyline(coast.Select(p => p - new Vector2(k * 1.5f, 0)).ToArray(), k == 0 ? new Color("0E0D0A") : new Color("6FA3C0", 0.35f), k == 0 ? 0.34f : 0.1f, true);
            for (int m = 0; m < 5; m++) for (int l = 1; l < 8; l++) { var c = new Vector2[] { new(84, 2), new(108, 44), new(40, 56), new(66, 8), new(90, 68) }[m]; DrawPolyline(Enumerable.Range(0, 49).Select(k => { float a = k / 48f * MathF.Tau; float r = l * 1.7f * (1 + 0.22f * MathF.Sin(a * 3 + m) + 0.1f * MathF.Sin(a * 6 + l * 0.3f)); return c + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * 0.8f); }).ToArray(), new Color("2E2616", l % 4 == 0 ? 0.5f : 0.26f), -1); }
            DrawPolyline([Port, new(34, 18), Junction, new(52, 34), Town, new(66, 56), new(62, 90)], Ui.Water, 0.9f, true); DrawColoredPolygon([new(70, -6), new(84, -2), new(86, 22), new(82, 42), new(70, 44), new(66, 24)], new Color("A8382A", 0.34f)); DrawPolyline([new(70, -6), new(66, 24), new(70, 44)], Ui.Red, 0.3f, true); DrawPolyline([new(84, -2), new(86, 22), new(82, 42)], Ui.Red, 0.3f, true);
            var trees = new List<Vector2>(); var r2 = new Random(3); for (int i = 0; i < 260; i++) { var p = new Vector2(26 + r2.NextSingle() * 90, -14 + r2.NextSingle() * 84); if (p.X is > 40 and < 66 && p.Y is > 20 and < 46) continue; trees.Add(p); } HollowArmistice.Client.Training.TrainingMap.Trees(this, trees, 2.6f);
        }
    }
    void Text(Vector2 p, string t, int size, Color c, bool bold = false) { var f = bold ? Ui.Bold : Ui.Body; int fs = Ui.Fs(size); float w = f.GetStringSize(t, HorizontalAlignment.Left, -1, fs).X; DrawStringOutline(f, p - new Vector2(w / 2, 0), t, HorizontalAlignment.Left, -1, fs, 5, new Color(0.04f, 0.035f, 0.03f, 0.85f)); DrawString(f, p - new Vector2(w / 2, 0), t, HorizontalAlignment.Left, -1, fs, c); }
    void Place(Vector2 at, string icon, string name, string sub, Color c, bool sel) { var p = ToScreen(at); if (sel) DrawCircle(p, 27, new Color(Ui.Gold, 0.55f)); DrawArc(p, 25, 0, MathF.Tau, 40, c, 3, true); var t = icon == "anchor" ? Art.Of(Simulation.Rules.Bld.Port, 72) : icon == "town" ? Renders.Get("buildings/Town.webp", 72) : Art.Of(Simulation.Rules.Bld.ArmyBase, 72); DrawTextureRect(t, new(p - new Vector2(36, 36), new(72, 72)), false); Text(p + new Vector2(0, 40), name, 16, Ui.Text, true); if (sub != "") Text(p + new Vector2(0, 57), sub, 13, Ui.Gold); }
    public override void _Draw()
    {
        var s = S.S; Models.Clear(); void Rail(Vector2 a, Vector2 b, bool ok) { a = ToScreen(a); b = ToScreen(b); DrawLine(a, b, ok ? Ui.Text : Ui.Bad, 5, true); DrawLine(a, b, Ui.Win, 2, true); var d = (b - a).Normalized(); var n = new Vector2(-d.Y, d.X) * 5; for (float t = 12; t < a.DistanceTo(b); t += 12) DrawLine(a + d * t - n, a + d * t + n, ok ? Ui.Text : Ui.Bad, 1.5f); }
        Rail(Port, Junction, s.PortDay >= 0); Rail(Junction, Town, true); Rail(Junction, Border, s.Withdrawn * 2 >= S.Def.Brigades); Rail(Border, Kord, true); if (s.DeliveredToday > 0) for (int i = 0; i < Math.Min(4, 1 + s.DeliveredToday / 4); i++) { float t = Mathf.PosMod(S.Hour / 24f + i * 0.27f, 1); var p = ToScreen(t < 0.5f ? Port.Lerp(Junction, t * 2) : Junction.Lerp(Town, t * 2 - 1)); Models.Add("train", p + new Vector2(0, 12), 26, ToScreen(t < 0.5f ? Junction : Town) - ToScreen(t < 0.5f ? Port : Junction), Ui.Accent, Pose.March); }
        Place(Port, "anchor", App.T("con.map_port"), s.PortDay >= 0 ? App.T("con.map_port_open", s.PortCapacity) : App.T("con.map_port_closed", s.PortWork * 100 / S.Def.PortWork), s.PortDay >= 0 ? Ui.Accent : Ui.Bad, false); Place(Town, "town", App.T("con.map_town"), App.T("con.map_town_sub", s.Delivered), Ui.Accent, false); Place(Kord, "soldier", App.T("con.map_kordie"), "", Ui.Red, Host.Selected == "party:kordie"); Text(ToScreen(new(76, 6)), App.T("con.map_area"), 16, Ui.Red, true); Text(ToScreen(new(76, 6)) + new Vector2(0, 18), App.T("con.map_area_sub", s.Area), 13, Ui.Gold);
        int left = S.Def.Brigades - s.Withdrawn; for (int i = 0; i < left; i++) { var p = ToScreen(new Vector2(71 + i % 4 * 3.4f, 28 + i / 4 * 4.2f)); var r = new Rect2(p - new Vector2(14, 9), new(28, 18)); bool cheat = i < s.Found; if (cheat) DrawRect(r.Grow(2), new Color(Ui.Bad, 0.35f)); Models.Add("infantry", p + new Vector2(0, 9), 34, new(-0.7f, 0.6f), cheat ? Ui.Bad : Ui.Red, Pose.Stand, 1, i); if (cheat) Text(p + new Vector2(0, -12), "!", 16, Ui.Bad, true); }
        if (s.Signed && S.Def.Issues[S.Def.IssueIndex("supervision")].Options[s.Terms[S.Def.IssueIndex("supervision")]] != "none") DrawTextureRect(Icons.Get("eye", 26, Ui.Accent), new(ToScreen(new(79, 20)) - new Vector2(13, 13), new(26, 26)), false); if (S.Clock.Now.Month is 12 or 1 or 2) { var r = new Random((int)(S.Hour / 6)); for (int i = 0; i < 90; i++) DrawCircle(new(r.NextSingle() * Size.X, r.NextSingle() * Size.Y), 1.6f, new Color(1, 1, 1, 0.75f)); } Models.Stage();
    }
    readonly HollowArmistice.Client.Map.Figures Models = new();
    public string Pick(Vector2 m) { if (ToScreen(Port).DistanceTo(m) < 34) return "party:primori"; if (ToScreen(Kord).DistanceTo(m) < 34) return "party:kordie"; if (ToScreen(Town).DistanceTo(m) < 34) return "table:"; var w = ToWorld(m); return w.X is > 66 and < 87 && w.Y is > -6 and < 45 ? "area:" : ""; }
}

/// <summary>Days of the congress with talks, tension and incidents; after the signature the days of fulfilment.</summary>
public partial class CongressTimeline : Control
{
    public CongressScreen Host = null!;
    public override void _Draw()
    {
        var s = Host.S; int fs = Ui.Fs(12); bool follow = s.S.Signed; int n = follow ? s.Def.FollowDays : s.Def.DurationDays; float w = Size.X / n, h = Size.Y; if (follow)
        {
            DrawRect(new(0, 0, Size.X, h - 2), Ui.Plate); foreach (var f in s.S.Follow) { float x = (f.Day - 1) * w; DrawRect(new(x, h - 4 - f.Delivered * 3, Math.Max(1, w - 1), f.Delivered * 3), new Color(Ui.Accent, 0.6f)); DrawRect(new(x, h - 4 - f.Tension * (h - 8) / 100f, Math.Max(1, w), 2), Ui.Bad); } DrawString(Ui.Body, new(6, fs + 4), App.T("con.tl_follow"), HorizontalAlignment.Left, -1, fs, Ui.Soft); float now = s.FollowDay * w; DrawLine(new(now, 0), new(now, h), Ui.Red, 2); return;
        }
        for (int d = 1; d <= n; d++) { var r = new Rect2((d - 1) * w + 1, 0, w - 2, h - 4); DrawRect(r, d == s.Day ? Ui.Lit : d < s.Day ? Ui.Deep : Ui.Plate); DrawRect(r, new Color(Ui.Text, 0.3f), false, 1); DrawString(Ui.Bold, new(r.Position.X + 5, fs + 4), d.ToString(), HorizontalAlignment.Left, w - 6, fs, Ui.Text); int k = 0; foreach (var c in s.S.Applied.Where(c => c.Type != "Draft" && (int)((c.ExecuteAtHour + 8) / 24) + 1 == d).Take(4)) DrawTextureRect(Icons.Get(c.Type switch { "Probe" or "Ask" => "ear", "Talk" => "diplo", "Concede" => "coins", "Pressure" => "mail", "Calm" => "dove", _ => "check" }, 14, Ui.Accent), new(r.Position.X + 5 + k++ % 2 * 16, fs + 10 + (k - 1) / 2 * 16, 14, 14), false); }
    }
}
