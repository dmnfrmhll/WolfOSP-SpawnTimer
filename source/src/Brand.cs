using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;

partial class ControlPanel
{
    static readonly Color Red = Color.FromArgb(245, 30, 44);
    static readonly Color Coal = Color.FromArgb(12, 12, 13);
    [DllImport("user32.dll")]
    static extern bool ReleaseCapture();
    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr wp, IntPtr lp);
    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr h);
    static readonly Bitmap banner = LoadBanner();
    static Bitmap LoadBanner()
    {
        using (var s = typeof(ControlPanel).Assembly.GetManifestResourceStream("PopArt.png"))
        using (var img = Image.FromStream(s))
            return new Bitmap(img);
    }

    // Rendered with standard Windows fonts so no game artwork is bundled or required.
    static void Title(Graphics g, string value, int center, int y, int gap)
    {
        using (var f = new Font("Segoe UI", 20, FontStyle.Bold, GraphicsUnit.Pixel))
        {
            TextRenderer.DrawText(g, value, f, new Rectangle(0, y, center * 2, 32), Color.White,
                Center | TextFormatFlags.NoPrefix);
        }
    }

    static void Label(Graphics g, string text, int y, int height, int size, Color color, FontStyle style)
    {
        using (var f = new Font("Segoe UI", size, style, GraphicsUnit.Pixel))
        {
            TextRenderer.DrawText(g, text, f, new Rectangle(10, y, 420, height), color, Center | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    void DrawRunButton(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        bool hot = play.ClientRectangle.Contains(play.PointToClient(Cursor.Position));
        g.Clear(hot ? Color.FromArgb(186, 11, 26) : Color.FromArgb(207, 18, 33));
        using (var pen = new Pen(Color.FromArgb(246, 57, 65)))
            g.DrawRectangle(pen, 0, 0, play.Width - 1, play.Height - 1);
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        Title(g, play.Text, play.Width / 2, 17, 2);
        if (play.Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(g, new Rectangle(4, 4, play.Width - 8, play.Height - 8));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.Clear(Coal);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.DrawImage(banner, new Rectangle(0, 39, 440, 180));
        g.PixelOffsetMode = PixelOffsetMode.Default;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        Title(g, "SPAWNTIMER", 129, 11, 5);
        using (var p = new Pen(Color.FromArgb(224, 22, 32), 2))
        {
            g.DrawLine(p, 0, 39, 440, 39);
            g.DrawLine(p, 0, 219, 440, 219);
        }

        using (var line = new Pen(Color.FromArgb(175, 26, 34)))
        {
            g.DrawLine(line, 34, 237, 121, 237);
            g.DrawLine(line, 319, 237, 406, 237);
        }

        Label(g, "SHARE SPAWN TIME", 225, 24, 14, Color.White, FontStyle.Bold);
        string key = NameOf(binding);
        Label(g, "Press " + key + " when the enemy spawns.", 250, 21, 14, Color.White, FontStyle.Regular);
        Label(g, shareKey == Keys.None ? "Bind a team chat key below to share the times." : "Press " + NameOf(shareKey) + " to send the times to your team.", 271, 21, 14, Color.Gainsboro, FontStyle.Regular);
        if (expanded)
            PaintHelp(g);
        using (var pen = new Pen(Color.FromArgb(48, 48, 48)))
            g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && capture < 0)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        }
    }

    class ActionButton : Button
    {
        public int kind;
        bool hot;
        public bool waiting;
        public ActionButton(int k, string name)
        {
            kind = k;
            AccessibleName = name;
            Cursor = Cursors.Hand;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Coal;
            ForeColor = Color.White;
            UseVisualStyleBackColor = false;
            TabStop = k == 0;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hot = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hot = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (kind != 0)
            {
                g.Clear(hot ? (kind == 2 ? Red : Color.FromArgb(40, 40, 41)) : Color.FromArgb(6, 7, 8));
                using (var p = new Pen(Color.White, 1.5f))
                {
                    if (kind == 1)
                        g.DrawLine(p, 11, 17, 23, 17);
                    else
                    {
                        g.DrawLine(p, 12, 12, 22, 22);
                        g.DrawLine(p, 22, 12, 12, 22);
                    }
                }

                return;
            }

            g.Clear(hot || waiting ? Color.FromArgb(37, 13, 16) : Color.FromArgb(22, 22, 24));
            using (var line = new Pen(hot || waiting || Focused && ShowFocusCues ? Red : Color.FromArgb(71, 67, 69), 1))
                g.DrawRectangle(line, 0, 0, Width - 1, Height - 1);
            using (var b = new SolidBrush(Red))
                g.FillRectangle(b, 0, 0, 3, Height);
            var format = TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            using (var f = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel))
                TextRenderer.DrawText(g, Tag as string ?? "Enemy spawn key", f, new Rectangle(20, 0, 141, Height), Color.White, format);
            using (var f = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel))
                TextRenderer.DrawText(g, Text, f, new Rectangle(163, 0, Width - 207, Height), waiting ? Color.White : Color.FromArgb(255, 77, 83), format | TextFormatFlags.Right | TextFormatFlags.EndEllipsis);
            if (!waiting)
            {
                using (var p = new Pen(Color.White, 1.6f))
                {
                    int x = Width - 32, y = Height / 2 - 7;
                    g.DrawPolygon(p, new[] { new Point(x, y + 10), new Point(x + 10, y), new Point(x + 13, y + 3), new Point(x + 3, y + 13), new Point(x, y + 13) });
                    g.DrawLine(p, x + 8, y + 2, x + 11, y + 5);
                }
            }
            else
            {
                using (var p = new Pen(Red, 2))
                    g.DrawLine(p, Width - 25, 21, Width - 25, 39);
            }
        }
    }

    const TextFormatFlags Center = TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
    class GuideButton : Button
    {
        public bool open;
        bool hot;
        public GuideButton()
        {
            Text = "How to use";
            AccessibleName = Text;
            Cursor = Cursors.Hand;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hot = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hot = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Coal);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var f = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel))
                TextRenderer.DrawText(g, "HOW TO USE", f, new Rectangle(0, 0, Width - 18, Height), hot || Focused && ShowFocusCues ? Color.White : Color.Silver, Center);
            using (var p = new Pen(Red, 2))
            {
                int d = open ? -1 : 1;
                g.DrawLines(p, new[] { new Point(129, 20 - 2 * d), new Point(134, 20 + 3 * d), new Point(139, 20 - 2 * d) });
            }
        }
    }

    Hud other = new Hud();
    Panel options = new Panel
    {
        Bounds = new Rectangle(34, 519, 372, 197),
        Visible = false
    };
    Button appearance = new Button();
    Button[] swatch = new Button[2];
    Button unlock;
    bool split;
    void SetSplit(bool value)
    {
        split = value;
        hud.role = split ? 0 : -1;
        other.role = 1;
        unlock.Text = split ? "Link timers" : "Unlock timers";
        hud.Invalidate();
        other.Invalidate();
    }

    void TopCenter()
    {
        SetSplit(false);
        hud.nx = 5000;
        hud.ny = 180;
        SaveOptions();
    }

    void ChangeSplit()
    {
        int n = hud.nx;
        int distance = (large ? 420 : 280);
        if (!split)
        {
            int center = Math.Max(distance, Math.Min(10000 - distance, n));
            hud.nx = center - distance;
            other.nx = center + distance;
            other.ny = hud.ny;
        }
        else
        {
            hud.nx = (n + other.nx) / 2;
            hud.ny = (hud.ny + other.ny) / 2;
        }

        SetSplit(!split);
        SaveOptions();
    }

    void LoadAppearance(string[] a)
    {
        other.waves = hud.waves;
        int x, y, argb;
        if (a.Length >= 17)
        {
            for (int i = 0; i < 2; i++)
                if (int.TryParse(a[12 + i], out argb))
                    Hud.palette[i] = Color.FromArgb(argb | unchecked((int)0xff000000));
            if (int.TryParse(a[15], out x) && int.TryParse(a[16], out y))
            {
                other.nx = Math.Max(0, Math.Min(10000, x));
                other.ny = Math.Max(0, Math.Min(10000, y));
                SetSplit(a[14] == "1");
            }
        }

        hud.RefreshKey();
        other.RefreshKey();
    }

    static readonly int[] chatPalette =
    {
        0x000000,
        0xff0000,
        0x00ff00,
        0xffff00,
        0x0000ff,
        0x00ffff,
        0xff00ff,
        0xffffff,
        0xff8000,
        0x808080,
        0xbfbfbf,
        0xbfbfbf,
        0x008000,
        0x808000,
        0x000080,
        0x800000,
        0x804000,
        0xff9933,
        0x008080,
        0x800080,
        0x0080ff,
        0x8000ff,
        0x3399cc,
        0xccffcc,
        0x006633,
        0xff0033,
        0xb31a1a,
        0x993300,
        0xcc9933,
        0x999933,
        0xffffbf,
        0xffff80
    };
    static int ChatColor(char c)
    {
        return chatPalette[(c - '0') & 31];
    }

    bool formatting;
    void ColorMessage()
    {
        if (formatting)
            return;
        formatting = true;
        int start = messageBox.SelectionStart, len = messageBox.SelectionLength;
        string s = messageBox.Text;
        SendMessage(messageBox.Handle, 11, IntPtr.Zero, IntPtr.Zero);
        try
        {
            int rgb = 0xffffff, begin = 0;
            for (int i = 0; i <= s.Length; i++)
            {
                if (i < s.Length && (s[i] != '^' || i + 1 >= s.Length || !Char.IsLetterOrDigit(s[i + 1])))
                    continue;
                if (i > begin)
                {
                    var color = Color.FromArgb(unchecked((int)0xff000000) | rgb);
                    messageBox.Select(begin, i - begin);
                    messageBox.SelectionColor = color;
                    messageBox.SelectionBackColor = (color.R * 3 + color.G * 6 + color.B < 630) ? Color.FromArgb(190, 190, 190) : messageBox.BackColor;
                }

                if (i < s.Length)
                {
                    begin = i;
                    rgb = ChatColor(s[++i]);
                }
            }

            messageBox.Select(start, len);
        }
        finally
        {
            SendMessage(messageBox.Handle, 11, new IntPtr(1), IntPtr.Zero);
            messageBox.Invalidate();
            formatting = false;
        }
    }

    RichTextBox messageBox = new RichTextBox
    {
        Multiline = false,
        DetectUrls = false,
        ShortcutsEnabled = true,
        AutoWordSelection = false,
        ScrollBars = RichTextBoxScrollBars.None
    };
    void SetupMessage()
    {
        var label = new Label
        {
            Text = "Team message",
            Bounds = new Rectangle(0, 100, 193, 23),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel)
        };
        var reset = new Button
        {
            Text = "Reset text",
            Bounds = new Rectangle(268, 97, 104, 25),
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.Silver,
            Cursor = Cursors.Hand,
            Font = new Font("Segoe UI", 13, FontStyle.Regular, GraphicsUnit.Pixel)
        };
        reset.FlatAppearance.BorderSize = 0;
        messageBox.Bounds = new Rectangle(0, 126, 372, 26);
        messageBox.MaxLength = 72;
        messageBox.BackColor = Color.FromArgb(29, 29, 30);
        messageBox.ForeColor = Color.White;
        messageBox.BorderStyle = BorderStyle.FixedSingle;
        messageBox.AccessibleName = "Team message";
        messageBox.Font = new Font("Segoe UI", 15, FontStyle.Regular, GraphicsUnit.Pixel);
        var hint = new Label
        {
            Bounds = new Rectangle(0, 155, 372, 39),
            Font = new Font("Segoe UI", 13, FontStyle.Regular, GraphicsUnit.Pixel)
        };
        options.Controls.AddRange(new Control[] { label, reset, messageBox, hint });
        messageBox.TextChanged += delegate
        {
            if (formatting)
                return;
            ColorMessage();
            bool ok = ValidTemplate(messageBox.Text);
            hint.ForeColor = ok ? Color.Silver : Color.FromArgb(255, 97, 97);
            hint.Text = ok ? "Use ^ plus a letter or number for color. Place {times}\nwhere you want the times, or they’ll go at the end." : "Use plain text, one {times} and no command characters.\nYour last valid message is still saved.";
            if (ok)
                shareText = String.IsNullOrWhiteSpace(messageBox.Text) ? DefaultMessage : messageBox.Text;
        };
        messageBox.KeyPress += delegate (object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == '\r')
                e.Handled = true;
        };
        messageBox.Leave += delegate
        {
            messageBox.Text = shareText;
            SaveOptions();
        };
        messageBox.KeyDown += delegate (object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                appearance.Focus();
            }
        };
        reset.Click += delegate
        {
            messageBox.Text = DefaultMessage;
            SaveOptions();
        };
        messageBox.Text = shareText;
    }

    void SetupAppearance()
    {
        SetupMessage();
        appearance.Bounds = new Rectangle(34, 476, 182, 40);
        appearance.Text = "TIMER SETTINGS";
        appearance.FlatStyle = FlatStyle.Flat;
        appearance.FlatAppearance.BorderSize = 0;
        appearance.ForeColor = Color.Gainsboro;
        appearance.Cursor = Cursors.Hand;
        appearance.Font = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel);
        appearance.Click += delegate
        {
            if (expanded)
                ToggleHelp();
            bool open = !options.Visible;
            if (open)
                closedPosition = Location;
            options.Visible = open;
            appearance.ForeColor = open ? Red : Color.Gainsboro;
            int h = open ? 726 : 528;
            var area = Screen.FromControl(this).WorkingArea;
            SetBounds(Left, open ? Math.Max(area.Top, Math.Min(Top, area.Bottom - h - 4)) : closedPosition.Y, 440, h);
            Invalidate(true);
        };
        Controls.AddRange(new Control[] { appearance, options });
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            var b = new Button
            {
                Bounds = new Rectangle((i % 2) * 190, (i / 2) * 50, 182, 43),
                Text = new[]
                {
                    "Mine",
                    "Enemy",
                    "Unlock timers",
                    "Top center"
                }[i],
                Font = new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel),
                BackColor = Color.FromArgb(24, 22, 24),
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(71, 67, 69);
            options.Controls.Add(b);
            if (i < 2)
            {
                swatch[i] = b;
                b.Paint += delegate (object sender, PaintEventArgs e)
                {
                    using (var brush = new SolidBrush(Hud.palette[idx]))
                        e.Graphics.FillRectangle(brush, 15, 12, 19, 19);
                    e.Graphics.DrawRectangle(Pens.Silver, 15, 12, 19, 19);
                };
                b.Click += delegate
                {
                    using (var dlg = new ColorDialog
                    {
                        FullOpen = true,
                        AnyColor = true,
                        Color = Hud.palette[idx]
                    }

                    )
                    {
                        if (dlg.ShowDialog(this) != DialogResult.OK)
                            return;
                        Hud.palette[idx] = dlg.Color;
                        hud.RefreshKey();
                        other.RefreshKey();
                        b.Invalidate();
                        SaveOptions();
                    }
                };
            }
            else if (i == 2)
            {
                unlock = b;
                b.Click += delegate
                {
                    ChangeSplit();
                };
            }
            else
                b.Click += delegate
                {
                    TopCenter();
                };
        }
    }

    bool expanded;
    GuideButton help = new GuideButton();
    Point closedPosition;
    void ToggleHelp()
    {
        if (!expanded)
            closedPosition = Location;
        expanded = !expanded;
        help.open = expanded;
        help.AccessibleName = expanded ? "Hide instructions" : "How to use";
        Rectangle area = Screen.FromControl(this).WorkingArea;
        int height = expanded ? 714 : 528;
        int y = expanded ? Math.Min(Top, area.Bottom - height - 6) : closedPosition.Y;
        SetBounds(Left, Math.Max(area.Top, y), 440, height);
        Invalidate(true);
    }

    void PaintHelp(Graphics g)
    {
        string[] titles =
        {
            "Bind",
            "Launch",
            "Sync",
            "Move"
        };
        string[] notes =
        {
            "Click a key to change it. Esc cancels.\nEdit the team message in Timer Settings.",
            "Vulkan works on its own. For OpenGL1 or Rend2,\nopen the folder menu for the RTSS guide.",
            "Mark an enemy spawn with " + NameOf(binding) + ".\n" + (shareKey == Keys.None ? "Set a team chat key before launching." : "Press " + NameOf(shareKey) + " to share times with your team.") + "",
            "Drag the numbers on your desktop. Unlock\nthem in Timer Settings to move each one."
        };
        using (var f = new Font("Segoe UI", 13, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var b = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var pen = new Pen(Color.FromArgb(62, 34, 37)))
        {
            g.DrawLine(pen, 34, 518, 406, 518);
            for (int i = 0; i < 4; i++)
            {
                int y = 529 + 44 * i;
                TextRenderer.DrawText(g, titles[i], b, new Rectangle(34, y, 57, 38), Color.FromArgb(255, 73, 81), TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, notes[i], f, new Rectangle(94, y, 318, 40), Color.Gainsboro, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
            }
        }
    }

    ActionButton shareButton = new ActionButton(0, "Team chat key")
    {
        Tag = "Team chat key"
    };
    ActionButton keyButton = new ActionButton(0, "Enemy spawn key");
    void InitBrand()
    {
        Text = "WolfOSP SpawnTimer";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(440, 528);
        BackColor = Coal;
        DoubleBuffered = true;
        MaximizeBox = false;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var min = new ActionButton(1, "Minimize")
        {
            Bounds = new Rectangle(365, 4, 34, 34)
        };
        var close = new ActionButton(2, "Close")
        {
            Bounds = new Rectangle(401, 4, 34, 34)
        };
        min.Click += delegate
        {
            WindowState = FormWindowState.Minimized;
        };
        close.Click += delegate
        {
            Close();
        };
        keyButton.Bounds = new Rectangle(34, 307, 372, 49);
        shareButton.Bounds = new Rectangle(34, 363, 372, 49);
        shareButton.Click += delegate
        {
            if (launched != null && !launched.HasExited)
            {
                MessageBox.Show(this, "Close the game before changing the team chat key.");
                return;
            }

            Listen(2);
        };
        pathTip.SetToolTip(shareButton, "Send enemy spawn times to your team. Backspace disables sharing.");
        Controls.Add(shareButton);
        keyButton.Click += delegate
        {
            Listen(1);
        };
        help.Bounds = new Rectangle(224, 476, 182, 40);
        help.Click += delegate
        {
            if (options.Visible)
                appearance.PerformClick();
            ToggleHelp();
        };
        Controls.AddRange(new Control[] { keyButton, help, min, close });
        InitLauncher();
        play.Paint += DrawRunButton;
        SetupAppearance();
    }
}