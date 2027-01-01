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
    Operation? _plan; PanelContainer? _planBox; /* sector and sea that were clicked, the other one is -1 */ Action<int, int>? _pickTarget; int _planPhase;
    int SectorOf(Pick p) => p.Kind switch { "sector" => p.Id, "unit" => W.DivById.TryGetValue(p.Id, out var d) ? d.Sector : -1, "contact" => C.Contacts.Find(x => x.Div == p.Id)?.Sector ?? -1, "battle" => W.S.Battles.Find(b => b.Id == p.Id)?.Sector ?? -1, _ => -1 };
    void PlanOperation(int[] units, int sector)
    {
        var u = units.Where(W.DivById.ContainsKey).ToArray(); var o = new Operation { Id = -1, Country = (short)Me, Name = T("op.default_name", W.S.Operations.Count(x => x.Country == Me) + 1), Army = u.Length == 0 ? C.Armies.FirstOrDefault()?.Id ?? -1 : -1 }; bool foe = sector >= 0 && W.AtWar(Me, W.S.Control[sector]);
        if (foe) { o.Phases.Add(new Phase { Kind = "attack", Units = u, Targets = [sector], Start = [new() { Op = "supply", Value = 70 }, new() { Op = "cohesion", Value = 70 }], Abort = [Usual_("losses", false)], Retreat = [Usual_("cohesion", false)] }); o.Phases.Add(new Phase { Kind = "hold", Units = u, Targets = [sector], Start = [new() { Op = "previous" }] }); } else o.Phases.Add(new Phase { Kind = "gather", Units = u, Targets = sector >= 0 ? [sector] : [] }); OpenPlanner(o);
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
            int n = i; var p = o.Phases[i]; bool open = i == _planPhase; var card = Ui.V(); var h = Ui.B($"{i + 1}. {T("opk." + p.Kind)}" + (p.Targets.Length > 0 ? " – " + PlaceText(p, p.Targets[0]) : ""), () => { _planPhase = open ? -1 : n; _pickTarget = null; BuildPlanner(); }); h.Alignment = HorizontalAlignment.Left; h.ClipText = true; card.AddChild(Ui.H(h.Expand(), Ui.IconButton("trash", T("ui.remove"), () => { o.Phases.RemoveAt(n); _planPhase = -1; BuildPlanner(); }, 13)));
            if (open)
            {
                card.AddChild(Ui.Choice(OperationSystem.Kinds.Select(k => T("opk." + k)), Array.IndexOf(OperationSystem.Kinds, p.Kind), k => { bool was = p.Kind == "air"; p.Kind = OperationSystem.Kinds[k]; if (was != (p.Kind == "air")) p.Units = []; p.Targets = []; p.Place = PlaceKind.Auto; _pickTarget = null; BuildPlanner(); })); card.AddChild(Note(T("opk." + p.Kind + ".d")));
                if (p.Kind != "air") card.AddChild(Ui.H(Ui.L(T("op.units", W.Ops.Units(o, p).Count), 13, null, true), Ui.B(T("op.take_units", M.Units.Count), () => { p.Units = [.. M.Units.Where(W.DivById.ContainsKey)]; BuildPlanner(); }, T("op.take_units_tip"), "", false, M.Units.Count > 0), p.Units.Length > 0 ? Ui.IconButton("close", T("op.army_units"), () => { p.Units = []; BuildPlanner(); }, 12) : null)); bool picking = _pickTarget != null;
                foreach (int t in p.Targets) { int tt = t; card.AddChild(Ui.H(Ui.Icon("target", 14), Ui.L(PlaceText(p, t), 13, null, true), Ui.IconButton("close", T("ui.remove"), () => { p.Targets = p.Targets.Where(x => x != tt).ToArray(); BuildPlanner(); }, 11))); } card.AddChild(Ui.B(T(picking ? p.Kind == "air" ? "op.picking_air" : "op.picking" : "op.add_target"), () => { _pickTarget = picking ? null : (at, sea) => Aim(p, at, sea); BuildPlanner(); }, "", "target", picking));
                if (p.Kind == "air") WingList(card, p);
                Conds(card, p, "op.start", T("op.start_tip"), p.Start, "supply"); Conds(card, p, "op.abort", T("op.end_tip"), p.Abort, "losses"); Conds(card, p, "op.retreat", T("op.retreat_tip"), p.Retreat, "cohesion");
                foreach (var k in p.Start) if (W.Ops.Test(o, p, k) is { ok: false } r) card.AddChild(Ui.L("✕ " + CondText(p, k) + " (" + T("op.now", r.now) + ")", 12, Ui.Bad, true));
                foreach (var k in p.Abort.Concat(p.Retreat)) if (k.Hours == 0 && W.Ops.Test(o, p, k).ok) card.AddChild(Ui.L("✕ " + T("op.ends_now", CondText(p, k)), 12, Ui.Bad, true));
                if (p.Kind == "landing" && p.Targets.Length > 0 && W.Map.Coastal(p.Targets[0])) { var why = W.Navy.CheckTransport(C, W.Ops.Units(o, p), -1, p.Targets[0], out _, out int hrs); foreach (var m in why) card.AddChild(Ui.L("✕ " + Tx.T(m), 12, Ui.Bad, true)); if (why.Count == 0) card.AddChild(Ui.L(T("op.sail_time", hrs), 12, Ui.Good, true)); }
            }
            v.AddChild(Ui.Card(card, open ? Ui.Plate : Ui.Deep, 7));
        }
        v.AddChild(Ui.B(T("op.add_phase"), () => { o.Phases.Add(new Phase { Kind = o.Phases.Count == 0 ? "gather" : "attack", Units = o.Phases.FindLast(x => x.Kind != "air") is { } troops ? [.. troops.Units] : [], Start = o.Phases.Count > 0 ? [new() { Op = "previous" }] : [] }); _planPhase = o.Phases.Count - 1; BuildPlanner(); }, "", "plus", false, o.Phases.Count < 8)); var err = W.Ops.Validate(o); v.AddChild(Ui.L(err == "" ? T("op.valid") : T(err), 13, err == "" ? Ui.Good : Ui.Bad, true));
        void Save(bool approve) { o.State = OpState.Draft; o.Log.Clear(); var r = Do("operation", ("action", "save"), ("id", o.Id), ("data", JsonSerializer.Serialize(o, Fields))); if (!r.Ok) return; int id = o.Id >= 0 ? o.Id : W.S.Operations.LastOrDefault(x => x.Country == Me)?.Id ?? -1; if (approve) Do("operation", ("action", "approve"), ("id", id)); ClosePlanner(); if (id >= 0) Select(new("op", id)); }
        var scroll = Ui.Scroll(v); scroll.Name = "pscroll"; var win = new Win(T("op.planner"), ClosePlanner); win.Lead(Ui.Icon("target", 20)); win.Tool(Ui.Help(T("op.planner_note"))); _planBox.AddChild(win); Ui.Fill(win.Body, nm, scroll, Ui.H(Ui.B(T("op.save"), () => Save(false), "", "save"), Ui.B(T("op.save_approve"), () => Save(true), "", "check", true, err == ""))); if (sc > 0) Callable.From(() => { if (IsInstanceValid(scroll)) scroll.ScrollVertical = (int)sc; }).CallDeferred();
    }
    /// <summary>A target that was clicked on the map: a sector for troops, a region or a sea for wings. One phase flies either over land or over the sea.</summary>
    void Aim(Phase p, int sector, int sea)
    {
        bool air = p.Kind == "air"; if (sector < 0 && !air) { App.I.Toast(T("op.land_target"), true); return; } var place = sector < 0 ? PlaceKind.Sea : air ? PlaceKind.Region : PlaceKind.Sector; int id = sector < 0 ? sea : air ? W.Map.SectorRegion[sector] : sector;
        if (OperationSystem.PlaceOf(p) != place) p.Targets = []; p.Place = place; if (!p.Targets.Contains(id)) p.Targets = [.. p.Targets, id]; BuildPlanner(); M.QueueRedraw();
    }
    /// <summary>Name of a target; wings over a region fly over its whole air zone, so that is named too.</summary>
    static string PlaceText(Phase p, int t) => OperationSystem.PlaceOf(p) switch { PlaceKind.Region => p.Kind == "air" ? T("op.place_air", Tx.Region(t), Tx.Sky(t)) : Tx.Region(t), PlaceKind.Sea => Tx.Sea(t), _ => Tx.Sector(t) };
    /// <summary>All wings of the state with the mission they would fly, or with the reason why they cannot.</summary>
    void WingList(VBoxContainer card, Phase p)
    {
        bool aimed = p.Targets.Length > 0; var all = W.S.Wings.Where(a => a.Country == Me).Select(a => (a, s: W.Ops.Sortie(p, a))).ToList(); var can = all.Where(x => x.s.why == "").Select(x => x.a.Id).ToArray();
        card.AddChild(Ui.H(Ui.L(T("op.wings", p.Units.Count(W.WingById.ContainsKey)), 13, Ui.Accent, true, true), Ui.B(T("op.take_wings", can.Length), () => { p.Units = can; BuildPlanner(); }, T("op.take_wings_tip"), "", false, can.Length > 0), p.Units.Length > 0 ? Ui.IconButton("close", T("op.no_wings_tip"), () => { p.Units = []; BuildPlanner(); }, 12) : null)); if (all.Count == 0) { card.AddChild(Note(T("op.wings_none"))); return; } if (!aimed) card.AddChild(Note(T("op.wings_aim")));
        var list = Gap_(Ui.V(), 2); foreach (var (a, x) in all.OrderBy(x => x.s.why != "").ThenBy(x => x.a.Type).ThenBy(x => x.a.Id)) { int id = a.Id; bool on = p.Units.Contains(id), bad = aimed && x.why != ""; var row = Gap_(Ui.H(Ui.Icon(on ? "check" : "plus", 12, on ? Ui.Good : Ui.Soft), Pic(WingPic(a, 20), 48, 22), Gap_(Ui.V(Cut(Tx.Stored(a.Name), 12, on ? Ui.Gold : null, true), Cut(bad ? T(x.why) : T("airm." + x.mission), 11, bad ? Ui.Bad : Ui.Soft)), 0).Expand(), RightL(a.Planes.ToString(), 12, Ui.Gold)), 5); list.AddChild(Ui.CardButton(row, () => { p.Units = on ? [.. p.Units.Where(i => i != id)] : [.. p.Units, id]; BuildPlanner(); }, $"{Tx.Stored(a.Name)}\n{T("air.base")}: {Tx.Region(a.Base)}\n{T("air.mission")}: {T("airm." + x.mission)}" + (bad ? "\n✕ " + T(x.why) : ""), on, null, 3)); }
        var scroll = Ui.Scroll(list); scroll.CustomMinimumSize = new(0, Math.Min(190, all.Count * 38)); scroll.SizeFlagsVertical = SizeFlags.ShrinkBegin; card.AddChild(scroll);
    }
    /// <summary>List of conditions: what is measured, how it is compared, with what and for how many hours it has to last.</summary>
    void Conds(VBoxContainer card, Phase p, string title, string tip, List<Condition> l, string def)
    {
        bool start = l == p.Start; card.AddChild(Ui.H(Ui.L(T(title), 13, Ui.Accent, true, true).Tip(tip), Ui.IconButton("plus", T("op.add_condition"), () => { l.Add(Usual_(p.Kind == "air" && !start ? "days" : p.Kind == "air" ? "hold_days" : def, start)); BuildPlanner(); }, 12)));
        foreach (var k in l)
        {
            var kk = k; var ops = OperationSystem.ConditionOps.Where(x => x == kk.Op || start || !OperationSystem.StartOnly(x) && x != "hold_days").ToList(); bool flag = OperationSystem.YesNo(k.Op), plain = OperationSystem.Plain(k.Op);
            var box = Gap_(Ui.V(Ui.H(Ui.Choice(ops.Select(x => T("condn." + x)), ops.IndexOf(k.Op), x => { var n = Usual_(ops[x], start); kk.Op = n.Op; kk.Value = n.Value; kk.Cmp = n.Cmp; kk.Hours = n.Hours; kk.Arg = kk.Op == "after" ? W.Now.AddDays(7).ToString("yyyy-MM-dd") : ""; BuildPlanner(); }).Expand(), Ui.IconButton("close", T("ui.remove"), () => { l.Remove(kk); BuildPlanner(); }, 11))), 2); var row = Ui.H();
            if (k.Op == "after") { var e = new LineEdit { Text = k.Arg, CustomMinimumSize = new(104, 0) }; e.TextChanged += x => kk.Arg = x; row.AddChild(e.Expand()); }
            if (!plain) { string[] cmp = flag ? ["=", "!="] : OperationSystem.Comparisons; row.AddChild(Ui.Choice(cmp.Select(x => T(flag && x == "=" ? "opc.yes" : OperationSystem.Word(x))), Array.IndexOf(cmp, OperationSystem.Compare(p, k)), x => { kk.Cmp = cmp[x]; BuildPlanner(); }).Expand()); }
            if (!flag && k.Op is not ("always" or "after")) row.AddChild(Number_(k.Op == "air_cover" ? -100 : 0, k.Op is "days" or "hold_days" ? 365 : 100, k.Value, x => kk.Value = x, ""));
            if (!plain && k.Op is not ("days" or "previous")) row.AddChild(Number_(0, 240, k.Hours, x => kk.Hours = x, T("op.hours_tip"), " h")); if (row.GetChildCount() > 0) box.AddChild(row); else row.QueueFree(); card.AddChild(box);
        }
    }
    static SpinBox Number_(int min, int max, int value, Action<int> act, string tip, string unit = "") { var s = new SpinBox { MinValue = min, MaxValue = max, Value = value, Suffix = unit, CustomMinimumSize = new(84, 0) }; s.ValueChanged += x => act((int)x); return tip == "" ? s : s.Tip(tip); }
    /// <summary>A new condition with sensible numbers: a start waits for troops in good shape, an end comes when they are in a bad one.</summary>
    static Condition Usual_(string op, bool start) => new()
    {
        Op = op, Cmp = OperationSystem.Plain(op) ? "" : OperationSystem.Usual(op, start), Hours = !start && op is "supply" or "weather" or "air_cover" or "sea_control" && !start ? 6 : 0,
        Value = op switch { "cohesion" => start ? 70 : 30, "supply" => start ? 70 : 50, "state" => start ? 70 : 40, "days" => start ? 3 : 30, "weather" => start ? 50 : 25, "enemy_max" => start ? 1 : 4, "air_cover" => start ? 5 : -20, "sea_control" => start ? 60 : 30, "losses" => 25, "stock_fuel" or "stock_munitions" => start ? 3 : 1, "hold_days" => 5, _ => 0 },
    };
}

/// <summary>Scene above a decision, rendered from the game's own 3D models. The same scene is sometimes seen from the other side.</summary>
public partial class EventPicture : Control
{
    public string Kind = "", Seed = "";
    public EventPicture() { ClipContents = true; TextureFilter = TextureFilterEnum.LinearWithMipmaps; }
    static string Scene(string kind) => kind switch { "war" or "battle" or "army" => "war", "sea" or "ship" or "navy" => "ship", "map" or "border" => "map", "flood" or "disaster" => "flood", "economy" or "factory" or "strike" => "factory", "plane" or "crowd" or "farm" or "hospital" or "school" or "radio" or "road" or "fort" or "treaty" or "trade" => kind, _ => "parliament" };
    public override void _Draw()
    {
        var n = Scene(Kind); var t = Renders.Full($"events/{n}.webp"); bool turned = StableHash.Of(Seed) % 2 == 1 && n is not ("treaty" or "radio"); DrawCover(this, t, new(Vector2.Zero, Size), 0.62f, turned);
        for (int i = 0; i < 10; i++) { float a = 0.05f * (1 - i / 10f), e = i * 2.5f; DrawRect(new(e, e, Size.X - 2 * e, Size.Y - 2 * e), new Color(0, 0, 0, a * 3), false, 2.5f); }
    }
    /// <summary>Fills the whole area with the picture and cuts off what does not fit; focus says which part of the height stays.</summary>
    public static void DrawCover(CanvasItem on, Texture2D t, Rect2 to, float focus = 0.5f, bool turned = false, Color? tint = null)
    {
        var s = t.GetSize(); float k = Math.Max(to.Size.X / s.X, to.Size.Y / s.Y); var part = to.Size / k; var from = new Rect2((s.X - part.X) / 2, (s.Y - part.Y) * focus, part); if (turned) from = new(from.Position.X + part.X, from.Position.Y, -part.X, part.Y); on.DrawTextureRectRegion(t, to, from, tint ?? Colors.White);
    }
}
