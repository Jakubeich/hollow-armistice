using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Military;

/// <summary>Contacts are what a state believes about foreign troops: position, estimated strength, age and confidence. The AI sees nothing else.</summary>
public sealed class IntelSystem(WorldSim w)
{
    WorldState S => w.S;
    readonly Dictionary<long, Contact> index = []; readonly List<int> watch = [];
    static long Key(int c, int div) => (long)c << 32 | (uint)div;
    /// <summary>Estimated strength; the error depends on confidence and is stable for one day.</summary>
    int Estimate(Division d, int confidence) { int real = w.Land.Strength(d); uint h = StableHash.Of(d.Id + ":" + w.Day); int err = (int)(h % 201) - 100; return Math.Max(1, real * (1000 + err * (1000 - confidence) / 200) / 1000); }
    void See(int c, Division d, int confidence, byte source)
    {
        if (c < 0 || d.Sector < 0 || c == d.Country) return; long k = Key(c, d.Id); if (!index.TryGetValue(k, out var x)) { x = new Contact { Div = d.Id, Country = d.Country }; index[k] = x; S.Countries[c].Contacts.Add(x); } else if (x.Hour == w.Hour && x.Confidence >= confidence) return;
        x.Sector = d.Sector; x.Hour = w.Hour; x.Source = source; x.Confidence = confidence; x.Strength = Estimate(d, confidence);
    }
    public void Step()
    {
        index.Clear(); for (int i = 0; i < w.N; i++) { var c = S.Countries[i]; for (int k = c.Contacts.Count - 1; k >= 0; k--) { var x = c.Contacts[k]; long age = w.Hour - x.Hour; x.Confidence -= 25; if (x.Confidence <= 0 || age > 24 * 10 || !w.DivById.ContainsKey(x.Div) && age > 24) { c.Contacts.RemoveAt(k); continue; } index[Key(i, x.Div)] = x; } }
        watch.Clear(); for (int i = 0; i < w.N; i++) if (S.Countries[i].Alive) watch.Add(i);
        // a game without fog of war shows the player everything; planners of other states keep their own limited view
        if (!S.Settings.Fog) foreach (var c in S.Countries) if (c.HumanControlled) foreach (var d in S.Divisions) if (d.Country != c.Id) See(c.Id, d, 1000, 0);
        foreach (var d in S.Divisions)
        {
            if (d.Sector < 0) continue; int o = S.Control[d.Sector]; int seen = -1; foreach (var l in w.Map.Links[d.Sector]) { int n = S.Control[l.To]; if (n < 0 || n == d.Country || n == seen) continue; bool troops = false; foreach (var x in w.DivsAt[l.To]) if (x.Country != d.Country) { troops = true; Share(x.Country, d, 850, 0); break; } if (!troops) Share(n, d, 600 + Math.Min(200, w.M(n, Mod.Intel)), 0); seen = n; }
            if (o >= 0 && o != d.Country) Share(o, d, 700, 1);
        }
    }
    /// <summary>What one state sees is passed on to its allies and to partners with an agreement on sharing intelligence.</summary>
    void Share(int c, Division d, int confidence, byte source) { See(c, d, confidence, source); for (int k = 0; k < watch.Count; k++) { int o = watch[k]; if (o != c && o != d.Country && w.Allied(o, c)) See(o, d, confidence - 100, 3); } }
    public void AirRecon(int country, int place, bool sea, int power)
    {
        if (sea) { S.Seas[place].Presence[country] = Math.Min(3000, S.Seas[place].Presence.GetValueOrDefault(country) + 5); return; } index.Clear(); foreach (var x in S.Countries[country].Contacts) index[Key(country, x.Div)] = x; void Look(int region, int conf) { foreach (int s in w.Map.Regions[region].Sectors) foreach (var d in w.DivsAt[s]) if (d.Country != country) See(country, d, Math.Clamp(conf, 100, 950), 2); } Look(place, power); foreach (int q in w.Map.Regions[place].Neighbours) Look(q, power / 2);
    }
    /// <summary>How well one state knows the affairs of another, 0..1000; decides the width of the ranges shown in foreign overviews.</summary>
    public int Knowledge(int me, int other)
    {
        if (me == other || !S.Settings.Fog && S.Countries[me].HumanControlled) return 1000; int k = 250 + w.M(me, Mod.Intel); if (w.Allied(me, other)) k += 450; if (w.Diplomacy.Has(me, other, TreatyKind.IntelSharing)) k += 300; if (S.Countries[other].Overlord == me) k += 500; if (w.AtWar(me, other)) k -= 80; if (w.Opinion(me, other) > 300) k += 120; return Math.Clamp(k, 100, 1000);
    }
    /// <summary>A range that surely contains the real value; it is narrower with better knowledge.</summary>
    public (long lo, long hi) Range(int me, int other, long real, string what) { int k = Knowledge(me, other); if (k >= 950) return (real, real); int span = (1000 - k) * 6 / 10; int off = (int)(StableHash.Of(what + other + ":" + w.Day / 30) % 100); long lo = real * (1000 - span * off / 100) / 1000, hi = real * (1000 + span * (100 - off) / 100) / 1000 + 1; return (lo, hi); }
    /// <summary>Foreign task forces are visible only in waters the state or its allies watch.</summary>
    public bool Sees(int me, TaskForce f) { if (f.Country == me || w.Allied(me, f.Country) || !S.Settings.Fog && S.Countries[me].HumanControlled) return true; if (f.Port >= 0) { int a = S.Regions[f.Port].Admin; return a == me || w.Allied(me, a) || Knowledge(me, f.Country) > 700; } var p = S.Seas[f.Zone].Presence; int v = 0; foreach (var (c, q) in p) if (c == me || w.Allied(me, c)) v += q; return v > 40 && (StableHash.Of(f.Id + ":" + w.Hour / 12) % 1000) < v * 2 + w.M(me, Mod.Detection); }
    public bool Sees(int me, Division d) => d.Country == me || w.Allied(me, d.Country);
}
