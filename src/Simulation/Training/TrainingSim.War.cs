using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.LandCombat;

namespace HollowArmistice.Simulation.Training;

public sealed partial class TrainingSim
{
    static readonly Fix MarchKmPerHour = 4;
    TrainingPhaseTwoDef P2 => Def.PhaseTwo!;

    public TrainingUnit? Unit(string id) => S.Units.Find(u => u.Id == id);
    public IEnumerable<TrainingUnit> Living(string side) => S.Units.Where(u => u.Side == side && !u.Destroyed);

    void BeginPhaseTwo()
    {
        S.PhaseTwo = true;
        S.Stock += P2.StockArrival; S.Arrived += P2.StockArrival;
        S.EnemyStock = P2.EnemyStock;
        foreach (var d in P2.Units)
        {
            bool ready = S.MilitaryReady;
            S.Units.Add(new()
            {
                Id = d.Id, Name = d.Name, NameEn = d.NameEn, Side = d.Side, Type = d.Type, Node = d.Node, Men = d.Men, MaxMen = d.Men, DailySupply = d.DailySupply,
                Cohesion = d.Side == "player" ? ready ? P2.ReadyCohesion : P2.UnreadyCohesion : 100,
                Supply = Fix.One,
            });
        }
        Log(2, new("lhota.phase_two", P2.StockArrival, S.MilitaryReady ? P2.ReadyCohesion : P2.UnreadyCohesion), Garrison);
    }

    // ---------------------------------------------------------------- roads for marching units
    public Fix EdgeHours(TrainingPathDef p)
    {
        var a = Node(p.From); var b = Node(p.To);
        long d2 = (long)(a.X - b.X) * (a.X - b.X) + (long)(a.Y - b.Y) * (a.Y - b.Y);
        var h = Fix.Sqrt(d2) / MarchKmPerHour;
        return p.Mountain ? h * Fix.FromDecimal(1.5m) : h;
    }
    public IEnumerable<(TrainingPathDef edge, string to)> Neighbours(string node)
    {
        foreach (var p in P2.Footpaths)
            if (p.From == node) yield return (p, p.To); else if (p.To == node) yield return (p, p.From);
    }
    /// <summary>Quickest way as (edge, node) steps; null when unreachable. Hostile nodes may only be the target.</summary>
    public List<(TrainingPathDef edge, string to)>? March(string from, string to, string side)
    {
        var dist = new Dictionary<string, Fix> { [from] = Fix.Zero };
        var prev = new Dictionary<string, (TrainingPathDef, string)>();
        var open = new List<string> { from };
        while (open.Count > 0)
        {
            var n = open.OrderBy(x => dist[x]).ThenBy(x => x, StringComparer.Ordinal).First();
            open.Remove(n);
            if (n == to) break;
            if (n != from && Owner(n) != side) continue;
            foreach (var (e, t) in Neighbours(n))
            {
                var nd = dist[n] + EdgeHours(e);
                if (dist.TryGetValue(t, out var od) && od <= nd) continue;
                dist[t] = nd; prev[t] = (e, n); if (!open.Contains(t)) open.Add(t);
            }
        }
        if (!prev.ContainsKey(to)) return null;
        var res = new List<(TrainingPathDef, string)>();
        for (string n = to; n != from; n = prev[n].Item2) res.Insert(0, (prev[n].Item1, n));
        return res;
    }

    CommandResult OrderUnit(Command c)
    {
        if (!S.PhaseTwo) return CommandResult.Fail("lhota.only_phase_two");
        string side = c.Player == "ai" ? "enemy" : "player";
        var u = Unit(c.Str("unit"));
        if (u == null || u.Destroyed || u.Side != side) return CommandResult.Fail("cmd.unknown_unit");
        switch (c.Str("order"))
        {
            case "hold": Halt(u, UnitStance.Hold, "unit.holding"); return CommandResult.Success();
            case "reserve": Halt(u, UnitStance.Reserve, "unit.reserve"); return CommandResult.Success();
            case "move":
                {
                    string t = c.Str("target");
                    if (Def.Nodes.All(n => n.Id != t)) return CommandResult.Fail("cmd.unknown_target", t);
                    if (u.Edge != null && u.Target == t) return CommandResult.Success();
                    if (t == u.Node && u.Edge == null) { Halt(u, UnitStance.Hold, "unit.holding"); return CommandResult.Success(); }
                    if (t != u.Node && March(u.Node, t, side) == null) { u.Status = new("unit.no_path", Node(t).Name); return CommandResult.Fail("unit.no_path", Node(t).Name); }
                    if (t == u.Node) { Halt(u, UnitStance.Hold, "unit.holding"); return CommandResult.Success(); }
                    u.Target = t; u.Edge = null; u.Progress = Fix.Zero;
                    u.Stance = Owner(t) == side ? UnitStance.March : UnitStance.Attack;
                    u.Status = new(u.Stance == UnitStance.March ? "unit.marching" : "unit.attacking", Node(t).Name);
                    return CommandResult.Success();
                }
            case "retreat":
                {
                    var t = SafeNeighbour(u);
                    if (t == null) return CommandResult.Fail("unit.no_retreat");
                    u.Target = t; u.Edge = null; u.Progress = Fix.Zero; u.Stance = UnitStance.Retreat; u.Status = new("unit.retreating", Node(t).Name);
                    return CommandResult.Success();
                }
            default: return CommandResult.Fail("cmd.unknown", c.Str("order"));
        }
    }

    void Halt(TrainingUnit u, UnitStance s, string status) { u.Target = null; u.Edge = null; u.Progress = Fix.Zero; u.Stance = s; u.Status = new(status); }

    string? SafeNeighbour(TrainingUnit u) => Neighbours(u.Node).Where(n => Owner(n.to) == u.Side)
        .OrderBy(n => EdgeHours(n.edge)).ThenBy(n => n.to, StringComparer.Ordinal).Select(n => n.to).FirstOrDefault();

    // ---------------------------------------------------------------- hourly war
    /// <summary>Attackers wait at the end of an edge until the defended node falls.</summary>
    public bool AtGate(TrainingUnit u) => u.Edge != null && u.Progress >= EdgeHours(P2.Footpaths.Find(p => p.Id == u.Edge)!);
    string EdgeEnd(TrainingUnit u) { var p = P2.Footpaths.Find(x => x.Id == u.Edge)!; return p.From == u.Node ? p.To : p.From; }

    void WarHour()
    {
        EnemyAi();
        foreach (var u in S.Units) if (!u.Destroyed) Move(u);
        foreach (var n in Def.Nodes) Battle(n);
        foreach (var u in S.Units) if (!u.Destroyed) Rest(u);
        if (S.InfirmaryReadyHour >= 0 && S.Clock.HourOfDay == 8) Treat();
    }

    void Move(TrainingUnit u)
    {
        if (u.Target == null) return;
        if (u.Edge == null)
        {
            var path = March(u.Node, u.Target, u.Side);
            if (path == null) { Halt(u, UnitStance.Hold, "unit.path_cut"); return; }
            u.Edge = path[0].edge.Id; u.Progress = Fix.Zero;
        }
        var edge = P2.Footpaths.Find(p => p.Id == u.Edge)!;
        var len = EdgeHours(edge);
        var speed = (Fix.Half + Fix.Half * u.Supply) * (Fix.One - Fix.Permille(300) * u.Fatigue) * (u.Type == "recon" ? Fix.FromDecimal(1.5m) : Fix.One);
        if (u.Progress < len) { u.Progress = Fix.Min(len, u.Progress + speed); u.Fatigue = (u.Fatigue + Fix.Permille(6)).Clamp01(); }
        if (u.Progress < len) return;
        string to = EdgeEnd(u);
        if (S.Units.Any(o => !o.Destroyed && o.Side != u.Side && o.Node == to && !Leaving(o))) return;      // battle decides
        Enter(u, to);
    }
    /// <summary>A retreating unit has already left the position.</summary>
    static bool Leaving(TrainingUnit o) => o.Stance == UnitStance.Retreat && o.Edge != null && o.Progress > Fix.Zero;

    void Enter(TrainingUnit u, string to)
    {
        u.Node = to; u.Edge = null; u.Progress = Fix.Zero; u.Active = false;
        if (Owner(to) != u.Side)
        {
            S.Control[to] = u.Side;
            Log(u.Side == "player" ? 0 : 3, new("lhota.captured", "@side." + u.Side, Node(to).Name), to);
            if (to == Garrison && u.Side == "enemy" && S.Reserve > 0) { S.Consumed += S.Reserve; Log(2, new("lhota.reserve_lost", S.Reserve), to); S.Reserve = 0; }
        }
        if (to == u.Target) Halt(u, UnitStance.Hold, "unit.holding");
    }

    int Width(TrainingNodeDef n, int approaches) =>
        CombatMath.Width(n.Terrain == "pass" ? CombatMath.BaseWidthPass : CombatMath.BaseWidthPlain, approaches - 1);

    void Battle(TrainingNodeDef node)
    {
        var def = S.Units.Where(u => !u.Destroyed && u.Node == node.Id && !Leaving(u) && u.Side == Owner(node.Id)).ToList();
        var att = S.Units.Where(u => !u.Destroyed && u.Side != Owner(node.Id) && AtGate(u) && EdgeEnd(u) == node.Id).ToList();
        var battle = S.Battles.Find(b => b.Node == node.Id && b.End == null);
        if (def.Count == 0 || att.Count == 0)
        {
            foreach (var u in def.Concat(att)) u.Active = false;
            if (battle != null) CloseBattle(battle, def.Count == 0 && att.Count > 0 ? battle.AttackerSide : Owner(node.Id));
            return;
        }
        if (battle == null)
        {
            battle = new() { Node = node.Id, Start = S.Clock.Hour, AttackerSide = att[0].Side };
            S.Battles.Add(battle);
            Log(2, new("lhota.battle_started", node.Name), node.Id);
        }
        foreach (var u in def.Concat(att))
            if (!battle.Units.Contains(u.Id)) { battle.Units.Add(u.Id); battle.StartCohesion[u.Id] = u.Cohesion; battle.StartMen[u.Id] = u.Men; }

        int width = Width(node, att.Select(a => a.Edge).Distinct().Count());
        var da = Deploy(def, width, battle); var aa = Deploy(att, width, battle);
        var cover = node.Terrain == "pass" ? Fix.FromDecimal(P2.PassCover) : Fix.One;
        // both sides are evaluated from the same starting state
        Fix ap = Sum(aa, Pressure), dp = Sum(da, Pressure), ar = Sum(aa, Resistance), dr = Sum(da, Resistance) * cover;
        var al = CombatMath.CohesionLoss(dp, ar); var dl = CombatMath.CohesionLoss(ap, dr);
        foreach (var u in aa) Suffer(u, al);
        foreach (var u in da) Suffer(u, dl);
        battle.Hours++;
        battle.AttackerPressureSum += ap; battle.DefenderPressureSum += dp;
        battle.AttackerSupplySum += Avg(aa, u => u.Supply); battle.DefenderSupplySum += Avg(da, u => u.Supply);
        foreach (var u in def.Concat(att).ToList()) if (u.Cohesion < CombatMath.RetreatCohesion && !u.Destroyed) Break(u, node);
    }

    static Fix Sum(List<TrainingUnit> l, Func<TrainingUnit, Fix> f) { var s = Fix.Zero; foreach (var u in l) s += f(u); return s; }
    static Fix Avg(List<TrainingUnit> l, Func<TrainingUnit, Fix> f) => l.Count == 0 ? Fix.Zero : Sum(l, f) / l.Count;
    public static Fix Eff(TrainingUnit u) => CombatMath.Effectiveness(Fix.Min(Fix.Ratio(u.Men, u.MaxMen), u.EquipmentState), u.Cohesion / 100, u.Supply, u.Fatigue);
    public static Fix Pressure(TrainingUnit u) => (u.Type == "recon" ? 6 : 10) * Eff(u);
    public static Fix Resistance(TrainingUnit u) => (u.Type == "recon" ? 5 : 12) * Eff(u);

    List<TrainingUnit> Deploy(List<TrainingUnit> side, int width, TrainingBattle b)
    {
        var order = side.OrderByDescending(u => u.Active).ThenBy(u => u.Stance == UnitStance.Reserve).ThenByDescending(u => u.Cohesion).ThenBy(u => u.Id, StringComparer.Ordinal).ToList();
        bool ongoing = b.Hours > 0 && side.Any(u => u.Active);
        var res = new List<TrainingUnit>();
        for (int i = 0; i < order.Count; i++)
        {
            var u = order[i];
            if (i >= width) { u.Active = false; u.ReliefReadyHour = -1; continue; }
            if (!u.Active)
            {
                if (ongoing && u.ReliefReadyHour < 0) u.ReliefReadyHour = S.Clock.Hour + CombatMath.ReliefHours;
                if (ongoing && S.Clock.Hour < u.ReliefReadyHour) continue;
                u.Active = true; u.ReliefReadyHour = -1;
            }
            res.Add(u);
        }
        if (res.Count == 0 && order.Count > 0) { order[0].Active = true; res.Add(order[0]); }
        return res;
    }

    void Suffer(TrainingUnit u, Fix loss)
    {
        u.Cohesion = Fix.Max(Fix.Zero, u.Cohesion - loss);
        u.LastCombatHour = S.Clock.Hour;
        u.Fatigue = (u.Fatigue + Fix.Permille(8)).Clamp01();
        u.EquipmentState = Fix.Max(Fix.Zero, u.EquipmentState - loss * CombatMath.EquipmentLossPerCohesion);
        u.MenCarry += loss * CombatMath.PersonnelLossPerCohesion * u.Men;
        int n = (int)u.MenCarry.Trunc();
        u.MenCarry -= n;
        for (int i = 0; i < n; i++)
        {
            u.Men--;
            int k = (u.Wounded + u.Missing + u.Dead) % 10;       // fixed 6 : 1 : 3 split
            if (k < 6) u.Wounded++; else if (k < 7) u.Missing++; else u.Dead++;
        }
    }

    void Break(TrainingUnit u, TrainingNodeDef node)
    {
        u.Active = false;
        if (u.Node != node.Id) { Halt(u, UnitStance.Hold, "unit.repulsed"); Log(1, new("lhota.repulsed", u.Name, node.Name), node.Id); return; }
        var t = SafeNeighbour(u);
        if (t == null)
        {
            u.Destroyed = true; u.Missing += u.Men; u.Men = 0; u.Status = new("unit.surrendered");
            S.Consumed += u.Side == "player" ? u.OnHand : 0; u.OnHand = 0;
            Log(3, new("lhota.surrendered", u.Name, node.Name), node.Id);
            return;
        }
        var e = Neighbours(u.Node).First(n => n.to == t).edge;
        u.Target = t; u.Edge = e.Id; u.Progress = Fix.Permille(100); u.Stance = UnitStance.Retreat; u.Status = new("unit.retreating", Node(t).Name);
        Log(u.Side == "player" ? 3 : 1, new("lhota.retreat", u.Name, Node(t).Name), node.Id);
    }

    void Rest(TrainingUnit u)
    {
        if (S.Clock.Hour - u.LastCombatHour < CombatMath.HoursBeforeRecovery || u.Target != null) return;
        if (u.Supply >= Fix.Half) u.Cohesion = Fix.Min(100, u.Cohesion + CombatMath.RecoveryPerHour * u.Supply);
        u.Fatigue = (u.Fatigue - Fix.Permille(15)).Clamp01();
    }

    void ConsumeUnits()
    {
        int need = 0, got = 0;
        foreach (var u in S.Units.Where(u => !u.Destroyed))
        {
            int have;
            if (u.Side == "player")
            {
                have = Math.Min(u.OnHand, u.DailySupply); u.OnHand -= have;
                if (have < u.DailySupply && u.Node == Garrison && Owner(Garrison) == "player") { int r = Math.Min(S.Reserve, u.DailySupply - have); S.Reserve -= r; have += r; S.Today.ReserveUsed += r; }
                S.Consumed += have; need += u.DailySupply; got += have;
                if (have < u.DailySupply) Log(2, new("lhota.unit_short", u.Name, have, u.DailySupply), u.Node);
            }
            else
            {
                have = Math.Min(S.EnemyStock, u.DailySupply); S.EnemyStock -= have;
            }
            u.Supply = Fix.Ratio(have, u.DailySupply);
        }
        S.EnemyStock = Math.Min(24, S.EnemyStock + (Owner(EnemyBase) == "enemy" ? P2.EnemyDailySupply : 0));
        S.Today.MilitaryDemand = need; S.Today.Coverage = Fix.Ratio(got, need);
    }

    void Treat()
    {
        if (S.Clock.Hour < S.InfirmaryReadyHour + 24) return;
        foreach (var u in Living("player"))
        {
            int back = u.Wounded * P2.InfirmaryReturnPercent / 100;
            if (back == 0) continue;
            u.Wounded -= back; u.Men += back; S.Treated += back;
            Log(0, new("lhota.treated", back, u.Name), u.Node);
        }
    }

    void CloseBattles() { foreach (var b in S.Battles.Where(b => b.End == null)) CloseBattle(b, Owner(b.Node)); }

    void CloseBattle(TrainingBattle b, string winner)
    {
        b.End = S.Clock.Hour; b.Winner = winner;
        // rank real factors by how far they were from neutral
        var f = new List<(Fix weight, Msg text)>();
        var ratio = b.AttackerPressureSum / Fix.Max(Fix.One, b.DefenderPressureSum);
        f.Add((Fix.Abs(ratio - 1), new("cause.pressure", (ratio * 100).Round())));
        if (Node(b.Node).Terrain == "pass") f.Add((Fix.FromDecimal(P2.PassCover) - 1, new("cause.cover", (Fix.FromDecimal(P2.PassCover) * 100).Round())));
        var asup = b.AttackerSupplySum / Math.Max(1, b.Hours); var dsup = b.DefenderSupplySum / Math.Max(1, b.Hours);
        f.Add((Fix.Abs(asup - dsup) + Fix.Permille(10), new("cause.supply", (asup * 100).Round(), (dsup * 100).Round())));
        Fix ac = 0, dc = 0; int an = 0, dn = 0;
        foreach (var id in b.Units) if (Unit(id)!.Side == b.AttackerSide) { ac += b.StartCohesion[id]; an++; } else { dc += b.StartCohesion[id]; dn++; }
        ac /= Math.Max(1, an); dc /= Math.Max(1, dn);
        f.Add((Fix.Abs(ac - dc) / 100 + Fix.Permille(5), new("cause.cohesion", ac.Round(), dc.Round())));
        f.Add((Fix.Abs(an - dn) * Fix.Permille(300), new("cause.numbers", an, dn)));
        b.Causes = f.OrderByDescending(x => x.weight).Take(3).Select(x => x.text).ToList();
        Log(1, new("lhota.battle_ended", Node(b.Node).Name, "@side." + winner), b.Node);
    }

    // ---------------------------------------------------------------- opponent: uses only what its own units can see
    public sealed record Contact(string Unit, string Type, Fix Cohesion);
    public List<Contact> VisibleTo(string side, string node)
    {
        bool seen = Living(side).Any(u => u.Node == node || Neighbours(u.Node).Any(n => n.to == node)
            || (u.Type == "recon" && Neighbours(u.Node).Any(n => Neighbours(n.to).Any(m => m.to == node))));
        return !seen ? [] : S.Units.Where(u => !u.Destroyed && u.Side != side && u.Node == node).Select(u => new Contact(u.Id, u.Type, u.Cohesion)).ToList();
    }

    void EnemyAi()
    {
        var own = Living("enemy").ToList();
        if (own.Count == 0 || Owner(Garrison) == "enemy") { S.EnemyPlan = "hold"; S.EnemyReason = new("lhota.enemy.holds"); return; }
        bool engaged = own.Any(AtGate);
        if (!engaged && S.Clock.Hour % 6 != 0) return;
        var seen = VisibleTo("enemy", Garrison);
        // estimate: enemy sees rounded cohesion, never the exact figure
        Fix tr = 0, tp = 0, tc = 0;
        foreach (var c in seen)
        {
            var coh = new Fix((c.Cohesion.Raw / (20 * Fix.Scale) * 20 + 10) * Fix.Scale);
            var e = CombatMath.Effectiveness(1, coh / 100, 1, 0);
            tp += (c.Type == "recon" ? 6 : 10) * e; tr += (c.Type == "recon" ? 5 : 12) * e * Fix.FromDecimal(P2.PassCover); tc += coh;
        }
        tc = seen.Count == 0 ? 0 : tc / seen.Count;
        var strike = own.Where(u => u.Type != "recon").OrderByDescending(u => u.Cohesion).ThenBy(u => u.Id, StringComparer.Ordinal).ToList();
        if (strike.Count == 0) return;
        Fix mp = Sum(strike, Pressure), mr = Sum(strike, Resistance), mc = Avg(strike, u => u.Cohesion);
        long left = S.LastDay * 24L - S.Clock.Hour;
        var theirLoss = seen.Count == 0 ? 8 : CombatMath.CohesionLoss(mp, tr);
        var myLoss = Fix.Max(Fix.Permille(50), CombatMath.CohesionLoss(tp, mr));
        var hoursToWin = Fix.Max(0, tc - 20) / Fix.Max(Fix.Permille(50), theirLoss);
        var hoursToBreak = Fix.Max(0, mc - 20) / myLoss;
        var score = hoursToBreak / Fix.Max(Fix.One, hoursToWin);
        var threshold = left > 72 ? Fix.FromDecimal(1.3m) : left > 36 ? Fix.One : Fix.FromDecimal(0.6m);
        bool feasible = hoursToWin + 14 < left;
        if (engaged)
        {
            if (score < Fix.Half || mc < 30)
            {
                S.EnemyPlan = "withdraw"; S.EnemyReason = new("lhota.enemy.withdraws", score);
                foreach (var u in own.Where(u => u.Edge != null)) Halt(u, UnitStance.Hold, "unit.holding");
            }
            return;
        }
        if (score >= threshold && feasible && mc >= 45)
        {
            S.EnemyPlan = "attack"; S.EnemyReason = new("lhota.enemy.attacks", score, threshold);
            foreach (var u in strike) if (u.Target == null) OrderUnit(new Command("OrderUnit", ("unit", u.Id), ("order", "move"), ("target", Garrison)) { Player = "ai" });
        }
        else { S.EnemyPlan = "observe"; S.EnemyReason = new("lhota.enemy.waits", score, threshold); }
    }

    // ---------------------------------------------------------------- explanations for the UI
    /// <summary>Hours until arrival for a marching unit, or null.</summary>
    public Fix? Eta(TrainingUnit u)
    {
        if (u.Target == null) return null;
        Fix h = 0; string at = u.Node;
        if (u.Edge != null) { h = EdgeHours(P2.Footpaths.Find(p => p.Id == u.Edge)!) - u.Progress; at = EdgeEnd(u); }
        if (at != u.Target) { var p = March(at, u.Target, u.Side); if (p == null) return null; foreach (var s in p) h += EdgeHours(s.edge); }
        return h;
    }
}
