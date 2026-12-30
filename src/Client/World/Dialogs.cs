using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Decisions, answers to offers, the seven-day comparison of plans and the operation planner.</summary>
public partial class WorldScreen
{
    // ------------------------------------------------------------- events and offers
    object[] EventArgs_(ActiveEvent e) => [e.Event.StartsWith("sys_c") ? W.S.Wars.Find(w => w.Id == e.Region) is { } w ? Tx.Stored(w.Name) : "" : e.Region >= 0 && e.Region < W.R ? Tx.Region(e.Region) : "", e.From >= 0 ? Tx.Name(e.From) : ""];
    public string EventTitle(ActiveEvent e) => T("ev." + e.Event + ".t", EventArgs_(e));
    void ShowDecisions()
    {
        if (App.I.DialogOpen || Observer || Input.IsMouseButtonPressed(MouseButton.Left)) return; if (ShowFinale()) return; foreach (var e in W.S.Events) if (e.Country == Me && _shown.Add(e.Id)) { ShowEvent(e); return; }
        if (App.I.Settings.AutoPause.Contains("offer")) foreach (var o in W.S.Offers) if (o.To == Me && o.State == OfferState.Open && _shown.Add(-o.Id)) { ShowOffer(o); return; }
    }
    void ShowEvent(ActiveEvent e)
    {
        if (!W.Content.EventById.TryGetValue(e.Event, out var d)) return; _shown.Add(e.Id); App.I.Audio?.Play("event"); if (e.Event == "sys_conference") { App.I.Dialog(EventTitle(e), Ui.V(Ui.L(T("ev." + e.Event + ".d", EventArgs_(e)), 15, null, true)), new(560, 260), (T("ev.sys_conference.o.auto"), () => Do("event", ("id", e.Id), ("option", 0)), false), (T("cmd.peace_talks"), () => { PeaceWar = e.Region; OpenBook("diplo", "peace"); }, true)); return; }
        var pic = new EventPicture { Kind = d.Picture == "" ? d.Kind : d.Picture, Seed = d.Id, CustomMinimumSize = new(0, 190) }; bool place = e.Region >= 0 && e.Region < W.R && !e.Event.StartsWith("sys_"); var foot = Gap_(Ui.H(Pic(Tx.Flag(e.From >= 0 ? e.From : Me), 32, 22), Ui.Icon("clock", 15), Ui.L(T("nt.answer_until", Tx.Date(e.Expires)), 12, Ui.Soft), Ui.Spacer(), place ? Ui.IconButton("map", T("dip.show"), () => { App.I.CloseTopDialog(); M.FlyTo(M.RegionPos(e.Region), 22); Select(new("region", e.Region)); }, 18) : null), 6);
        var v = Gap_(Ui.V(pic, foot, Ui.L(T("ev." + e.Event + ".d", EventArgs_(e)), 15, null, true), Ui.Gap(2)), 7); for (int i = 0; i < d.Options.Length; i++)
        {
            int n = i; var o = d.Options[i]; bool ok = W.Events.Available(o, C, e.Region); var fx = o.Effects.Select(f => EffectText(f, e)).Where(x => x != "").ToList(); var name = Centre(Ui.L(T("ev." + e.Event + ".o." + o.Id, EventArgs_(e)), 14, ok ? null : Ui.Soft, true, true)); var small = Centre(Ui.L(string.Join("  ·  ", fx), 11, Ui.Gold, true));
            var b = Ui.CardButton(Gap_(Ui.V(name, fx.Count > 0 ? small : null), 0), () => { App.I.CloseTopDialog(); Do("event", ("id", e.Id), ("option", n)); MarkDirty(); }, ok ? string.Join("\n", fx) : T("event.option"), false, null, 7).Expand(); b.Disabled = !ok; v.AddChild(b);
        }
        App.I.Dialog(EventTitle(e), Ui.Scroll(v), new(600, Math.Min(690, 400 + d.Options.Length * 54)));
    }
    /// <summary>Known consequences of an answer in words. Hidden chains are only announced, not revealed.</summary>
    string EffectText(string s, ActiveEvent e)
    {
        var t = s.Split(' ', StringSplitOptions.RemoveEmptyEntries); string a = t.Length > 1 ? t[1] : "", b = t.Length > 2 ? t[2] : ""; string N(string x) => x == "THIS" ? Tx.Name(Me) : x == "FROM" ? e.From >= 0 ? Tx.Name(e.From) : "–" : Tx.Name(x); string Sg(string x) => int.TryParse(x, out int v) ? v.ToString("+0;−0;0") : x; string Pt(string x) => int.TryParse(x, out int v) ? (v / 10.0).ToString("+0.#;−0.#;0") : x;
        return t[0] switch
        {
            "ind" => t.Length > 3 ? $"{N(a)}: {T("ind." + b)} {Pt(t[3])}" : $"{T("ind." + a)} {Pt(b)}", "money" => T("fx.money", Sg(a)), "stock" => $"{T("good." + a)} {Sg(b)}", "rel" => T("fx.rel", N(a), Pt(b)), "relall" => T("fx.relall", a == "all" ? T("ui.all") : T("fx.bloc", T("bloc." + a)), Pt(b)), "war" => T("fx.war", N(a)), "annex" => T("fx.annex", N(a)), "cede" or "occupy" => T("fx.cede", string.Join(", ", a.Split(',').SelectMany(W.Events.Regions).Take(5).Select(Tx.Region)), N(b)), "puppet" => T("fx.puppet", N(a)), "treaty" => T("fx.treaty", T("treaty." + a), N(b)), "endtreaty" => T("fx.endtreaty", T("treaty." + a), N(b)),
            "alliance" => T("fx.alliance", Tx.Stored("@alliance." + a)), "join" => T("fx.join", N(a)), "peace" => T("fx.peace", N(a)), "ceasefire" => T("fx.peace", N(a)), "mod" => T("fx.mod", T("mod." + a), Pt(b), t.Length > 3 ? t[3] : ""), "dead" => T("fx.dead", Tx.N(long.Parse(a))), "people" => T("fx.people", Sg(a)), "damage" => T("fx.damage", T("bld." + a)), "region" => $"{T("in." + a)} {Pt(b)}", "build" => T("fx.build", T("bld." + a)), "gov" => T("fx.gov", T("gov." + a)), "party" => $"{T("bloc." + a)} {Pt(b)} %", "law" => T("fx.law", T("law." + a)), "release" => T("fx.release", N(a)), "mobilise" => T("fx.mobilise"), "will" => T("fx.will", Pt(a)), "tech" => T("fx.tech", T("tech." + a)), "divisions" => T("fx.divisions", a), "exile" => T("fx.exile"), "subject" => T("fx.subject", N(a)), "free" => T("fx.free", a == "" ? Tx.Name(Me) : N(a)), "trigger" => T("fx.trigger"), "goal" => T("fx.goal", N(a)), "minister" => T("fx.minister", string.Join(' ', t.Skip(3)).Replace('_', ' '), T("post." + a)), _ => "",
        };
    }
    public string OfferText(Offer o)
    {
        var l = new List<string> { T("offer." + o.Kind + ".d") }; if (o.Kind == "trade") { bool fromSells = o.Arg != 1; l.Add(T("of.trade", Tx.Name(fromSells ? o.From : o.To), Tx.Name(fromSells ? o.To : o.From), Tx.Milli(o.Daily), Tx.Good(o.Good), Tx.Price(o.Price))); l.Add(T("of.fair", Tx.Price(W.Rules.Goods[(int)o.Good].Price), Tx.Price(o.Daily * o.Price / 1000))); } else if (o.Kind == "milaid") l.Add($"{Tx.Good(o.Good)}: {Tx.Milli(o.Daily)} {T("ui.per_day")}"); else if (o.Price > 0) l.Add(T("dip.money", Tx.Milli(o.Price)));
        if (o.Kind == "licence" && o.Regions.Length > 0) l.Add(T("tech." + W.Rules.Techs[o.Regions[0]].Id)); else if (o.Regions.Length > 0) l.Add(string.Join(", ", o.Regions.Take(12).Select(Tx.Region))); foreach (var t in o.Terms) l.Add("• " + TermText(t)); if (o.Kind is "trade" or "transit" or "nonaggression" or "guarantee" or "access" or "ports" or "airfields" or "intel" or "milaid" or "ecoaid" or "reconstruction") l.Add(T("dip.days", o.Days)); return string.Join("\n", l);
    }
    void ShowOffer(Offer o)
    {
        _shown.Add(-o.Id); bool ours = o.To == Me && o.State == OfferState.Open; int other = o.From == Me ? o.To : o.From; var v = Ui.V(Ui.H(Ui.Img(Tx.Flag(other), 44), Ui.V(Ui.L(Tx.Name(other), 18, null, false, false, true), Note(T("in.opinion") + " " + (W.Opinion(Me, other) / 10).ToString("+0;-0;0") + " · " + T("ofst." + o.State) + (o.State == OfferState.Open ? " · " + T("ui.until", Tx.Date(o.Expires)) : ""))).Expand()), Ui.L(OfferText(o), 15, null, true)); if (o.Reasons.Count > 0 && o.From == Me) { v.AddChild(Ui.H2(T("dip.reasons"))); foreach (var r in o.Reasons) v.AddChild(Ui.L("• " + Tx.T(r), 13, null, true)); }
        if (ours && o.Previous >= 0) v.AddChild(Note(T("of.counter")));
        if (ours) App.I.Dialog(T("offer." + o.Kind), Ui.Scroll(v), new(600, 430), (T("of.reject"), () => Do("offer_answer", ("id", o.Id), ("accept", false)), false), (T("of.counter_make"), () => { Partner = other; _offerKind = o.Kind; if (o.Kind == "trade") { _of["good"] = (long)o.Good; _of["daily"] = o.Daily; _of["days"] = o.Days; _of["buy"] = o.Arg != 1 ? 1 : 0; } OpenBook("diplo", "relations"); }, false), (T("of.accept"), () => Do("offer_answer", ("id", o.Id), ("accept", true)), true));
        else App.I.Dialog(T("offer." + o.Kind), Ui.Scroll(v), new(600, 430), (T("ui.close"), null, true));
    }
    /// <summary>Check boxes for the three goals that count. The fourth choice replaces the oldest one, so the order is always complete.</summary>
    Control GoalChoice()
    {
        var v = Ui.V(); var picked = Enumerable.Range(0, C.Goals.Count).Where(i => !C.Goals[i].Aside).ToList(); var boxes = new List<CheckBox>(); int max = Math.Min(ScoreSystem.Main, C.Goals.Count);
        for (int i = 0; i < C.Goals.Count; i++)
        {
            int n = i; var b = Ui.Check(T("goal." + C.Goals[i].Id), !C.Goals[i].Aside, on =>
            {
                if (on) { picked.Add(n); if (picked.Count > max) { boxes[picked[0]].SetPressedNoSignal(false); picked.RemoveAt(0); } } else if (picked.Count <= max) { boxes[n].SetPressedNoSignal(true); return; }
                Do("goals", ("ids", picked.ToArray()));
            }); boxes.Add(b); v.AddChild(b);
        }
        return v;
    }
    /// <summary>First sheet of a new campaign: who we are, what we want and what threatens us.</summary>
    void AfterOpen()
    {
        if (W.S.History.Any(k => k.Type != "control") || W.Day > 0 || Observer) return; var d = Tx.Def(Me); var v = Ui.V(Ui.H(Ui.Img(Tx.Flag(Me), 72), Ui.V(Ui.L(Tx.Name(Me), 24, null, false, false, true), Note($"{T("gov." + C.Gov)} · {Tx.Party(C, C.Ruling)} · {Tx.Date(W.Hour)}")).Expand()), Ui.L(T("scen.w" + W.S.Settings.Scenario + ".d"), 14, null, true)); void List(string k, string[] x) { if (x.Length == 0) return; v.AddChild(Ui.H2(T(k))); foreach (var s in x) v.AddChild(Ui.L("• " + s, 14, null, true)); } List("ng.strengths", App.En ? d.StrengthsEn : d.StrengthsCs); List("ng.problems", App.En ? d.ProblemsEn : d.ProblemsCs); v.AddChild(Ui.H2(T("gl.choose"))); v.AddChild(Note(T("gl.note"))); v.AddChild(GoalChoice()); v.AddChild(Ui.H2(T("ng.first"))); v.AddChild(Ui.L(T("ng.first.d"), 14, null, true));
        App.I.Dialog(T("ng.briefing"), Ui.Scroll(v), new(720, 620), (T("ng.guide"), () => Guide.Start(this), false), (T("ui.understood"), null, true));
    }

    // ------------------------------------------------------------- comparison of two plans
    sealed class PlanEdit { public int[] Order = []; public int Civil, Reserve, Tax, Social, Mob; public PlanEdit Copy() => new() { Order = [.. Order], Civil = Civil, Reserve = Reserve, Tax = Tax, Social = Social, Mob = Mob }; }
    PlanEdit Now_() => new() { Order = [.. C.Priority], Civil = C.CivilShare, Reserve = C.ReserveDays, Tax = C.TaxRate, Social = C.SocialRate, Mob = C.Mobilised };
    List<(string, (string, string)[])> Orders(PlanEdit p)
    {
        var l = new List<(string, (string, string)[])>(); if (!p.Order.SequenceEqual(C.Priority)) l.Add(("priority", [("order", string.Join(",", p.Order))])); if (p.Civil != C.CivilShare) l.Add(("civil_share", [("value", p.Civil.ToString())])); if (p.Reserve != C.ReserveDays) l.Add(("reserve_days", [("value", p.Reserve.ToString())])); if (p.Tax != C.TaxRate) l.Add(("budget", [("item", "tax"), ("value", p.Tax.ToString())])); if (p.Social != C.SocialRate) l.Add(("budget", [("item", "social"), ("value", p.Social.ToString())])); if (p.Mob != C.Mobilised) l.Add(("mobilise", [("value", p.Mob.ToString())])); return l;
    }
    Control? _cmpDialog; public bool Comparing => IsInstanceValid(_cmpDialog) && _cmpDialog!.IsInsideTree();
    public void ComparePlans()
    {
        bool was = Paused; Pause(); _ = was; var a = Now_(); var b = Now_(); var body = Ui.V(); var result = Ui.V(); bool running = false;
        void Build()
        {
            Ui.Clear(body); body.AddChild(Note(T("cmp.note"))); Control Side_(string title, PlanEdit p) { var v = Ui.V(Ui.H2(T(title))); for (int i = 0; i < p.Order.Length; i++) { int n = i; void Mv(int d) { int j = n + d; if (j < 0 || j >= p.Order.Length) return; (p.Order[n], p.Order[j]) = (p.Order[j], p.Order[n]); Build(); } v.AddChild(Ui.H(Ui.L($"{i + 1}. {T("cat." + (Cat)p.Order[i])}", 13, null, true), Ui.IconButton("up", "", () => Mv(-1), 11), Ui.IconButton("down", "", () => Mv(1), 11))); } void Sl(string key, int lo, int hi, int st, int val, Func<int, string> f, Action<int> set) { var l = Ui.L(T(key, f(val)) + (key.StartsWith("bu.") ? ": " + f(val) : ""), 13); v.AddChild(l); v.AddChild(Ui.Slider(lo, hi, st, val, x => { set((int)x); l.Text = T(key, f((int)x)) + (key.StartsWith("bu.") ? ": " + f((int)x) : ""); })); } Sl("ec.civil", 0, 900, 50, p.Civil, Tx.Pm, x => p.Civil = x); Sl("st.reserve", 5, 90, 5, p.Reserve, x => x.ToString(), x => p.Reserve = x); Sl("bu.r_tax", 0, 1000, 25, p.Tax, Tx.Pm, x => p.Tax = x); Sl("bu.r_social", 0, 1000, 25, p.Social, Tx.Pm, x => p.Social = x); v.AddChild(Ui.L(T("mo.state"), 12, Ui.Soft)); v.AddChild(Ui.Choice([T("mo.s0"), T("mo.s500"), T("mo.s1000")], p.Mob / 500, i => p.Mob = i * 500)); return Ui.Card(v, Ui.Plate, 8).Expand(); }
            body.AddChild(Ui.H(Side_("cmp.a", a), Side_("cmp.b", b))); body.AddChild(Ui.B(T("cmp.run"), Run, "", "compare", true)); if (result.GetParent() == null) body.AddChild(result); 
        }
        async void Run()
        {
            if (running) return; running = true; Ui.Clear(result); result.AddChild(Note(T("cmp.running"))); var ca = PlanPreview.Copy(W); var cb = PlanPreview.Copy(W); int me = Me; var oa = Orders(a).Select(o => new Command(o.Item1, o.Item2)).ToList(); var ob = Orders(b).Select(o => new Command(o.Item1, o.Item2)).ToList(); int before = W.Hour is var h0 ? (int)h0 : 0; PlanResult ra, rb;
            try { var t1 = Task.Run(() => PlanPreview.Run(ca, me, oa, 168)); var t2 = Task.Run(() => PlanPreview.Run(cb, me, ob, 168)); ra = await t1; rb = await t2; } catch (Exception e) { running = false; if (IsInstanceValid(result)) { Ui.Clear(result); result.AddChild(Ui.L(e.Message, 13, Ui.Bad, true)); } return; }
            running = false; if (!IsInstanceValid(result) || !result.IsInsideTree()) return; Ui.Clear(result); _ = before; var g = new GridContainer { Columns = 4 }; g.AddThemeConstantOverride("h_separation", 18); void L(string name, long x, long y, Func<long, string> f, bool more = true) { g.AddChild(Ui.L(name, 13, Ui.Soft, true)); g.AddChild(Ui.L(f(x), 14, null, false, true).Min(90)); g.AddChild(Ui.L(f(y), 14, null, false, true).Min(90)); long d = y - x; g.AddChild(Ui.L(d == 0 ? "=" : (d > 0 ? "+" : "−") + f(Math.Abs(d)), 13, d == 0 ? Ui.Soft : d > 0 == more ? Ui.Good : Ui.Bad).Min(90)); }
            foreach (var k in new[] { "cmp.measure", "cmp.a", "cmp.b", "cmp.diff" }) g.AddChild(Ui.L(T(k), 13, null, false, true)); string P(long v) => (v / 10.0).ToString("0.#") + " %"; string N(long v) => Tx.N(v); L(T("in.food"), ra.FoodService, rb.FoodService, P); L(T("in.goods"), ra.GoodsService, rb.GoodsService, P); L(T("in.energy"), ra.Energy, rb.Energy, P); L(T("ind.Trust"), ra.Trust, rb.Trust, P); L(T("unit.supply"), ra.Supply, rb.Supply, P); L(T("cmp.hungry"), ra.Hungry, rb.Hungry, N, false); L(T("cmp.delivered"), ra.Delivered, rb.Delivered, N); L(T("cmp.waiting"), ra.Waiting, rb.Waiting, N, false); L(T("cmp.missing"), ra.Missing / 1000, rb.Missing / 1000, N, false); L(T("cmp.promises"), ra.Promises, rb.Promises, P); L(T("cmp.blocked"), ra.LinesBlocked, rb.LinesBlocked, N, false); L(T("bu.treasury"), ra.Treasury / 1000, rb.Treasury / 1000, N); foreach (var x in new[] { Good.Food, Good.Coal, Good.Steel, Good.Fuel, Good.Munitions, Good.Consumer }) L(T("cmp.stock", Tx.Good(x)), ra.Stock[(int)x] / 1000, rb.Stock[(int)x] / 1000, N);
            result.AddChild(Ui.Card(g, Ui.Plate, 10)); foreach (var x in ra.Refused.Concat(rb.Refused).Distinct()) result.AddChild(Ui.L(T(x), 13, Ui.Bad, true)); result.AddChild(Note(T("cmp.uncertain"))); void Use(PlanEdit p) { App.I.CloseTopDialog(); var l = Orders(p); foreach (var o in l) Do(new Command(o.Item1, o.Item2)); App.I.Toast(T(l.Count == 0 ? "cmp.no_change" : "cmp.used", l.Count)); } result.AddChild(Ui.H(Ui.B(T("cmp.use_a"), () => Use(a), "", "check"), Ui.B(T("cmp.use_b"), () => Use(b), "", "check", true)));
        }
        Build(); _cmpDialog = App.I.Dialog(T("world.compare"), Ui.Scroll(body), new(860, 700));
    }

    // ------------------------------------------------------------- operation planner
    Operation? _plan; PanelContainer? _planBox; Action<int>? _pickTarget; int _planPhase;
    int SectorOf(Pick p) => p.Kind switch { "sector" => p.Id, "unit" => W.DivById.TryGetValue(p.Id, out var d) ? d.Sector : -1, "contact" => C.Contacts.Find(x => x.Div == p.Id)?.Sector ?? -1, "battle" => W.S.Battles.Find(b => b.Id == p.Id)?.Sector ?? -1, _ => -1 };
    void PlanOperation(int[] units, int sector)
    {
        var u = units.Where(W.DivById.ContainsKey).ToArray(); var o = new Operation { Id = -1, Country = (short)Me, Name = T("op.default_name", W.S.Operations.Count(x => x.Country == Me) + 1), Army = u.Length == 0 ? C.Armies.FirstOrDefault()?.Id ?? -1 : -1 }; bool foe = sector >= 0 && W.AtWar(Me, W.S.Control[sector]);
        if (foe) { o.Phases.Add(new Phase { Kind = "attack", Units = u, Targets = [sector], Start = [new() { Op = "supply", Value = 70 }, new() { Op = "cohesion", Value = 70 }], Abort = [new() { Op = "losses", Value = 25 }] }); o.Phases.Add(new Phase { Kind = "hold", Units = u, Targets = [sector], Start = [new() { Op = "previous" }] }); } else o.Phases.Add(new Phase { Kind = "gather", Units = u, Targets = sector >= 0 ? [sector] : [] }); OpenPlanner(o);
    }
    void OpenPlanner(Operation o)
    {
        CloseBook(); ClearSide(); _plan = JsonSerializer.Deserialize<Operation>(JsonSerializer.Serialize(o, Fields), Fields)!; _planPhase = 0; M.Draft = _plan; _planBox?.QueueFree(); _planBox = new PanelContainer(); _planBox.AddThemeStyleboxOverride("panel", Skin.None); AddChild(_planBox); _planBox.SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide); _planBox.OffsetRight = Math.Min(450, Size.X); _planBox.OffsetTop = TopEdge + 2; _planBox.OffsetBottom = -BottomEdge; _planBox.ZIndex = 5; BuildPlanner();
    }
    static readonly JsonSerializerOptions Fields = new() { IncludeFields = true, IgnoreReadOnlyProperties = true };
    void ClosePlanner() { _planBox?.QueueFree(); _planBox = null; _plan = null; _pickTarget = null; M.Draft = null; MarkDirty(); }
    void BuildPlanner()
    {
        if (_planBox == null || _plan == null) return; var o = _plan; float sc = _planBox.FindChild("pscroll", true, false) is ScrollContainer os ? os.ScrollVertical : 0; Ui.Clear(_planBox); var nm = new LineEdit { Text = o.Name, MaxLength = 40 }; nm.TextChanged += t => o.Name = t; var v = Ui.V(); var arm = C.Armies.ToList(); v.AddChild(Ui.H(Ui.L(T("op.army"), 13).Min(120), Ui.Choice(arm.Select(a => Tx.Stored(a.Name)).Prepend(T("op.by_phase")), arm.FindIndex(a => a.Id == o.Army) + 1, i => { o.Army = i == 0 ? -1 : arm[i - 1].Id; BuildPlanner(); }).Expand()));
        for (int i = 0; i < o.Phases.Count; i++)
        {
            int n = i; var p = o.Phases[i]; bool open = i == _planPhase; var card = Ui.V(); var h = Ui.B($"{i + 1}. {T("opk." + p.Kind)}" + (p.Targets.Length > 0 ? " – " + (p.Kind == "air" ? Tx.Region(p.Targets[0]) : Tx.Sector(p.Targets[0])) : ""), () => { _planPhase = open ? -1 : n; _pickTarget = null; BuildPlanner(); }); h.Alignment = HorizontalAlignment.Left; h.ClipText = true; card.AddChild(Ui.H(h.Expand(), Ui.IconButton("trash", T("ui.remove"), () => { o.Phases.RemoveAt(n); _planPhase = -1; BuildPlanner(); }, 13)));
            if (open)
            {
                card.AddChild(Ui.Choice(OperationSystem.Kinds.Select(k => T("opk." + k)), Array.IndexOf(OperationSystem.Kinds, p.Kind), k => { p.Kind = OperationSystem.Kinds[k]; p.Targets = []; BuildPlanner(); })); card.AddChild(Note(T("opk." + p.Kind + ".d")));
                card.AddChild(Ui.H(Ui.L(T("op.units", W.Ops.Units(o, p).Count), 13, null, true), Ui.B(T("op.take_units", M.Units.Count), () => { p.Units = [.. M.Units.Where(W.DivById.ContainsKey)]; BuildPlanner(); }, T("op.take_units_tip"), "", false, M.Units.Count > 0), p.Units.Length > 0 ? Ui.IconButton("close", T("op.army_units"), () => { p.Units = []; BuildPlanner(); }, 12) : null)); bool picking = _pickTarget != null;
                foreach (int t in p.Targets) { int tt = t; card.AddChild(Ui.H(Ui.Icon("target", 14), Ui.L(p.Kind == "air" ? Tx.Region(t) : Tx.Sector(t), 13, null, true), Ui.IconButton("close", T("ui.remove"), () => { p.Targets = p.Targets.Where(x => x != tt).ToArray(); BuildPlanner(); }, 11))); } card.AddChild(Ui.B(T(picking ? "op.picking" : "op.add_target"), () => { _pickTarget = picking ? null : s => { int id = p.Kind == "air" ? W.Map.SectorRegion[s] : s; if (!p.Targets.Contains(id)) p.Targets = [.. p.Targets, id]; BuildPlanner(); M.QueueRedraw(); }; BuildPlanner(); }, "", "target", picking));
                void Conds(string title, List<Condition> l, string def) { card.AddChild(Ui.H(Ui.L(T(title), 13, Ui.Accent, true, true), Ui.IconButton("plus", T("op.add_condition"), () => { l.Add(new Condition { Op = def, Value = Def(def) }); BuildPlanner(); }, 12))); foreach (var k in l) { var kk = k; var ops = OperationSystem.ConditionOps.ToList(); var row = Ui.H(Ui.Choice(ops.Select(x => T("condn." + x)), ops.IndexOf(k.Op), x => { kk.Op = ops[x]; kk.Value = Def(kk.Op); kk.Arg = kk.Op == "after" ? W.Now.AddDays(7).ToString("yyyy-MM-dd") : ""; BuildPlanner(); }).Expand()); if (k.Op == "after") { var e = new LineEdit { Text = k.Arg, CustomMinimumSize = new(104, 0) }; e.TextChanged += x => kk.Arg = x; row.AddChild(e); } else if (k.Op is not ("always" or "previous" or "daylight" or "control")) { var sb = new SpinBox { MinValue = 0, MaxValue = k.Op is "days" or "hold_days" ? 365 : 100, Value = k.Value, CustomMinimumSize = new(84, 0) }; sb.ValueChanged += x => kk.Value = (int)x; row.AddChild(sb); } row.AddChild(Ui.IconButton("close", T("ui.remove"), () => { l.Remove(kk); BuildPlanner(); }, 11)); card.AddChild(row); } }
                Conds("op.start", p.Start, "supply"); Conds("op.abort", p.Abort, "losses"); Conds("op.retreat", p.Retreat, "cohesion");
                foreach (var k in p.Start) if (W.Ops.Test(o, p, k) is { ok: false } r) card.AddChild(Ui.L("✕ " + CondText(k) + " (" + T("op.now", r.now) + ")", 12, Ui.Bad, true));
                if (p.Kind == "landing" && p.Targets.Length > 0 && W.Map.Coastal(p.Targets[0])) { var why = W.Navy.CheckTransport(C, W.Ops.Units(o, p), -1, p.Targets[0], out _, out int hrs); foreach (var m in why) card.AddChild(Ui.L("✕ " + Tx.T(m), 12, Ui.Bad, true)); if (why.Count == 0) card.AddChild(Ui.L(T("op.sail_time", hrs), 12, Ui.Good, true)); }
            }
            v.AddChild(Ui.Card(card, open ? Ui.Plate : Ui.Deep, 7));
        }
        v.AddChild(Ui.B(T("op.add_phase"), () => { o.Phases.Add(new Phase { Kind = o.Phases.Count == 0 ? "gather" : "attack", Units = o.Phases.Count > 0 ? [.. o.Phases[^1].Units] : [], Start = o.Phases.Count > 0 ? [new() { Op = "previous" }] : [] }); _planPhase = o.Phases.Count - 1; BuildPlanner(); }, "", "plus", false, o.Phases.Count < 8)); var err = W.Ops.Validate(o); v.AddChild(Ui.L(err == "" ? T("op.valid") : T(err), 13, err == "" ? Ui.Good : Ui.Bad, true));
        void Save(bool approve) { o.State = OpState.Draft; o.Log.Clear(); var r = Do("operation", ("action", "save"), ("id", o.Id), ("data", JsonSerializer.Serialize(o, Fields))); if (!r.Ok) return; int id = o.Id >= 0 ? o.Id : W.S.Operations.LastOrDefault(x => x.Country == Me)?.Id ?? -1; if (approve) Do("operation", ("action", "approve"), ("id", id)); ClosePlanner(); if (id >= 0) Select(new("op", id)); }
        var scroll = Ui.Scroll(v); scroll.Name = "pscroll"; var win = new Win(T("op.planner"), ClosePlanner); win.Lead(Ui.Icon("target", 20)); win.Tool(Ui.Help(T("op.planner_note"))); _planBox.AddChild(win); Ui.Fill(win.Body, nm, scroll, Ui.H(Ui.B(T("op.save"), () => Save(false), "", "save"), Ui.B(T("op.save_approve"), () => Save(true), "", "check", true, err == ""))); if (sc > 0) Callable.From(() => { if (IsInstanceValid(scroll)) scroll.ScrollVertical = (int)sc; }).CallDeferred();
    }
    static int Def(string op) => op switch { "cohesion" or "supply" or "state" => 70, "days" => 3, "weather" => 50, "enemy_max" => 1, "air_cover" => 5, "sea_control" => 60, "losses" => 25, "stock_fuel" or "stock_munitions" => 3, "hold_days" => 5, _ => 0 };
}

/// <summary>Engraving above a decision, drawn from a few motives. Every picture is generated by the game.</summary>
public partial class EventPicture : Control
{
    static readonly Color Ink = new("2A2118"), Sky = new("CDB88C"), Pale = new("EADBB4"), Haze = new("7D6A48"), Sea = new("5C7378"), Rust = new("8E3B28"), Lamp = new("E2B04A");
    public string Kind = "", Seed = "";
    public EventPicture() { ClipContents = true; }
    public override void _Draw()
    {
        float w = Size.X, h = Size.Y; uint s = StableHash.Of(Seed); float R(int n) => (s >> n) % 100 / 100f; var ink = new Color(Ink, 0.85f); DrawRect(new(0, 0, w, h), Sky); for (float y = 4; y < h * 0.62f; y += 5) DrawLine(new(0, y), new(w, y), new Color(Ink, 0.06f + 0.05f * (y / h))); float hor = h * (0.6f + 0.08f * R(3)); var hill = new List<Vector2> { new(0, h) }; for (int i = 0; i <= 40; i++) hill.Add(new(w * i / 40, hor - 14 * MathF.Sin(i * 0.23f + s % 7) - 9 * MathF.Sin(i * 0.61f + s % 11))); hill.Add(new(w, h)); DrawColoredPolygon([.. hill], new Color(Haze, 0.35f)); DrawRect(new(0, hor + 14, w, h), new Color(Ink, 0.16f)); float cx = w * (0.32f + 0.36f * R(9)), g = hor + 26;
        void House(float x, float k) { DrawRect(new(x, g - 26 * k, 30 * k, 26 * k), ink); DrawColoredPolygon([new(x - 3 * k, g - 26 * k), new(x + 15 * k, g - 40 * k), new(x + 33 * k, g - 26 * k)], Rust.Darkened(0.2f)); for (int i = 0; i < 3; i++) DrawRect(new(x + 5 * k + i * 8 * k, g - 19 * k, 4 * k, 7 * k), Lamp); }
        switch (Kind)
        {
            case "war": case "battle": case "army": for (int i = 0; i < 9; i++) { float x = cx - 130 + i * 30; DrawCircle(new(x, g - 21), 5, ink); DrawColoredPolygon([new(x - 6, g), new(x - 5, g - 15), new(x + 5, g - 15), new(x + 6, g)], ink); DrawLine(new(x + 6, g - 4), new(x + 11, g - 36), ink, 2); } for (int i = 0; i < 4; i++) DrawCircle(new(w * (0.1f + 0.25f * i), hor - 20 - 9 * i % 17), 14 + 5 * i, new Color(Haze, 0.28f)); break;
            case "plane": for (int i = 0; i < 3; i++) { var c = new Vector2(cx - 90 + i * 80, h * (0.3f + 0.1f * (i % 2))); DrawColoredPolygon([c + new Vector2(-30, 2), c + new Vector2(24, -3), c + new Vector2(30, 1), c + new Vector2(24, 5), c + new Vector2(-28, 6)], ink); DrawColoredPolygon([c + new Vector2(-4, 1), c + new Vector2(10, 1), c + new Vector2(-6, 24), c + new Vector2(-13, 24)], ink); DrawColoredPolygon([c + new Vector2(-4, 1), c + new Vector2(8, 0), c + new Vector2(-1, -15), c + new Vector2(-7, -15)], ink); DrawColoredPolygon([c + new Vector2(-30, 3), c + new Vector2(-22, 2), c + new Vector2(-31, -9)], Rust); } break;
            case "crowd": for (int row = 0; row < 3; row++) for (int i = 0; i < 26; i++) { float x = w * (i + 0.5f * (row % 2)) / 25, y = g - 10 + row * 13; DrawCircle(new(x, y - 13), 5, new Color(ink, 0.55f + 0.15f * row)); DrawColoredPolygon([new(x - 9, h), new(x - 7, y - 6), new(x + 7, y - 6), new(x + 9, h)], new Color(ink, 0.55f + 0.15f * row)); if ((i + row * 5 + s) % 7 == 0) { DrawLine(new(x, y - 10), new(x, y - 48), ink, 2); DrawRect(new(x - 15, y - 62, 30, 17), i % 2 == 0 ? Rust : Pale); } } break;
            case "farm": House(cx + 40, 1.2f); for (int i = 0; i < 34; i++) { float x = w * i / 34 + 6, y = g + (i % 3) * 6; DrawLine(new(x, y), new(x + 2, y - 24), Lamp.Darkened(0.1f), 2); DrawCircle(new(x + 2, y - 26), 3, Lamp); } break;
            case "hospital": DrawRect(new(cx - 80, g - 58, 160, 58), Pale); DrawRect(new(cx - 80, g - 58, 160, 58), ink, false, 2); DrawRect(new(cx - 6, g - 52, 12, 34), Rust); DrawRect(new(cx - 17, g - 41, 34, 12), Rust); for (int i = 0; i < 4; i++) { DrawRect(new(cx - 70 + i * 14, g - 40, 8, 11), ink); DrawRect(new(cx + 25 + i * 14, g - 40, 8, 11), ink); } break;
            case "school": DrawRect(new(cx - 90, g - 50, 180, 50), ink); DrawColoredPolygon([new(cx - 98, g - 50), new(cx, g - 72), new(cx + 98, g - 50)], Rust.Darkened(0.2f)); for (int i = 0; i < 8; i++) DrawRect(new(cx - 82 + i * 22, g - 38, 12, 16), Lamp); break;
            case "radio": for (int i = 0; i < 2; i++) { float x = cx - 40 + i * 90; DrawPolyline([new(x - 14, g), new(x, g - 92), new(x + 14, g)], ink, 2.5f, true); for (int k = 1; k < 5; k++) DrawLine(new(x - 14 + k * 2.7f, g - k * 18), new(x + 14 - k * 2.7f, g - k * 18), ink, 1.5f); for (int k = 1; k < 4; k++) { DrawArc(new(x, g - 92), 10 * k, -0.9f, 0.9f, 12, new Color(Sea, 0.7f), 1.6f, true); DrawArc(new(x, g - 92), 10 * k, Mathf.Pi - 0.9f, Mathf.Pi + 0.9f, 12, new Color(Sea, 0.7f), 1.6f, true); } } break;
            case "road": DrawColoredPolygon([new(cx - 90, h), new(cx - 8, hor), new(cx + 8, hor), new(cx + 90, h)], new("A89B82")); for (int i = 0; i < 5; i++) { float k = i / 5f, y = hor + (h - hor) * k; DrawRect(new(cx - 26 * k - 4 + (i % 2 == 0 ? 24 : -24) * k, y - 14 * k - 5, 12 + 22 * k, 9 + 13 * k), ink); } break;
            case "fort": DrawColoredPolygon([new(cx - 120, g), new(cx - 80, g - 42), new(cx + 80, g - 42), new(cx + 120, g)], ink); DrawRect(new(cx - 50, g - 28, 34, 7), Lamp); DrawRect(new(cx + 16, g - 28, 34, 7), Lamp); for (int i = 0; i < 14; i++) { float x = w * i / 14 + 10; DrawLine(new(x - 8, g + 14), new(x + 8, g - 2), ink, 2); DrawLine(new(x + 8, g + 14), new(x - 8, g - 2), ink, 2); } break;
            case "treaty": DrawRect(new(cx - 66, h * 0.12f, 132, h * 0.74f), Pale); DrawRect(new(cx - 66, h * 0.12f, 132, h * 0.74f), ink, false, 2); for (int i = 0; i < 6; i++) DrawLine(new(cx - 52, h * 0.24f + i * 9), new(cx + 52 - (i * 13 + s % 20) % 40, h * 0.24f + i * 9), new Color(Ink, 0.5f), 1.5f); DrawCircle(new(cx - 32, h * 0.75f), 8, Rust); DrawCircle(new(cx + 30, h * 0.75f), 8, Sea); DrawPolyline([new(cx - 12, h * 0.77f), new(cx - 5, h * 0.71f), new(cx + 2, h * 0.79f), new(cx + 12, h * 0.72f)], ink, 1.5f, true); break;
            case "sea": case "ship": case "navy": case "trade": DrawRect(new(0, hor + 8, w, h), new Color(Sea, 0.35f)); DrawColoredPolygon([new(cx - 120, g - 12), new(cx + 130, g - 12), new(cx + 100, g + 12), new(cx - 100, g + 12)], ink); DrawRect(new(cx - 40, g - 34, 70, 22), ink); DrawRect(new(cx - 14, g - 58, 13, 25), Rust); DrawRect(new(cx + 10, g - 54, 11, 21), Rust); DrawLine(new(cx - 70, g - 12), new(cx - 70, g - 62), ink, 2); for (int i = 0; i < 9; i++) DrawArc(new(w * i / 8, g + 22), 22, Mathf.Pi, Mathf.Tau, 12, new Color(Pale, 0.5f), 1.5f); break;
            case "map": case "border": for (int i = 0; i < 6; i++) DrawPolyline(Enumerable.Range(0, 20).Select(k => new Vector2(w * k / 19, h * (0.15f + 0.14f * i) + 8 * MathF.Sin(k * 0.7f + i * 2 + s % 5))).ToArray(), new("8A6B43", 0.6f), 1.2f, true); DrawPolyline(Enumerable.Range(0, 16).Select(k => new Vector2(w * (0.3f + 0.03f * k), h * (k / 15f)) + new Vector2(14 * MathF.Sin(k * 1.3f + s % 9), 0)).ToArray(), Rust, 4, true); DrawCircle(new(cx, h * 0.5f), 6, ink); break;
            case "flood": case "disaster": House(cx - 90, 1); House(cx - 30, 1.2f); House(cx + 40, 0.9f); DrawRect(new(0, g - 9, w, h), new Color(Sea, 0.55f)); for (int i = 0; i < 40; i++) DrawLine(new(w * i / 40, (i * 37 + s % 50) % (int)hor), new(w * i / 40 - 5, (i * 37 + s % 50) % (int)hor + 14), new Color(Ink, 0.35f), 1); break;
            case "economy": case "factory": case "strike": DrawRect(new(cx - 110, g - 34, 220, 34), ink); for (int i = 0; i < 3; i++) { DrawRect(new(cx - 90 + i * 70, g - 78, 15, 46), ink); DrawCircle(new(cx - 78 + i * 70, g - 86), 12, new Color(Haze, 0.4f)); DrawCircle(new(cx - 62 + i * 70, g - 96), 16, new Color(Haze, 0.25f)); } for (int i = 0; i < 10; i++) DrawRect(new(cx - 102 + i * 21, g - 24, 12, 12), Lamp); break;
            default: DrawRect(new(cx - 95, g - 44, 190, 44), ink); for (int i = 0; i < 7; i++) DrawRect(new(cx - 84 + i * 26, g - 40, 7, 40), Sky); DrawColoredPolygon([new(cx - 104, g - 44), new(cx, g - 74), new(cx + 104, g - 44)], ink); DrawLine(new(cx, g - 74), new(cx, g - 102), ink, 2); DrawColoredPolygon([new(cx, g - 102), new(cx + 26, g - 96), new(cx, g - 89)], Rust); break;
        }
        DrawRect(new(0, 0, w, h), new Color(Ink, 0.5f), false, 1);
    }
}
