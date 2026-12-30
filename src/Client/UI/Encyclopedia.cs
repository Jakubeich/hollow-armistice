using System.Linq;
using Godot;
using HollowArmistice.Client.UI;

namespace HollowArmistice.Client;

/// <summary>Searchable help. Entries are localisation keys "enc.{id}.t" and "enc.{id}".</summary>
public static class Encyclopedia
{
    public static void Open() => Open("");
    public static void Open(string find)
    {
        var list = Ui.V(); var search = new LineEdit { PlaceholderText = App.T("enc.search"), Text = find, ClearButtonEnabled = true };
        void Fill(string q)
        {
            Ui.Clear(list);
            var ids = App.I.Loc.Table("cs").Keys.Where(k => k.StartsWith("enc.") && k.EndsWith(".t")).Select(k => k[4..^2]).OrderBy(i => App.T($"enc.{i}.t"));
            foreach (var id in ids)
            {
                string t = App.T($"enc.{id}.t"), d = App.T($"enc.{id}");
                if (q != "" && !(t + " " + d).Contains(q, System.StringComparison.CurrentCultureIgnoreCase)) continue;
                list.AddChild(Ui.Card(Ui.V(Ui.H2(t), Ui.L(d, 14, null, true))));
            }
            if (list.GetChildCount() == 0) list.AddChild(Ui.L(App.T("enc.none")));
        }
        search.TextChanged += t => Fill(t); Fill(find);
        App.I.Dialog(App.T("menu.encyclopedia"), Ui.V(search, Ui.Scroll(list)), new(760, 600), (App.T("ui.close"), null, true));
        search.CallDeferred(Control.MethodName.GrabFocus);
    }
}
