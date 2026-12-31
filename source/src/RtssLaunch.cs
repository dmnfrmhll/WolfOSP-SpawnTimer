using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

partial class ControlPanel
{
    bool preparing;
    static string RtssExe()
    {
        string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "RivaTuner Statistics Server", "RTSS.exe");
        if (File.Exists(path))
            return path;
        try
        {
            using (var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32))
            using (var key = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\RTSS"))
            {
                if (key != null)
                {
                    string uninstaller = Convert.ToString(key.GetValue("UninstallString")).Trim().Trim('"');
                    if (Path.IsPathRooted(uninstaller) && String.Equals(Path.GetFileName(uninstaller), "Uninstall.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        string custom = Path.Combine(Path.GetDirectoryName(uninstaller), "RTSS.exe");
                        if (File.Exists(custom))
                            return custom;
                    }
                }
            }
        }
        catch (IOException)
        {
        }
        catch (System.Security.SecurityException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        return path;
    }

    static bool NeedsRtss(string cfg)
    {
        if (!File.Exists(cfg))
            return false;
        string renderer = "";
        foreach (string line in File.ReadLines(cfg))
        {
            var m = System.Text.RegularExpressions.Regex.Match(line, @"^\s*seta?\s+cl_renderer\s+""?(\w+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (m.Success)
                renderer = m.Groups[1].Value;
        }

        return renderer.Equals("opengl1", StringComparison.OrdinalIgnoreCase) || renderer.Equals("rend2", StringComparison.OrdinalIgnoreCase);
    }

    static bool RtssReady()
    {
        try
        {
            using (var m = MemoryMappedFile.OpenExisting("RTSSSharedMemoryV2", MemoryMappedFileRights.Read))
            using (var v = m.CreateViewAccessor(0, 40, MemoryMappedFileAccess.Read))
                return v.ReadInt32(0) == 0x52545353 && v.ReadInt32(4) >= 0x2000e && v.ReadInt32(4) < 0x30000;
        }
        catch (FileNotFoundException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    static void StartRtss()
    {
        if (RtssReady())
            return;
        var existing = Process.GetProcessesByName("RTSS");
        foreach (var proc in existing)
            proc.Dispose();
        if (existing.Length == 0)
        {
            string exe = RtssExe();
            using (var p = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe), WindowStyle = ProcessWindowStyle.Hidden }))
            {
            }
        }

        for (int n = 0; n < 100; n++)
        {
            if (RtssReady())
                return;
            Thread.Sleep(100);
        }

        throw new IOException("RTSS did not open its on-screen display interface within 10 seconds.");
    }

    void RtssGuide()
    {
        const string url = "https://www.guru3d.com/download/rtss-rivatuner-statistics-server-download/";
        const string guide = "Vulkan works without RTSS.\n\nOpenGL1 and Rend2\n1. Download RivaTuner Statistics Server from Guru3D.\n2. Extract the ZIP, run RTSSSetup and start RTSS.\n3. Turn on Show On-Screen Display. Leave RTSS running in the system tray.\n4. Return here and click RUN GAME. Use only where overlays are allowed.\n\nOpen the Guru3D download page?";
        if (MessageBox.Show(this, guide, "WolfOSP overlay setup", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception)
            {
                MessageBox.Show(this, url, "Open this address in your browser");
            }
        }
    }

    async Task<bool> PrepareRtss()
    {
        if (!NeedsRtss(Path.Combine(profile, "wolfconfig_mp.cfg")) || RtssReady())
            return true;
        if (!File.Exists(RtssExe()))
        {
            RtssGuide();
            return false;
        }

        preparing = true;
        choose.Enabled = play.Enabled = false;
        play.Text = "STARTING RTSS";
        try
        {
            await Task.Run((Action)StartRtss);
            return true;
        }
        catch (Exception e)
        {
            MessageBox.Show(this, e.Message + "\nStart RTSS manually and try again.", "OpenGL1 / Rend2");
            return false;
        }
        finally
        {
            preparing = false;
            if (!IsDisposed && !Disposing)
            {
                play.Text = "RUN GAME";
                choose.Enabled = play.Enabled = true;
            }
        }
    }
}