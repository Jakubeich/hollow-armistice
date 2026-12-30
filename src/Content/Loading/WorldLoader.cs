using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Events;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Content;

/// <summary>Loads map, rules, states, starts, events and goals, applies mods and refuses content with broken references.</summary>
public static class WorldLoader
{
    static readonly string[] Files = ["rules/goods.json", "rules/buildings.json", "rules/products.json", "rules/battalions.json", "rules/terrains.json", "rules/ships.json", "rules/modules.json", "rules/hulls.json", "rules/frames.json", "rules/parts.json", "rules/laws.json", "rules/techs.json", "rules/traits.json", "rules/balance.json", "world/countries.json", "world/names.json", "world/fleet.json", "world/economy.json", "world/events.json", "world/objectives.json"];
    public static readonly string[] ScenarioIds = ["1937", "1941"];

    public static WorldContent Load(DataFiles data)
    {
        T L<T>(string f) => data.Load<T>(f, Json.World);
        var c = new WorldContent
        {
            Map = Map(data), Countries = L<CountryDef[]>("world/countries.json"), Events = L<EventDef[]>("world/events.json"), Objectives = L<ObjectiveDef[]>("world/objectives.json"), Fleet = L<Dictionary<string, string[]>>("world/fleet.json"), Economy = L<EconomyDef>("world/economy.json"), Names = L<NamePool[]>("world/names.json").ToDictionary(n => n.Id),
            Rules = new WorldRules { Goods = L<GoodDef[]>("rules/goods.json"), Buildings = L<BuildingDef[]>("rules/buildings.json"), Products = L<ProductDef[]>("rules/products.json"), Battalions = L<BattalionDef[]>("rules/battalions.json"), Terrains = L<TerrainDef[]>("rules/terrains.json"), Ships = L<ShipDef[]>("rules/ships.json"), Modules = L<ModuleDef[]>("rules/modules.json"), Hulls = L<HullDef[]>("rules/hulls.json"), Frames = L<FrameDef[]>("rules/frames.json"), Parts = L<PartDef[]>("rules/parts.json"), Laws = L<LawDef[]>("rules/laws.json"), Techs = L<TechDef[]>("rules/techs.json"), Traits = L<TraitDef[]>("rules/traits.json"), Balance = L<Balance>("rules/balance.json") },
        };
        foreach (var d in c.Countries) if (!c.ByTag.TryAdd(d.Tag, d)) throw new ContentException("data/world/countries.json", d.Tag, "duplicitní stát / duplicate state");
        foreach (var e in c.Events) if (!c.EventById.TryAdd(e.Id, e)) throw new ContentException("data/world/events.json", e.Id, "duplicitní událost / duplicate event");
        CheckRules(c.Rules); c.Rules.Index();
        foreach (var id in ScenarioIds) { var s = L<ScenarioDef>($"world/{id}.json"); c.Scenarios[s.Id] = s; }
        if (data.Exists("world/extra_scenarios.json")) foreach (var s in L<ScenarioDef[]>("world/extra_scenarios.json")) c.Scenarios[s.Id] = Inherit(c, s);
        Check(c); c.Fingerprint = Fingerprint(data); return c;
    }

    /// <summary>A shorter scenario takes over the states and treaties of a campaign and changes only what it names.</summary>
    static ScenarioDef Inherit(WorldContent c, ScenarioDef s)
    {
        if (s.Base == "") return s; if (!c.Scenarios.TryGetValue(s.Base, out var b)) throw new ContentException("data/world/extra_scenarios.json", s.Id + "/base", "neznámý základ / unknown base"); if (s.Start == "") s.Start = b.Start; s.OwnerField = b.OwnerField; if (s.Countries.Length == 0) s.Countries = b.Countries; if (s.Treaties.Length == 0) s.Treaties = b.Treaties; if (s.Alliances.Length == 0) s.Alliances = b.Alliances; if (s.Wars.Length == 0) s.Wars = b.Wars; if (s.Relations.Length == 0) s.Relations = b.Relations; if (s.Claims.Length == 0) s.Claims = b.Claims; if (s.Control.Length == 0) s.Control = b.Control; return s;
    }

    public static MapDef Map(DataFiles data)
    {
        const string file = "data/map/world.json"; MapFile m;
        try { using var f = File.OpenRead(data.PathOf("map/world.json")); m = JsonSerializer.Deserialize<MapFile>(f, Json.Plain)!; } catch (JsonException e) { throw new ContentException(file, e.Path ?? "", e.Message); } catch (FileNotFoundException) { throw new ContentException(file, "", "soubor chybí / file is missing"); }
        int n = m.sectors.region.Length; if (n < 1 || m.regions.Length < 1) throw new ContentException(file, "sectors", "prázdná mapa / empty map");
        for (int i = 0; i < n; i++) if ((uint)m.sectors.region[i] >= m.regions.Length) throw new ContentException(file, $"sectors/region/{i}", "neexistující oblast / unknown region");
        for (int i = 0; i < m.regions.Length; i++) { var r = m.regions[i]; if ((uint)r.area >= m.areas.Length) throw new ContentException(file, $"regions/{i}/area", "neexistující území / unknown area"); if (!r.sectors.Contains(r.center)) throw new ContentException(file, $"regions/{i}/center", "střed leží mimo oblast / centre outside the region"); }
        foreach (var a in m.adjacency) if ((uint)a[0] >= n || (uint)a[1] >= n) throw new ContentException(file, "adjacency", "neexistující sektor / unknown sector");
        var map = MapDef.Build(m); var zones = data.Load<AirZoneFile[]>("map/air.json", Json.Plain); var seen = new int[map.Regions.Length]; for (int i = 0; i < zones.Length; i++) { if (zones[i].regions.Length == 0 || zones[i].cs == "" || zones[i].en == "") throw new ContentException("data/map/air.json", i.ToString(), "prázdná letecká oblast nebo chybějící název / empty air zone or missing name"); foreach (int r in zones[i].regions) { if ((uint)r >= seen.Length) throw new ContentException("data/map/air.json", $"{i}/regions", "neexistující kraj / unknown region"); seen[r]++; } }
        if (Array.FindIndex(seen, n => n != 1) is var bad and >= 0) throw new ContentException("data/map/air.json", map.Regions[bad].Cs, "kraj musí patřit právě do jedné letecké oblasti / a region must belong to exactly one air zone"); map.SetAirZones(zones); return map;
    }

    static void CheckRules(WorldRules r)
    {
        static void Bad(string f, string field, string p) => throw new ContentException($"data/rules/{f}.json", field, p);
        void Size(string f, int have, int want) { if (have != want) Bad(f, "", $"očekáváno {want} položek, nalezeno {have} / expected {want} items"); }
        Size("goods", r.Goods.Length, (int)Good.Count); Size("buildings", r.Buildings.Length, (int)Bld.Count); Size("battalions", r.Battalions.Length, (int)Bat.Count); Size("ships", r.Ships.Length, (int)ShipClass.Count);
        for (int i = 0; i < r.Goods.Length; i++) if (r.Goods[i].Id != ((Good)i).ToString()) Bad("goods", r.Goods[i].Id, "pořadí zboží musí odpovídat výčtu / order must follow the enum"); for (int i = 0; i < r.Buildings.Length; i++) if (r.Buildings[i].Id != ((Bld)i).ToString()) Bad("buildings", r.Buildings[i].Id, "pořadí budov musí odpovídat výčtu / order must follow the enum");
        var tech = r.Techs.Select(t => t.Id).ToHashSet(); if (tech.Count != r.Techs.Length) Bad("techs", "", "duplicitní id / duplicate id");
        void Mods(string f, string id, Dictionary<string, int> m) { foreach (var k in m.Keys) if (!Enum.TryParse<Mod>(k, out _)) Bad(f, $"{id}/mods/{k}", "neznámý modifikátor / unknown modifier"); }
        foreach (var t in r.Techs) { Mods("techs", t.Id, t.Mods); if (t.Cost <= 0) Bad("techs", t.Id + "/cost", "musí být kladné / must be positive"); foreach (var q in t.Requires) if (!tech.Contains(q)) Bad("techs", $"{t.Id}/requires/{q}", "neznámá technologie / unknown technology"); if (!WorldRules.Branches.Contains(t.Branch)) Bad("techs", t.Id + "/branch", "neznámý obor / unknown branch"); }
        foreach (var l in r.Laws) { Mods("laws", l.Id, l.Mods); foreach (var b in l.Support.Keys) if (!Enum.TryParse<Bloc>(b, out _)) Bad("laws", $"{l.Id}/support/{b}", "neznámý proud / unknown bloc"); }
        foreach (var t in r.Traits) Mods("traits", t.Id, t.Mods);
        foreach (var p in r.Products) { if (p.Work <= 0) Bad("products", p.Id + "/work", "musí být kladné / must be positive"); foreach (var (k, v) in p.Inputs) { if (!Enum.TryParse<Good>(k, out _)) Bad("products", $"{p.Id}/inputs/{k}", "neznámé zboží / unknown good"); if (v < 0) Bad("products", $"{p.Id}/inputs/{k}", "záporné množství / negative amount"); } if (p.Tech != "" && !tech.Contains(p.Tech)) Bad("products", p.Id + "/tech", "neznámá technologie / unknown technology"); }
        var mods = r.Modules.ToDictionary(m => m.Id); if (mods.Count != r.Modules.Length) Bad("modules", "", "duplicitní id / duplicate id"); foreach (var m in r.Modules) if (m.Tech != "" && !tech.Contains(m.Tech)) Bad("modules", m.Id + "/tech", "neznámá technologie / unknown technology");
        foreach (var h in r.Hulls) for (int i = 0; i < h.Slots.Length; i++) { var s = h.Slots[i]; if (s.Tech != "" && !tech.Contains(s.Tech)) Bad("hulls", $"{h.Class}/slots/{i}/tech", "neznámá technologie / unknown technology"); if (s.Std == "" ? s.Fixed : !mods.TryGetValue(s.Std, out var m) || !s.Kinds.Contains(m.Kind) || m.Tech != "" || m.Year > 0) Bad("hulls", $"{h.Class}/slots/{i}/std", "základní výbava musí existovat, patřit na místo a být volná / standard module must fit and need no research"); }
        var parts = r.Parts.ToDictionary(m => m.Id); void Vals(string f, string id, Dictionary<string, int> d) { foreach (var k in d.Keys) if (!Enum.TryParse<Val>(k, out _)) Bad(f, $"{id}/{k}", "neznámá hodnota / unknown value"); } void Fly(string f, string id, string[] l) { foreach (var m in l) if (!Enum.TryParse<AirMission>(m, out _)) Bad(f, $"{id}/missions/{m}", "neznámý úkol / unknown mission"); }
        foreach (var m in r.Parts) { if (m.Tech != "" && !tech.Contains(m.Tech)) Bad("parts", m.Id + "/tech", "neznámá technologie / unknown technology"); Vals("parts", m.Id, m.Add); Vals("parts", m.Id, m.Share); Fly("parts", m.Id, m.Missions); foreach (var f in m.Frames) if (!r.Frames.Any(x => x.Id == f)) Bad("parts", $"{m.Id}/frames/{f}", "neznámý podvozek nebo drak / unknown frame"); }
        foreach (var f in r.Frames)
        {
            if (f.Tech != "" && !tech.Contains(f.Tech)) Bad("frames", f.Id + "/tech", "neznámá technologie / unknown technology"); Vals("frames", f.Id, f.Base); Fly("frames", f.Id, f.Missions); if (!BureauSystem.Modular(f.Good) || f.Plane == (f.Good < Good.Fighters)) Bad("frames", f.Id + "/good", "podvozek nepatří k tomuto zboží / frame does not fit the good"); if (f.Fits.Length != (f.Plane ? 1 : 4)) Bad("frames", f.Id + "/fits", "chybí základní výbava / standard modules are missing");
            foreach (var s in f.Slots) if (s.Tech != "" && !tech.Contains(s.Tech)) Bad("frames", $"{f.Id}/slots/{s.Name}/tech", "neznámá technologie / unknown technology"); foreach (var x in f.Fits) for (int i = 0; i < Math.Max(x.Length, f.Slots.Length); i++) if (i >= x.Length || i >= f.Slots.Length || (x[i] == "" ? f.Slots[i].Fixed : !parts.TryGetValue(x[i], out var m) || !f.Slots[i].Kinds.Contains(m.Kind))) Bad("frames", $"{f.Id}/fits/{i}", "základní modul na místo nepatří / standard module does not fit the slot");
        }
        foreach (Good g in Enum.GetValues<Good>()) if (g < Good.Count && BureauSystem.Modular(g) && !r.Frames.Any(f => f.Good == g && f.Role == 0)) Bad("frames", g.ToString(), "chybí základní podvozek nebo drak / basic frame is missing");
        for (int k = 0; k < (int)LawKind.Count; k++) if (!r.Laws.Any(l => (int)l.Kind == k)) Bad("laws", ((LawKind)k).ToString(), "kategorie nemá žádný zákon / category without laws");
    }

    static void Check(WorldContent c)
    {
        var areas = c.Map.Areas.Select(a => a.id).ToHashSet(); bool Tag(string t) => c.ByTag.ContainsKey(t); bool Area(string a) => areas.Contains(a); bool Ev(string e) => c.EventById.ContainsKey(e);
        foreach (var d in c.Countries) if (!c.Names.ContainsKey(d.Names)) throw new ContentException("data/world/countries.json", d.Tag + "/names", "neznámý seznam jmen / unknown name pool");
        foreach (var e in c.Events)
        {
            void Bad(string field, string p) => throw new ContentException("data/world/events.json", $"{e.Id}/{field}", p); if (e.Options.Length == 0) Bad("options", "událost bez možností / no options"); foreach (var t in e.Tags) if (!Tag(t)) Bad("tags", "neznámý stát / unknown state " + t);
            foreach (var s in e.When) if (EventSystem.Check(s, false, Tag, Area, Ev, c.Rules) is { } p) Bad("when", $"„{s}“ – {p}"); var ids = new HashSet<string>();
            foreach (var o in e.Options) { if (!ids.Add(o.Id)) Bad("options/" + o.Id, "duplicitní volba / duplicate option"); foreach (var s in o.When) if (EventSystem.Check(s, false, Tag, Area, Ev, c.Rules) is { } p1) Bad($"options/{o.Id}/when", $"„{s}“ – {p1}"); foreach (var s in o.Effects) if (EventSystem.Check(s, true, Tag, Area, Ev, c.Rules) is { } p2) Bad($"options/{o.Id}/effects", $"„{s}“ – {p2}"); foreach (var s in o.AiIf) { int i = s.IndexOf(' '); if (i < 0 || !int.TryParse(s[..i], out _) || EventSystem.Check(s[(i + 1)..], false, Tag, Area, Ev, c.Rules) is { } p3 && p3 != "") Bad($"options/{o.Id}/ai_if", $"„{s}“"); } }
            foreach (var d in new[] { e.From, e.Until }) if (d != "" && !DateTime.TryParseExact(d, "yyyy-MM-dd", null, 0, out _)) Bad("from/until", "neplatné datum / invalid date");
        }
        foreach (var o in c.Objectives) { void Bad(string f, string p) => throw new ContentException("data/world/objectives.json", $"{o.Id}/{f}", p); if (!ScoreSystem.Measures.Contains(o.Measure)) Bad("measure", "neznámé měřítko / unknown measure " + o.Measure); foreach (var t in o.Tags) if (!Tag(t)) Bad("tags", "neznámý stát / unknown state " + t); if (o.Measure is "hold" or "own") foreach (var a in o.Arg.Split(',')) if (!Area(a)) Bad("arg", "neznámé území / unknown area " + a); foreach (var s in o.When) if (EventSystem.Check(s, false, Tag, Area, Ev, c.Rules) is { } p) Bad("when", $"„{s}“ – {p}"); }
        foreach (var s in c.Scenarios.Values)
        {
            void Bad(string f, string p) => throw new ContentException($"data/world/{s.Id}.json", f, p); var have = new HashSet<string>(); if (!DateTime.TryParseExact(s.Start, "yyyy-MM-dd", null, 0, out _)) Bad("start", "neplatné datum / invalid date");
            foreach (var x in s.Countries)
            {
                if (!Tag(x.Tag)) Bad(x.Tag, "neznámý stát / unknown state"); if (!have.Add(x.Tag)) Bad(x.Tag, "duplicitní stát / duplicate state"); if (!Enum.TryParse<GovType>(x.Gov, out _)) Bad(x.Tag + "/gov", "neznámý režim / unknown regime"); if (!Enum.TryParse<Bloc>(x.Bloc, out _)) Bad(x.Tag + "/bloc", "neznámý proud / unknown bloc"); if (x.Parties.Length != (int)Bloc.Count || x.Parties.Sum() != 1000) Bad(x.Tag + "/parties", "podíly stran musí dát 1000 / party shares must add up to 1000");
                foreach (var l in x.Laws) if (!c.Rules.LawIndex.ContainsKey(l)) Bad(x.Tag + "/laws", "neznámý zákon / unknown law " + l); foreach (var p in x.People) { if (!HollowArmistice.Simulation.Politics.PoliticsSystem.Posts.Contains(p.Post)) Bad(x.Tag + "/people", "neznámý úřad / unknown post " + p.Post); if (p.Trait != "" && !c.Rules.TraitIndex.ContainsKey(p.Trait)) Bad(x.Tag + "/people", "neznámá vlastnost / unknown trait " + p.Trait); }
            }
            foreach (var a in c.Map.Areas) { string o = s.OwnerField == "41" ? a.own41 : a.own37, k = s.OwnerField == "41" ? a.ctl41 : a.ctl37; if (!have.Contains(o) || !have.Contains(k)) Bad("countries", $"území {a.id} patří chybějícímu státu {o}/{k} / area belongs to a missing state"); }
            foreach (var t in s.Treaties) { if (!Enum.TryParse<TreatyKind>(t.Kind, out _)) Bad("treaties", "neznámá smlouva / unknown treaty " + t.Kind); if (!have.Contains(t.A) || !have.Contains(t.B)) Bad("treaties", $"neznámý stát / unknown state {t.A} {t.B}"); }
            foreach (var w in s.Wars) foreach (var t in w.Attackers.Concat(w.Defenders)) if (!have.Contains(t)) Bad("wars", "neznámý stát / unknown state " + t);
        }
    }

    /// <summary>Hash of every rule file including mods. Multiplayer and saves compare it.</summary>
    static string Fingerprint(DataFiles data)
    {
        using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); void Add(string f) { if (File.Exists(f)) h.AppendData(File.ReadAllBytes(f)); }
        foreach (var f in Files.Append("map/world.json").Append("map/air.json").Concat(ScenarioIds.Select(i => $"world/{i}.json")).Append("world/extra_scenarios.json")) { Add(data.PathOf(f)); foreach (var m in data.ModDirs) { h.AppendData(Encoding.UTF8.GetBytes(f)); Add(Path.Combine(m, "data", f)); Add(Path.Combine(m, "data", f[..^5] + ".patch.json")); } }
        return Convert.ToHexString(h.GetHashAndReset())[..16];
    }
}
