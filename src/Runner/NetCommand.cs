using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using HollowArmistice.Content;
using HollowArmistice.Session;
using HollowArmistice.Session.Net;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Runner;

/// <summary>A shared game of separate programs on this computer: the host starts every guest as a process of its own, kills one of them and waits for its return.</summary>
public static class NetCommand
{
    const string Version = "net-test";
    static readonly (string name, string tag, string areas)[] Guests =
    [
        ("Anna", "CZE", ""), ("Bara", "GER", "army,air,navy"), ("Cyril", "GER", "politics,diplomacy,economy"), ("Dana", "FRA", ""), ("Emil", "UKG", ""), ("Franta", "SOV", ""), ("Gita", "POL", ""),
    ];
    public static int Run(Args o) => o.Has("join") ? Guest(o) : Host(o);

    static int Host(Args o)
    {
        int days = o.Int("days", 30), bad = 0; var content = WorldLoader.Load(new DataFiles(DataFiles.FindRoot())); string dir = Directory.CreateTempSubdirectory("kh-net").FullName; var log = new ConcurrentQueue<string>(); var procs = new Process[Guests.Length];
        void Check(bool ok, string what) { Console.WriteLine((ok ? "  ok   " : "  CHYBA ") + what); if (!ok) bad++; }
        using var h = new NetHost("Zkouška procesů", "Hostitel", Version, content.Fingerprint, 0, IPAddress.Loopback, false) { ViewEvery = TimeSpan.FromMilliseconds(300) };
        bool Until(Func<bool> done, int seconds = 60) { var t = Stopwatch.StartNew(); while (!done()) { h.Pump(); Thread.Sleep(3); if (t.Elapsed.TotalSeconds > seconds) return false; } return true; }
        Process Launch(int i)
        {
            string exe = Environment.ProcessPath!; var p = new ProcessStartInfo(exe) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false }; if (Path.GetFileNameWithoutExtension(exe) == "dotnet") p.ArgumentList.Add(typeof(NetCommand).Assembly.Location);
            foreach (var a in new[] { "net", "--join", h.Port.ToString(), "--name", Guests[i].name, "--country", Guests[i].tag, "--token", Path.Combine(dir, Guests[i].name) }) p.ArgumentList.Add(a); if (Guests[i].areas != "") { p.ArgumentList.Add("--areas"); p.ArgumentList.Add(Guests[i].areas); }
            var r = Process.Start(p)!; r.OutputDataReceived += (_, e) => { if (e.Data != null) log.Enqueue(e.Data); }; r.ErrorDataReceived += (_, e) => { if (e.Data != null) log.Enqueue(Guests[i].name + " CHYBA " + e.Data); }; r.BeginOutputReadLine(); r.BeginErrorReadLine(); return r;
        }
        Seat? Seat(string name) => h.Lobby.Seats.Find(s => s.Name == name); int orders = 0; h.Ordered += (_, _, r) => { if (r.Ok) orders++; };
        try
        {
            for (int i = 0; i < procs.Length; i++) procs[i] = Launch(i); Check(h.Take("host", "USA", [], false) == "", "hostitel vede Spojené státy");
            Check(Until(() => h.Lobby.Seats.Count == 8 && h.CanStart() == ""), $"připojeno a připraveno {h.Lobby.Seats.Count(s => s.Connected)} hráčů z 8, každý host je samostatný proces"); if (bad > 0) return 1;
            var w = WorldFactory.Create(content, "1937", new GameSettings { Scenario = "1937", Seed = 77 }); Check(h.Start(w) == "", "kampaň 1937 začala"); h.Pause("host", false); long end = w.Hour + 24L * days, half = w.Hour + 12L * days; bool killed = false; var clock = Stopwatch.StartNew();
            while (w.Hour < end)
            {
                if (!killed && w.Hour >= half)
                {
                    killed = true; procs[0].Kill(); procs[0].WaitForExit(); Check(Until(() => Seat("Anna") is { Connected: false }), "násilně ukončený program hostitel pozná"); Check(h.Lobby.Paused, "čas se zastavil"); string id = Seat("Anna")!.Id;
                    procs[0] = Launch(0); Check(Until(() => Seat("Anna") is { Connected: true }) && Seat("Anna")!.Id == id && h.Lobby.Seats.Count == 8, "nově spuštěný program se vrátil na stejné místo"); h.Pause("host", false);
                }
                w.Step(); h.Pump(); Thread.Sleep(12);
            }
            double run = clock.Elapsed.TotalSeconds; h.Pause("host", true); h.Say("host", "check"); string Expected(string tag) => $"{w.Hour} {w.Tag(tag)!.TaxRate} {w.Tag(tag)!.ReserveDays}";
            bool all = Until(() => Guests.All(g => h.Lobby.Chat.Any(c => c.Name == g.name && c.Text == Expected(g.tag)))); foreach (var g in Guests) Check(h.Lobby.Chat.Any(c => c.Name == g.name && c.Text == Expected(g.tag)), $"{g.name} ({g.tag}) vidí stejnou hodinu a hodnoty svého státu jako hostitel");
            Check(orders > 7 * 3, $"rozkazů přijato {orders}"); Console.WriteLine($"{days} dní za {run:0} s; odesláno: {string.Join(", ", h.Links())}");
        }
        finally { h.Dispose(); foreach (var p in procs) if (p != null) { if (!p.WaitForExit(8000)) { p.Kill(); Check(false, "host se sám neukončil"); } p.WaitForExit(); } Directory.Delete(dir, true); }
        Check(log.Any(l => l.StartsWith("Bara:") && l.Contains("(net.not_your_area)")) && log.Count(l => l.Contains(" 0 odmítnuty")) == 6, "rozkazy mimo svěřený úřad dostala odmítnuté jen Bara, která vede armádu");
        foreach (var l in log) Console.WriteLine("  " + l); if (log.Any(l => l.Contains("CHYBA"))) bad++; Console.WriteLine(bad == 0 ? "síť: v pořádku" : $"síť: chyb {bad}"); return bad == 0 ? 0 : 1;
    }

    static int Guest(Args o)
    {
        var content = WorldLoader.Load(new DataFiles(DataFiles.FindRoot())); string file = o.Str("token"), name = o.Str("name"); string[] areas = o.Str("areas") is { Length: > 0 } a ? a.Split(',') : []; bool economy = areas.Length == 0 || areas.Contains("economy"), back = File.Exists(file);
        using var c = new NetClient("127.0.0.1", o.Int("join", 0), name, Version, content.Fingerprint, "", back ? File.ReadAllText(file) : ""); int ok = 0, no = 0; bool answered = false, took = back; long next = 0; string why = ""; c.Result += (_, r) => { if (r.Ok) ok++; else { no++; why = r.Reason.Key; } }; var idle = Stopwatch.StartNew(); long seen = 0, bytes = 0;
        while (c.Link is not (LinkState.Refused or LinkState.Closed) && idle.Elapsed.TotalSeconds < 90)
        {
            c.Pump(); bytes = Math.Max(bytes, c.BytesIn); Thread.Sleep(3); if (c.Link != LinkState.Joined) continue; if (!File.Exists(file)) File.WriteAllText(file, c.Token);
            if (!took) { took = true; c.Take(o.Str("country"), areas, false); } if (c.Me is { Country.Length: > 0, Ready: false } && c.Lobby is { Running: false }) { c.Ready(true); Thread.Sleep(100); } if (c.State == null) continue; if (c.ViewHour != seen) { seen = c.ViewHour; idle.Restart(); }
            var me = c.State.Countries.First(x => x.Tag == o.Str("country")); bool check = c.Lobby!.Chat.Any(m => m.Text == "check");
            if (check) { if (!answered && c.ViewHour == c.Lobby.Hour) { answered = true; c.Say($"{c.ViewHour} {me.TaxRate} {me.ReserveDays}"); } }
            else if (c.ViewHour >= next) { next = c.ViewHour + 24 * 3; int v = 20 + (int)(c.ViewHour / 24 % 20); c.Order(new Command("reserve_days", ("value", v.ToString())), c.ViewHour); if (economy) c.Order(new Command("budget", ("item", "tax"), ("value", (400 + v).ToString())), c.ViewHour); }
        }
        Console.WriteLine($"{name}: proces {Environment.ProcessId}{(back ? " po návratu" : "")}, pohledů {c.Views}, přijato {bytes / 1024} kB, rozkazy {ok} přijaty / {no} odmítnuty{(why == "" ? "" : " (" + why + ")")}, konec: {c.Refusal?.Key}"); return c.Refusal?.Key == "net.host_left" ? 0 : 1;
    }
}
