using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Research: running projects in the window on the left, the tree of technologies over the whole screen.</summary>
public partial class WorldScreen
{
    string _tree = ""; int _tech = -1;
    static readonly (string id, string icon, string[] branches)[] Folders = [("infantry", "inf", ["land"]), ("armour", "tank", ["armour"]), ("doctrine", "star", ["doctrine", "organisation", "recon"]), ("air", "plane", ["aviation"]), ("naval", "ship", ["naval"]), ("engineering", "ear", ["electronics", "communication", "special"]), ("industry", "factory", ["industry", "construction", "energy"]), ("support", "truck", ["transport", "logistics", "medicine", "agriculture"])];
    static string BranchIcon(string b) => b switch { "industry" => "factory", "construction" => "hammer", "energy" => "bolt", "agriculture" => "wheat", "transport" => "train", "logistics" => "truck", "medicine" => "cross", "communication" => "mail", "electronics" => "ear", "land" => "inf", "armour" => "tank", "aviation" => "plane", "naval" => "ship", "recon" => "eye", "organisation" => "podium", "doctrine" => "star", _ => "flask" };
    /// <summary>Drawing of the thing a technology brings, or the sign of its branch.</summary>
    Texture2D TechPic(int i, int h)
    {
        var d = W.Rules.Techs[i]; if (d.QualityOf != "" && Enum.TryParse<Good>(d.QualityOf, true, out var g) && Art.WeaponOf(g) != "") return Art.Wide(g, h); var p = W.Rules.Products.FirstOrDefault(p => p.Tech == d.Id); if (p?.Ship is { } sh) return Art.Ship(sh, h - 6); if (p != null) return Art.Wide(p.Good, h); return Art.Emblem(BranchIcon(d.Branch), h);
    }
    string TechText(int i)
    {
        var d = W.Rules.Techs[i]; var l = new List<string>(); if (d.Mods.Count > 0) l.Add(ModText(d.Mods)); if (d.QualityOf != "") l.Add(T("rs.quality", T("good." + d.QualityOf), d.Quality / 10)); var un = W.Rules.Products.Where(p => p.Tech == d.Id).Select(p => T("prod." + p.Id)).Concat(W.Rules.Battalions.Where(b => b.TechId == d.Id).Select(b => T("bat." + b.Id))).ToList(); if (un.Count > 0) l.Add(T("rs.unlocks", string.Join(", ", un))); if (d.Requires.Length > 0) l.Add(T("rs.requires", string.Join(", ", d.Requires.Select(r => T("tech." + r))))); return string.Join("\n", l);
    }
    public void OpenTree(string folder, int tech = -1)
    {
        if (!BookOpen || _pageId != "research") { _tree = ""; OpenBook("research", "research"); } _tree = folder; var br = Folders.First(f => f.id == folder).branches; _tech = tech >= 0 ? tech : Enumerable.Range(0, W.Rules.Techs.Length).Where(i => br.Contains(W.Rules.Techs[i].Branch) && C.Tech[i] != 1).OrderBy(i => W.Research.CanStart(C, i) == "" ? 0 : 1).ThenBy(i => W.Rules.Techs[i].Year).FirstOrDefault(-1); RebuildBook();
    }
    Control ResearchPage() => _tree == "" ? SlotsPage() : TreePage();
    Control SlotsPage()
    {
        int slots = W.Research.Slots(C); var v = Ui.V(Bar(T("rs.running"), T("rs.note", Tx.Milli(W.Research.Capacity(C)), slots), Fig("flask", Tx.Milli(W.Research.Capacity(C)), T("rs.capacity")))); for (int i = 0; i < Math.Max(slots, C.Research.Count); i++)
        {
            if (i >= C.Research.Count) { v.AddChild(Ui.CardButton(Gap_(Ui.H(Ui.Img(Art.Emblem("plus", 40, "grey"), 40), Gap_(Ui.V(Ui.L(T("rs.free"), 14, Ui.Gold, false, true), Ui.L(T("rs.choose"), 12, Ui.Soft)), 1).Expand()), 12), () => OpenTree(BestFolder()), T("rs.choose"), false, Skin.Slot(8), 8)); continue; }
            var j = C.Research[i]; var td = W.Rules.Techs[j.Tech]; long cost = Math.Max(1, W.Research.Cost(C, j.Tech)); var x = Ui.IconButton("close", T("rs.cancel"), () => Ask(T("rs.cancel_ask", T("tech." + td.Id)), () => Do("research_cancel", ("tech", j.Tech))), 10); x.CustomMinimumSize = new(22, 22); x.SizeFlagsVertical = SizeFlags.ShrinkBegin; var pic = Ui.Card(Pic(TechPic(j.Tech, 42), 102, 44), Ui.Deep, 3);
            v.AddChild(Ui.CardButton(Gap_(Ui.H(pic, Gap_(Ui.V(Cut(T("tech." + td.Id), 14, null, true), Ui.L(T("branch." + td.Branch), 12, new("B9C9A8")), Ui.H(new MeterBar { Value = j.Progress / (double)cost, Bar = Ui.Bar, CustomMinimumSize = new(80, 12), SizeFlagsVertical = SizeFlags.ShrinkCenter }.Expand(), Ui.L(T("ui.days", W.Research.DaysLeft(C, j)), 12, Ui.Gold, false, true))), 2).Expand(), x), 10), () => OpenTree(FolderOf(td.Branch), j.Tech), T("tech." + td.Id) + "\n" + TechText(j.Tech), false, Skin.Green(6), 6));
        }
        v.AddChild(Ui.H2(T("rs.tree"))); var g = new GridContainer { Columns = 4 }; foreach (var (id, icon, br) in Folders) { var f = id; int all = W.Rules.Techs.Count(t => br.Contains(t.Branch)), done = Enumerable.Range(0, W.Rules.Techs.Length).Count(i => br.Contains(W.Rules.Techs[i].Branch) && C.Tech[i] == 1), can = Enumerable.Range(0, W.Rules.Techs.Length).Count(i => br.Contains(W.Rules.Techs[i].Branch) && W.Research.CanStart(C, i) == "" && W.Rules.Techs[i].Year <= W.Now.Year); var nm = Cut(T("folder." + id), 13, null, true); nm.HorizontalAlignment = HorizontalAlignment.Center; var ct = Ui.L($"{done} / {all}", 12, Ui.Gold); ct.HorizontalAlignment = HorizontalAlignment.Center; g.AddChild(Ui.CardButton(Gap_(Ui.V(Ui.Img(Art.Emblem(icon, 54, can > 0 ? "green" : "bronze"), 54), nm, ct), 1), () => OpenTree(f), T("folder." + id) + "\n" + string.Join(", ", br.Select(b => T("branch." + b))) + "\n" + T("rs.can_start", can)).Expand()); } v.AddChild(g); return Ui.Scroll(v);
    }
    static string FolderOf(string branch) => Folders.First(f => f.branches.Contains(branch)).id;
    string BestFolder() { int i = Enumerable.Range(0, W.Rules.Techs.Length).Where(i => W.Research.CanStart(C, i) == "").OrderBy(i => W.Rules.Techs[i].Year).FirstOrDefault(0); return FolderOf(W.Rules.Techs[i].Branch); }
    Control TreePage()
    {
        var tabs = Gap_(Ui.H(), 3); foreach (var (id, icon, _) in Folders) { var f = id; var b = Ui.IconButton(icon, T("folder." + id), () => OpenTree(f), 24); b.Metal(id == _tree ? "copper" : "", 8, 3); if (id == _tree) { b.Text = T("folder." + id); b.IconAlignment = HorizontalAlignment.Left; b.ExpandIcon = false; b.AddThemeFontOverride("font", Ui.Bold); } b.CustomMinimumSize = new(48, 36); tabs.AddChild(b); }
        var slots = Gap_(Ui.H(), 3); foreach (var j in C.Research) slots.AddChild(Ui.Card(Fig(Icons.Get(BranchIcon(W.Rules.Techs[j.Tech].Branch), 16), T("ui.days", W.Research.DaysLeft(C, j)), T("tech." + W.Rules.Techs[j.Tech].Id), null, 16), Ui.Deep, 4)); int free = W.Research.Slots(C) - C.Research.Count; if (free > 0) slots.AddChild(Ui.L(T("rs.free_n", free), 13, Ui.Good, false, true));
        var back = Ui.B(T("ui.back"), () => { _tree = ""; RebuildBook(); }, "", "left"); var tree = new TechTree { Host = this, Branches = Folders.First(f => f.id == _tree).branches, Chosen = _tech, OnPick = i => { _tech = i; RebuildBook(); } }; tree.Build(); var sc = Ui.Scroll(tree); sc.HorizontalScrollMode = ScrollContainer.ScrollMode.Auto;
        return Ui.V(Ui.H(back, tabs, Ui.Spacer(), slots), Split(Ui.Card(sc, Ui.Deep, 4), _tech >= 0 ? TechSheet(_tech) : Note(T("rs.pick")), Math.Min(330, Size.X * 0.36f)));
    }
    /// <summary>Typed sheet about one technology with the button that starts it.</summary>
    Control TechSheet(int i)
    {
        var d = W.Rules.Techs[i]; bool known = C.Tech[i] == 1; var why = W.Research.CanStart(C, i); var j = C.Research.Find(x => x.Tech == i); var v = Ui.V(Centre(Ui.Typed(T("tech." + d.Id), 16, true)), Ui.Card(Pic(TechPic(i, 72), 170, 76), new Color(0, 0, 0, 0.35f), 6), Ui.TypedRow(T("rs.branch"), T("branch." + d.Branch)), Ui.TypedRow(T("rs.year"), d.Year.ToString(), d.Year > W.Now.Year ? new("8C1F12") : null)); foreach (var m in d.Mods) v.AddChild(Ui.TypedRow(T("mod." + m.Key), (m.Value / 10.0).ToString("+0.#;-0.#") + " %")); foreach (var line in TechText(i).Split('\n').Skip(d.Mods.Count > 0 ? 1 : 0)) if (line != "") v.AddChild(Ui.Typed(line, 12, true));
        if (d.Year > W.Now.Year && !known) v.AddChild(Ui.Typed(T("rs.ahead"), 12, true, new("8C1F12"))); if (known) v.AddChild(Ui.Typed("✓ " + T("rs.known"), 14, false, new("2F5A22"))); else if (j != null) v.AddChild(Ui.Typed(T("rs.in_progress", W.Research.DaysLeft(C, j)), 14, true, new("2F5A22"))); else { if (why != "") v.AddChild(Ui.Typed("✕ " + T(why), 12, true, new("8C1F12"))); v.AddChild(Ui.B(T("rs.start", Tx.N((W.Research.Cost(C, i) + 999) / 1000)), () => Do("research_start", ("tech", i)), "", "flask", true, why == "")); } return Ui.Sheet(v, 14);
    }
    static Label Centre(Label l) { l.HorizontalAlignment = HorizontalAlignment.Center; return l; }

    /// <summary>Cards of technologies on a grid of years, prerequisites joined by lines.</summary>
    sealed partial class TechTree : Control
    {
        public WorldScreen Host = null!; public string[] Branches = []; public int Chosen; public Action<int> OnPick = _ => { }; const float Cw = 176, Ch = 58, Gx = 14, Gy = 26, Left = 52, Top = 34; readonly Dictionary<int, Rect2> _at = []; readonly List<(float x, float w, string t)> _heads = []; List<int> _years = [];
        public void Build()
        {
            var ts = Host.W.Rules.Techs; var ids = Enumerable.Range(0, ts.Length).Where(i => Branches.Contains(ts[i].Branch)).ToList(); _years = [.. ids.Select(i => ts[i].Year).Distinct().Order()]; float x = Left; foreach (var b in Branches)
            {
                // every line of descent keeps one column; a column is used again as soon as the line above it has ended
                var own = ids.Where(i => ts[i].Branch == b).OrderBy(i => ts[i].Year).ThenBy(i => ts[i].Requires.Length).ToList(); int Row(int i) => _years.IndexOf(ts[i].Year); int Parent(int i) => own.Where(k => ts[i].Requires.Contains(ts[k].Id) && ts[k].Year < ts[i].Year).DefaultIfEmpty(-1).First(); var chain = new Dictionary<int, List<int>>(); var used = new HashSet<int>(); foreach (int i in own) { int p = Parent(i); if (p >= 0 && used.Add(p)) { chain[p].Add(i); chain[i] = chain[p]; } else chain[i] = [i]; }
                var lane = new Dictionary<int, int>(); var spans = new List<(int l, int from, int to)>(); int max = 0; foreach (var c in chain.Values.Distinct().OrderBy(c => Row(c[0])).ThenBy(c => own.IndexOf(c[0]))) { int p = Parent(c[0]), from = Row(c[0]), to = Row(c[^1]), l = p >= 0 ? lane[p] : 0; while (spans.Any(q => q.l == l && q.from <= to && from <= q.to)) l++; spans.Add((l, from, to)); max = Math.Max(max, l); foreach (int i in c) { lane[i] = l; _at[i] = new(x + l * (Cw + Gx), Top + Row(i) * (Ch + Gy), Cw, Ch); } }
                float w = (max + 1) * (Cw + Gx); _heads.Add((x, w - Gx, T("branch." + b))); x += w + 16;
            }
            CustomMinimumSize = new(x, Top + _years.Count * (Ch + Gy)); foreach (int i in ids)
            {
                int n = i; bool known = Host.C.Tech[i] == 1; var job = Host.C.Research.Find(j => j.Tech == i); bool can = !known && job == null && Host.W.Research.CanStart(Host.C, i) == ""; var pic = Pic(Host.TechPic(i, 30), 58, 44); pic.Modulate = known || can || job != null ? Colors.White : new Color(1, 1, 1, 0.4f); var name = Ui.L(T("tech." + ts[i].Id), 11, known || can || job != null ? Ui.Text : new Color(Ui.Text, 0.55f), true, true); name.CustomMinimumSize = new(40, 0); name.ClipText = false; name.MaxLinesVisible = 3; var body = Gap_(Ui.H(pic, name), 5);
                var card = Ui.CardButton(body, () => OnPick(n), T("tech." + ts[i].Id) + "\n" + Host.TechText(i), Chosen == i, known ? Skin.Green(4) : can ? Skin.Plate(4) : Skin.Slot(4), 4); if (job != null) card.AddThemeStyleboxOverride("normal", Skin.Btn("copper", "", 4, 4)); card.Fixed = true; AddChild(card); card.Position = _at[i].Position; card.CustomMinimumSize = _at[i].Size; card.Size = _at[i].Size; card.ClipContents = true;
            }
        }
        public override void _Draw()
        {
            var ts = Host.W.Rules.Techs; int now = Host.W.Now.Year; for (int y = 0; y < _years.Count; y++) { float py = Top + y * (Ch + Gy); bool past = _years[y] <= now; if (y % 2 == 0) DrawRect(new(0, py - Gy / 2, Size.X, Ch + Gy), new Color(1, 1, 1, 0.02f)); DrawRect(new(2, py + Ch / 2 - 12, 44, 24), new("1D1B18")); DrawRect(new(2, py + Ch / 2 - 12, 44, 24), past ? Ui.Accent : new("4A453A"), false, 1); DrawString(Ui.Bold, new(2, py + Ch / 2 + 5), _years[y].ToString(), HorizontalAlignment.Center, 44, Ui.Fs(13), past ? Ui.Gold : Ui.Soft); }
            foreach (var (x, w, t) in _heads) { DrawStyleBox(Skin.Header(), new(x, 2, w, 24)); DrawString(Ui.Bold, new(x + 8, 19), t, HorizontalAlignment.Left, w - 10, Ui.Fs(12), Ui.Text); }
            foreach (var (i, r) in _at) foreach (var q in ts[i].Requires) foreach (var (k, s) in _at) if (ts[k].Id == q) { bool on = Host.C.Tech[k] == 1; var col = on ? new Color("8FAE6E") : new Color("6D6553"); var a = new Vector2(s.Position.X + Cw / 2, s.End.Y); var b = new Vector2(r.Position.X + Cw / 2, r.Position.Y); float my = b.Y - Gy / 2; var pts = new[] { a, new(a.X, my), new(b.X, my), b }; DrawPolyline(pts, Ui.Shade, 5); DrawPolyline(pts, col, 2); DrawColoredPolygon([b + new Vector2(-5, -7), b + new Vector2(5, -7), b], col); }
        }
    }
}
