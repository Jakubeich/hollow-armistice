using System;
using System.Linq;
using Godot;
using HollowArmistice.Client.Training;
using HollowArmistice.Client.UI;
using HollowArmistice.Content;
using HollowArmistice.Session;
using HollowArmistice.Simulation.Training;

namespace HollowArmistice.Client;

public static class SaveDialogs
{
    public static SaveHeader Header(string kind, string scenario, string title, string country, DateTime date, GameScreen screen)
    {
        var h = new SaveHeader { GameVersion = App.Version, Kind = kind, Scenario = scenario, Title = title, Country = country, GameDate = date.ToString("yyyy-MM-dd HH:00"), Mods = [.. App.I.Settings.ActiveMods] }; if (screen.Custom is { } cs) { h.Custom = System.Text.Json.JsonSerializer.Serialize(cs, new System.Text.Json.JsonSerializerOptions(Simulation.Core.Json.Content) { WriteIndented = false }); h.Title = ShortGames.NameOf(cs); }
        if (DisplayServer.GetName() != "headless")
        {
            var img = screen.GetViewport().GetTexture().GetImage();
            if (img != null) { img.Resize(240, 240 * img.GetHeight() / Math.Max(1, img.GetWidth()), Image.Interpolation.Bilinear); h.ThumbnailPng = Convert.ToBase64String(img.SavePngToBuffer()); }
        }
        return h;
    }

    public static void SaveAs(GameScreen g)
    {
        var edit = new LineEdit { Text = $"{App.T("save.default")} {g.Sim.Clock.Now:yyyy-MM-dd}", CustomMinimumSize = new(360, 34) };
        App.I.Dialog(App.T("menu.save"), Ui.V(Ui.L(App.T("save.name")), edit), new(460, 0), (App.T("ui.cancel"), null, false), (App.T("menu.save"), () => { try { g.SaveTo(edit.Text.Trim() == "" ? "hra" : edit.Text.Trim()); App.I.Toast(App.T("ui.saved")); } catch (SaveProblem p) { App.I.Toast(App.T(p.Message), true); } }, true));
        edit.CallDeferred(Control.MethodName.GrabFocus); edit.SelectAll();
    }

    public static void OpenList()
    {
        var list = Ui.V(); Control dlg = null!;
        void Fill()
        {
            Ui.Clear(list);
            foreach (var e in App.I.Saves.List())
            {
                Texture2D? pic = null;
                if (e.Header is { ThumbnailPng.Length: > 0 } hh) { var im = new Image(); if (im.LoadPngFromBuffer(Convert.FromBase64String(hh.ThumbnailPng)) == Error.Ok) pic = ImageTexture.CreateFromImage(im); }
                string mods = e.Header?.Mods.Count > 0 ? "  ·  " + App.T("save.mods", string.Join(", ", e.Header.Mods)) : "";
                bool modsOk = e.Header == null || e.Header.Mods.SequenceEqual(App.I.Settings.ActiveMods);
                var info = Ui.V(Ui.L(e.Slot, 16, null, true, true), Ui.L(e.Header == null ? App.T(e.Problem ?? "save.damaged") : $"{e.Header.Title}  {e.Header.Country}  ·  {e.Header.GameDate}", 13, Ui.Soft, true), Ui.L($"{e.Modified:d. M. yyyy HH:mm}  ·  {App.T("save.version", e.Header?.GameVersion ?? "?")}{mods}", 12, Ui.Soft, true), e.Problem != null ? Ui.L(App.T(e.Problem), 13, Ui.Bad, true) : !modsOk ? Ui.L(App.T("save.other_mods"), 13, Ui.Gold, true) : null);
                var row = Ui.H(pic != null ? new TextureRect { Texture = pic, CustomMinimumSize = new(120, 68), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered } : null, info.Expand(),
                    !modsOk && e.Problem == null ? Ui.B(App.T("save.use_mods"), () => { var have = App.I.Mods(); var miss = e.Header!.Mods.Where(id => have.All(m => m.Id != id)).ToList(); if (miss.Count > 0) { App.I.Toast(App.T("save.missing_mods", string.Join(", ", miss)), true); return; } string err = ModCatalog.Validate(App.I.Data.Root, e.Header.Mods.Select(id => have.First(m => m.Id == id)).ToList(), App.Version); if (err != "") { App.I.Toast(err, true); return; } ModManager.Use([.. e.Header.Mods]); App.I.CloseTopDialog(); Load(e.Slot); }, App.T("save.use_mods_tip")) : null,
                    e.Header?.Kind == "world" && e.Problem == null && modsOk ? Ui.B(App.T("replay.play"), () => { App.I.CloseTopDialog(); PlayAgain(e.Slot); }, App.T("replay.tip"), "history") : null,
                    Ui.B(App.T("menu.load"), () => { App.I.CloseTopDialog(); Load(e.Slot); }, "", "", true, e.Problem == null), e.HasBackup ? Ui.B(App.T("save.backup"), () => { App.I.CloseTopDialog(); Load(e.Slot, true); }, App.T("save.backup_tip")) : null,
                    Ui.IconButton("close", App.T("save.delete"), () => App.I.Dialog(App.T("save.delete"), Ui.L(App.T("save.delete_ask", e.Slot), 15, null, true), new(420, 0), (App.T("ui.cancel"), null, false), (App.T("save.delete"), () => { App.I.Saves.Delete(e.Slot); Fill(); }, true)), 16));
                list.AddChild(Ui.Card(row));
            }
            if (list.GetChildCount() == 0) list.AddChild(Ui.L(App.T("save.none"), 14, Ui.Soft));
        }
        Fill(); dlg = App.I.Dialog(App.T("menu.load"), Ui.Scroll(list), new(820, 560));
    }

    /// <summary>Shows a saved campaign again from its first hour with the same decisions. The save itself is not changed.</summary>
    public static void PlayAgain(string slot)
    {
        try { var (h, st) = App.I.Saves.Load<Simulation.World.WorldState>(slot); if (h.ContentHash != App.I.World.Fingerprint) { App.I.Toast(App.T("replay.other_data"), true); return; } var w = Simulation.World.Replay.Begin(App.I.World, st); App.I.Show(new World.WorldScreen(w, w.Tag(h.Country)!.Id) { Observer = true, Recorded = st }); App.I.Toast(App.T("replay.begin", h.GameDate)); }
        catch (Exception e) when (e is SaveProblem or ContentException) { App.I.Toast(App.T(e.Message), true); }
    }
    public static void Load(string slot, bool backup = false)
    {
        try
        {
            var kind = App.I.Saves.List().Find(e => e.Slot == slot)?.Header?.Kind ?? throw new SaveProblem("save.missing");
            if (!Loaders.TryGetValue(kind, out var f)) throw new SaveProblem("save.newer");
            App.I.Show(f(slot, backup)); App.I.Toast(App.T("ui.loaded"));
        }
        catch (SaveProblem p) { App.I.Toast(App.T(p.Message), true); }
        catch (ContentException p) { App.I.Toast(p.Message, true); }
    }
    public static readonly System.Collections.Generic.Dictionary<string, Func<string, bool, Control>> Loaders = new()
    {
        ["training"] = (slot, bak) => ShortGames.Open("training", slot, bak),
        ["islands"] = (slot, bak) => ShortGames.Open("islands", slot, bak),
        ["congress"] = (slot, bak) => ShortGames.Open("congress", slot, bak),
        ["world"] = (slot, bak) =>
        {
            var (h, st) = App.I.Saves.Load<Simulation.World.WorldState>(slot, bak); var c = App.I.World; if (h.ContentHash != "" && h.ContentHash != c.Fingerprint) App.I.Toast(App.T("save.other_data"), true);
            var w = new Simulation.World.WorldSim(c, st); int me = w.Tag(h.Country)?.Id ?? st.Countries.First(x => x.HumanControlled).Id; return new World.WorldScreen(w, me);
        },
    };
}
