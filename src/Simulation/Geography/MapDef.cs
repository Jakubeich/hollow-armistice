namespace HollowArmistice.Simulation.Geography;

public enum Terrain : byte { Plains, Forest, Hills, Mountains, Pass, Marsh, Desert, Tundra, Jungle, Urban }

/// <summary>Raw contents of data/map/world.json.</summary>
public sealed class MapFile
{
    public sealed class Area { public string id = "", own37 = "", ctl37 = "", own41 = "", ctl41 = ""; public int ind; }
    public sealed class Region
    {
        public string cs = "", en = ""; public int area, center, pop, infra, km2; public double ind; public int[] sectors = []; public int[] zones = [];
        public int[]? port; public Dictionary<string, double> res = []; public object[][] cities = [];
    }
    public sealed class Sectors { public int[] region = [], km2 = [], terrain = [], height = []; public double[] x = [], y = [], lat = []; public string[] cs = [], en = []; }
    public sealed class Sea { public string cs = "", en = ""; public double x, y, lat; public int km2, deep; }
    public int schema; public double width, height, yTop, lonCut;
    public Area[] areas = []; public Region[] regions = []; public Sectors sectors = new(); public int[][] adjacency = [], straits = [], coasts = []; public Sea[] seas = []; public object[][] seaLinks = [];
}

/// <summary>One entry of data/map/air.json: a group of regions wings are sent to together.</summary>
public sealed class AirZoneFile { public string cs = "", en = ""; public int[] regions = []; }

public readonly record struct Link(int To, int Km, bool River, int Strait);
public enum EdgeKind : byte { Land, Port, Sea }
/// <summary>Edge of the transport graph. Nodes are regions 0..R-1 followed by naval zones R..R+Z-1.</summary>
public sealed class Edge { public int Id, A, B, Km; public EdgeKind Kind; public string Gate = ""; public int Border; }

/// <summary>Immutable geography shared by all games. Built once from the map file.</summary>
public sealed class MapDef
{
    public sealed class City { public string Cs = "", En = ""; public float X, Y; public int Pop, Sector; public bool Capital; }
    public sealed class RegionDef
    {
        public int Id, Area, Center, Pop, Infra, Km2, PortSector = -1, PortZone = -1, PortLevel; public double Industry;
        public string Cs = "", En = ""; public int[] Sectors = [], Zones = []; public Dictionary<string, double> Resources = []; public City[] Cities = [];
        public float X, Y, Lat; public int[] Neighbours = []; public int Rough;
    }
    public sealed class SeaDef { public int Id; public string Cs = "", En = ""; public float X, Y, Lat; public int Km2; public bool Deep; public (int zone, int km, string gate)[] Links = []; public int[] CoastSectors = []; }

    /// <summary>Area of air operations. Hub is the region nearest to its middle; wings remember it as their target.</summary>
    public sealed class AirZone { public int Id, Hub, Km2; public string Cs = "", En = ""; public int[] Regions = []; public float X, Y; }

    public float Width, Height; public double YTop, LonCut;
    public AirZone[] AirZones = []; public int[] AirZoneOf = [];
    public MapFile.Area[] Areas = []; public RegionDef[] Regions = []; public SeaDef[] Seas = [];
    public int SectorCount;
    public int[] SectorRegion = [], SectorKm2 = [], SectorHeight = []; public Terrain[] SectorTerrain = []; public float[] SX = [], SY = [], SLat = []; public string[] SectorCs = [], SectorEn = [];
    public Link[][] Links = []; public int[][] SectorZones = [];
    public Edge[] Edges = []; public int[][] NodeEdges = []; public int Nodes;

    public string SectorName(int s, bool en) => (uint)s < SectorCount ? (en ? SectorEn[s] : SectorCs[s]) : "–";
    public string RegionName(int r, bool en) => (uint)r < Regions.Length ? (en ? Regions[r].En : Regions[r].Cs) : "–";
    public string SeaName(int z, bool en) => (uint)z < Seas.Length ? (en ? Seas[z].En : Seas[z].Cs) : "–";
    public bool Coastal(int s) => SectorZones[s].Length > 0;

    public static MapDef Build(MapFile f)
    {
        var m = new MapDef { Width = (float)f.width, Height = (float)f.height, YTop = f.yTop, LonCut = f.lonCut, Areas = f.areas };
        int n = m.SectorCount = f.sectors.region.Length;
        m.SectorRegion = f.sectors.region; m.SectorKm2 = f.sectors.km2; m.SectorHeight = f.sectors.height; m.SectorTerrain = f.sectors.terrain.Select(t => (Terrain)t).ToArray();
        m.SX = f.sectors.x.Select(v => (float)v).ToArray(); m.SY = f.sectors.y.Select(v => (float)v).ToArray(); m.SLat = f.sectors.lat.Select(v => (float)v).ToArray(); m.SectorCs = f.sectors.cs; m.SectorEn = f.sectors.en;
        var links = Enumerable.Range(0, n).Select(_ => new List<Link>()).ToArray();
        foreach (var a in f.adjacency) { links[a[0]].Add(new(a[1], Math.Max(8, a[2]), a[3] != 0, -1)); links[a[1]].Add(new(a[0], Math.Max(8, a[2]), a[3] != 0, -1)); }
        foreach (var a in f.straits) { links[a[0]].Add(new(a[1], Math.Max(8, a[2]), true, a[3])); links[a[1]].Add(new(a[0], Math.Max(8, a[2]), true, a[3])); }
        m.Links = links.Select(l => l.OrderBy(x => x.To).ToArray()).ToArray();
        m.SectorZones = Enumerable.Range(0, n).Select(_ => Array.Empty<int>()).ToArray();
        foreach (var g in f.coasts.GroupBy(c => c[0])) m.SectorZones[g.Key] = g.Select(c => c[1]).ToArray();
        static int I(object o) => o is System.Text.Json.JsonElement e ? (int)Math.Round(e.GetDouble()) : Convert.ToInt32(o);
        static double D(object o) => o is System.Text.Json.JsonElement e ? e.GetDouble() : Convert.ToDouble(o);
        static string S(object o) => o is System.Text.Json.JsonElement e ? e.GetString() ?? "" : o.ToString() ?? "";
        m.Seas = f.seas.Select((s, i) => new SeaDef { Id = i, Cs = s.cs, En = s.en, X = (float)s.x, Y = (float)s.y, Lat = (float)s.lat, Km2 = s.km2, Deep = s.deep != 0 }).ToArray();
        foreach (var s in m.Seas) s.CoastSectors = Enumerable.Range(0, n).Where(i => m.SectorZones[i].Contains(s.Id)).ToArray();
        m.Regions = f.regions.Select((r, i) => new RegionDef
        {
            Id = i, Area = r.area, Center = r.center, Pop = r.pop, Infra = r.infra, Km2 = r.km2, Industry = r.ind, Cs = r.cs, En = r.en, Sectors = r.sectors, Zones = r.zones, Resources = r.res,
            PortSector = r.port?[0] ?? -1, PortZone = r.port?[1] ?? -1, PortLevel = r.port?[2] ?? 0, X = m.SX[r.center], Y = m.SY[r.center], Lat = m.SLat[r.center],
            Rough = (int)r.sectors.Average(s => m.SectorTerrain[s] switch { Terrain.Mountains => 100, Terrain.Hills => 45, Terrain.Jungle => 80, Terrain.Desert => 60, Terrain.Marsh => 70, Terrain.Tundra => 80, Terrain.Forest => 25, _ => 0 }),
            Cities = r.cities.Select(c => new City { Cs = S(c[0]), En = S(c[1]), X = (float)D(c[2]), Y = (float)D(c[3]), Pop = I(c[4]), Sector = I(c[5]), Capital = I(c[6]) != 0 }).ToArray(),
        }).ToArray();
        int R = m.Regions.Length; m.Nodes = R + m.Seas.Length;
        var edges = new List<Edge>(); var seen = new SortedDictionary<(int, int), (int km, int cnt)>();
        for (int s = 0; s < n; s++) foreach (var l in m.Links[s]) if (l.To > s)
            {
                int a = m.SectorRegion[s], b = m.SectorRegion[l.To]; if (a == b) continue; var k = (Math.Min(a, b), Math.Max(a, b));
                seen[k] = seen.TryGetValue(k, out var v) ? (v.km, v.cnt + 1) : (Math.Max(20, m.Dist(m.Regions[a].Center, m.Regions[b].Center)), 1);
            }
        foreach (var (k, v) in seen) edges.Add(new() { A = k.Item1, B = k.Item2, Km = v.km, Kind = EdgeKind.Land, Border = v.cnt });
        foreach (var r in m.Regions) if (r.PortZone >= 0) edges.Add(new() { A = r.Id, B = R + r.PortZone, Km = Math.Min(400, 60 + m.Dist(r.PortSector, r.Center)), Kind = EdgeKind.Port });
        foreach (var l in f.seaLinks) edges.Add(new() { A = R + I(l[0]), B = R + I(l[1]), Km = Math.Max(80, I(l[2])), Kind = EdgeKind.Sea, Gate = S(l[3]) });
        for (int i = 0; i < edges.Count; i++) edges[i].Id = i;
        m.Edges = edges.ToArray();
        var ne = Enumerable.Range(0, m.Nodes).Select(_ => new List<int>()).ToArray(); foreach (var e in edges) { ne[e.A].Add(e.Id); ne[e.B].Add(e.Id); }
        m.NodeEdges = ne.Select(x => x.ToArray()).ToArray();
        foreach (var r in m.Regions) r.Neighbours = m.NodeEdges[r.Id].Where(e => m.Edges[e].Kind == EdgeKind.Land).Select(e => m.Edges[e].A == r.Id ? m.Edges[e].B : m.Edges[e].A).ToArray();
        foreach (var s in m.Seas) s.Links = m.NodeEdges[R + s.Id].Select(e => m.Edges[e]).Where(e => e.Kind == EdgeKind.Sea).Select(e => ((e.A == R + s.Id ? e.B : e.A) - R, e.Km, e.Gate)).ToArray();
        return m;
    }

    /// <summary>Air zones from the file; without one every region is a zone of its own (small test maps).</summary>
    public void SetAirZones(AirZoneFile[] f)
    {
        AirZoneOf = new int[Regions.Length]; if (f.Length == 0) f = [.. Regions.Select(r => new AirZoneFile { cs = r.Cs, en = r.En, regions = [r.Id] })];
        AirZones = f.Select((z, i) =>
        {
            foreach (int r in z.regions) AirZoneOf[r] = i; double km = z.regions.Sum(r => (double)Regions[r].Km2); float x0 = Regions[z.regions[0]].X; float Near(float x) => x - x0 > Width / 2 ? x - Width : x0 - x > Width / 2 ? x + Width : x;
            float x = (float)(z.regions.Sum(r => Near(Regions[r].X) * (double)Regions[r].Km2) / km), y = (float)(z.regions.Sum(r => Regions[r].Y * (double)Regions[r].Km2) / km); int hub = z.regions.MinBy(r => (Near(Regions[r].X) - x) * (Near(Regions[r].X) - x) + (Regions[r].Y - y) * (Regions[r].Y - y));
            return new AirZone { Id = i, Cs = z.cs, En = z.en, Regions = z.regions, Hub = hub, Km2 = (int)km, X = Regions[hub].X, Y = Regions[hub].Y };
        }).ToArray();
    }
    public AirZone AirZoneAt(int region) => AirZones[AirZoneOf[region]];
    public int AirHub(int region) => (uint)region < AirZoneOf.Length ? AirZones[AirZoneOf[region]].Hub : region;
    public string AirName(int region, bool en) => (uint)region < AirZoneOf.Length ? (en ? AirZoneAt(region).En : AirZoneAt(region).Cs) : "–";

    public double LatOf(double y) => (Math.Atan(Math.Exp((YTop - y) * Math.PI / 180 / 1.25)) - Math.PI / 4) / 0.4 * 180 / Math.PI;
    /// <summary>Great circle distance between sector centres, rounded to km (load time and planning only).</summary>
    public int Dist(int a, int b) => (int)Math.Round(DistXY(SX[a], SLat[a], SX[b], SLat[b]));
    public static double DistXY(double xa, double la, double xb, double lb)
    {
        double r = Math.PI / 180, c = Math.Sin(la * r) * Math.Sin(lb * r) + Math.Cos(la * r) * Math.Cos(lb * r) * Math.Cos((xa - xb) * r); return 6371 * Math.Acos(Math.Clamp(c, -1, 1));
    }
    // distances asked for over and over are computed once
    readonly System.Collections.Concurrent.ConcurrentDictionary<int, int> _near = new();
    public int DistRegions(int a, int b) => a == b ? 0 : _near.TryGetValue(Math.Min(a, b) * 4096 + Math.Max(a, b), out int v) ? v : _near[Math.Min(a, b) * 4096 + Math.Max(a, b)] = Dist(Regions[Math.Min(a, b)].Center, Regions[Math.Max(a, b)].Center);
    public int DistRegionSea(int r, int z) { int k = -1 - (r * 4096 + z); return _near.TryGetValue(k, out int v) ? v : _near[k] = (int)Math.Round(DistXY(Regions[r].X, Regions[r].Lat, Seas[z].X, Seas[z].Lat)); }
    public int DistSeas(int a, int b) => (int)Math.Round(DistXY(Seas[a].X, Seas[a].Lat, Seas[b].X, Seas[b].Lat));
}
