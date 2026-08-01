// -----------------------------------------------------------------------------
//  Einstellungsfenster.
//
//  Bewusst als Raster zum Anklicken aufgebaut statt als Menuebaum: 24 Stunden
//  und 31 Monatstage in Untermenues durchzuscrollen ist eine Zumutung. Hier ist
//  jeder Wert ein Klick.
//
//  Aufbau: dunkles, rahmenloses Fenster im Stil des Widgets. Die Bedienelemente
//  sind gewoehnliche Schaltflaechen im Flachstil - dadurch funktionieren Tastatur,
//  Fokus und Anzeigehilfen wie gewohnt, waehrend das Aussehen vollstaendig
//  selbst bestimmt ist.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace AboVerbrauchTimer
{
    class SettingsWindow : Form
    {
        readonly Settings cfg;
        readonly Action onChanged;
        Texts t;
        float s;

        readonly List<Label> labels = new List<Label>();
        readonly List<PointF[]> headers = new List<PointF[]>();
        readonly List<string> headerText = new List<string>();
        readonly List<PointF> headerPos = new List<PointF>();

        Font fHead, fBody, fTitle, fSmall;
        ContextMenuStrip presetMenu;
        Preset chosenPreset;
        RectangleF bufferBar;
        bool dragging;
        Point dragOrigin;

        public SettingsWindow(Settings settings, Texts texts, int dpi, Action changed)
        {
            cfg = settings;
            t = texts;
            onChanged = changed;
            s = (dpi / 96f) * (settings.ScalePercent / 100f);
            if (s < 1f) s = 1f;          // das Fenster nie unter Normalgroesse

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(24, 27, 33);
            ShowInTaskbar = false;
            KeyPreview = true;
            DoubleBuffered = true;
            Text = texts.WinTitle;

            fTitle = new Font("Segoe UI Semibold", 15f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            fHead = new Font("Segoe UI", 10f * s, FontStyle.Bold, GraphicsUnit.Pixel);
            fBody = new Font("Segoe UI", 12f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            fSmall = new Font("Segoe UI", 11f * s, FontStyle.Regular, GraphicsUnit.Pixel);

            Build();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { Close(); e.Handled = true; return; }
            base.OnKeyDown(e);
        }

        // ------------------------------------------------------------- Aufbau
        void Build()
        {
            SuspendLayout();
            foreach (Control c in Controls) c.Dispose();
            Controls.Clear();
            headerText.Clear();
            headerPos.Clear();

            float pad = 26f * s;
            float w = 580f * s;
            float x = pad;
            float y = 58f * s;                    // unter der Titelzeile
            float inner = w - 2 * pad;

            // ---------------------------------------------------- Voreinstellung
            Head(t.MenuPreset, x, y); y += 22f * s;
            Button pb = Mk(t.MenuPreset + " …", x, y, 300f * s, 30f * s, false,
                delegate { ShowPresetMenu(); });
            pb.TextAlign = ContentAlignment.MiddleLeft;
            pb.Padding = new Padding((int)(10 * s), 0, 0, 0);
            y += 34f * s;
            if (chosenPreset != null)
            {
                Info(chosenPreset.Quelle, x, y,
                     chosenPreset.Kontobezogen ? C.AccentA : C.TextDim);
                y += 22f * s;
            }
            y += 10f * s;

            // ----------------------------------------------------------- Zyklus
            Head(t.MenuCycle, x, y); y += 22f * s;
            int[] cycles = new int[] { Cyc.Daily, Cyc.Weekly, Cyc.Monthly, Cyc.Interval };
            float cw = (inner - 3 * 8f * s) / 4f;
            for (int i = 0; i < 4; i++)
            {
                int c = cycles[i];
                Mk(t.CycleName(c), x + i * (cw + 8f * s), y, cw, 32f * s, cfg.Cycle == c,
                   delegate
                   {
                       cfg.Cycle = c;
                       if (c == Cyc.Interval && cfg.IntervalAnchor == 0)
                           cfg.IntervalAnchor = DateTime.Now.Ticks;
                       Changed(); Build();
                   });
            }
            y += 32f * s + 18f * s;

            // -------------------------------------------------- Reset-Zeitpunkt
            if (cfg.Cycle == Cyc.Interval)
            {
                // Ueberschrift aus der Zyklusbezeichnung, nicht aus dem
                // Menuepunkt - sonst stuende hier "Intervalldauer" und direkt
                // darunter noch einmal "Dauer".
                Head(t.CycleInterval, x, y); y += 22f * s;

                Sub(t.LblDuration, x, y + 6f * s);
                float gx = x + 70f * s;
                int[] hrs = new int[] { 1, 2, 3, 4, 5, 6, 8, 12 };
                float bw = (inner - 70f * s - 7 * 6f * s) / 8f;
                for (int i = 0; i < hrs.Length; i++)
                {
                    int h = hrs[i];
                    Mk(h + " " + t.UnitHour, gx + i * (bw + 6f * s), y, bw, 30f * s,
                       cfg.IntervalHours == h,
                       delegate { cfg.IntervalHours = h; Changed(); Build(); });
                }
                y += 36f * s;

                int[] longs = new int[] { 24, 168, 720 };
                float lw = 84f * s;
                for (int i = 0; i < longs.Length; i++)
                {
                    int h = longs[i];
                    Mk((h / 24) + " " + t.UnitDay, gx + i * (lw + 6f * s), y, lw, 30f * s,
                       cfg.IntervalHours == h,
                       delegate { cfg.IntervalHours = h; Changed(); Build(); });
                }
                y += 40f * s;

                Button now = Mk(t.MenuIntervalNow, x, y, 240f * s, 32f * s, false,
                    delegate { cfg.IntervalAnchor = DateTime.Now.Ticks; Changed(); Build(); });
                now.BackColor = Color.FromArgb(52, 58, 70);

                TimeSpan run = TimeSpan.Zero;
                if (cfg.IntervalAnchor > 0)
                {
                    DateTime a = new DateTime(cfg.IntervalAnchor, DateTimeKind.Local);
                    double n = Math.Max(1, cfg.IntervalHours);
                    double k = Math.Floor((DateTime.Now - a).TotalHours / n);
                    run = DateTime.Now - a.AddHours(k * n);
                }
                Info(t.LblRunningSince + "  " + Dauer(run), x + 252f * s, y + 7f * s, C.TextDim);
                y += 32f * s + 18f * s;
            }
            else
            {
                Head(t.SecTime, x, y); y += 24f * s;

                if (cfg.Cycle == Cyc.Weekly)
                {
                    float dw = (inner - 6 * 6f * s) / 7f;
                    for (int i = 0; i < 7; i++)
                    {
                        int d = i;
                        Mk(t.DayShort[d], x + i * (dw + 6f * s), y, dw, 30f * s, cfg.ResetDay == d,
                           delegate { cfg.ResetDay = d; Changed(); Build(); });
                    }
                    y += 38f * s;
                }
                else if (cfg.Cycle == Cyc.Monthly)
                {
                    float dw = (inner - 6 * 6f * s) / 7f;
                    for (int i = 1; i <= 31; i++)
                    {
                        int d = i;
                        int col = (i - 1) % 7, row = (i - 1) / 7;
                        Mk(d.ToString(CultureInfo.InvariantCulture),
                           x + col * (dw + 6f * s), y + row * (28f * s + 5f * s),
                           dw, 28f * s, cfg.ResetDayOfMonth == d,
                           delegate { cfg.ResetDayOfMonth = d; Changed(); Build(); });
                    }
                    y += 5 * (28f * s + 5f * s) + 8f * s;
                }

                // Stunden 0-23 als 8x3-Raster
                Sub(t.LblHour, x, y + 6f * s);
                float hx = x + 70f * s;
                float hw = (inner - 70f * s - 7 * 5f * s) / 8f;
                for (int i = 0; i < 24; i++)
                {
                    int h = i;
                    int col = i % 8, row = i / 8;
                    Mk(h.ToString("00", CultureInfo.InvariantCulture),
                       hx + col * (hw + 5f * s), y + row * (27f * s + 5f * s),
                       hw, 27f * s, cfg.ResetHour == h,
                       delegate { cfg.ResetHour = h; Changed(); Build(); });
                }
                y += 3 * (27f * s + 5f * s) + 10f * s;

                // Minuten in Fuenferschritten
                Sub(t.LblMinute, x, y + 6f * s);
                float mw = (inner - 70f * s - 11 * 5f * s) / 12f;
                for (int i = 0; i < 12; i++)
                {
                    int mm = i * 5;
                    Mk(mm.ToString("00", CultureInfo.InvariantCulture),
                       hx + i * (mw + 5f * s), y, mw, 27f * s, cfg.ResetMinute == mm,
                       delegate { cfg.ResetMinute = mm; Changed(); Build(); });
                }
                y += 27f * s + 20f * s;
            }

            // ----------------------------------------------------------- Puffer
            Head(t.Buffer, x, y); y += 24f * s;
            Mk("−", x, y, 34f * s, 30f * s, false,
               delegate { cfg.Reserve = Math.Max(0, cfg.Reserve - 1); Changed(); Build(); });
            Info(t.Percent(cfg.Reserve, "0"), x + 44f * s, y + 6f * s, C.TextHi);
            Mk("+", x + 104f * s, y, 34f * s, 30f * s, false,
               delegate { cfg.Reserve = Math.Min(60, cfg.Reserve + 1); Changed(); Build(); });
            bufferBar = new RectangleF(x + 152f * s, y + 11f * s, inner - 152f * s, 8f * s);
            y += 30f * s + 20f * s;

            // ---------------------------------------------------------- Anzeige
            Head(t.SecDisplay, x, y); y += 24f * s;

            // Die Sprachnamen sind unterschiedlich lang - "Как в системе" passt
            // nicht in dieselbe Breite wie "Deutsch". Deshalb wird jede
            // Schaltflaeche nach ihrem gemessenen Text bemessen.
            Sub(t.MenuLanguage, x, y + 6f * s);
            string[] codes = new string[] { "auto", "de", "en", "ru", "es" };
            string[] caps = new string[5];
            caps[0] = t.MenuAuto;
            for (int i = 1; i < 5; i++) caps[i] = Lang.Names[i - 1];

            float gap = 6f * s;
            float avail = inner - 70f * s;
            float[] wds = new float[5];
            float sum = 0;
            for (int i = 0; i < 5; i++)
            {
                wds[i] = TextRenderer.MeasureText(caps[i], fBody).Width + 20f * s;
                sum += wds[i];
            }
            float frei = avail - 4 * gap;
            if (sum > frei) { float k = frei / sum; for (int i = 0; i < 5; i++) wds[i] *= k; }
            else { float extra = (frei - sum) / 5f; for (int i = 0; i < 5; i++) wds[i] += extra; }

            float bx2 = x + 70f * s;
            for (int i = 0; i < 5; i++)
            {
                string code = codes[i];
                Mk(caps[i], bx2, y, wds[i], 28f * s, cfg.Language == code,
                   delegate { cfg.Language = code; Changed(); ReloadTexts(); Build(); });
                bx2 += wds[i] + gap;
            }
            y += 36f * s;

            float lw2 = (inner - 70f * s - 4 * 6f * s) / 5f;

            Sub(t.MenuSize, x, y + 6f * s);
            int[] scales = new int[] { 85, 100, 115, 130, 150 };
            for (int i = 0; i < scales.Length; i++)
            {
                int sc = scales[i];
                Mk(t.Percent(sc, "0"), x + 70f * s + i * (lw2 + 6f * s), y, lw2, 28f * s,
                   cfg.ScalePercent == sc,
                   delegate { cfg.ScalePercent = sc; Changed(); Build(); });
            }
            y += 36f * s;

            Mk(t.MenuTopMost, x, y, (inner - 10f * s) / 2f, 30f * s, cfg.TopMost,
               delegate { cfg.TopMost = !cfg.TopMost; Changed(); Build(); });
            Mk(t.MenuAutostart, x + (inner - 10f * s) / 2f + 10f * s, y,
               (inner - 10f * s) / 2f, 30f * s, Widget.AutostartEnabled(),
               delegate { Widget.SetAutostart(!Widget.AutostartEnabled()); Build(); });
            y += 30f * s + 22f * s;

            // -------------------------------------------------------- Schliessen
            Button close = Mk(t.BtnClose, x + inner - 120f * s, y, 120f * s, 32f * s, false,
                delegate { Close(); });
            close.BackColor = C.AccentB;
            close.ForeColor = Color.White;
            y += 32f * s + pad;

            ClientSize = new Size((int)w, (int)y);
            ResumeLayout();
            Invalidate();
        }

        void ReloadTexts()
        {
            cfg.Clamp();
            bool auto = (cfg.Language == "auto");
            string code = auto ? Lang.Detect() : cfg.Language;
            t = Lang.For(code);
            t.Culture = Lang.CultureFor(code, auto);
            Text = t.WinTitle;
        }

        void Changed()
        {
            cfg.Clamp();
            cfg.Save();
            if (onChanged != null) onChanged();
        }

        string Dauer(TimeSpan v)
        {
            if (v.TotalSeconds < 0) v = TimeSpan.Zero;
            int d = (int)v.TotalDays;
            if (d > 0) return d + " " + t.UnitDay + " " + v.Hours + " " + t.UnitHour;
            if (v.Hours > 0) return v.Hours + " " + t.UnitHour + " " + v.Minutes + " " + t.UnitMin;
            return v.Minutes + " " + t.UnitMin;
        }

        // ------------------------------------------------------- Bausteine
        Button Mk(string text, float x, float y, float w, float h, bool active, EventHandler click)
        {
            Button b = new Button();
            b.Text = text;
            b.SetBounds((int)Math.Round(x), (int)Math.Round(y),
                        (int)Math.Round(w), (int)Math.Round(h));
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = active ? C.AccentB : Color.FromArgb(38, 43, 53);
            b.ForeColor = active ? Color.White : C.TextMid;
            b.FlatAppearance.MouseOverBackColor = active
                ? Color.FromArgb(230, 120, 86)
                : Color.FromArgb(56, 62, 75);
            b.FlatAppearance.MouseDownBackColor = C.AccentB;
            b.Font = fBody;
            b.TabStop = true;
            b.UseVisualStyleBackColor = false;
            b.Click += click;
            Controls.Add(b);
            return b;
        }

        void Head(string text, float x, float y)
        {
            headerText.Add(text.ToUpperInvariant());
            headerPos.Add(new PointF(x, y));
        }

        void Sub(string text, float x, float y)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = fSmall;
            l.ForeColor = C.TextDim;
            l.AutoSize = true;
            l.Location = new Point((int)x, (int)y);
            l.BackColor = Color.Transparent;
            Controls.Add(l);
        }

        void Info(string text, float x, float y, Color col)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = fSmall;
            l.ForeColor = col;
            l.AutoSize = true;
            l.Location = new Point((int)x, (int)y);
            l.BackColor = Color.Transparent;
            Controls.Add(l);
        }

        void ShowPresetMenu()
        {
            if (presetMenu != null) presetMenu.Dispose();
            presetMenu = new ContextMenuStrip();
            presetMenu.Renderer = new DarkRenderer();
            presetMenu.BackColor = Color.FromArgb(28, 31, 38);
            presetMenu.ForeColor = C.TextHi;
            presetMenu.ShowImageMargin = false;
            presetMenu.Font = new Font("Segoe UI", 12f * s, GraphicsUnit.Pixel);

            foreach (Preset p in Presets.All())
            {
                Preset pp = p;
                ToolStripMenuItem it = new ToolStripMenuItem(pp.Label(t));
                it.Click += delegate
                {
                    pp.ApplyTo(cfg);
                    chosenPreset = pp;
                    Changed();
                    Build();
                };
                presetMenu.Items.Add(it);
            }
            presetMenu.Show(this, new Point((int)(26 * s), (int)(112 * s)));
        }

        // -------------------------------------------------------------- Zeichnen
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            // Titelzeile
            using (SolidBrush b = new SolidBrush(C.TextHi))
                g.DrawString(t.WinTitle, fTitle, b, 26f * s, 20f * s);
            using (Pen p = new Pen(Color.FromArgb(46, 52, 63), 1f))
                g.DrawLine(p, 0, 48f * s, ClientSize.Width, 48f * s);

            // Schliesskreuz
            float cx = ClientSize.Width - 26f * s, cy = 30f * s, d = 5f * s;
            using (Pen p = new Pen(C.TextDim, Math.Max(1.4f, 1.5f * s)))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                g.DrawLine(p, cx - d, cy - d, cx + d, cy + d);
                g.DrawLine(p, cx + d, cy - d, cx - d, cy + d);
            }

            // Abschnittsueberschriften, gesperrt gesetzt wie im Widget
            using (SolidBrush b = new SolidBrush(C.TextDim))
                for (int i = 0; i < headerText.Count; i++)
                    Tracked(g, headerText[i], fHead, b, headerPos[i].X, headerPos[i].Y, 1.2f * s);

            // Pufferbalken
            if (bufferBar.Width > 10)
            {
                using (GraphicsPath p = RoundRect(bufferBar, bufferBar.Height / 2f))
                using (SolidBrush b = new SolidBrush(C.Track))
                    g.FillPath(b, p);
                float zx = bufferBar.X + bufferBar.Width * (float)((100.0 - cfg.Reserve) / 100.0);
                RectangleF zone = new RectangleF(zx, bufferBar.Y, bufferBar.Right - zx, bufferBar.Height);
                using (GraphicsPath clip = RoundRect(bufferBar, bufferBar.Height / 2f))
                {
                    g.SetClip(clip, CombineMode.Intersect);
                    using (SolidBrush b = new SolidBrush(C.ReserveBg)) g.FillRectangle(b, zone);
                    using (HatchBrush hb = new HatchBrush(HatchStyle.LightUpwardDiagonal,
                        Color.FromArgb(60, 255, 190, 190), Color.Transparent))
                        g.FillRectangle(hb, zone);
                    g.ResetClip();
                }
            }

            // Rahmen
            using (Pen p = new Pen(Color.FromArgb(60, 66, 78), 1f))
                g.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        static GraphicsPath RoundRect(RectangleF r, float rad)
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

        // Leerzeichen einzeln gemessen ergeben im typografischen Modus 0 - siehe
        // die ausfuehrliche Begruendung in Widget.SpaceWidth.
        static void Tracked(Graphics g, string txt, Font f, Brush b, float x, float y, float track)
        {
            StringFormat sf = StringFormat.GenericTypographic;
            float sp = -1f;
            float cx = x;
            foreach (char ch in txt)
            {
                if (ch == ' ')
                {
                    if (sp < 0)
                    {
                        float d = g.MeasureString("· ·", f, PointF.Empty, sf).Width
                                - g.MeasureString("··", f, PointF.Empty, sf).Width;
                        sp = d > 0.5f ? d : f.Size * 0.28f;
                    }
                    cx += sp + track;
                    continue;
                }
                string sc = ch.ToString();
                g.DrawString(sc, f, b, cx, y, sf);
                cx += g.MeasureString(sc, f, PointF.Empty, sf).Width + track;
            }
        }

        // Fenster laesst sich an der Titelzeile ziehen, das Kreuz schliesst es.
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (e.Y > 48f * s) return;
            if (e.X > ClientSize.Width - 42f * s) { Close(); return; }
            dragging = true;
            dragOrigin = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging && (Control.MouseButtons & MouseButtons.Left) == 0) dragging = false;
            if (dragging) Location = new Point(Left + e.X - dragOrigin.X, Top + e.Y - dragOrigin.Y);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (presetMenu != null) { presetMenu.Dispose(); presetMenu = null; }
                if (fTitle != null) fTitle.Dispose();
                if (fHead != null) fHead.Dispose();
                if (fBody != null) fBody.Dispose();
                if (fSmall != null) fSmall.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
