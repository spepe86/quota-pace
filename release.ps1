# -----------------------------------------------------------------------------
#  Release-Lauf fuer "Abo Verbrauch Timer"
#
#  Baut, signiert, verpackt, signiert das Setup und schreibt Pruefsummen.
#  Ergebnis liegt danach unter release\.
#
#  Voraussetzungen:
#    - ein Code-Signing-Zertifikat mit privatem Schluessel im Benutzerspeicher
#    - signtool.exe aus dem Windows SDK
#    - Inno Setup 6 (nur fuer das Setup; mit -NoSetup entfaellt es)
#
#  Aufruf:  pwsh -File release.ps1
#           pwsh -File release.ps1 -NoSign        (nur bauen und verpacken)
#           pwsh -File release.ps1 -NoSetup       (nur die EXE)
# -----------------------------------------------------------------------------
param(
    [string]$Thumbprint = '',
    [string]$TimestampUrl = 'http://time.certum.pl',
    [switch]$NoSign,
    [switch]$NoSetup
)

$ErrorActionPreference = 'Stop'
$proj = Split-Path -Parent $MyInvocation.MyCommand.Path
$exe = Join-Path $proj 'AboVerbrauchTimer.exe'
$rel = Join-Path $proj 'release'
$iss = Join-Path $proj 'installer\AboVerbrauchTimer.iss'

function Find-Tool {
    param([string[]]$Candidates, [string]$Name)
    foreach ($c in $Candidates) { if (Test-Path $c) { return $c } }
    throw "$Name nicht gefunden."
}

# ------------------------------------------------------------------- Bauen
'== 1/5  Bauen =='
Get-Process AboVerbrauchTimer -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300
& pwsh -NoProfile -File (Join-Path $proj 'build.ps1')
if ($LASTEXITCODE -ne 0) { throw 'Build fehlgeschlagen.' }

New-Item -ItemType Directory -Force -Path $rel | Out-Null

# ---------------------------------------------------------------- Signieren
$signtool = $null
if (-not $NoSign) {
    $signtool = Find-Tool -Name 'signtool.exe' -Candidates @(
        "C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64\signtool.exe"
        "C:\Program Files (x86)\Windows Kits\10\bin\10.0.22621.0\x64\signtool.exe"
        "C:\Program Files (x86)\Windows Kits\10\bin\x64\signtool.exe"
    )

    if (-not $Thumbprint) {
        $cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert |
                Where-Object { $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date) } |
                Sort-Object NotAfter -Descending | Select-Object -First 1
        if (-not $cert) { throw 'Kein gueltiges Code-Signing-Zertifikat mit privatem Schluessel gefunden.' }
        $Thumbprint = $cert.Thumbprint
        "    Zertifikat: $($cert.Subject.Split(',')[0])  (gueltig bis $($cert.NotAfter.ToString('dd.MM.yyyy')))"
    }
}

function Invoke-Sign {
    param([string]$Path)
    if ($NoSign) { "    (uebersprungen: $([IO.Path]::GetFileName($Path)))"; return }
    & $signtool sign /fd SHA256 /tr $TimestampUrl /td SHA256 /sha1 $Thumbprint /q $Path
    if ($LASTEXITCODE -ne 0) { throw "Signieren fehlgeschlagen: $Path" }
    $s = Get-AuthenticodeSignature $Path
    if ($s.Status -ne 'Valid') { throw "Signatur ungueltig: $Path ($($s.Status))" }
    if (-not $s.TimeStamperCertificate) { throw "Kein Zeitstempel gesetzt: $Path" }
    "    {0}  signiert, Zeitstempel {1}" -f ([IO.Path]::GetFileName($Path)), $s.TimeStamperCertificate.Subject.Split(',')[0]
}

'== 2/5  EXE signieren =='
Invoke-Sign -Path $exe

# -------------------------------------------------------------------- Setup
$setup = $null
if (-not $NoSetup) {
    '== 3/5  Setup bauen =='
    $iscc = Find-Tool -Name 'Inno Setup (ISCC.exe)' -Candidates @(
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
        "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
        "C:\Program Files\Inno Setup 6\ISCC.exe"
    )
    & $iscc /Q $iss
    if ($LASTEXITCODE -ne 0) { throw 'Inno Setup fehlgeschlagen.' }
    $setup = Get-ChildItem $rel -Filter '*Setup.exe' | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (-not $setup) { throw 'Setup-Datei nicht gefunden.' }
    "    $($setup.Name)  ({0:N0} KB)" -f ($setup.Length / 1KB)

    '== 4/5  Setup signieren =='
    Invoke-Sign -Path $setup.FullName
}
else { '== 3/5  Setup uebersprungen ==' }

# --------------------------------------------------------------- Pruefsummen
'== 5/5  Pruefsummen =='
Copy-Item $exe (Join-Path $rel 'AboVerbrauchTimer.exe') -Force

$dateien = @(Get-ChildItem $rel -Filter '*.exe')
$zeilen = @()
foreach ($d in $dateien) {
    $h = (Get-FileHash $d.FullName -Algorithm SHA256).Hash.ToLower()
    $zeilen += "$h  $($d.Name)"
    "    {0}  {1}" -f $h.Substring(0, 16), $d.Name
}
$zeilen | Set-Content (Join-Path $rel 'SHA256SUMS.txt') -Encoding ascii

''
'Fertig. Inhalt von release\:'
Get-ChildItem $rel | Select-Object Name, @{n = 'KB'; e = { [math]::Round($_.Length / 1KB, 1) } } | Format-Table -AutoSize
