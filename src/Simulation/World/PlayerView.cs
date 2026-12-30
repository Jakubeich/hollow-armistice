using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;

namespace HollowArmistice.Simulation.World;

/// <summary>
/// The part of the world one government may know. A host sends only this to other players, so nothing hidden ever leaves the host.
/// Parts are shared with the original state where they are public: the result is meant to be serialised at once, never simulated or changed.
/// </summary>
public static class PlayerView
{
    /// <summary>Everything, for an observer whom the host allowed to see the whole world. Even then the random generators stay hidden.</summary>
    public static WorldState Whole(WorldSim w) { var v = Copy(w.S); Secret(v); return v; }

    public static WorldState For(WorldSim w, int me)
    {
        var s = w.S; if (!s.Settings.Fog) { var all = Whole(w); all.Queue = Mine(s.Queue, q => q.Country == s.Countries[me].Tag); return all; }
        bool Friend(int c) => c >= 0 && (c == me || w.Allied(me, c)); bool Known(int c) => c >= 0 && (c == me || w.Intel.Knowledge(me, c) > 700); var v = Copy(s); Secret(v); string tag = s.Countries[me].Tag;
        v.Countries = s.Countries.Select(c => c.Id == me ? c : Foreign(w, me, c, Friend(c.Id))).ToArray(); v.Estimates = [];
        long Guess(int c, long real, string what) { var (lo, hi) = w.Intel.Range(me, c, real, what); return Round((lo + hi) / 2); }
        for (int i = 0; i < w.N; i++) if (i != me && s.Countries[i].Alive) v.Estimates[i] = [Guess(i, w.DivCount[i], "divisions"), Guess(i, s.Wings.Where(a => a.Country == i).Sum(a => a.Planes), "planes"), Guess(i, s.Ships.Count(a => a.Country == i && a.Class != ShipClass.Transport), "ships"), Guess(i, s.Countries[i].Merchants * 10, "merchants")];
        // the daily cache carries the estimated strength of others, so that offers and wars can be judged without the real numbers
        v.MemoDay = w.Day; v.Memo = []; for (int i = 0; i < w.N; i++) if (s.Countries[i].Alive) { long p = w.War.Power(i); v.Memo[(1000 + i) * 100] = i == me ? p : Guess(i, p, "power"); }
        var ids = new HashSet<int>(); v.Divisions = Mine(s.Divisions, d => Friend(d.Country) || d.Expedition == me); foreach (var d in v.Divisions) ids.Add(d.Id); v.Wings = Mine(s.Wings, a => Friend(a.Country)); v.Forces = [.. s.Forces.Where(f => w.Intel.Sees(me, f)).Select(f => Friend(f.Country) ? f : new TaskForce { Id = f.Id, Country = f.Country, Name = f.Name, Zone = f.Zone, Port = f.Port, Mission = f.Port >= 0 ? NavalMission.Port : NavalMission.Patrol })];
        var fleets = v.Forces.Select(f => f.Id).ToHashSet(); v.Ships = [.. s.Ships.Where(x => Friend(x.Country) || fleets.Contains(x.Force)).Select(x => Friend(x.Country) ? x : new Ship { Id = x.Id, Country = x.Country, Name = x.Name, Class = x.Class, Year = x.Year, Force = x.Force, Port = x.Port })];
        bool Fought(Battle b) => Friend(b.Attacker) || Friend(b.Defender) || b.Att.Concat(b.Def).Any(ids.Contains); Battle Seen(Battle b) { bool a = Friend(b.Attacker), d = Friend(b.Defender); if (a && d || b.End >= 0) return b; return new Battle { Id = b.Id, Sector = b.Sector, Start = b.Start, End = b.End, Att = Mine(b.Att, ids.Contains), Def = Mine(b.Def, ids.Contains), Attacker = b.Attacker, Defender = b.Defender, AttMen = a ? b.AttMen : Round(b.AttMen), DefMen = d ? b.DefMen : Round(b.DefMen), AttLoss = a ? b.AttLoss : Round(b.AttLoss), DefLoss = d ? b.DefLoss : Round(b.DefLoss), AttEq = b.AttEq, DefEq = b.DefEq, AttPeak = a ? b.AttPeak : (int)Round(b.AttPeak), DefPeak = d ? b.DefPeak : (int)Round(b.DefPeak), Winner = b.Winner, Weather = b.Weather, Hours = b.Hours, Factors = b.Factors, Causes = b.Causes, NewControl = b.NewControl, Operation = a ? b.Operation : -1, AttNames = a ? b.AttNames : [], DefNames = d ? b.DefNames : [], Curve = b.Curve }; }
        v.Battles = [.. s.Battles.Where(Fought).Select(Seen)]; v.Reports = Mine(s.Reports, b => Friend(b.Attacker) || Friend(b.Defender)); v.NavalReports = Mine(s.NavalReports, n => Friend(n.A) || Friend(n.B)); v.Convoys = Mine(s.Convoys, c => Friend(c.Country)); v.AirSupport = [];
        v.Lines = Mine(s.Lines, l => l.Country == me); v.Projects = Mine(s.Projects, p => p.Country == me); v.Shipments = Mine(s.Shipments, x => x.Country == me || x.Payer == me); v.Promises = Mine(s.Promises, p => p.Country == me); v.Operations = Mine(s.Operations, o => o.Country == me || o.Joint.Contains(me)); v.Events = Mine(s.Events, e => e.Country == me); v.Offers = Mine(s.Offers, o => o.From == me || o.To == me);
        v.Treaties = [.. s.Treaties.Select(t => t.A == me || t.B == me || t.Kind != TreatyKind.Trade ? t : new Treaty { Id = t.Id, Kind = t.Kind, A = t.A, B = t.B, From = t.From, Until = t.Until, Good = t.Good, Active = t.Active })]; v.Relations = [.. s.Relations.Select(r => r.A == me || r.B == me ? r : new Relation { A = r.A, B = r.B, Value = r.Value / 100 * 100 })];
        v.Alliances = [.. s.Alliances.Select(a => a.Members.Contains((short)me) ? a : new Alliance { Id = a.Id, Name = a.Name, Leader = a.Leader, Members = a.Members, Founded = a.Founded, Purpose = a.Purpose, Active = a.Active })];
        v.Stock = new long[s.Stock.Length]; for (int r = 0; r < w.R; r++) if (Known(s.Regions[r].Admin)) Array.Copy(s.Stock, r * WorldRules.G, v.Stock, r * WorldRules.G, WorldRules.G);
        v.Regions = [.. s.Regions.Select(r => Known(r.Admin) ? r : Outside(r))]; v.Seas = [.. s.Seas.Select(z => new SeaState { Storm = z.Storm, Weather = z.Weather, Control = z.Control, ControlShare = z.ControlShare / 50 * 50, Sunk = z.Sunk, Mines = new(z.Mines.Where(p => Friend(p.Key)).ToDictionary(p => p.Key, p => p.Value)), Presence = new(z.Presence.Where(p => Friend(p.Key)).ToDictionary(p => p.Key, p => p.Value)) })];
        bool Near(int node) => node < w.R && Friend(s.Regions[node].Admin);
        // how busy a line is can be seen only on lines that touch friendly ground
        v.Load = [.. s.Load.Select(day => { var d = (int[])day.Clone(); for (int e = 0; e < d.Length && e < w.Map.Edges.Length; e++) if (!Near(w.Map.Edges[e].A) && !Near(w.Map.Edges[e].B)) d[e] = 0; return d; })];
        v.Shortages = Pick(s.Shortages, me); v.MissingMerchants = Pick(s.MissingMerchants, me); v.Requests = Pick(s.Requests, me); v.AirCover = new(s.AirCover.Where(k => k.Key % 256 == me).ToDictionary(k => k.Key, k => k.Value)); v.Use = new long[s.Use.Length]; if (s.Use.Length == w.N * WorldRules.G) Array.Copy(s.Use, me * WorldRules.G, v.Use, me * WorldRules.G, WorldRules.G);
        v.Mods = [.. s.Mods.Select((m, i) => i == me ? m : new int[m.Length])]; v.Fired = []; v.Globals = []; v.Changes = []; v.Queue = Mine(s.Queue, q => q.Country == tag);
        v.Log = Mine(s.Log, l => l.Country == me || l.Other == me || l.Country < 0 || l.Level >= 2 && l.Kind is "war" or "diplomacy" or "peace" or "treaty" or "alliance"); return v;
    }

    static List<T> Mine<T>(List<T> l, Func<T, bool> f) => [.. l.Where(f)];
    static SortedDictionary<int, T> Pick<T>(SortedDictionary<int, T> d, int k) { var r = new SortedDictionary<int, T>(); if (d.TryGetValue(k, out var v)) r[k] = v; return r; }
    public static long Round(long v) { long p = 1; while (Math.Abs(v) / p >= 20) p *= 10; return (v + Math.Sign(v) * p / 2) / p * p; }
    static readonly System.Reflection.FieldInfo[] Fields = typeof(WorldState).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
    static WorldState Copy(WorldState s) { var v = new WorldState(); foreach (var f in Fields) f.SetValue(v, f.GetValue(s)); return v; }
    /// <summary>Generators would let a player foresee battles and events, the seed would let them be recomputed, and the history holds orders of others.</summary>
    static void Secret(WorldState v) { v.Rng = new(); v.History = []; v.LastSequence = []; v.Faults = []; v.Settings = Json.Clone(v.Settings); v.Settings.Seed = 0; }

    static RegionState Outside(RegionState r)
    {
        var x = new RegionState { Id = r.Id, Admin = r.Admin, Owner = r.Owner, AdminSince = r.AdminSince, Dependents = Round(r.Dependents), Basic = Round(r.Basic), Skilled = Round(r.Skilled), IdleBasic = Round(r.IdleBasic), IdleSkilled = Round(r.IdleSkilled), Refugees = Round(r.Refugees), B = r.B, Dmg = r.Dmg, Unrest = r.Unrest / 100 * 100, Loyalty = r.Loyalty / 100 * 100, Resistance = r.Resistance / 100 * 100, Food = r.Food / 100 * 100, Goods = r.Goods / 100 * 100, Energy = r.Energy / 100 * 100, Labour = r.Labour / 100 * 100, Health = r.Health / 100 * 100, Development = r.Development, Weather = r.Weather, Temp = r.Temp, Wet = r.Wet, SnowCm = r.SnowCm, Forecast = r.Forecast, ForecastSure = r.ForecastSure, Farm = r.Farm, Deposit = r.Deposit, Hydro = r.Hydro }; return x;
    }
    static Country Foreign(WorldSim w, int me, Country c, bool friend)
    {
        int Vague(int v) => friend ? v : v / 100 * 100 + 50; var x = new Country
        {
            Id = c.Id, Tag = c.Tag, Alive = c.Alive, Exile = c.Exile, Collapsed = c.Collapsed, Host = c.Host, Overlord = c.Overlord, Status = c.Status, HumanControlled = c.HumanControlled, Gov = c.Gov, Ruling = c.Ruling, Parties = c.Parties, NextElection = c.NextElection, ElectionYears = c.ElectionYears, Capital = c.Capital, HomeCapital = c.HomeCapital,
            Cabinet = c.Cabinet, Laws = [.. c.Laws.Select(l => new Law { Current = l.Current, ChangedAt = l.ChangedAt })], Ind = [.. c.Ind.Select(i => new Indicator { Value = Vague(i.Value) })], Tech = new byte[c.Tech.Length], Quality = new int[c.Quality.Length], ActiveDesign = new int[c.ActiveDesign.Length], Difficulty = c.Difficulty, Dead = Round(c.Dead), CivilDead = Round(c.CivilDead), Prisoners = Round(c.Prisoners), WarWill = Vague(c.WarWill), Threat = c.Threat / 50 * 50, NextLocalId = 0, AccessFrom = c.AccessFrom, Mobilised = c.Mobilised,
        };
        Array.Fill(x.Quality, 1000); Array.Fill(x.ActiveDesign, -1); if (friend) { x.Templates = c.Templates; x.Armies = c.Armies; x.Commanders = c.Commanders; x.Designs = c.Designs; x.ShipDesigns = c.ShipDesigns; x.ActiveShip = c.ActiveShip; x.ActiveDesign = c.ActiveDesign; x.Parks = c.Parks; x.Quality = c.Quality; }
        x.Stats = [.. c.Stats.Select(m => new MonthStat { Month = m.Month, Population = m.Population, Regions = m.Regions })]; if (w.Intel.Knowledge(me, c.Id) >= 700) x.Stats = c.Stats; return x;
    }
}
