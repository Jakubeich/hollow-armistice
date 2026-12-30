using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Rules;

namespace HollowArmistice.Simulation.World;

/// <summary>Moisture drifts with the prevailing wind from region to region; temperature follows latitude, season and height.</summary>
public sealed class WeatherSystem(WorldSim w)
{
    int[]? upwind; int[] height = [];
    void Prepare()
    {
        var m = w.Map; upwind = new int[w.R]; height = new int[w.R];
        for (int r = 0; r < w.R; r++)
        {
            var d = m.Regions[r]; height[r] = (int)d.Sectors.Average(s => m.SectorHeight[s]); bool east = Math.Abs(d.Lat) < 25; int best = -1; float bx = 0;
            foreach (int q in d.Neighbours) { float dx = m.Regions[q].X - d.X; if (Math.Abs(dx) > 90) continue; if (east) dx = -dx; if (dx < bx) { bx = dx; best = q; } }
            upwind[r] = best;
        }
    }
    public static int BaseTemp(float lat, int dayOfYear, int height, bool day)
    {
        int a = (int)Math.Abs(lat); int d = ((dayOfYear + 10) % 365); int half = d < 183 ? d : 365 - d; if (lat < 0) half = 182 - half; int season = half * 200 / 182 - 100;   // -100 winter .. 100 summer
        int amp = a < 12 ? 2 : Math.Min(18, (a - 8) * 2 / 5); int t = (a < 23 ? 27 : 27 - (a - 23) * 27 / 32) + amp * season / 100 - Math.Max(0, height - 8) / 5; return t + (day ? 3 : -4);
    }
    public void Step()
    {
        if (upwind == null) Prepare();
        var rng = w.S.Rng.Weather; var now = w.Now; int doy = now.DayOfYear; var regs = w.S.Regions; var old = new int[w.R]; for (int i = 0; i < w.R; i++) old[i] = regs[i].Wet;
        for (int r = 0; r < w.R; r++)
        {
            var d = w.Map.Regions[r]; var s = regs[r]; bool coast = d.Zones.Length > 0; int src = upwind![r] >= 0 ? old[upwind[r]] : coast ? 420 : 250;
            int lat = (int)Math.Abs(d.Lat); int climate = lat < 12 ? 560 : lat < 32 ? 250 : lat < 62 ? 440 : 380; if (coast) climate += 70; if (lat is >= 8 and < 30 && d.X is > 230 and < 310) climate += (now.Month is >= 6 and <= 9) == d.Lat > 0 ? 260 : -160;   // monsoon
            var ter = w.Map.SectorTerrain[d.Center]; if (ter == Terrain.Desert) climate = 90;
            int wet = (old[r] * 5 + src * 3 + climate * 2) / 10 + rng.Range(-130, 130); s.Wet = Math.Clamp(wet, 0, 1000);
            bool day = GameClock.IsDay(now, (int)d.Lat, (int)(d.X + w.Map.LonCut)); int t = BaseTemp(d.Lat, doy, height[r], day) + rng.Range(-3, 3) + (s.Wet > 600 ? -2 : 0); s.Temp = (s.Temp * 2 + t) / 3;
            var x = s.Wet switch { < 380 => Weather.Clear, < 560 => Weather.Overcast, < 720 => Weather.Rain, < 850 => Weather.HeavyRain, _ => Weather.Thunder };
            if (s.Temp <= 0 && s.Wet >= 560) x = Weather.Snow; else if (s.Temp < -8) x = Weather.Frost; else if (s.Temp > 33 && s.Wet < 500) x = Weather.Heat;
            else if (x == Weather.Overcast && now.Month is 10 or 11 or 2 && rng.Next(100) < 30 && lat > 30) x = Weather.Fog;
            s.SnowCm = Math.Clamp(s.SnowCm + (x == Weather.Snow ? 4 : 0) - (s.Temp > 0 ? 2 + s.Temp : 0), 0, 90);
            if (s.SnowCm == 0 && (x == Weather.Clear || x == Weather.Overcast) && now.Month is 3 or 4 or 10 && lat > 45 && s.Wet > 330 && d.Infra < 6) x = Weather.Mud;
            if (x is Weather.HeavyRain or Weather.Thunder && rng.Next(1000) < 6 && d.Rough < 60) { x = Weather.Flood; s.Dmg[(int)Bld.Road] = Math.Min(900, s.Dmg[(int)Bld.Road] + 60); s.Dmg[(int)Bld.Bridge] = Math.Min(900, s.Dmg[(int)Bld.Bridge] + 80); if (s.Admin >= 0) w.Log("weather", 1, new("log.flood", "#r" + r), s.Admin, r); }
            s.Weather = x; int f = (s.Wet * 2 + src * 5 + climate * 2) / 9; s.ForecastSure = Math.Clamp(820 - Math.Abs(src - s.Wet) / 2, 350, 900); f += rng.Range(-120, 120) * (1000 - s.ForecastSure) / 400;
            s.Forecast = (int)(f switch { < 380 => Weather.Clear, < 560 => Weather.Overcast, < 720 => s.Temp <= 0 ? Weather.Snow : Weather.Rain, _ => s.Temp <= 0 ? Weather.Snow : Weather.HeavyRain });
        }
        foreach (var z in w.S.Seas.Select((s, i) => (s, d: w.Map.Seas[i])))
        {
            int lat = Math.Abs((int)z.d.Lat); int b = lat < 25 ? 150 : lat < 40 ? 250 : 380; bool winter = GameClock.SeasonAt(now, z.d.Lat < 0) == Season.Winter; if (winter) b += 130;
            z.s.Storm = Math.Clamp((z.s.Storm * 7 + b * 3) / 10 + rng.Range(-140, 140), 0, 1000); z.s.Weather = z.s.Storm > 680 ? Weather.SeaStorm : z.s.Storm > 480 ? Weather.Rain : rng.Next(100) < 9 ? Weather.Fog : z.s.Storm > 300 ? Weather.Overcast : Weather.Clear;
        }
    }
    /// <summary>March speed factor in permille.</summary>
    public int Ground(int region) => w.S.Regions[region].Weather switch { Weather.Rain => 900, Weather.HeavyRain => 780, Weather.Thunder => 780, Weather.Snow => 700, Weather.Frost => 880, Weather.Mud => 600, Weather.Flood => 450, Weather.Fog => 900, Weather.Heat => 920, _ => 1000 } * (1000 - Math.Min(300, w.S.Regions[region].SnowCm * 6)) / 1000;
    public int Flying(Weather x) => x switch { Weather.Clear => 1000, Weather.Overcast => 850, Weather.Rain => 600, Weather.HeavyRain => 300, Weather.Thunder => 150, Weather.Snow => 400, Weather.Frost => 850, Weather.Fog => 200, Weather.SeaStorm => 100, Weather.Flood => 500, _ => 900 };
    public int Seeing(Weather x) => x switch { Weather.Fog => 350, Weather.HeavyRain => 600, Weather.Thunder => 550, Weather.Snow => 600, Weather.Rain => 800, Weather.SeaStorm => 400, _ => 1000 };
}
