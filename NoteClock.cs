// NoteClock - a tiny always-on-top, frameless clock with a note pad.
// Layout: 300px note area on the left, 100x100 analog clock on the right.
// Drag with the RIGHT mouse button. Settings live in NoteClock.json next to the exe.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Media;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: AssemblyTitle("NoteClock")]
[assembly: AssemblyProduct("NoteClock")]
[assembly: AssemblyDescription("Always-on-top clock with a note pad")]
[assembly: AssemblyVersion("1.4.0.0")]
[assembly: AssemblyFileVersion("1.4.0.0")]
[assembly: AssemblyInformationalVersion("1.4")]

namespace NoteClock
{
    public class Settings
    {
        public int X { get; set; }
        public int Y { get; set; }
        public double Opacity { get; set; }
        public string Note { get; set; }

        public Settings() { X = 100; Y = 100; Opacity = 0.85; Note = ""; }
    }

    public class ClockPanel : Panel
    {
        public bool Active;

        public ClockPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            float cx = Width / 2f, cy = Height / 2f;
            float r = Math.Min(Width, Height) / 2f - 6;

            using (Pen face = new Pen(Color.FromArgb(200, 200, 200), 2))
                g.DrawEllipse(face, cx - r, cy - r, 2 * r, 2 * r);

            using (Pen tick = new Pen(Color.FromArgb(170, 170, 170), 1.5f))
            {
                for (int i = 0; i < 12; i++)
                {
                    double a = i * Math.PI / 6;
                    float inner = (i % 3 == 0) ? r - 9 : r - 5;
                    g.DrawLine(tick,
                        cx + (float)Math.Sin(a) * inner, cy - (float)Math.Cos(a) * inner,
                        cx + (float)Math.Sin(a) * (r - 1), cy - (float)Math.Cos(a) * (r - 1));
                }
            }

            DateTime now = DateTime.Now;
            double sec = now.Second;
            double min = now.Minute + sec / 60.0;
            double hr = (now.Hour % 12) + min / 60.0;

            DrawHand(g, cx, cy, hr * Math.PI / 6, r * 0.5f, 3.5f, Color.White);
            DrawHand(g, cx, cy, min * Math.PI / 30, r * 0.75f, 2.5f, Color.White);
            DrawHand(g, cx, cy, sec * Math.PI / 30, r * 0.85f, 1f, Color.OrangeRed);

            using (Brush hub = new SolidBrush(Color.OrangeRed))
                g.FillEllipse(hub, cx - 3, cy - 3, 6, 6);

            // Digital time always goes on top of the hands; seconds only while focused.
            DrawDigital(g, now, cx, cy, r);
        }

        // 7-segment digit size in pixels: width, height, segment thickness, and spacing.
        const float SegW = 6f, SegH = 10f, SegT = 1.8f, DigitGap = 1.5f, ColonW = 2.5f;

        // Lit segments per digit, bits a..g = 0..6 (a top, b top-right, c bottom-right, d bottom, e bottom-left, f top-left, g middle).
        static readonly int[] SegMap = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };

        void DrawDigital(Graphics g, DateTime now, float cx, float cy, float r)
        {
            string digital = now.ToString(Active ? "HH:mm:ss" : "HH:mm");

            float width = 0;
            foreach (char ch in digital) width += (ch == ':' ? ColonW : SegW) + DigitGap;
            width -= DigitGap;
            // Whole-pixel start keeps the thin segments crisp.
            float x = (float)Math.Round(cx - width / 2), y = (float)Math.Round(cy + r * 0.35f - SegH / 2);

            using (GraphicsPath path = new GraphicsPath())
            {
                foreach (char ch in digital)
                {
                    if (ch == ':')
                    {
                        float d = SegT;
                        path.AddRectangle(new RectangleF(x + (ColonW - d) / 2, y + SegH * 0.3f - d / 2, d, d));
                        path.AddRectangle(new RectangleF(x + (ColonW - d) / 2, y + SegH * 0.7f - d / 2, d, d));
                        x += ColonW + DigitGap;
                        continue;
                    }
                    AddDigit(path, SegMap[ch - '0'], x, y);
                    x += SegW + DigitGap;
                }

                // A thin outline in the face color keeps the digits readable where a hand passes under them.
                // Wide enough to also fill the holes inside the digits, so no hand shows through them.
                using (Pen outline = new Pen(BackColor, 4f))
                {
                    outline.LineJoin = LineJoin.Round;
                    g.DrawPath(outline, path);
                }
                using (Brush text = new SolidBrush(Color.Gainsboro))
                    g.FillPath(text, path);
            }
        }

        static void AddDigit(GraphicsPath path, int segs, float x, float y)
        {
            const float gap = 0.3f;
            float left = x + SegT / 2, right = x + SegW - SegT / 2;
            float top = y + SegT / 2, mid = y + SegH / 2, bottom = y + SegH - SegT / 2;

            if ((segs & 0x01) != 0) AddSegment(path, left + gap, top, right - gap, top);          // a
            if ((segs & 0x02) != 0) AddSegment(path, right, top + gap, right, mid - gap);         // b
            if ((segs & 0x04) != 0) AddSegment(path, right, mid + gap, right, bottom - gap);      // c
            if ((segs & 0x08) != 0) AddSegment(path, left + gap, bottom, right - gap, bottom);    // d
            if ((segs & 0x10) != 0) AddSegment(path, left, mid + gap, left, bottom - gap);        // e
            if ((segs & 0x20) != 0) AddSegment(path, left, top + gap, left, mid - gap);           // f
            if ((segs & 0x40) != 0) AddSegment(path, left + gap, mid, right - gap, mid);          // g
        }

        // One segment: a bar from (x1,y1) to (x2,y2), SegT thick, with pointed ends like a real 7-segment display.
        static void AddSegment(GraphicsPath path, float x1, float y1, float x2, float y2)
        {
            float h = SegT / 2;
            PointF[] pts = (y1 == y2)
                ? new[] { new PointF(x1, y1), new PointF(x1 + h, y1 - h), new PointF(x2 - h, y2 - h), new PointF(x2, y2), new PointF(x2 - h, y2 + h), new PointF(x1 + h, y1 + h) }
                : new[] { new PointF(x1, y1), new PointF(x1 + h, y1 + h), new PointF(x2 + h, y2 - h), new PointF(x2, y2), new PointF(x2 - h, y2 - h), new PointF(x1 - h, y1 + h) };
            path.AddPolygon(pts);
        }

        static void DrawHand(Graphics g, float cx, float cy, double angle, float len, float width, Color color)
        {
            using (Pen p = new Pen(color, width))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLine(p, cx, cy, cx + (float)Math.Sin(angle) * len, cy - (float)Math.Cos(angle) * len);
            }
        }
    }

    public class ClockForm : Form
    {
        static readonly string SettingsPath = Path.Combine(Application.StartupPath, "NoteClock.json");

        Settings settings;
        RichTextBox note;
        ClockPanel clock;
        NotifyIcon tray;
        Timer tickTimer;
        Timer saveTimer;
        Timer hideTimer;
        Timer convertTimer;

        bool dragging;
        Point dragOffset;

        public ClockForm()
        {
            settings = LoadSettings();

            Text = "NoteClock";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(400, 100);
            BackColor = Color.FromArgb(25, 25, 25);
            Opacity = Clamp(settings.Opacity);
            Location = OnScreenLocation(new Point(settings.X, settings.Y));

            // RichTextBox (not TextBox) so the alert time can be colored; everything else stays plain text.
            note = new RichTextBox();
            note.Multiline = true;
            note.AcceptsTab = true;
            note.WordWrap = true;
            note.DetectUrls = false;
            note.ScrollBars = RichTextBoxScrollBars.None;
            note.BorderStyle = BorderStyle.None;
            note.BackColor = Color.FromArgb(35, 35, 35);
            note.ForeColor = Color.Gainsboro;
            note.Font = new Font("Consolas", 9f);
            note.Bounds = new Rectangle(4, 4, 292, 92);
            note.Text = settings.Note ?? "";
            note.ContextMenu = new ContextMenu(); // suppress default right-click menu so right-drag works
            note.TextChanged += delegate { ColorNote(); TrackTimer(); saveTimer.Stop(); saveTimer.Start(); };
            // Paste as plain text so no fonts or colors come in from other apps.
            note.KeyDown += (s, e) =>
            {
                if ((e.Control && e.KeyCode == Keys.V) || (e.Shift && e.KeyCode == Keys.Insert))
                {
                    e.SuppressKeyPress = true;
                    if (Clipboard.ContainsText()) note.SelectedText = Clipboard.GetText();
                }
            };
            // Space or Enter right after a leading math expression like "1+1" inserts its result: "1+1=2".
            // Enter is caught at key-down because the new line is inserted before the key's character event.
            note.KeyPress += (s, e) => { if (e.KeyChar == ' ') InsertMathResult(); };
            note.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter && !e.Shift && !e.Control) InsertMathResult(); };
            // Double-click selects a word plus the space or line break after it; fix the selection once the control is done.
            note.MouseDoubleClick += (s, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                int at = note.GetCharIndexFromPosition(e.Location);
                BeginInvoke((MethodInvoker)delegate { TidyDoubleClickSelection(at); });
            };

            clock = new ClockPanel();
            clock.Bounds = new Rectangle(300, 0, 100, 100);
            clock.BackColor = BackColor;
            clock.Font = note.Font;

            Controls.Add(note);
            Controls.Add(clock);

            // While focused the digital time shows seconds and is drawn above the hands.
            Activated += delegate { clock.Active = true; clock.Invalidate(); };
            Deactivate += delegate { clock.Active = false; clock.Invalidate(); };

            HookDrag(this);
            HookDrag(note);
            HookDrag(clock);

            tickTimer = new Timer();
            tickTimer.Interval = 1000;
            tickTimer.Tick += delegate { clock.Invalidate(); CheckAlert(); };
            tickTimer.Start();

            // Debounce note saves so we don't write on every keystroke.
            saveTimer = new Timer();
            saveTimer.Interval = 800;
            saveTimer.Tick += delegate { saveTimer.Stop(); SaveSettings(); };

            // Double-click the clock face: hide for 10 s so whatever is behind can be clicked.
            hideTimer = new Timer();
            hideTimer.Interval = 10000;
            hideTimer.Tick += delegate { hideTimer.Stop(); ShowNoActivate(); };
            clock.MouseDoubleClick += (s, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                Hide();
                hideTimer.Start();
            };

            // A leading timer like "10m" turns into an alarm time once typing pauses for 2 s.
            convertTimer = new Timer();
            convertTimer.Interval = 2000;
            convertTimer.Tick += delegate { convertTimer.Stop(); ConvertTimer(); };

            BuildTray();
            Load += delegate { ColorNote(); };
        }

        // A note starting with a duration like "10m", "2h", "45s" or "1h30m" is a timer.
        static readonly Regex TimerPattern = new Regex(@"^\s*(?=\d)(?:(\d+)h)?(?:(\d+)m)?(?:(\d+)s)?(?=\s|$)");
        string pendingTimer;   // the timer text waiting to be converted
        DateTime pendingSince; // when it was typed; the timer counts from here, not from the conversion

        void TrackTimer()
        {
            Match t = TimerPattern.Match(note.Text);
            string prefix = t.Success ? t.Value.Trim() : null;
            if (prefix != pendingTimer)
            {
                pendingTimer = prefix;
                pendingSince = DateTime.Now;
            }
            // Wait for a pause in typing, so fixing "15m" (passing through "1m") doesn't start the wrong timer.
            convertTimer.Stop();
            if (prefix != null) convertTimer.Start();
        }

        // Rewrites the leading timer as the time it ends, e.g. "2m blah" at 12:18:30 becomes "12:20:30 blah".
        void ConvertTimer()
        {
            Match t = TimerPattern.Match(note.Text);
            if (!t.Success || t.Value.Trim() != pendingTimer) return;

            TimeSpan duration;
            try
            {
                duration = TimeSpan.FromHours(Part(t, 1)) + TimeSpan.FromMinutes(Part(t, 2)) + TimeSpan.FromSeconds(Part(t, 3));
            }
            catch (OverflowException) { return; }
            if (duration <= TimeSpan.Zero || duration >= TimeSpan.FromDays(1)) return; // an alarm time can't express it

            string at = (pendingSince + duration).ToString("HH:mm:ss");
            int start = t.Index + (t.Value.Length - t.Value.TrimStart().Length);
            int length = t.Index + t.Length - start;

            int caret = note.SelectionStart;
            if (caret >= start + length) caret += at.Length - length;
            else if (caret > start) caret = start + at.Length;

            note.Select(start, length);
            note.SelectedText = at;
            note.Select(caret, 0);
        }

        static long Part(Match t, int group)
        {
            return t.Groups[group].Success ? long.Parse(t.Groups[group].Value) : 0;
        }

        // Leading math: numbers, + - * / and parentheses, no spaces. An operator after a number makes it math, not just "42".
        static readonly Regex MathPattern = new Regex(@"^\s*([\d.,()+\-*/]+)$");
        static readonly Regex MathResultPattern = new Regex(@"^\s*([\d.,()+\-*/]+)=(-?[\d.,]+)(?=\s|$)");
        static readonly Regex HasOperator = new Regex(@"[\d)][+\-*/]");
        static readonly Regex IsoDate = new Regex(@"^\d{4}-\d{1,2}-\d{1,2}$"); // "2024-12-07" is a date, not a subtraction

        // Only when typing right after the expression, so editing or deleting a result later never re-adds it.
        void InsertMathResult()
        {
            if (note.SelectionLength != 0) return;
            int caret = note.SelectionStart;
            Match m = MathPattern.Match(note.Text.Substring(0, caret));
            if (!m.Success || !HasOperator.IsMatch(m.Groups[1].Value) || IsoDate.IsMatch(m.Groups[1].Value)) return;
            string result = Calc.Format(m.Groups[1].Value);
            if (result == null) return;
            note.SelectedText = "=" + result; // the typed space or Enter follows it
        }

        // On a math result, select just the number so it can be copied; elsewhere drop surrounding whitespace.
        void TidyDoubleClickSelection(int at)
        {
            Match math = MathResultPattern.Match(note.Text);
            Group result = math.Groups[2];
            if (math.Success && at >= result.Index && at <= result.Index + result.Length)
            {
                note.Select(result.Index, result.Length);
                return;
            }

            string text = note.Text;
            int start = note.SelectionStart, length = note.SelectionLength;
            if (start + length > text.Length) length = text.Length - start;
            while (length > 0 && char.IsWhiteSpace(text[start + length - 1])) length--;
            while (length > 0 && char.IsWhiteSpace(text[start])) { start++; length--; }
            note.Select(start, length);
        }

        static readonly Color AlertColor = Color.LimeGreen;
        static readonly Color MathColor = Color.FromArgb(90, 170, 255);

        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        // Colors the start of the note: an alert time green (confirms the alert is set), a correct math result blue.
        void ColorNote()
        {
            const int WM_SETREDRAW = 0x0B;
            int selStart = note.SelectionStart, selLength = note.SelectionLength;
            SendMessage(note.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);

            note.SelectAll();
            note.SelectionColor = note.ForeColor;
            Match m = AlertPattern.Match(note.Text);
            Match math = MathResultPattern.Match(note.Text);
            if (m.Success)
            {
                int start = m.Groups[1].Index;
                note.Select(start, m.Index + m.Length - start);
                note.SelectionColor = AlertColor;
            }
            else if (math.Success && Calc.Format(math.Groups[1].Value) == math.Groups[2].Value)
            {
                // Blue only while the result still matches, so an edited sum goes back to plain text.
                int start = math.Groups[1].Index;
                note.Select(start, math.Index + math.Length - start);
                note.SelectionColor = MathColor;
            }
            note.Select(selStart, selLength);
            if (selLength == 0) note.SelectionColor = note.ForeColor; // so new typing after a colored part isn't colored

            SendMessage(note.Handle, WM_SETREDRAW, new IntPtr(1), IntPtr.Zero);
            note.Invalidate();
        }

        // A note starting with a time like "23:59", "9:05" or "12:20:30" is an alert; anything after the time is ignored for matching.
        static readonly Regex AlertPattern = new Regex(@"^\s*([01]?\d|2[0-3]):([0-5]\d)(?::([0-5]\d))?(?![\d:])");
        string lastAlertKey; // date + time of the alert that already fired, so each fires once per day

        void CheckAlert()
        {
            Match m = AlertPattern.Match(note.Text);
            if (!m.Success) return;
            DateTime now = DateTime.Now;
            TimeSpan at = new TimeSpan(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value),
                m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0);
            // Fire anywhere in the minute after the alert time, so a late timer tick can't skip it.
            TimeSpan since = now.TimeOfDay - at;
            if (since < TimeSpan.Zero || since >= TimeSpan.FromMinutes(1)) return;
            string key = now.ToString("yyyy-MM-dd ") + at;
            if (key == lastAlertKey) return;
            lastAlertKey = key;
            // Show outside the timer tick; the popup's modal loop keeps the clock ticking.
            BeginInvoke((MethodInvoker)ShowAlert);
        }

        void ShowAlert()
        {
            if (!Visible) { hideTimer.Stop(); ShowNoActivate(); }

            // The message box plays the sound once; repeat it twice more (3 in total). The popup stays until dismissed.
            Timer beep = new Timer();
            beep.Interval = 2000;
            int repeats = 0;
            beep.Tick += delegate
            {
                SystemSounds.Exclamation.Play();
                if (++repeats >= 2) beep.Stop();
            };
            beep.Start();

            string firstLine = note.Text.TrimStart().Split('\n')[0].Trim();
            MessageBox.Show(this, firstLine, "NoteClock alert", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);

            beep.Stop();
            beep.Dispose();
        }

        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

        // Reappear (after the 10 s hide) without taking keyboard focus from whatever the user is in.
        // Form.Show() would re-activate the window, so go through Win32 directly.
        void ShowNoActivate()
        {
            const int SW_SHOWNOACTIVATE = 4;
            const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10;
            ShowWindow(Handle, SW_SHOWNOACTIVATE);
            SetWindowPos(Handle, new IntPtr(-1) /* HWND_TOPMOST */, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
        }

        // WS_EX_TOOLWINDOW keeps it out of Alt+Tab.
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x80;
                return cp;
            }
        }

        void HookDrag(Control c)
        {
            c.MouseDown += (s, e) =>
            {
                if (e.Button != MouseButtons.Right) return;
                dragging = true;
                dragOffset = new Point(Cursor.Position.X - Left, Cursor.Position.Y - Top);
                ((Control)s).Capture = true;
            };
            c.MouseMove += (s, e) =>
            {
                if (!dragging) return;
                Location = new Point(Cursor.Position.X - dragOffset.X, Cursor.Position.Y - dragOffset.Y);
            };
            c.MouseUp += (s, e) =>
            {
                if (e.Button != MouseButtons.Right || !dragging) return;
                dragging = false;
                ((Control)s).Capture = false;
                SaveSettings();
            };
        }

        void BuildTray()
        {
            ContextMenu menu = new ContextMenu();
            MenuItem opacityMenu = new MenuItem("Transparency");
            for (int pct = 100; pct >= 20; pct -= 10)
            {
                double value = pct / 100.0;
                MenuItem item = new MenuItem(pct + "% opaque");
                item.RadioCheck = true;
                item.Click += delegate
                {
                    Opacity = value;
                    SaveSettings();
                };
                opacityMenu.MenuItems.Add(item);
            }
            opacityMenu.Popup += delegate
            {
                foreach (MenuItem mi in opacityMenu.MenuItems)
                    mi.Checked = mi.Text.StartsWith(((int)Math.Round(Opacity * 100)) + "%");
            };
            menu.MenuItems.Add(opacityMenu);
            menu.MenuItems.Add("Reset position", delegate { Location = new Point(100, 100); SaveSettings(); });
            menu.MenuItems.Add("-");
            menu.MenuItems.Add("Exit", delegate { Close(); });

            tray = new NotifyIcon();
            tray.Icon = MakeIcon();
            tray.Text = "NoteClock " + Application.ProductVersion;
            tray.ContextMenu = menu;
            tray.DoubleClick += delegate { hideTimer.Stop(); Show(); Activate(); note.Focus(); };
            tray.Visible = true;
        }

        static Icon MakeIcon()
        {
            using (Bitmap bmp = new Bitmap(16, 16))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.FillEllipse(Brushes.Black, 0, 0, 15, 15);
                    g.DrawEllipse(Pens.White, 0, 0, 15, 15);
                    g.DrawLine(Pens.White, 8, 8, 8, 3);
                    g.DrawLine(Pens.White, 8, 8, 12, 8);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SaveSettings();
            tray.Visible = false;
            base.OnFormClosing(e);
        }

        static double Clamp(double o)
        {
            if (double.IsNaN(o) || o < 0.2) return 0.2;
            if (o > 1.0) return 1.0;
            return o;
        }

        // Fall back to a default spot if the saved position is off every screen (e.g. a monitor was unplugged).
        static Point OnScreenLocation(Point p)
        {
            Rectangle r = new Rectangle(p, new Size(400, 100));
            foreach (Screen s in Screen.AllScreens)
                if (s.WorkingArea.IntersectsWith(r)) return p;
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            return new Point(wa.Left + 100, wa.Top + 100);
        }

        static Settings LoadSettings()
        {
            try
            {
                if (File.Exists(SettingsPath))
                    return new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(SettingsPath)) ?? new Settings();
            }
            catch { }
            return new Settings();
        }

        void SaveSettings()
        {
            try
            {
                settings.X = Left;
                settings.Y = Top;
                settings.Opacity = Math.Round(Opacity, 2);
                settings.Note = note.Text;
                string tmp = SettingsPath + ".tmp";
                File.WriteAllText(tmp, new JavaScriptSerializer().Serialize(settings));
                if (File.Exists(SettingsPath)) File.Replace(tmp, SettingsPath, null);
                else File.Move(tmp, SettingsPath);
            }
            catch { }
        }

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new ClockForm());
        }
    }

    // Tiny calculator for the note's leading math: + - * /, parentheses, and numbers in either style,
    // "17.400,00" or "17,400.00". The result is always a plain number ("17500", "2.5"), so it can be
    // pasted anywhere without fixing separators.
    // Uses decimal so 0.1+0.2 gives 0.3, and results are rounded to 10 decimal places.
    public class Calc
    {
        readonly string s;
        readonly char localDecimal; // decides "1,5" vs "1,500" when a number alone doesn't say which it is
        int pos;

        Calc(string expr, CultureInfo culture)
        {
            s = expr;
            localDecimal = culture.NumberFormat.NumberDecimalSeparator == "," ? ',' : '.';
        }

        // The formatted result, or null if the expression isn't valid (or divides by zero, overflows, ...).
        public static string Format(string expr)
        {
            return Format(expr, CultureInfo.CurrentCulture);
        }

        public static string Format(string expr, CultureInfo culture)
        {
            try
            {
                Calc c = new Calc(expr, culture);
                decimal value = c.Expr();
                if (c.pos != expr.Length) return null;
                return Math.Round(value, 10).ToString("0.##########", CultureInfo.InvariantCulture);
            }
            catch (FormatException) { return null; }
            catch (DivideByZeroException) { return null; }
            catch (OverflowException) { return null; }
        }

        decimal Expr()
        {
            decimal value = Term();
            while (pos < s.Length && (s[pos] == '+' || s[pos] == '-'))
            {
                char op = s[pos++];
                decimal right = Term();
                value = op == '+' ? value + right : value - right;
            }
            return value;
        }

        decimal Term()
        {
            decimal value = Factor();
            while (pos < s.Length && (s[pos] == '*' || s[pos] == '/'))
            {
                char op = s[pos++];
                decimal right = Factor();
                value = op == '*' ? value * right : value / right;
            }
            return value;
        }

        decimal Factor()
        {
            if (pos >= s.Length) throw new FormatException();
            if (s[pos] == '-') { pos++; return -Factor(); }
            if (s[pos] == '+') { pos++; return Factor(); }
            if (s[pos] == '(')
            {
                pos++;
                decimal value = Expr();
                if (pos >= s.Length || s[pos] != ')') throw new FormatException();
                pos++;
                return value;
            }
            int start = pos;
            while (pos < s.Length && (char.IsDigit(s[pos]) || s[pos] == '.' || s[pos] == ',')) pos++;
            return Number(s.Substring(start, pos - start));
        }

        // Works out which of '.' and ',' is the decimal and which the thousands separator in one number.
        decimal Number(string t)
        {
            int dots = Count(t, '.'), commas = Count(t, ',');
            char dec = '\0', grp = '\0';
            if (dots > 0 && commas > 0)
            {
                // Both used: the last one is the decimal separator, e.g. "17.400,00" or "17,400.00".
                dec = t.LastIndexOf('.') > t.LastIndexOf(',') ? '.' : ',';
                grp = dec == '.' ? ',' : '.';
                if (Count(t, dec) > 1) throw new FormatException();
            }
            else if (dots + commas == 1)
            {
                // One separator: the local decimal separator is decimal; the other one is thousands
                // only when exactly 3 digits follow ("17.400" in English is 17.4, in German 17400).
                char sep = dots > 0 ? '.' : ',';
                int after = t.Length - t.IndexOf(sep) - 1;
                if (sep == localDecimal || after != 3) dec = sep;
                else grp = sep;
            }
            else if (dots + commas > 1)
            {
                grp = dots > 0 ? '.' : ','; // "17.400.000"
            }

            string integer = dec != '\0' ? t.Substring(0, t.LastIndexOf(dec)) : t;
            string fraction = dec != '\0' ? t.Substring(t.LastIndexOf(dec) + 1) : "";
            if (grp != '\0')
            {
                // Thousands groups must look right: 1-3 digits, then groups of exactly 3.
                string[] groups = integer.Split(grp);
                if (groups[0].Length < 1 || groups[0].Length > 3) throw new FormatException();
                for (int i = 1; i < groups.Length; i++)
                    if (groups[i].Length != 3) throw new FormatException();
                integer = integer.Replace(grp.ToString(), "");
            }
            if (dec != '\0' && fraction.Length == 0) throw new FormatException();
            if (integer.Length == 0) integer = "0"; // ".5"
            return decimal.Parse(integer + (fraction.Length > 0 ? "." + fraction : ""), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        }

        static int Count(string t, char c)
        {
            int n = 0;
            foreach (char ch in t) if (ch == c) n++;
            return n;
        }
    }
}
