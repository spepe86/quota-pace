// -----------------------------------------------------------------------------
//  Einstellungsfenster.
//
//  Aufbau nach dem heute ueblichen Muster: Karten mit Zeilen, in jeder Zeile
//  links die Beschriftung, rechts das Bedienelement. Werte mit mehr als vier
//  Moeglichkeiten kommen in eine Aufklappliste, Ja/Nein-Werte bekommen einen
//  Schiebeschalter, der Puffer einen Schieberegler.
//
//  Die erste Fassung hatte fuer JEDEN Wert einen eigenen Knopf - 24 fuer die
//  Stunde, 31 fuer den Tag, zusammen rund 90 gleich aussehende Rechtecke. Das
//  war bedienbar, aber es erschlug einen. Jetzt sind rund zehn Bedienelemente
//  sichtbar, ohne dass ein Wert schwerer erreichbar waere.
//
//  Alle Bedienelemente sind selbst gezeichnet, aber echte Steuerelemente -
//  dadurch funktionieren Tastatur, Fokus und Anzeigehilfen wie gewohnt.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace AboVerbrauchTimer
{
    // ----------------------------------------------------------------- Farben
    static class S
    {
        public static readonly Color Fenster = Color.FromArgb(24, 27, 33);
        public static readonly Color Karte = Color.FromArgb(34, 38, 46);
        public static readonly Color KarteRand = Color.FromArgb(46, 51, 61);
        public static readonly Color Trenner = Color.FromArgb(44, 49, 59);
        public static readonly Color Feld = Color.FromArgb(46, 51, 61);
        public static readonly Color FeldHover = Color.FromArgb(58, 64, 76);
        public static readonly Color Spur = Color.FromArgb(58, 64, 76);
        public static readonly Color Knopf = Color.FromArgb(236, 239, 244);
        public static readonly Color Fokus = Color.FromArgb(150, 243, 166, 122);
    }

    // ------------------------------------------------------- Grundbaustein
    abstract class Baustein : Control
    {
        protected bool hover;
        protected float s;

        protected Baustein(float scale)
        {
            s = scale;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override bool IsInputKey(Keys k)
        {
            if (k == Keys.Left || k == Keys.Right || k == Keys.Space) return true;
            return base.IsInputKey(k);
        }

        public static GraphicsPath Rund(RectangleF r, float rad)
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

        protected void Fokusring(Graphics g, RectangleF r, float rad)
        {
            if (!Focused) return;
            using (Pen p = new Pen(S.Fokus, Math.Max(1.5f, 1.6f * s)))
            using (GraphicsPath path = Rund(RectangleF.Inflate(r, 2f * s, 2f * s), rad + 2f * s))
                g.DrawPath(p, path);
        }
    }

    // ------------------------------------------- Aufklappknopf (Wert + Pfeil)
    class Chip : Baustein
    {
        public string Wert = "";

        // Ein Chip ohne Pfeil ist ein Befehl, keine Auswahl. Der Pfeil wuerde
        // sonst eine Liste versprechen, die gar nicht aufgeht.
        public bool Pfeil = true;

        public event EventHandler Aufklappen;

        public Chip(float scale) : base(scale) { }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button == MouseButtons.Left && Aufklappen != null) Aufklappen(this, EventArgs.Empty);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter || e.KeyCode == Keys.Down)
                && Aufklappen != null)
            {
                Aufklappen(this, EventArgs.Empty);
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Rund(r, 7f * s))
            using (SolidBrush b = new SolidBrush(hover ? S.FeldHover : S.Feld))
                g.FillPath(b, p);
            Fokusring(g, r, 7f * s);

            float pfeilB = Pfeil ? 9f * s : 0f;
            float rand = 12f * s;
            RectangleF tr = new RectangleF(rand, 0,
                Width - rand * 2 - pfeilB - (Pfeil ? 6f * s : 0f), Height);
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Alignment = Pfeil ? StringAlignment.Far : StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                using (SolidBrush b = new SolidBrush(C.TextHi))
                    g.DrawString(Wert, Font, b, tr, sf);
            }

            if (!Pfeil) return;

            // Pfeil nach unten
            float cx = Width - rand - pfeilB / 2f;
            float cy = Height / 2f;
            float w = pfeilB / 2f;
            using (Pen p = new Pen(C.TextMid, Math.Max(1.4f, 1.5f * s)))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                g.DrawLines(p, new PointF[]
                {
                    new PointF(cx - w, cy - w * 0.45f),
                    new PointF(cx, cy + w * 0.55f),
                    new PointF(cx + w, cy - w * 0.45f)
                });
            }
        }
    }

    // ------------------------------------------------------- Schiebeschalter
    class Schalter : Baustein
    {
        bool an;
        public bool An
        {
            get { return an; }
            set { if (an != value) { an = value; Invalidate(); } }
        }
        public event EventHandler Umgeschaltet;

        public Schalter(float scale) : base(scale) { }

        void Toggle()
        {
            an = !an;
            Invalidate();
            if (Umgeschaltet != null) Umgeschaltet(this, EventArgs.Empty);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button == MouseButtons.Left) Toggle();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { Toggle(); e.Handled = true; return; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float h = Height - 2f * s;
            RectangleF r = new RectangleF(0, 1f * s, Width - 1, h);
            using (GraphicsPath p = Rund(r, h / 2f))
            using (SolidBrush b = new SolidBrush(an ? C.AccentB : (hover ? S.FeldHover : S.Spur)))
                g.FillPath(b, p);
            Fokusring(g, r, h / 2f);

            float d = h - 4f * s;
            float kx = an ? r.Right - d - 2f * s : r.X + 2f * s;
            using (SolidBrush b = new SolidBrush(an ? Color.White : S.Knopf))
                g.FillEllipse(b, kx, r.Y + 2f * s, d, d);
        }
    }

    // ---------------------------------------------------------- Schieberegler
    class Regler : Baustein
    {
        int wert, min, max;
        bool zieht;
        public event EventHandler Geaendert;

        public Regler(float scale, int minimum, int maximum) : base(scale)
        {
            min = minimum; max = maximum;
        }

        public int Wert
        {
            get { return wert; }
            set
            {
                int v = Math.Max(min, Math.Min(max, value));
                if (v == wert) return;
                wert = v;
                Invalidate();
                if (Geaendert != null) Geaendert(this, EventArgs.Empty);
            }
        }

        float Rand { get { return 9f * s; } }

        void AusX(int x)
        {
            float nutz = Width - 2 * Rand;
            if (nutz <= 1) return;
            float f = (x - Rand) / nutz;
            Wert = (int)Math.Round(min + f * (max - min));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button != MouseButtons.Left) return;
            zieht = true;
            AusX(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (zieht && (Control.MouseButtons & MouseButtons.Left) == 0) zieht = false;
            if (zieht) AusX(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e) { zieht = false; base.OnMouseUp(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) { Wert = wert - 1; e.Handled = true; return; }
            if (e.KeyCode == Keys.Right) { Wert = wert + 1; e.Handled = true; return; }
            if (e.KeyCode == Keys.Home) { Wert = min; e.Handled = true; return; }
            if (e.KeyCode == Keys.End) { Wert = max; e.Handled = true; return; }
            base.OnKeyDown(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Wert = wert + (e.Delta > 0 ? 1 : -1);
            base.OnMouseWheel(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float cy = Height / 2f;
            float hoehe = 4f * s;
            RectangleF spur = new RectangleF(Rand, cy - hoehe / 2f, Width - 2 * Rand, hoehe);
            using (GraphicsPath p = Rund(spur, hoehe / 2f))
            using (SolidBrush b = new SolidBrush(S.Spur))
                g.FillPath(b, p);

            float f = (max > min) ? (float)(wert - min) / (max - min) : 0f;
            if (f > 0.001f)
            {
                RectangleF voll = new RectangleF(spur.X, spur.Y, spur.Width * f, spur.Height);
                using (GraphicsPath p = Rund(voll, hoehe / 2f))
                using (SolidBrush b = new SolidBrush(C.AccentB))
                    g.FillPath(b, p);
            }

            float d = 15f * s;
            float kx = spur.X + spur.Width * f - d / 2f;
            RectangleF knopf = new RectangleF(kx, cy - d / 2f, d, d);
            if (hover || zieht || Focused)
                using (SolidBrush b = new SolidBrush(Color.FromArgb(60, 243, 166, 122)))
                    g.FillEllipse(b, RectangleF.Inflate(knopf, 5f * s, 5f * s));
            using (SolidBrush b = new SolidBrush(S.Knopf))
                g.FillEllipse(b, knopf);
        }
    }

    // -------------------------------------------------------- Segmentsteuerung
    class Segmente : Baustein
    {
        public string[] Beschriftungen = new string[0];
        int index;
        int hoverIndex = -1;
        public event EventHandler Geaendert;

        public Segmente(float scale) : base(scale) { }

        public int Index
        {
            get { return index; }
            set { if (index != value) { index = value; Invalidate(); } }
        }

        int AusX(int x)
        {
            if (Beschriftungen.Length == 0) return -1;
            float b = (float)Width / Beschriftungen.Length;
            int i = (int)(x / b);
            return Math.Max(0, Math.Min(Beschriftungen.Length - 1, i));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = AusX(e.X);
            if (i != hoverIndex) { hoverIndex = i; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { hoverIndex = -1; base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button != MouseButtons.Left) return;
            int i = AusX(e.X);
            if (i >= 0 && i != index) { index = i; Invalidate(); if (Geaendert != null) Geaendert(this, EventArgs.Empty); }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            int n = Beschriftungen.Length;
            if (n == 0) { base.OnKeyDown(e); return; }
            if (e.KeyCode == Keys.Left) { index = (index - 1 + n) % n; Invalidate(); if (Geaendert != null) Geaendert(this, EventArgs.Empty); e.Handled = true; return; }
            if (e.KeyCode == Keys.Right) { index = (index + 1) % n; Invalidate(); if (Geaendert != null) Geaendert(this, EventArgs.Empty); e.Handled = true; return; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Rund(r, 8f * s))
            using (SolidBrush b = new SolidBrush(S.Spur))
                g.FillPath(b, p);
            Fokusring(g, r, 8f * s);

            int n = Beschriftungen.Length;
            if (n == 0) return;
            float bw = r.Width / n;

            RectangleF akt = new RectangleF(r.X + index * bw + 2f * s, r.Y + 2f * s,
                                            bw - 4f * s, r.Height - 4f * s);
            using (GraphicsPath p = Rund(akt, 6f * s))
            using (SolidBrush b = new SolidBrush(C.AccentB))
                g.FillPath(b, p);

            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                for (int i = 0; i < n; i++)
                {
                    RectangleF cell = new RectangleF(r.X + i * bw, r.Y, bw, r.Height);
                    Color col = (i == index) ? Color.White
                              : (i == hoverIndex ? C.TextHi : C.TextMid);
                    using (SolidBrush b = new SolidBrush(col))
                        g.DrawString(Beschriftungen[i], Font, b, cell, sf);
                }
            }
        }
    }

    // ------------------------------------------------------------- Das Fenster
    class SettingsWindow : Form
    {
        readonly Settings cfg;
        readonly Action onChanged;
        Texts t;
        float s;

        Font fTitel, fZeile, fWert, fKopf, fKlein;
        ContextMenuStrip liste;
        Preset gewaehlt;
        bool dragging;
        Point dragOrigin;

        // Was in OnPaint gezeichnet wird
        class Karte { public RectangleF R; }
        class Bes { public string S; public PointF P; public Font F; public Color C; public bool Tracked; }
        class Linie { public float X1, X2, Y; }
        readonly List<Karte> karten = new List<Karte>();
        readonly List<Bes> texte = new List<Bes>();
        readonly List<Linie> linien = new List<Linie>();

        public SettingsWindow(Settings settings, Texts texts, int dpi, Action changed)
        {
            cfg = settings;
            t = texts;
            onChanged = changed;
            s = (dpi / 96f) * (settings.ScalePercent / 100f);
            if (s < 1f) s = 1f;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = S.Fenster;
            ShowInTaskbar = false;
            KeyPreview = true;
            DoubleBuffered = true;
            Text = texts.WinTitle;

            fTitel = new Font("Segoe UI Semibold", 15f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            fKopf = new Font("Segoe UI", 10f * s, FontStyle.Bold, GraphicsUnit.Pixel);
            fZeile = new Font("Segoe UI", 13f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            fWert = new Font("Segoe UI", 12.5f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            fKlein = new Font("Segoe UI", 11.5f * s, FontStyle.Regular, GraphicsUnit.Pixel);

            Bauen();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { Close(); e.Handled = true; return; }
            base.OnKeyDown(e);
        }

        // ------------------------------------------------------------ Aufbau
        const float BREITE = 480f;
        const float RAND = 22f;
        const float ZEILE = 48f;
        const float KARTENRAD = 10f;

        float y;          // laufende Hoehe
        float kartenY;    // Beginn der aktuellen Karte
        float innenX, innenB;

        void Bauen()
        {
            SuspendLayout();
            foreach (Control c in Controls) c.Dispose();
            Controls.Clear();
            karten.Clear(); texte.Clear(); linien.Clear();

            innenX = RAND * s;
            innenB = BREITE * s - 2 * RAND * s;
            y = 62f * s;

            // ------------------------------------------------ Voreinstellung
            KarteAuf();
            Chip cPreset = ZeileChip(t.MenuPreset,
                gewaehlt != null ? gewaehlt.Produkt : "—");
            cPreset.Aufklappen += delegate { PresetListe(cPreset); };
            if (gewaehlt != null)
            {
                y -= 6f * s;
                texte.Add(Txt(gewaehlt.Quelle, innenX + 16f * s, y,
                              fKlein, gewaehlt.Kontobezogen ? C.AccentA : C.TextDim));
                y += 22f * s;
            }
            KarteZu();

            // -------------------------------------------------------- Zyklus
            Kopf(t.MenuCycle);
            KarteAuf();
            Segmente seg = new Segmente(s);
            seg.Beschriftungen = new string[] {
                t.CycleDaily, t.CycleWeekly, t.CycleMonthly, t.CycleInterval };
            seg.Index = cfg.Cycle;
            seg.Font = fWert;
            seg.SetBounds(R(innenX + 12f * s), R(y + 10f * s), R(innenB - 24f * s), R(34f * s));
            seg.Geaendert += delegate
            {
                cfg.Cycle = seg.Index;
                if (cfg.Cycle == Cyc.Interval && cfg.IntervalAnchor == 0)
                    cfg.IntervalAnchor = DateTime.Now.Ticks;
                Geaendert(); Bauen();
            };
            Controls.Add(seg);
            y += 54f * s;

            if (cfg.Cycle == Cyc.Weekly)
            {
                Trenner();
                Chip c = ZeileChip(t.MenuResetDay, t.DayLong[cfg.ResetDay]);
                c.Aufklappen += delegate
                {
                    Auswahl(c, t.DayLong, cfg.ResetDay, delegate(int i)
                    { cfg.ResetDay = i; Geaendert(); Bauen(); });
                };
            }
            else if (cfg.Cycle == Cyc.Monthly)
            {
                Trenner();
                string[] tage = new string[31];
                for (int i = 0; i < 31; i++) tage[i] = (i + 1).ToString(CultureInfo.InvariantCulture);
                Chip c = ZeileChip(t.MenuDayOfMonth, tage[cfg.ResetDayOfMonth - 1]);
                c.Aufklappen += delegate
                {
                    Auswahl(c, tage, cfg.ResetDayOfMonth - 1, delegate(int i)
                    { cfg.ResetDayOfMonth = i + 1; Geaendert(); Bauen(); });
                };
            }

            if (cfg.Cycle != Cyc.Interval)
            {
                Trenner();
                UhrzeitZeile();
            }
            else
            {
                Trenner();
                string[] dauern = DauerNamen();
                int[] werte = DauerWerte();
                int akt = Array.IndexOf(werte, cfg.IntervalHours);
                if (akt < 0) akt = 0;
                Chip c = ZeileChip(t.LblDuration, dauern[akt]);
                c.Aufklappen += delegate
                {
                    Auswahl(c, dauern, akt, delegate(int i)
                    { cfg.IntervalHours = werte[i]; Geaendert(); Bauen(); });
                };

                Trenner();
                IntervallZeile();
            }
            KarteZu();

            // -------------------------------------------------------- Puffer
            Kopf(t.Buffer);
            KarteAuf();
            // Keine Zeilenbeschriftung: die Abschnittsueberschrift sagt bereits
            // "Puffer", ein zweites Mal daneben waere Wiederholung.
            float zy = y;
            texte.Add(TxtRechts(t.Percent(cfg.Reserve, "0"), innenX + innenB - 16f * s,
                                zy + 10f * s, fZeile, C.AccentA));
            y += 34f * s;

            Regler reg = new Regler(s, 0, 60);
            reg.Wert = cfg.Reserve;
            reg.SetBounds(R(innenX + 12f * s), R(y - 4f * s), R(innenB - 24f * s), R(28f * s));
            reg.Geaendert += delegate
            {
                if (reg.Wert == cfg.Reserve) return;
                cfg.Reserve = reg.Wert;
                Geaendert();
                // nur die beiden Zahlen auffrischen, nicht das ganze Fenster
                texte[texte.Count - 1].S = t.Percent(cfg.Reserve, "0");
                Invalidate();
            };
            Controls.Add(reg);
            y += 34f * s;
            KarteZu();

            // ------------------------------------------------------- Anzeige
            Kopf(t.SecDisplay);
            KarteAuf();

            string[] spr = new string[5];
            spr[0] = t.MenuAuto;
            for (int i = 1; i < 5; i++) spr[i] = Lang.Names[i - 1];
            string[] codes = new string[] { "auto", "de", "en", "ru", "es" };
            int sprIdx = Math.Max(0, Array.IndexOf(codes, cfg.Language));
            Chip cs = ZeileChip(t.MenuLanguage, spr[sprIdx]);
            cs.Aufklappen += delegate
            {
                Auswahl(cs, spr, sprIdx, delegate(int i)
                {
                    cfg.Language = codes[i]; Geaendert(); TexteNeu(); Bauen();
                });
            };

            Trenner();
            int[] gr = new int[] { 85, 100, 115, 130, 150 };
            string[] grN = new string[gr.Length];
            for (int i = 0; i < gr.Length; i++) grN[i] = t.Percent(gr[i], "0");
            int grIdx = Math.Max(0, Array.IndexOf(gr, cfg.ScalePercent));
            Chip cg = ZeileChip(t.MenuSize, grN[grIdx]);
            cg.Aufklappen += delegate
            {
                Auswahl(cg, grN, grIdx, delegate(int i)
                { cfg.ScalePercent = gr[i]; Geaendert(); Bauen(); });
            };

            Trenner();
            Schalter s1 = ZeileSchalter(t.MenuTopMost, cfg.TopMost);
            s1.Umgeschaltet += delegate { cfg.TopMost = s1.An; Geaendert(); };

            Trenner();
            Schalter s2 = ZeileSchalter(t.MenuAutostart, Widget.AutostartEnabled());
            s2.Umgeschaltet += delegate { Widget.SetAutostart(s2.An); };

            KarteZu();

            ClientSize = new Size(R(BREITE * s), R(y + 6f * s));
            ResumeLayout();
            Invalidate();
        }


        string[] DauerNamen()
        {
            int[] w = DauerWerte();
            string[] n = new string[w.Length];
            for (int i = 0; i < w.Length; i++)
                n[i] = (w[i] % 24 == 0 && w[i] >= 24)
                     ? (w[i] / 24) + " " + t.UnitDay
                     : w[i] + " " + t.UnitHour;
            return n;
        }

        static int[] DauerWerte()
        {
            return new int[] { 1, 2, 3, 4, 5, 6, 8, 12, 24, 168, 720 };
        }

        // Uhrzeit: zwei Aufklapplisten nebeneinander, Stunde und Minute
        void UhrzeitZeile()
        {
            float zy = y;
            texte.Add(Txt(t.SecTime, innenX + 16f * s, zy + 15f * s, fZeile, C.TextHi));

            float bw = 74f * s;
            float rechts = innenX + innenB - 16f * s;

            string[] stunden = new string[24];
            for (int i = 0; i < 24; i++) stunden[i] = i.ToString("00", CultureInfo.InvariantCulture);
            string[] minuten = new string[12];
            for (int i = 0; i < 12; i++) minuten[i] = (i * 5).ToString("00", CultureInfo.InvariantCulture);
            int mIdx = cfg.ResetMinute / 5;
            if (mIdx < 0 || mIdx > 11) mIdx = 0;

            Chip cm = new Chip(s);
            cm.Font = fWert;
            cm.Wert = minuten[mIdx];
            cm.SetBounds(R(rechts - bw), R(zy + 9f * s), R(bw), R(30f * s));
            cm.Aufklappen += delegate
            {
                Auswahl(cm, minuten, mIdx, delegate(int i)
                { cfg.ResetMinute = i * 5; Geaendert(); Bauen(); });
            };
            Controls.Add(cm);

            texte.Add(TxtMitte(":", rechts - bw - 9f * s, zy + 15f * s, fZeile, C.TextDim));

            Chip ch = new Chip(s);
            ch.Font = fWert;
            ch.Wert = stunden[cfg.ResetHour];
            ch.SetBounds(R(rechts - bw - 18f * s - bw), R(zy + 9f * s), R(bw), R(30f * s));
            ch.Aufklappen += delegate
            {
                Auswahl(ch, stunden, cfg.ResetHour, delegate(int i)
                { cfg.ResetHour = i; Geaendert(); Bauen(); });
            };
            Controls.Add(ch);

            y += ZEILE * s;
        }

        void IntervallZeile()
        {
            TimeSpan run = TimeSpan.Zero;
            if (cfg.IntervalAnchor > 0)
            {
                DateTime a = new DateTime(cfg.IntervalAnchor, DateTimeKind.Local);
                double n = Math.Max(1, cfg.IntervalHours);
                double k = Math.Floor((DateTime.Now - a).TotalHours / n);
                run = DateTime.Now - a.AddHours(k * n);
            }

            // Laufzeit als reine Anzeige, kein Bedienelement
            float zy = y;
            texte.Add(Txt(t.LblRunningSince, innenX + 16f * s, zy + 15f * s, fZeile, C.TextHi));
            texte.Add(TxtRechts(Dauer(run), innenX + innenB - 16f * s, zy + 15f * s, fZeile, C.TextMid));
            y += ZEILE * s;

            // Der Befehl bekommt eine eigene Zeile, sonst draengt er sich in die Anzeige
            Trenner();
            zy = y;
            Chip c = new Chip(s);
            c.Font = fWert;
            c.Wert = t.MenuIntervalNow;
            c.Pfeil = false;                       // Befehl, keine Auswahl
            float bw = ChipBreite(t.MenuIntervalNow) + 10f * s;
            c.SetBounds(R(innenX + innenB - 16f * s - bw), R(zy + 9f * s), R(bw), R(30f * s));
            c.Aufklappen += delegate
            {
                cfg.IntervalAnchor = DateTime.Now.Ticks;
                Geaendert(); Bauen();
            };
            Controls.Add(c);
            y += ZEILE * s;
        }

        // ------------------------------------------------------ Bausteine
        static int R(float v) { return (int)Math.Round(v); }

        void KarteAuf() { kartenY = y - 10f * s; }

        void KarteZu()
        {
            Karte k = new Karte();
            k.R = new RectangleF(innenX, kartenY, innenB, (y + 10f * s) - kartenY);
            karten.Insert(0, k);              // Karten zuerst zeichnen
            y = k.R.Bottom + 18f * s;
        }

        void Kopf(string txt)
        {
            Bes tx = Txt(txt.ToUpper(t.Culture), innenX + 4f * s, y, fKopf, C.TextDim);
            tx.Tracked = true;
            texte.Add(tx);
            y += 22f * s;
        }

        void Trenner()
        {
            Linie l = new Linie();
            l.X1 = innenX + 16f * s; l.X2 = innenX + innenB - 16f * s; l.Y = y;
            linien.Add(l);
        }

        // Breite aus dem Text: ein Feld, das zur Haelfte leer ist, wirkt kaputt.
        float ChipBreite(string wert)
        {
            int tw = TextRenderer.MeasureText(wert, fWert).Width;
            float w = tw + 38f * s;
            if (w < 84f * s) w = 84f * s;
            float max = innenB - 170f * s;
            if (w > max) w = max;
            return w;
        }

        Chip ZeileChip(string beschriftung, string wert)
        {
            float zy = y;
            texte.Add(Txt(beschriftung, innenX + 16f * s, zy + 15f * s, fZeile, C.TextHi));
            Chip c = new Chip(s);
            c.Font = fWert;
            c.Wert = wert;
            float bw = ChipBreite(wert);
            c.SetBounds(R(innenX + innenB - 16f * s - bw), R(zy + 9f * s), R(bw), R(30f * s));
            Controls.Add(c);
            y += ZEILE * s;
            return c;
        }

        Schalter ZeileSchalter(string beschriftung, bool an)
        {
            float zy = y;
            texte.Add(Txt(beschriftung, innenX + 16f * s, zy + 15f * s, fZeile, C.TextHi));
            Schalter sw = new Schalter(s);
            sw.An = an;
            sw.SetBounds(R(innenX + innenB - 16f * s - 44f * s), R(zy + 13f * s), R(44f * s), R(24f * s));
            Controls.Add(sw);
            y += ZEILE * s;
            return sw;
        }

        Bes Txt(string sTxt, float x, float yy, Font f, Color col)
        {
            Bes tx = new Bes();
            tx.S = sTxt; tx.P = new PointF(x, yy); tx.F = f; tx.C = col;
            return tx;
        }

        Bes TxtRechts(string sTxt, float xRechts, float yy, Font f, Color col)
        {
            Bes tx = Txt(sTxt, xRechts, yy, f, col);
            tx.P = new PointF(-xRechts, yy);        // negatives X = rechtsbuendig
            return tx;
        }

        Bes TxtMitte(string sTxt, float xMitte, float yy, Font f, Color col)
        {
            Bes tx = Txt(sTxt, xMitte, yy, f, col);
            tx.P = new PointF(xMitte, -yy);         // negatives Y = zentriert
            return tx;
        }

        string Dauer(TimeSpan v)
        {
            if (v.TotalSeconds < 0) v = TimeSpan.Zero;
            int d = (int)v.TotalDays;
            if (d > 0) return d + " " + t.UnitDay + " " + v.Hours + " " + t.UnitHour;
            if (v.Hours > 0) return v.Hours + " " + t.UnitHour + " " + v.Minutes + " " + t.UnitMin;
            return v.Minutes + " " + t.UnitMin;
        }

        // ------------------------------------------------------- Aufklapplisten
        void ListeAuf(Control unter)
        {
            if (liste != null) liste.Dispose();
            liste = new ContextMenuStrip();
            liste.Renderer = new DarkRenderer();
            liste.BackColor = Color.FromArgb(28, 31, 38);
            liste.ForeColor = C.TextHi;
            liste.ShowImageMargin = false;
            liste.ShowCheckMargin = true;
            liste.Font = fWert;
            liste.MaximumSize = new Size(0, R(360f * s));
        }

        void Auswahl(Control unter, string[] eintraege, int aktiv, Action<int> gewaehltHandler)
        {
            ListeAuf(unter);
            for (int i = 0; i < eintraege.Length; i++)
            {
                int idx = i;
                ToolStripMenuItem it = new ToolStripMenuItem(eintraege[i]);
                it.Checked = (i == aktiv);
                it.Click += delegate { gewaehltHandler(idx); };
                liste.Items.Add(it);
            }
            Zeigen(unter);
        }

        void PresetListe(Control unter)
        {
            ListeAuf(unter);
            List<Preset> alle = Presets.All();
            foreach (Preset p in alle)
            {
                Preset pp = p;
                ToolStripMenuItem it = new ToolStripMenuItem(pp.Label(t));
                it.Checked = (gewaehlt == pp);
                it.Click += delegate
                {
                    pp.ApplyTo(cfg);
                    gewaehlt = pp;
                    Geaendert(); Bauen();
                };
                liste.Items.Add(it);
            }
            Zeigen(unter);
        }

        void Zeigen(Control unter)
        {
            Point p = unter.PointToScreen(new Point(0, unter.Height + (int)(4 * s)));
            liste.Show(p);
        }

        // ------------------------------------------------------------- Ablauf
        void TexteNeu()
        {
            cfg.Clamp();
            bool auto = (cfg.Language == "auto");
            string code = auto ? Lang.Detect() : cfg.Language;
            t = Lang.For(code);
            t.Culture = Lang.CultureFor(code, auto);
            Text = t.WinTitle;
        }

        void Geaendert()
        {
            cfg.Clamp();
            cfg.Save();
            if (onChanged != null) onChanged();
        }

        // ----------------------------------------------------------- Zeichnen
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            // Titelzeile
            using (SolidBrush b = new SolidBrush(C.TextHi))
                g.DrawString(t.WinTitle, fTitel, b, RAND * s, 22f * s);
            float cx = ClientSize.Width - RAND * s - 4f * s, cy = 32f * s, d = 5f * s;
            using (Pen p = new Pen(C.TextDim, Math.Max(1.4f, 1.5f * s)))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                g.DrawLine(p, cx - d, cy - d, cx + d, cy + d);
                g.DrawLine(p, cx + d, cy - d, cx - d, cy + d);
            }

            // Karten
            foreach (Karte k in karten)
            {
                using (GraphicsPath p = Baustein.Rund(k.R, KARTENRAD * s))
                {
                    using (SolidBrush b = new SolidBrush(S.Karte)) g.FillPath(b, p);
                    using (Pen pen = new Pen(S.KarteRand, 1f)) g.DrawPath(pen, p);
                }
            }

            // Trennlinien innerhalb der Karten
            using (Pen pen = new Pen(S.Trenner, 1f))
                foreach (Linie l in linien) g.DrawLine(pen, l.X1, l.Y, l.X2, l.Y);

            // Texte
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                foreach (Bes tx in texte)
                {
                    using (SolidBrush b = new SolidBrush(tx.C))
                    {
                        if (tx.Tracked)
                        {
                            Tracked(g, tx.S, tx.F, b, tx.P.X, tx.P.Y, 1.2f * s);
                        }
                        else if (tx.P.X < 0)
                        {
                            SizeF sz = g.MeasureString(tx.S, tx.F, PointF.Empty, sf);
                            g.DrawString(tx.S, tx.F, b, -tx.P.X - sz.Width, tx.P.Y, sf);
                        }
                        else if (tx.P.Y < 0)
                        {
                            SizeF sz = g.MeasureString(tx.S, tx.F, PointF.Empty, sf);
                            g.DrawString(tx.S, tx.F, b, tx.P.X - sz.Width / 2f, -tx.P.Y, sf);
                        }
                        else g.DrawString(tx.S, tx.F, b, tx.P.X, tx.P.Y, sf);
                    }
                }
            }

            using (Pen p = new Pen(Color.FromArgb(58, 64, 76), 1f))
                g.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        static void Tracked(Graphics g, string txt, Font f, Brush b, float x, float yy, float track)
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
                        float dd = g.MeasureString("· ·", f, PointF.Empty, sf).Width
                                 - g.MeasureString("··", f, PointF.Empty, sf).Width;
                        sp = dd > 0.5f ? dd : f.Size * 0.28f;
                    }
                    cx += sp + track;
                    continue;
                }
                string sc = ch.ToString();
                g.DrawString(sc, f, b, cx, yy, sf);
                cx += g.MeasureString(sc, f, PointF.Empty, sf).Width + track;
            }
        }

        // Fenster an der Titelzeile ziehen, Kreuz schliesst
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (e.Y > 52f * s) return;
            if (e.X > ClientSize.Width - 40f * s) { Close(); return; }
            dragging = true;
            dragOrigin = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging && (Control.MouseButtons & MouseButtons.Left) == 0) dragging = false;
            if (dragging) Location = new Point(Left + e.X - dragOrigin.X, Top + e.Y - dragOrigin.Y);
        }

        protected override void OnMouseUp(MouseEventArgs e) { dragging = false; base.OnMouseUp(e); }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (liste != null) { liste.Dispose(); liste = null; }
                if (fTitel != null) fTitel.Dispose();
                if (fKopf != null) fKopf.Dispose();
                if (fZeile != null) fZeile.Dispose();
                if (fWert != null) fWert.Dispose();
                if (fKlein != null) fKlein.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
