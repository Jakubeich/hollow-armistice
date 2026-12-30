using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Management windows on the left side of the map. One window at a time, up to six pages; content is rebuilt from the live state.</summary>
public partial class WorldScreen
{
    PanelContainer _book = null!; Win _bookWin = null!; HBoxContainer _bookTabs = null!; Control _bookBody = null!; string _bookId = "", _pageId = ""; float _bookWidth = 560; double _bookAge; public bool BookDirty; public int Partner = -1, PeaceWar = -1;
    public bool BookOpen => _book is { Visible: true };
    readonly Dictionary<string, DataTable> _tables = []; readonly Dictionary<string, string> _lastPage = [];
    sealed record Page(string Id, Func<Control> Build, int Width = 560);
    Dictionary<string, Page[]> _pages = [];
    public List<(string id, string[] pages)> AllPages => _pages.Select(p => (p.Key, p.Value.Select(x => x.Id).ToArray())).ToList();

    void BuildBook()
    {
        _book = new PanelContainer { Visible = false }; _book.AddThemeStyleboxOverride("panel", Skin.None); AddChild(_book); _bookWin = new Win("", CloseBook); _book.AddChild(_bookWin);
        _bookTabs = Ui.H(); _bookTabs.AddThemeConstantOverride("separation", 2); _bookBody = new MarginContainer().Expand(true); _bookBody.MouseFilter = MouseFilterEnum.Ignore; _bookWin.Body.AddChild(_bookTabs); _bookWin.Body.AddChild(_bookBody); MoveChild(_book, Side.GetIndex());
        _pages = new()
        {
            ["gov"] = [new("gov", GovPage), new("politics", PoliticsPage), new("laws", LawsPage), new("delegation", DelegationPage)],
            ["goals"] = [new("goals", GoalsPage), new("promises", PromisesPage, 600)],
            ["intel"] = [new("intel", IntelPage, 600), new("occupation", OccupationPage)],
            ["research"] = [new("research", ResearchPage), new("designs", DesignsPage)],
            ["diplo"] = [new("relations", RelationsPage, 740), new("alliances", AlliancePage), new("wars", WarsPage), new("peace", PeacePage, 780)],
            ["trade"] = [new("trade", TradePage, 740)],
            ["build"] = [new("construction", ConstructionPage)],
            ["production"] = [new("production", ProductionPage, 600), new("tankdesign", TankDesignPage, 760), new("planedesign", PlaneDesignPage, 760), new("shipdesign", ShipDesignPage, 760)],
            ["recruit"] = [new("recruitment", RecruitmentPage, 600), new("training", TrainingPage), new("designer", DesignerPage, 760), new("mobilisation", MobilisationPage), new("population", PopulationPage, 620)],
            ["log"] = [new("stocks", StocksPage, 600), new("transport", TransportPage, 600), new("supply", SupplyPage, 720)],
            ["army"] = [new("command", CommandPage, 600), new("officers", OfficersPage, 640), new("landops", LandOpsPage), new("airops", AirPage, 600), new("navalops", NavyPage, 600)],
            ["eco"] = [new("economy", EconomyPage, 620), new("budget", BudgetPage), new("stats", StatsPage, 720), new("history", HistoryPage, 720)],
        };
    }
    float WidthOf(string page) => page == "research" && _tree != "" ? 4000 : page == "relations" && (Partner < 0 || Partner == Me) ? 350 * (float)Math.Max(1, App.I.Settings.TextScale * 0.9) : _pages.Values.SelectMany(p => p).First(p => p.Id == page).Width * Math.Max(1, (float)App.I.Settings.TextScale * 0.9f);
    /// <summary>Opens a window. The page decides which window it is, so a caller only has to know the page.</summary>
    public void OpenBook(string id, string page = "")
    {
        if (page != "" && _pages.FirstOrDefault(p => p.Value.Any(x => x.Id == page)).Key is { } home) id = home; if (!_pages.ContainsKey(id)) id = "gov";
        if (BookOpen && _bookId == id && (page == "" || page == _pageId)) { CloseBook(); return; } ClearSide(); _pickTarget = null; _bookId = id; _pageId = page != "" ? page : _lastPage.GetValueOrDefault(id, _pages[id][0].Id); _book.Visible = true; App.I.Audio?.Play("page"); RebuildBook(); BuildTop();
    }
    public void CloseBook() { if (!BookOpen) return; _book.Visible = false; Detach(); Ui.Clear(_bookBody); _placing = -1; M.QueueRedraw(); Arrange(); MarkDirty(); BuildTop(); }
    public string PageId => BookOpen ? _pageId : "";
    /// <summary>Tables of other pages hang outside the tree, so the engine would not free them with the screen.</summary>
    public override void _ExitTree() { base._ExitTree(); foreach (var t in _tables.Values) if (IsInstanceValid(t) && t.GetParent() == null) t.QueueFree(); _tables.Clear(); }
    void Detach() { foreach (var t in _tables.Values) t.GetParent()?.RemoveChild(t); }
    void Go(string page) { _pageId = page; RebuildBook(); }
    void RebuildBook()
    {
        _bookAge = 0; BookDirty = false; _lastPage[_bookId] = _pageId; _bookWin.Caption = T("book." + _bookId); Ui.Clear(_bookTabs); _bookTabs.Visible = _pages[_bookId].Length > 1; foreach (var p in _pages[_bookId]) { var q = p; var b = Ui.B(T("page." + p.Id), () => { if (q.Id == "research") _tree = ""; Go(q.Id); }); b.Metal(p.Id == _pageId ? "copper" : "", 9, 4); b.AddThemeFontSizeOverride("font_size", Ui.Fs(12)); _bookTabs.AddChild(b); }
        var keep = new Dictionary<string, Vector2I>(); void Save(Node n, string path) { int i = 0; foreach (var c in n.GetChildren()) { if (c is ScrollContainer s) keep[path + "/" + i] = new(s.ScrollHorizontal, s.ScrollVertical); Save(c, path + "/" + i++); } } string key = _pageId + (_pageId == "research" ? _tree : ""); if (_bookBody.HasMeta("page") && _bookBody.GetMeta("page").AsString() == key) Save(_bookBody, "");
        Detach(); Ui.Clear(_bookBody); _bookBody.SetMeta("page", key); _bookBody.AddChild(_pages[_bookId].First(p => p.Id == _pageId).Build().Expand(true)); Arrange(); if (keep.Count > 0) Callable.From(() => { if (!IsInstanceValid(_bookBody)) return; void Load(Node n, string path) { int i = 0; foreach (var c in n.GetChildren()) { if (c is ScrollContainer s && keep.TryGetValue(path + "/" + i, out var v)) { s.ScrollHorizontal = v.X; s.ScrollVertical = v.Y; } Load(c, path + "/" + i++); } } Load(_bookBody, ""); }).CallDeferred();
        Callable.From(() => { if (IsInsideTree()) GetViewport().UpdateMouseCursorState(); }).CallDeferred();
    }
    void TickBook(double dt)
    {
        _bookAge += dt; if (!BookOpen || !BookDirty || _bookAge < (Paused ? 0.05 : 1.0) || Input.IsMouseButtonPressed(MouseButton.Left)) return; if (App.I.Typing || App.I.DialogOpen) return; foreach (var w in GetViewport().GetEmbeddedSubwindows()) if (w.Visible) return; if (Popups(_bookBody)) return; RebuildBook();
    }
    static bool Popups(Node n) { foreach (var c in n.GetChildren()) if (c is OptionButton o && o.GetPopup().Visible || Popups(c)) return true; return false; }
    /// <summary>A click on the map while a window is open: construction places the chosen building, diplomacy and trade choose the partner. False = ordinary selection.</summary>
    bool BookClick(int sector)
    {
        int r = W.Map.SectorRegion[sector], a = W.S.Regions[r].Admin; if (_pageId == "recruitment" && _placeFor >= 0) { if (a != Me) App.I.Toast(T("build.not_yours"), true); else { Do("recruit_line", ("action", "set"), ("id", _placeFor), ("region", r)); _placeFor = -1; RebuildBook(); } return true; }
        if (_pageId == "construction" && a == Me) { Focus = r; if (_placing >= 0) Do("build", ("building", (Bld)_placing), ("region", r)); else RebuildBook(); return true; }
        if (_pageId == "peace" && _tSrc.Contains(r)) { if (!_tRegs.Remove(r)) _tRegs.Add(r); RebuildBook(); return true; }
        if (_pageId is "relations" or "trade" && a >= 0 && a != Me) { Partner = a; _ofRegions = []; if (_pageId == "trade") Go("relations"); else RebuildBook(); return true; } return false;
    }

    // ------------------------------------------------------------- pieces shared by the windows
    DataTable Table(string key, params DataTable.Col[] cols) { if (!_tables.TryGetValue(key, out var t)) _tables[key] = t = new DataTable(); t.Cols = [.. cols]; return t; }
    static DataTable.Col Col(string k, float w = 1, bool right = false) => new(T(k), w, right);
    static DataTable.Row R(object tag, string[] cells, double[]? sort = null, Color? color = null, string? icon = null, Texture2D? pic = null, string tip = "") => new() { Tag = tag, Cells = cells, Sort = sort, Color = color, Icon = icon, Pic = pic, Tip = tip };
    static Control Split(Control a, Control b, float right = 280) { var h = Ui.H(a.Expand(true), Ui.Scroll(b).Min(right).NoExpand()).Expand(true); ((HBoxContainer)h).AddThemeConstantOverride("separation", 8); return h; }
    static Control Sect(string title, params Control?[] c) => Ui.V([Ui.H2(title), .. c]);
    /// <summary>Recessed box: small caption, number below it.</summary>
    static Control Num(string label, string value, string tip = "", Color? c = null) { var a = Ui.L(label, 11, Ui.Soft); a.ClipText = true; a.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; a.HorizontalAlignment = HorizontalAlignment.Center; var b = Ui.L(value, 15, c ?? Ui.Gold, false, true); b.HorizontalAlignment = HorizontalAlignment.Center; var v = Ui.V(a, b); v.AddThemeConstantOverride("separation", 0); return Ui.Card(v, Ui.Deep, 5).Expand().Tip(label + (tip == "" ? "" : "\n" + tip)); }
    /// <summary>Picture with a number, used wherever the number needs no caption.</summary>
    static Control Fig(Texture2D pic, string value, string tip, Color? c = null, int size = 20) { var h = Ui.H(Ui.Img(pic, size), Ui.L(value, 13, c ?? Ui.Gold, false, true)); h.AddThemeConstantOverride("separation", 4); return h.Tip(tip); }
    static Control Fig(string icon, string value, string tip, Color? c = null) => Fig(Icons.Get(icon, 18), value, tip, c, 18);
    static Label Cut(string text, int size = 13, Color? c = null, bool bold = false) { var l = Ui.L(text, size, c, false, bold); l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; return l.Expand(); }
    /// <summary>Drawing fitted into a box of the given size.</summary>
    static TextureRect Pic(Texture2D t, int w, int h) { var i = Ui.Img(t, h); i.CustomMinimumSize = new(w, h); i.MouseFilter = MouseFilterEnum.Ignore; return i; }
    static T Gap_<T>(T box, int sep) where T : Container { box.AddThemeConstantOverride(box is FlowContainer ? "h_separation" : "separation", sep); return box; }
    /// <summary>Section bar with the explanation of the page behind the question mark.</summary>
    static Control Bar(string title, string help = "", params Control?[] right) { var h = Ui.H([Ui.H2(title).Expand(), .. right]); if (help != "") h.AddChild(Ui.Help(help)); return h; }
    /// <summary>Round sign on a button.</summary>
    static Button Medal(string icon, string tip, Action act, int size = 52, string ring = "bronze", bool laurel = false) { var b = new Button { Icon = Art.Emblem(icon, size, ring, laurel), TooltipText = tip, CustomMinimumSize = new(size + 4, size + 4), IconAlignment = HorizontalAlignment.Center }; b.Bare(Skin.None, Ui.Box(new Color(Ui.Accent, 0.25f), Ui.Accent, 1, 4, 0)); b.Pressed += () => { App.I.Audio?.Play("click"); act(); }; return b; }

    // ============================================================= government
    static string LawIcon(LawKind k) => k switch { LawKind.Conscription => "soldier", LawKind.Economy => "factory", LawKind.Trade => "trade", LawKind.WorkHours => "clock", LawKind.Taxes => "coins", LawKind.Spending => "chart", LawKind.Rationing => "wheat", LawKind.Education => "book", LawKind.ResearchPolicy => "flask", LawKind.Industry => "gear", LawKind.Health => "cross", LawKind.LocalGov => "town", LawKind.Occupation => "fort", _ => "law" };
    Control GovPage()
    {
        var head = C.Cabinet.Find(m => m.Post == "head"); string formal = App.En ? Tx.Def(Me).EnFormal : Tx.Def(Me).CsFormal; var next = C.Goals.Where(g => !g.Done && !g.Aside).OrderByDescending(g => g.Progress).FirstOrDefault();
        // leader, state, goal
        var leader = Ui.V(Ui.Card(Ui.Img(Art.Portrait(head?.Name ?? "", "", 168), 126), Ui.Deep, 3), Typed(head?.Name ?? T("ui.vacant"))); var goal = new Button { TooltipText = T("page.goals") }; goal.Metal("copper", 6, 6); goal.Pressed += () => OpenBook("goals", "goals"); var gb = Ui.H(Ui.Img(Art.Emblem("flag", 58, "bronze", true), 58), Ui.V(Ui.L(T("gl.current"), 11, new("F0D9B0")), Ui.L(next == null ? T("gl.all_done") : T("goal." + next.Id), 13, null, true, true), Ui.Meter("", next?.Progress ?? 1000, 1000, Ui.Gold, Tx.Pm(next?.Progress ?? 1000))).Expand()); gb.MouseFilter = MouseFilterEnum.Ignore; gb.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 7); foreach (var x in gb.FindChildren("*", "Control", true, false).Cast<Control>().Append(gb)) x.MouseFilter = MouseFilterEnum.Ignore; goal.AddChild(gb); goal.CustomMinimumSize = new(0, 84);
        var spirits = new HFlowContainer(); foreach (var m in C.Mods.Take(8)) spirits.AddChild(Ui.Img(Art.Emblem(m.Value >= 0 ? "star" : "warn", 38, m.Value >= 0 ? "green" : "red"), 38).Tip($"{T("mod." + m.Mod)} {(m.Value / 10.0).ToString("+0.#;-0.#")} %\n{Tx.T(m.Cause)}\n{T("ui.until", Tx.Date(m.Until))}")); if (C.CrisisDays > 0) spirits.AddChild(Ui.Img(Art.Emblem("crowd", 38, "red"), 38).Tip(T("pol.crisis", C.CrisisDays)));
        var def = Tx.Def(Me); foreach (var (list, ring, ic) in new[] { (App.En ? def.StrengthsEn : def.StrengthsCs, "bronze", "star"), (App.En ? def.ProblemsEn : def.ProblemsCs, "grey", "info") }) foreach (var t in list.Take(3)) spirits.AddChild(Ui.Img(Art.Emblem(ic, 38, ring), 38).Tip(T(ring == "bronze" ? "gov.strength" : "gov.problem") + "\n" + t));
        var state = Ui.V(goal, Ui.H(Cut(formal != "" ? formal : Tx.Name(Me), 14, null, true), Ui.Help(T("min.note"))), Ui.H(Fig("gov", T("gov." + C.Gov), T("in.gov"), Ui.Text), Ui.Spacer(), Fig("star", (C.I(Ind.Influence) / 10).ToString(), IndTip(Ind.Influence))), Ui.L(C.NextElection > 0 ? T("gov.next_election", Tx.Date(C.NextElection)) : T("pol.no_election"), 12, Ui.Soft, true), spirits).Expand(); var top = Gap_(Ui.H(leader, state), 10);
        // parties
        var legend = Gap_(Ui.V(), 1); for (int b = 0; b < 6; b++) legend.AddChild(Ui.H(new ColorRect { Color = BlocColour((Bloc)b), CustomMinimumSize = new(12, 12), SizeFlagsVertical = SizeFlags.ShrinkCenter }, Cut(Tx.Party(C, (Bloc)b), 12, b == (int)C.Ruling ? Ui.Gold : null, b == (int)C.Ruling), Ui.L(Tx.Pm(C.Parties[b]), 12, Ui.Gold))); var pie = new Pie { Parts = [.. Enumerable.Range(0, 6).Select(b => (BlocColour((Bloc)b), (double)C.Parties[b]))], CustomMinimumSize = new(104, 104), TooltipText = T("pol.parties") };
        var acts = Gap_(Ui.V(Ui.B(T("page.politics"), () => Go("politics"), "", "crowd", true), Ui.B(T("page.promises"), () => OpenBook("goals", "promises"), "", "promise", true), Ui.B(T("page.delegation"), () => Go("delegation"), "", "star", true)), 4); foreach (Button b in acts.GetChildren()) b.Alignment = HorizontalAlignment.Left; var mid = Gap_(Ui.H(pie, legend.Expand(), acts), 10);
        // laws as round signs
        var laws = new GridContainer { Columns = 7 }; for (int k = 0; k < (int)LawKind.Count; k++) { int kk = k; var cur = C.Laws[k]; string name = cur.Current >= 0 ? T("law." + W.Rules.Laws[cur.Current].Id) : T("ui.none"); var cap = Cut(name, 10, Ui.Soft); cap.HorizontalAlignment = HorizontalAlignment.Center; cap.CustomMinimumSize = new(68, 0); var m = Medal(LawIcon((LawKind)k), T("lawkind." + (LawKind)k) + "\n" + name + (cur.Current >= 0 ? "\n" + ModText(W.Rules.Laws[cur.Current].Mods) : "") + (cur.Pending >= 0 ? "\n" + T("law." + W.Rules.Laws[cur.Pending].Id) + " – " + Tx.Days(cur.DoneAt - W.Hour) : ""), () => { _lawKind = kk; Go("laws"); }, 46, cur.Pending >= 0 ? "green" : "bronze"); m.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; laws.AddChild(Gap_(Ui.V(m, cap), 0).Expand()); }
        // cabinet
        var cab = new GridContainer { Columns = 2 }.Expand(); foreach (var post in Simulation.Politics.PoliticsSystem.Posts)
        {
            var m = C.Cabinet.Find(x => x.Post == post); var pp = post; var txt = Gap_(Ui.V(Cut(T("post." + post), 11, Ui.Soft), Cut(m == null ? T("ui.vacant") : m.Name + (m.Fictional ? " *" : ""), 13, m == null ? Ui.Bad : null, true), m == null ? null : Gap_(Ui.H(Fig("gear", (m.Skill / 10).ToString(), T("min.skill")), Fig("shield", (m.Loyalty / 10).ToString(), T("min.loyalty"), Tx.Level(m.Loyalty + 250))), 8)), 1).Expand();
            cab.AddChild(Ui.CardButton(Gap_(Ui.H(Ui.Img(Art.Portrait(m?.Name ?? "", post is "army" or "staff" ? "army" : post == "navy" ? "navy" : post == "air" ? "air" : "", 58), 44), txt), 7), () => Candidates(pp), T("post." + post) + (m == null ? "" : $"\n{m.Name} – {Tx.Party(C, m.Bloc)}" + (m.Trait != "" ? "\n" + T("trait." + m.Trait) + ": " + ModText(W.Rules.Traits[W.Rules.TraitIndex[m.Trait]].Mods) : "") + (m.Fictional ? "\n" + T("ui.fictional") : "")) + "\n" + T("min.change")).Expand());
        }
        return Ui.Scroll(Ui.V(top, Ui.H2(T("pol.parties")), mid, Bar(T("page.laws"), T("law.note", C.I(Ind.Influence) / 10)), laws, Ui.H2(T("page.gov")), cab));
    }
    static Label Typed(string t) { var l = Ui.L(t, 13, Ui.Text, false, true); l.HorizontalAlignment = HorizontalAlignment.Center; l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; l.CustomMinimumSize = new(126, 0); return l; }
    void Candidates(string post)
    {
        var l = W.Politics.Candidates(C, post); var v = Ui.V(); string coat = post is "army" or "staff" ? "army"   : post is "navy" or "air" ? post : ""; for (int i = 0; i < l.Count; i++) { var m = l[i]; int n = i; int cost = 50 + m.Influence / 20; v.AddChild(Ui.Card(Gap_(Ui.H(Ui.Img(Art.Portrait(m.Name, coat, 72), 54), Ui.V(Ui.L(m.Name, 15, null, false, true), Note(Tx.Party(C, m.Bloc)), Ui.L(T("trait." + m.Trait) + ": " + ModText(W.Rules.Traits[W.Rules.TraitIndex[m.Trait]].Mods), 12, null, true)).Expand(), Ui.V(Fig("gear", (m.Skill / 10).ToString(), T("min.skill")), Fig("shield", (m.Loyalty / 10).ToString(), T("min.loyalty"))), Ui.B(T("min.appoint", cost / 10), () => { App.I.CloseTopDialog(); Do("appoint", ("post", post), ("candidate", n)); }, "", "star", true, C.I(Ind.Influence) >= cost)), 10))); }
        v.AddChild(Note(T("min.candidates_note"))); App.I.Dialog(T("post." + post), Ui.Scroll(v), new(680, 520));
    }
    public static string ModText(Dictionary<string, int> mods) => string.Join(", ", mods.Select(m => T("mod." + m.Key) + " " + (m.Value / 10.0).ToString("+0.#;-0.#") + " %"));
    static string IndIcon(Ind i) => i switch { Ind.Trust => "crowd", Ind.Stability => "podium", Ind.Influence => "star", Ind.WarSupport => "sword", Ind.Mobilisation => "soldier", Ind.Corruption => "coins", Ind.Weariness => "warn", _ => "people" };
    Control PoliticsPage()
    {
        var v = Ui.V(Ui.H2(T("pol.indices"))); foreach (Ind i in Enum.GetValues<Ind>())
        {
            if (i == Ind.Count) continue; var x = C.Ind[(int)i]; var (t, parts) = W.Politics.Expected(C, i); bool up = t > x.Value + 5, down = t < x.Value - 5; var bar = new MeterBar { Value = x.Value / 1000.0, Bar = Tx.IndColour(i, x.Value) == Ui.Good ? Ui.Bar : Tx.IndColour(i, x.Value), CustomMinimumSize = new(120, 10), SizeFlagsVertical = SizeFlags.ShrinkCenter }.Expand();
            v.AddChild(Ui.Card(Gap_(Ui.H(Ui.Icon(IndIcon(i), 20), Ui.L(T("ind." + i), 13, null, false, true).Min(150), bar, Ui.L(Tx.Pm(x.Value), 14, Tx.IndColour(i, x.Value), false, true).Min(48), Ui.Icon(up ? "up" : down ? "down" : "minus", 14, up ? Ui.Good : down ? Ui.Bad : Ui.Soft), Ui.L(Tx.Pm(t), 12, Ui.Soft).Min(40)), 7), Ui.Plate, 5).Tip(IndTip(i)));
        }
        if (C.CrisisDays > 0) v.AddChild(Ui.L(T("pol.crisis", C.CrisisDays), 14, Ui.Bad, true)); if (C.Mods.Count > 0) { v.AddChild(Ui.H2(T("pol.temporary"))); foreach (var m in C.Mods) v.AddChild(Ui.H(Ui.Icon(m.Value >= 0 ? "up" : "down", 14, m.Value >= 0 ? Ui.Good : Ui.Bad), Cut($"{T("mod." + m.Mod)} – {Tx.T(m.Cause)}", 12), Ui.L((m.Value / 10.0).ToString("+0.#;-0.#") + " %", 12, m.Value >= 0 ? Ui.Good : Ui.Bad), Ui.L(Tx.Date(m.Until), 12, Ui.Soft))); }
        v.AddChild(Ui.H2(T("pol.causes"))); foreach (var e in Enumerable.Range(0, (int)Ind.Count).SelectMany(n => C.Ind[n].Log.Select(l => (n, l))).OrderByDescending(x => x.l.Hour).Take(40)) { bool good = e.l.Delta < 0 == (Ind)e.n is Ind.Corruption or Ind.Weariness; string text = Tx.T(e.l.Cause); v.AddChild(Ui.H(Ui.L(Tx.Date(e.l.Hour), 12, Ui.Soft).Min(76), Ui.Icon(IndIcon((Ind)e.n), 14), Ui.L((e.l.Delta / 10.0).ToString("+0.#;-0.#"), 12, good ? Ui.Good : Ui.Bad, false, true).Min(38), Cut(text, 12)).Tip(T("ind." + (Ind)e.n) + "\n" + text)); } return Ui.Scroll(v);
    }
    public static Color BlocColour(Bloc b) => b switch { Bloc.Democratic => new("3E78BE"), Bloc.Conservative => new("5F7896"), Bloc.Socialist => new("D0667A"), Bloc.Communist => new("B12A24"), Bloc.Fascist => new("7A5230"), _ => new("5E9C4A") };
    int _lawKind;
    Control LawsPage()
    {
        var row = new GridContainer { Columns = 13 }; row.AddThemeConstantOverride("h_separation", 1); for (int k = 0; k < (int)LawKind.Count; k++) { int kk = k; var c = C.Laws[k]; row.AddChild(Medal(LawIcon((LawKind)k), T("lawkind." + (LawKind)k) + (c.Current >= 0 ? "\n" + T("law." + W.Rules.Laws[c.Current].Id) : ""), () => { _lawKind = kk; RebuildBook(); }, 34, k == _lawKind ? "bronze" : c.Pending >= 0 ? "green" : "grey")); }
        var v = Ui.V(row, Bar(T("lawkind." + (LawKind)_lawKind), T("law.note", C.I(Ind.Influence) / 10), Fig("star", (C.I(Ind.Influence) / 10).ToString(), T("ind.Influence")))); var cur = C.Laws[_lawKind]; foreach (var d in W.Rules.LawsByKind[_lawKind])
        {
            bool now = cur.Current >= 0 && W.Rules.Laws[cur.Current].Id == d.Id, pend = cur.Pending >= 0 && W.Rules.Laws[cur.Pending].Id == d.Id; var why = W.Politics.CanPass(C, d); int cost = W.Politics.LawCost(C, d); var dd = d; string tip = T("law." + d.Id) + "\n" + T("law.cost", cost / 10, d.Days) + (Simulation.Politics.PoliticsSystem.Democratic(C.Gov) ? "\n" + T("law.majority", Tx.Pm(W.Politics.Majority(C, d))) : "") + (why != "" && !now ? "\n✕ " + T(why) : "");
            var act = now ? Ui.B(T("mo.now"), () => { }, tip, "check").On(false) : pend ? Ui.B(Tx.Days(cur.DoneAt - W.Hour), () => { }, tip, "clock").On(false) : Ui.B((cost / 10).ToString(), () => Do("law", ("law", dd.Id)), tip, "star", true, why == ""); act.CustomMinimumSize = new(96, 34); act.SizeFlagsVertical = SizeFlags.ShrinkCenter; v.AddChild(Ui.Card(Gap_(Ui.H(Ui.Img(Art.Emblem(LawIcon((LawKind)_lawKind), 44, now ? "green" : pend ? "blue" : why == "" ? "bronze" : "grey"), 44), Gap_(Ui.V(Ui.L(T("law." + d.Id), 14, now ? Ui.Gold : null, true, true), Ui.L(ModText(d.Mods), 12, Ui.Soft, true)), 1).Expand(), act), 9), now ? Ui.Lit : Ui.Plate, 6).Tip(tip));
        }
        return Ui.Scroll(v);
    }
    public string PromiseLine(Promise p) => PromiseText(p);
    string PromiseText(Promise p)
    {
        string where = p.Region >= 0 ? Tx.Region(p.Region) : ""; return p.Kind switch { "deliver" => T("pr.deliver", Tx.Good(p.Good), Tx.Milli(p.Amount), where), "build" => T("pr.build", Tx.Bld(p.Building), where), "reserve" => T("pr.reserve", Tx.Good(p.Good), Tx.Milli(p.Amount)), "civil_share" => T("pr.share", Tx.Pm((int)p.Amount)), _ => T("promise.k_" + p.Kind) };
    }
    string PartyText(Promise p) => T("party." + p.Party, p.PartyRef < 0 ? "" : p.Party == "region" ? Tx.Region(p.PartyRef) : Tx.Name(p.PartyRef));
    Control PromisesPage()
    {
        var v = Ui.V(); var all = W.S.Promises.Where(p => p.Country == Me).ToList(); void Group(string key, Func<Promise, bool> f, int max = 40)
        {
            var l = all.Where(f).OrderByDescending(p => p.Created).Take(max).ToList(); v.AddChild(Bar($"{T(key)} ({l.Count})", key == "pr.offers" ? T("pr.note") : "")); if (l.Count == 0) v.AddChild(Note(T("ui.nothing_yet"))); foreach (var p in l)
            {
                bool open = p.State is PromiseState.Proposed or PromiseState.Negotiating; string ring = p.State switch { PromiseState.Broken => "red", PromiseState.Fulfilled => "green", PromiseState.Agreed => "bronze", _ => "blue" }; var pic = p.Kind is "deliver" or "reserve" ? Art.Of(p.Good, 40) : p.Kind == "build" ? Art.Of(p.Building, 40) : Art.Emblem("promise", 40, ring); string tip = PromiseText(p) + "\n" + PartyText(p) + (p.Why != "" ? "\n" + T(p.Why) : "") + (p.Deposit > 0 ? "\n" + T("pr.deposit", Tx.Milli(p.Deposit)) : "") + (p.Versions.Count > 1 ? "\n" + T("pr.versions", string.Join(" → ", p.Versions.Select(x => Tx.Milli(x.Amount) + "/" + Tx.Date(x.Deadline)))) : "");
                var facts = Gap_(Ui.H(Fig("clock", Tx.Date(p.Deadline), T("ui.until", Tx.Date(p.Deadline)), p.State == PromiseState.Agreed && p.Deadline - W.Hour < 336 ? Ui.Bad : Ui.Text), Fig("crowd", (p.Reward / 10.0).ToString("+0.#;-0.#;0"), T("pr.effect", p.Reward / 10.0, p.Penalty / 10.0), Ui.Good), Fig("crowd", (-Math.Abs(p.Penalty) / 10.0).ToString("+0.#;-0.#;0"), T("pr.effect", p.Reward / 10.0, p.Penalty / 10.0), Ui.Bad)), 12);
                var body = Gap_(Ui.V(Ui.L(PromiseText(p), 14, p.State == PromiseState.Broken ? Ui.Bad : null, true, true), facts, p.State == PromiseState.Agreed && p.Kind != "civil_share" ? Ui.Meter("", p.Done, p.Amount, Ui.Accent, $"{(p.Kind == "build" ? p.Done.ToString() : Tx.Milli(p.Done))} / {(p.Kind == "build" ? p.Amount.ToString() : Tx.Milli(p.Amount))}") : null), 2).Expand();
                var act = Ui.H(); if (open) { act.AddChild(Ui.B(T("pr.agree"), () => Do("promise", ("id", p.Id), ("action", "agree")), "", "", true)); act.AddChild(Ui.IconButton("diplo", T("pr.negotiate"), () => Negotiate(p), 18)); act.AddChild(Ui.IconButton("close", T("pr.decline"), () => Do("promise", ("id", p.Id), ("action", "decline")), 16)); foreach (Control b in act.GetChildren()) b.SizeFlagsVertical = SizeFlags.ShrinkCenter; }
                v.AddChild(Ui.Card(Gap_(Ui.H(Ui.Img(pic, 40), body, act), 9), open ? Ui.Lit : Ui.Plate, 7).Tip(tip));
            }
        }
        Group("pr.offers", p => p.State is PromiseState.Proposed or PromiseState.Negotiating); Group("pr.running", p => p.State == PromiseState.Agreed); Group("pr.closed", p => p.State is PromiseState.Fulfilled or PromiseState.Broken or PromiseState.Declined, 25); return Ui.Scroll(v);
    }
    void Negotiate(Promise p)
    {
        double q = p.Amount; int days = 0; var l1 = Ui.L("", 14); var l2 = Ui.L("", 14); void Upd() { l1.Text = T("pr.amount", p.Kind == "build" ? ((long)q).ToString() : Tx.Milli((long)q)); l2.Text = T("pr.extra", days); } Upd();
        App.I.Dialog(T("pr.negotiate"), Ui.V(Ui.L(PromiseText(p), 15, null, true), p.Amount > 1 ? l1 : null, p.Amount > 1 ? Ui.Slider(p.Amount * 0.4, p.Amount, Math.Max(1, p.Amount / 50.0), p.Amount, x => { q = x; Upd(); }) : null, l2, Ui.Slider(0, 60, 5, 0, x => { days = (int)x; Upd(); }), Note(T("pr.negotiate_note"))), new(520, 320), (T("ui.cancel"), null, false), (T("pr.send"), () => Do("promise", ("id", p.Id), ("action", "negotiate"), ("amount", (long)q), ("days", days)), true));
    }
    Control GoalsPage()
    {
        var s = W.Score.Of(C); var v = Ui.V(Bar(T("sc.title"), T("sc.note")), Ui.H(Num(T("sc.goals"), s.Goals + " %", "35 %"), Num(T("sc.services"), s.Services + " %", "25 %"), Num(T("sc.reliability"), s.Reliability + " %", "20 %"), Num(T("sc.admin"), s.Administration + " %", "20 %"), Num(T("sc.total"), s.Total + " / 100", T("sc.formula"), s.Total >= 70 ? Ui.Good : Ui.Bad)));
        v.AddChild(Bar(T("gl.main"))); bool aside = false; foreach (var g in C.Goals.OrderBy(g => g.Aside)) { if (g.Aside && !aside) { aside = true; v.AddChild(Bar(T("gl.aside"), T("gl.aside_note"))); } var d = W.Content.Objectives.FirstOrDefault(o => o.Id == g.Id); string now = d == null ? "" : T("goal.now", Tx.N(W.Score.Value(C, d.Measure, g.Arg)), Tx.N(g.Target)); v.AddChild(Ui.Card(Gap_(Ui.H(Ui.Img(Art.Emblem(g.Done ? "check" : "flag", g.Aside ? 42 : 58, g.Done ? "green" : g.Aside ? "grey" : "bronze", !g.Aside), g.Aside ? 42 : 58), Gap_(Ui.V(Ui.L(T("goal." + g.Id), g.Aside ? 13 : 14, null, true, true), Ui.Meter(now, g.Progress, 1000, g.Done ? Ui.Good : Ui.Gold, Tx.Pm(g.Progress))), 2).Expand()), 9), g.Aside ? Ui.Plate : Ui.Lit, 7).Tip(T("goal." + g.Id) + "\n" + now)); }
        if (W.Day < ScoreSystem.ChoiceDays) { var b = Ui.B(T("gl.change"), () => App.I.Dialog(T("gl.choose"), Ui.V(Note(T("gl.note")), Ui.Scroll(GoalChoice())), new(560, 460), (T("ui.close"), RebuildBook, true)), "", "flag"); b.Metal("copper"); v.AddChild(b); }
        if (W.S.Outcome != "") { v.AddChild(Ui.B(T("fin.open"), () => Finale("result"), "", "star", true)); v.AddChild(Ui.H2(T("fin.states"))); var t = Table("final", Col("col.country", 2), Col("sc.total", 1, true), Col("sc.goals", 1, true), Col("sc.services", 1, true), Col("sc.reliability", 1, true), Col("sc.admin", 1, true)); t.CustomMinimumSize = new(200, 320); t.Set(W.S.Final.Where(f => W.Tag(f.Key) is { Alive: true }).Select(f => { var q = f.Value.Split('|').Select(int.Parse).ToArray(); int c = W.TagId[f.Key]; return R(c, [Tx.Name(c), .. q.Select(x => x.ToString())], [0, .. q.Select(x => (double)x)], c == Me ? Ui.Accent : null, null, Tx.Flag(c)); }).OrderByDescending(r => r.Sort![1])); v.AddChild(t); } return Ui.Scroll(v);
    }
    static readonly (string key, int bit)[] Offices = [("production", 1), ("trade", 2), ("construction", 4), ("research", 8), ("armies", 16), ("air", 32), ("navy", 64), ("politics", 128), ("recruitment", 256), ("diplomacy", 512)];
    Control DelegationPage()
    {
        string[] icons = ["factory", "trade", "hammer", "flask", "soldier", "plane", "ship", "gov", "people", "diplo"]; var v = Ui.V(Bar(T("page.delegation"), T("del.note"), Ui.B(T("del.all"), () => Do("delegate", ("mask", 1023))), Ui.B(T("del.none"), () => Do("delegate", ("mask", 0))))); var g = new GridContainer { Columns = 2 }.Expand(); int n0 = 0; foreach (var (k, bit) in Offices) { int b = bit; bool on = (C.Delegation & bit) != 0; g.AddChild(Ui.CardButton(Gap_(Ui.H(Ui.Img(Art.Emblem(icons[n0++], 40, on ? "green" : "grey"), 40), Gap_(Ui.V(Cut(T("del." + k), 13, null, true), Ui.L(T(on ? "del.on" : "del.off"), 12, on ? Ui.Good : Ui.Soft)), 1).Expand()), 8), () => Do("delegate", ("mask", on ? C.Delegation & ~b : C.Delegation | b)), T("del." + k) + "\n" + T("del." + k + ".d"), on).Expand()); } v.AddChild(g);
        v.AddChild(Ui.H2(T("del.limits"))); var lim = (int[])C.DelegationLimits.Clone(); for (int i = 0; i < lim.Length; i++) { int n = i; var l = Ui.L(T("del.limit" + i, LimitText(i, lim[i])), 13, null, true); var s = Ui.Slider(0, i == 3 ? 100 : 1000, i == 3 ? 5 : 50, lim[i], x => { lim[n] = (int)x; l.Text = T("del.limit" + n, LimitText(n, lim[n])); }); s.DragEnded += ch => { if (ch) Do("delegate", ("mask", C.Delegation), ("limits", lim)); }; v.AddChild(Ui.H(l.Expand(), s.Min(200).NoExpand())); } if (C.Plan.Log.Count > 0) { v.AddChild(Ui.H2(T("del.log"))); foreach (var x in C.Plan.Log.TakeLast(20).Reverse()) v.AddChild(Ui.H(Ui.L(Tx.Date(x.Hour), 12, Ui.Soft).Min(76), Ui.L(Tx.T(x.Text), 12, null, true))); } return Ui.Scroll(v);
    }
    static string LimitText(int i, int v) => i == 3 ? v.ToString() : Tx.Pm(v);
}

public static class UiMore { public static T NoGrow<T>(this T c) where T : Control { c.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; return c; } public static T Left<T>(this T c) where T : Control { c.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin; return c; } public static T Also<T>(this T c, Action<T> f) { f(c); return c; } public static T NoExpand<T>(this T c) where T : Control { c.SizeFlagsHorizontal = Control.SizeFlags.Fill; return c; } }

/// <summary>Shares of the parties as a round chart.</summary>
public partial class Pie : Control
{
    public (Color c, double v)[] Parts = [];
    public override void _Draw()
    {
        var m = Size / 2; float r = Math.Min(m.X, m.Y) - 2; double sum = Math.Max(1e-9, Parts.Sum(p => p.v)), a = -Math.PI / 2; DrawCircle(m, r + 2, Ui.Shade); DrawCircle(m, r + 1, new("6A655A")); foreach (var (c, v) in Parts)
        {
            double e = a + v / sum * Math.Tau; int n = Math.Max(2, (int)((e - a) * 14)); if (v <= 0) continue; var pts = new Vector2[n + 2]; pts[0] = m; for (int i = 0; i <= n; i++) { double x = a + (e - a) * i / n; pts[i + 1] = m + new Vector2((float)Math.Cos(x), (float)Math.Sin(x)) * r; } if (e - a > 0.002) DrawColoredPolygon(pts, c); a = e;
        }
        double b = -Math.PI / 2; foreach (var (_, v) in Parts) { b += v / sum * Math.Tau; DrawLine(m, m + new Vector2((float)Math.Cos(b), (float)Math.Sin(b)) * r, new Color(0, 0, 0, 0.55f), 1, true); } DrawArc(m, r, 0, Mathf.Tau, 48, new Color(0, 0, 0, 0.5f), 2, true);
    }
}

/// <summary>Losses of two sides against each other: red from the left, blue from the right.</summary>
public partial class DuelBar : Control
{
    public long A, D;
    public override void _Draw() { DrawStyleBox(Skin.Slot(0), new(Vector2.Zero, Size)); float k = A + D <= 0 ? 0.5f : (float)((double)A / (A + D)), x = 1 + (Size.X - 2) * k; if (A + D > 0) { DrawRect(new(1, 1, x - 1, Size.Y - 2), new("A8382A")); DrawRect(new(x, 1, Size.X - 1 - x, Size.Y - 2), new("3E73AC")); DrawLine(new(x, 0), new(x, Size.Y), Ui.Text, 1); } }
}

/// <summary>Several lines over time with a light grid. Used by the statistics and by reports.</summary>
public partial class LineChart : Control
{
    public (string name, Color c, double[] v)[] Series = []; public double Max; public string[] X = [];
    public override void _Draw()
    {
        float l = 46, b = X.Length > 0 ? 20 : 4, w = Size.X - l - 6, h = Size.Y - b - 6; double max = Max > 0 ? Max : Series.SelectMany(s => s.v).DefaultIfEmpty(1).Max() * 1.08, min = Math.Min(0, Series.SelectMany(s => s.v).DefaultIfEmpty(0).Min()); if (max <= min) max = min + 1; int fs = Ui.Fs(11); DrawRect(new(l, 4, w, h), Ui.Plate);
        for (int i = 0; i <= 4; i++) { float y = 4 + h - h * i / 4; DrawLine(new(l, y), new(l + w, y), new Color(Ui.Text, 0.12f)); double v = min + (max - min) * i / 4; DrawString(Ui.Body, new(0, y + 4), Math.Abs(v) >= 1e6 ? (v / 1e6).ToString("0.#") + "M" : Math.Abs(v) >= 1e4 ? (v / 1e3).ToString("0") + "k" : v.ToString("0.#"), HorizontalAlignment.Right, l - 5, fs, Ui.Soft); }
        for (int i = 0; i < X.Length; i++) if (X[i] != "") DrawString(Ui.Body, new(l + w * i / Math.Max(1, X.Length - 1) - 14, Size.Y - 4), X[i], HorizontalAlignment.Left, -1, fs, Ui.Soft);
        foreach (var (_, c, v) in Series) { if (v.Length < 2) continue; DrawPolyline(v.Select((x, i) => new Vector2(l + w * i / (v.Length - 1), 4 + h - (float)((x - min) / (max - min)) * h)).ToArray(), c, 2, true); } DrawRect(new(l, 4, w, h), new Color(Ui.Text, 0.4f), false, 1);
    }
}
