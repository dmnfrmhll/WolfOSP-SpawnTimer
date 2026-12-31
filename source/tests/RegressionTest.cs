using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;

partial class ControlPanel
{
    public static int Regression()
    {
        using (var c = new ControlPanel())
        {
            c.file = Path.GetFullPath("rtss-test.ini");
            var r = new Rectangle(0, 0, 1920, 1080);
            c.hud.mine = 1;
            c.large = true;
            c.SetSplit(true);
            c.hud.nx = 4580;
            c.hud.ny = 180;
            c.other.nx = 5420;
            c.other.ny = 180;
            Hud.palette = new[]
            {
                Color.FromArgb(0, 127, 255),
                Color.Red
            };
            foreach (var w in c.hud.waves)
            {
                w.seconds = 30;
                w.start = 0;
                w.manuallySet = false;
            }

            var a = c.RtssText(r, 6000, 2);
            Console.WriteLine(a);
            if (!a.Contains(">24<S>") || !a.Contains(">00<S>") || !a.Contains("007FFF") || !a.Contains("FF0000"))
                return 2;
            c.hud.waves[0].manuallySet = true;
            c.hud.waves[0].start = 17000;
            var b = c.RtssText(r, 40000, 2);
            Console.WriteLine(b);
            if (!b.Contains(">7<S>") || b.Contains(">07<S>"))
                return 3;
            c.other.nx = 7200;
            if (c.RtssText(r, 40000, 2) == b)
                return 4;
            c.SetSplit(false);
            c.large = false;
            Console.WriteLine(c.RtssText(r, 40000, 1));
            var info = new System.Diagnostics.ProcessStartInfo("WolfOSP.x86.exe")
            {
                UseShellExecute = false
            };
            c.EnableLayer(info);
            if (!info.EnvironmentVariables["VK_INSTANCE_LAYERS"].Contains("VK_LAYER_RTCW_spawn_timer") || info.Arguments.Contains("hud"))
                return 5;
            c.CloseOverlay();
            return 0;
        }
    }
}

class RegressionTest
{
    [STAThread]
    public static int Main()
    {
        return ControlPanel.Regression();
    }
}