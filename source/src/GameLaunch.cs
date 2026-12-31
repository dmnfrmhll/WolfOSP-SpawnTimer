using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

partial class ControlPanel
{
    static readonly string wolfPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), @"Return to Castle Wolfenstein 1.4\WolfOSP\WolfOSP.x86.exe");
    string selectedGame;
    void EnableLayer(ProcessStartInfo info)
    {
        string folder = PortableLayer();
        var env = info.EnvironmentVariables;
        string key = String.IsNullOrEmpty(env["VK_LAYER_PATH"]) ? "VK_ADD_LAYER_PATH" : "VK_LAYER_PATH";
        env[key] = folder + (String.IsNullOrEmpty(env[key]) ? "" : ";" + env[key]);
        env["VK_INSTANCE_LAYERS"] = "VK_LAYER_RTCW_spawn_timer" + (String.IsNullOrEmpty(env["VK_INSTANCE_LAYERS"]) ? "" : ";" + env["VK_INSTANCE_LAYERS"]);
        OpenOverlay();
    }

    static readonly string profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), @"WolfOSP\osp");
    Button choose, play;
    ToolTip pathTip = new ToolTip();
    Button LaunchButton(int y, string label, Color bg)
    {
        var b = new Button
        {
            Bounds = new Rectangle(34, y, 372, 45),
            Text = label,
            BackColor = bg,
            ForeColor = Color.White,
            Cursor = Cursors.Hand,
            FlatStyle = FlatStyle.Flat,
            UseMnemonic = false,
            AutoEllipsis = true,
            Font = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel)
        };
        b.FlatAppearance.BorderColor = bg == Red ? Red : Color.FromArgb(71, 67, 69);
        b.FlatAppearance.MouseOverBackColor = bg == Red ? Color.FromArgb(201, 15, 32) : Color.FromArgb(46, 27, 29);
        Controls.Add(b);
        return b;
    }

    void InitLauncher()
    {
        play = LaunchButton(420, "RUN GAME", Color.FromArgb(212, 16, 34));
        play.Bounds = new Rectangle(34, 420, 311, 51);
        choose = LaunchButton(420, "", Color.FromArgb(22, 22, 24));
        choose.Bounds = new Rectangle(355, 420, 51, 51);
        choose.AccessibleName = "Select WolfOSP";
        choose.Paint += delegate (object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(Color.White, 1.7f))
            {
                e.Graphics.DrawLines(pen, new[] { new Point(15, 33), new Point(15, 18), new Point(23, 18), new Point(26, 21), new Point(36, 21), new Point(36, 33), new Point(15, 33) });
                e.Graphics.DrawLine(pen, 15, 24, 36, 24);
            }
        };
        play.TabIndex = 1;
        choose.TabIndex = 2;
        help.TabIndex = 3;
        choose.Click += delegate
        {
            WolfMenu();
        };
        play.Click += delegate
        {
            LaunchGame();
        };
        Disposed += delegate
        {
            pathTip.Dispose();
        };
        string adjacent = Path.Combine(Application.StartupPath, "WolfOSP.x86.exe");
        string path = File.Exists(adjacent) ? adjacent : wolfPath;
        try
        {
            string saved = File.ReadAllText(file + ".game").Trim();
            if (File.Exists(saved) && ValidGame(saved))
                path = saved;
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        SelectGame(path, false);
    }

    static bool ValidGame(string path)
    {
        return Path.IsPathRooted(path) && String.Equals(Path.GetFileName(path), "WolfOSP.x86.exe", StringComparison.OrdinalIgnoreCase);
    }

    void WolfMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Select WolfOSP.x86.exe...", null, delegate
        {
            BrowseGame();
        }).Enabled = launched == null;
        menu.Items.Add("Vulkan   /   Built in", null, delegate
        {
            MessageBox.Show(this, "Select Vulkan in WolfOSP and restart with RUN GAME. RTSS is unnecessary. Use overlays only where allowed.", "WolfOSP");
        });
        menu.Items.Add("OpenGL1 + Rend2   /   RTSS download guide", null, delegate
        {
            RtssGuide();
        });
        menu.Closed += delegate
        {
            if (IsHandleCreated)
                BeginInvoke(new Action(menu.Dispose));
            else
                menu.Dispose();
        };
        menu.Show(choose, new Point(choose.Width, 0), ToolStripDropDownDirection.AboveLeft);
    }

    void SelectGame(string path, bool save)
    {
        selectedGame = path;
        pathTip.SetToolTip(choose, "Select WolfOSP\n" + path);
        pathTip.SetToolTip(play, "Run WolfOSP" + "\n" + path);
        if (save)
            try
            {
                File.WriteAllText(file + ".game", path);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Could not remember game");
            }
    }

    bool BrowseGame()
    {
        using (var dlg = new OpenFileDialog
        {
            Title = "Select WolfOSP.x86.exe",
            Filter = "WolfOSP (32-bit)|WolfOSP.x86.exe",
            RestoreDirectory = true,
            CheckFileExists = true
        }

        )
        {
            if (File.Exists(selectedGame))
                dlg.InitialDirectory = Path.GetDirectoryName(selectedGame);
            if (dlg.ShowDialog(this) != DialogResult.OK)
                return false;
            if (!ValidGame(dlg.FileName))
            {
                MessageBox.Show(this, "Choose WolfOSP.x86.exe.");
                return false;
            }

            SelectGame(dlg.FileName, true);
            return true;
        }
    }

    void LaunchGame()
    {
        if (launched != null && !launched.HasExited)
        {
            launched.Refresh();
            var h = launched.MainWindowHandle;
            if (h != IntPtr.Zero)
            {
                ShowWindow(h, 9);
                SetForegroundWindow(h);
            }

            return;
        }

        if (File.Exists(selectedGame) || BrowseGame())
            StartSelected(selectedGame);
    }

    ProcessStartInfo GameInfo(string path)
    {
        if (!ValidGame(path) || !File.Exists(path))
            throw new FileNotFoundException("Choose WolfOSP.x86.exe.");
        string folder = Path.GetDirectoryName(path);
        var info = new ProcessStartInfo(path)
        {
            WorkingDirectory = folder,
            UseShellExecute = false
        };
        using (var r = new BinaryReader(File.OpenRead(path)))
        {
            r.BaseStream.Position = 60;
            int offset = r.ReadInt32();
            r.BaseStream.Position = offset;
            if (r.ReadUInt32() != 0x4550 || r.ReadUInt16() != 332)
                throw new IOException("Choose the 32-bit WolfOSP client.");
        }

        info.Arguments = "+set logfile 2";
        return info;
    }

    async void StartSelected(string path)
    {
        if (preparing)
            return;
        try
        {
            if (launched != null && !launched.HasExited)
            {
                MessageBox.Show(this, "Exit the current game before starting another session.");
                return;
            }

            foreach (var proc in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(path)))
            {
                using (proc)
                {
                    MessageBox.Show(this, "Exit the running game first, then click RUN GAME to start it with the timer.");
                    return;
                }
            }

            CloseTeam();
            var info = GameInfo(path);
            if (!await PrepareRtss() || IsDisposed || Disposing)
                return;
            EnableLayer(info);
            Directory.CreateDirectory(profile);
            PrepareTeam(info);
            launched = Process.Start(info);
            play.Text = "RETURN TO GAME";
            WindowState = FormWindowState.Minimized;
        }
        catch (Exception e)
        {
            CloseOverlay();
            CloseTeam();
            MessageBox.Show(this, e.Message, "Run game");
        }
    }
}