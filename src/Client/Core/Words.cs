using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HollowArmistice.Client;

/// <summary>
/// Czech and English number formats, alphabetical order and search without accents. The game carries these rules itself,
/// so an exported build needs no language libraries of the operating system and looks the same everywhere.
/// </summary>
public static class Words
{
    static readonly CultureInfo Cs = Czech(), En = CultureInfo.InvariantCulture;
    public static CultureInfo Numbers => App.En ? En : Cs;
    static CultureInfo Czech() { var c = (CultureInfo)CultureInfo.InvariantCulture.Clone(); c.NumberFormat.NumberDecimalSeparator = ","; c.NumberFormat.NumberGroupSeparator = "\u00a0"; return CultureInfo.ReadOnly(c); }

    const string From = "ÁÀÂÃÄÅĀĂĄẠẢẰáàâãäåāăąạảằÇĆČçćčÐĎĐðďđÉÈÊËĒĖĘĚỆéèêëēėęěệĞĢğģÍÌÎÏĪİĨỊíìîïīıĩịĶķĹĻĽŁĺļľłÑŃŅŇñńņňÓÒÔÕÖØŌŐƠỒỚóòôõöøōőơồớŔŘŕřŚŞŠȘśşšșŢŤȚţťțÚÙÛÜŪŮŰŲƯúùûüūůűųưÝŸýÿŹŻŽźżž";
    const string To = "AAAAAAAAAAAAaaaaaaaaaaaaCCCcccDDDdddEEEEEEEEEeeeeeeeeeGGggIIIIIIIIiiiiiiiiKkLLLLllllNNNNnnnnOOOOOOOOOOOoooooooooooRRrrSSSSssssTTTtttUUUUUUUUUuuuuuuuuuYYyyZZZzzz";
    static readonly Dictionary<char, char> Base = Map();
    static Dictionary<char, char> Map() { if (From.Length != To.Length) throw new System.InvalidOperationException("letters without accents"); var d = new Dictionary<char, char>(); for (int i = 0; i < From.Length; i++) d[From[i]] = To[i]; return d; }

    /// <summary>The text without accents: „Čáslav“ → „Caslav“.</summary>
    public static string Plain(string s)
    {
        var b = new StringBuilder(s.Length);
        foreach (char c in s) if (c < 128) b.Append(c); else if (Base.TryGetValue(c, out char x)) b.Append(x); else if (c is 'ß') b.Append("ss"); else if (c is 'æ' or 'Æ') b.Append("ae"); else if (c is 'œ' or 'Œ') b.Append("oe"); else b.Append(c);
        return b.ToString();
    }

    /// <summary>Alphabetical order of the chosen language; Czech keeps č, ř, š, ž and ch as letters of their own.</summary>
    public static readonly IComparer<string> Order = Comparer<string>.Create((a, b) => { int k = string.CompareOrdinal(Key(a ?? ""), Key(b ?? "")); return k != 0 ? k : string.CompareOrdinal(a, b); });
    static string Key(string s)
    {
        var b = new StringBuilder(s.Length + 8); string low = s.ToLowerInvariant();
        for (int i = 0; i < low.Length; i++)
        {
            char c = low[i];
            if (!App.En && (c is 'č' or 'ř' or 'š' or 'ž')) b.Append(Plain(c.ToString())).Append('~');
            else if (!App.En && c == 'c' && i + 1 < low.Length && low[i + 1] == 'h') { b.Append("h~"); i++; }
            else if (char.IsLetterOrDigit(c)) b.Append(Plain(c.ToString())); else b.Append(' ');
        }
        return b.ToString();
    }
}
