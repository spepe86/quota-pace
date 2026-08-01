# Abo Verbrauch Timer

[Deutsch](README.md) · **English** · [Русский](README.ru.md) · [Español](README.es.md)

A small widget for the Windows desktop. It shows **what percentage of a
recurring quota you are allowed to have used up by now** — so you notice you are
moving too fast before the limit hits.

![The widget](docs/widget-en.png)

It is meant for AI subscriptions with a weekly, daily, or monthly limit, but it
works for any quota that starts over on a regular basis: mobile data, a printer
allowance, a savings goal, whatever.

Free, open source, no account, no ads, no network access.
**85 KB, no prerequisites, no runtime to install.**

---

## Contents

- [What it calculates](#what-it-calculates)
- [First things first: your reset time](#first-things-first-your-reset-time)
- [Cycle types](#cycle-types)
- [Presets](#presets)
- [Controls](#controls)
- [Settings](#settings)
- [Resource usage](#resource-usage)
- [Multiple monitors](#multiple-monitors)
- [Installation](#installation)
- [Building it yourself](#building-it-yourself)
- [Settings file](#settings-file)
- [License](#license)

---

## What it calculates

The math is deliberately simple and easy to follow:

```
Cycle fraction   = time elapsed since the reset / duration of the whole cycle
Target usage (%) = (100% − buffer) × cycle fraction
```

A quarter of the way into the week, a quarter of the budget may be gone; halfway
through, half of it. There is nothing more to it — and that is exactly the
point: a straight line you can read off to see whether you are burning through
your quota too fast.

The **buffer** is the reserve that should still be left at the end of the cycle.
With a 10% buffer, the target line does not run toward 100% but toward 90%. In
the bar, that range is set off with hatching on the right. The bottom right
shows what percentage that works out to per day or per hour.

### What it explicitly does *not* do

The widget **does not query any provider**. It has no credentials, no network
access, and does not know your actual usage. All it does is extrapolate time.

That is a deliberate decision: there is no official interface for reading usage
reliably, and we did not want to build a tool that asks for your credentials to
do it. You still read your actual figure where it lives — with `/usage` in
Claude, for example, or in the account area of ChatGPT. The widget tells you
where you **would be allowed to be**; you draw the comparison yourself.

Internally, the time math runs in UTC. Around the daylight saving time
changeover, a week is actually 167 or 169 hours long while the reset time on the
wall clock stays the same — which is what keeps the target line correct. If the
reset time itself falls into the skipped hour or into the hour that runs twice,
it is resolved unambiguously instead of firing twice or not at all.

---

## First things first: your reset time

**With almost every AI subscription, the reset is tied to the individual
account.** The day of the week, the day of the month, and the time of day are
different for every user, and they cannot be derived from the date the
subscription started either.

So if yours says “Resets Thu, 12:00 PM”, that does **not** mean it is Thursday at
noon for everybody else. That is why this tool does not fill in a time for you
that would only be a guess.

**So look it up once and enter it:**

| Provider | Where to read your own reset |
|---|---|
| Claude (web) | claude.ai → Settings → Usage |
| Claude Code | `/usage` command |
| ChatGPT | notice shown when you hit the limit |
| Codex | chatgpt.com/codex/settings/usage or `/status` |
| Gemini | gemini.google.com → Settings → Usage limits |
| Cursor | Dashboard → Spending |
| Perplexity | Account → Credits |

Entered once, it stays correct — until the provider changes something.

---

## Cycle types

| Type | What for | Setting |
|---|---|---|
| **Daily** | daily quotas | time of day |
| **Weekly** | weekly limits | day of the week + time of day |
| **Monthly** | monthly quotas, billing cycles | day of the month + time of day |
| **Rolling window** | windows that start with your usage | length in hours |

The first three are tied to the wall clock. The **rolling window** is the answer
to windows like Claude's 5-hour session or ChatGPT's hourly window: those do not
follow a fixed grid; they start with your first use. That is what the
**“Start window now”** command is for — one click when you begin working, and
the display runs in sync with your window.

The day of the month is clamped to the length of the month: pick the 31st and in
February you get the 28th, or the 29th.

---

## Presets

The settings window offers ready-made presets for common subscriptions. They set
the **cycle type** and, where it is documented, the time of day.

> **As of August 1, 2026.** Providers change their limits at any time and
> usually without notice. The presets are a starting point, not a promise. Check
> your own reset time once.

| Preset | Cycle | Reset time |
|---|---|---|
| Claude Pro / Max — session | 5 h rolling window | rolling, you set the start |
| Claude Pro / Max — week | weekly | **account-specific**, `/usage` |
| Claude Free — session | 5 h rolling window | rolling, you set the start |
| ChatGPT Plus / Go | 3 h rolling window | rolling, you set the start |
| ChatGPT Free | 5 h rolling window | rolling, you set the start |
| Codex — window | 5 h rolling window | rolling, `/status` |
| Codex — week | 7 d rolling window | **account-specific**, `/status` |
| ChatGPT Deep Research | 30 d rolling window | from your first use |
| Gemini App | 5 h rolling window | rolling |
| Google Antigravity | 5 h rolling window | rolling |
| **GitHub Copilot** | **monthly** | **the same for everyone: 1st of the month, 00:00 UTC** |
| **Gemini API** | **daily** | **the same for everyone: 00:00 Pacific** |
| Cursor | monthly | **account-specific**, your billing day |
| Perplexity | monthly | **account-specific**, your billing day |

Only the two entries in bold really are the same for everyone. For all the
others you have to look up your own reset time — which is why the window shows
you where to find it below the selection.

Deliberately **left out** are limits whose reset time could not be documented,
such as the rate limits of the Anthropic API: those work with a continuously
refilling token bucket and have no cycle start at all that could be displayed.

---

## Controls

| Action | Effect |
|---|---|
| Drag | move the window, the position is remembered |
| `−` / `+` at the bottom | buffer in steps of 1 percent |
| Mouse wheel over the widget | buffer as well |
| **Click on the logo** | opens [lets-do.media](https://lets-do.media) in the browser |
| `×` at the top right | quit |
| **Right-click** | context menu |
| **Notification area icon** | left-click brings the widget back, right-click opens the menu |

The widget deliberately does **not** appear in the taskbar or in the Alt-Tab
switcher — it is supposed to run alongside your work. So that it can never get
lost anyway, there is the notification area icon: a left-click brings it back,
even if it ended up on a monitor that has since been unplugged.

If nothing works at all anymore, there is the escape hatch:

```bash
AboVerbrauchTimer.exe --reset-position
```

---

## Settings

Right-click → **Settings...**

![Settings window](docs/einstellungen-en.png)

Hours, minutes, days of the week, and days of the month are grids you click
instead of drop-down lists you scroll through — every value is exactly one click
away. Changes take effect immediately; there is no “Apply”.

In rolling-window mode, the window looks like this:

![Rolling window](docs/intervall-en.png)

**Language:** Deutsch, English, Русский, Español. By default the widget follows
the Windows language. Number formats follow the selected language — the English
version shows `28.7%`, the others `28,7 %`.

---

## Resource usage

The widget is meant to run permanently without drawing attention. The figures
below are measured and verified over a simulated week, not estimated.

| | |
|---|---|
| CPU when idle | 0.00% — not measurable over 15 seconds |
| Memory | 3.6 MB working set, 25 MB private |
| GDI objects per frame | 0 |
| Frames redrawn | **66 per hour**, about 1,584 per day |
| Taskbar / Alt-Tab | no entry |

> In the interest of honesty: the working set is that low because the program
> deliberately releases it once after the first frame. The more meaningful
> figure is the roughly 25 MB of private memory — that is the usual baseline of
> a .NET Framework application, not something this program consumes.

### How often does it really calculate and draw?

Since this comes up often, here is the breakdown:

| Element | changes every | per day |
|---|---|---|
| Percentage (one decimal place) | 11 min 12 s | 129 |
| Time remaining, minutes digit | 60 s | 1,440 |
| Bar fill, whole pixels | 35 min | 41 |
| “since reset”, hours digit | 60 min | 24 |

The pace is set by the minutes digit of the time remaining; it accounts for
two-thirds of all frames. The bar and the hours display always coincide with a
change of minute and therefore cost **zero** additional frames.

To keep that from turning into a constant barrage:

* Before every repaint, a signature of the frame's content is compared. If
  nothing visibly changes, nothing happens. This check suppresses roughly
  **88%** of all wake-ups.
* The wake-up is scheduled for the **next visible change**, not on a rigid tick
  — with a lower bound of 250 ms against wake-up storms and an upper bound of
  5 s, so that the whole thing corrects itself after standby or a clock change.
* The unchanging part of the image (shadow, card, bar track) sits in a cache and
  is only recomputed when the size changes.
* The drawing surface is a DIB section that is created once. Windows gets the
  same bitmap for every frame — without that trick, several gigabytes of GDI
  objects would pass through over a week of operation.
* When the session is locked, the tick stops completely.
* Moving the window redraws **nothing at all**.
* Only one instance ever runs.

---

## Multiple monitors

The widget declares itself **per-monitor DPI aware (V2)**, determines the
scaling of the monitor it currently sits on, and rebuilds its layout when it
moves to another one. In mixed setups — say a 4K screen at 150% next to monitors
at 100% — this keeps it pixel-sharp on every screen instead of being scaled up
by Windows.

On startup, the saved position is checked against **all** monitors, using the
sum of the visible areas. A window that cleanly spans two screens therefore does
not count as lost; one that sits in a gap in the arrangement does — in which
case it returns to its corner. The same check runs again whenever monitors are
plugged in, unplugged, or rearranged.

---

## Installation

**With the installer** — creates a Start menu entry, adds itself to the Windows
list of installed programs, and offers to run at startup. No administrator
rights, so no User Account Control prompt.

**Portable** — drop the bare `AboVerbrauchTimer.exe` anywhere and double-click
it. No registry, no installation. Settings end up in
`%APPDATA%\AboVerbrauchTimer\settings.ini`.

Both are available under [Releases](../../releases).

### Verifying the signature

Both files are signed with a certificate issued to **Let's Do. – Inh. Peter
Seidl** and carry a timestamp. Here is how to check that:

```bash
Get-AuthenticodeSignature .\AboVerbrauchTimer.exe | Format-List Status, SignerCertificate
```

`Status` has to read `Valid`. Every release also comes with a `SHA256SUMS.txt`:

```bash
Get-FileHash .\AboVerbrauchTimer.exe -Algorithm SHA256
```

### About the SmartScreen warning

Even with a valid signature, Windows may show a warning on first launch. That is
because SmartScreen builds its reputation from the number of downloads — a
freshly published program does not have that history yet. If in doubt, check the
signature as shown above and decide for yourself. This is not a quirk of this
program; it affects every newly signed application.

---

## Building it yourself

The only requirement is Windows. The C# compiler of the .NET Framework is part
of the system — nothing is installed and nothing is downloaded from the network.

```bash
pwsh -File build.ps1
```

For a complete release with signature, setup, and checksums:

```bash
pwsh -File release.ps1
```

That also requires a code signing certificate, `signtool.exe` from the Windows
SDK, and Inno Setup 6. Without a certificate, `release.ps1 -NoSign` works too.

```
src/Texts.cs            language tables for four languages
src/Presets.cs          presets with source references
src/SettingsWindow.cs   settings window
src/Widget.cs           widget, drawing, time math
build.ps1               prepare assets, generate icon, compile
release.ps1             build, sign, package, checksums
installer/              Inno Setup script
assets/source/          logo source files
```

Render an image of the interface without a window — useful when you change texts
or the layout:

```bash
AboVerbrauchTimer.exe --png vorschau.png --lang ru --dpi 144
AboVerbrauchTimer.exe --png-settings einstellungen.png --lang es --cycle 3
```

---

## Settings file

`%APPDATA%\AboVerbrauchTimer\settings.ini` — can also be edited by hand while
the widget is **not** running.

| Key | Values | Meaning |
|---|---|---|
| `reserve` | 0–60 | buffer in percent |
| `cycle` | 0–3 | 0 daily, 1 weekly, 2 monthly, 3 rolling window |
| `resetday` | 0–6 | day of the week, 0 = Sunday |
| `resetdayofmonth` | 1–31 | day of the month |
| `resethour` | 0–23 | hour of the reset |
| `resetminute` | 0–59 | minute of the reset |
| `intervalhours` | 1–168 | length of the rolling window |
| `intervalanchor` | ticks | start of the current window |
| `language` | `auto`, `de`, `en`, `ru`, `es` | language |
| `topmost` | 0/1 | always on top |
| `scale` | 80–160 | size in percent |
| `haspos`, `x`, `y` | | remembered window position |

Numbers are always read and written using the invariant culture, so the file
travels between machines unchanged.

---

## License

The source code is under the **MIT license** — see [LICENSE](LICENSE). You may
use it, modify it, pass it on, and sell it; the only condition is that the
copyright notice stays intact.

**The name and logo of “Let's Do.” are excluded from this** and remain protected
trademarks. What that means in practice, and how to build your own version with
your own logo, is described in [TRADEMARK.md](TRADEMARK.md). Short version: the
code belongs to everyone, the trademark stays with us, and the program runs
without our logo too.

---

<sub>A tool by [Let's Do. Media](https://lets-do.media) · Peter Seidl,
Vohburg an der Donau</sub>
