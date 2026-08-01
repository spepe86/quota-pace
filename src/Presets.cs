// -----------------------------------------------------------------------------
//  Voreinstellungen fuer verbreitete KI-Abos.
//
//  Stand der Recherche: 1. August 2026, ausschliesslich offizielle Quellen.
//  Die vollstaendige Tabelle mit Belegen steht in der Dokumentation.
//
//  WICHTIG - der Grund fuer den Aufbau dieser Datei:
//  Bei fast allen Anbietern haengt der Reset-Zeitpunkt am einzelnen KONTO.
//  Wochentag und Uhrzeit sind bei jedem Nutzer anders und lassen sich auch
//  nicht aus dem Abo-Beginn berechnen. Ein Preset, das eine feste Uhrzeit
//  vorgaukelt, waere deshalb schlechter als gar keines: es saehe richtig aus
//  und waere bei den meisten Leuten falsch.
//
//  Darum setzen die Presets nur die ZYKLUSFORM und, wo belegt, die Uhrzeit.
//  Wo der Zeitpunkt kontogebunden ist, steht das ausdruecklich dran, samt
//  Angabe, wo der Nutzer seinen eigenen Wert ablesen kann.
//
//  Genau zwei Eintraege gelten wirklich fuer alle gleich:
//    - GitHub Copilot: 1. des Monats, 00:00 UTC
//    - Gemini API:     Mitternacht Pacific Time
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;

namespace AboVerbrauchTimer
{
    class Preset
    {
        public string Produkt;        // Produktname, bewusst nicht uebersetzt
        public string Quelle;         // wo der eigene Reset abzulesen ist
        public int Cycle;
        public int IntervalHours;
        public int WeekDay = -1;      // -1 = nicht gesetzt
        public int DayOfMonth = -1;
        public int Hour = -1;
        public int Minute = 0;
        public bool Kontobezogen;     // Zeitpunkt haengt am Konto des Nutzers

        // Beschriftung in der Liste: Produkt und Zyklusform, sprachabhaengig
        public string Label(Texts t)
        {
            string art;
            if (Cycle == Cyc.Interval)
            {
                if (IntervalHours % 24 == 0 && IntervalHours >= 24)
                    art = (IntervalHours / 24) + " " + t.UnitDay;
                else
                    art = IntervalHours + " " + t.UnitHour;
            }
            else art = t.CycleName(Cycle);
            return Produkt + "  ·  " + art;
        }

        public void ApplyTo(Settings cfg)
        {
            cfg.Cycle = Cycle;
            if (Cycle == Cyc.Interval)
            {
                cfg.IntervalHours = IntervalHours;
                cfg.IntervalAnchor = DateTime.Now.Ticks;   // Fenster beginnt jetzt
            }
            if (WeekDay >= 0) cfg.ResetDay = WeekDay;
            if (DayOfMonth >= 0) cfg.ResetDayOfMonth = DayOfMonth;
            if (Hour >= 0) { cfg.ResetHour = Hour; cfg.ResetMinute = Minute; }
            cfg.Clamp();
        }
    }

    static class Presets
    {
        static Preset P(string produkt, string quelle, int cycle, int ivl, bool konto)
        {
            Preset p = new Preset();
            p.Produkt = produkt; p.Quelle = quelle;
            p.Cycle = cycle; p.IntervalHours = ivl; p.Kontobezogen = konto;
            return p;
        }

        public static List<Preset> All()
        {
            List<Preset> l = new List<Preset>();

            // --- Anthropic ---------------------------------------------------
            l.Add(P("Claude Pro / Max", "claude.ai → Usage  ·  /usage", Cyc.Interval, 5, true));
            l.Add(P("Claude Pro / Max", "claude.ai → Usage  ·  /usage", Cyc.Weekly, 0, true));
            l.Add(P("Claude Free", "Hinweis beim Erreichen des Limits", Cyc.Interval, 5, true));

            // --- OpenAI ------------------------------------------------------
            l.Add(P("ChatGPT Plus / Go", "chatgpt.com", Cyc.Interval, 3, true));
            l.Add(P("ChatGPT Free", "chatgpt.com", Cyc.Interval, 5, true));
            l.Add(P("Codex", "chatgpt.com/codex  ·  /status", Cyc.Interval, 5, true));
            l.Add(P("Codex", "chatgpt.com/codex  ·  /status", Cyc.Interval, 168, true));
            l.Add(P("ChatGPT Deep Research", "Zaehler im Werkzeug", Cyc.Interval, 720, true));

            // --- Google ------------------------------------------------------
            l.Add(P("Gemini App", "gemini.google.com → Limits", Cyc.Interval, 5, true));
            l.Add(P("Google Antigravity", "antigravity.google", Cyc.Interval, 5, true));

            // Fest fuer alle: Mitternacht Pacific. In Mitteleuropa 09:00, in den
            // Wochen unterschiedlicher Zeitumstellung 08:00.
            Preset gapi = P("Gemini API", "00:00 Pacific Time", Cyc.Daily, 0, false);
            gapi.Hour = 9; gapi.Minute = 0;
            l.Add(gapi);

            // --- Weitere -----------------------------------------------------
            // Fest fuer alle: 1. des Monats, 00:00 UTC, ausdruecklich unabhaengig
            // vom eigenen Abrechnungsdatum. In Mitteleuropa 02:00 bzw. 01:00.
            Preset cop = P("GitHub Copilot", "1. des Monats  ·  00:00 UTC", Cyc.Monthly, 0, false);
            cop.DayOfMonth = 1; cop.Hour = 2; cop.Minute = 0;
            l.Add(cop);

            l.Add(P("Cursor", "cursor.com → Spending", Cyc.Monthly, 0, true));
            l.Add(P("Perplexity", "perplexity.ai → Credits", Cyc.Monthly, 0, true));

            return l;
        }
    }
}
