using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Diplomacy;
using HollowArmistice.Simulation.Economy;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>One way of colouring the atlas. All values are read from the running simulation.</summary>
public abstract class MapMode
{
    public string Id = "", Icon = ""; public float Relief = 0.75f; /// <summary>Countries keep their own colour, so their borders glow and the names are dark.</summary>
    public virtual bool Colourful => Id is "political" or "history" or "alliances"; public bool SeaLines, Military, Naval, Air;
    public static readonly Color None = new(0, 0, 0, 0), SeaCol = new("1F374C"), Blank = new("4B4840");
    public virtual void Prepare(WorldMap m) { }
    public abstract (Color, Color) Land(WorldMap m, int s);
    public virtual (Color, Color) Water(WorldMap m, int z) => (m.W.Map.Seas[z].Deep ? SeaCol.Darkened(0.16f) : SeaCol, None);
    public virtual void Under(WorldMap m) { }
    public virtual void Over(WorldMap m) { }
    /// <summary>One line for the tooltip of the place under the cursor.</summary>
    public virtual string Tip(WorldMap m, int s) => "";
    public abstract IEnumerable<(Color c, string text)> Legend(WorldMap m);
    public virtual Control? Extra(WorldMap m, Action changed) => null;

    protected static string T(string k, params object[] a) => App.T(k, a);
    protected static RegionState Reg(WorldMap m, int s) => m.W.S.Regions[m.W.Map.SectorRegion[s]];
    public static Color Ramp(double t, Color hi) => Blank.Lerp(hi, (float)Math.Clamp(t, 0, 1));
    public static Color Diverge(double t) => t >= 0 ? new Color("76704F").Lerp(Ui.Good, (float)Math.Min(1, t)) : new Color("76704F").Lerp(Ui.Bad, (float)Math.Min(1, -t));
    protected static IEnumerable<(Color, string)> Steps(Color hi, params string[] t) => t.Select((x, i) => (Ramp(i / (double)Math.Max(1, t.Length - 1), hi), x));
    protected static IEnumerable<(Color, string)> GoodBad() => [(Diverge(1), T("lg.good")), (Diverge(0), T("lg.middle")), (Diverge(-1), T("lg.bad"))];
    /// <summary>Stripes: territory held by somebody else than its administration, or administered by somebody else than its owner.</summary>
    protected static Color Held(WorldMap m, int s, float a = 0.8f) { var r = Reg(m, s); int ctl = m.W.S.Control[s]; return ctl != r.Admin ? new(Tx.Colour(ctl), a) : r.Owner != r.Admin ? new(Tx.Colour(r.Owner), a * 0.75f) : None; }

    public static List<MapMode> All() =>
    [
        new Political(), new Physical(), new MilitaryMode(), new Relations(), new Alliances(), new Supply(), new Capacity(), new Rail(), new IndustryMode(), new Resources(), new Construction(), new Population(), new Stability(), new ResistanceMode(), new WeatherMode(), new AirMode(), new NavalMode(), new TradeMode(), new IntelMode(), new HistoryMode(),
    ];
    protected static void Edges(WorldMap m, Func<Edge, (Color c, float w)?> style)
    {
        if (m.Zoom < 5) return; foreach (var e in m.W.Map.Edges)
        {
            if (style(e) is not { } x) continue; var a = m.ToScreen(m.NodePos(e.A)); var b = m.ToScreen(m.NodePos(e.B)); if ((a - b).Length() > m.Size.X * 0.8f || !m.Visible_(a, 200) && !m.Visible_(b, 200)) continue; m.DrawLine(a, b, new Color(Ui.Shade, 0.6f), x.w + 2, true); m.DrawLine(a, b, x.c, x.w, true);
        }
    }
    protected static string Holder(WorldMap m, int s) { var r = Reg(m, s); int c = m.W.S.Control[s]; var t = T("lg.owner", Tx.Name(r.Owner)); if (r.Admin != r.Owner) t += "\n" + T("lg.admin", Tx.Name(r.Admin)); if (c != r.Admin) t += "\n" + T("lg.control", Tx.Name(c)); return t; }

    sealed class Political : MapMode
    {
        public Political() { Id = "political"; Icon = "flag"; }
        public override (Color, Color) Land(WorldMap m, int s) => (Tx.Colour(Reg(m, s).Admin).Lerp(Ui.Win, 0.32f), Held(m, s));
        public override string Tip(WorldMap m, int s) => Holder(m, s);
        public override IEnumerable<(Color, string)> Legend(WorldMap m) { if (m.Me >= 0) yield return (Tx.Colour(m.Me).Lerp(Ui.Win, 0.32f), T("lg.mine")); yield return (new("9A8F78"), T("lg.stripes")); yield return (Ui.Red, T("lg.front")); }
    }
    sealed class Physical : MapMode
    {
        public static readonly Color[] Col = [new("909675"), new("6A815C"), new("8F835C"), new("836D4F"), new("7E6442"), new("728775"), new("9B8B5D"), new("91948D"), new("49734D"), new("85766E")];
        public Physical() { Id = "physical"; Icon = "mountain"; Relief = 1.25f; }
        public override (Color, Color) Land(WorldMap m, int s) => (Col[(int)m.W.Map.SectorTerrain[s]], None);
        public override (Color, Color) Water(WorldMap m, int z) => (m.W.Map.Seas[z].Deep ? new("1A3145") : new("29475F"), None);
        public override string Tip(WorldMap m, int s) => T("ter." + m.W.Map.SectorTerrain[s]) + ", " + T("ui.metres", Tx.N(m.W.Map.SectorHeight[s]));
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => Enumerable.Range(0, 10).Select(i => (Col[i], T("ter." + (Terrain)i)));
    }
    sealed class MilitaryMode : MapMode
    {
        public MilitaryMode() { Id = "military"; Icon = "sword"; Military = true; Relief = 1f; }
        static Color For(WorldMap m, int c) => c < 0 ? Blank : m.Me < 0 ? Tx.Colour(c).Lerp(Ui.Win, 0.5f) : c == m.Me ? new("4C7F5B") : m.W.AtWar(m.Me, c) ? new("93402F") : m.W.Allied(m.Me, c) ? new("3D6A98") : m.W.Pass(m.Me, c) ? new("5F6E5E") : new("57534A");
        public override (Color, Color) Land(WorldMap m, int s) { var c = For(m, m.W.S.Control[s]); var r = Reg(m, s); if (r.B[(int)Bld.Fort] > 0 && m.W.Map.Regions[r.Id].Center == s) c = c.Darkened(0.12f); return (c, Held(m, s, 0.35f)); }
        public override string Tip(WorldMap m, int s) { var t = T("lg.control", Tx.Name(m.W.S.Control[s])) + "\n" + T("ter." + m.W.Map.SectorTerrain[s]); int f = Reg(m, s).Eff(Bld.Fort) / 1000; return f > 0 ? t + "\n" + T("bld.Fort") + " " + f : t; }
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => [(new("4C7F5B"), T("lg.mine")), (new("3D6A98"), T("lg.ally")), (new("93402F"), T("lg.enemy")), (new("5F6E5E"), T("lg.passage")), (new("57534A"), T("lg.neutral")), (Ui.Gold, T("lg.selected_unit"))];
    }
    sealed class Relations : MapMode
    {
        public Relations() { Id = "relations"; Icon = "diplo"; }
        int Who(WorldMap m) => m.Sel.Kind == "country" ? m.Sel.Id : m.Me >= 0 ? m.Me : m.Sel.Kind == "sector" ? m.W.S.Control[m.Sel.Id] : 0;
        public override (Color, Color) Land(WorldMap m, int s) { int a = Who(m), c = Reg(m, s).Admin; return c == a ? (Ui.Gold.Lerp(Ui.Win, 0.35f), None) : m.W.AtWar(a, c) ? (Ui.Bad.Darkened(0.15f), None) : (Diverge(m.W.Opinion(a, c) / 700.0), None); }
        public override string Tip(WorldMap m, int s) { int a = Who(m), c = Reg(m, s).Admin; return a == c ? Tx.Name(c) : T("lg.opinion", Tx.Name(a), Tx.Name(c), m.W.Opinion(a, c) / 10); }
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => [(Ui.Gold.Lerp(Ui.Win, 0.35f), Tx.Name(Who(m))), (Diverge(1), T("lg.friendly")), (Diverge(0), T("lg.neutral")), (Diverge(-1), T("lg.hostile")), (Ui.Bad.Darkened(0.15f), T("lg.war"))];
    }
    sealed class Alliances : MapMode
    {
        static readonly Color[] Pal = [new("3E6FA3"), new("A53D23"), new("5E8C4A"), new("B8862B"), new("7A5C99"), new("2F8F8A"), new("B0637F"), new("6F6F6F")];
        readonly Dictionary<int, Color> _of = []; List<Alliance> _list = [];
        public Alliances() { Id = "alliances"; Icon = "ally"; }
        public override void Prepare(WorldMap m) { _of.Clear(); _list = m.W.S.Alliances.Where(a => a.Active && a.Members.Count > 1).OrderByDescending(a => a.Members.Count).ToList(); for (int i = 0; i < _list.Count; i++) foreach (var c in _list[i].Members) _of.TryAdd(c, Pal[Math.Min(i, 7)]); foreach (var c in m.W.S.Countries) if (c.Overlord >= 0 && _of.TryGetValue(c.Overlord, out var x)) _of.TryAdd(c.Id, x.Lerp(Ui.Win, 0.3f)); }
        public override (Color, Color) Land(WorldMap m, int s) { int c = Reg(m, s).Admin; return (_of.TryGetValue(c, out var x) ? x.Lerp(Ui.Win, 0.35f) : Blank, m.W.S.Countries[Math.Max(0, c)].Overlord >= 0 ? new(Tx.Colour(m.W.S.Countries[c].Overlord), 0.5f) : None); }
        public override string Tip(WorldMap m, int s) { int c = Reg(m, s).Admin; var a = m.W.Diplomacy.AllianceOf(c); var o = c >= 0 ? m.W.S.Countries[c].Overlord : -1; return Tx.Name(c) + "\n" + (a != null ? Tx.Stored(a.Name) : T("lg.no_alliance")) + (o >= 0 ? "\n" + T("lg.overlord", Tx.Name(o)) : ""); }
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => _list.Take(7).Select((a, i) => (Pal[i].Lerp(Ui.Win, 0.35f), Tx.Stored(a.Name))).Append((Blank, T("lg.no_alliance")));
    }
    sealed class Supply : MapMode
    {
        readonly Dictionary<int, (long sum, int n)> _by = [];
        public Supply() { Id = "supply"; Icon = "truck"; Military = true; }
        public override void Prepare(WorldMap m) { _by.Clear(); foreach (var d in m.W.S.Divisions) if (d.Sector >= 0 && (m.Me < 0 || m.W.Intel.Sees(m.Me, d))) { int r = m.W.Map.SectorRegion[d.Sector]; var v = _by.GetValueOrDefault(r); _by[r] = (v.sum + d.Supply, v.n + 1); } }
        public override (Color, Color) Land(WorldMap m, int s) { var r = Reg(m, s); if (_by.TryGetValue(r.Id, out var v)) return (Diverge((v.sum / v.n - 600) / 400.0), None); if (m.Me >= 0 && !m.W.Pass(m.Me, r.Admin)) return (new("3B3832"), None); return (Ramp(m.W.Stock(r.Id, Good.Food) / 60000.0, new("6FB3A0")), None); }
        public override void Under(WorldMap m) => Edges(m, e => e.Kind == EdgeKind.Sea ? null : LoadStyle(m, e, true));
        public override string Tip(WorldMap m, int s) { var r = Reg(m, s); var t = _by.TryGetValue(r.Id, out var v) ? T("lg.units_supply", v.n, Tx.Pm((int)(v.sum / v.n))) : T("lg.no_units"); return m.Me >= 0 && r.Admin == m.Me ? t + "\n" + T("lg.stocks", Tx.Milli(m.W.Stock(r.Id, Good.Food)), Tx.Milli(m.W.Stock(r.Id, Good.Munitions)), Tx.Milli(m.W.Stock(r.Id, Good.Fuel))) : t; }
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => [(Diverge(1), T("lg.supplied")), (Diverge(0), T("lg.short_supply")), (Diverge(-1), T("lg.starving")), (Ramp(1, new("6FB3A0")), T("lg.depot")), (new("3B3832"), T("lg.no_access"))];
    }
    static (Color, float)? LoadStyle(WorldMap m, Edge e, bool mineOnly)
    {
        if (mineOnly && m.Me >= 0 && m.W.S.Regions[e.A].Admin != m.Me && !m.W.Allied(m.Me, m.W.S.Regions[e.A].Admin)) return null; long cap = m.W.Logistics.Capacity(e); int load = m.W.Logistics.LoadOn(e.Id, m.W.Day); if (cap < 300) return (new Color(Ui.Text, 0.25f), 1); double q = load / (double)cap; return (q > 0.95 ? Ui.Bad : q > 0.7 ? Ui.Gold : q > 0.02 ? Ui.Accent : new Color(Ui.Soft, 0.6f), Math.Clamp(1 + cap / 25000f, 1.2f, 6));
    }
    sealed class Capacity : MapMode
    {
        double[] _r = [];
        public Capacity() { Id = "capacity"; Icon = "bridge"; }
        public override void Prepare(WorldMap m) { _r = new double[m.W.R]; foreach (var e in m.W.Map.Edges) if (e.Kind != EdgeKind.Sea) { long c = m.W.Logistics.Capacity(e); double q = c < 300 ? 0 : m.W.Logistics.LoadOn(e.Id, m.W.Day) / (double)c; _r[e.A] = Math.Max(_r[e.A], q); if (e.B < m.W.R) _r[e.B] = Math.Max(_r[e.B], q); } }
        public override (Color, Color) Land(WorldMap m, int s) => (Diverge(0.6 - _r[Reg(m, s).Id] * 1.4), None);
        public override void Under(WorldMap m) => Edges(m, e => e.Kind == EdgeKind.Sea ? null : LoadStyle(m, e, false));
        public override string Tip(WorldMap m, int s) => T("lg.busiest", Tx.Pm((int)(_r[Reg(m, s).Id] * 1000)));
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => [(Ui.Accent, T("lg.load_ok")), (Ui.Gold, T("lg.load_high")), (Ui.Bad, T("lg.load_full")), (new Color(Ui.Soft, 0.6f), T("lg.load_none"))];
    }
    sealed class Rail : MapMode
    {
        public Rail() { Id = "rail"; Icon = "rail"; }
        public override (Color, Color) Land(WorldMap m, int s) { var r = Reg(m, s); return (Ramp(r.B[(int)Bld.Railway] / 10.0, new("C8A060")), r.Dmg[(int)Bld.Railway] > 200 ? new(Ui.Bad, 0.7f) : None); }
        public override void Under(WorldMap m) => Edges(m, e => { if (e.Kind != EdgeKind.Land) return null; int lv = Math.Min(m.W.S.Regions[e.A].Eff(Bld.Railway), m.W.S.Regions[e.B].Eff(Bld.Railway)); return lv < 500 ? null : (Ui.Text, Math.Clamp(lv / 2200f, 1, 4.5f)); });
        public override string Tip(WorldMap m, int s) { var r = Reg(m, s); return T("bld.Railway") + " " + r.B[(int)Bld.Railway] + "\n" + T("bld.Road") + " " + r.B[(int)Bld.Road] + (r.Dmg[(int)Bld.Railway] > 0 ? "\n" + T("lg.damage", Tx.Pm(r.Dmg[(int)Bld.Railway])) : ""); }
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => Steps(new("C8A060"), "0", "5", "10").Append((Ui.Text, T("lg.rail_line"))).Append((Ui.Bad, T("lg.damaged")));
    }
    sealed class IndustryMode : MapMode
    {
        public IndustryMode() { Id = "industry"; Icon = "factory"; }
        static int Sum(RegionState r) { int n = 0; for (int b = 0; b <= (int)Bld.Refinery; b++) n += r.B[b]; return n; }
        public override (Color, Color) Land(WorldMap m, int s) => (Ramp(Math.Sqrt(Sum(Reg(m, s)) / 40.0), new("E0893A")), None);
        public override string Tip(WorldMap m, int s) { var r = Reg(m, s); var l = Enumerable.Range(0, (int)Bld.Refinery + 1).Where(b => r.B[b] > 0).Select(b => T("bld." + (Bld)b) + " " + r.B[b]); var t = string.Join("\n", l); return t == "" ? T("lg.no_industry") : t; }
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => Steps(new("E0893A"), "0", "10", "40+");
    }
    sealed class Resources : MapMode
    {
        static readonly Color[] Pal = [new("A3A3A3"), new("C8683F"), new("8A72D8"), new("A9CBE4"), new("EE9A3C"), new("56A86C"), new("A7C858"), new("5C93C8")];
        public Resources() { Id = "resources"; Icon = "mine"; }
        static int Best(RegionState r) { int b = -1; long v = 400; for (int i = 0; i < 8; i++) if (r.Deposit[i] > v) { v = r.Deposit[i]; b = i; } return b; }
        public override (Color, Color) Land(WorldMap m, int s) { var r = Reg(m, s); int b = Best(r); return b < 0 ? (Blank, None) : (Ramp(0.35 + Math.Sqrt(r.Deposit[b] / 60000.0) * 0.65, Pal[b]), None); }
        public override string Tip(WorldMap m, int s) { var r = Reg(m, s); var l = Enumerable.Range(0, 8).Where(i => r.Deposit[i] > 0).Select(i => Tx.Good(EconomySystem.DepositGoods[i]) + " " + Tx.Milli(r.Deposit[i]) + " " + T("ui.per_day")).ToList(); if (r.Farm > 0) l.Insert(0, T("good.Food") + " " + Tx.Milli(r.Farm)); if (r.Hydro > 0) l.Add(T("lg.hydro", r.Hydro)); return l.Count == 0 ? T("lg.no_resources") : string.Join("\n", l); }
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => Enumerable.Range(0, 7).Select(i => (Pal[i], Tx.Good(EconomySystem.DepositGoods[i])));
    }
    sealed class Construction : MapMode
    {
        readonly Dictionary<int, List<Project>> _p = [];
        public Construction() { Id = "construction"; Icon = "hammer"; }
        public override void Prepare(WorldMap m) { _p.Clear(); foreach (var p in m.W.S.Projects) if (m.Me < 0 || p.Country == m.Me || m.W.Allied(m.Me, p.Country)) { if (!_p.TryGetValue(p.Region, out var l)) _p[p.Region] = l = []; l.Add(p); } }
        static int Damage(RegionState r) { int d = 0; for (int b = 0; b < (int)Bld.Count; b++) d += r.B[b] * r.Dmg[b] / 1000; return d; }
        public override (Color, Color) Land(WorldMap m, int s) { var r = Reg(m, s); var h = Damage(r) > 2 ? new Color(Ui.Bad, 0.6f) : None; return _p.TryGetValue(r.Id, out var l) ? (l.Any(p => p.Blocked != "") ? Ui.Gold.Lerp(Ui.Win, 0.25f) : Ui.Good.Lerp(Ui.Win, 0.4f), h) : (Blank, h); }
        public override void Over(WorldMap m) { if (m.Zoom < 8) return; foreach (var (r, l) in _p) { var p = m.ToScreen(m.RegionPos(r)); if (!m.Visible_(p)) continue; m.DrawCircle(p, 11, Ui.Text); m.DrawCircle(p, 10, Ui.Plate); m.DrawTextureRect(Icons.Get(Tx.BldIcon(l[0].Building), 16), new(p.X - 7, p.Y - 7, 14, 14), false); double q = l[0].Need <= 0 ? 0 : l[0].Work / (double)l[0].Need; m.DrawArc(p, 10.5f, -MathF.PI / 2, -MathF.PI / 2 + (float)(q * Math.PI * 2), 24, Ui.Accent, 3, true); } }
        public override string Tip(WorldMap m, int s) => _p.TryGetValue(Reg(m, s).Id, out var l) ? string.Join("\n", l.Take(6).Select(p => Tx.Bld(p.Building) + " " + Tx.Pm(p.Need <= 0 ? 0 : (int)(p.Work * 1000L / p.Need)) + (p.Blocked != "" ? " – " + T(p.Blocked) : ""))) : T("lg.no_build");
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => [(Ui.Good.Lerp(Ui.Win, 0.4f), T("lg.building")), (Ui.Gold.Lerp(Ui.Win, 0.25f), T("lg.build_blocked")), (Ui.Bad, T("lg.damaged"))];
    }
    sealed class Population : MapMode
    {
        public Population() { Id = "population"; Icon = "people"; }
        static double Dens(WorldMap m, int s) { var r = Reg(m, s); return r.Civilians / (double)Math.Max(1, m.W.Map.Regions[r.Id].Km2); }
        public override (Color, Color) Land(WorldMap m, int s) => (Ramp(Math.Log(1 + Dens(m, s)) / 5.8, new("C868AC")), Reg(m, s).Refugees > 20000 ? new(Ui.Gold, 0.6f) : None);
        public override string Tip(WorldMap m, int s) { var r = Reg(m, s); return T("lg.people", Tx.People(r.Civilians)) + "\n" + T("lg.density", Tx.N((long)Dens(m, s))) + (r.Refugees > 0 ? "\n" + T("lg.refugees", Tx.People(r.Refugees)) : ""); }
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => Steps(new("C868AC"), "< 1 / km²", "17", "300+").Append((Ui.Gold, T("lg.refugees_many")));
    }
    sealed class Stability : MapMode
    {
        public Stability() { Id = "stability"; Icon = "podium"; }
        public override (Color, Color) Land(WorldMap m, int s) { var r = Reg(m, s); int st = r.Admin < 0 ? 500 : m.W.S.Countries[r.Admin].I(Ind.Stability); int loc = 1000 - r.Unrest; return (Diverge(((st + loc) / 2 - 550) / 350.0), None); }
        public override string Tip(WorldMap m, int s) { var r = Reg(m, s); return T("ind.Stability") + ": " + Tx.Pm(r.Admin < 0 ? 0 : m.W.S.Countries[r.Admin].I(Ind.Stability)) + "\n" + T("lg.unrest", Tx.Pm(r.Unrest)) + "\n" + T("lg.loyalty", Tx.Pm(r.Loyalty)); }
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => GoodBad();
    }
    sealed class ResistanceMode : MapMode
    {
        public ResistanceMode() { Id = "resistance"; Icon = "crowd"; }
        public override (Color, Color) Land(WorldMap m, int s) { var r = Reg(m, s); return (r.Admin != r.Owner ? Ramp(0.15 + r.Resistance / 700.0, Ui.Bad) : Ramp(r.Resistance / 700.0, Ui.Bad), r.Admin != r.Owner ? new(Tx.Colour(r.Owner), 0.5f) : None); }
        public override string Tip(WorldMap m, int s) { var r = Reg(m, s); return Holder(m, s) + "\n" + T("lg.resistance", Tx.Pm(r.Resistance)) + "\n" + T("lg.garrison", r.Garrison); }
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => Steps(Ui.Bad, "0 %", "35 %", "70 %").Append((new("9A8F78"), T("lg.occupied")));
    }
    sealed class WeatherMode : MapMode
    {
        static readonly Color[] Col = [new("A39766"), new("93938C"), new("6C828F"), new("4B6C84"), new("5B5478"), new("A5A7AA"), new("8798A3"), new("A0754D"), new("7D6847"), new("888B86"), new("405C78"), new("3F6672")];
        public WeatherMode() { Id = "weather"; Icon = "sun"; SeaLines = true; }
        public override (Color, Color) Land(WorldMap m, int s) => (Col[(int)Reg(m, s).Weather], Reg(m, s).Weather == Weather.Flood ? new(new Color("2F6FA0"), 0.7f) : None);
        public override (Color, Color) Water(WorldMap m, int z) { int st = m.W.S.Seas[z].Storm; return (SeaCol.Lerp(new("5E86AE"), st / 1100f), st > 700 ? new(Ui.Text, 0.2f) : None); }
        public override void Over(WorldMap m) { if (m.Zoom < 22) return; foreach (var r in m.W.S.Regions) { var p = m.ToScreen(m.RegionPos(r.Id)) - new Vector2(0, 22); if (!m.Visible_(p)) continue; m.DrawTextureRect(Icons.Get(Tx.WeatherIcon(r.Weather), 18, Ui.Soft), new(p.X - 9, p.Y - 9, 18, 18), false); m.Text(p + new Vector2(18, 5), $"{r.Temp}°", Ui.Fs(11), Ui.Text, false, 2); } }
        public override string Tip(WorldMap m, int s) { var r = Reg(m, s); return T("wx." + r.Weather) + $", {r.Temp} °C" + (r.SnowCm > 0 ? "\n" + T("lg.snow", r.SnowCm) : "") + "\n" + T("lg.forecast", T("wx." + (Weather)r.Forecast), Tx.Pm(r.ForecastSure)); }
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 11 }.Select(i => (Col[i], T("wx." + (Weather)i)));
    }
    sealed class AirMode : MapMode
    {
        public AirMode() { Id = "air"; Icon = "plane"; Air = true; }
        public override (Color, Color) Land(WorldMap m, int s) { var r = Reg(m, s); if (r.AirSide < 0) return (Blank, None); double q = Math.Min(1, 0.25 + r.AirCover / 600.0); return (m.Me < 0 ? Ramp(q, Tx.Colour(r.AirSide)) : m.W.Allied(m.Me, r.AirSide) ? Diverge(q) : m.W.AtWar(m.Me, r.AirSide) ? Diverge(-q) : Ramp(q, new("8A94C0")), None); }
        public override string Tip(WorldMap m, int s) { var r = Reg(m, s); int here = m.W.S.Wings.Where(a => !a.SeaTarget && a.Target == m.W.Map.AirHub(r.Id) && a.Mission is not (AirMission.Rest or AirMission.Training or AirMission.Transfer) && m.W.Allied(m.Me < 0 ? a.Country : m.Me, a.Country)).Sum(a => a.Planes); return Tx.Sky(r.Id) + "\n" + (here > 0 ? T("air.zone_planes", here) + "\n" : "") + (r.AirSide < 0 ? T("lg.air_empty") : T("lg.air_side", Tx.Name(r.AirSide), r.AirCover)) + "\n" + T("lg.airfield", r.B[(int)Bld.Airfield], m.W.Air.Runway(r.Id)); }
        public override void Over(WorldMap m) { if (m.Zoom < 12) return; foreach (var r in m.W.S.Regions) if (r.B[(int)Bld.Airfield] > 0) { var p = m.ToScreen(m.RegionPos(r.Id)); if (!m.Visible_(p)) continue; bool big = m.Zoom > 34, use = m.Me < 0 || m.W.Pass(m.Me, r.Admin); float q = big ? 7 : 3.5f; var c = new Color(Ui.Text, use ? 0.8f : 0.4f); m.DrawArc(p, q, 0, MathF.Tau, 16, c, big ? 1.5f : 1.2f, true); if (big) m.DrawLine(p - new Vector2(4, 0), p + new Vector2(4, 0), c, 2); } }
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => [(Diverge(1), T("lg.air_ours")), (Blank, T("lg.air_empty")), (Diverge(-1), T("lg.air_theirs"))];
    }
    sealed class NavalMode : MapMode
    {
        public NavalMode() { Id = "naval"; Icon = "anchor"; SeaLines = Naval = true; }
        public override (Color, Color) Land(WorldMap m, int s) => (Reg(m, s).B[(int)Bld.NavalBase] > 0 ? new("A98B4A") : Blank, None);
        public override (Color, Color) Water(WorldMap m, int z) { var s = m.W.S.Seas[z]; if (s.Control < 0) return (SeaCol, None); double q = 0.3 + s.ControlShare / 1400.0; var c = m.Me < 0 ? Tx.Colour(s.Control) : m.W.Allied(m.Me, s.Control) ? Ui.Good : m.W.AtWar(m.Me, s.Control) ? Ui.Bad : new("8398B8"); return (SeaCol.Lerp(c, (float)Math.Min(0.8, q * 0.7)), s.Storm > 700 ? new(Ui.Text, 0.18f) : None); }
        public override string Tip(WorldMap m, int s) { var r = Reg(m, s); return T("bld.Port") + " " + r.B[(int)Bld.Port] + "\n" + T("bld.NavalBase") + " " + r.B[(int)Bld.NavalBase]; }
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => [(SeaCol.Lerp(Ui.Good, 0.6f), T("lg.sea_ours")), (SeaCol.Lerp(new("8398B8"), 0.6f), T("lg.sea_neutral")), (SeaCol.Lerp(Ui.Bad, 0.6f), T("lg.sea_theirs")), (SeaCol, T("lg.sea_none")), (new("A98B4A"), T("bld.NavalBase"))];
    }
    sealed class TradeMode : MapMode
    {
        readonly Dictionary<(int, int), (long v, bool mine)> _f = []; long _max = 1; readonly HashSet<int> _ends = [];
        public TradeMode() { Id = "trade"; Icon = "trade"; SeaLines = true; }
        public override void Prepare(WorldMap m)
        {
            _f.Clear(); _ends.Clear(); _max = 1; foreach (var s in m.W.S.Shipments) { if (s.Trade < 0) continue; int a = m.W.S.Regions[s.From].Admin, b = m.W.S.Regions[s.To].Admin; bool mine = m.Me >= 0 && (a == m.Me || b == m.Me || s.Country == m.Me); if (mine) { _ends.Add(s.From); _ends.Add(s.To); } for (int i = 0; i + 1 < s.Path.Length; i++) { var k = (Math.Min(s.Path[i], s.Path[i + 1]), Math.Max(s.Path[i], s.Path[i + 1])); var v = _f.GetValueOrDefault(k); _f[k] = (v.v + s.Amount, v.mine || mine); _max = Math.Max(_max, v.v + s.Amount); } }
        }
        public override (Color, Color) Land(WorldMap m, int s) { var r = Reg(m, s); return (_ends.Contains(r.Id) ? Ramp(0.5, Ui.Gold) : Blank, None); }
        public override void Under(WorldMap m) { foreach (var ((a, b), (v, mine)) in _f.OrderBy(x => x.Value.mine)) { var p = m.ToScreen(m.NodePos(a)); var q = m.ToScreen(m.NodePos(b)); if ((p - q).Length() > m.Size.X * 0.7f || !m.Visible_(p, 300) && !m.Visible_(q, 300)) continue; m.DrawLine(p, q, mine ? new Color(Ui.Red, 0.85f) : new Color(Ui.Accent, 0.4f), 1 + 7 * MathF.Sqrt(v / (float)_max), true); } }
        public override string Tip(WorldMap m, int s) { int c = Reg(m, s).Admin; if (m.Me < 0 || c < 0) return Tx.Name(c); var l = m.W.S.Treaties.Where(t => t.Active && t.Kind == TreatyKind.Trade && (t.A == m.Me && t.B == c || t.B == m.Me && t.A == c)).Take(8).Select(t => (t.A == m.Me ? "→ " : "← ") + Tx.Good(t.Good) + " " + Tx.Milli(t.Daily)); return Tx.Name(c) + "\n" + string.Join("\n", l); }
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => [(Ui.Red, T("lg.trade_mine")), (new Color(Ui.Accent, 0.5f), T("lg.trade_other")), (Ramp(0.5, Ui.Gold), T("lg.trade_ends"))];
    }
    sealed class IntelMode : MapMode
    {
        readonly Dictionary<int, int> _fresh = [];
        public IntelMode() { Id = "intel"; Icon = "eye"; Military = true; }
        public override void Prepare(WorldMap m) { _fresh.Clear(); if (m.Me >= 0) foreach (var c in m.W.S.Countries[m.Me].Contacts) if (c.Sector >= 0) _fresh[m.W.Map.SectorRegion[c.Sector]] = Math.Max(c.Confidence, _fresh.GetValueOrDefault(m.W.Map.SectorRegion[c.Sector])); }
        public override (Color, Color) Land(WorldMap m, int s) { int c = Reg(m, s).Admin; double k = m.Me < 0 ? 1 : m.W.Intel.Knowledge(m.Me, c < 0 ? m.Me : c) / 1000.0; return (Ramp(k, new("64B0CC")), _fresh.TryGetValue(Reg(m, s).Id, out int v) ? new(Ui.Red, 0.25f + v / 2000f) : None); }
        public override string Tip(WorldMap m, int s) { int c = Reg(m, s).Admin; if (m.Me < 0 || c < 0) return ""; return T("lg.knowledge", Tx.Name(c), Tx.Pm(m.W.Intel.Knowledge(m.Me, c))) + (_fresh.TryGetValue(Reg(m, s).Id, out int v) ? "\n" + T("lg.contacts", Tx.Pm(v)) : ""); }
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => Steps(new("64B0CC"), T("lg.know_low"), T("lg.know_mid"), T("lg.know_high")).Append((Ui.Red, T("lg.contacts_here")));
    }
    sealed class HistoryMode : MapMode
    {
        long _at = -1, _done = -1; short[] _then = [], _start = [];
        public HistoryMode() { Id = "history"; Icon = "history"; }
        public override void Prepare(WorldMap m) { long h = _at < 0 ? m.W.Hour : _at; if (h / 168 == _done && _then.Length > 0) return; _done = h / 168; _then = _at < 0 ? m.W.S.Control : m.W.FrontAt(h); if (_start.Length == 0) _start = m.W.FrontAt(-1); }
        public override (Color, Color) Land(WorldMap m, int s) => (Tx.Colour(_then[s]).Lerp(Ui.Win, 0.35f), _start[s] != _then[s] ? new(Tx.Colour(_start[s]), 0.8f) : None);
        public override string Tip(WorldMap m, int s) => T("lg.at_start", Tx.Name(_start[s])) + "\n" + T("lg.at_date", Tx.Name(_then[s])) + "\n" + T("lg.today", Tx.Name(m.W.S.Control[s]));
        public override IEnumerable<(Color, string)> Legend(WorldMap m) => [(new("9A8F78"), T("lg.changed_hands"))];
        public override Control? Extra(WorldMap m, Action changed)
        {
            long weeks = Math.Max(1, m.W.Hour / 168); var l = Ui.L(_at < 0 ? T("lg.today_date", Tx.Date(m.W.Hour)) : Tx.Date(_at), 13); var s = Ui.Slider(0, weeks, 1, _at < 0 ? weeks : _at / 168, v => { _at = v >= weeks ? -1 : (long)v * 168; _done = -1; l.Text = _at < 0 ? T("lg.today_date", Tx.Date(m.W.Hour)) : Tx.Date(_at); changed(); }); return Ui.V(l, s);
        }
    }
}
