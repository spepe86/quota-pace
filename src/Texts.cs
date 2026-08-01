// -----------------------------------------------------------------------------
//  Sprachtabellen.
//
//  Vier Sprachen, fest im Programm. Kein Ressourcensystem, keine Zusatzdateien -
//  das haelt die EXE bei einer einzigen Datei ohne Abhaengigkeiten.
//
//  Die Uebersetzungen sind muttersprachlich gegengelesen und halten ein
//  Zeichenbudget ein, das sich aus dem Pixelraster der Oberflaeche ergibt.
//  Wer hier etwas aendert, prueft bitte mit  AboVerbrauchTimer.exe --png <datei>
//  nach, ob der Text noch in die Karte passt.
// -----------------------------------------------------------------------------
using System;
using System.Globalization;

namespace AboVerbrauchTimer
{
    class Texts
    {
        public string Code;
        public CultureInfo Culture;

        // Im Englischen steht KEIN Leerzeichen vor dem Prozentzeichen, in den
        // anderen drei Sprachen schon. Betrifft die grosse Zahl und die Fusszeile.
        public bool SpaceBeforePercent = true;

        // Kopfzeile, je nach Zyklus
        public string HeaderDaily, HeaderWeekly, HeaderMonthly, HeaderInterval;

        // Karte
        public string Sub, Since, Left, Buffer, PerDay, PerHour;

        // Zeiteinheiten in "2 T 4 Std"
        public string UnitDay, UnitHour, UnitMin, UnitSec;

        public string[] DayShort = new string[7];   // beginnt bei Sonntag
        public string[] DayLong = new string[7];

        // Kontextmenue
        public string MenuPreset, MenuCycle, MenuResetDay, MenuDayOfMonth;
        public string MenuResetHour, MenuResetMinute, MenuIntervalHours, MenuIntervalNow;
        public string MenuLanguage, MenuSize, MenuTopMost, MenuAutostart;
        public string MenuResetPos, MenuQuit, MenuAuto, MenuSettings;
        public string CycleDaily, CycleWeekly, CycleMonthly, CycleInterval;

        // Einstellungsfenster
        public string WinTitle, SecTime, SecDisplay;
        public string LblHour, LblMinute, LblDuration, LblRunningSince, BtnClose;

        public string Header(int cycle)
        {
            switch (cycle)
            {
                case Cyc.Daily: return HeaderDaily;
                case Cyc.Monthly: return HeaderMonthly;
                case Cyc.Interval: return HeaderInterval;
                default: return HeaderWeekly;
            }
        }

        public string CycleName(int cycle)
        {
            switch (cycle)
            {
                case Cyc.Daily: return CycleDaily;
                case Cyc.Monthly: return CycleMonthly;
                case Cyc.Interval: return CycleInterval;
                default: return CycleWeekly;
            }
        }

        // Zahl und Prozentzeichen sprachrichtig zusammensetzen
        public string Percent(double value, string decimals)
        {
            return value.ToString(decimals, Culture) + (SpaceBeforePercent ? " %" : "%");
        }

        // Zahl und ein bereits mit "%" beginnender Text, z.B. "12,9 % pro Tag"
        public string Rate(double value, string tail)
        {
            return value.ToString("0.0", Culture) + (SpaceBeforePercent ? " " : "") + tail;
        }
    }

    // Zyklusarten. Bewusst Konstanten statt enum, damit die Werte unveraendert
    // in der INI-Datei stehen koennen.
    static class Cyc
    {
        public const int Daily = 0;
        public const int Weekly = 1;
        public const int Monthly = 2;
        public const int Interval = 3;
    }

    static class Lang
    {
        public static readonly string[] Codes = new string[] { "de", "en", "ru", "es" };

        // Anzeigenamen im Sprachmenue, jeweils in der Sprache selbst
        public static readonly string[] Names = new string[] { "Deutsch", "English", "Русский", "Español" };

        public static Texts For(string code)
        {
            switch (code)
            {
                case "en": return En();
                case "ru": return Ru();
                case "es": return Es();
                default: return De();
            }
        }

        // Sprache der Windows-Oberflaeche, sofern wir sie sprechen
        public static string Detect()
        {
            try
            {
                string two = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
                foreach (string c in Codes) if (c == two) return c;
            }
            catch { }
            return "en";
        }

        // Bei "Automatisch" die Kultur des Systems benutzen, solange sie zur
        // erkannten Sprache passt - ein Nutzer in Oesterreich soll seine
        // gewohnten Zahlenformate behalten.
        public static CultureInfo CultureFor(string code, bool auto)
        {
            if (auto)
            {
                try
                {
                    CultureInfo cur = CultureInfo.CurrentCulture;
                    if (cur.TwoLetterISOLanguageName.ToLowerInvariant() == code) return cur;
                }
                catch { }
            }
            try
            {
                switch (code)
                {
                    case "en": return CultureInfo.GetCultureInfo("en-US");
                    case "ru": return CultureInfo.GetCultureInfo("ru-RU");
                    case "es": return CultureInfo.GetCultureInfo("es-ES");
                    default: return CultureInfo.GetCultureInfo("de-DE");
                }
            }
            catch { return CultureInfo.InvariantCulture; }
        }

        // ------------------------------------------------------------- Deutsch
        static Texts De()
        {
            Texts t = new Texts();
            t.Code = "de";
            t.SpaceBeforePercent = true;
            t.HeaderDaily = "TAGESBUDGET";
            t.HeaderWeekly = "WOCHENBUDGET";
            t.HeaderMonthly = "MONATSBUDGET";
            t.HeaderInterval = "KONTINGENT";
            t.Sub = "darfst du jetzt verbraucht haben";
            t.Since = "seit Reset";
            t.Left = "noch";
            t.Buffer = "PUFFER";
            t.PerDay = "% pro Tag";
            t.PerHour = "% pro Stunde";
            t.UnitDay = "T"; t.UnitHour = "Std"; t.UnitMin = "Min"; t.UnitSec = "Sek";
            t.DayShort = new string[] { "SO", "MO", "DI", "MI", "DO", "FR", "SA" };
            t.DayLong = new string[] { "Sonntag", "Montag", "Dienstag", "Mittwoch",
                                       "Donnerstag", "Freitag", "Samstag" };
            t.MenuPreset = "Voreinstellung";
            t.MenuCycle = "Zyklus";
            t.CycleDaily = "Täglich";
            t.CycleWeekly = "Wöchentlich";
            t.CycleMonthly = "Monatlich";
            t.CycleInterval = "Intervall";
            t.MenuResetDay = "Reset-Tag";
            t.MenuDayOfMonth = "Tag im Monat";
            t.MenuResetHour = "Reset-Stunde";
            t.MenuResetMinute = "Reset-Minute";
            // Nicht "Fensterlaenge": im Kontextmenue eines Widgets liest sich
            // "Fenster" als das Programmfenster, nicht als Zeitfenster.
            t.MenuIntervalHours = "Intervalldauer";
            t.MenuIntervalNow = "Neues Intervall starten";
            t.MenuLanguage = "Sprache";
            t.MenuSize = "Größe";
            t.MenuTopMost = "Immer im Vordergrund";
            t.MenuAutostart = "Bei Windows-Start ausführen";
            t.MenuResetPos = "Position zurücksetzen";
            t.MenuQuit = "Beenden";
            t.MenuAuto = "Automatisch";
            t.MenuSettings = "Einstellungen …";
            t.WinTitle = "Einstellungen";
            t.SecTime = "Reset-Zeitpunkt";
            t.SecDisplay = "Anzeige";
            t.LblHour = "Stunde";
            t.LblMinute = "Minute";
            t.LblDuration = "Dauer";
            t.LblRunningSince = "läuft seit";
            t.BtnClose = "Schließen";
            return t;
        }

        // ------------------------------------------------------------- English
        static Texts En()
        {
            Texts t = new Texts();
            t.Code = "en";
            t.SpaceBeforePercent = false;
            t.HeaderDaily = "DAILY BUDGET";
            t.HeaderWeekly = "WEEKLY BUDGET";
            t.HeaderMonthly = "MONTHLY BUDGET";
            t.HeaderInterval = "QUOTA";
            t.Sub = "what you can have used by now";
            t.Since = "since reset";
            t.Left = "time left";
            t.Buffer = "BUFFER";
            t.PerDay = "% per day";
            t.PerHour = "% per hour";
            t.UnitDay = "d"; t.UnitHour = "h"; t.UnitMin = "min"; t.UnitSec = "s";
            t.DayShort = new string[] { "SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT" };
            t.DayLong = new string[] { "Sunday", "Monday", "Tuesday", "Wednesday",
                                       "Thursday", "Friday", "Saturday" };
            t.MenuPreset = "Preset";
            t.MenuCycle = "Cycle";
            t.CycleDaily = "Daily";
            t.CycleWeekly = "Weekly";
            t.CycleMonthly = "Monthly";
            t.CycleInterval = "Rolling window";
            t.MenuResetDay = "Reset day";
            t.MenuDayOfMonth = "Day of month";
            t.MenuResetHour = "Reset hour";
            t.MenuResetMinute = "Reset minute";
            t.MenuIntervalHours = "Window length";
            t.MenuIntervalNow = "Start window now";
            t.MenuLanguage = "Language";
            t.MenuSize = "Size";
            t.MenuTopMost = "Always on top";
            t.MenuAutostart = "Run at startup";
            t.MenuResetPos = "Restore position";
            t.MenuQuit = "Exit";
            t.MenuAuto = "System default";
            t.MenuSettings = "Settings...";
            t.WinTitle = "Settings";
            t.SecTime = "Reset time";
            t.SecDisplay = "Display";
            t.LblHour = "Hour";
            t.LblMinute = "Minute";
            t.LblDuration = "Length";
            t.LblRunningSince = "Running for";
            t.BtnClose = "Close";
            return t;
        }

        // ------------------------------------------------------------- Русский
        static Texts Ru()
        {
            Texts t = new Texts();
            t.Code = "ru";
            t.SpaceBeforePercent = true;
            t.HeaderDaily = "БЮДЖЕТ ДНЯ";
            t.HeaderWeekly = "БЮДЖЕТ НЕДЕЛИ";
            t.HeaderMonthly = "БЮДЖЕТ МЕСЯЦА";
            t.HeaderInterval = "БЮДЖЕТ ПЕРИОДА";
            t.Sub = "столько можно потратить к этому моменту";
            t.Since = "прошло";
            t.Left = "осталось";
            t.Buffer = "РЕЗЕРВ";
            t.PerDay = "% в день";
            t.PerHour = "% в час";
            t.UnitDay = "дн"; t.UnitHour = "ч"; t.UnitMin = "мин"; t.UnitSec = "сек";
            t.DayShort = new string[] { "ВС", "ПН", "ВТ", "СР", "ЧТ", "ПТ", "СБ" };
            t.DayLong = new string[] { "Воскресенье", "Понедельник", "Вторник", "Среда",
                                       "Четверг", "Пятница", "Суббота" };
            t.MenuPreset = "Предустановка";
            t.MenuCycle = "Цикл";
            t.CycleDaily = "Ежедневно";
            t.CycleWeekly = "Еженедельно";
            t.CycleMonthly = "Ежемесячно";
            t.CycleInterval = "Интервал";
            t.MenuResetDay = "День сброса";
            t.MenuDayOfMonth = "Число месяца";
            t.MenuResetHour = "Час сброса";
            t.MenuResetMinute = "Минута сброса";
            t.MenuIntervalHours = "Длительность интервала";
            t.MenuIntervalNow = "Начать новый интервал";
            t.MenuLanguage = "Язык";
            t.MenuSize = "Размер";
            t.MenuTopMost = "Поверх всех окон";
            t.MenuAutostart = "Запускать при старте Windows";
            t.MenuResetPos = "Сбросить положение окна";
            t.MenuQuit = "Выход";
            t.MenuAuto = "Как в системе";
            t.MenuSettings = "Настройки...";
            t.WinTitle = "Настройки";
            t.SecTime = "Время сброса";
            t.SecDisplay = "Отображение";
            t.LblHour = "Час";
            t.LblMinute = "Минута";
            t.LblDuration = "Длительность";
            t.LblRunningSince = "Идёт";
            t.BtnClose = "Закрыть";
            return t;
        }

        // ------------------------------------------------------------- Español
        static Texts Es()
        {
            Texts t = new Texts();
            t.Code = "es";
            t.SpaceBeforePercent = true;
            t.HeaderDaily = "CUOTA DIARIA";
            t.HeaderWeekly = "CUOTA SEMANAL";
            t.HeaderMonthly = "CUOTA MENSUAL";
            t.HeaderInterval = "CUOTA";
            t.Sub = "es tu consumo permitido hasta ahora";
            t.Since = "transcurrido";
            t.Left = "restante";
            t.Buffer = "RESERVA";
            t.PerDay = "% al día";
            t.PerHour = "% por hora";
            t.UnitDay = "d"; t.UnitHour = "h"; t.UnitMin = "min"; t.UnitSec = "s";
            t.DayShort = new string[] { "DO", "LU", "MA", "MI", "JU", "VI", "SA" };
            t.DayLong = new string[] { "Domingo", "Lunes", "Martes", "Miércoles",
                                       "Jueves", "Viernes", "Sábado" };
            t.MenuPreset = "Preajuste";
            t.MenuCycle = "Ciclo";
            t.CycleDaily = "Diario";
            t.CycleWeekly = "Semanal";
            t.CycleMonthly = "Mensual";
            t.CycleInterval = "Intervalo";
            t.MenuResetDay = "Día de reinicio";
            t.MenuDayOfMonth = "Día del mes";
            t.MenuResetHour = "Hora de reinicio";
            t.MenuResetMinute = "Minuto de reinicio";
            t.MenuIntervalHours = "Duración del intervalo";
            t.MenuIntervalNow = "Iniciar intervalo ahora";
            t.MenuLanguage = "Idioma";
            t.MenuSize = "Tamaño";
            t.MenuTopMost = "Siempre en primer plano";
            t.MenuAutostart = "Iniciar con Windows";
            t.MenuResetPos = "Restablecer posición";
            t.MenuQuit = "Salir";
            t.MenuAuto = "Automático";
            t.MenuSettings = "Configuración...";
            t.WinTitle = "Configuración";
            t.SecTime = "Reinicio";
            t.SecDisplay = "Visualización";
            t.LblHour = "Hora";
            t.LblMinute = "Minuto";
            t.LblDuration = "Duración";
            t.LblRunningSince = "lleva activo";
            t.BtnClose = "Cerrar";
            return t;
        }
    }
}
