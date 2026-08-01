# Abo Verbrauch Timer

**Deutsch** · [English](README.en.md) · [Русский](README.ru.md) · [Español](README.es.md)

Ein kleines Widget für den Windows-Desktop. Es zeigt, **wie viel Prozent eines
wiederkehrenden Kontingents du zum jetzigen Zeitpunkt verbraucht haben darfst** —
damit du merkst, dass du zu schnell unterwegs bist, bevor das Limit zuschlägt.

![Das Widget](docs/widget-de.png)

Gedacht ist es für KI-Abos mit Wochen-, Tages- oder Monatslimit, es funktioniert
aber für jedes Kontingent, das regelmäßig neu beginnt: Mobilfunkdatenvolumen,
Druckerkontingent, Sparziel, was auch immer.

Kostenlos, quelloffen, ohne Konto, ohne Werbung, ohne Netzwerkzugriff.
**85 KB, keine Installationsvoraussetzungen, keine Laufzeitumgebung.**

---

## Inhalt

- [Was es rechnet](#was-es-rechnet)
- [Das Wichtigste zuerst: dein Reset-Zeitpunkt](#das-wichtigste-zuerst-dein-reset-zeitpunkt)
- [Zyklusarten](#zyklusarten)
- [Voreinstellungen](#voreinstellungen)
- [Bedienung](#bedienung)
- [Einstellungen](#einstellungen)
- [Ressourcenverbrauch](#ressourcenverbrauch)
- [Mehrere Bildschirme](#mehrere-bildschirme)
- [Installation](#installation)
- [Selbst bauen](#selbst-bauen)
- [Einstellungsdatei](#einstellungsdatei)
- [Lizenz](#lizenz)

---

## Was es rechnet

Die Rechnung ist absichtlich simpel und nachvollziehbar:

```
Anteil des Zyklus  = vergangene Zeit seit dem Reset / Dauer des ganzen Zyklus
Soll-Verbrauch (%) = (100 % − Puffer) × Anteil des Zyklus
```

Nach einem Viertel der Woche darf ein Viertel des Budgets weg sein, nach der
Hälfte die Hälfte. Mehr steckt nicht dahinter — und genau das ist der Punkt: eine
gerade Linie, an der du ablesen kannst, ob du zu schnell verbrauchst.

Der **Puffer** ist die Reserve, die am Ende des Zyklus noch übrig sein soll. Bei
10 % Puffer läuft die Soll-Linie nicht auf 100 % zu, sondern auf 90 %. Im Balken
ist dieser Bereich rechts schraffiert abgesetzt. Unten rechts steht, wie viel
Prozent das pro Tag beziehungsweise pro Stunde bedeutet.

### Was es ausdrücklich *nicht* tut

Das Widget **fragt keinen Anbieter ab**. Es hat keine Zugangsdaten, keinen
Netzwerkzugriff und kennt deinen tatsächlichen Verbrauch nicht. Es rechnet nur
die Zeit hoch.

Das ist eine bewusste Entscheidung: Es gibt keine offizielle Schnittstelle, über
die man den Verbrauch zuverlässig auslesen könnte, und ein Werkzeug, das dafür
deine Zugangsdaten verlangt, wollten wir nicht bauen. Deinen Ist-Wert liest du
weiter dort ab, wo er steht — bei Claude etwa mit `/usage`, bei ChatGPT im
Konto-Bereich. Das Widget sagt dir, wo du **stehen dürftest**; den Vergleich
ziehst du selbst.

Die Zeitrechnung läuft intern über UTC. Bei der Sommer- und Winterzeitumstellung
ist eine Woche real 167 oder 169 Stunden lang, während die Reset-Uhrzeit auf der
Wanduhr gleich bleibt — die Soll-Linie bleibt dadurch korrekt. Fällt der
Reset-Zeitpunkt selbst in die übersprungene oder die doppelt durchlaufene Stunde,
wird er eindeutig aufgelöst, statt zweimal oder gar nicht zu feuern.

---

## Das Wichtigste zuerst: dein Reset-Zeitpunkt

**Bei fast allen KI-Abos hängt der Reset am einzelnen Konto.** Wochentag, Tag im
Monat und Uhrzeit sind bei jedem Nutzer anders und lassen sich auch nicht aus dem
Abo-Beginn berechnen.

Wenn bei dir „Zurücksetzung Do., 12:00" steht, heißt das also **nicht**, dass es
bei allen anderen auch Donnerstag um zwölf ist. Deshalb trägt dieses Werkzeug
keine Uhrzeit für dich ein, die nur geraten wäre.

**Also einmal nachsehen und eintragen:**

| Anbieter | Wo du deinen eigenen Reset abliest |
|---|---|
| Claude (Web) | claude.ai → Settings → Usage |
| Claude Code | Befehl `/usage` |
| ChatGPT | Hinweis beim Erreichen des Limits |
| Codex | chatgpt.com/codex/settings/usage oder `/status` |
| Gemini | gemini.google.com → Einstellungen → Nutzungslimits |
| Cursor | Dashboard → Spending |
| Perplexity | Konto → Credits |

Einmal eingetragen, stimmt es dauerhaft — bis der Anbieter etwas ändert.

---

## Zyklusarten

| Art | Wofür | Einstellung |
|---|---|---|
| **Täglich** | Tageskontingente | Uhrzeit |
| **Wöchentlich** | Wochenlimits | Wochentag + Uhrzeit |
| **Monatlich** | Monatskontingente, Abrechnungszyklen | Tag im Monat + Uhrzeit |
| **Intervall** | rollierende Fenster, die mit deiner Nutzung beginnen | Dauer in Stunden |

Die ersten drei hängen an der Wanduhr. Das **Intervall** ist die Antwort auf
rollierende Fenster wie Claudes 5-Stunden-Sitzung oder ChatGPTs Stundenfenster:
Die laufen nicht nach festem Raster, sondern ab deiner ersten Nutzung. Dafür gibt
es den Befehl **„Neues Intervall starten"** — ein Klick, wenn du zu arbeiten
beginnst, und die Anzeige läuft synchron zu deinem Fenster.

Der Tag im Monat wird auf die Monatslänge geklemmt: Wer den 31. wählt, bekommt im
Februar den 28. beziehungsweise 29.

---

## Voreinstellungen

Im Einstellungsfenster gibt es fertige Voreinstellungen für verbreitete Abos.
Sie setzen die **Zyklusform** und, wo es belegt ist, die Uhrzeit.

> **Stand: 1. August 2026.** Anbieter ändern ihre Limits jederzeit und meist ohne
> Ankündigung. Die Voreinstellungen sind ein Startpunkt, keine Zusage. Prüfe
> deinen eigenen Reset-Zeitpunkt einmal nach.

| Voreinstellung | Zyklus | Reset-Zeitpunkt |
|---|---|---|
| Claude Pro / Max — Sitzung | Intervall 5 h | rollierend, du setzt den Start |
| Claude Pro / Max — Woche | wöchentlich | **kontogebunden**, `/usage` |
| Claude Free — Sitzung | Intervall 5 h | rollierend, du setzt den Start |
| ChatGPT Plus / Go | Intervall 3 h | rollierend, du setzt den Start |
| ChatGPT Free | Intervall 5 h | rollierend, du setzt den Start |
| Codex — Fenster | Intervall 5 h | rollierend, `/status` |
| Codex — Woche | Intervall 7 T | **kontogebunden**, `/status` |
| ChatGPT Deep Research | Intervall 30 T | ab deiner ersten Nutzung |
| Gemini App | Intervall 5 h | rollierend |
| Google Antigravity | Intervall 5 h | rollierend |
| **GitHub Copilot** | **monatlich** | **für alle gleich: 1. des Monats, 00:00 UTC** |
| **Gemini API** | **täglich** | **für alle gleich: 00:00 Pacific** |
| Cursor | monatlich | **kontogebunden**, dein Abrechnungstag |
| Perplexity | monatlich | **kontogebunden**, dein Abrechnungstag |

Nur die beiden fett gesetzten Einträge gelten wirklich für alle gleich. Bei allen
anderen musst du deinen eigenen Zeitpunkt nachsehen — das Fenster zeigt dir
darum unter der Auswahl an, wo er steht.

Bewusst **nicht** aufgenommen wurden Limits, bei denen sich der Reset-Zeitpunkt
nicht belegen ließ, etwa die Rate Limits der Anthropic-API: die arbeiten mit
einem kontinuierlich nachfüllenden Token-Eimer und haben gar keinen
Zyklusanfang, den man anzeigen könnte.

---

## Bedienung

| Aktion | Wirkung |
|---|---|
| Ziehen | Fenster verschieben, Position wird gemerkt |
| `−` / `+` unten | Puffer in 1-Prozent-Schritten |
| Mausrad über dem Widget | ebenfalls Puffer |
| **Klick auf das Logo** | öffnet [lets-do.media](https://lets-do.media) im Browser |
| `×` oben rechts | beenden |
| **Rechtsklick** | Kontextmenü |
| **Symbol im Infobereich** | Linksklick holt das Widget zurück, Rechtsklick öffnet das Menü |

Das Widget erscheint bewusst **nicht** in der Taskleiste und nicht im
Alt-Tab-Wechsler — es soll ja nebenbei laufen. Damit es trotzdem nie verloren
gehen kann, gibt es das Symbol im Infobereich: Ein Linksklick holt es zurück,
auch wenn es auf einem abgesteckten Bildschirm gelandet ist.

Falls doch einmal gar nichts mehr geht, hilft der Notausgang:

```bash
AboVerbrauchTimer.exe --reset-position
```

---

## Einstellungen

Rechtsklick → **Einstellungen …**

![Einstellungsfenster](docs/einstellungen-de.png)

Stunden, Minuten, Wochentage und Monatstage sind Raster zum Anklicken statt
Auswahllisten zum Durchscrollen — jeder Wert ist genau ein Klick entfernt.
Änderungen wirken sofort, es gibt kein „Übernehmen".

Im Intervall-Betrieb sieht das Fenster so aus:

![Intervall](docs/intervall-de.png)

**Sprache:** Deutsch, English, Русский, Español. Voreingestellt folgt das Widget
der Sprache von Windows. Zahlenformate richten sich nach der gewählten Sprache —
in der englischen Fassung steht `28.7%`, in den anderen `28,7 %`.

---

## Ressourcenverbrauch

Das Widget soll dauerhaft laufen, ohne aufzufallen. Die folgenden Zahlen sind
gemessen und über eine simulierte Woche nachgerechnet, nicht geschätzt.

| | |
|---|---|
| CPU im Leerlauf | 0,00 % — über 15 Sekunden nicht messbar |
| Arbeitsspeicher | 3,6 MB Working Set, 25 MB privat |
| GDI-Objekte pro Bild | 0 |
| Neu gezeichnete Bilder | **66 pro Stunde**, rund 1.584 pro Tag |
| Taskleiste / Alt-Tab | kein Eintrag |

> Zur Ehrlichkeit: Der Working Set ist deshalb so niedrig, weil das Programm ihn
> nach dem ersten Bild einmal bewusst freigibt. Der aussagekräftigere Wert sind
> die rund 25 MB privater Speicher — das ist der übliche Grundbedarf einer
> .NET-Framework-Anwendung, nicht etwas, das dieses Programm verbraucht.

### Wie oft wird wirklich gerechnet und gezeichnet?

Weil das häufig gefragt wird, hier die Aufschlüsselung:

| Element | ändert sich alle | pro Tag |
|---|---|---|
| Prozentzahl (eine Nachkommastelle) | 11 min 12 s | 129 |
| Restzeit, Minutenstelle | 60 s | 1.440 |
| Balkenfüllung, ganze Pixel | 35 min | 41 |
| „seit Reset", Stundenstelle | 60 min | 24 |

Den Takt gibt die Minutenstelle der Restzeit vor; sie liefert zwei Drittel aller
Bilder. Balken und Stundenanzeige fallen immer mit einem Minutenwechsel zusammen
und kosten deshalb **null** zusätzliche Bilder.

Damit daraus kein Dauerfeuer wird:

* Vor jedem Zeichnen wird eine Signatur des Bildinhalts verglichen. Ändert sich
  sichtbar nichts, passiert nichts. Diese Prüfung unterdrückt rund **88 %** aller
  Weckvorgänge.
* Der Weckruf richtet sich nach dem **nächsten sichtbaren Wechsel**, nicht nach
  einem starren Takt — mit einer Untergrenze von 250 ms gegen Aufwach-Schauer und
  einer Obergrenze von 5 s, damit sich das Ganze nach Standby oder Zeitumstellung
  selbst korrigiert.
* Der unveränderliche Teil des Bildes (Schatten, Karte, Balkenspur) liegt in
  einem Cache und wird nur bei Größenänderung neu berechnet.
* Die Zeichenfläche ist ein DIB-Abschnitt, der einmal angelegt wird. Windows
  bekommt bei jedem Bild dasselbe Bitmap — ohne diesen Kniff würden im
  Wochenbetrieb mehrere Gigabyte an GDI-Objekten durchlaufen.
* Beim Sperren der Sitzung stoppt der Takt vollständig.
* Das Verschieben des Fensters zeichnet **gar nichts** neu.
* Es läuft immer nur eine Instanz.

---

## Mehrere Bildschirme

Das Widget meldet sich als **Per-Monitor-DPI-Aware (V2)** an, ermittelt die
Skalierung des Bildschirms, auf dem es gerade liegt, und baut sein Layout beim
Wechsel neu auf. Auf gemischten Anordnungen — etwa ein 4K-Schirm auf 150 % neben
Bildschirmen auf 100 % — bleibt es dadurch auf jedem Schirm pixelscharf, statt
von Windows hochgerechnet zu werden.

Die gespeicherte Position wird beim Start gegen **alle** Bildschirme geprüft, und
zwar über die Summe der sichtbaren Flächen. Ein Fenster, das sauber über zwei
Schirme läuft, gilt also nicht als verloren; eines, das in einer Lücke der
Anordnung liegt, dagegen schon — dann kehrt es in die Ecke zurück. Beim
Umstecken oder Umsortieren von Bildschirmen wird dieselbe Prüfung erneut
ausgeführt.

---

## Installation

**Mit Setup** — legt einen Startmenü-Eintrag an, trägt sich in die
Windows-Deinstallation ein, bietet Autostart an. Ohne Administratorrechte, also
ohne Rückfrage der Benutzerkontensteuerung.

**Portabel** — die blanke `AboVerbrauchTimer.exe` irgendwohin legen und
doppelklicken. Keine Registry, keine Installation. Einstellungen landen in
`%APPDATA%\AboVerbrauchTimer\settings.ini`.

Beides gibt es unter [Releases](../../releases).

### Signatur prüfen

Beide Dateien sind mit einem Zertifikat auf **Let's Do. – Inh. Peter Seidl**
signiert und mit einem Zeitstempel versehen. So kannst du das nachsehen:

```bash
Get-AuthenticodeSignature .\AboVerbrauchTimer.exe | Format-List Status, SignerCertificate
```

`Status` muss `Valid` lauten. Zusätzlich liegt jedem Release eine
`SHA256SUMS.txt` bei:

```bash
Get-FileHash .\AboVerbrauchTimer.exe -Algorithm SHA256
```

### Zur Warnung von SmartScreen

Auch bei gültiger Signatur kann Windows beim ersten Start eine Warnung zeigen.
Das liegt daran, dass SmartScreen sich seinen Ruf über die Zahl der Downloads
aufbaut — bei einem frisch veröffentlichten Programm gibt es diese Historie noch
nicht. Prüfe im Zweifel die Signatur wie oben und entscheide selbst. Das ist
keine Eigenart dieses Programms, das trifft jede neue signierte Anwendung.

---

## Selbst bauen

Voraussetzung ist nur Windows. Der C#-Compiler des .NET Framework ist Teil des
Systems — es wird nichts installiert und nichts aus dem Netz geladen.

```bash
pwsh -File build.ps1
```

Für ein vollständiges Release mit Signatur, Setup und Prüfsummen:

```bash
pwsh -File release.ps1
```

Dafür braucht es zusätzlich ein Code-Signing-Zertifikat, `signtool.exe` aus dem
Windows SDK und Inno Setup 6. Ohne Zertifikat geht auch `release.ps1 -NoSign`.

```
src/Texts.cs            Sprachtabellen für vier Sprachen
src/Presets.cs          Voreinstellungen mit Quellenangabe
src/SettingsWindow.cs   Einstellungsfenster
src/Widget.cs           Widget, Zeichnen, Zeitrechnung
build.ps1               Assets aufbereiten, Icon erzeugen, kompilieren
release.ps1             bauen, signieren, verpacken, Prüfsummen
installer/              Inno-Setup-Skript
assets/source/          Logo-Vorlagen
```

Ein Bild der Oberfläche ohne Fenster erzeugen — nützlich, wenn du an Texten oder
am Layout etwas änderst:

```bash
AboVerbrauchTimer.exe --png vorschau.png --lang ru --dpi 144
AboVerbrauchTimer.exe --png-settings einstellungen.png --lang es --cycle 3
```

---

## Einstellungsdatei

`%APPDATA%\AboVerbrauchTimer\settings.ini` — kann auch von Hand bearbeitet
werden, während das Widget **nicht** läuft.

| Schlüssel | Werte | Bedeutung |
|---|---|---|
| `reserve` | 0–60 | Puffer in Prozent |
| `cycle` | 0–3 | 0 täglich, 1 wöchentlich, 2 monatlich, 3 Intervall |
| `resetday` | 0–6 | Wochentag, 0 = Sonntag |
| `resetdayofmonth` | 1–31 | Tag im Monat |
| `resethour` | 0–23 | Stunde des Resets |
| `resetminute` | 0–59 | Minute des Resets |
| `intervalhours` | 1–168 | Länge des Intervalls |
| `intervalanchor` | Ticks | Beginn des laufenden Intervalls |
| `language` | `auto`, `de`, `en`, `ru`, `es` | Sprache |
| `topmost` | 0/1 | immer im Vordergrund |
| `scale` | 80–160 | Größe in Prozent |
| `haspos`, `x`, `y` | | gemerkte Fensterposition |

Zahlen werden immer kulturunabhängig gelesen und geschrieben, die Datei wandert
also unverändert zwischen Rechnern.

---

## Lizenz

Der Quelltext steht unter der **MIT-Lizenz** — siehe [LICENSE](LICENSE). Du
darfst ihn benutzen, verändern, weitergeben und verkaufen; einzige Auflage ist,
dass der Copyright-Hinweis erhalten bleibt.

**Name und Logo von „Let's Do." sind davon ausgenommen** und bleiben geschützte
Marken. Was das praktisch bedeutet und wie du eine eigene Fassung mit deinem
eigenen Logo baust, steht in [TRADEMARK.md](TRADEMARK.md). Kurzfassung: Der Code
gehört allen, die Marke bleibt beim Absender, und das Programm läuft auch ohne
unser Logo.

---

<sub>Ein Werkzeug von [Let's Do. Media](https://lets-do.media) · Peter Seidl,
Vohburg an der Donau</sub>
