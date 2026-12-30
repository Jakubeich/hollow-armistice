using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Officers at the head of divisions: list, deeds, medals and promotion to a general.</summary>
public partial class WorldScreen
{
    string _ofSort = "deeds", _ofFind = "";
    string OfficerName(Division d) => T("officer.rank" + OfficerSystem.Rank(d)) + " " + W.Officers.NameOf(d);
    static string DeedText(Deed x) => T("deed." + x.Kind, x.Place >= 0 ? Tx.Sector(x.Place) : "–") + (x.Plan is { Length: > 0 } p ? " – " + Tx.Stored(p) : "");
    static string MedalTip(Deed x) => T("medal." + x.Medal) + "\n" + T("medal." + x.Medal + ".d") + "\n" + DeedText(x) + ", " + Tx.Date(x.Hour);
    static Control MedalIcon(Deed x, int size = 22) => Ui.Img(Art.Emblem(OfficerSystem.Icons[x.Medal], size, "bronze"), size).Tip(MedalTip(x));
    Control OfficerMedals(Division d, int size = 22) { var f = Gap_(Ui.H(), 2); if (d.Deeds != null) foreach (var x in d.Deeds.Where(x => x.Medal >= 0)) f.AddChild(MedalIcon(x, size)); return f; }

    void PromoteOfficer(Division d, Action? after)
    {
        long cost = PlanSystem.HireCost(C); string name = OfficerName(d), bare = W.Officers.NameOf(d); Ask(T("officer.promote_ask", name, Tx.Stored(d.Name), cost / 1000), () => { if (Do("officer", ("unit", d.Id)).Ok) { App.I.Toast(T("officer.promoted", bare)); after?.Invoke(); } });
    }
    Button PromoteButton(Division d, Action? after) { long cost = PlanSystem.HireCost(C); return Ui.B(T("officer.promote"), () => PromoteOfficer(d, after), T("officer.promote_tip", cost / 1000), "", false, C.Command >= cost && d.Mode != DivMode.Training); }

    /// <summary>The officer in the panel of a division.</summary>
    Control OfficerStrip(Division d)
    {
        bool mine = d.Country == Me; var text = Gap_(Ui.V(Cut(OfficerName(d), 13, null, true), Gap_(Ui.H(Fig("star", d.OfficerExp.ToString(), T("officer.exp")), OfficerMedals(d, 20)), 8)), 2).Expand(); var row = Gap_(Ui.H(Pic(Art.Portrait(W.Officers.NameOf(d), "army", 52), 39, 52), text), 7);
        if (mine) { if (OfficerSystem.Waiting(d) > 0) row.AddChild(DeedButton(d, null)); row.AddChild(PromoteButton(d, RefreshSide).Also(b => b.SizeFlagsVertical = SizeFlags.ShrinkCenter)); } return Gap_(Ui.V(Ui.H2(T("officer.title")), Ui.Card(row, Ui.Deep, 5)), 3);
    }
    Button DeedButton(Division d, Action? after) { var b = Ui.IconButton("medal", T("officer.waiting", OfficerSystem.Waiting(d)), () => { if (W.DivById.GetValueOrDefault(d.Id)?.Deeds?.FindLast(x => x.Medal < 0) is { } x) AwardDialog(d.Id, x, after); }, 18); b.CustomMinimumSize = new(32, 30); b.SizeFlagsVertical = SizeFlags.ShrinkCenter; b.Metal("green", 2, 2); return b; }

    /// <summary>What the division has achieved, newest first; a deed without a medal has a button to award one.</summary>
    Control DeedList(Division d)
    {
        var v = Gap_(Ui.V(Ui.H2(T("officer.deeds")), Gap_(Ui.H(Fig("star", d.OfficerExp.ToString(), T("officer.exp")), OfficerMedals(d)), 10)), 4); if (d.Deeds is not { Count: > 0 } l) { v.AddChild(Note(T("officer.no_deeds"))); return v; }
        foreach (var x in l.AsEnumerable().Reverse()) { var y = x; Control sign = x.Medal >= 0 ? MedalIcon(x, 30) : d.Country != Me ? Ui.Icon("flag", 20) : Ui.IconButton("medal", T("medal.give"), () => AwardDialog(d.Id, y, null), 18).Also(b => { b.CustomMinimumSize = new(32, 30); b.Metal("green", 2, 2); }); v.AddChild(Ui.Card(Gap_(Ui.H(sign, Ui.L(Tx.Date(x.Hour), 12, Ui.Gold).Min(74), Ui.L(DeedText(x), 13, null, true).Expand()), 8), Ui.Deep, 5)); } return v;
    }
    /// <summary>Choice of a medal: its effect on the division and its price in influence.</summary>
    void AwardDialog(int unit, Deed x, Action? after)
    {
        if (W.DivById.GetValueOrDefault(unit) is not { } d) return; int cost = OfficerSystem.Price(d); var v = Gap_(Ui.V(Ui.L(Tx.Stored(d.Name), 15, null, false, true), Ui.L(DeedText(x) + ", " + Tx.Date(x.Hour), 13, Ui.Soft, true), Gap_(Ui.H(Fig("star", (C.I(Ind.Influence) / 10.0).ToString("0.#"), T("ind.Influence")), Ui.L(T("medal.note"), 12, Ui.Soft, true).Expand()), 10)), 5);
        for (int i = 0; i < OfficerSystem.Medals; i++) { int n = i; bool can = C.I(Ind.Influence) >= cost; int now = Math.Abs(OfficerSystem.Effect(d, i)); v.AddChild(Ui.CardButton(Gap_(Ui.H(Ui.Img(Art.Emblem(OfficerSystem.Icons[i], 38, "bronze"), 38), Gap_(Ui.V(Cut(T("medal." + i), 14, can ? null : Ui.Soft, true), Ui.L(T("medal." + i + ".d"), 12, Ui.Good, true)), 1).Expand(), now > 0 ? Ui.L(T("medal.has", now / 10.0), 11, Ui.Soft) : null, Fig("star", (cost / 10.0).ToString("0.#"), T("medal.price"))), 9), () => { if (Do("medal", ("unit", unit), ("hour", x.Hour), ("place", x.Place), ("medal", n)).Ok) { App.I.CloseTopDialog(); MarkDirty(); RefreshSide(); after?.Invoke(); } }, T("medal." + i) + "\n" + T("medal." + i + ".d") + "\n" + T("medal.exp", OfficerSystem.MedalExp), false, null, 6)); }
        App.I.Dialog(T("medal.give"), v, new(520, 470));
    }

    // ------------------------------------------------------------- list of officers
    Control OfficersPage() => OfficerList(RebuildBook, 0);
    /// <summary>All officers of divisions on paper strips: sorting by kind, medals and experience, search, details, promotion.</summary>
    Control OfficerList(Action redraw, int height)
    {
        var list = Gap_(Ui.V(), 4); void Fill()
        {
            Ui.Clear(list); string find = _ofFind.Trim(); var all = W.S.Divisions.Where(d => d.Country == Me && (find == "" || W.Officers.NameOf(d).Contains(find, StringComparison.CurrentCultureIgnoreCase) || Tx.Stored(d.Name).Contains(find, StringComparison.CurrentCultureIgnoreCase))); int Kind(Division d) { var s = W.Land.Stats(d); return s.Armour > 0 ? 0 : s.Mobile ? 1 : s.Special ? 2 : 3; }
            var l = (_ofSort switch { "kind" => all.OrderBy(Kind).ThenByDescending(d => d.OfficerExp), "exp" => all.OrderByDescending(d => d.OfficerExp), _ => all.OrderByDescending(OfficerSystem.Waiting).ThenByDescending(OfficerSystem.Count).ThenByDescending(d => d.OfficerExp) }).ToList(); foreach (var d in l.Take(50)) list.AddChild(OfficerCard(d, redraw)); if (l.Count > 50) list.AddChild(Note(T("ui.and_more", l.Count - 50))); if (l.Count == 0) list.AddChild(Note(T("officer.none")));
        }
        Button S(string id, string icon) => Ui.B(T("officer.sort_" + id), () => { _ofSort = id; redraw(); }, "", icon).Also(b => { if (_ofSort == id) b.Metal("copper", 8, 4); }); var search = new LineEdit { PlaceholderText = T("enc.search"), Text = _ofFind, ClearButtonEnabled = true }.Expand(); search.TextChanged += t => { _ofFind = t; Fill(); }; Fill();
        var scroll = Ui.Scroll(list); if (height > 0) scroll.CustomMinimumSize = new(0, height); return Gap_(Ui.V(Gap_(Ui.H(Fig("baton", (C.Command / 1000).ToString(), T("top.command")), Fig("star", (C.I(Ind.Influence) / 10).ToString(), T("ind.Influence")), S("kind", "soldier"), search, S("deeds", "medal"), S("exp", "star")), 6), Ui.L(T("officer.note"), 12, Ui.Soft, true), scroll), 6).Expand(true);
    }
    Control OfficerCard(Division d, Action redraw)
    {
        int id = d.Id; var sign = Gap_(Ui.V(Ui.Icon(WorldMap.TypeOf(M.TemplateOf(d)), 24, Ui.Pen), Ui.Icon("chevron" + (OfficerSystem.Rank(d) + 1), 16, Ui.PenSoft)), 4); sign.CustomMinimumSize = new(30, 0); sign.Alignment = BoxContainer.AlignmentMode.Center;
        var name = Gap_(Ui.V(Cut(OfficerName(d), 14, Ui.Pen, true), Cut(Tx.Stored(d.Name), 12, Ui.PenSoft), OfficerMedals(d, 20)), 1).Expand(); var exp = Ui.L(d.OfficerExp.ToString(), 15, Ui.Pen, false, true).Tip(T("officer.exp")); exp.CustomMinimumSize = new(34, 0); exp.HorizontalAlignment = HorizontalAlignment.Center;
        var acts = Gap_(Ui.V(Gap_(Ui.H(Ui.Spacer(), OfficerSystem.Waiting(d) > 0 ? DeedButton(d, redraw) : null, Ui.Icon("star", 15, Ui.PenSoft), exp), 5), Gap_(Ui.H(Ui.B(T("officer.details"), () => { CloseBook(); App.I.CloseTopDialog(); if (W.DivById.GetValueOrDefault(id) is { } q) { M.Units = [id]; Select(new("unit", id)); if (q.Sector >= 0) M.FlyTo(M.SectorPos(q.Sector), Math.Max(M.Zoom, 20)); } }), PromoteButton(d, redraw)), 4)), 3); return Ui.Sheet(Gap_(Ui.H(sign, Pic(Art.Portrait(W.Officers.NameOf(d), "army", 62), 46, 62), name, acts), 8), 6);
    }
    /// <summary>The list opened from the choice of a commander, where new generals come from.</summary>
    void OfficerDialog(Action after) { var body = Ui.V(); void Fill() { Ui.Clear(body); body.AddChild(OfficerList(() => { Fill(); after(); }, 470)); } Fill(); App.I.Dialog(T("officer.list"), body, new(640, 610)); }
}
