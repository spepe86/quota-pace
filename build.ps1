# -----------------------------------------------------------------------------
#  Build fuer "Abo Verbrauch Timer"
#
#  Erzeugt AboVerbrauchTimer.exe mit dem C#-Compiler, der in Windows enthalten
#  ist. Es wird nichts installiert und nichts aus dem Netz geladen.
#
#  Schritte:
#    1. Logo aufbereiten  (assets/source/ld-logo-1024.png -> assets/ld-logo.png)
#    2. App-Icon erzeugen (assets/app.ico)
#    3. Kompilieren
#
#  Aufruf:  pwsh -File build.ps1
# -----------------------------------------------------------------------------
param([switch]$SkipAssets)

$ErrorActionPreference = 'Stop'
$proj = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
# Aktives Logo. Alternative im selben Ordner: lets-do-logo-mit-claim.png
# (mit der Zeile "Ein Peter Seidl Unternehmen") - die ist auf Widget-Groesse
# allerdings nicht mehr lesbar.
$master = Join-Path $proj 'assets\source\lets-do-logo.png'
$logo = Join-Path $proj 'assets\ld-logo.png'
$icon = Join-Path $proj 'assets\app.ico'
$exe = Join-Path $proj 'AboVerbrauchTimer.exe'

if (-not (Test-Path $csc)) { throw "C#-Compiler nicht gefunden: $csc" }
Add-Type -AssemblyName System.Drawing

# --------------------------------------------------------------------- Logo
# Zwei Aufgaben:
#   a) Die durchsichtigen Bereiche des PNG tragen eine eigene Farbe (hier Weiss)
#      bei Alpha 0. Jeder Resampler mischt diese Farbe beim Verkleinern in die
#      Kanten. Deshalb bekommen unsichtbare Pixel die Farbe der angrenzenden
#      Logoflaeche ("Alpha-Bleeding"), damit nichts Fremdes eingemischt wird.
#   b) Auf eine Arbeitsgroesse verkleinern, damit das Widget zur Laufzeit nicht
#      ein 1024er Bild dekodieren muss.
# Angefasst wird ausschliesslich Alpha 0, also nur voellig unsichtbare Pixel.
# Kein sichtbares Pixel wird veraendert: die weisse Keyline des Logos, die
# runden Ecken und der ".media"-Zusatz bleiben unangetastet. Es wird nichts
# zusaetzlich gerundet, maskiert oder beschnitten.
function Repair-Logo {
    param([string]$In, [string]$Out, [int]$Size)

    $src = New-Object System.Drawing.Bitmap($In)
    $w = $src.Width; $h = $src.Height
    $rect = New-Object System.Drawing.Rectangle(0, 0, $w, $h)
    $data = $src.LockBits($rect, 'ReadWrite', [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $px = New-Object int[] ($w * $h)
    [System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $px, 0, $px.Length)

    # Mittlere Farbe der deckenden Pixel am Rand der Logoflaeche bestimmen
    [long]$sr = 0; [long]$sg = 0; [long]$sb = 0; [int]$n = 0
    for ($y = 1; $y -lt $h - 1; $y++) {
        $row = $y * $w
        for ($x = 1; $x -lt $w - 1; $x++) {
            $c = $px[$row + $x]
            if ((($c -shr 24) -band 0xFF) -lt 250) { continue }
            # Deckender Pixel, der an einen (teil-)durchsichtigen grenzt.
            # Schwelle 200 statt 0, weil die Kante weich verlaufen kann.
            $near = $px[$row + $x - 1], $px[$row + $x + 1], $px[$row - $w + $x], $px[$row + $w + $x]
            $edge = $false
            foreach ($q in $near) { if ((($q -shr 24) -band 0xFF) -le 200) { $edge = $true } }
            if ($edge) {
                $sr += ($c -shr 16) -band 0xFF; $sg += ($c -shr 8) -band 0xFF; $sb += $c -band 0xFF; $n++
            }
        }
    }
    if ($n -eq 0) { throw 'Keine Kantenpixel gefunden - Logo unerwartet aufgebaut.' }
    $fr = [int]($sr / $n); $fg = [int]($sg / $n); $fb = [int]($sb / $n)
    $fill = ($fr -shl 16) -bor ($fg -shl 8) -bor $fb      # Alpha bleibt 0

    $changed = 0
    for ($i = 0; $i -lt $px.Length; $i++) {
        if ((($px[$i] -shr 24) -band 0xFF) -eq 0) { $px[$i] = $fill; $changed++ }
    }
    [System.Runtime.InteropServices.Marshal]::Copy($px, 0, $data.Scan0, $px.Length)
    $src.UnlockBits($data)

    # auf Arbeitsgroesse verkleinern - das Widget braucht hoechstens ~131 px
    $dst = New-Object System.Drawing.Bitmap($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($dst)
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.DrawImage($src, (New-Object System.Drawing.Rectangle(0, 0, $Size, $Size)))
    $g.Dispose()
    $dst.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
    $dst.Dispose(); $src.Dispose()

    "  Logo: {0}x{0} -> {1}x{1}, Randfarbe #{2:X2}{3:X2}{4:X2}, {5} unsichtbare Pixel bereinigt" -f `
        $w, $Size, $fr, $fg, $fb, $changed
}

# --------------------------------------------------------------------- Icon
#
# Das Programmsymbol ist bewusst NICHT das Firmenlogo: eine Wortmarke mit Zusatz
# ist bei 16 px im Infobereich unlesbar. Stattdessen ein Ring-Fuellstand, der
# genau das zeigt, was das Widget tut, und in jeder Zielgroesse EINZELN
# gezeichnet wird - Herunterrechnen von einer grossen Fassung wuerde die duennen
# Ringe bei 16 px ausfransen.
function New-Icon {
    param([string]$Out)

    $accent = [System.Drawing.Color]::FromArgb(255, 214, 100, 66)
    $track = [System.Drawing.Color]::FromArgb(90, 214, 100, 66)
    $fuellung = 0.65                      # Anteil des Rings, der gefuellt ist

    $sizes = 16, 20, 24, 32, 48, 64, 128, 256
    $frames = @()
    foreach ($sz in $sizes) {
        $bmp = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode = 'AntiAlias'
        $g.Clear([System.Drawing.Color]::Transparent)

        $th = [Math]::Max(2.0, $sz * 0.20)
        $pad = $sz * 0.09 + $th / 2.0
        $d = $sz - 2 * $pad
        $rect = New-Object System.Drawing.RectangleF($pad, $pad, $d, $d)

        $pt = New-Object System.Drawing.Pen($track, $th)
        $g.DrawArc($pt, $rect, 0, 360)
        $pt.Dispose()

        $pp = New-Object System.Drawing.Pen($accent, $th)
        $pp.StartCap = 'Round'; $pp.EndCap = 'Round'
        $g.DrawArc($pp, $rect, -90, [float](360 * $fuellung))
        $pp.Dispose()

        $g.Dispose()
        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $frames += , @($sz, $ms.ToArray())
        $bmp.Dispose(); $ms.Dispose()
    }

    $ico = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter($ico)
    $bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$frames.Count)
    $offset = 6 + 16 * $frames.Count
    foreach ($f in $frames) {
        $d = $f[1]
        $n = if ($f[0] -ge 256) { 0 } else { $f[0] }
        $bw.Write([byte]$n); $bw.Write([byte]$n); $bw.Write([byte]0); $bw.Write([byte]0)
        $bw.Write([uint16]1); $bw.Write([uint16]32)
        $bw.Write([uint32]$d.Length); $bw.Write([uint32]$offset)
        $offset += $d.Length
    }
    foreach ($f in $frames) { $bw.Write($f[1]) }
    $bw.Flush()
    [System.IO.File]::WriteAllBytes($Out, $ico.ToArray())
    $bw.Dispose(); $ico.Dispose()
    "  Icon: {0} Groessen, {1} KB" -f $frames.Count, [math]::Round((Get-Item $Out).Length / 1KB, 1)
}

# Das Logo ist ausdruecklich optional. Wer eine eigene Fassung baut, legt sein
# eigenes PNG unter assets/source/ ab oder laesst die Datei ganz weg - dann
# zeichnet das Widget schlicht kein Logo. Siehe TRADEMARK.md.
$hatLogo = Test-Path $master

if (-not $SkipAssets) {
    'Assets aufbereiten ...'
    New-Icon -Out $icon
    if ($hatLogo) {
        Repair-Logo -In $master -Out $logo -Size 192
    }
    else {
        "  Kein Logo unter $master - es wird ohne Logo gebaut."
        Remove-Item $logo -ErrorAction SilentlyContinue
    }
}

$extra = @()
if (Test-Path $icon) { $extra += "/win32icon:$icon"; $extra += "/resource:$icon" }
if (Test-Path $logo) { $extra += "/resource:$logo" }

$quellen = @(
    (Join-Path $proj 'src\Texts.cs')
    (Join-Path $proj 'src\Presets.cs')
    (Join-Path $proj 'src\SettingsWindow.cs')
    (Join-Path $proj 'src\Widget.cs')
)

'Kompilieren ...'
& $csc /nologo /target:winexe /optimize+ /warn:4 /out:$exe `
    @extra `
    /reference:System.dll /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll /reference:System.Core.dll `
    @quellen
if ($LASTEXITCODE -ne 0) { throw "Kompilieren fehlgeschlagen (Code $LASTEXITCODE)" }

"Fertig: {0} ({1} KB)" -f $exe, [math]::Round((Get-Item $exe).Length / 1KB, 1)
