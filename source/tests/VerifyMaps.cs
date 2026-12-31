using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;

partial class ControlPanel
{
    static void CheckEstimate()
    {
        using (var c = new ControlPanel())
        {
            foreach (int allies in new[] { 20, 25, 30 })
            {
                int axis = allies + 10;
                if (EnemyPeriod(0, axis) != allies || EnemyPeriod(1, allies) != axis)
                    throw new Exception("Wrong 10 second direction");
            }
            if (EnemyPeriod(0, 10) != 0 || EnemyPeriod(1, 0) != 0 || EnemyPeriod(-1, 30) != 0)
                throw new Exception("Invalid or missing interval");
            c.UpdateMatch(new MatchInfo { process = 15, name = "unknown", team = 1 });
            c.hud.mine = 0;
            c.Press(true, 1000);
            c.Press(false, 1050);
            if (c.hud.DisplaySeconds(1, 2000) != 0)
                throw new Exception("Stale enemy period");
            var reader = new CountdownReader();
            int[] values = { 2, 1, 30, 29 };
            for (int i = 0; i < values.Length; i++)
            {
                reader.Observe(values[i], 1000 + i * 1000);
                reader.Observe(values[i], 1300 + i * 1000);
                c.ObserveOwnPeriod(reader.period);
            }
            if (!c.estimatedEnemy || c.hud.DisplaySeconds(1, 5000) != 16 || !c.SayTeam(181, 20, 1).Contains("~"))
                throw new Exception("Axis fallback or phase");
            c.Press(true, 26050);
            c.Press(false, 26100);
            if (!c.estimatedEnemy || c.hud.waves[1].seconds != 20 || c.hud.waves[1].start != 26050)
                throw new Exception("Mouse 5 must only resync");
            c.UpdateMatch(new MatchInfo { process = 15, name = "unknown", team = 2, blue = 20 });
            c.hud.mine = 1;
            if (c.hud.waves[0].seconds != 30 || c.hud.DisplaySeconds(0, 27000) != 0)
                throw new Exception("Allies fallback or team switch");
            c.UpdateMatch(new MatchInfo { process = 15, name = "unknown", team = 2, blue = 20, red = 37 });
            c.ObserveOwnPeriod(30);
            if (c.estimatedEnemy || c.hud.waves[0].seconds != 37 || c.hud.waves[1].seconds != 20)
                throw new Exception("Server priority");
            c.UpdateMatch(new MatchInfo { process = 15, name = "unknown2", team = 2 });
            if (c.hud.waves[0].seconds != 0)
                throw new Exception("Map switch");

            foreach (int team in new[] { 1, 2 })
            {
                c.UpdateMatch(new MatchInfo { process = 15, name = "unlisted40", team = team, serverMs = 45000, observed = 100 });
                c.hud.mine = team - 1;
                c.ObserveOwnPeriod(team == 1 ? 40 : 30);
                c.SyncUnknownMap(90000, 100);
                if (c.hud.DisplaySeconds(0, 90000) != 35 || c.hud.DisplaySeconds(1, 90000) != 15)
                    throw new Exception("Automatic 40/30 countdown");
            }
            c.UpdateMatch(new MatchInfo { process = 15, name = "te_cinema", team = 1, red = 20, blue = 30, serverMs = 53000, observed = 100 });
            c.hud.mine = 0;
            c.SyncUnknownMap(100000, 100);
            if (c.hud.DisplaySeconds(0, 100000) != 7 || c.hud.DisplaySeconds(1, 100000) != 7)
                throw new Exception("Cinema clock");
            c.UpdateMatch(new MatchInfo { process = 15, name = "te_lighthouse", team = 1, red = 30, blue = 20, serverMs = 69650, observed = 200 });
            c.SyncUnknownMap(200000, 200);
            if (c.hud.DisplaySeconds(0, 200000) != 21 || c.hud.DisplaySeconds(1, 200000) != 11)
                throw new Exception("Lighthouse clock");
            c.Press(true, 200100);
            c.Press(false, 200200);
            c.SyncUnknownMap(200300, 500);
            if (c.hud.DisplaySeconds(1, 200300) != 20)
                throw new Exception("Manual override");
            c.UpdateMatch(new MatchInfo { process = 15, name = "newmap", team = 2, serverMs = 45200, observed = 300 });
            c.hud.mine = 1;
            c.ObserveOwnPeriod(20);
            c.hud.waves[1].start = 294000;
            c.SyncUnknownMap(300000, 300);
            if (c.hud.DisplaySeconds(0, 300000) != 14 || !c.estimatedEnemy)
                throw new Exception("HUD alignment");
            c.UpdateMatch(new MatchInfo { process = 15, name = "mp_beach", team = 2, red = 40, blue = 30, serverMs = 45200, observed = 300 });
            c.SyncUnknownMap(300000, 300);
            if (c.hud.DisplaySeconds(0, 300000) != 0)
                throw new Exception("Listed map should wait for Mouse 5");
        }
        Console.WriteLine("Own-wave estimates, marks, chat, resets and server priority passed");
    }

    public static void CheckMaps()
    {
        CheckEstimate();
        using (var c = new ControlPanel())
        {
            int count = 0;
            foreach (string line in File.ReadAllLines("expected.tsv"))
            {
                var row = line.Split('\t');
                c.hud.waves[0].seconds = c.hud.waves[1].seconds = 99;
                c.UpdateMatch(new MatchInfo { process = 15, name = row[0], team = 1 });
                if (c.hud.waves[0].seconds != int.Parse(row[1]) || c.hud.waves[1].seconds != int.Parse(row[2]))
                    throw new Exception(line);
                count++;
            }

            Console.WriteLine(count + " map checks passed");
            c.UpdateMatch(new MatchInfo { process = 15, name = "radar_b4", red = 27, blue = 18, team = 2 });
            if (c.hud.waves[0].seconds != 27 || c.hud.waves[1].seconds != 18)
                throw new Exception("override");
            c.UpdateMatch(new MatchInfo { process = 15, name = "radar_b4", red = 28, team = 2 });
            if (c.hud.waves[0].seconds != 28 || c.hud.waves[1].seconds != 30)
                throw new Exception("partial");
            string dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
            string log = Path.Combine(dir, "rtcwconsole.log");
            string cfg = Path.Combine(dir, "wolfconfig_mp.cfg");
            try
            {
                File.WriteAllText(log, "Loading maps/MP_Brewdog_Bunker_A1.bsp\n");
                var w = new MatchWatch();
                w.Poll(Process.GetCurrentProcess().Id, dir);
                for (int i = 0; i < 200 && w.busy; i++)
                    System.Threading.Thread.Sleep(10);
                if (w.info.name != "mp_brewdog_bunker_a1")
                    throw new Exception("OSP log");
                foreach (string renderer in new[]
                {
                    "vulkan",
                    "opengl1",
                    "rend2"
                }

                )
                {
                    File.WriteAllText(cfg, "seta cl_renderer \"" + renderer + "\"");
                    if (NeedsRtss(cfg) != (renderer != "vulkan"))
                        throw new Exception(renderer);
                }
            }
            finally
            {
                File.Delete(cfg);
                File.Delete(log);
                Directory.Delete(dir);
            }

            Console.WriteLine("Server overrides, OSP log and renderer selection passed");
        }
    }
}

class VerifyMaps
{
    [STAThread]
    public static void Main()
    {
        ControlPanel.CheckMaps();
        int code = ControlPanel.Regression();
        if (code != 0)
            throw new Exception("Overlay test " + code);
        Console.WriteLine("RTSS text and Vulkan layer setup passed");
    }
}