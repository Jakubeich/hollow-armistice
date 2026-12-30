using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Navy;

/// <summary>Ship designs made of modules, their values and price, and the rebuilding of finished ships to another design.</summary>
public sealed class ShipyardSystem(WorldSim w)
{
    public const int MaxDesigns = 60, ExpPerModule = 3;
    WorldState S => w.S; readonly Dictionary<string, ModuleDef> mods = w.Rules.Modules.ToDictionary(m => m.Id); readonly Dictionary<(int, int), ShipDef> cache = [];
    public HullDef? Hull(ShipClass c) => Array.Find(w.Rules.Hulls, h => h.Class == c);
    public ModuleDef? Module(string id) => mods.GetValueOrDefault(id);
    public string[] Standard(ShipClass c) => Hull(c)?.Slots.Select(s => s.Std).ToArray() ?? [];
    public ShipDesign? Find(Country c, int id) => c.ShipDesigns.Find(d => d.Id == id);
    public string[] Fit(Country c, ShipClass cls, int id) => id == 0 || Find(c, id) is not { } d ? Standard(cls) : d.Modules;
    /// <summary>Why the country cannot use a module yet, or an empty text.</summary>
    public string Locked(Country c, ModuleDef m) => m.Tech != "" && !w.HasTech(c, m.Tech) ? "yard.tech" : m.Year > w.Now.Year ? "yard.year" : "";
    /// <summary>Newer hulls have room for more modules.</summary>
    public bool Open(Country c, SlotDef s) => s.Tech == "" || w.HasTech(c, s.Tech);
    public void Forget() => cache.Clear();
    public ShipDef Stats(Country c, ShipClass cls, int id) { if (id == 0) return w.Rules.Ships[(int)cls]; if (cache.TryGetValue((c.Id, id), out var v)) return v; return Find(c, id) is { } d ? cache[(c.Id, id)] = Compute(cls, d.Modules) : w.Rules.Ships[(int)cls]; }
    /// <summary>The hull with its standard modules has the values of the class; every exchanged module adds the difference.</summary>
    public ShipDef Compute(ShipClass cls, string[] fit)
    {
        var b = w.Rules.Ships[(int)cls]; var d = b.Copy(); if (Hull(cls) is not { } h) return d; int hull = 1000, range = 1000, fuel = 1000, work = 1000;
        for (int i = 0; i < h.Slots.Length; i++) { if (Module(i < fit.Length ? fit[i] : "") is { } m) Add(m, 1); if (Module(h.Slots[i].Std) is { } s) Add(s, -1); }
        void Add(ModuleDef m, int k)
        {
            int size = m.Kind == "aa" ? h.Scale : 1000; d.Attack += k * m.Attack; d.Torpedo += k * m.Torpedo; d.AntiSub += k * m.AntiSub; d.AntiAir += k * m.AntiAir * size / 1000; d.Planes += k * m.Planes; d.Speed += k * m.Speed; d.Detection += k * m.Detection; d.Stealth += k * m.Stealth; d.Mines += k * m.Mines; d.Sweep += k * m.Sweep; d.Work += k * m.Work * size / 1000;
            hull += k * m.HullShare; range += k * m.RangeShare; fuel += k * m.FuelShare; work += k * m.WorkShare;
        }
        d.Hull = b.Hull * hull / 1000; d.Range = b.Range * range / 1000; d.Fuel = Math.Max(1, b.Fuel * fuel / 1000); d.Work = Math.Max(b.Work / 2, d.Work + b.Work * (work - 1000) / 1000); d.Attack = Math.Max(0, d.Attack); d.Torpedo = Math.Max(0, d.Torpedo); d.AntiSub = Math.Max(0, d.AntiSub); d.AntiAir = Math.Max(0, d.AntiAir); d.Planes = Math.Max(0, d.Planes); d.Speed = Math.Max(8, d.Speed); return d;
    }
    /// <summary>Price against the standard ship of the class, permille.</summary>
    public int Cost(Country c, ShipClass cls, int id) => id == 0 ? 1000 : Stats(c, cls, id).Work * 1000 / Math.Max(1, w.Rules.Ships[(int)cls].Work);
    /// <summary>Naval experience for a new design: modules that differ from the design it was made from.</summary>
    public int Price(string[] from, string[] to) { int n = 0; for (int i = 0; i < to.Length; i++) if (i >= from.Length || from[i] != to[i]) n++; return n * ExpPerModule; }
    public string Check(Country c, ShipClass cls, string[] fit)
    {
        if (Hull(cls) is not { } h || fit.Length != h.Slots.Length) return "cmd.value"; for (int i = 0; i < fit.Length; i++) { var s = h.Slots[i]; if (fit[i] == "") { if (s.Fixed && !s.Optional) return "yard.fixed"; continue; } if (!Open(c, s)) return "yard.tech"; if (Module(fit[i]) is not { } m || !s.Kinds.Contains(m.Kind)) return "cmd.value"; if (Locked(c, m) is { Length: > 0 } e) return e; } return "";
    }
    public string Create(Country c, ShipClass cls, string name, string[] fit, int from, out int id)
    {
        id = -1; if (Check(c, cls, fit) is { Length: > 0 } e) return e; if (name == "") return "design.name"; if (c.ShipDesigns.Count(d => !d.Retired) >= MaxDesigns) return "design.many"; int cost = Price(Fit(c, cls, from), fit); if (cost == 0) return "yard.same"; if (c.NavalExp < cost) return "yard.exp";
        c.NavalExp -= cost; id = w.Id(); c.ShipDesigns.Add(new ShipDesign { Id = id, Class = cls, Name = name, Modules = fit, Created = w.Hour }); return "";
    }
    /// <summary>The best modules the country knows, for the usual task of the class.</summary>
    public string[] Suggest(Country c, ShipClass cls)
    {
        var fit = Standard(cls); if (Hull(cls) is not { } h) return fit; string[] want = cls switch { ShipClass.Destroyer => ["depth", "torpedo"], ShipClass.Escort => ["depth", "aa"], ShipClass.LightCruiser => ["torpedo", "aa"], ShipClass.HeavyCruiser => ["aa", "torpedo"], ShipClass.Battleship => ["gun_main", "aa"], ShipClass.Carrier => ["hangar", "aa"], ShipClass.Submarine => ["deck", "tanks"], _ => [] }; int free = 0;
        for (int i = 0; i < h.Slots.Length; i++) { var s = h.Slots[i]; if (!Open(c, s)) continue; string kind = s.Fixed ? s.Kinds[0] : want[Math.Min(want.Length - 1, free++)]; ModuleDef? best = null; foreach (var m in w.Rules.Modules) if (m.Kind == kind && Locked(c, m) == "" && (kind != "armour" || m.Id != "armour_2") && (best == null || m.Work + m.WorkShare * 10 >= best.Work + best.WorkShare * 10)) best = m; if (best != null) fit[i] = best.Id; } return fit;
    }

    // ---------------------------------------------------------------- refit
    /// <summary>Work of a refit: the new modules, and a tenth of the ship for opening the hull, at most three fifths of a new ship.</summary>
    public long RefitCost(Country c, Ship s, int design)
    {
        var a = Fit(c, s.Class, s.Design); var b = Fit(c, s.Class, design); long full = Stats(c, s.Class, design).Work, v = w.Rules.Ships[(int)s.Class].Work / 10; var h = Hull(s.Class); for (int i = 0; i < b.Length; i++) if ((i < a.Length ? a[i] : "") != b[i] && Module(b[i]) is { } m) v += (m.Work * (m.Kind == "aa" ? h!.Scale : 1000) / 1000 + w.Rules.Ships[(int)s.Class].Work * (long)Math.Abs(m.WorkShare) / 1000) ; return Math.Min(v, full * 6 / 10) * 1000;
    }
    public string Refit(Country c, List<Ship> l, int design)
    {
        if (l.Count == 0) return "navy.empty"; if (design != 0 && Find(c, design) == null) return "design.unknown"; var cls = l[0].Class; if (design != 0 && Find(c, design)!.Class != cls || l.Any(s => s.Class != cls)) return "yard.class"; if (Hull(cls) == null) return "yard.class";
        foreach (var s in l) { if (s.Design == design) return "yard.same"; if (s.Refit >= 0) return "navy.refitting"; if (!w.ForceById.TryGetValue(s.Force, out var f) || f.Port < 0) return "yard.port"; if (S.Regions[f.Port].Admin != c.Id || S.Regions[f.Port].Eff(Bld.Shipyard) < 300) return "yard.no_yard"; }
        // rebuilt ships leave their force, so that the others can sail
        foreach (var g in l.GroupBy(s => s.Force).ToList()) { var f = w.ForceById[g.Key]; if (w.Navy.Ships(f).Count > g.Count()) { var n = w.Navy.NewForce(c, f.Port, ""); n.Fleet = -1; n.Manual = f.Manual; n.Fuel = f.Fuel; n.Home = f.Port; n.Mission = NavalMission.Repair; foreach (var s in g) s.Force = n.Id; w.Navy.Touch(); } else f.Mission = NavalMission.Repair; }
        foreach (var s in l) { s.Refit = design; s.RefitWork = 0; s.RefitNeed = RefitCost(c, s, design); } return "";
    }
    /// <summary>The yard of the port gives a third of its work to refits and takes steel for them.</summary>
    public void Daily()
    {
        Dictionary<int, int>? busy = null; foreach (var s in S.Ships) if (s.Refit >= 0) { busy ??= []; int p = w.ForceById.GetValueOrDefault(s.Force)?.Port ?? -1; busy[p] = busy.GetValueOrDefault(p) + 1; } if (busy == null) return;
        foreach (var s in S.Ships)
        {
            if (s.Refit < 0) continue; var c = S.Countries[s.Country]; int port = w.ForceById.GetValueOrDefault(s.Force)?.Port ?? -1; if (port < 0 || S.Regions[port].Admin != c.Id) { s.Refit = -1; continue; } long step = Math.Min(s.RefitNeed - s.RefitWork, w.Rules.Balance.BaseWork * (long)S.Regions[port].Eff(Bld.Shipyard) / 3 / busy[port]); if (step <= 0 && s.RefitWork < s.RefitNeed) continue;
            var b = w.Rules.Ships[(int)s.Class]; long steel = b.Steel * step / Math.Max(1, b.Work); if (steel > 0 && w.Stock(port, Good.Steel) < steel) { w.Economy.Want(port, Good.Steel, steel * 5); continue; } if (steel > 0) w.Consume(c.Id, port, Good.Steel, steel); s.RefitWork += step; if (s.RefitWork < s.RefitNeed) continue;
            s.Design = s.Refit; s.Refit = -1; s.Hull = 1000; s.RefitWork = s.RefitNeed = 0; w.Log("navy", 1, new("log.refitted", s.Name, "@ship." + s.Class), c.Id, port);
        }
    }
}
