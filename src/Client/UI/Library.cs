using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using HollowArmistice.Client.Scenarios;
using HollowArmistice.Client.Training;
using HollowArmistice.Client.UI;
using HollowArmistice.Content;
using HollowArmistice.Session;
using HollowArmistice.Simulation.Training;

namespace HollowArmistice.Client;

/// <summary>Starts and reloads the short scenarios, both the built-in ones and their custom variants.</summary>
public static class ShortGames
{
    public static string OwnDir => Path.Combine(Settings.Dir, "scenarios");
    public static string NameOf(CustomScenario s) => App.En && s.NameEn != "" ? s.NameEn : s.Name;
    public static string About(CustomScenario s) => App.En && s.DescriptionEn != "" ? s.DescriptionEn : s.Description;
    static DataFiles DataFor(CustomScenario? c, string kind) => c == null ? App.I.Data : App.I.Data.With(ScenarioList.FileOf(kind), c.Patch, c.Id);
    /// <summary>A saved custom game carries its patch, so it also loads after the scenario was edited or deleted.</summary>
    public static CustomScenario? Of(SaveHeader h) => h.Custom == "" ? null : System.Text.Json.JsonSerializer.Deserialize<CustomScenario>(h.Custom, Simulation.Core.Json.Content);
    public static void Start(string kind, CustomScenario? c = null, bool phaseTwo = false, bool tutorial = false)
    {
        try
        {
            var d = DataFor(c, kind); GameScreen g = kind switch { "islands" => new IslandsScreen(new(ScenarioLoader.Islands(d))), "congress" => new CongressScreen(new(ScenarioLoader.Congress(d))), _ => new TrainingScreen(new TrainingSim(TrainingLoader.Load(d), phaseTwo), tutorial) };
            g.Custom = c; App.I.Show(g);
        }
        catch (ContentException e) { App.I.Toast(e.Message, true); }
    }
    public static Control Open(string kind, string slot, bool backup)
    {
        var s = App.I.Saves; GameScreen g; CustomScenario? c;
        if (kind == "islands") { var (h, st) = s.Load<Simulation.Islands.IslandsState>(slot, backup); g = new IslandsScreen(new(ScenarioLoader.Islands(DataFor(c = Of(h), kind)), st)); }
        else if (kind == "congress") { var (h, st) = s.Load<Simulation.Congress.CongressState>(slot, backup); g = new CongressScreen(new(ScenarioLoader.Congress(DataFor(c = Of(h), kind)), st)); }
        else { var (h, st) = s.Load<TrainingState>(slot, backup); g = new TrainingScreen(new TrainingSim(TrainingLoader.Load(DataFor(c = Of(h), "lhota")), st), false); }
        g.Custom = c; return g;
    }
}

/// <summary>Editor of custom short scenarios: every slider writes one value of a merge patch over the built-in definition.</summary>
public static class CustomScenarios
{
    /// <summary>Paths separated by "+" get the same value; "@x" is the list item with id x, "[2..]" the rest of a list from index 2.</summary>
    public static readonly Dictionary<string, (string key, string path, int min, int max, int step)[]> Values = new()
    {
        ["lhota"] = [("stock", "nodes/@brod/stock", 20, 120, 5), ("flood", "connections/@bridge/capacity_by_day/[2..]", 0, 10, 1), ("detour_cap", "connections/@detour_a/capacity+connections/@detour_b/capacity", 1, 8, 1), ("detour_cost", "construction/detour_cost", 1, 12, 1), ("work", "construction/daily_work", 1, 4, 1), ("town", "nodes/@hradek/daily_demand", 1, 6, 1), ("garrison", "nodes/@sedlo/daily_demand", 2, 8, 1), ("goal", "objectives/minimum_town_shipments", 4, 28, 1), ("trust", "initial_trust", 20, 90, 5)],
        ["islands"] = [("days", "duration_days", 7, 21, 1), ("goal", "goal_packages", 8, 80, 2), ("return", "goal_ships", 1, 5, 1), ("load", "ship_capacity", 2, 8, 1), ("quay", "port_daily", 4, 20, 1), ("escorts", "escorts", 0, 5, 1), ("base_stock", "base_stock", 1, 14, 1), ("storm_at", "storm/from_hour", 24, 240, 6), ("storm_len", "storm/hours", 0, 96, 4), ("raider", "raider/chance", 0, 1000, 20)],
        ["congress"] = [("days", "duration_days", 7, 30, 1), ("points", "points_per_day", 1, 5, 1), ("treasury", "treasury", 0, 150, 5), ("primori", "parties/@primori/threshold", 5, 50, 1), ("kordie", "parties/@kordie/threshold", 5, 55, 1), ("unie", "parties/@unie/threshold", 5, 50, 1), ("port_work", "port_work", 40, 160, 5), ("supplies", "supplies_goal", 200, 900, 20), ("brigades", "brigades", 4, 12, 1), ("area", "area_goal", 40, 95, 5)],
    };
    static int Read(JsonNode def, string path)
    {
        JsonNode? n = def; foreach (var s in path.Split('+')[0].Split('/')) n = s[0] == '@' ? ((JsonArray)n!).First(x => (string?)x!["id"] == s[1..]) : s[0] == '[' ? n![int.Parse(s[1..^3])] : n![s]; return (int)n!;
    }
    static void Write(JsonObject patch, JsonNode def, string paths, int v)
    {
        foreach (var path in paths.Split('+'))
        {
            var seg = path.Split('/'); JsonNode? d = def; var at = patch; for (int i = 0; i < seg.Length; i++)
            {
                string s = seg[i]; if (i + 1 < seg.Length && seg[i + 1][0] == '[') { var list = (JsonArray)d![s]!.DeepClone(); for (int k = int.Parse(seg[i + 1][1..^3]); k < list.Count; k++) list[k] = v; at[s] = list; break; }
                if (i == seg.Length - 1) { at[s] = v; break; }
                if (s[0] == '@') { d = ((JsonArray)d!).First(x => (string?)x!["id"] == s[1..]); at = Child(Child(at, "@id"), s[1..]); } else { d = d![s]; at = Child(at, s); }
            }
        }
    }
    static JsonObject Child(JsonObject o, string k) { if (o[k] is not JsonObject c) o[k] = c = []; return c; }

    public static void Open()
    {
        var list = Ui.V(); void Fill()
        {
            Ui.Clear(list); var bad = new List<string>(); foreach (var s in ScenarioList.All(App.I.Data, ShortGames.OwnDir, bad))
                list.AddChild(Ui.Card(Ui.H(Ui.Icon(s.Kind switch { "islands" => "ship", "congress" => "diplo", _ => "bridge" }, 30, Ui.Accent), Ui.V(Ui.H2(ShortGames.NameOf(s)), Ui.L(ShortGames.About(s), 13, null, true), Ui.L(App.T("scen." + (s.Kind == "lhota" ? "lhota5" : s.Kind)) + (s.Pack != "" ? "  ·  " + App.T("custom.from_mod", s.Pack) : s.Author != "" ? "  ·  " + s.Author : ""), 12, Ui.Soft, true)).Expand(),
                    s.Pack == "" ? Ui.IconButton("close", App.T("custom.delete"), () => App.I.Dialog(App.T("custom.delete"), Ui.L(App.T("custom.delete_ask", ShortGames.NameOf(s)), 15, null, true), new(420, 0), (App.T("ui.cancel"), null, false), (App.T("custom.delete"), () => { File.Delete(s.Path); Fill(); }, true)), 16) : null,
                    Ui.B(App.T("custom.edit"), () => { App.I.CloseTopDialog(); Edit(s.Kind, s); }), Ui.B(App.T("ui.play"), () => { App.I.CloseTopDialog(); ShortGames.Start(s.Kind, s); }, "", "play", true))));
            foreach (var b in bad) list.AddChild(Ui.L(b, 13, Ui.Bad, true)); if (list.GetChildCount() == 0) list.AddChild(Ui.L(App.T("custom.none"), 14, Ui.Soft, true));
        }
        Fill(); App.I.Dialog(App.T("menu.custom"), Ui.V(Ui.H(Ui.L(App.T("custom.new_from"), 14), Ui.B(App.T("scen.lhota5"), () => { App.I.CloseTopDialog(); Edit("lhota", null); }), Ui.B(App.T("scen.islands"), () => { App.I.CloseTopDialog(); Edit("islands", null); }), Ui.B(App.T("scen.congress"), () => { App.I.CloseTopDialog(); Edit("congress", null); })), Ui.Line(), Ui.Scroll(list)), new(820, 560), (App.T("ui.close"), null, false));
    }
    /// <summary>Opens the editor; a scenario of a package is saved as the player's own copy.</summary>
    public static void Edit(string kind, CustomScenario? old)
    {
        var baseDef = App.I.Data.Load<JsonNode>(ScenarioList.FileOf(kind)); var now = App.I.Data.With(ScenarioList.FileOf(kind), old?.Patch ?? [], old?.Id ?? "").Load<JsonNode>(ScenarioList.FileOf(kind)); var val = Values[kind].ToDictionary(x => x.key, x => Read(now, x.path));
        var name = new LineEdit { Text = old == null ? App.T("custom.default", App.T("scen." + (kind == "lhota" ? "lhota5" : kind))) : ShortGames.NameOf(old) }.Expand(); var about = new LineEdit { Text = old == null ? "" : ShortGames.About(old), PlaceholderText = App.T("custom.about") }.Expand(); var rows = Ui.V();
        foreach (var (key, path, min, max, step) in Values[kind])
        {
            int def = Read(baseDef, path); var num = Ui.L("", 14, null, false, true).Min(60); num.HorizontalAlignment = HorizontalAlignment.Right; void Show() { num.Text = val[key].ToString(); num.AddThemeColorOverride("font_color", val[key] == def ? Ui.Text : Ui.Accent); } Show();
            rows.AddChild(Ui.H(Ui.L(App.T($"custom.{kind}.{key}"), 14).Min(300), Ui.Slider(min, max, step, val[key], v => { val[key] = (int)v; Show(); }).Tip(App.T("custom.original", def)), num));
        }
        CustomScenario Make()
        {
            var patch = (JsonObject)(old?.Patch.DeepClone() ?? new JsonObject()); foreach (var (key, path, _, _, _) in Values[kind]) if (val[key] != Read(baseDef, path) || old != null) Write(patch, baseDef, path, val[key]);
            string id = old is { Pack: "" } ? old.Id : new string([.. App.Plain(name.Text.ToLowerInvariant()).Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-')]).Trim('-'); if (id == "") id = kind; if (old is not { Pack: "" }) { string b = id; for (int i = 2; File.Exists(Path.Combine(ShortGames.OwnDir, id + ".json")); i++) id = $"{b}-{i}"; }
            return new() { Id = id, Kind = kind, Name = name.Text.Trim(), Description = about.Text.Trim(), Author = App.I.Settings.PlayerName, Patch = patch };
        }
        void Try(bool play) { try { var s = Make(); if (s.Name == "") throw new ContentException("", "", App.T("custom.need_name")); ScenarioList.Save(App.I.Data, ShortGames.OwnDir, s); App.I.CloseTopDialog(); App.I.Toast(App.T("custom.saved")); if (play) ShortGames.Start(kind, s); else Open(); } catch (ContentException e) { App.I.Toast(e.Message, true); } }
        App.I.Dialog(App.T("custom.editor"), Ui.V(Ui.H(Ui.L(App.T("custom.name"), 14).Min(90), name), Ui.H(Ui.L(App.T("custom.note"), 14).Min(90), about), Ui.Line(), Ui.Scroll(rows), Ui.H(Ui.L(App.T("custom.changed"), 12, Ui.Soft, true).Expand(), Ui.B(App.T("custom.save"), () => Try(false)), Ui.B(App.T("custom.save_play"), () => Try(true), "", "play", true))), new(720, 560));
    }
}

/// <summary>Turns packages on and off and changes their order. A set is applied only after all its content really loaded.</summary>
public static class ModManager
{
    public static void Open()
    {
        var all = App.I.Mods(); var on = App.I.Settings.ActiveMods.Where(id => all.Any(m => m.Id == id)).ToList(); var list = Ui.V(); var state = Ui.L("", 13, Ui.Soft, true); Button apply = null!; int busy = 0;
        void Toggle(string id, bool v) { if (v) { if (!on.Contains(id)) on.Add(id); } else on.Remove(id); Fill(); }
        void Move(string id, int d) { int i = on.IndexOf(id), j = i + d; if (j < 0 || j >= on.Count) return; (on[i], on[j]) = (on[j], on[i]); Fill(); }
        void Fill()
        {
            Ui.Clear(list); if (all.Count == 0) list.AddChild(Ui.L(App.T("mods.none"), 14, Ui.Soft, true)); foreach (var m in all.OrderBy(m => on.Contains(m.Id) ? on.IndexOf(m.Id) : 1000).ThenBy(m => m.Id, StringComparer.Ordinal))
            {
                var f = m.Manifest; bool a = on.Contains(m.Id); string id = m.Id; list.AddChild(Ui.Card(Ui.H(Ui.Check("", a, v => Toggle(id, v)).Tip(App.T("mods.toggle")), Ui.V(Ui.H2((a ? $"{on.IndexOf(id) + 1}. " : "") + (App.En && f.NameEn != "" ? f.NameEn : f.Name)), Ui.L(App.En && f.DescriptionEn != "" ? f.DescriptionEn : f.Description, 13, null, true), Ui.L(App.T("mods.info", f.Version, f.Author, f.GameVersion) + (f.Dependencies.Length > 0 ? "  ·  " + App.T("mods.needs", string.Join(", ", f.Dependencies)) : ""), 12, Ui.Soft, true), m.Problem != "" ? Ui.L(m.Problem, 13, Ui.Bad, true) : null).Expand(), a ? Ui.V(Ui.IconButton("up", App.T("mods.earlier"), () => Move(id, -1), 16), Ui.IconButton("down", App.T("mods.later"), () => Move(id, 1), 16)) : null), a ? Ui.Lit : Ui.Plate));
            }
            bool same = on.SequenceEqual(App.I.Settings.ActiveMods); state.Text = App.T(same ? "mods.current" : "mods.changed"); state.AddThemeColorOverride("font_color", Ui.Soft); if (apply != null) apply.Disabled = same;
        }
        async void Apply()
        {
            var set = on.Select(id => all.First(m => m.Id == id)).ToList(); int my = ++busy; state.Text = App.T("mods.checking"); apply.Disabled = true; string root = App.I.Data.Root, err = await Task.Run(() => ModCatalog.Validate(root, set, App.Version));
            if (my != busy || !GodotObject.IsInstanceValid(state)) return; if (err != "") { state.Text = err; state.AddThemeColorOverride("font_color", Ui.Bad); App.I.Audio?.Play("deny"); return; }
            Use([.. on]); App.I.CloseTopDialog(); App.I.Show(new MainMenu()); App.I.Toast(App.T("mods.applied", on.Count));
        }
        apply = Ui.B(App.T("mods.apply"), Apply, "", "check", true); Fill(); App.I.Dialog(App.T("menu.mods"), Ui.V(Ui.L(App.T("mods.intro"), 13, Ui.Soft, true), Ui.Scroll(list), Ui.Line(), Ui.H(state.Expand(), Ui.B(App.T("mods.folder"), () => { Directory.CreateDirectory(App.UserMods); OS.ShellOpen(App.UserMods); }, App.UserMods), apply)), new(820, 580));
    }
    public static void Use(List<string> ids) { App.I.Settings.ActiveMods = ids; App.I.Settings.Save(); App.I.ReloadContent(); App.I.ApplySettings(); }
}

/// <summary>What really happened between 1937 and 1949, so that the player can compare a campaign with history.</summary>
public static class HistoryOverview
{
    public static void Open()
    {
        var v = Ui.V(Ui.L(App.T("hist.intro"), 14, null, true)); foreach (var y in Enumerable.Range(1937, 13)) { var keys = App.I.Loc.Table("cs").Keys.Where(k => k.StartsWith($"hist.{y}.")).Order(StringComparer.Ordinal).ToList(); if (keys.Count == 0) continue; v.AddChild(Ui.H2(y.ToString())); foreach (var k in keys) { var d = k.Split('.'); v.AddChild(Ui.H(Ui.L($"{int.Parse(d[3])}. {int.Parse(d[2])}.", 13, Ui.Accent, false, true).Min(58), Ui.L(App.T(k), 13, null, true).Expand())); } }
        App.I.Dialog(App.T("menu.history"), Ui.Scroll(v), new(800, 600), (App.T("ui.close"), null, true));
    }
}
