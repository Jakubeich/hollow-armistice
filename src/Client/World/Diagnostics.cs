using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Development overview (F3). A normal game shows only the player's own state; foreign data needs the start switch --dev.</summary>
public static class Diagnostics
{
    const int Most = 400;
    public static bool Dev => OS.GetCmdlineUserArgs().Contains("--dev") && App.I.Net == null;
    /// <summary>Pauses the campaign as soon as a daily check finds broken books.</summary>
    public static bool StopOnFault;
    static string _page = "overview", _filter = "";
    static readonly string[] Pages = ["overview", "shipments", "reservations", "stock", "ai", "orders", "routes", "history", "errors"];

    public static bool Verify(WorldSim w, out string error) { error = w.BalanceError() ?? w.PeopleError() ?? ""; return error == ""; }

    public static void Open(WorldScreen s)
    {
        var table = new Tree { HideRoot = true, SelectMode = Tree.SelectModeEnum.Row, SizeFlagsVertical = Control.SizeFlags.ExpandFill, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Name = "DiagTable" }; var count = Ui.L("", 13, Ui.Soft); List<string[]> rows = [];
        void Fill()
        {
            rows = Rows(s.W, s.Me, _page); var shown = _filter == "" ? rows : [rows[0], .. rows.Skip(1).Where(r => r.Any(x => x.Contains(_filter, StringComparison.OrdinalIgnoreCase)))];
            table.Clear(); table.Columns = rows[0].Length; table.ColumnTitlesVisible = true; for (int i = 0; i < rows[0].Length; i++) { table.SetColumnTitle(i, rows[0][i]); table.SetColumnTitleAlignment(i, HorizontalAlignment.Left); table.SetColumnExpandRatio(i, i == rows[0].Length - 1 ? 3 : 1); }
            var root = table.CreateItem(); foreach (var r in shown.Skip(1).Take(Most)) { var it = table.CreateItem(root); for (int i = 0; i < r.Length; i++) { it.SetText(i, r[i]); it.SetTooltipText(i, r[i]); } } count.Text = App.T("diag.rows", Math.Min(Most, shown.Count - 1), shown.Count - 1);
        }
        var search = new LineEdit { PlaceholderText = App.T("key.search"), Text = _filter, CustomMinimumSize = new(180, 0) }; search.TextChanged += t => { _filter = t; Fill(); };
        var tools = Ui.H(Ui.Choice(Pages.Select(p => App.T("diag.p_" + p)), Array.IndexOf(Pages, _page), i => { _page = Pages[i]; Fill(); }), search, Ui.B(App.T("diag.refresh"), Fill), Ui.B(App.T("diag.check"), () => { bool ok = Verify(s.W, out string e); App.I.Toast(ok ? App.T("diag.balance_ok") : e, !ok); }), Ui.B(App.T("diag.csv"), () => App.I.Toast(App.T("diag.saved", Export(_page, rows)))), Ui.Check(App.T("diag.stop"), StopOnFault, v => StopOnFault = v));
        App.I.Dialog(App.T("key.diagnostics"), Ui.V(tools, Ui.L(App.T(Dev ? "diag.dev" : "diag.own"), 13, Ui.Soft, true), table, count), new(1040, 600)); Fill();
    }
    public static string Export(string page, List<string[]> rows)
    {
        string dir = Path.Combine(Settings.Dir, "export"); Directory.CreateDirectory(dir); string file = Path.Combine(dir, $"{page}-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        File.WriteAllText(file, string.Join("\r\n", rows.Select(r => string.Join(";", r.Select(x => x.IndexOfAny([';', '"', '\n']) >= 0 ? "\"" + x.Replace("\"", "\"\"") + "\"" : x)))), new System.Text.UTF8Encoding(true)); return file;
    }
    public static List<string[]> Rows(WorldSim w, int me, string page)
    {
        bool See(int c) => Dev || c == me; string H(params string[] k) => string.Join("|", k); string[] Head(string keys) => keys.Split('|').Select(k => App.T("diag.c_" + k)).ToArray(); var l = new List<string[]>(); var s = w.S; string At(int n) => n < 0 ? "–" : n < w.R ? Tx.Region(n) : Tx.Sea(n - w.R);
        switch (page)
        {
            case "shipments":
                l.Add(Head(H("id", "state", "good", "amount", "purpose", "from", "to", "now", "status"))); foreach (var x in s.Shipments) if (See(x.Country)) l.Add([x.Id + "", Tx.Name(x.Country), Tx.Good(x.Good), Tx.Milli(x.Amount), App.T("cat." + x.Cat), At(x.From), At(x.To), At(x.Path.Length == 0 ? -1 : x.Path[Math.Min(x.Step, x.Path.Length - 1)]), App.T("diag.s_" + x.State) + (x.Why == "" ? "" : ": " + App.T(x.Why))]); break;
            case "reservations":
                l.Add(Head(H("state", "purpose", "good", "amount", "to", "status")));
                Good[] parts = [Good.Materials, Good.Steel, Good.Components]; foreach (var p in s.Projects) if (See(p.Country)) for (int k = 0; k < 3; k++) if (p.Total[k] > 0) l.Add([Tx.Name(p.Country), Tx.Bld(p.Building), Tx.Good(parts[k]), $"{Tx.Milli(p.Paid[k])} / {Tx.Milli(p.Total[k])}", Tx.Region(p.Region), p.Blocked == "" ? "" : App.T(p.Blocked)]);
                foreach (var t in s.Treaties) if (t.Active && t.Daily > 0 && (See(t.A) || See(t.B))) l.Add([Tx.Name(t.A), App.T("diag.trade"), Tx.Good(t.Good), App.T("dip.daily", Tx.Milli(t.Daily)), Tx.Name(t.B), $"{Tx.Milli(t.Delivered)} / {Tx.Milli(t.Due)}"]); break;
            case "stock":
                l.Add(Head(H("state", "good", "stock", "produced", "consumed", "lost", "need"))); foreach (var c in s.Countries) if (c.Alive && See(c.Id)) for (int g = 0; g < WorldRules.G; g++) { long q = w.National(c.Id, (Good)g); if (q != 0 || c.Produced[g] != 0 || c.Consumed[g] != 0 || c.Need[g] != 0) l.Add([Tx.Name(c.Id), Tx.Good((Good)g), Tx.Milli(q), Tx.Milli(c.Produced[g]), Tx.Milli(c.Consumed[g]), Tx.Milli(c.Lost[g]), Tx.Milli(c.Need[g])]); } break;
            case "ai":
                l.Add(Head(H("time", "state", "goal", "reason"))); foreach (var c in s.Countries) { if (!c.Alive || !See(c.Id)) continue; if (Dev || c.HumanControlled) l.Add([Tx.DateH(c.Plan.Since), Tx.Name(c.Id), App.T("ai.g_" + c.Plan.Goal) + $" ({c.Plan.Score})", c.Plan.Reason]); foreach (var e in c.Plan.Log.AsEnumerable().Reverse().Take(Dev ? 12 : 200)) l.Add([Tx.DateH(e.Hour), Tx.Name(c.Id), "", Tx.T(e.Text)]); } break;
            case "orders":
                l.Add(Head(H("time", "player", "state", "order", "data"))); foreach (var c in s.History.AsEnumerable().Reverse()) if (Dev || c.Country == s.Countries[me].Tag) l.Add([Tx.DateH(c.ExecuteAtHour), c.Player, Tx.Name(c.Country), c.Type, string.Join(" ", c.Payload.Select(p => p.Key + "=" + p.Value))]); break;
            case "routes":
                l.Add(Head(H("state", "to", "good", "purpose", "amount", "status"))); foreach (var (c, list) in s.Shortages) if (See(c)) foreach (var x in list) l.Add([Tx.Name(c), Tx.Region(x.Region), Tx.Good(x.Good), App.T("cat." + x.Cat), Tx.Milli(x.Missing), App.T(x.Why)]); break;
            case "history":
                l.Add(Head(H("time", "state", "value", "change", "reason"))); foreach (var c in s.Countries) if (c.Alive && See(c.Id)) for (int k = 0; k < c.Ind.Length; k++) foreach (var x in c.Ind[k].Log.AsEnumerable().Reverse().Take(Dev ? 3 : 40)) l.Add([Tx.DateH(x.Hour), Tx.Name(c.Id), App.T("ind." + (Ind)k), (x.Delta > 0 ? "+" : "") + x.Delta, Tx.T(x.Cause)]); break;
            case "errors":
                l.Add(Head(H("reason"))); foreach (var f in s.Faults) l.Add([f]); foreach (var k in App.I.Loc.Missing.Order()) l.Add([App.T("diag.no_text", k)]); if (l.Count == 1) l.Add([App.T("diag.balance_ok")]); break;
            default:
                l.Add(Head(H("value", "data"))); l.Add(["FPS", Engine.GetFramesPerSecond() + ""]); l.Add([App.T("diag.memory"), GC.GetTotalMemory(false) / 1048576 + " MB"]); l.Add([App.T("diag.balance"), Verify(w, out string bad) ? App.T("diag.balance_ok") : bad]); if (Dev) { l.Add(["RNG", s.Settings.Seed + ""]); l.Add(["Hash", Simulation.Core.Json.Hash(s)]); l.Add([App.T("diag.state"), App.T("diag.counts", s.Divisions.Count, s.Shipments.Count, s.Treaties.Count, s.Battles.Count, s.History.Count)]); } l.Add([App.T("diag.content"), w.Content.Fingerprint]);
                foreach (var k in w.Perf.Ticks.Keys.OrderByDescending(w.Perf.Ms)) l.Add([k, $"{w.Perf.Ms(k):0} ms"]); break;
        }
        return l;
    }
}
