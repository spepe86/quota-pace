// -----------------------------------------------------------------------------
//  Abo Verbrauch Timer
//
//  Kleines Desktop-Widget fuer Windows. Es zeigt an, wie viel Prozent eines
//  wiederkehrenden Kontingents zum jetzigen Zeitpunkt verbraucht sein DARF -
//  eine Soll-Linie, kein Ist-Wert. Vier Zyklusarten (taeglich, woechentlich,
//  monatlich, Intervall), frei einstellbarer Reset-Zeitpunkt, einstellbarer
//  Sicherheitspuffer, vier Sprachen.
//
//  ZEICHENKONZEPT
//    * Die Zeichenflaeche ist ein DIB-Abschnitt, der EINMAL angelegt wird.
//      UpdateLayeredWindow bekommt immer dasselbe HBITMAP - kein GDI-Objekt
//      pro Bild.
//    * Der unveraenderliche Teil (Schatten, Karte, Balkenspur, Trennlinie)
//      liegt in einem Cache-Bitmap und wird nur bei Groessenaenderung neu
//      berechnet. Alles Uebrige wird pro Bild gezeichnet - das ist billig und
//      erspart jede Ungueltigkeitsverwaltung.
//    * Vor dem Zeichnen wird eine Signatur des Bildinhalts verglichen. Aendert
//      sich sichtbar nichts, passiert nichts.
//    * Der Weckruf richtet sich nach dem naechsten sichtbaren Wechsel, mit
//      Untergrenze gegen Aufwach-Schauer und Obergrenze zur Selbstkorrektur
//      nach Standby oder Zeitumstellung.
//
//  Kompiliert mit dem Bordmittel-Compiler:
//    C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
//  -> Sprachstand C# 5, daher bewusst konservative Syntax.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Abo Verbrauch Timer")]
[assembly: AssemblyProduct("Abo Verbrauch Timer")]
[assembly: AssemblyDescription("Zeigt an, wie viel eines wiederkehrenden Kontingents jetzt verbraucht sein darf.")]
[assembly: AssemblyCompany("Let's Do. - Inh. Peter Seidl")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Let's Do. - Inh. Peter Seidl")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace AboVerbrauchTimer
{
    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
        [DllImport("shcore.dll")] static extern int SetProcessDpiAwareness(int value);

        static readonly IntPtr PER_MONITOR_AWARE_V2 = new IntPtr(-4);

        // Auf gemischten Setups (z.B. 4K mit 150 % neben Schirmen mit 100 %) muss
        // das Fenster pro Bildschirm skalieren, sonst rechnet Windows es hoch und
        // es wird unscharf.
        static void EnableDpiAwareness()
        {
            try { if (SetProcessDpiAwarenessContext(PER_MONITOR_AWARE_V2)) return; }
            catch { }
            try { if (SetProcessDpiAwareness(2) == 0) return; }   // PROCESS_PER_MONITOR_DPI_AWARE
            catch { }
            try { SetProcessDPIAware(); }
            catch { }
        }

        [STAThread]
        static int Main(string[] argv)
        {
            EnableDpiAwareness();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Notausgang: muss VOR der Einzelinstanz-Sperre laufen, sonst
            // beendet sich der zweite Aufruf stillschweigend.
            if (Has(argv, "--reset-position"))
            {
                Settings s = Settings.Load();
                s.HasPos = false; s.X = 0; s.Y = 0;
                s.Save();
                MessageBox.Show(
                    "Die gespeicherte Fensterposition wurde geloescht.\n\n" +
                    "Falls das Widget noch laeuft, bitte ueber das Symbol im " +
                    "Infobereich beenden und neu starten.",
                    "Abo Verbrauch Timer", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }

            // Bild des Einstellungsfensters, fuer die Gestaltungskontrolle.
            if (Has(argv, "--png-settings"))
            {
                string target = After(argv, "--png-settings");
                if (string.IsNullOrEmpty(target)) return 2;
                try
                {
                    Settings cfg = Settings.Load();
                    string lo = LangOverride(argv);
                    if (!string.IsNullOrEmpty(lo)) cfg.Language = lo;
                    string cy = After(argv, "--cycle");
                    int cyv;
                    if (!string.IsNullOrEmpty(cy) && int.TryParse(cy, out cyv))
                    {
                        cfg.Cycle = cyv;
                        cfg.Clamp();
                        if (cfg.Cycle == Cyc.Interval && cfg.IntervalAnchor == 0)
                            cfg.IntervalAnchor = DateTime.Now.AddHours(-2.3).Ticks;
                    }
                    bool auto = (cfg.Language == "auto");
                    string code = auto ? Lang.Detect() : cfg.Language;
                    Texts tx = Lang.For(code);
                    tx.Culture = Lang.CultureFor(code, auto);

                    string full = Path.GetFullPath(target);
                    string dir = Path.GetDirectoryName(full);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                    using (SettingsWindow w = new SettingsWindow(cfg, tx, 96, null))
                    {
                        w.StartPosition = FormStartPosition.Manual;
                        w.Location = new System.Drawing.Point(-4000, -4000);
                        w.Show();
                        Application.DoEvents();
                        using (System.Drawing.Bitmap b =
                               new System.Drawing.Bitmap(w.Width, w.Height))
                        {
                            w.DrawToBitmap(b, new System.Drawing.Rectangle(0, 0, w.Width, w.Height));
                            b.Save(full, System.Drawing.Imaging.ImageFormat.Png);
                        }
                        w.Close();
                    }
                    return 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Abo Verbrauch Timer",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                }
            }

            // Bild der Oberflaeche in eine Datei zeichnen, ohne Fenster.
            if (Has(argv, "--png"))
            {
                string target = After(argv, "--png");
                if (string.IsNullOrEmpty(target))
                {
                    MessageBox.Show("Aufruf:  AboVerbrauchTimer.exe --png <Zieldatei.png>",
                        "Abo Verbrauch Timer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return 2;
                }
                try
                {
                    string dpiArg = After(argv, "--dpi");
                    int dpiV;
                    if (!string.IsNullOrEmpty(dpiArg) && int.TryParse(dpiArg, out dpiV) && dpiV >= 48)
                        Widget.forcedDpi = dpiV;
                    string full = Path.GetFullPath(target);
                    string dir = Path.GetDirectoryName(full);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    using (Widget w = new Widget(LangOverride(argv))) w.SaveSnapshot(full);
                    return 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Das Bild konnte nicht geschrieben werden:\n\n" + ex.Message,
                        "Abo Verbrauch Timer", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                }
            }

            bool first;
            using (System.Threading.Mutex mx =
                   new System.Threading.Mutex(true, "AboVerbrauchTimer.SingleInstance", out first))
            {
                if (!first) return 0;
                using (Widget w = new Widget(null)) Application.Run(w);
                GC.KeepAlive(mx);
            }
            return 0;
        }

        static bool Has(string[] a, string flag)
        {
            foreach (string s in a) if (string.Equals(s, flag, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static string After(string[] a, string flag)
        {
            for (int i = 0; i < a.Length - 1; i++)
                if (string.Equals(a[i], flag, StringComparison.OrdinalIgnoreCase)) return a[i + 1];
            return null;
        }

        // Nur fuer die Bildausgabe: --lang de|en|ru|es erzwingt eine Sprache,
        // damit sich alle vier Fassungen pruefen lassen.
        static string LangOverride(string[] a)
        {
            string v = After(a, "--lang");
            if (string.IsNullOrEmpty(v)) return null;
            v = v.ToLowerInvariant();
            foreach (string c in Lang.Codes) if (c == v) return v;
            return null;
        }
    }

    // ------------------------------------------------------------------ Farben
    static class C
    {
        public static readonly Color CardTop = Color.FromArgb(252, 30, 33, 40);
        public static readonly Color CardBot = Color.FromArgb(252, 18, 20, 25);
        public static readonly Color Border = Color.FromArgb(90, 255, 255, 255);
        public static readonly Color TextHi = Color.FromArgb(255, 243, 245, 249);
        public static readonly Color TextMid = Color.FromArgb(255, 156, 165, 181);
        public static readonly Color TextDim = Color.FromArgb(255, 110, 119, 135);
        public static readonly Color Divider = Color.FromArgb(255, 40, 45, 56);
        public static readonly Color Track = Color.FromArgb(255, 38, 42, 52);
        public static readonly Color AccentA = Color.FromArgb(255, 243, 166, 122);
        public static readonly Color AccentB = Color.FromArgb(255, 214, 100, 66);
        public static readonly Color ReserveBg = Color.FromArgb(255, 58, 38, 40);
        public static readonly Color ReserveLn = Color.FromArgb(255, 120, 84, 84);
        public static readonly Color BtnBg = Color.FromArgb(255, 40, 45, 56);
        public static readonly Color BtnHover = Color.FromArgb(255, 62, 69, 84);
        public static readonly Color CloseHot = Color.FromArgb(255, 92, 48, 48);
        public static readonly Color LogoHot = Color.FromArgb(40, 255, 255, 255);
    }

    // ----------------------------------------------------------- Einstellungen
    class Settings
    {
        public int Reserve = 10;             // Sicherheitspuffer in Prozent
        public int Cycle = Cyc.Weekly;
        public int ResetDay = 4;             // Wochentag, 0 = Sonntag
        public int ResetDayOfMonth = 1;      // 1..31, wird auf Monatsende geklemmt
        public int ResetHour = 12;
        public int ResetMinute = 0;
        public int IntervalHours = 5;
        public long IntervalAnchor = 0;      // Ortszeit in Ticks, 0 = nicht gesetzt
        public string Language = "auto";
        public bool TopMost = true;
        public int ScalePercent = 100;

        // Eigenes Vorhanden-Flag: Bildschirmkoordinaten duerfen negativ sein,
        // ein Vorzeichen taugt deshalb nicht als "nicht gesetzt".
        public bool HasPos = false;
        public int X = 0;
        public int Y = 0;

        static string Folder
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "AboVerbrauchTimer");
            }
        }

        public static string FilePath { get { return Path.Combine(Folder, "settings.ini"); } }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                foreach (string raw in File.ReadAllLines(FilePath))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line[0] == ';' || line[0] == '#') continue;
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim().ToLowerInvariant();
                    string v = line.Substring(i + 1).Trim();
                    int n; long l;
                    switch (k)
                    {
                        case "reserve": if (Int(v, out n)) s.Reserve = n; break;
                        case "cycle": if (Int(v, out n)) s.Cycle = n; break;
                        case "resetday": if (Int(v, out n)) s.ResetDay = n; break;
                        case "resetdayofmonth": if (Int(v, out n)) s.ResetDayOfMonth = n; break;
                        case "resethour": if (Int(v, out n)) s.ResetHour = n; break;
                        case "resetminute": if (Int(v, out n)) s.ResetMinute = n; break;
                        case "intervalhours": if (Int(v, out n)) s.IntervalHours = n; break;
                        case "intervalanchor":
                            if (long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out l))
                                s.IntervalAnchor = l;
                            break;
                        case "language": s.Language = v.ToLowerInvariant(); break;
                        case "scale": if (Int(v, out n)) s.ScalePercent = n; break;
                        case "x": if (Int(v, out n)) s.X = n; break;
                        case "y": if (Int(v, out n)) s.Y = n; break;
                        case "haspos": s.HasPos = Flag(v); break;
                        case "topmost": s.TopMost = Flag(v); break;
                    }
                }
            }
            catch { }
            s.Clamp();
            return s;
        }

        // Zahlen immer kulturunabhaengig lesen - die INI wandert sonst zwischen
        // Rechnern mit verschiedenen Trennzeichen nicht sauber.
        static bool Int(string v, out int n)
        {
            return int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
        }

        static bool Flag(string v)
        {
            v = v.ToLowerInvariant();
            return v == "1" || v == "true" || v == "ja" || v == "yes";
        }

        public void Clamp()
        {
            if (Reserve < 0) Reserve = 0;
            if (Reserve > 60) Reserve = 60;
            if (Cycle < Cyc.Daily || Cycle > Cyc.Interval) Cycle = Cyc.Weekly;
            if (ResetDay < 0 || ResetDay > 6) ResetDay = 4;
            if (ResetDayOfMonth < 1 || ResetDayOfMonth > 31) ResetDayOfMonth = 1;
            if (ResetHour < 0 || ResetHour > 23) ResetHour = 12;
            if (ResetMinute < 0 || ResetMinute > 59) ResetMinute = 0;
            if (IntervalHours < 1) IntervalHours = 1;
            if (IntervalHours > 168) IntervalHours = 168;
            if (ScalePercent < 80) ScalePercent = 80;
            if (ScalePercent > 160) ScalePercent = 160;
            if (Language != "auto")
            {
                bool ok = false;
                foreach (string c in Lang.Codes) if (c == Language) ok = true;
                if (!ok) Language = "auto";
            }
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                List<string> l = new List<string>();
                l.Add("; Abo Verbrauch Timer - Einstellungen");
                l.Add("; cycle: 0=taeglich 1=woechentlich 2=monatlich 3=Intervall");
                l.Add("; resetday: 0=Sonntag ... 6=Samstag (nur bei cycle=1)");
                l.Add("; language: auto|de|en|ru|es");
                l.Add("reserve=" + N(Reserve));
                l.Add("cycle=" + N(Cycle));
                l.Add("resetday=" + N(ResetDay));
                l.Add("resetdayofmonth=" + N(ResetDayOfMonth));
                l.Add("resethour=" + N(ResetHour));
                l.Add("resetminute=" + N(ResetMinute));
                l.Add("intervalhours=" + N(IntervalHours));
                l.Add("intervalanchor=" + IntervalAnchor.ToString(CultureInfo.InvariantCulture));
                l.Add("language=" + Language);
                l.Add("topmost=" + (TopMost ? "1" : "0"));
                l.Add("scale=" + N(ScalePercent));
                l.Add("haspos=" + (HasPos ? "1" : "0"));
                l.Add("x=" + N(X));
                l.Add("y=" + N(Y));
                File.WriteAllLines(FilePath, l.ToArray());
            }
            catch { }
        }

        static string N(int v) { return v.ToString(CultureInfo.InvariantCulture); }
    }

    // ------------------------------------------------------------------ Widget
    class Widget : Form
    {
        // --- Win32 ---------------------------------------------------------
        const int WS_EX_LAYERED = 0x80000;
        const int WS_EX_TOOLWINDOW = 0x80;
        const int ULW_ALPHA = 2;
        const byte AC_SRC_OVER = 0;
        const byte AC_SRC_ALPHA = 1;
        const int WM_DPICHANGED = 0x02E0;
        const int WM_DISPLAYCHANGE = 0x007E;
        const int MONITOR_DEFAULTTONEAREST = 2;

        [StructLayout(LayoutKind.Sequential)]
        struct PT { public int x; public int y; }
        [StructLayout(LayoutKind.Sequential)]
        struct SZ { public int cx; public int cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int left, top, right, bottom; }
        [StructLayout(LayoutKind.Sequential)]
        struct BITMAPINFOHEADER
        {
            public int biSize, biWidth, biHeight;
            public short biPlanes, biBitCount;
            public int biCompression, biSizeImage;
            public int biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref PT dst,
            ref SZ size, IntPtr hdcSrc, ref PT src, int key, ref BLENDFUNCTION bf, int flags);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(PT p, int flags);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hDC);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObj);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr hObject);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr hdc,
            ref BITMAPINFOHEADER bmi, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr mon, int type,
            out uint dpiX, out uint dpiY);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(
            IntPtr proc, IntPtr min, IntPtr max);

        const string Website = "https://lets-do.media";

        // --- Zustand -------------------------------------------------------
        readonly Settings cfg;
        readonly Timer timer = new Timer();
        readonly Timer saveTimer = new Timer();     // fasst haeufige Aenderungen zusammen
        Texts t;
        ContextMenuStrip menu;
        NotifyIcon tray;
        Icon trayIcon;

        float s = 1f;
        int dpi = 96;
        int W, H;
        RectangleF card, bar;
        RectangleF rMinus, rPlus, rClose, rLogo;
        int hover;                    // 1=minus 2=plus 3=schliessen 4=Logo
        bool dragging;
        Point dragOrigin;
        Point pressAt;
        bool pressOnLogo;

        Font fLabel, fBig, fBigSmall, fSub, fSmall, fFoot, fFootBold;
        Font menuFont;

        // Zeichenflaeche als DIB-Abschnitt: einmal anlegen, immer wiederverwenden
        Bitmap surface;
        Graphics gs;
        IntPtr memDC = IntPtr.Zero, dib = IntPtr.Zero, oldDib = IntPtr.Zero;
        Bitmap chrome;                // Schatten, Karte, Balkenspur, Trennlinie
        Bitmap logo;                  // bereits auf Zielgroesse skaliert

        readonly Dictionary<int, SolidBrush> brushes = new Dictionary<int, SolidBrush>();
        readonly Dictionary<long, Pen> pens = new Dictionary<long, Pen>();
        string lastSignature;
        bool trimmed;

        // Werte des aktuellen Bildes
        double vAllowed, vRate;
        TimeSpan vSince, vLeft;
        DateTime vLast, vNext;
        string tHead, tTail, tReset, tRateTail;
        bool secondsVisible;

        // Nur fuer die Bildausgabe: erzwingt eine Skalierung unabhaengig davon,
        // auf welchem Bildschirm das Widget zuletzt lag.
        public static int forcedDpi = 0;

        public Widget(string langOverride)
        {
            cfg = Settings.Load();
            if (!string.IsNullOrEmpty(langOverride)) cfg.Language = langOverride;
            ApplyLanguage();

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = cfg.TopMost;
            Text = "Abo Verbrauch Timer";

            dpi = forcedDpi > 0 ? forcedDpi : DpiAt(cfg.HasPos
                ? new Point(cfg.X + 40, cfg.Y + 40)
                : new Point(Screen.PrimaryScreen.WorkingArea.Right - 60,
                            Screen.PrimaryScreen.WorkingArea.Top + 60));

            BuildLayout();
            PlaceWindow();
            BuildMenu();
            BuildTray();

            timer.Interval = 1000;
            timer.Tick += delegate { Tick(); };

            saveTimer.Interval = 800;
            saveTimer.Tick += delegate { saveTimer.Stop(); cfg.Save(); };

            MouseDown += OnDown;
            MouseMove += HandleMove;
            MouseUp += OnUp;
            MouseWheel += OnWheel;
            MouseLeave += delegate { SetHover(0); };

            SystemEvents.SessionSwitch += OnSessionSwitch;
            SystemEvents.PowerModeChanged += OnPowerMode;
            SystemEvents.TimeChanged += OnTimeChanged;
        }

        void ApplyLanguage()
        {
            bool auto = (cfg.Language == "auto");
            string code = auto ? Lang.Detect() : cfg.Language;
            t = Lang.For(code);
            t.Culture = Lang.CultureFor(code, auto);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_LAYERED | WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Tick();
            timer.Start();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_DPICHANGED)
            {
                int nd = (int)((uint)m.WParam.ToInt64() & 0xFFFF);
                if (nd >= 48 && nd != dpi)
                {
                    dpi = nd;
                    BuildLayout();
                    ApplyMenuFont();
                    try
                    {
                        RECT sug = (RECT)Marshal.PtrToStructure(m.LParam, typeof(RECT));
                        Location = new Point(sug.left, sug.top);
                    }
                    catch { }
                    RememberPosition();
                    Repaint();
                }
                m.Result = IntPtr.Zero;
                return;
            }

            // Bildschirme umgesteckt oder anders angeordnet: das Fenster kann
            // dabei in einer Luecke der Anordnung landen.
            if (m.Msg == WM_DISPLAYCHANGE)
            {
                base.WndProc(ref m);
                EnsureVisible();
                return;
            }

            base.WndProc(ref m);
        }

        // ------------------------------------------------------- Layout/Fonts
        void BuildLayout()
        {
            s = (dpi / 96f) * (cfg.ScalePercent / 100f);

            float margin = 18f * s;
            float cardW = 364f * s;
            float cardH = 196f * s;
            W = (int)Math.Ceiling(cardW + 2 * margin);
            H = (int)Math.Ceiling(cardH + 2 * margin + 6f * s);
            card = new RectangleF(margin, margin, cardW, cardH);
            Size = new Size(W, H);

            float pad = 22f * s;
            bar = new RectangleF(card.X + pad, card.Y + 122f * s, cardW - 2 * pad, 10f * s);
            rClose = new RectangleF(card.Right - pad - 9f * s, card.Y + 14f * s, 18f * s, 18f * s);

            float side = 58f * s;
            rLogo = new RectangleF(card.Right - pad - side, card.Y + 40f * s, side, side);

            DisposeFonts();
            fLabel = MakeFont(10.5f * s, FontStyle.Bold);
            fBig = MakeSemibold(46f * s);
            fBigSmall = MakeSemibold(21f * s);
            fSub = MakeFont(12f * s, FontStyle.Regular);
            fSmall = MakeFont(11f * s, FontStyle.Regular);
            fFoot = MakeFont(10f * s, FontStyle.Bold);
            fFootBold = MakeFont(12f * s, FontStyle.Bold);

            CreateSurface();
            LoadLogo(side);

            // Die Fusszeile wird gemessen statt geraten: in anderen Sprachen ist
            // das Wort fuer "Puffer" laenger und liefe sonst unter die Taste.
            float footY = card.Y + 168f * s;
            float bs = 20f * s;
            float labelW = MeasureTracked(gs, t.Buffer, fFoot, 1.1f * s);
            float bx = card.X + pad + labelW + 14f * s;
            rMinus = new RectangleF(bx, footY, bs, bs);
            rPlus = new RectangleF(bx + bs + 46f * s, footY, bs, bs);

            BuildChrome();
            lastSignature = null;
        }

        void CreateSurface()
        {
            ReleaseSurface();

            BITMAPINFOHEADER bi = new BITMAPINFOHEADER();
            bi.biSize = Marshal.SizeOf(typeof(BITMAPINFOHEADER));
            bi.biWidth = W;
            bi.biHeight = -H;              // von oben nach unten
            bi.biPlanes = 1;
            bi.biBitCount = 32;
            bi.biCompression = 0;          // BI_RGB

            IntPtr bits;
            IntPtr screen = GetDC(IntPtr.Zero);
            try { dib = CreateDIBSection(screen, ref bi, 0, out bits, IntPtr.Zero, 0); }
            finally { ReleaseDC(IntPtr.Zero, screen); }
            if (dib == IntPtr.Zero) throw new InvalidOperationException("DIB-Abschnitt konnte nicht angelegt werden.");

            memDC = CreateCompatibleDC(IntPtr.Zero);
            oldDib = SelectObject(memDC, dib);

            surface = new Bitmap(W, H, W * 4, PixelFormat.Format32bppPArgb, bits);
            gs = Graphics.FromImage(surface);
            gs.SmoothingMode = SmoothingMode.AntiAlias;
            gs.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        }

        void ReleaseSurface()
        {
            if (gs != null) { gs.Dispose(); gs = null; }
            if (surface != null) { surface.Dispose(); surface = null; }
            if (memDC != IntPtr.Zero)
            {
                if (oldDib != IntPtr.Zero) SelectObject(memDC, oldDib);
                DeleteDC(memDC);
                memDC = IntPtr.Zero;
                oldDib = IntPtr.Zero;
            }
            if (dib != IntPtr.Zero) { DeleteObject(dib); dib = IntPtr.Zero; }
        }

        // Das Logo wird einmal auf Zielgroesse gebracht und behalten, statt bei
        // jeder Einstellungsaenderung neu aus der Ressource dekodiert zu werden.
        void LoadLogo(float side)
        {
            if (logo != null) { logo.Dispose(); logo = null; }
            int px = (int)Math.Round(side);
            if (px < 8) return;
            Stream st = null;
            try
            {
                st = Assembly.GetExecutingAssembly().GetManifestResourceStream("ld-logo.png");
                if (st == null) return;                    // Fassung ohne Logo
                using (Bitmap src = new Bitmap(st))
                {
                    Bitmap dst = new Bitmap(px, px, PixelFormat.Format32bppPArgb);
                    using (Graphics g = Graphics.FromImage(dst))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.Clear(Color.Transparent);
                        using (ImageAttributes ia = new ImageAttributes())
                        {
                            ia.SetWrapMode(WrapMode.TileFlipXY);   // keine Kantensaeume
                            g.DrawImage(src, new Rectangle(0, 0, px, px),
                                0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
                        }
                    }
                    logo = dst;
                }
            }
            catch { logo = null; }
            finally { if (st != null) st.Dispose(); }
        }

        // ------------------------------------------------------------ Rechnung
        double Usable { get { return 100.0 - cfg.Reserve; } }

        DateTime MonthAnchor(int year, int month)
        {
            int dim = DateTime.DaysInMonth(year, month);
            int day = Math.Min(cfg.ResetDayOfMonth, dim);
            return new DateTime(year, month, day, cfg.ResetHour, cfg.ResetMinute, 0, DateTimeKind.Unspecified);
        }

        // Wanduhrzeit deterministisch in UTC aufloesen.
        //  - Uebersprungene Fruehjahrsstunde: der Zeitpunkt existiert nicht,
        //    also um den Umstellungsbetrag nach vorn schieben.
        //  - Doppelte Herbststunde: immer denselben der beiden Zeitpunkte
        //    waehlen, sonst feuert der Reset zweimal und die Anzeige springt.
        static DateTime ToUtc(DateTime wall)
        {
            DateTime w = DateTime.SpecifyKind(wall, DateTimeKind.Unspecified);
            TimeZoneInfo tz = TimeZoneInfo.Local;
            try
            {
                if (tz.IsInvalidTime(w))
                {
                    for (int min = 15; min <= 180; min += 15)
                    {
                        DateTime shifted = w.AddMinutes(min);
                        if (!tz.IsInvalidTime(shifted)) { w = shifted; break; }
                    }
                }
                if (tz.IsAmbiguousTime(w))
                {
                    TimeSpan[] offs = tz.GetAmbiguousTimeOffsets(w);
                    TimeSpan pick = offs[0];
                    for (int i = 1; i < offs.Length; i++) if (offs[i] > pick) pick = offs[i];
                    return DateTime.SpecifyKind(w - pick, DateTimeKind.Utc);   // stets der fruehere
                }
                return TimeZoneInfo.ConvertTimeToUtc(w, tz);
            }
            catch
            {
                return DateTime.SpecifyKind(w, DateTimeKind.Local).ToUniversalTime();
            }
        }

        void CycleBounds(DateTime now, out DateTime lastU, out DateTime nextU)
        {
            switch (cfg.Cycle)
            {
                case Cyc.Daily:
                {
                    DateTime d = now.Date.AddHours(cfg.ResetHour).AddMinutes(cfg.ResetMinute);
                    if (d > now) d = d.AddDays(-1);
                    lastU = ToUtc(d); nextU = ToUtc(d.AddDays(1));
                    break;
                }
                case Cyc.Monthly:
                {
                    DateTime d = MonthAnchor(now.Year, now.Month);
                    if (d > now)
                    {
                        DateTime p = new DateTime(now.Year, now.Month, 1).AddMonths(-1);
                        d = MonthAnchor(p.Year, p.Month);
                    }
                    DateTime nm = new DateTime(d.Year, d.Month, 1).AddMonths(1);
                    lastU = ToUtc(d); nextU = ToUtc(MonthAnchor(nm.Year, nm.Month));
                    break;
                }
                case Cyc.Interval:
                {
                    // Reine Dauer, deshalb durchgehend in UTC gerechnet.
                    DateTime anchor = cfg.IntervalAnchor > 0
                        ? new DateTime(cfg.IntervalAnchor, DateTimeKind.Local)
                        : now;
                    DateTime aU = anchor.ToUniversalTime();
                    DateTime nU = now.ToUniversalTime();
                    double n = Math.Max(1, cfg.IntervalHours);
                    double k = Math.Floor((nU - aU).TotalHours / n);
                    lastU = aU.AddHours(k * n);
                    nextU = lastU.AddHours(n);
                    break;
                }
                default:
                {
                    int diff = ((int)now.DayOfWeek - cfg.ResetDay + 7) % 7;
                    DateTime d = now.Date.AddDays(-diff).AddHours(cfg.ResetHour).AddMinutes(cfg.ResetMinute);
                    if (d > now) d = d.AddDays(-7);
                    lastU = ToUtc(d); nextU = ToUtc(d.AddDays(7));
                    break;
                }
            }
        }

        void Compute()
        {
            DateTime now = DateTime.Now;
            DateTime lastU, nextU;
            CycleBounds(now, out lastU, out nextU);
            DateTime nowU = now.ToUniversalTime();

            // Sicherheitsnetz statt Klemmung: eine Grenzverletzung waere ein
            // Rechenfehler und soll sich nicht als eingefrorene 0,0 % tarnen.
            double total = (nextU - lastU).TotalSeconds;
            if (total <= 0) total = 1;
            if (nowU < lastU) lastU = nowU;
            if (nowU > nextU) nowU = nextU;

            vLast = lastU; vNext = nextU;
            vSince = nowU - lastU;
            vLeft = nextU - nowU;

            double frac = vSince.TotalSeconds / total;
            if (frac < 0) frac = 0;
            if (frac > 1) frac = 1;
            vAllowed = Usable * frac;

            string val = vAllowed.ToString("0.0", t.Culture);
            string sep = t.Culture.NumberFormat.NumberDecimalSeparator;
            int cut = val.LastIndexOf(sep, StringComparison.Ordinal);
            tHead = cut > 0 ? val.Substring(0, cut) : val;
            tTail = cut > 0 ? val.Substring(cut) : "";

            switch (cfg.Cycle)
            {
                case Cyc.Daily:
                    vRate = Usable / 24.0; tRateTail = t.PerHour;
                    tReset = Clock();
                    break;
                case Cyc.Monthly:
                    vRate = Usable / Math.Max(1.0, total / 86400.0); tRateTail = t.PerDay;
                    tReset = cfg.ResetDayOfMonth.ToString(CultureInfo.InvariantCulture) + " · " + Clock();
                    break;
                case Cyc.Interval:
                    vRate = Usable / Math.Max(1, cfg.IntervalHours); tRateTail = t.PerHour;
                    tReset = cfg.IntervalHours.ToString(CultureInfo.InvariantCulture) + " " + t.UnitHour;
                    break;
                default:
                    vRate = Usable / 7.0; tRateTail = t.PerDay;
                    tReset = t.DayShort[cfg.ResetDay] + " " + Clock();
                    break;
            }

            secondsVisible = vLeft.TotalHours < 1.0;
        }

        string Clock()
        {
            return cfg.ResetHour.ToString("00", CultureInfo.InvariantCulture) + ":" +
                   cfg.ResetMinute.ToString("00", CultureInfo.InvariantCulture);
        }

        // ---------------------------------------------------------- Taktgebung
        //
        //  Gezeichnet wird nur, wenn sich sichtbar etwas aendert. Der Weckruf
        //  richtet sich nach dem naechsten solchen Wechsel.
        //
        //  Untergrenze 250 ms: ein Timer, der eine Millisekunde zu frueh feuert,
        //  wuerde sonst einen Schauer kurzer Weckrufe ausloesen.
        //  Obergrenze 5 s: haelt das Ganze selbstkorrigierend, wenn die Uhr
        //  springt - Standby, Zeitsynchronisierung, Sommer-/Winterzeit.
        int NextWakeMs()
        {
            if (secondsVisible) return 1000;

            double sec = 5.0;
            // Minutenstelle der Restzeit - der eigentliche Taktgeber
            sec = Math.Min(sec, Falling(vLeft.TotalSeconds, 60.0));
            // Minutenstelle der vergangenen Zeit, solange sie in Minuten laeuft
            if (vSince.TotalHours < 24.0)
                sec = Math.Min(sec, Rising(vSince.TotalSeconds, 60.0));
            else
                sec = Math.Min(sec, Rising(vSince.TotalSeconds, 3600.0));
            // Prozentzahl mit einer Nachkommastelle
            double total = (vNext - vLast).TotalSeconds;
            if (total > 0 && Usable > 0)
            {
                double rate = Usable / total;                  // Prozent je Sekunde
                sec = Math.Min(sec, Rising(vAllowed, 0.05) / rate);
            }

            int ms = (int)Math.Round(sec * 1000.0) + 50;       // bewusst leicht darueber
            if (ms < 250) ms = 250;
            if (ms > 5000) ms = 5000;
            return ms;
        }

        // Sekunden, bis ein steigender Wert die naechste Stufe erreicht
        static double Rising(double value, double step)
        {
            if (step <= 0) return 5.0;
            double rest = step - (value - Math.Floor(value / step) * step);
            if (rest <= 0 || rest > step) rest = step;
            return rest;
        }

        // Sekunden, bis ein fallender Wert die naechste Stufe unterschreitet
        static double Falling(double value, double step)
        {
            if (step <= 0) return 5.0;
            double rest = value - Math.Floor(value / step) * step;
            if (rest <= 0) rest = step;
            return rest;
        }

        void Tick()
        {
            Compute();

            int want = NextWakeMs();
            if (timer.Interval != want) timer.Interval = want;

            StringBuilder sb = new StringBuilder(80);
            sb.Append(tHead).Append(tTail).Append('|')
              .Append(Span(vSince, false)).Append('|')
              .Append(Span(vLeft, true)).Append('|')
              .Append((int)(bar.Width * (float)(vAllowed / 100.0))).Append('|')
              .Append(hover);
            string sig = sb.ToString();
            if (sig == lastSignature) return;
            lastSignature = sig;

            Redraw();
        }

        void Repaint()
        {
            lastSignature = null;
            Tick();
        }

        // --------------------------------------------------- unveraenderlicher Teil
        void BuildChrome()
        {
            if (chrome != null) { chrome.Dispose(); chrome = null; }
            chrome = new Bitmap(W, H, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(chrome))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;

                float radius = 16f * s;

                // Schlagschatten - die einzige wirklich teure Operation
                for (int i = 14; i >= 1; i--)
                {
                    float e = i * 1.5f * s;
                    RectangleF r = RectangleF.Inflate(card, e, e);
                    r.Offset(0, 2f * s + i * 0.35f * s);
                    using (GraphicsPath p = Round(r, radius + e))
                        g.FillPath(B(Color.FromArgb(7, 0, 0, 0)), p);
                }

                using (GraphicsPath p = Round(card, radius))
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(
                        new RectangleF(card.X, card.Y - 1, card.Width, card.Height + 2),
                        C.CardTop, C.CardBot, LinearGradientMode.Vertical))
                        g.FillPath(b, p);
                    g.DrawPath(P(C.Border, 1f), p);
                }
                using (GraphicsPath p = Round(new RectangleF(card.X + 1, card.Y + 1,
                        card.Width - 2, 1.2f * s), 1f))
                    g.FillPath(B(Color.FromArgb(28, 255, 255, 255)), p);

                using (GraphicsPath p = Round(bar, bar.Height / 2f))
                    g.FillPath(B(C.Track), p);

                float pad = 22f * s;
                g.DrawLine(P(C.Divider, 1f), card.X + pad, card.Y + 160f * s,
                           card.Right - pad, card.Y + 160f * s);
            }
        }

        // --------------------------------------------------- veraenderlicher Teil
        void Redraw()
        {
            if (!IsHandleCreated || gs == null) return;
            DrawDynamic();
            Present();
            UpdateTrayText();

            if (!trimmed)
            {
                trimmed = true;
                try { SetProcessWorkingSetSize(GetCurrentProcess(), (IntPtr)(-1), (IntPtr)(-1)); }
                catch { }
            }
        }

        void DrawDynamic()
        {
            gs.CompositingMode = CompositingMode.SourceCopy;
            gs.DrawImage(chrome, 0, 0, W, H);
            gs.CompositingMode = CompositingMode.SourceOver;

            float pad = 22f * s;
            float left = card.X + pad;
            float right = card.Right - pad;

            // --- Kopfzeile ---
            gs.FillEllipse(B(C.AccentB), left, card.Y + 19f * s, 6.5f * s, 6.5f * s);
            DrawTracked(gs, t.Header(cfg.Cycle), fLabel, B(C.TextDim),
                left + 13f * s, card.Y + 15f * s, 1.3f * s);
            DrawText(gs, tReset, fSmall, B(C.TextDim),
                rClose.X - 8f * s, card.Y + 13f * s, StringAlignment.Far);

            // --- Logo ---
            if (logo != null)
            {
                if (hover == 4)
                    using (GraphicsPath p = Round(RectangleF.Inflate(rLogo, 4f * s, 4f * s), 8f * s))
                        gs.FillPath(B(C.LogoHot), p);
                gs.DrawImageUnscaled(logo, (int)Math.Round(rLogo.X), (int)Math.Round(rLogo.Y));
            }

            // --- grosse Prozentzahl ---
            float bigY = card.Y + 38f * s;
            float x = left;
            x += DrawText(gs, tHead, fBig, B(C.TextHi), x, bigY, StringAlignment.Near);
            float baseOff = Ascent(fBig) - Ascent(fBigSmall);
            x += DrawText(gs, tTail, fBigSmall, B(Color.FromArgb(210, C.TextHi)),
                x, bigY + baseOff, StringAlignment.Near);
            DrawText(gs, "%", fBigSmall, B(C.AccentB),
                x + (t.SpaceBeforePercent ? 5f * s : 1f * s), bigY + baseOff, StringAlignment.Near);

            DrawText(gs, t.Sub, fSub, B(C.TextMid), left, card.Y + 94f * s, StringAlignment.Near);

            // --- Pufferzone im Balken ---
            float rr = bar.Height / 2f;
            if (cfg.Reserve > 0)
            {
                float zx = bar.X + bar.Width * (float)(Usable / 100.0);
                RectangleF zone = new RectangleF(zx, bar.Y, bar.Right - zx, bar.Height);
                using (GraphicsPath clip = Round(bar, rr))
                {
                    gs.SetClip(clip, CombineMode.Intersect);
                    gs.FillRectangle(B(C.ReserveBg), zone);
                    using (HatchBrush hb = new HatchBrush(HatchStyle.LightUpwardDiagonal,
                        Color.FromArgb(46, 255, 190, 190), Color.Transparent))
                        gs.FillRectangle(hb, zone);
                    gs.ResetClip();
                }
                gs.DrawLine(P(C.ReserveLn, Math.Max(1f, 1.4f * s)),
                    zx, bar.Y - 3f * s, zx, bar.Bottom + 3f * s);
            }

            // --- Balkenfuellung ---
            float fill = bar.Width * (float)(vAllowed / 100.0);
            if (fill > 0.8f)
            {
                RectangleF fr = new RectangleF(bar.X, bar.Y, fill, bar.Height);
                using (LinearGradientBrush b = new LinearGradientBrush(
                    new RectangleF(bar.X, bar.Y, bar.Width, bar.Height),
                    C.AccentA, C.AccentB, LinearGradientMode.Horizontal))
                using (GraphicsPath clip = Round(bar, rr))
                {
                    gs.SetClip(clip, CombineMode.Intersect);
                    if (fill >= bar.Height)
                    {
                        using (GraphicsPath p = Round(fr, rr)) gs.FillPath(b, p);
                        using (GraphicsPath p = Round(new RectangleF(fr.X + 2f * s, fr.Y + 1.5f * s,
                                fr.Width - 4f * s, 2f * s), 1f * s))
                            gs.FillPath(B(Color.FromArgb(60, 255, 255, 255)), p);
                    }
                    else gs.FillRectangle(b, fr);
                    gs.ResetClip();
                }
            }

            // --- Zeilen unter dem Balken ---
            float infoY = card.Y + 140f * s;
            DrawText(gs, t.Since + "  " + Span(vSince, false), fSmall, B(C.TextDim),
                left, infoY, StringAlignment.Near);
            DrawText(gs, t.Left + "  " + Span(vLeft, true), fSmall, B(C.TextMid),
                right, infoY, StringAlignment.Far);

            // --- Fusszeile ---
            float footTextY = rMinus.Y + 4f * s;
            DrawTracked(gs, t.Buffer, fFoot, B(C.TextDim), left, footTextY + 1f * s, 1.1f * s);
            DrawStepButton(rMinus, "\u2212", hover == 1);
            DrawStepButton(rPlus, "+", hover == 2);
            DrawText(gs, t.Percent(cfg.Reserve, "0"), fFootBold, B(C.TextHi),
                (rMinus.Right + rPlus.X) / 2f, footTextY - 1f * s, StringAlignment.Center);
            DrawText(gs, t.Rate(vRate, tRateTail), fSmall, B(C.TextDim),
                right, footTextY, StringAlignment.Far);

            DrawClose();
        }

        void DrawStepButton(RectangleF r, string glyph, bool hot)
        {
            using (GraphicsPath p = Round(r, r.Height / 2f))
                gs.FillPath(B(hot ? C.BtnHover : C.BtnBg), p);
            DrawText(gs, glyph, fFootBold, B(hot ? C.TextHi : C.TextMid),
                r.X + r.Width / 2f, r.Y + 3f * s, StringAlignment.Center);
        }

        void DrawClose()
        {
            float cx = rClose.X + rClose.Width / 2f;
            float cy = rClose.Y + rClose.Height / 2f;
            float d = 4f * s;
            if (hover == 3)
                gs.FillEllipse(B(C.CloseHot), rClose.X, rClose.Y, rClose.Width, rClose.Height);
            Pen pen = P(hover == 3 ? C.TextHi : Color.FromArgb(150, C.TextDim),
                        Math.Max(1.3f, 1.5f * s));
            gs.DrawLine(pen, cx - d, cy - d, cx + d, cy + d);
            gs.DrawLine(pen, cx + d, cy - d, cx - d, cy + d);
        }

        // Immer dasselbe HBITMAP - kein GDI-Objekt pro Bild.
        void Present()
        {
            SZ size = new SZ(); size.cx = W; size.cy = H;
            PT src = new PT();
            PT dst = new PT(); dst.x = Left; dst.y = Top;
            BLENDFUNCTION bf = new BLENDFUNCTION();
            bf.BlendOp = AC_SRC_OVER;
            bf.SourceConstantAlpha = 255;
            bf.AlphaFormat = AC_SRC_ALPHA;

            IntPtr screen = GetDC(IntPtr.Zero);
            try
            {
                UpdateLayeredWindow(Handle, screen, ref dst, ref size, memDC, ref src, 0, ref bf, ULW_ALPHA);
            }
            finally { ReleaseDC(IntPtr.Zero, screen); }
        }

        public void SaveSnapshot(string path)
        {
            Compute();
            DrawDynamic();
            using (Bitmap copy = new Bitmap(surface))
                copy.Save(path, ImageFormat.Png);
        }

        // ------------------------------------------------------------- Helfer
        SolidBrush B(Color c)
        {
            int k = c.ToArgb();
            SolidBrush b;
            if (!brushes.TryGetValue(k, out b)) { b = new SolidBrush(c); brushes[k] = b; }
            return b;
        }

        Pen P(Color c, float w)
        {
            long k = ((long)c.ToArgb() << 16) ^ (long)(w * 16f);
            Pen p;
            if (!pens.TryGetValue(k, out p))
            {
                p = new Pen(c, w);
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                pens[k] = p;
            }
            return p;
        }

        static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = rad * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        static readonly StringFormat SF = MakeSF();
        static StringFormat MakeSF()
        {
            StringFormat f = new StringFormat(StringFormat.GenericTypographic);
            f.FormatFlags |= StringFormatFlags.NoWrap;
            return f;
        }

        static float Ascent(Font f)
        {
            FontFamily fam = f.FontFamily;
            return f.Size * fam.GetCellAscent(f.Style) / fam.GetEmHeight(f.Style);
        }

        static float DrawText(Graphics g, string txt, Font f, Brush b, float x, float y, StringAlignment al)
        {
            SizeF sz = g.MeasureString(txt, f, PointF.Empty, SF);
            float dx = x;
            if (al == StringAlignment.Far) dx = x - sz.Width;
            else if (al == StringAlignment.Center) dx = x - sz.Width / 2f;
            g.DrawString(txt, f, b, dx, y, SF);
            return sz.Width;
        }

        // Ein einzeln gemessenes Leerzeichen liefert im typografischen Modus die
        // Breite 0 - GDI+ schneidet fuehrende und folgende Leerzeichen weg.
        // Beim gesperrten Satz wird aber Zeichen fuer Zeichen gemessen, dadurch
        // faellt in "WEEKLY BUDGET" die Luecke ersatzlos aus. Deshalb wird die
        // Breite aus der Differenz zweier Messungen gewonnen.
        static float SpaceWidth(Graphics g, Font f)
        {
            float mit = g.MeasureString("· ·", f, PointF.Empty, SF).Width;
            float ohne = g.MeasureString("··", f, PointF.Empty, SF).Width;
            float w = mit - ohne;
            return w > 0.5f ? w : f.Size * 0.28f;
        }

        static void DrawTracked(Graphics g, string txt, Font f, Brush b, float x, float y, float track)
        {
            float sp = -1f;
            float cx = x;
            foreach (char ch in txt)
            {
                if (ch == ' ')
                {
                    if (sp < 0) sp = SpaceWidth(g, f);
                    cx += sp + track;
                    continue;
                }
                string sch = ch.ToString();
                g.DrawString(sch, f, b, cx, y, SF);
                cx += g.MeasureString(sch, f, PointF.Empty, SF).Width + track;
            }
        }

        static float MeasureTracked(Graphics g, string txt, Font f, float track)
        {
            float sp = -1f;
            float w = 0;
            foreach (char ch in txt)
            {
                if (ch == ' ')
                {
                    if (sp < 0) sp = SpaceWidth(g, f);
                    w += sp + track;
                    continue;
                }
                w += g.MeasureString(ch.ToString(), f, PointF.Empty, SF).Width + track;
            }
            return w;
        }

        // "2 T 4 Std". Sekunden erscheinen nur in der Restzeit und nur in der
        // letzten Stunde - eine Sekundenanzeige beim Verstrichenen waere ohne
        // Nutzen und wuerde das Neuzeichnen verhundertfachen.
        // fein=true wird fuer die Restzeit benutzt: dort sind Minuten und in der
        // letzten Stunde Sekunden von Interesse. Beim Verstrichenen genuegen Tage
        // und Stunden - eine Sekundenanzeige haette dort keinen Nutzen und wuerde
        // das Neuzeichnen in der ersten Stunde nach dem Reset verhundertfachen.
        string Span(TimeSpan v, bool fein)
        {
            if (v.TotalSeconds < 0) v = TimeSpan.Zero;
            int d = (int)v.TotalDays;
            if (d > 0)
                return d + " " + t.UnitDay + " " + v.Hours + " " + t.UnitHour +
                       (fein ? " " + v.Minutes + " " + t.UnitMin : "");
            if (v.Hours > 0) return v.Hours + " " + t.UnitHour + " " + v.Minutes + " " + t.UnitMin;
            if (fein) return v.Minutes + " " + t.UnitMin + " " + v.Seconds + " " + t.UnitSec;
            return v.Minutes + " " + t.UnitMin;
        }

        static Font MakeFont(float px, FontStyle st)
        {
            return Pick(new string[] { "Segoe UI", "Tahoma" }, px, st);
        }

        static Font MakeSemibold(float px)
        {
            Font f = TryFont("Segoe UI Semibold", px, FontStyle.Regular);
            if (f != null) return f;
            return Pick(new string[] { "Segoe UI", "Tahoma" }, px, FontStyle.Bold);
        }

        static Font Pick(string[] fams, float px, FontStyle st)
        {
            foreach (string fam in fams)
            {
                Font f = TryFont(fam, px, st);
                if (f != null) return f;
            }
            return new Font(FontFamily.GenericSansSerif, px, st, GraphicsUnit.Pixel);
        }

        static Font TryFont(string fam, float px, FontStyle st)
        {
            try
            {
                Font fo = new Font(fam, px, st, GraphicsUnit.Pixel);
                if (string.Equals(fo.Name, fam, StringComparison.OrdinalIgnoreCase)) return fo;
                fo.Dispose();
            }
            catch { }
            return null;
        }

        void DisposeFonts()
        {
            Font[] all = new Font[] { fLabel, fBig, fBigSmall, fSub, fSmall, fFoot, fFootBold };
            foreach (Font f in all) if (f != null) f.Dispose();
            fLabel = fBig = fBigSmall = fSub = fSmall = fFoot = fFootBold = null;
        }

        // ------------------------------------------------------ Fensterposition
        static int DpiAt(Point p)
        {
            try
            {
                PT pt = new PT(); pt.x = p.X; pt.y = p.Y;
                IntPtr mon = MonitorFromPoint(pt, MONITOR_DEFAULTTONEAREST);
                uint dx, dy;
                if (GetDpiForMonitor(mon, 0, out dx, out dy) == 0 && dx >= 48) return (int)dx;
            }
            catch { }
            return 96;
        }

        // Sichtbar ist, was auf IRGENDEINEM Bildschirm liegt. Die Flaechen werden
        // summiert, sonst gilt eine Karte, die sauber ueber zwei Schirme laeuft,
        // faelschlich als verloren. Bezug ist Screen.Bounds, nicht WorkingArea -
        // ein Widget ueber der Taskleiste ist sichtbar.
        bool VisibleEnough(Point at)
        {
            Rectangle c = new Rectangle(
                at.X + (int)card.X, at.Y + (int)card.Y,
                (int)card.Width, (int)card.Height);
            long area = 0;
            foreach (Screen sc in Screen.AllScreens)
            {
                Rectangle r = Rectangle.Intersect(sc.Bounds, c);
                if (r.Width > 0 && r.Height > 0) area += (long)r.Width * r.Height;
            }
            long need = (long)(130 * s) * (long)(70 * s);
            return area >= need;
        }

        Point DefaultPosition()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            return new Point(wa.Right - W - (int)(24 * s), wa.Top + (int)(24 * s));
        }

        void PlaceWindow()
        {
            Point p = cfg.HasPos ? new Point(cfg.X, cfg.Y) : DefaultPosition();
            if (!VisibleEnough(p)) p = DefaultPosition();
            Location = p;
        }

        void EnsureVisible()
        {
            if (VisibleEnough(Location)) return;
            Location = DefaultPosition();
            RememberPosition();
            Repaint();
        }

        void RememberPosition()
        {
            cfg.HasPos = true;
            cfg.X = Left;
            cfg.Y = Top;
            QueueSave();
        }

        void QueueSave()
        {
            saveTimer.Stop();
            saveTimer.Start();
        }

        // -------------------------------------------------------------- Eingabe
        int HitTest(Point p)
        {
            if (rMinus.Contains(p)) return 1;
            if (rPlus.Contains(p)) return 2;
            if (rClose.Contains(p)) return 3;
            if (logo != null && rLogo.Contains(p)) return 4;
            return 0;
        }

        void SetHover(int h)
        {
            if (h == hover) return;
            hover = h;
            Cursor = (h == 4) ? Cursors.Hand : Cursors.Default;
            Repaint();
        }

        void OnDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int h = HitTest(e.Location);
            if (h == 1) { SetReserve(cfg.Reserve - 1); return; }
            if (h == 2) { SetReserve(cfg.Reserve + 1); return; }
            if (h == 3) { Close(); return; }

            // Auch vom Logo aus laesst sich ziehen; ob es ein Klick war,
            // entscheidet sich erst beim Loslassen.
            pressOnLogo = (h == 4);
            pressAt = e.Location;
            dragging = true;
            dragOrigin = e.Location;
        }

        void HandleMove(object sender, MouseEventArgs e)
        {
            // Maus-Capture kann ohne MouseUp verloren gehen, etwa wenn ein
            // anderes Fenster den Fokus an sich reisst.
            if (dragging && (Control.MouseButtons & MouseButtons.Left) == 0)
            {
                dragging = false;
                RememberPosition();
            }
            if (dragging)
            {
                Location = new Point(Left + e.X - dragOrigin.X, Top + e.Y - dragOrigin.Y);
                return;
            }
            SetHover(HitTest(e.Location));
        }

        void OnUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && dragging)
            {
                dragging = false;
                int moved = Math.Abs(e.X - pressAt.X) + Math.Abs(e.Y - pressAt.Y);
                if (pressOnLogo && moved <= 4 && HitTest(e.Location) == 4) OpenWebsite();
                else RememberPosition();
                pressOnLogo = false;
            }
            if (e.Button == MouseButtons.Right && menu != null)
                menu.Show(this, e.Location);
        }

        void OnWheel(object sender, MouseEventArgs e)
        {
            SetReserve(cfg.Reserve + (e.Delta > 0 ? 1 : -1));
        }

        void OpenWebsite()
        {
            try { System.Diagnostics.Process.Start(Website); }
            catch { }
        }

        void SetReserve(int v)
        {
            int old = cfg.Reserve;
            cfg.Reserve = v;
            cfg.Clamp();
            if (cfg.Reserve == old) return;
            QueueSave();
            Repaint();
        }

        // ------------------------------------------------------ Systemereignisse
        void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock ||
                e.Reason == SessionSwitchReason.ConsoleDisconnect)
                timer.Stop();
            else if (e.Reason == SessionSwitchReason.SessionUnlock ||
                     e.Reason == SessionSwitchReason.ConsoleConnect)
            {
                Repaint();
                timer.Start();
            }
        }

        void OnPowerMode(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume) Repaint();
        }

        void OnTimeChanged(object sender, EventArgs e) { Repaint(); }

        // ------------------------------------------------------------ Infobereich
        void BuildTray()
        {
            try
            {
                Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico");
                if (st != null)
                {
                    using (st) trayIcon = new Icon(st, SystemInformation.SmallIconSize);
                }
            }
            catch { trayIcon = null; }

            tray = new NotifyIcon();
            tray.Icon = trayIcon != null ? trayIcon : SystemIcons.Application;
            tray.Text = "Abo Verbrauch Timer";
            tray.Visible = true;
            tray.ContextMenuStrip = menu;
            tray.MouseUp += delegate(object o, MouseEventArgs e)
            {
                // Linksklick holt das Widget zurueck - der Notausgang, wenn es
                // auf einem abgesteckten Bildschirm verschwunden ist.
                if (e.Button != MouseButtons.Left) return;
                if (!Visible) Show();
                EnsureVisible();
                TopMost = false; TopMost = cfg.TopMost;
                Present();
            };
        }

        void UpdateTrayText()
        {
            if (tray == null) return;
            string s2 = t.Percent(vAllowed, "0.0") + " · " + t.Left + " " + Span(vLeft, false);
            if (s2.Length > 62) s2 = s2.Substring(0, 62);
            try { tray.Text = s2; }
            catch { }
        }

        // ---------------------------------------------------------------- Menue
        // Das Kontextmenue bleibt bewusst kurz: alles Einstellbare liegt im
        // Einstellungsfenster. Untermenues mit 24 Stunden oder 31 Monatstagen
        // durchzuscrollen war eine Zumutung.
        void BuildMenu()
        {
            if (menu != null) { menu.Dispose(); menu = null; }

            ContextMenuStrip m = new ContextMenuStrip();
            m.Renderer = new DarkRenderer();
            m.BackColor = Color.FromArgb(28, 31, 38);
            m.ForeColor = C.TextHi;
            m.ShowImageMargin = false;
            m.ShowCheckMargin = true;      // sonst bleiben Haken unsichtbar

            ToolStripMenuItem settings = new ToolStripMenuItem(t.MenuSettings);
            settings.Click += delegate { OpenSettings(); };
            m.Items.Add(settings);

            m.Items.Add(new ToolStripSeparator());

            // Schneller Griff fuer den haeufigsten Handgriff im Intervall-Betrieb
            ToolStripMenuItem ivlNow = new ToolStripMenuItem(t.MenuIntervalNow);
            ivlNow.Click += delegate
            {
                cfg.IntervalAnchor = DateTime.Now.Ticks;
                QueueSave(); Repaint();
            };
            ivlNow.Available = (cfg.Cycle == Cyc.Interval);
            m.Items.Add(ivlNow);

            ToolStripMenuItem top = new ToolStripMenuItem(t.MenuTopMost);
            top.Checked = cfg.TopMost;
            top.Click += delegate
            {
                cfg.TopMost = !cfg.TopMost;
                TopMost = cfg.TopMost;
                QueueSave(); RebuildMenus();
            };
            m.Items.Add(top);

            ToolStripMenuItem pos = new ToolStripMenuItem(t.MenuResetPos);
            pos.Click += delegate
            {
                Location = DefaultPosition();
                RememberPosition();
                Repaint();
            };
            m.Items.Add(pos);

            m.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem quit = new ToolStripMenuItem(t.MenuQuit);
            quit.Click += delegate { Close(); };
            m.Items.Add(quit);

            StyleMenu(m);
            menu = m;
            ApplyMenuFont();
            if (tray != null) tray.ContextMenuStrip = menu;
        }

        // Farben und Haken-Rand fuer jedes Untermenue einzeln setzen. Untermenues
        // sind eigene Steuerelemente und erben ForeColor NICHT vom Hauptmenue -
        // ohne das steht schwarze Schrift auf dunklem Grund.
        static void StyleMenu(ToolStrip strip)
        {
            strip.BackColor = Color.FromArgb(28, 31, 38);
            strip.ForeColor = C.TextHi;
            foreach (ToolStripItem it in strip.Items) StyleItem(it);
        }

        static void StyleItem(ToolStripItem it)
        {
            it.ForeColor = C.TextHi;
            it.BackColor = Color.FromArgb(28, 31, 38);
            ToolStripMenuItem mi = it as ToolStripMenuItem;
            if (mi == null || !mi.HasDropDownItems) return;
            ToolStripDropDownMenu dd = mi.DropDown as ToolStripDropDownMenu;
            if (dd != null)
            {
                dd.BackColor = Color.FromArgb(28, 31, 38);
                dd.ForeColor = C.TextHi;
                dd.ShowImageMargin = false;
                dd.ShowCheckMargin = true;
            }
            foreach (ToolStripItem sub in mi.DropDownItems) StyleItem(sub);
        }
        SettingsWindow settingsWin;

        void OpenSettings()
        {
            if (settingsWin != null && !settingsWin.IsDisposed)
            {
                settingsWin.Activate();
                return;
            }
            settingsWin = new SettingsWindow(cfg, t, dpi, delegate
            {
                // Sprache oder Groesse koennen sich geaendert haben
                ApplyLanguage();
                BuildLayout();
                ApplyMenuFont();
                RebuildMenus();
                TopMost = cfg.TopMost;
                EnsureVisible();
                Repaint();
            });
            settingsWin.FormClosed += delegate { settingsWin = null; };
            settingsWin.TopMost = cfg.TopMost;
            settingsWin.Show(this);
        }

        void RebuildMenus() { BuildMenu(); }

        void SetLanguage(string code)
        {
            cfg.Language = code;
            cfg.Clamp();
            ApplyLanguage();
            QueueSave();
            BuildLayout();      // die Fusszeile haengt an der Breite des Wortes
            RebuildMenus();
            Repaint();
        }

        // Groesse in Pixeln, damit das Menue auf jedem Bildschirm gleich wirkt.
        void ApplyMenuFont()
        {
            if (menu == null) return;
            Font old = menuFont;
            menuFont = new Font("Segoe UI", 12f * (dpi / 96f), GraphicsUnit.Pixel);
            menu.Font = menuFont;
            if (old != null) old.Dispose();
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunName = "AboVerbrauchTimer";

        public static bool AutostartEnabled()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, false))
                    return k != null && k.GetValue(RunName) != null;
            }
            catch { return false; }
        }

        public static void SetAutostart(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    if (on) k.SetValue(RunName, "\"" + Application.ExecutablePath + "\"");
                    else if (k.GetValue(RunName) != null) k.DeleteValue(RunName, false);
                }
            }
            catch { }
        }

        // ------------------------------------------------------------ Aufraeumen
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            saveTimer.Stop();
            timer.Stop();
            if (VisibleEnough(Location)) { cfg.HasPos = true; cfg.X = Left; cfg.Y = Top; }
            cfg.Save();
            if (tray != null) tray.Visible = false;
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SystemEvents.SessionSwitch -= OnSessionSwitch;
                SystemEvents.PowerModeChanged -= OnPowerMode;
                SystemEvents.TimeChanged -= OnTimeChanged;
                timer.Dispose();
                saveTimer.Dispose();
                if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
                if (trayIcon != null) { trayIcon.Dispose(); trayIcon = null; }
                if (menu != null) { menu.Dispose(); menu = null; }
                if (menuFont != null) { menuFont.Dispose(); menuFont = null; }
                ReleaseSurface();
                if (chrome != null) { chrome.Dispose(); chrome = null; }
                if (logo != null) { logo.Dispose(); logo = null; }
                foreach (SolidBrush b in brushes.Values) b.Dispose();
                foreach (Pen p in pens.Values) p.Dispose();
                brushes.Clear(); pens.Clear();
                DisposeFonts();
            }
            base.Dispose(disposing);
        }
    }

    // Dunkles Kontextmenue.
    //
    // Die Farben werden im Renderer ERZWUNGEN und nicht ueber ForeColor vererbt:
    // jedes Untermenue ist ein eigenes Steuerelement und faellt sonst auf die
    // Systemfarbe zurueck - schwarze Schrift auf dunklem Grund.
    class DarkRenderer : ToolStripProfessionalRenderer
    {
        public DarkRenderer() : base(new DarkTable()) { }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? C.TextHi : C.TextDim;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = C.TextMid;
            base.OnRenderArrow(e);
        }

        // Eigener Haken. Der eingebaute wird in Systemfarbe gezeichnet und
        // verschwindet auf dunklem Grund.
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle r = e.ImageRectangle;
            if (r.Width < 4 || r.Height < 4) return;
            Graphics g = e.Graphics;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float w = Math.Min(r.Width, r.Height) * 0.55f;
            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;
            using (Pen p = new Pen(C.AccentA, Math.Max(1.6f, w * 0.20f)))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                g.DrawLines(p, new PointF[]
                {
                    new PointF(cx - w * 0.50f, cy + w * 0.05f),
                    new PointF(cx - w * 0.12f, cy + w * 0.42f),
                    new PointF(cx + w * 0.52f, cy - w * 0.40f)
                });
            }
            g.SmoothingMode = old;
        }
    }

    class DarkTable : ProfessionalColorTable
    {
        static readonly Color Bg = Color.FromArgb(28, 31, 38);
        static readonly Color Sel = Color.FromArgb(56, 62, 75);
        static readonly Color Bdr = Color.FromArgb(52, 58, 70);

        public override Color MenuItemSelected { get { return Sel; } }
        public override Color MenuItemSelectedGradientBegin { get { return Sel; } }
        public override Color MenuItemSelectedGradientEnd { get { return Sel; } }
        public override Color MenuItemBorder { get { return Sel; } }
        public override Color MenuBorder { get { return Bdr; } }
        public override Color ToolStripDropDownBackground { get { return Bg; } }
        public override Color ImageMarginGradientBegin { get { return Bg; } }
        public override Color ImageMarginGradientMiddle { get { return Bg; } }
        public override Color ImageMarginGradientEnd { get { return Bg; } }
        public override Color SeparatorDark { get { return Bdr; } }
        public override Color SeparatorLight { get { return Bg; } }
        public override Color MenuItemPressedGradientBegin { get { return Bg; } }
        public override Color MenuItemPressedGradientEnd { get { return Bg; } }
        public override Color CheckBackground { get { return Color.FromArgb(214, 100, 66); } }
        public override Color CheckSelectedBackground { get { return Color.FromArgb(230, 120, 86); } }
    }
}
