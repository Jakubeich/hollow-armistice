using HollowArmistice.Simulation.Core;

namespace HollowArmistice.Simulation.Training;

/// <summary>
/// "The bridge at Lhota". Daily rhythm: 06 dispatch, 18 arrival, 20 consumption, 22 construction, 23 report.
/// The second part (days 6-10) adds units and hourly battles, see TrainingSim.War.cs.
/// </summary>
public sealed partial class TrainingSim : IScenarioSim
{
    public const int DispatchHour = 6, ArrivalHour = 18, ConsumptionHour = 20, ConstructionHour = 22, ReportHour = 23;
    public const string Town = "hradek", Garrison = "sedlo", Depot = "brod", EnemyBase = "stran";

    public readonly TrainingScenarioDef Def;
    public TrainingState S;
    public string Kind => "training";
    public GameClock Clock => S.Clock;
    public bool Finished => S.Finished;
    public object StateObject => S;
    /// <summary>1-based day of the exercise.</summary>
    public int Day => (int)(S.Clock.Hour / 24) + 1;

    public TrainingSim(TrainingScenarioDef def, bool phaseTwo = false)
    {
        Def = def;
        S = new TrainingState
        {
            ScenarioId = def.ScenarioId,
            Clock = new(DateTime.ParseExact(def.StartDate, "yyyy-MM-dd", null)),
            Trust = def.InitialTrust,
            LastDay = def.DurationDays,
            Stock = Node(Depot).Stock,
            Reserve = Node(Garrison).LocalReserve,
        };
        foreach (var n in def.Nodes) S.Control[n.Id] = n.Type == "opponent" ? "enemy" : "player";
        S.Delivered[Town] = 0; S.Delivered[Garrison] = 0;
        if (phaseTwo && def.PhaseTwo != null) S.LastDay = def.PhaseTwo.LastDay;
        BeginDay();
    }

    public TrainingSim(TrainingScenarioDef def, TrainingState state) { Def = def; S = state; }
    public TrainingSim Clone() => new(Def, Json.Clone(S));

    public TrainingNodeDef Node(string id) => Def.Nodes.Find(n => n.Id == id) ?? throw new ArgumentException($"node {id}");

    // ---------------------------------------------------------------- commands
    public CommandResult Submit(Command c)
    {
        if (c.Sequence != 0 && c.Sequence <= S.LastSequence) return CommandResult.Fail("cmd.duplicate");
        if (S.Finished) return CommandResult.Fail("cmd.finished");
        var r = Apply(c);
        r.Sequence = c.Sequence;
        if (r.Ok)
        {
            c.ExecuteAtHour = S.Clock.Hour;
            S.LastSequence = Math.Max(S.LastSequence + (c.Sequence == 0 ? 1 : 0), c.Sequence);
            S.Applied.Add(c);
        }
        return r;
    }

    CommandResult Apply(Command c)
    {
        switch (c.Type)
        {
            case "SetPriority":
                {
                    string f = c.Str("first");
                    if (f != Town && f != Garrison) return CommandResult.Fail("cmd.unknown_target", f);
                    S.First = f;
                    return CommandResult.Success(new("lhota.priority_set", Node(f).Name));
                }
            case "StartProject":
                {
                    string id = c.Str("project");
                    int cost = id switch { "detour" => Def.Construction.DetourCost, "infirmary" => Def.Construction.InfirmaryCost, _ => 0 };
                    if (cost == 0) return CommandResult.Fail("cmd.unknown_project", id);
                    if (S.Completed.Contains(id) || S.WaitingForMorning.Contains(id)) return CommandResult.Fail("cmd.already_built");
                    if (S.Project != null) return CommandResult.Fail("cmd.no_crew");
                    S.Project = new() { Id = id, Cost = cost, StartedHour = S.Clock.Hour };
                    Log(0, new("lhota.project_started", "@project." + id), "pila");
                    return CommandResult.Success();
                }
            case "CancelProject":
                if (S.Project == null) return CommandResult.Fail("cmd.nothing_to_cancel");
                Log(1, new("lhota.project_cancelled", "@project." + S.Project.Id), "");
                S.Project = null;
                return CommandResult.Success();
            case "SetStockpile":
                if (!S.PhaseTwo) return CommandResult.Fail("lhota.only_phase_two");
                S.StockpileTarget = Math.Clamp(c.Int("amount"), 0, 20);
                return CommandResult.Success();
            case "OrderUnit": return OrderUnit(c);
            default: return CommandResult.Fail("cmd.unknown", c.Type);
        }
    }

    // ---------------------------------------------------------------- time
    public void Step()
    {
        if (S.Finished) return;
        int h = S.Clock.HourOfDay;
        if (h == DispatchHour) Dispatch();
        if (h == ArrivalHour) Arrive();
        if (h == ConsumptionHour) Consume();
        if (h == ConstructionHour) Construct();
        if (S.PhaseTwo) WarHour();
        if (h == ReportHour) EndDay();
        S.Clock.Hour++;
        if (!S.Finished && S.Clock.HourOfDay == 0) BeginDay();
        CheckBalance();
    }

    public void RunDays(int days) { long end = S.Clock.Hour + days * 24L; while (S.Clock.Hour < end && !S.Finished) Step(); }

    void BeginDay()
    {
        foreach (var id in S.WaitingForMorning)
        {
            S.Completed.Add(id);
            Log(0, new("lhota.project_ready", "@project." + id), id == "detour" ? "pila" : "lhota");
        }
        S.WaitingForMorning.Clear();
        S.Today = new() { Day = Day, BridgeCapacity = CapacityOn("bridge", Day) };
        if (Day == 3 && !S.PhaseTwo) Log(2, new("lhota.flood", S.Today.BridgeCapacity), "bridge");
        if (Day == Def.DurationDays + 1 && Def.PhaseTwo != null && S.LastDay > Def.DurationDays) BeginPhaseTwo();
    }

    public TrainingDay Today => S.Today;
    /// <summary>Starts the next day after the exercise was extended past its first end.</summary>
    public void Resume() { if (!S.Finished && S.Clock.HourOfDay == 0 && S.Today.Day != Day) BeginDay(); }

    // ---------------------------------------------------------------- network
    public IEnumerable<TrainingConnectionDef> Connections() =>
        Def.PhaseTwo != null && S.PhaseTwo ? Def.Connections.Concat(Def.PhaseTwo.ExtraConnections) : Def.Connections;

    public int CapacityOn(string id, int day)
    {
        var c = Connections().FirstOrDefault(x => x.Id == id);
        if (c == null) return 0;
        if (c.Requires != null && !S.Completed.Contains(c.Requires)) return 0;
        if (day < c.FromDay) return 0;
        if (Owner(c.From) != "player" || Owner(c.To) != "player") return 0;
        if (c.CapacityByDay != null)
            return day <= c.CapacityByDay.Length ? c.CapacityByDay[day - 1] : Def.PhaseTwo?.BridgeCapacity ?? c.CapacityByDay[^1];
        return c.Capacity;
    }
    public string Owner(string node) => S.Control[node];

    /// <summary>All simple paths, shortest first, ties by connection order.</summary>
    List<List<TrainingConnectionDef>> Paths(string from, string to)
    {
        var res = new List<List<TrainingConnectionDef>>();
        var cur = new List<TrainingConnectionDef>();
        void Go(string at)
        {
            if (at == to) { res.Add([.. cur]); return; }
            foreach (var c in Connections())
                if (c.From == at && !cur.Contains(c)) { cur.Add(c); Go(c.To); cur.RemoveAt(cur.Count - 1); }
        }
        Go(from);
        return res.Select((p, i) => (p, i)).OrderBy(t => t.p.Count).ThenBy(t => t.i).Select(t => t.p).ToList();
    }

    public sealed record Demand(string Node, string For, int Quantity);

    public List<Demand> DemandsInOrder()
    {
        var town = new Demand(Town, "town", Node(Town).DailyDemand);
        var list = new List<Demand>();
        if (!S.PhaseTwo)
        {
            var mil = new Demand(Garrison, "garrison", Node(Garrison).DailyDemand);
            return S.First == Town ? [town, mil] : [mil, town];
        }
        var units = S.Units.Where(u => u.Side == "player" && !u.Destroyed).OrderBy(u => u.Supply).ThenBy(u => u.Id, StringComparer.Ordinal)
            .Where(u => Owner(u.Node) == "player").Select(u => new Demand(u.Node, u.Id, u.DailySupply)).ToList();
        if (S.First == Town) { list.Add(town); list.AddRange(units); } else { list.AddRange(units); list.Add(town); }
        if (S.StockpileTarget > S.Reserve && Owner(Garrison) == "player") list.Add(new(Garrison, "reserve", S.StockpileTarget - S.Reserve));
        return list;
    }

    void Dispatch()
    {
        var residual = Connections().ToDictionary(c => c.Id, c => CapacityOn(c.Id, Day));
        S.Today.First = S.First;
        int entering = CapacityOn("bridge", Day) + Math.Min(CapacityOn("detour_a", Day), CapacityOn("detour_b", Day));
        S.Today.TotalCapacity = entering;
        foreach (var d in DemandsInOrder())
        {
            int need = d.Quantity;
            if (d.Node == Depot) { int q = Math.Min(need, S.Stock); if (q > 0) Send(d, q, []); continue; }
            foreach (var path in Paths(Depot, d.Node))
            {
                if (need == 0 || S.Stock == 0) break;
                int q = Math.Min(Math.Min(need, S.Stock), path.Min(c => residual[c.Id]));
                if (q <= 0) continue;
                foreach (var c in path) residual[c.Id] -= q;
                Send(d, q, path.Select(c => c.Id).ToArray());
                need -= q; S.Today.UsedCapacity += q;
            }
        }
    }

    void Send(Demand d, int q, string[] path)
    {
        S.Stock -= q;
        S.InTransit.Add(new() { Id = S.NextId++, To = d.Node, For = d.For, Quantity = q, Path = path, DepartHour = S.Clock.Hour, ArriveHour = S.Clock.Hour + ArrivalHour - DispatchHour });
    }

    void Arrive()
    {
        foreach (var s in S.InTransit)
        {
            if (Owner(s.To) != "player") { S.Stock += s.Quantity; Log(2, new("lhota.shipment_returned", s.Quantity, Node(s.To).Name), s.To); continue; }
            if (s.For == "town") S.Today.TownDelivered += s.Quantity;
            else if (s.For == "reserve") S.Reserve += s.Quantity;
            else
            {
                S.Today.MilitaryDelivered += s.Quantity;
                if (s.For != "garrison") Unit(s.For)!.OnHand += s.Quantity;
            }
            S.Delivered[s.For == "town" ? Town : Garrison] += s.Quantity;
        }
        S.InTransit.Clear();
    }

    void Consume()
    {
        var t = S.Today;
        t.TownDemand = Node(Town).DailyDemand;
        S.Consumed += t.TownDelivered;
        if (!S.PhaseTwo)
        {
            int need = Node(Garrison).DailyDemand;
            int take = Math.Min(S.Reserve, need - Math.Min(need, t.MilitaryDelivered));
            S.Reserve -= take;
            t.ReserveUsed = take; t.MilitaryDemand = need;
            t.Coverage = Fix.Ratio(t.MilitaryDelivered + take, need);
            S.Consumed += t.MilitaryDelivered + take;
            if (t.Coverage < Fix.FromDecimal(Def.Objectives.MinimumDailyMilitaryCoverage))
            {
                S.MilitaryReady = false;
                Log(3, new("lhota.garrison_short", t.MilitaryDelivered, need, take, Math.Max(0, t.TotalCapacity - t.UsedCapacity), t.TownDelivered), Garrison);
            }
            else if (take > 0)
                Log(1, new("lhota.garrison_reserve", t.MilitaryDelivered, need, take, Math.Max(0, t.TotalCapacity - t.UsedCapacity), t.TownDelivered), Garrison);
        }
        else ConsumeUnits();
        t.ReserveAfter = S.Reserve;
    }

    void Construct()
    {
        if (S.Project == null) return;
        S.Project.Work += Def.Construction.DailyWork * Def.Construction.Crews;
        if (S.Project.Work < S.Project.Cost) return;
        S.WaitingForMorning.Add(S.Project.Id);
        S.Today.Built = S.Project.Id;
        if (S.Project.Id == "infirmary") S.InfirmaryReadyHour = S.Clock.Hour + 2;
        S.Project = null;
    }

    void EndDay()
    {
        S.Today.StockAfter = S.Stock;
        S.Days.Add(S.Today);
        Log(0, new("lhota.day_report", S.Today.Day, S.Today.TownDelivered, S.Today.MilitaryDelivered, S.Stock, S.Reserve), "");
        if (S.Today.Day == Def.DurationDays) ResolvePhaseOne();
        if (S.Today.Day >= S.LastDay) Finish();
    }

    void ResolvePhaseOne()
    {
        S.TownPromiseResolved = true;
        S.TownPromiseKept = S.Delivered[Town] >= Def.Objectives.MinimumTownShipments;
        int d = S.TownPromiseKept ? Def.Objectives.TrustSuccess : Def.Objectives.TrustFailure;
        ChangeTrust(d, new(S.TownPromiseKept ? "lhota.promise_kept" : "lhota.promise_broken", S.Delivered[Town], Def.Objectives.MinimumTownShipments));
        S.PhaseOneSuccess = S.TownPromiseKept && S.MilitaryReady;
        Log(S.TownPromiseKept ? 0 : 3, new(S.TownPromiseKept ? "lhota.promise_kept" : "lhota.promise_broken", S.Delivered[Town], Def.Objectives.MinimumTownShipments), Town);
    }

    void Finish()
    {
        if (!S.PhaseTwo) S.Success = S.PhaseOneSuccess;
        else
        {
            bool held = Owner(Garrison) == "player";
            ChangeTrust(held ? 6 : -10, new(held ? "lhota.held" : "lhota.lost"));
            Log(held ? 0 : 3, new(held ? "lhota.held" : "lhota.lost"), Garrison);
            CloseBattles();
            S.Success = held;
        }
        S.Finished = true;
    }

    void ChangeTrust(int d, Msg cause)
    {
        S.Changes.Add(new() { Hour = S.Clock.Hour, Subject = "government", Field = "trust", Old = S.Trust, New = Math.Clamp(S.Trust + d, 0, 100), Cause = cause });
        S.Trust = Math.Clamp(S.Trust + d, 0, 100);
    }

    void Log(int level, Msg m, string focus) => S.Log.Add(new() { Hour = S.Clock.Hour, Level = level, Text = m, Focus = focus });

    /// <summary>Initial stock + arrivals must equal stock + reserve + in transit + carried + consumed.</summary>
    public void CheckBalance()
    {
        int have = S.Stock + S.Reserve + S.InTransit.Sum(s => s.Quantity) + S.Consumed
                 + S.Units.Where(u => u.Side == "player").Sum(u => u.OnHand)
                 + (S.PhaseTwo || S.Clock.HourOfDay is <= ArrivalHour or > ConsumptionHour ? 0 : S.Today.TownDelivered + S.Today.MilitaryDelivered)
                 + (S.PhaseTwo && S.Clock.HourOfDay is > ArrivalHour and <= ConsumptionHour ? S.Today.TownDelivered : 0);
        int start = Node(Depot).Stock + Node(Garrison).LocalReserve + S.Arrived;
        if (have != start) throw new InvalidOperationException($"Shipment balance broken at hour {S.Clock.Hour}: {have} != {start}");
    }

    /// <summary>Runs a copy with extra commands and returns it; the live state is untouched.</summary>
    public TrainingSim Preview(int days, params Command[] commands)
    {
        var c = Clone();
        foreach (var cmd in commands) c.Submit(cmd);
        c.RunDays(days);
        return c;
    }
}
