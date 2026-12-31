using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

class Wave
{
    public long start = -1;
    public bool manuallySet, automatic;
    public int seconds = 30;
    public int Left(long now)
    {
        if (start < 0 || seconds <= 0)
            return -1;
        int period = seconds * 1000;
        return period - (int)((now - start) % period);
    }
}

// Catch presses in the transparent space between digits only while on the desktop.
class DragPad : Form
{
    public DragPad()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.Black;
        Opacity = 0.005;
        Cursor = Cursors.SizeAll;
    }

    protected override bool ShowWithoutActivation
    {
        get
        {
            return true;
        }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            p.ExStyle |= 0x8000080;
            return p;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x21)
        {
            m.Result = new IntPtr(3);
            return;
        }

        base.WndProc(ref m);
    }
}

class Hud : Form
{
    readonly DragPad pad = new DragPad();
    public Action dropped;
    public int role = -1, mine = 1;
    public static Color[] palette =
    {
        Color.FromArgb(0, 127, 255),
        Color.Red
    };
    public int Team(int row)
    {
        return row == 0 ? mine : 1 - mine;
    }

    public void RefreshKey()
    {
        var key = Color.Fuchsia;
        while (key.ToArgb() == palette[0].ToArgb() || key.ToArgb() == palette[1].ToArgb())
            key = Color.FromArgb(key.R, key.G + 1, key.B);
        if (BackColor != key)
            BackColor = TransparencyKey = key;
        Invalidate();
    }

    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll")]
    static extern IntPtr WindowFromPoint(Point pt);
    bool leftHeld;
    void StartDrag(Point p)
    {
        if (!editable || dragging)
            return;
        anchor = PointToClient(p);
        dragging = true;
        leftHeld = true;
    }

    public void FollowMouse()
    {
        bool down = GetAsyncKeyState(1) < 0;
        if (!editable || !Visible)
        {
            dragging = false;
            leftHeld = down;
            return;
        }

        Point p = System.Windows.Forms.Cursor.Position;
        if (down && !leftHeld && !dragging)
        {
            IntPtr win = WindowFromPoint(p);
            if (win == Handle || (pad.Visible && win == pad.Handle))
                StartDrag(p);
        }

        leftHeld = down;
        if (!dragging)
            return;
        p.Offset(-anchor.X, -anchor.Y);
        MoveTo(p, Screen.FromControl(this).Bounds);
        if (!down)
        {
            dragging = false;
            if (dropped != null)
                dropped();
        }
    }

    public void UpdatePad()
    {
        if (!Visible || !editable)
        {
            if (pad.Visible)
                pad.Hide();
            return;
        }

        int a = Count(0, now), b = Count(1, now);
        int width = role < 0 ? (34 * (a + b) + 16) * Width / 224 : 34 * Count(Team(role), now) * Width / 112;
        Rectangle box = new Rectangle(Left + (Width - width) / 2, Top, width, Height);
        if (pad.Bounds != box)
            pad.Bounds = box;
        if (!pad.Visible)
            pad.Show();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible && pad != null && !pad.IsDisposed)
            pad.Hide();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && pad != null)
            pad.Dispose();
        base.Dispose(disposing);
    }

    public int DisplaySeconds(int i, long time)
    {
        if (i != mine && !waves[i].manuallySet && !waves[i].automatic)
            return 0;
        return Math.Max(0, (waves[i].Left(time) + 999) / 1000);
    }

    public int Count(int i, long t)
    {
        int n = DisplaySeconds(i, t);
        return n >= 100 ? 3 : (n >= 10 || (i != mine && n == 0)) ? 2 : 1;
    }

    public Wave[] waves =
    {
        new Wave(),
        new Wave()
    };
    public long now;
    public bool editable, dragging;
    Point anchor;
    public int nx = 5000, ny = 180;
    public Hud()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size(224, 43);
        BackColor = TransparencyKey = Color.Fuchsia;
        DoubleBuffered = true;
        Cursor = Cursors.SizeAll;
        pad.MouseDown += delegate (object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && editable)
            {
                StartDrag(pad.PointToScreen(e.Location));
            }
        };
    }

    protected override bool ShowWithoutActivation
    {
        get
        {
            return true;
        }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            p.ExStyle |= 0x8000080;
            return p;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x84 && !editable)
        {
            m.Result = new IntPtr(-1);
            return;
        }

        if (m.Msg == 0x21)
        {
            m.Result = new IntPtr(3);
            return;
        }

        base.WndProc(ref m);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (editable && e.Button == MouseButtons.Left)
        {
            StartDrag(PointToScreen(e.Location));
        }

        base.OnMouseDown(e);
    }

    public void MoveTo(Point dest, Rectangle bounds)
    {
        nx = Math.Min(10000, Math.Max(0, (int)Math.Round((dest.X - bounds.X) * 10000.0 / Math.Max(1, bounds.Width - Width))));
        ny = Math.Min(10000, Math.Max(0, (int)Math.Round((dest.Y - bounds.Y) * 10000.0 / Math.Max(1, bounds.Height - Height))));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        Render(e.Graphics, now);
    }

    public void Render(Graphics g, long time)
    {
        int w = role < 0 ? Width : Width * 2, h = Height;
        for (int row = 0; row < 2; row++)
        {
            if (role >= 0 && role != row)
                continue;
            int sec = DisplaySeconds(Team(row), time);
            int n = Count(Team(row), time);
            using (var brush = new SolidBrush(palette[row]))
            {
                for (int j = 0; j < n; j++)
                {
                    int d = sec % 10;
                    sec /= 10;
                    int origin = 112 - 17 * (Count(0, time) + Count(1, time)) - 8;
                    int left = origin + (row == 1 ? 34 * Count(mine, time) + 16 : 0) + 17 + (n - 1 - j) * 34 - Digits.Width[d] / 2;
                    if (role >= 0)
                        left = 56 - 17 * n + 17 + (n - 1 - j) * 34 - Digits.Width[d] / 2;
                    int x0 = (left * w + 223) / 224, x1 = ((left + Digits.Width[d]) * w + 223) / 224;
                    for (int y = 0; y < h; y++)
                    {
                        ulong mask = Digits.Rows[d * 43 + y * 43 / h];
                        int a = -1;
                        for (int x = x0; x <= x1; x++)
                        {
                            if (x < x1 && ((mask >> (x * 224 / w - left)) & 1UL) != 0)
                            {
                                if (a < 0)
                                    a = x;
                            }
                            else if (a >= 0)
                            {
                                g.FillRectangle(brush, a, y, x - a, 1);
                                a = -1;
                            }
                        }
                    }
                }
            }
        }
    }
}

partial class ControlPanel : Form, IMessageFilter
{
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr h, int cmd);
    Keys binding = Keys.XButton2;
    int capture = -1;
    bool held;
    int mode;
    bool large = true;
    static string NameOf(Keys k)
    {
        switch (k)
        {
            case Keys.XButton1:
                return "Mouse 4";
            case Keys.XButton2:
                return "Mouse 5";
            case Keys.MButton:
                return "Mouse 3";
            case Keys.RButton:
                return "Mouse 2";
            case Keys.LButton:
                return "Mouse 1";
            default:
                return new KeysConverter().ConvertToString(k);
        }
    }

    void Listen(int index)
    {
        capture = index;
        shareButton.waiting = index == 2;
        shareButton.Text = index == 2 ? "Press a key…" : shareKey == Keys.None ? "Off" : NameOf(shareKey);
        shareButton.AccessibleName = "Team chat key, " + shareButton.Text;
        shareButton.Invalidate();
        keyButton.waiting = index == 1;
        keyButton.Text = index != 1 ? NameOf(binding) : "Press a key…";
        keyButton.AccessibleName = "Enemy spawn key, " + keyButton.Text;
        keyButton.Invalidate();
        Invalidate();
    }

    void Bind(Keys k)
    {
        if (k != Keys.Escape)
        {
            if (capture == 2)
            {
                if (k == Keys.Back)
                    k = Keys.None;
                if (k != Keys.None && GameKey(k) == "")
                {
                    Listen(-1);
                    MessageBox.Show(this, "Choose a different letter, number, function key or mouse button.");
                    return;
                }

                if (k == binding)
                    binding = shareKey != Keys.None ? shareKey : (k == Keys.XButton2 ? Keys.XButton1 : Keys.XButton2);
                shareKey = k;
            }
            else
            {
                if (k == shareKey)
                    shareKey = GameKey(binding) != "" ? binding : Keys.None;
                binding = k;
                held = true;
            }

            SaveOptions();
        }

        Listen(-1);
    }

    public bool PreFilterMessage(ref Message m)
    {
        if (ActiveForm != this)
            return false;
        Keys k;
        switch (m.Msg)
        {
            case 0x100:
            case 0x104:
                k = (Keys)m.WParam.ToInt32();
                break;
            case 0x201:
                k = Keys.LButton;
                break;
            case 0x204:
                k = Keys.RButton;
                break;
            case 0x207:
                k = Keys.MButton;
                break;
            case 0x20B:
                k = ((m.WParam.ToInt64() >> 16) & 65535) == 1 ? Keys.XButton1 : Keys.XButton2;
                break;
            default:
                return false;
        }

        if (capture < 0)
            return false;
        if (m.Msg != 0x100 && m.Msg != 0x104 && !keyButton.Bounds.Contains(PointToClient(Cursor.Position)) && PointToClient(Cursor.Position).Y < 40)
        {
            Listen(-1);
            return false;
        }

        Bind(k);
        return true;
    }

    void Press(bool down, long now)
    {
        if (down && !held && side >= 0)
        {
            hud.waves[1 - side].automatic = false;
            hud.waves[1 - side].start = now;
            hud.waves[1 - side].manuallySet = true;
            marked = now;
            markTick = Environment.TickCount;
            markRound = current.roundStart;
            markSeconds = -1;
            nextChat = 0;
            SetMessage("");
        }

        held = down;
    }

    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")]
    static extern bool GetClientRect(IntPtr h, out Rectangle r);
    [DllImport("user32.dll")]
    static extern bool ClientToScreen(IntPtr h, ref Point p);
    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();
    static bool Match(string name)
    {
        return String.Equals(name, "WolfOSP.x86", StringComparison.OrdinalIgnoreCase);
    }

    Hud hud = new Hud();
    Timer timer = new Timer();
    Stopwatch clock = Stopwatch.StartNew();
    MatchWatch watch = new MatchWatch();
    long nextWatch;
    MatchInfo current = new MatchInfo();
    int side = -1, fromColor = -1, votes;
    void ResetWaves()
    {
        observedOwn = 0;
        estimatedEnemy = false;
        foreach (var w in hud.waves)
        {
            w.start = -1;
            w.manuallySet = w.automatic = false;
        }

        marked = -1;
        markSeconds = -1;
        SetMessage("");
    }

    void ChangeSide(int value)
    {
        if (side == value)
            return;
        side = value;
        counter = new CountdownReader();
        seq = reader.sequence;
        ResetWaves();
        ApplyPeriods();
    }

    void SelectSide()
    {
        ChangeSide(current.team == 1 || current.team == 2 ? current.team - 1 : current.team == 3 ? -1 : fromColor);
    }

    void UpdateMatch(MatchInfo m)
    {
        bool changed = current.process != m.process || current.name != m.name || current.source != m.source || current.roundStart != m.roundStart;
        if (changed)
        {
            ResetWaves();
            counter = new CountdownReader();
            seq = reader.sequence;
            fromColor = -1;
            votes = 0;
        }

        bool periodsChanged = changed || current.red != m.red || current.blue != m.blue;
        if (periodsChanged)
        {
            int a = m.red, b = m.blue;
            unlisted = m.name.Length > 0;
            try
            {
                string path = Path.Combine(Application.StartupPath, "RTCW map spawn times.txt");
                if (m.name != "")
                    foreach (string l in MapRows(path))
                    {
                        var fields = Regex.Split(l.Trim(), @"\s+");
                        if (fields.Length > 2 && String.Equals(fields[0], m.name, StringComparison.OrdinalIgnoreCase))
                        {
                            unlisted = false;
                            if (a == 0)
                                int.TryParse(fields[1], out a);
                            if (b == 0)
                                int.TryParse(fields[2], out b);
                            break;
                        }
                    }
            }
            catch (IOException)
            {
            }

            configured[0] = a > 0 && a < 1000 ? a : 0;
            configured[1] = b > 0 && b < 1000 ? b : 0;
        }

        current = m;
        int previousSide = side;
        SelectSide();
        if (periodsChanged && previousSide == side)
            ApplyPeriods();
    }

    void Detect(long now)
    {
        if (current.process != focusedPid)
            UpdateMatch(new MatchInfo { process = focusedPid });
        if (now >= nextWatch)
        {
            nextWatch = now + 200;
            watch.Poll(focusedPid);
        }

        MatchInfo m = watch.info;
        if (m.process == focusedPid && m != current)
            UpdateMatch(m);
    }

    string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WolfOSP-SpawnTimer.ini");
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, uint flags);
    long nextRaise;
    IntPtr last;
    string target = "";
    System.IO.MemoryMappedFiles.MemoryMappedFile map;
    System.IO.MemoryMappedFiles.MemoryMappedViewAccessor view;
    void OpenOverlay()
    {
        CloseOverlay();
        map = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateOrOpen(@"Local\RTCW_SpawnHUD_v6", 64);
        view = map.CreateViewAccessor();
        for (int off = 0; off < 64; off += 4)
            view.Write(off, 0);
    }

    void CloseOverlay()
    {
        if (view != null)
        {
            view.Write(4, 0);
            view.Dispose();
            view = null;
        }

        if (map != null)
        {
            map.Dispose();
            map = null;
        }
    }

    bool Publish(long now, bool game)
    {
        if (view == null || launched == null)
            return false;
        int tick = Environment.TickCount;
        view.Write(4, 1);
        for (int i = 0; i < 2; i++)
        {
            int seconds = hud.DisplaySeconds(hud.Team(1 - i), now);
            view.Write(8 + i * 4, seconds);
            view.Write(24 + i * 4, Hud.palette[i].ToArgb());
        }

        view.Write(16, hud.nx | (hud.ny << 16));
        view.Write(20, (large ? 1 : 0) | (split ? unchecked((int)0x80000000) | (other.nx << 1) | (other.ny << 16) : 0));
        view.Write(0, tick);
        int stage = view.ReadInt32(36), pid = view.ReadInt32(44);
        bool live = stage == 4 && unchecked((uint)(tick - view.ReadInt32(32))) < 1500;
        return game && live && pid == launched.Id && pid == focusedPid && view.ReadInt32(40) > 0;
    }

    Process launched;
    int focusedPid;
    void CheckGameExit()
    {
        if (launched == null || !launched.HasExited)
            return;
        osd.Dispose();
        CloseOverlay();
        launched.Dispose();
        launched = null;
        ResetWaves();
        CloseTeam();
        play.Text = "RUN GAME";
        if (WindowState == FormWindowState.Minimized)
            WindowState = FormWindowState.Normal;
    }

    HudReader reader = new HudReader();
    CountdownReader counter = new CountdownReader();
    int seq;
    long nextScan;
    IntPtr scanWindow;
    void SyncScreen(IntPtr window, bool game, long now)
    {
        int i = side;
        if (!game)
        {
            if (scanWindow != IntPtr.Zero && reader.busy == 0)
            {
                reader.Pause();
                scanWindow = IntPtr.Zero;
            }

            return;
        }

        if (scanWindow != window)
        {
            if (reader.busy != 0)
                return;
            reader.Pause();
            scanWindow = window;
            counter = new CountdownReader();
            seq = reader.sequence;
            nextScan = now;
        }

        if (reader.busy == 0 && reader.sequence != seq && reader.source == window)
        {
            seq = reader.sequence;
            if (reader.color >= 0 && reader.result > 0)
            {
                int detected = reader.color;
                votes = detected == 1 ? Math.Max(1, votes + 1) : Math.Min(-1, votes - 1);
                if (Math.Abs(votes) >= 3 && fromColor != detected)
                {
                    fromColor = detected;
                    SelectSide();
                    i = side;
                }
            }

            int lag = unchecked(Environment.TickCount - reader.stamp);
            int z = i >= 0 && lag < 350 && lag >= 0 ? counter.Observe(reader.result, now - lag) : 0;
            if (z > 0)
            {
                int duration = counter.period;
                if (duration >= 3 && duration <= 90)
                {
                    ObserveOwnPeriod(duration);
                    if (configured[i] > 0 && (i == 0 ? current.red : current.blue) == 0)
                        hud.waves[i].seconds = duration;
                    counter.period = 0;
                }

                Wave wave = hud.waves[i];
                if (z > wave.seconds)
                {
                    if ((i == 0 ? current.red : current.blue) > 0 || z == wave.seconds + 1)
                        return;
                    hud.waves[i].seconds = z + 1;
                }

                wave.automatic = false;
                wave.start = counter.sync - (wave.seconds - z) * 1000L;
            }
        }

        if (now < nextScan || reader.busy != 0)
            return;
        nextScan = now + (reader.failed > 0 ? 800 : 140);
        Rectangle r;
        Point pos = Point.Empty;
        if (!GetClientRect(window, out r) || !ClientToScreen(window, ref pos) || r.Width < 360 || r.Height < 240)
            return;
        double sy = r.Height / 1080.0, sx = r.Width / 1920.0;
        Rectangle region = new Rectangle(pos.X + (int)Math.Round(125 * sx), pos.Y + (int)Math.Round(150 * sy), (int)Math.Round(155 * sx), (int)Math.Round(25 * sy));
        reader.Poll(window, region);
    }

    public ControlPanel()
    {
        InitBrand();
        string[] settings = new string[0];
        try
        {
            settings = File.ReadAllLines(file);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        if (settings.Length >= 4)
        {
            Keys saved;
            if (Enum.TryParse(settings[3], out saved) && (int)saved > 0 && (int)saved < 255 && saved != Keys.Escape)
                binding = saved;
        }

        if (settings.Length >= 9)
        {
            large = settings[6] != "0";
            if (!int.TryParse(settings[8], out mode) || mode < 0 || mode > 2)
                mode = 0;
        }

        int x, y;
        if (settings.Length >= 12 && int.TryParse(settings[10], out x) && int.TryParse(settings[11], out y))
        {
            hud.nx = Math.Min(10000, Math.Max(0, x));
            hud.ny = Math.Min(10000, Math.Max(0, y));
        }

        int sk;
        if (settings.Length >= 18 && int.TryParse(settings[17], out sk) && (sk == 0 || GameKey((Keys)sk) != ""))
            shareKey = (Keys)sk;
        if (binding == shareKey)
            shareKey = Keys.None;
        if (settings.Length > 18 && ValidTemplate(settings[18]) && !String.IsNullOrWhiteSpace(settings[18]))
            messageBox.Text = settings[18];
        LoadAppearance(settings);
        Listen(-1);
        timer.Interval = 15;
        timer.Tick += delegate
        {
            TickHud(GetForegroundWindow());
        };
        Shown += delegate
        {
            Application.AddMessageFilter(this);
            timer.Start();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--wolfosp") >= 0)
                BeginInvoke(new Action(LaunchGame));
        };
        Deactivate += delegate
        {
            if (capture >= 0)
                Listen(-1);
        };
        hud.dropped = other.dropped = SaveOptions;
        FormClosing += delegate
        {
            osd.Dispose();
            CloseOverlay();
            CloseTeam();
            timer.Stop();
            Application.RemoveMessageFilter(this);
            hud.Dispose();
            other.Dispose();
            SaveOptions();
        };
    }

    void SaveOptions()
    {
        try
        {
            File.WriteAllLines(file, new[] { "0", "0", "5", ((int)binding).ToString(), "0", "0", large ? "1" : "0", "0", mode.ToString(), "0", Convert.ToString(hud.nx), Convert.ToString(hud.ny), Hud.palette[0].ToArgb().ToString(), Hud.palette[1].ToArgb().ToString(), split ? "1" : "0", Convert.ToString(other.nx), Convert.ToString(other.ny), ((int)shareKey).ToString(), shareText });
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not save settings. " + ex.Message);
        }
    }

    void TickHud(IntPtr h)
    {
        CheckGameExit();
        if (request != null && request.WaitOne(0))
            LaunchGame();
        if (h != last)
        {
            last = h;
            target = "";
            nextRaise = 0;
            int pid;
            GetWindowThreadProcessId(h, out pid);
            focusedPid = pid;
            if (pid > 0)
                try
                {
                    using (var proc = Process.GetProcessById(pid))
                    {
                        if (Match(proc.ProcessName))
                            target = proc.ProcessName;
                    }
                }
                catch (ArgumentException)
                {
                }
                catch (InvalidOperationException)
                {
                }
                catch (System.ComponentModel.Win32Exception)
                {
                }
        }

        bool game = target != "";
        long now = (clock.ElapsedMilliseconds + 1000000L);
        if (game)
            Detect(now);
        if (capture < 0)
        {
            bool down = GetAsyncKeyState((int)binding) < 0;
            if (game)
                Press(down, now);
            else
                held = down;
        }

        SyncScreen(h, game, now);
        if (game)
            SyncUnknownMap(now, Environment.TickCount);
        TrackChat(now);
        long prev = hud.now;
        hud.now = now;
        hud.mine = other.mine = side < 0 ? 1 : side;
        other.now = now;
        hud.editable = other.editable = !game;
        hud.FollowMouse();
        if (split)
            other.FollowMouse();
        bool vk = Publish(now, game);
        bool ogl = !vk && game;
        if (!ogl)
            osd.Update(0, now, null);
        if (vk)
        {
            if (hud.Visible)
                hud.Hide();
            if (other.Visible)
                other.Hide();
            return;
        }

        Rectangle r;
        Point p = Point.Empty;
        if (!game)
            r = Screen.FromControl(this).Bounds;
        else
        {
            if (!GetClientRect(h, out r) || !ClientToScreen(h, ref p) || r.Width < 260 || r.Height < 80)
            {
                hud.Hide();
                other.Hide();
                return;
            }

            r.Location = p;
        }

        if (ogl && osd.Update(focusedPid, now, delegate (int zoom)
        {
            return RtssText(r, now, zoom);
        }))
        {
            if (hud.Visible)
                hud.Hide();
            if (other.Visible)
                other.Hide();
            return;
        }

        bool raise = now >= nextRaise;
        Place(hud, r, raise, prev / 50 != now / 50);
        if (split)
            Place(other, r, raise, prev / 50 != now / 50);
        else if (other.Visible)
            other.Hide();
        if (raise)
            nextRaise = now + (game ? 200 : 1500);
    }

    void Place(Hud item, Rectangle r, bool raise, bool repaint)
    {
        Size desired = new Size((large ? 224 : 150) / (split ? 2 : 1), large ? 43 : 29);
        if (item.ClientSize != desired)
            item.ClientSize = desired;
        Point loc = new Point(r.Left + ((r.Width - item.Width) * item.nx + 5000) / 10000, r.Top + ((r.Height - item.Height) * item.ny + 5000) / 10000);
        if (item.Location != loc)
            item.Location = loc;
        if (!item.Visible)
        {
            item.Show();
            raise = true;
        }

        item.UpdatePad();
        if (raise)
            SetWindowPos(item.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0013);
        if (repaint)
            item.Invalidate();
    }

    static System.Threading.EventWaitHandle request;
    [STAThread]
    static int Main(string[] args)
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        if (args.Length == 1 && args[0] == "--test")
        {
            var w = new Wave
            {
                start = 123
            };
            if (w.Left(123) != 30000 || w.Left(30122) != 1 || w.Left(30123) != 30000 || w.Left(3600124) != 29999)
                return 1;
            if (!Match("WolfOSP.x86") || !Match("wolfosp.X86"))
                return 2;
            if (Match("etl") || Match("WolfMP") || Match("WolfOSPded.x86") || Match("WolfSP"))
                return 3;
            using (var c = new ControlPanel())
            {
                Hud.palette = new[]
                {
                    Color.Blue,
                    Color.Red
                };
                c.SetSplit(false);
                c.TickHud(c.Handle);
                if (!c.hud.Visible || !c.hud.TopMost)
                    return 10;
                c.TickHud(IntPtr.Zero);
                if (!c.hud.Visible || !c.hud.editable)
                    return 11;
                if (c.Controls.Count != 9 || c.capture >= 0)
                    return 21;
                var old = c.binding;
                c.Listen(1);
                c.Bind(Keys.Escape);
                if (c.binding != old || c.capture >= 0)
                    return 22;
                c.UpdateMatch(new MatchInfo { process = 22, name = "mp_beach", team = 2, red = 40, blue = 30 });
                if (c.side != 1 || c.hud.waves[0].seconds != 40)
                    return 15;
                c.hud.mine = 1;
                c.hud.waves[0].start = 1;
                if (c.hud.DisplaySeconds(0, 60000) != 0 || c.hud.Count(0, 60000) != 2 || c.hud.Count(1, 60000) != 1)
                    return 40;
                c.Press(false, 80);
                c.Press(true, 90);
                if (c.hud.DisplaySeconds(0, 90) != 40 || c.hud.DisplaySeconds(0, 1090) != 39 || c.hud.Count(0, 39090) != 1)
                    return 41;
                if (c.hud.waves[0].start != 90 || c.hud.waves[1].start != -1)
                    return 16;
                c.Press(false, 110);
                c.UpdateMatch(new MatchInfo { process = 22, name = "mp_beach", team = 1, red = 40, blue = 30 });
                if (c.side != 0 || c.hud.waves[0].start != -1 || c.hud.waves[0].manuallySet)
                    return 17;
                c.hud.mine = 0;
                c.Press(true, 111);
                c.Press(false, 112);
                c.UpdateMatch(new MatchInfo { process = 22, name = "mp_beach", team = 1, red = 40, blue = 30, roundStart = 50 });
                if (c.hud.DisplaySeconds(1, 100000) != 0 || c.hud.Count(1, 100000) != 2)
                    return 42;
                c.Press(true, 114);
                c.Press(false, 115);
                c.UpdateMatch(new MatchInfo { process = 22, name = "mp_basement", team = 1 });
                if (c.hud.waves[1].manuallySet)
                    return 43;
                if (c.hud.waves[0].seconds != 3 || c.hud.waves[1].seconds != 3)
                    return 19;
                c.hud.MoveTo(new Point(700, 300), new Rectangle(0, 0, 1920, 1080));
                if (c.hud.nx < 3900 || c.hud.nx > 4200 || c.hud.ny < 2800 || c.hud.ny > 3000)
                    return 18;
                c.Press(true, 120);
                c.Press(true, 200);
                if (c.hud.waves[1].start != 120 || c.hud.waves[0].start != -1)
                    return 6;
                c.Press(false, 300);
                c.Press(true, 400);
                if (c.hud.waves[1].start != 400)
                    return 7;
                if (NameOf(Keys.XButton1) != "Mouse 4" || NameOf(Keys.XButton2) != "Mouse 5")
                    return 8;
                c.last = c.Handle;
                c.target = "WolfOSP.x86";
                c.TickHud(c.Handle);
                if (!c.hud.Visible || c.hud.editable)
                    return 9;
                using (var bmp = new Bitmap(c.hud.Width, c.hud.Height))
                {
                    c.hud.DrawToBitmap(bmp, c.hud.ClientRectangle);
                    bool red = false, blue = false;
                    for (int y = 0; y < bmp.Height; y++)
                        for (int x = 0; x < bmp.Width; x++)
                        {
                            int color = bmp.GetPixel(x, y).ToArgb();
                            if (color == Hud.palette[0].ToArgb())
                                red = true;
                            if (color == Hud.palette[1].ToArgb())
                                blue = true;
                        }

                    if (!red || !blue)
                        return 13;
                }

                c.TickHud(IntPtr.Zero);
                if (!c.hud.Visible)
                    return 5;
                c.hud.Dispose();
            }

            return 0;
        }

        bool first;
        using (var mutex = new System.Threading.Mutex(true, "Local\\RTCWSpawnTimer_Desktop", out first))
        {
            bool created;
            request = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, @"Local\WolfOSPSpawnTimerLaunch", out created);
            if (!first)
            {
                if (created)
                {
                    MessageBox.Show("Close the other RTCW SpawnTimer before opening WolfOSP SpawnTimer.");
                    return 0;
                }

                if (args.Length == 1 && args[0] == "--wolfosp")
                {
                    request.Set();
                    return 0;
                }

                using (var self = Process.GetCurrentProcess())
                    foreach (var proc in Process.GetProcessesByName(self.ProcessName))
                        using (proc)
                            if (proc.Id != self.Id && proc.MainWindowHandle != IntPtr.Zero)
                            {
                                ShowWindow(proc.MainWindowHandle, 9);
                                SetForegroundWindow(proc.MainWindowHandle);
                                break;
                            }

                return 0;
            }

            Application.Run(new ControlPanel());
        }

        return 0;
    }
}