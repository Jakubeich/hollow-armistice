using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>The closing sheet of a campaign: score, development, wars, commitments, decisions and the timeline. The game may go on afterwards.</summary>
public partial class WorldScreen
{
    static readonly string[] FinalePages = ["result", "curves", "wars", "promises", "choices", "timeline"];
    bool _finaleSeen;
    /// <summary>Opens the sheet once, on the day of evaluation; a campaign loaded later opens it from the records.</summary>
    bool ShowFinale()
    {
        if (_finaleSeen || W.S.Outcome == "") return false; _finaleSeen = true; if (W.S.Globals.TryGetValue("end", out long end) && W.Hour > end + 24 * 20) return false; Pause(); App.I.Audio?.Play("event"); Finale("result"); return true;
    }
    public void Finale(string page)
    {
        var tabs = Ui.H(); foreach (var p in FinalePages) { var tb = Ui.B(T("fin." + p), () => { App.I.CloseTopDialog(); Finale(p); }); if (p == page) tb.Metal("copper", 10, 6); tabs.AddChild(tb); }
        Control body = page switch { "curves" => FinaleCurves(), "wars" => FinaleWars(), "promises" => FinalePromises(), "choices" => FinaleChoices(), "timeline" => FinaleTimeline(), _ => FinaleResult() };
        App.I.Dialog(T("fin.title", Tx.Name(Me)), Ui.V(tabs, Ui.Scroll(body)), new(1060, 700), (T("fin.map"), () => { CloseBook(); SetMode("history"); }, false), (T("menu.to_main"), () => Leave(), false), (T("fin.continue"), null, true));
    }
    int[] FinalScore(string tag) => W.S.Final.TryGetValue(tag, out var f) ? [.. f.Split('|').Select(int.Parse)] : [0, 0, 0, 0, 0];

    /// <summary>States that existed on the day of evaluation; those never founded or annexed are left out.</summary>
    List<string> Living => [.. W.S.Final.Keys.Where(t => W.Tag(t) is { Alive: true })];
    Control FinaleResult()
    {
        var q = FinalScore(C.Tag); bool free = C.Alive && !C.Exile && C.Overlord < 0; bool won = q[0] >= 70 && free; var rank = Living.Count(f => FinalScore(f)[0] > q[0]) + 1;
        var v = Ui.V(Ui.H(Ui.Img(Tx.Flag(Me), 84), Ui.V(Ui.L(T(won ? "fin.success" : q[0] >= 45 ? "fin.partial" : "fin.failure"), 24, won ? Ui.Good : q[0] >= 45 ? Ui.Gold : Ui.Bad, true, false, true), Note(T("fin.rank", q[0], rank, Living.Count))).Expand()));
        if (!free) v.AddChild(Ui.L(T("fin.not_free"), 14, Ui.Bad, true));
        v.AddChild(Ui.H(Num(T("sc.goals"), q[1] + " %", "35 %"), Num(T("sc.services"), q[2] + " %", "25 %"), Num(T("sc.reliability"), q[3] + " %", "20 %"), Num(T("sc.admin"), q[4] + " %", "20 %"), Num(T("sc.total"), q[0] + " / 100", T("sc.formula"), won ? Ui.Good : Ui.Red)));
        v.AddChild(Ui.H2(T("sc.goals"))); foreach (var g in C.Goals.OrderBy(g => g.Aside)) v.AddChild(Ui.H(Ui.Icon(g.Done ? "check" : "close", 18, g.Done ? Ui.Good : Ui.Bad), Ui.L(T("goal." + g.Id) + (g.Aside ? " (" + T("gl.secondary") + ")" : ""), 14, g.Aside ? Ui.Soft : null, true).Expand(), Ui.L(Tx.Pm(g.Progress), 14, null, false, true)));
        if (C.Stats.Count > 1)
        {
            var a = C.Stats[0]; var b = C.Stats[^1]; v.AddChild(Ui.H2(T("fin.then_now"))); void Then(string k, string x, string y) => v.AddChild(Ui.Row(T(k), x + "  →  " + y));
            Then("stat.Regions", a.Regions.ToString(), b.Regions.ToString()); Then("stat.Population", Tx.People(a.Population), Tx.People(b.Population)); Then("stat.Industry", a.Industry.ToString(), b.Industry.ToString()); Then("stat.Trust", Tx.Pm(a.Trust), Tx.Pm(b.Trust)); Then("stat.Debt", Tx.Milli(a.Debt), Tx.Milli(b.Debt));
        }
        v.AddChild(Ui.Row(T("fin.dead_soldiers"), Tx.N(C.Dead))); v.AddChild(Ui.Row(T("fin.dead_civilians"), Tx.N(C.CivilDead))); return v;
    }
    Control FinaleCurves()
    {
        var v = Ui.V(); var st = C.Stats; if (st.Count < 2) return Ui.V(Note(T("sa.wait"))); var x = st.Select((s, i) => s.Month % 12 == 0 ? (s.Month / 12).ToString() : "").ToArray();
        void Line(string title, params (string key, Color c, Func<MonthStat, double> f)[] l) { var leg = Ui.H(); foreach (var (k, c, _) in l) { leg.AddChild(new ColorRect { Color = c, CustomMinimumSize = new(16, 12), SizeFlagsVertical = SizeFlags.ShrinkCenter }); leg.AddChild(Ui.L(T(k) + "   ", 13)); } v.AddChild(Ui.H2(T(title))); v.AddChild(leg); v.AddChild(new LineChart { CustomMinimumSize = new(300, 190), X = x, Series = [.. l.Select(q => (T(q.key), q.c, st.Select(q.f).ToArray()))] }.Expand()); }
        Line("fin.economy", ("stat.Industry", Ui.Accent, s => s.Industry), ("stat.Steel", Ui.Red, s => s.Steel / 1000.0)); Line("fin.budget", ("stat.Treasury", Ui.Accent, s => s.Treasury / 1000.0), ("stat.Debt", Ui.Bad, s => s.Debt / 1000.0)); Line("fin.politics", ("stat.Trust", Ui.Accent, s => s.Trust / 10.0), ("stat.Stability", Ui.Gold, s => s.Stability / 10.0)); Line("fin.people", ("stat.Population", Ui.Accent, s => s.Population)); Line("fin.army", ("stat.Divisions", Ui.Red, s => s.Divisions), ("stat.Regions", Ui.Accent, s => s.Regions)); return v;
    }
    Control FinaleWars()
    {
        var v = Ui.V(Ui.H2(T("fin.conflicts"))); foreach (var w in W.S.Wars.OrderBy(w => w.Start))
        {
            bool ours = w.A.Members.Concat(w.A.Out).Concat(w.D.Members).Concat(w.D.Out).Contains((short)Me); long dead = w.Losses.Values.Sum(); string Side(WarSide s) => string.Join(", ", s.Members.Concat(s.Out).Distinct().Take(6).Select(m => Tx.Name(m)));
            v.AddChild(Ui.Card(Ui.V(Ui.H(Ui.L(Tx.Stored(w.Name), 15, ours ? Ui.Accent : null, true, true).Expand(), Note($"{Tx.Date(w.Start)} – {(w.End >= 0 ? Tx.Date(w.End) : T("war.going"))}").Min(190).NoExpand()), Note($"{Side(w.A)}  ×  {Side(w.D)}"), Note(T("fin.war_losses", Tx.N(dead), Tx.N(w.Losses.GetValueOrDefault(C.Tag))))), Ui.Plate, 6));
        }
        v.AddChild(Ui.H2(T("fin.battles"))); var top = W.S.Reports.Where(b => b.Attacker == Me || b.Defender == Me).OrderByDescending(b => b.AttLoss + b.DefLoss).Take(8).ToList(); if (top.Count == 0) { v.AddChild(Note(T("fin.no_battles"))); top = [.. W.S.Reports.OrderByDescending(b => b.AttLoss + b.DefLoss).Take(8)]; }
        foreach (var b in top) v.AddChild(Ui.L($"{Tx.Date(b.Start)}  {Tx.Sector(b.Sector)}: {Tx.Name(b.Attacker)} × {Tx.Name(b.Defender)}, {T("fin.battle_losses", Tx.N(b.AttLoss), Tx.N(b.DefLoss))}", 13, null, true)); return v;
    }
    Control FinalePromises()
    {
        var l = W.S.Promises.Where(p => p.Country == Me).ToList(); int N(PromiseState s) => l.Count(p => p.State == s); var v = Ui.V(Ui.H(Num(T("prst.Fulfilled"), N(PromiseState.Fulfilled).ToString(), "", Ui.Good), Num(T("prst.Broken"), N(PromiseState.Broken).ToString(), "", Ui.Bad), Num(T("prst.Declined"), N(PromiseState.Declined).ToString()), Num(T("prst.Agreed"), N(PromiseState.Agreed).ToString())), Note(T("pr.note")));
        foreach (var p in l.Where(p => p.State is PromiseState.Fulfilled or PromiseState.Broken).OrderBy(p => p.Deadline)) v.AddChild(Ui.H(Ui.Icon(p.State == PromiseState.Fulfilled ? "check" : "close", 16, p.State == PromiseState.Fulfilled ? Ui.Good : Ui.Bad), Ui.L(PromiseText(p), 13, null, true).Expand(), Note(Tx.Date(p.Deadline)).NoExpand())); return v;
    }
    Control FinaleChoices()
    {
        var l = W.S.Log.Where(x => x.Kind == "choice" && x.Country == Me).ToList(); var v = Ui.V(Note(T("fin.choices_note", l.Count))); foreach (var x in l) v.AddChild(Ui.L(Tx.Date(x.Hour) + "  " + Tx.T(x.Text), 13, x.Level >= 3 ? Ui.Accent : null, true)); return v;
    }
    Control FinaleTimeline()
    {
        var v = Ui.V(Note(T("fin.timeline_note"))); int year = 0; foreach (var x in W.S.Log.Where(x => x.Level >= 4).OrderBy(x => x.Hour)) { int y = W.S.Clock.At(x.Hour).Year; if (y != year) { year = y; v.AddChild(Ui.H2(y.ToString())); } v.AddChild(Ui.L(Tx.Date(x.Hour) + "  " + Tx.T(x.Text), 13, x.Country == Me || x.Other == Me ? Ui.Accent : null, true)); } return v;
    }
}
