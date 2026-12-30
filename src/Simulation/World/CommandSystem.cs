using System.Text.Json;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Diplomacy;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Rules;

namespace HollowArmistice.Simulation.World;

/// <summary>
/// The single entrance for players, network and tools. A command is validated against the current state, executed at the start of the hour
/// and written to the history, so that a game can be replayed from its beginning.
/// </summary>
public sealed class CommandSystem
{
    readonly WorldSim w; WorldState S => w.S;
    readonly Dictionary<string, Func<Country, Command, string>> run = [];
    /// <summary>Which area of government a command belongs to; roles of a shared state are limited to some of them.</summary>
    public static readonly Dictionary<string, string> Area = [];
    public static readonly string[] Areas = ["politics", "diplomacy", "economy", "army", "air", "navy"];
    public IEnumerable<string> Types => run.Keys;
    Msg? detail;

    public CommandSystem(WorldSim sim)
    {
        w = sim;
        void On(string area, string type, Func<Country, Command, string> f) { run[type] = f; lock (Area) Area[type] = area; }
        // state
        On("economy", "budget", (c, k) => { int v = k.Int("value", -1); if (v is < 0 or > 1000) return "cmd.value"; switch (k.Str("item")) { case "tax": c.TaxRate = v; break; case "social": c.SocialRate = v; break; case "research": c.ResearchRate = v; break; case "upkeep": c.UpkeepRate = Math.Max(400, v); break; default: return "cmd.value"; } return ""; });
        On("economy", "priority", (c, k) => { var p = k.Ints("order"); if (p.Length != 7 || p.Distinct().Count() != 7 || p.Any(x => x is < 0 or > 6)) return "cmd.value"; c.Priority = p; return ""; });
        On("economy", "civil_share", (c, k) => { int v = k.Int("value", -1); if (v is < 0 or > 900) return "cmd.value"; c.CivilShare = v; return ""; });
        On("economy", "reserve_days", (c, k) => { int v = k.Int("value", -1); if (v is < 5 or > 90) return "cmd.value"; c.ReserveDays = v; return ""; });
        On("politics", "law", (c, k) => w.Politics.Pass(c, k.Str("law")));
        On("politics", "appoint", (c, k) => w.Politics.Appoint(c, k.Str("post"), k.Int("candidate", -1)));
        On("politics", "goals", (c, k) => w.Score.Choose(c, k.Ints("ids")));
        On("politics", "promise", Promise);
        On("politics", "event", (c, k) => { var e = S.Events.Find(x => x.Id == k.Int("id")); if (e == null || e.Country != c.Id) return "event.gone"; return w.Events.Answer(e.Id, k.Int("option", -1)); });
        On("politics", "mobilise", (c, k) => { int v = k.Int("value", -1); if (v is not (0 or 500 or 1000)) return "cmd.value"; if (v > c.Mobilised) { if (c.I(Ind.Influence) < 60) return "err.influence"; w.Shift(c, Ind.Influence, -60, new("cause.mobilise")); foreach (int r in w.RegionsOf[c.Id].SelectMany(r => w.Map.Regions[r].Neighbours)) { int o = S.Regions[r].Admin; if (o >= 0 && o != c.Id && !w.Allied(o, c.Id)) w.Diplomacy.Remember(o, c.Id, "mobilise", -20, 6); } } c.Mobilised = v; w.Log("army", 2, new("log.mobilise", "$" + c.Tag, v / 10), c.Id); return ""; });
        On("politics", "delegate", (c, k) => { int v = k.Int("mask", -1); if (v is < 0 or > 1023) return "cmd.value"; c.Delegation = v; var l = k.Ints("limits"); if (l.Length == c.DelegationLimits.Length && l.All(x => x is >= 0 and <= 1000)) c.DelegationLimits = l; return ""; });
        // industry
        On("economy", "line_product", (c, k) => { var l = Line(c, k); if (l == null) return "line.unknown"; int p = k.Int("product", -1); if ((uint)p >= w.Rules.Products.Length || w.Rules.Products[p].Plant != l.Plant) return "line.wrong_plant"; return SetProduct(c, l, p); });
        On("economy", "line_priority", (c, k) => { var l = Line(c, k); if (l == null) return "line.unknown"; int i = S.Lines.IndexOf(l), to = k.Int("dir") < 0 ? -1 : 1; for (int j = i + to; j >= 0 && j < S.Lines.Count; j += to) if (S.Lines[j].Country == c.Id) { (S.Lines[i], S.Lines[j]) = (S.Lines[j], S.Lines[i]); return ""; } return ""; });
        On("economy", "build", (c, k) => { if (!Bld_(k, out var b) || !Region(k, "region", out int r)) return "cmd.value"; int n = Math.Clamp(k.Int("count", 1), 1, 5); string e = ""; for (int i = 0; i < n; i++) if (w.Economy.Start(c, r, b, false, out e) == null) return i == 0 ? e : ""; return ""; });
        On("economy", "repair", (c, k) => { if (!Bld_(k, out var b) || !Region(k, "region", out int r)) return "cmd.value"; w.Economy.Start(c, r, b, true, out var e); return e; });
        On("economy", "evacuate", (c, k) => Bld_(k, out var b) && Region(k, "region", out int r) ? w.Economy.Evacuate(c, r, b) : "cmd.value");
        On("economy", "project", (c, k) => { var p = S.Projects.Find(x => x.Id == k.Int("id") && x.Country == c.Id); if (p == null) return "build.unknown"; int i = S.Projects.IndexOf(p); switch (k.Str("action")) { case "cancel": w.Economy.Cancel(p); break; case "pause": p.Paused = !p.Paused; break; case "crews": p.Crews = Math.Clamp(k.Int("value", 1), 1, 5); break; case "top": S.Projects.RemoveAt(i); S.Projects.Insert(0, p); break; case "up": case "down": { int d = k.Str("action") == "up" ? -1 : 1; for (int j = i + d; j >= 0 && j < S.Projects.Count; j += d) if (S.Projects[j].Country == c.Id) { (S.Projects[i], S.Projects[j]) = (S.Projects[j], S.Projects[i]); break; } break; } default: return "cmd.value"; } return ""; });
        On("economy", "research_start", (c, k) => { int t = k.Int("tech", -1); var e = w.Research.CanStart(c, t); if (e != "") return e; c.Research.Add(new ResearchJob { Tech = t, Started = w.Hour }); return ""; });
        On("economy", "research_cancel", (c, k) => c.Research.RemoveAll(j => j.Tech == k.Int("tech", -1)) > 0 ? "" : "research.unknown");
        On("economy", "design_create", DesignCreate);
        On("economy", "design_use", (c, k) => { int g = k.Int("good"); if (g < (int)Good.SmallArms || g >= WorldRules.G) return "cmd.value"; return UseDesign(c, g, k.Int("design")); });
        On("economy", "vehicle_design", (c, k) => { if (w.Bureau.Frame(k.Str("frame")) is not { } f) return "cmd.value"; int role = f.Plane ? f.Role : k.Int("role"); var e = w.Bureau.Create(c, f, role, Clean(k.Str("name")), k.Str("modules").Split(','), k.Int("armour"), k.Int("engine"), k.Int("from"), out int id); if (e != "") return e; if (k.Bool("use") && role == 0) UseDesign(c, (int)f.Good, id); detail = new("design.created", id); return ""; });
        On("economy", "design_retire", (c, k) => { var d = c.Designs.Find(x => x.Id == k.Int("id")); if (d == null) return "design.unknown"; d.Retired = true; if (c.ActiveDesign[(int)d.Good] == d.Id) c.ActiveDesign[(int)d.Good] = 0; foreach (var l in S.Lines) if (l.Country == c.Id && l.Design == d.Id) l.Design = 0; return ""; });
        // every line can build a design of its own, for instance tank destroyers beside tanks
        On("economy", "line_design", (c, k) => { var l = Line(c, k); if (l == null) return "line.unknown"; int id = k.Int("design"); if (id != 0 && (c.Designs.Find(d => d.Id == id) is not { Retired: false } d || d.Good != w.Rules.Products[l.Product].Good)) return "design.unknown"; if (l.Design == id) return ""; l.Design = id; l.Experience = Economy.ProductionMath.Retool(l.Experience, true); l.Work = 0; return ""; });
        // army
        On("army", "template_save", TemplateSave);
        On("army", "template_delete", (c, k) => { var t = c.Templates.Find(x => x.Id == k.Int("id")); if (t == null) return "template.unknown"; if (S.Divisions.Any(d => d.Country == c.Id && d.Template == t.Id)) return "template.in_use"; if (c.Templates.Count <= 1) return "template.last"; c.Templates.Remove(t); w.Land.TemplateChanged(c.Id); return ""; });
        On("army", "raise", (c, k) => { if (!Region(k, "region", out int r) || !c.Templates.Any(t => t.Id == k.Int("template"))) return "cmd.value"; int n = Math.Clamp(k.Int("count", 1), 1, 10), ok = 0; for (int i = 0; i < n; i++) if (w.Land.Raise(c, k.Int("template"), r, DivisionName(c, c.Templates.Find(t => t.Id == k.Int("template")))) != null) ok++; return ok == 0 && S.Regions[r].Admin == c.Id && w.Land.SpecialOver(c, c.Templates.Find(t => t.Id == k.Int("template"))) ? "train.special" : ok == 0 ? S.Regions[r].Admin != c.Id ? "build.not_yours" : "army.no_recruits" : ""; });
        On("army", "deploy", (c, k) => Each(c, k, d => { if (d.Mode != DivMode.Training) return "army.not_training"; if (w.Land.EquipmentRatio(d) < 300 || d.Training < 200) return "army.not_ready"; w.Land.Deploy(d); return ""; }));
        On("army", "disband", (c, k) => Each(c, k, d => { if (d.Mode is DivMode.Embark or DivMode.Sail or DivMode.Attack || w.Hour - d.LastFight < 24) return "army.busy"; w.Land.Disband(d); return ""; }));
        On("army", "move", (c, k) => { int t = k.Int("sector", -1); if ((uint)t >= w.Map.SectorCount) return "cmd.value"; bool rail = k.Bool("rail"); if (k.Bool("append")) return Each(c, k, d => { d.Manual = true; return w.Land.Append(d, t, k.Bool("attack")); }); return Each(c, k, d => { d.Manual = true; var e = w.Land.Order(d, t, rail, k.Bool("attack")); if (e is "order.no_rail" or "order.rail_full" && k.Bool("fallback")) e = w.Land.Order(d, t, false, k.Bool("attack")); return e; }); });
        On("army", "support", (c, k) => { int t = k.Int("sector", -1); if ((uint)t >= w.Map.SectorCount) return "cmd.value"; return Each(c, k, d => { d.Manual = true; return w.Land.Support(d, t); }); });
        On("army", "consolidate", (c, k) => { int n = w.Land.Consolidate(Divs(c, k)); if (n == 0) return "army.nothing_to_join"; detail = new("army.joined", n); return ""; });
        On("army", "plan", PlanCommand);
        On("army", "recruit_line", RecruitCommand);
        On("army", "hire", (c, k) => { var e = w.Plans.Hire(c, k.Str("branch", "land"), out int id); if (e == "") detail = new("army.hired", id); return e; });
        On("army", "tactic", (c, k) => { string t = k.Str("tactic"); if (t != "" && Tactics.Find(t) is not { Phase: "" }) return "cmd.value"; int id = k.Int("id", -1); if (id < 0) { c.Tactic = t; return ""; } var m = c.Commanders.Find(x => x.Id == id && x.Branch == "land"); if (m == null) return "army.no_commander"; m.Tactic = t; return ""; });
        On("navy", "ship_design", (c, k) => { int cls = k.Int("class", -1); if (cls < 0 || cls >= (int)ShipClass.Transport) return "cmd.value"; var e = w.Yards.Create(c, (ShipClass)cls, Clean(k.Str("name")), k.Str("modules").Split(','), k.Int("from"), out int id); if (e == "") { if (k.Bool("use")) c.ActiveShip[cls] = id; detail = new("design.created", id); } return e; });
        On("navy", "ship_use", (c, k) => { int cls = k.Int("class", -1), id = k.Int("id"); if (cls < 0 || cls >= (int)ShipClass.Transport) return "cmd.value"; if (id != 0 && !c.ShipDesigns.Any(d => d.Id == id && (int)d.Class == cls && !d.Retired)) return "design.unknown"; c.ActiveShip[cls] = id; return ""; });
        On("navy", "ship_retire", (c, k) => { var d = c.ShipDesigns.Find(x => x.Id == k.Int("id")); if (d == null) return "design.unknown"; d.Retired = true; if (c.ActiveShip[(int)d.Class] == d.Id) c.ActiveShip[(int)d.Class] = 0; return ""; });
        On("navy", "ship_refit", (c, k) => { var ids = k.Ints("ships").ToHashSet(); return w.Yards.Refit(c, [.. S.Ships.Where(s => s.Country == c.Id && ids.Contains(s.Id))], k.Int("design")); });
        On("army", "officer", (c, k) => { var d = S.Divisions.Find(x => x.Id == k.Int("unit", -1) && x.Country == c.Id); if (d == null) return "army.unknown"; var e = w.Officers.Promote(c, d, out int id); if (e == "") detail = new("army.hired", id); return e; });
        On("army", "medal", (c, k) => { var d = S.Divisions.Find(x => x.Id == k.Int("unit", -1) && x.Country == c.Id); return d == null ? "army.unknown" : w.Officers.Award(c, d, k.Int("hour", -1), k.Int("place", -1), k.Int("medal", -1)); });
        On("army", "talent", (c, k) => { var m = c.Commanders.Find(x => x.Id == k.Int("id")); return m == null ? "army.no_commander" : w.Plans.Teach(m, k.Str("talent")); });
        On("army", "promote", (c, k) => { var m = c.Commanders.Find(x => x.Id == k.Int("id")); return m == null ? "army.no_commander" : w.Plans.Promote(c, m); });
        On("navy", "fleet", FleetCommand);
        On("navy", "force_rules", (c, k) => { var f = Force(c, k); if (f == null) return "navy.unknown"; if (k.Str("engage") != "") f.Engage = Math.Clamp(k.Int("engage"), 0, 1300); if (k.Str("repair") != "") f.Repair = Math.Clamp(k.Int("repair"), 0, 900); if (k.Str("reinforce") != "") f.Reinforce = k.Bool("reinforce"); return ""; });
        On("air", "wing_split", (c, k) => Wings(c, k, a => { if (a.Planes < 2) return "air.small"; if (a.ArriveAt > w.Hour) return "air.in_transfer"; var b = w.Air.Raise(c, a.Type, a.Base, WingName(c, a.Type), a.Role); if (b == null) return "air.no_field"; int n = a.Planes / 2, m = a.Ready / 2, q = a.Crews / 2; a.Planes -= n; a.Ready -= m; a.Crews -= q; b.Planes = n; b.Ready = m; b.Crews = q; b.Max = Math.Max(10, a.Max / 2); a.Max = Math.Max(10, a.Max - b.Max); b.Exp = a.Exp; b.Fatigue = a.Fatigue; b.Morale = a.Morale; b.Mission = a.Mission; b.Target = a.Target; b.SeaTarget = a.SeaTarget; b.Set = a.Set; b.Manual = true; return ""; }));
        On("air", "wing_merge", (c, k) => { var l = k.Ints("units").Distinct().Select(i => w.WingById.GetValueOrDefault(i)).Where(a => a != null && a.Country == c.Id).Select(a => a!).ToList(); if (l.Count < 2) return "air.unknown"; var a = l[0]; if (l.Any(x => x.Type != a.Type || x.Role != a.Role || x.Base != a.Base || x.ArriveAt > w.Hour)) return "air.not_together"; if (l.Sum(x => x.Max) > 500) return "air.too_big"; int all = Math.Max(1, l.Sum(x => x.Planes)); a.Exp = l.Sum(x => x.Exp * x.Planes) / all; foreach (var x in l.Skip(1)) { a.Planes += x.Planes; a.Ready += x.Ready; a.Crews += x.Crews; a.Max += x.Max; a.Lost += x.Lost; S.Wings.Remove(x); w.WingById.Remove(x.Id); } return ""; });
        On("air", "wing_refill", (c, k) => { int v = k.Int("value"); if (v is < 0 or > 2) return "cmd.value"; return Wings(c, k, a => { a.Refill = v; return ""; }); });
        On("army", "stop", (c, k) => Each(c, k, d => { w.Land.Stop(d); return ""; }));
        On("army", "release", (c, k) => Each(c, k, d => { d.Manual = false; return ""; }));
        On("army", "set_template", (c, k) => c.Templates.Any(t => t.Id == k.Int("template")) ? Each(c, k, d => { int less = LandSystem.SpecialOf(w.TemplateIndex[c.Id][d.Template]), more = LandSystem.SpecialOf(w.TemplateIndex[c.Id][k.Int("template")]); if (more > less) { var (have, max) = w.Land.Special(c); if (have + more - less > max) return "train.special"; } d.Template = k.Int("template"); d.Training = Math.Max(200, d.Training - 150); return ""; }) : "template.unknown");
        On("army", "rename", (c, k) => { var n = Clean(k.Str("name")); if (n == "") return "cmd.value"; return Each(c, k, d => { d.Name = n; return ""; }); });
        On("army", "army", ArmyCommand);
        On("army", "embark", (c, k) => { var l = Divs(c, k); int r = k.Int("region", -1), s = k.Int("sector", -1); if (r >= w.R || s >= w.Map.SectorCount) return "cmd.value"; return w.Navy.Embark(c, l, r, s); });
        On("army", "operation", OperationCommand);
        // air
        On("air", "wing_raise", (c, k) => { int g = k.Int("good"); if (g < (int)Good.Fighters || g > (int)Good.ReconPlanes || !Region(k, "region", out int r)) return "cmd.value"; int role = k.Int("role"); if (role < 0 || role >= w.Bureau.RoleCount((Good)g)) return "cmd.value"; return w.Air.Raise(c, (Good)g, r, WingName(c, (Good)g), role) == null ? "air.no_field" : ""; });
        On("air", "wing_mission", (c, k) => Wings(c, k, a => { var m = (AirMission)k.Int("mission"); if (!Enum.IsDefined(m)) return "cmd.value"; int t = k.Int("target", -1); bool sea = k.Bool("sea"); if (t >= (sea ? w.Map.Seas.Length : w.R)) return "cmd.value"; var e = w.Air.CanAssign(a, m, t, sea); if (e != "") return e; a.Mission = m; a.Target = sea ? t : w.Map.AirHub(t); a.SeaTarget = sea; a.Manual = true; a.Set = 0; return ""; }));
        // several missions at once: the wing flies those that make sense in its region
        On("air", "wing_missions", (c, k) => Wings(c, k, a => { var l = k.Ints("missions").Distinct().Where(m => Enum.IsDefined((AirMission)m) && m is > 0 and < 31).Select(m => (AirMission)m).Where(m => m is not (AirMission.Transfer or AirMission.Training)).ToList(); a.Manual = true; if (l.Count == 0) { a.Mission = AirMission.Rest; a.Set = 0; a.Target = -1; return ""; } int t = k.Int("target", -1); bool sea = k.Bool("sea"); if (t >= (sea ? w.Map.Seas.Length : w.R)) return "cmd.value"; string first = "air.wrong_type"; int mask = 0; var main = AirMission.Rest; foreach (var m in l) { var e = w.Air.CanAssign(a, m, t, sea); if (e != "") { if (e != "air.wrong_type") first = e; continue; } mask |= 1 << (int)m; if (main == AirMission.Rest) main = m; } if (mask == 0) return first; a.Mission = main; a.Set = (mask & mask - 1) == 0 ? 0 : mask; a.Target = sea ? t : w.Map.AirHub(t); a.SeaTarget = sea; return ""; }));
        On("air", "wing_transfer", (c, k) => Region(k, "region", out int r) ? Wings(c, k, a => { a.Manual = true; return w.Air.Transfer(a, r); }) : "cmd.value");
        On("air", "wing_size", (c, k) => { int v = k.Int("value"); if (v is < 10 or > 200) return "cmd.value"; return Wings(c, k, a => { a.Max = v; if (a.Planes > v) { w.Stock(a.Base, a.Type) += (a.Planes - v) * 1000L; a.Planes = v; a.Ready = Math.Min(a.Ready, v); } return ""; }); });
        On("air", "wing_disband", (c, k) => Wings(c, k, a => { w.Stock(a.Base, a.Type) += a.Planes * 1000L; long men = Math.Min(c.Active, a.Crews * 5L); c.Active -= men; c.Recruits += men; S.Wings.Remove(a); w.WingById.Remove(a.Id); return ""; }));
        // navy
        On("navy", "force_mission", (c, k) => { var f = Force(c, k); var m = (NavalMission)k.Int("mission"); if (f == null || !Enum.IsDefined(m)) return "navy.unknown"; f.Manual = true; if (k.Str("engage") != "") f.Engage = Math.Clamp(k.Int("engage"), 0, 1300); if (m == NavalMission.Port && k.Int("port", -1) is >= 0 and var home) return home < w.R ? w.Navy.Rebase(f, home) : "cmd.value"; int z = k.Int("zone", -1); if (z < 0 && Navy.NavySystem.AtSea(m)) return w.Navy.Assign(f, m); return w.Navy.Order(f, m, z); });
        On("navy", "force_split", (c, k) => { var f = Force(c, k); if (f == null) return "navy.unknown"; var ids = k.Ints("ships").ToHashSet(); var l = w.Navy.Ships(f).Where(s => ids.Contains(s.Id)).ToList(); if (l.Count == 0 || l.Count == w.Navy.Ships(f).Count) return "navy.empty"; var n = w.Navy.NewForce(c, f.Port, Clean(k.Str("name"))); n.Fleet = f.Fleet >= 0 && S.Forces.Count(x => x.Fleet == f.Fleet) <= Navy.NavySystem.FleetLimit ? f.Fleet : -1; n.Engage = f.Engage; n.Repair = f.Repair; n.Manual = true; n.Fuel = f.Fuel; if (f.Port < 0) { n.Zone = f.Zone; n.Mission = f.Mission; n.Target = f.Target; n.Path = [.. f.Path]; n.NextHour = f.NextHour; n.DropPort = f.DropPort; n.Since = f.Since; } n.Home = f.Home; foreach (var s in l) s.Force = n.Id; w.Navy.Touch(); return ""; });
        On("navy", "force_merge", (c, k) => { var a = Force(c, k); var b = S.Forces.Find(x => x.Id == k.Int("into") && x.Country == c.Id); if (a == null || b == null || a == b) return "navy.unknown"; if (a.Port != b.Port || a.Port < 0 && a.Zone != b.Zone || a.Cargo.Length > 0) return "navy.not_together"; foreach (var s in w.Navy.Ships(a)) s.Force = b.Id; b.Fuel = Math.Min(a.Fuel, b.Fuel); S.Forces.Remove(a); w.ForceById.Remove(a.Id); w.Navy.Touch(); return ""; });
        On("navy", "force_rename", (c, k) => { var f = Force(c, k); var n = Clean(k.Str("name")); if (f == null || n == "") return "cmd.value"; f.Name = n; return ""; });
        // diplomacy
        On("diplomacy", "offer", MakeOffer);
        On("diplomacy", "offer_answer", (c, k) => { var o = S.Offers.Find(x => x.Id == k.Int("id")); if (o == null || o.To != c.Id || o.State != OfferState.Open) return "offer.gone"; if (k.Bool("accept")) { if (o.Kind == "peace") { var e = w.War.Check(o.Terms); if (e != "") return e; } w.Diplomacy.Accept(o); } else w.Diplomacy.Reject(o); return ""; });
        On("diplomacy", "act", (c, k) => Target(c, k) is { } b ? w.Diplomacy.Act(c, b, k.Str("act")) : "offer.gone");
        On("diplomacy", "treaty_cancel", (c, k) => S.Treaties.Find(t => t.Id == k.Int("id")) is { } t ? w.Diplomacy.Cancel(c, t) : "offer.no_treaty");
        On("diplomacy", "declare_war", (c, k) => { if (Target(c, k) is not { } b) return "offer.gone"; if (!w.War.CanDeclare(c, b, out var e)) return e; var kind = k.Str("goal", "regions"); var rs = k.Ints("regions").Where(r => (uint)r < w.R && S.Regions[r].Owner == b.Id).ToArray(); var goals = kind == "regions" && rs.Length == 0 ? new List<WarGoal>() : [new WarGoal { By = c.Id, Against = b.Id, Kind = kind is "annex" or "puppet" ? kind : "regions", Regions = rs }]; w.War.Declare(c, b, "player", goals); return ""; });
        On("diplomacy", "alliance", AllianceCommand);
        On("diplomacy", "conference", (c, k) => { var x = S.Wars.Find(q => q.Id == k.Int("war") && q.Result == "conference"); if (x == null) return "peace.no_war"; var terms = Terms(k); if (terms == null) return "cmd.value"; var e = w.War.Check(terms); if (e != "") return e; /* winners dispose of land held by either side of the finished war and of everything their own draft contains, never of land held by an outsider */ var sides = x.A.Members.Concat(x.D.Members).Concat(x.A.Out).Concat(x.D.Out).ToHashSet(); var draft = w.War.Draft(x).SelectMany(t => t.Regions).ToHashSet();
            foreach (var t in terms) if (t.Kind is "cede" or "release" && t.Regions.Any(r => S.Regions[r].Admin is >= 0 and var h && h != c.Id && !sides.Contains(h) && !w.Allied(c.Id, h) && !draft.Contains(r))) return "peace.not_held"; S.Events.RemoveAll(v => v.Event == "sys_conference" && v.Region == x.Id); x.Result = "settle"; w.War.Execute(new PeaceDeal { Id = w.Id(), War = x.Id, Hour = w.Hour, Terms = terms }, x); return ""; });
    }

    // ---------------------------------------------------------------- execution
    public CommandResult Submit(Command k)
    {
        w.Complete(); if (k.Schema != 1) return CommandResult.Fail("cmd.schema"); if (k.Sequence > 0) { if (S.LastSequence.TryGetValue(k.Player, out long last) && k.Sequence <= last) return CommandResult.Fail("cmd.old"); }
        if (k.ExecuteAtHour > w.Hour) { if (S.Queue.Count > 5000) return CommandResult.Fail("cmd.queue"); S.Queue.Add(k); if (k.Sequence > 0) S.LastSequence[k.Player] = k.Sequence; return CommandResult.Success(new("cmd.queued")); }
        return Execute(k);
    }
    /// <summary>Applies a recorded command again; its number was already checked when it was given.</summary>
    public void Repeat(Command k) { if (k.Type == "control") { if (w.Tag(k.Country) is { } c) w.SetHuman(c, k.Str("on") == "1", k.Str("difficulty")); } else Execute(k); }
    CommandResult Execute(Command k)
    {
        var c = w.Tag(k.Country); if (c == null) return CommandResult.Fail("cmd.country"); if (!c.HumanControlled && k.Player != "script") return CommandResult.Fail("cmd.not_yours"); if (!c.Alive) return CommandResult.Fail("offer.gone"); if (!run.TryGetValue(k.Type, out var f)) return CommandResult.Fail("cmd.unknown"); detail = null; k.ExecuteAtHour = w.Hour; string e;
        try { e = f(c, k); } catch (Exception x) when (x is FormatException or IndexOutOfRangeException or ArgumentException or KeyNotFoundException or JsonException) { e = "cmd.value"; }
        if (k.Sequence > 0) S.LastSequence[k.Player] = k.Sequence; if (e != "") return new CommandResult { Ok = false, Reason = detail ?? new(e), Sequence = k.Sequence };
        // the history keeps only accepted commands; replay applies them at the same hour in the same order
        if (!w.Previewing) S.History.Add(k); if (w.ControlChanged && k.Type is "conference") { } return new CommandResult { Ok = true, Reason = detail ?? new("ok"), Sequence = k.Sequence };
    }
    public void RunQueue() { for (int i = 0; i < S.Queue.Count; i++) if (S.Queue[i].ExecuteAtHour <= w.Hour) { var k = S.Queue[i]; S.Queue.RemoveAt(i--); var r = Execute(k); if (!r.Ok) w.Log("command", 2, new("log.command_failed", "@cmdname." + k.Type, "@" + r.Reason.Key), w.Tag(k.Country)?.Id ?? -1); } }

    // ---------------------------------------------------------------- helpers
    Line? Line(Country c, Command k) => S.Lines.Find(l => l.Id == k.Int("id") && l.Country == c.Id);
    static bool Bld_(Command k, out Bld b) => Enum.TryParse(k.Str("building"), out b) && b < Bld.Count;
    bool Region(Command k, string key, out int r) { r = k.Int(key, -1); return (uint)r < w.R; }
    Country? Target(Country c, Command k) => w.Tag(k.Str("to")) is { } b && b != c ? b : null;
    TaskForce? Force(Country c, Command k) => S.Forces.Find(f => f.Id == k.Int("id") && f.Country == c.Id);
    static string Clean(string s) { s = new string([.. s.Where(ch => !char.IsControl(ch) && ch is not ('<' or '>' or '[' or ']'))]).Trim(); return s.Length > 40 ? s[..40] : s; }
    List<Division> Divs(Country c, Command k) { var l = new List<Division>(); foreach (int id in k.Ints("units").Distinct()) if (w.DivById.TryGetValue(id, out var d) && d.Country == c.Id) l.Add(d); return l; }
    string Each(Country c, Command k, Func<Division, string> f) { var l = Divs(c, k); if (l.Count == 0) return "op.no_units"; string first = ""; int ok = 0; foreach (var d in l) { var e = f(d); if (e == "") ok++; else if (first == "") first = e; } if (ok == 0) return first; if (first != "") detail = new("cmd.partly", ok, l.Count, "@" + first); return ""; }
    string Wings(Country c, Command k, Func<AirWing, string> f) { string first = ""; int ok = 0; foreach (int id in k.Ints("units")) if (w.WingById.TryGetValue(id, out var a) && a.Country == c.Id) { var e = f(a); if (e == "") ok++; else first = e; } return ok > 0 ? "" : first == "" ? "air.unknown" : first; }
    /// <summary>The design built by all lines of the goods that have no design of their own.</summary>
    string UseDesign(Country c, int g, int id)
    {
        if (id != 0) { if (c.Designs.Find(d => d.Id == id) is not { Retired: false } x || (int)x.Good != g) return "design.unknown"; if (x.Role != 0) return "bureau.side"; } if (c.ActiveDesign[g] == id) return ""; c.ActiveDesign[g] = id;
        foreach (var l in S.Lines) if (l.Country == c.Id && l.Design == 0 && (int)w.Rules.Products[l.Product].Good == g) { l.Experience = Economy.ProductionMath.Retool(l.Experience, true); l.Work = 0; } return "";
    }
    public string SetProduct(Country c, Line l, int p)
    {
        if (l.Product == p) return ""; var n = w.Rules.Products[p]; if (!w.HasTech(c, n.Tech)) return "line.tech"; if (n.Tech == "" && n.Ship == ShipClass.Battleship && w.Now.Year < 1936) return "line.tech"; l.Experience = Economy.ProductionMath.Retool(l.Experience, w.Rules.Products[l.Product].Family == n.Family && n.Family != ""); l.Product = p; l.Design = 0; l.Work = 0; l.Started = false; l.Blocked = ""; l.SinceHour = w.Hour; return "";
    }
    /// <summary>Names keep the kind and the next free number ("@div.infantry|12"), so the client can show them in any language.</summary>
    public string DivisionName(Country c, Template? t = null)
    {
        t ??= c.Templates[0]; var s = w.Land.Stats(c.Id, t.Id); int Of(Bat b) => t.Line[(int)b]; string kind = Enumerable.Range(0, t.Line.Length).Any(b => t.Line[b] > 0 && TemplateStats.GroupOf((Bat)b) == 2) ? "armoured" : Of(Bat.Motorized) + Of(Bat.Mechanized) >= 3 ? "motorized" : Of(Bat.Mountain) >= 3 ? "mountain" : Of(Bat.Marine) >= 3 ? "marine" : Of(Bat.Airborne) >= 3 ? "airborne" : Of(Bat.Cavalry) >= 3 ? "cavalry" : Of(Bat.Garrison) >= 3 ? "garrison" : "infantry"; _ = s;
        return Next("@div." + kind, S.Divisions.Where(d => d.Country == c.Id).Select(d => d.Name));
    }
    static string Next(string head, IEnumerable<string> names) { int max = 0; foreach (var n in names) if (n.StartsWith(head + "|") && int.TryParse(n[(head.Length + 1)..], out int k)) max = Math.Max(max, k); return $"{head}|{max + 1}"; }
    public string WingName(Country c, Good g) => Next("@wing." + g, S.Wings.Where(a => a.Country == c.Id).Select(a => a.Name));
    public string ForceName(Country c) => Next("@fleet.new", S.Forces.Where(a => a.Country == c.Id).Select(a => a.Name));

    string Promise(Country c, Command k)
    {
        var p = S.Promises.Find(x => x.Id == k.Int("id") && x.Country == c.Id); if (p == null) return "promise.closed"; switch (k.Str("action")) { case "agree": return w.Promises.Agree(c, p); case "decline": return w.Promises.Decline(c, p); case "negotiate": return w.Promises.Negotiate(c, p, k.Long("amount", p.Amount), k.Int("days")) is "promise.refused_change" ? Refused() : ""; default: return "cmd.value"; }
        string Refused() { detail = new("promise.refused_change"); return ""; }
    }
    /// <summary>A variant spends the points allowed by technology; every gain has its price, weight or consumption.</summary>
    public static Design Compute(Good g, string name, int[] pts)
    {
        var d = new Design { Good = g, Name = name, Points = pts }; int a = pts[0], p = pts[1], m = pts[2], r = pts[3], n = pts[4], s = pts[5]; d.Attack = 1000 + 60 * a - 10 * p; d.Protection = 1000 + 60 * p - 10 * r; d.Mobility = 1000 + 50 * m - 25 * p - 15 * a; d.Range = 1000 + 80 * r - 15 * a; d.Reliability = Math.Max(400, 1000 + 70 * n - 25 * (a + p + m)); d.Cost = 1000 + 55 * a + 60 * p + 50 * m + 35 * r + 25 * n - 70 * s; d.FuelUse = 1000 + 40 * m + 30 * p - 20 * s; d.Upkeep = Math.Max(400, 1000 - 60 * n + 25 * (a + m)); return d;
    }
    public int DesignPoints(Country c, Good g) { int n = 3; for (int i = 0; i < c.Tech.Length; i++) if (c.Tech[i] == 1 && w.Rules.Techs[i].QualityOf == g.ToString()) n += 2; return Math.Min(14, n + (c.LandExp + c.AirExp) / 400); }
    string DesignCreate(Country c, Command k)
    {
        int g = k.Int("good"); var pts = k.Ints("points"); if (g < (int)Good.SmallArms || g > (int)Good.ReconPlanes || pts.Length != 6 || pts.Any(x => x is < 0 or > 6)) return "cmd.value"; if (BureauSystem.Modular((Good)g)) return "bureau.modules"; if (pts.Sum() > DesignPoints(c, (Good)g)) return "design.points"; if (c.Designs.Count >= 60) return "design.many"; var name = Clean(k.Str("name")); if (name == "") return "design.name"; var d = Compute((Good)g, name, pts); d.Id = w.Id(); d.Created = w.Hour; c.Designs.Add(d); detail = new("design.created", d.Id); return "";
    }
    string TemplateSave(Country c, Command k)
    {
        var line = k.Ints("line"); var sup = k.Ints("support"); int n = (int)Bat.Count; if (line.Length < n) Array.Resize(ref line, n); if (sup.Length < n) Array.Resize(ref sup, n); if (line.Length != n || sup.Length != n || line.Concat(sup).Any(x => x is < 0 or > 25)) return "cmd.value"; if (line.Sum() is < 1 or > TemplateStats.MaxLine) return "template.size"; if (TemplateStats.Regiments(line) > 5) return "template.regiments"; if (sup.Sum() > TemplateStats.MaxSupport || Enumerable.Range(0, n).Any(i => sup[i] > Math.Max(1, c.Templates.Max(x => x.Support[i])))) return "template.support"; /* games from before 29. 12. 2026 have two of a kind */ for (int i = 0; i < n; i++) { if (line[i] + sup[i] == 0) continue; var b = w.Rules.Battalions[i]; if (!w.HasTech(c, b.TechId)) return "template.tech"; if (sup[i] > 0 && !b.Support) return "template.support"; } var name = Clean(k.Str("name")); if (name == "") return "design.name"; int id = k.Int("id"); var t = c.Templates.Find(x => x.Id == id); if (t != null && line[(int)Bat.Mountain] + line[(int)Bat.Marine] + line[(int)Bat.Airborne] - LandSystem.SpecialOf(t) is var grow and > 0) { int used = S.Divisions.Count(d => d.Country == c.Id && d.Template == t.Id); var (have, max) = w.Land.Special(c); if (used > 0 && have + grow * used > max) return "train.special"; } int price = LandSystem.TemplatePrice(c, line, sup) * 10; if (price > c.ArmyExp) return "template.exp"; if (t == null) { if (c.Templates.Count >= 30) return "template.many"; t = new Template { Id = w.Id() }; c.Templates.Add(t); } c.ArmyExp -= price; t.Name = name; t.Line = line; t.Support = sup; w.Land.TemplateChanged(c.Id); detail = new("template.saved", t.Id); return "";
    }
    string ArmyCommand(Country c, Command k)
    {
        var a = c.Armies.Find(x => x.Id == k.Int("id")); switch (k.Str("action"))
        {
            case "create": { if (c.Armies.Count >= 80) return "army.many"; a = new Army { Id = w.Id(), Name = Clean(k.Str("name")) is { Length: > 0 } n ? n : $"{c.Armies.Count + 1}.", Colour = k.Str("colour", "#00675F") }; c.Armies.Add(a); foreach (var d in Divs(c, k)) Enlist(d, a.Id); detail = new("army.created", a.Id); return ""; }
            case "rename": if (a == null || Clean(k.Str("name")) == "") return "army.unknown"; a.Name = Clean(k.Str("name")); return "";
            case "assign": { if (a == null && k.Int("id") != -1) return "army.unknown"; if (a is { Group: true }) return "army.is_group"; return Each(c, k, d => { Enlist(d, a?.Id ?? -1); return ""; }); }
            case "commander": { if (a == null) return "army.unknown"; int id = k.Int("commander", -1); if (id >= 0 && !c.Commanders.Any(m => m.Id == id && m.Branch == "land")) return "army.no_commander"; if (id >= 0 && a.Group && !c.Commanders.First(m => m.Id == id).Marshal) return "army.needs_marshal"; foreach (var o in c.Armies) if (o.Commander == id) o.Commander = -1; a.Commander = id; return ""; }
            case "parent": { if (a == null || a.Group) return "army.unknown"; int p = k.Int("parent", -1); var g = c.Armies.Find(x => x.Id == p); if (p >= 0 && g is not { Group: true }) return "army.unknown"; if (g != null && c.Armies.Count(x => x.Parent == p && x != a) >= Military.LandSystem.GroupLimit) return "army.group_full"; foreach (var d in S.Divisions) if (d.Country == c.Id && d.Army == a.Id && d.Order >= 0 && a.Plans.All(x => x.Id != d.Order)) { d.Order = -1; d.Post = -1; } a.Parent = p; return ""; }
            case "group": { if (c.Armies.Count >= 80) return "army.many"; var l = c.Armies.Where(x => k.Ints("ids").Contains(x.Id) && !x.Group).ToList(); if (l.Count == 0) return "army.unknown"; if (l.Count > Military.LandSystem.GroupLimit) return "army.group_full"; a = new Army { Id = w.Id(), Group = true, Name = Clean(k.Str("name")) is { Length: > 0 } n ? n : $"@army.group|{c.Armies.Count(x => x.Group) + 1}", Colour = k.Str("colour", "#C9A227"), Badge = "medal" }; c.Armies.Add(a); foreach (var x in l) x.Parent = a.Id; detail = new("army.created", a.Id); return ""; }
            case "stance": { int v = k.Int("value", -1); if (a == null || v is < 0 or > 2) return "cmd.value"; a.Stance = v; return ""; }
            case "tight": { int v = k.Int("value", -1); if (a == null || v is < 0 or > 2) return "cmd.value"; a.Tight = v; return ""; }
            case "run": if (a == null) return "army.unknown"; if (!a.Running && a.Plans.Count == 0) return "plan.none"; if (!a.Running && !a.Plans.Any(x => x.Kind is PlanKind.Offensive or PlanKind.Spearhead or PlanKind.Invasion or PlanKind.Paradrop)) return "plan.no_attack"; a.Running = !a.Running; foreach (var x in a.Plans) x.Running = false; return "";
            case "exercise": { int v = k.Int("value", -1); if (a == null || v is < 0 or > 2) return "cmd.value"; a.Exercise = v; if (v == 0) foreach (var d in w.Plans.UnitsOf(c, a)) d.Drill = false; return ""; }
            case "look": if (a == null) return "army.unknown"; if (System.Text.RegularExpressions.Regex.IsMatch(k.Str("colour"), "^#[0-9A-Fa-f]{6}$")) a.Colour = k.Str("colour"); if (Clean(k.Str("badge")) is { Length: > 0 and < 16 } bd) a.Badge = bd; return "";
            case "ability": return a == null ? "army.unknown" : w.Plans.Order(c, a, k.Str("ability"));
            case "order": { if (a == null) return "army.unknown"; int o = k.Int("order"); if (o is < 0 or > 3) return "cmd.value"; a.Order = o; a.Targets = k.Ints("targets").Where(t => (uint)t < w.Map.SectorCount).ToArray(); a.Delegated = o > 0; if (o > 0) foreach (var d in S.Divisions) if (d.Army == a.Id && d.Country == c.Id) d.Manual = false; return ""; }
            case "delete": if (a == null) return "army.unknown"; foreach (var x in a.Plans.ToArray()) w.Plans.Remove(c, a, x); c.Armies.Remove(a); foreach (var d in S.Divisions) if (d.Army == a.Id && d.Country == c.Id) Enlist(d, -1); foreach (var q in c.Recruiting) if (q.Army == a.Id) q.Army = -1; foreach (var x in c.Armies) if (x.Parent == a.Id) x.Parent = -1; return "";
            default: return "cmd.value";
        }
    }
    static void Enlist(Division d, int army) { if (d.Army == army) return; d.Army = army; d.Order = -1; d.Post = -1; d.Drill = false; }
    string PlanCommand(Country c, Command k)
    {
        var a = c.Armies.Find(x => x.Id == k.Int("army")); var f = k.Int("id", -1) is >= 0 and var pid ? w.Plans.Find(c, pid) : null; switch (k.Str("action"))
        {
            case "add": { if (a == null) return "army.unknown"; var kind = (PlanKind)k.Int("kind", -1); if (!Enum.IsDefined(kind)) return "cmd.value"; var e = w.Plans.Add(c, a, kind, (short)k.Int("against", -1), k.Int("from", -1), k.Ints("line"), k.Ints("regions"), k.Bool("whole"), k.Ints("units"), out int id); if (e == "") detail = new("plan.added", id); return e; }
            case "title": { if (f == null) return "plan.unknown"; string t = Clean(k.Str("name")); if (t.StartsWith('@')) return "cmd.value"; f.Value.plan.Title = t == "" ? w.Officers.Title(c, f.Value.plan.Id) : t; return ""; }
            case "delete": if (f == null) return "plan.unknown"; w.Plans.Remove(c, f.Value.army, f.Value.plan); return "";
            case "clear": if (a == null) return "army.unknown"; foreach (var p in a.Plans.ToArray()) w.Plans.Remove(c, a, p); a.Plans.Clear(); a.Running = false; return "";
            case "run": if (f == null) return "plan.unknown"; f.Value.plan.Running = !f.Value.plan.Running; if (f.Value.plan is { Kind: PlanKind.Fallback, Running: true } back) { var up = f.Value.army; var l = w.Plans.UnitsOf(c, up); foreach (var d in l) if (d.Mode == DivMode.Attack) w.Land.Stop(d); w.Plans.Assign(c, l, back); up.Running = false; } return "";
            case "assign": { if (k.Int("id", -1) >= 0 && f == null) return "plan.unknown"; var l = Divs(c, k); if (l.Count == 0) return "op.no_units"; if (f != null) { var o = f.Value.army; if (l.Any(d => d.Army != o.Id && c.Armies.Find(x => x.Id == d.Army)?.Parent != o.Id)) return "plan.other_army"; } return w.Plans.Assign(c, l, f?.plan) == 0 ? "plan.not_airborne" : ""; }
            case "guard": { if (f == null || f.Value.plan.Kind != PlanKind.Area) return "plan.unknown"; int v = k.Int("value", 63); if (v is < 1 or > 63) return "cmd.value"; f.Value.plan.Guard = v; return ""; }
            case "regions": { if (f == null || f.Value.plan.Kind != PlanKind.Area) return "plan.unknown"; var l = k.Ints("regions").Distinct().Where(r => (uint)r < w.R && w.Pass(c.Id, S.Regions[r].Admin)).OrderBy(r => r).ToArray(); if (l.Length == 0) w.Plans.Remove(c, f.Value.army, f.Value.plan); else f.Value.plan.Regions = l; return ""; }
            case "line": { if (f == null) return "plan.unknown"; var p = f.Value.plan; var l = k.Ints("line").Where(x => (uint)x < w.Map.SectorCount).ToArray(); l = p.Kind switch { PlanKind.Front => w.Plans.Part(c.Id, p.Against, l), PlanKind.Offensive => w.Plans.Chain(l.Where(x => !w.Pass(c.Id, S.Control[x]))), PlanKind.Fallback => w.Plans.Chain(l.Where(x => w.Pass(c.Id, S.Control[x]))), _ => [] }; if (l.Length == 0) return "cmd.value"; p.Line = l; p.Whole = false; return ""; }
            default: return "cmd.value";
        }
    }
    string RecruitCommand(Country c, Command k)
    {
        var q = c.Recruiting.Find(x => x.Id == k.Int("id", -1)); switch (k.Str("action"))
        {
            case "add": { if (!Region(k, "region", out int r) || S.Regions[r].Admin != c.Id) return "build.not_yours"; if (!c.Templates.Any(t => t.Id == k.Int("template") && !t.Retired)) return "template.unknown"; if (c.Recruiting.Count >= 40) return "army.many"; q = new RecruitLine { Id = w.Id(), Template = k.Int("template"), Region = r, Count = Math.Clamp(k.Int("count", 1), -1, 99), Parallel = Math.Clamp(k.Int("parallel", 1), 1, 20), Army = c.Armies.Any(a => a.Id == k.Int("army", -1)) ? k.Int("army") : -1 }; c.Recruiting.Add(q); detail = new("re.added", q.Id); return ""; }
            case "set": if (q == null) return "cmd.value"; if (k.Str("count") != "") q.Count = Math.Clamp(k.Int("count"), -1, 99); if (k.Str("parallel") != "") q.Parallel = Math.Clamp(k.Int("parallel"), 1, 20); if (k.Str("priority") != "") q.Priority = Math.Clamp(k.Int("priority"), 0, 2); if (k.Str("army") != "") q.Army = c.Armies.Any(a => a.Id == k.Int("army")) ? k.Int("army") : -1; if (k.Str("region") != "") { if (!Region(k, "region", out int r) || S.Regions[r].Admin != c.Id) return "build.not_yours"; q.Region = r; } return "";
            case "up": case "down": { if (q == null) return "cmd.value"; int i = c.Recruiting.IndexOf(q), j = i + (k.Str("action") == "up" ? -1 : 1); if (j >= 0 && j < c.Recruiting.Count) (c.Recruiting[i], c.Recruiting[j]) = (c.Recruiting[j], c.Recruiting[i]); return ""; }
            case "delete": if (q == null) return "cmd.value"; foreach (var d in S.Divisions.Where(d => d.Batch == q.Id && d.Mode == DivMode.Training).ToArray()) w.Land.Disband(d); c.Recruiting.Remove(q); return "";
            default: return "cmd.value";
        }
    }
    string FleetCommand(Country c, Command k)
    {
        var f = c.Fleets.Find(x => x.Id == k.Int("id", -1)); int Count(int id) => S.Forces.Count(x => x.Country == c.Id && x.Fleet == id); string Join(int id) { var ids = k.Ints("forces"); int n = 0; foreach (var x in S.Forces) if (x.Country == c.Id && ids.Contains(x.Id)) { if (id >= 0 && x.Fleet != id && Count(id) >= Navy.NavySystem.FleetLimit) return "navy.fleet_full"; x.Fleet = id; n++; } return n == 0 ? "navy.unknown" : ""; }
        switch (k.Str("action"))
        {
            case "create": { if (c.Fleets.Count >= 40) return "army.many"; f = new Fleet { Id = w.Id(), Name = Clean(k.Str("name")) is { Length: > 0 } n ? n : Next("@fleet.n", c.Fleets.Select(x => x.Name)) }; c.Fleets.Add(f); if (k.Ints("forces").Length > 0) { var e = Join(f.Id); if (e != "") { c.Fleets.Remove(f); return e; } } detail = new("army.created", f.Id); return ""; }
            case "assign": return f == null && k.Int("id", -1) != -1 ? "navy.unknown" : Join(f?.Id ?? -1);
            case "commander": { if (f == null) return "navy.unknown"; int id = k.Int("commander", -1); if (id >= 0 && !c.Commanders.Any(m => m.Id == id && m.Branch == "sea")) return "army.no_commander"; foreach (var o in c.Fleets) if (o.Commander == id) o.Commander = -1; f.Commander = id; return ""; }
            case "zones": { if (f == null) return "navy.unknown"; f.Zones = [.. k.Ints("zones").Distinct().Where(z => (uint)z < w.Map.Seas.Length).Take(20)]; foreach (var x in S.Forces) if (x.Fleet == f.Id && x.Country == c.Id && f.Zones.Length == 0 && x.Port < 0 && x.Mission != NavalMission.Port) { x.Target = -1; } w.Navy.Duty(c.Id, true); return ""; }
            case "rename": if (f == null || Clean(k.Str("name")) == "") return "navy.unknown"; f.Name = Clean(k.Str("name")); return "";
            case "delete": if (f == null) return "navy.unknown"; foreach (var x in S.Forces) if (x.Fleet == f.Id) x.Fleet = -1; c.Fleets.Remove(f); return "";
            default: return "cmd.value";
        }
    }
    static readonly JsonSerializerOptions plain = new() { IncludeFields = true };
    string OperationCommand(Country c, Command k)
    {
        var o = S.Operations.Find(x => x.Id == k.Int("id") && x.Country == c.Id); switch (k.Str("action"))
        {
            case "save": { var n = JsonSerializer.Deserialize<Operation>(k.Str("data"), plain); if (n == null || n.Phases.Count > 8) return "cmd.value"; if (o != null && o.State is not (OpState.Draft or OpState.Paused or OpState.Failed or OpState.Cancelled)) return "op.running"; if (o == null) { if (S.Operations.Count(x => x.Country == c.Id && x.State < OpState.Done) >= 20) return "op.many"; o = new Operation { Id = w.Id(), Country = c.Id, Created = w.Hour }; S.Operations.Add(o); } o.Name = Clean(n.Name) is { Length: > 0 } q ? q : "Operace"; o.Army = n.Army; o.Risk = Math.Clamp(n.Risk, 0, 1000); o.Phases = n.Phases; foreach (var p in o.Phases) { p.Name = Clean(p.Name); p.State = 0; p.StartedAt = p.EndedAt = -1; } o.State = OpState.Draft; detail = new("op.saved", o.Id); return ""; }
            case "approve": return o == null ? "op.unknown" : o.State is OpState.Draft or OpState.Failed or OpState.Cancelled ? w.Ops.Approve(o) : "op.running";
            case "pause": if (o == null || o.State >= OpState.Done) return "op.unknown"; o.State = o.State == OpState.Paused ? OpState.Waiting : OpState.Paused; return "";
            case "cancel": if (o == null || o.State >= OpState.Done) return "op.unknown"; w.Ops.Finish(o, OpState.Cancelled, "op.cancelled"); return "";
            case "delete": if (o == null || o.State is OpState.Running or OpState.Waiting or OpState.Preparing) return "op.running"; S.Operations.Remove(o); return "";
            default: return "cmd.value";
        }
    }
    static List<PeaceTerm>? Terms(Command k) => JsonSerializer.Deserialize<List<PeaceTerm>>(k.Str("terms", "[]"), plain);
    /// <summary>Builds an offer from a command without sending it; the diplomacy screen uses it to show the expected answer.</summary>
    public Offer? Draft(Country c, Command k, out string why)
    {
        why = ""; if (Target(c, k) is not { } b) { why = "offer.gone"; return null; } var kind = k.Str("kind"); if (!DiplomacySystem.OfferKinds.Contains(kind)) { why = "cmd.value"; return null; } var o = new Offer { Id = 0, Kind = kind, From = c.Id, To = b.Id, Hour = w.Hour, Expires = w.Hour + 24 * Math.Clamp(k.Int("valid", 14), 1, 60) }; int g = k.Int("good"); if ((uint)g >= WorldRules.G) { why = "cmd.value"; return null; } o.Good = (Good)g; o.Daily = Math.Clamp(k.Long("daily"), 0, 5_000_000); o.Price = Math.Clamp(k.Long("price"), 0, 100_000_000); o.Days = Math.Clamp(k.Int("days", 365), 30, 3650); o.Arg = k.Int("arg", 0); o.Regions = k.Ints("regions"); if (o.Regions.Any(r => r < 0) || kind != "licence" && o.Regions.Any(r => r >= w.R)) { why = "cmd.value"; return null; } o.War = k.Int("war", -1); if (kind == "peace") { o.Terms = Terms(k)?.ToArray() ?? []; why = w.War.Check(o.Terms); if (why != "") return null; } if (kind is "ecoaid" or "reconstruction" or "licence" or "territory" && o.Price > 0 && o.Price > Math.Max(0, c.Treasury) + c.LastMonth.Taxes * 3) { why = "err.money"; return null; } why = w.Diplomacy.Invalid(o); return o;
    }
    string MakeOffer(Country c, Command k) { var o = Draft(c, k, out var e); if (e != "" || o == null) return e; o.Id = w.Id(); return w.Diplomacy.Send(o); }
    string AllianceCommand(Country c, Command k)
    {
        var a = w.Diplomacy.AllianceOf(c.Id); switch (k.Str("action"))
        {
            case "found": if (a != null) return "offer.other_alliance"; if (c.I(Ind.Influence) < 100) return "err.influence"; if (Clean(k.Str("name")) == "") return "design.name"; w.Shift(c, Ind.Influence, -100, new("cause.diplomacy")); w.Diplomacy.Found(c, Clean(k.Str("name")), "defence"); return "";
            case "leave": if (a == null) return "offer.no_alliance"; w.Diplomacy.Leave(a, c.Id, true); return "";
            case "vote_start": { if (a == null) return "offer.no_alliance"; var on = k.Str("on"); if (on is not ("admit" or "project")) return "cmd.value"; int cand = -1; if (on == "admit") { if (Target(c, k) is not { } b || a.Members.Contains(b.Id)) return "offer.gone"; cand = b.Id; } return w.Diplomacy.StartVote(a, c, on, cand); }
            case "vote": if (a == null || a.VoteOn == "") return "offer.no_alliance"; a.Votes[c.Tag] = k.Bool("yes") ? 1 : 0; return "";
            default: return "cmd.value";
        }
    }
}
