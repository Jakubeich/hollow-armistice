using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HollowArmistice.Client.Map;
using HollowArmistice.Client.UI;
using HollowArmistice.Client.World;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client;

/// <summary>3D models: every file is there and can be read, and they stand on the map in the right places.</summary>
public partial class AutoTest
{
    async Task Figures_()
    {
        // meshes are built while memory is being cleaned all the time; the engine once read an array that was already gone
        using (var stop = new System.Threading.CancellationTokenSource())
        {
            var clean = Task.Run(() => { while (!stop.IsCancellationRequested) { GC.Collect(); GC.WaitForPendingFinalizers(); } }); for (int i = 0; i < 150; i++) { foreach (var n in new[] { "air_fighter", "ship_Submarine", "infantry" }) FigureModel.Get(n); FigureModel.Forget(); } stop.Cancel(); await clean; Check(true, "meshes survive garbage collection");
        }
        foreach (var n in new[] { "infantry", "infantry_b", "infantry_c", "infantry_f", "marine", "marine_b", "para", "mountain", "cavalry", "cavalry_b", "truck", "gun", "flak", "light", "medium", "heavy", "destroyer_tank", "train" }.Concat(Enumerable.Range(0, (int)ShipClass.Count).Select(c => "ship_" + (ShipClass)c))) Check(FigureModel.Get(n) is { Triangles: > 100 }, "model " + n);
        await NewCampaign("1941", "GER"); var w = WS.W; Quiet(); await Wait(0.3); foreach (var f in w.Rules.Frames) { if (f.Plane) Check(FigureModel.Get("air_" + Art.PlaneOf(f.Id)) is { Props.Count: > 0 }, "model of the airframe " + f.Id); Check(Renders.Has($"weapons/{(f.Plane ? Art.PlaneOf(f.Id) : f.Id)}.webp") || !f.Plane, "picture of " + f.Id); }
        for (int g = 0; g < (int)Good.Count; g++) Check(Renders.Has($"goods/{(Good)g}.webp"), "picture of " + (Good)g); for (int b = 0; b < (int)Bld.Count; b++) Check(Renders.Has($"buildings/{(Bld)b}.webp"), "picture of " + (Bld)b);
        int lost = 0; foreach (var c in w.S.Countries) foreach (var m in c.Cabinet) if (m.Name != "" && !Renders.Has(Renders.PortraitFile(m.Name, ""))) { if (lost++ < 4) GD.Print("  no portrait: " + m.Name + " " + Renders.PortraitFile(m.Name, "")); } Check(lost == 0, $"every minister of the world has a portrait, missing {lost}"); Check(Renders.Has(Renders.PortraitFile("", "")), "picture of a vacant office");
        var home = WS.M.SectorPos(w.Map.Regions[w.S.Countries[WS.Me].Capital].Center); foreach (float z in new[] { 8f, 20f, 60f, 140f }) { Look(home + new Vector2(0, z > 50 ? 1.5f : 0), z); await Wait(0.5); await Shot($"models-{z:0}"); GD.Print($"  zoom {z}: {WS.M.Models.Count} models, {WS.M.Models.Triangles} triangles"); }
        foreach (var d in w.S.Divisions.Where(d => d.Country == WS.Me && d.Sector >= 0).Take(60)) if (w.Map.Links[d.Sector].Any(l => l.Strait < 0)) { d.Path = [w.Map.Links[d.Sector].First(l => l.Strait < 0).To]; d.Mode = DivMode.March; }
        var tank = w.S.Divisions.FirstOrDefault(d => d.Country == WS.Me && d.Sector >= 0 && WorldMap.TypeOf(WS.M.TemplateOf(d)) == "tank"); WS.M.Repaint(); if (tank != null) { Look(WS.M.SectorPos(tank.Sector), 50); await Wait(0.5); await Shot("models-tank"); }
        var battle = w.S.Battles.FirstOrDefault(); if (battle != null) { Look(WS.M.SectorPos(battle.Sector), 45); await Wait(0.5); await Shot("models-battle"); }
        var fleet = w.S.Forces.Where(f => w.Intel.Sees(WS.Me, f) || WS.Me < 0).OrderByDescending(f => w.Navy.Ships(f).Count).FirstOrDefault(); if (fleet != null) { Look(fleet.Zone >= 0 ? WS.M.SeaPos(fleet.Zone) : WS.M.RegionPos(fleet.Port), 26); await Wait(0.5); await Shot("models-fleet"); }
        WS.M.ShowAir = true; var wing = w.S.Wings.FirstOrDefault(a => a.Country == WS.Me); if (wing != null) { wing.Mission = AirMission.Recon; wing.Target = w.Map.Regions[wing.Base].Id == 0 ? 1 : w.S.Countries[WS.Me].Capital; Look(WS.M.RegionPos(wing.Base), 34); await Wait(1.2); await Shot("models-air"); }
    }
}
