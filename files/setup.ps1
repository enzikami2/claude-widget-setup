# Sets up the Claude widget on this computer. It asks before anything optional, and can be run again safely.
param([string]$Target = (Join-Path $env:USERPROFILE 'Claude'), [string]$Settings = (Join-Path $env:USERPROFILE '.claude'), [switch]$Trial)
$ErrorActionPreference = 'Stop'; $from = $PSScriptRoot; $app = Join-Path $Target 'claude-voice'
function Say($t, $c = 'Gray') { Write-Host "  $t" -ForegroundColor $c }
function Ask($t) { if ($Trial) { return $false }; (Read-Host "  $t (y/n)") -match '^\s*y' }
function Halt($t) { Write-Host ''; Say $t 'Yellow'; exit 1 }
Write-Host "`n  Claude widget setup`n" -ForegroundColor Cyan
if (-not [Environment]::Is64BitOperatingSystem) { Halt 'This needs 64-bit Windows.' }

if (-not (Test-Path (Join-Path $from 'widget\bin\Release\ClaudeWidget.exe'))) {
  Halt "This copy has only the source code. Download ClaudeWidget-Setup.zip from the project's Releases page, or run source\build.cmd first."
}

# 1. Claude Code
if (-not (Test-Path (Join-Path $env:USERPROFILE '.local\bin\claude.exe'))) {
  Halt "Claude Code is needed first. Open PowerShell and run this, sign in with your Claude account, then run Setup again:`n`n    irm https://claude.ai/install.ps1 | iex`n`n  (If you installed it with winget, please use the line above instead: the widget looks for it there.)"
}
Say 'Claude Code: found' 'Green'

# 2. Python 3.12
function Find-Python {
  foreach ($t in @(@('py', '-3.12'), @('python'), @('python3.12'))) {
    try { $more = @($t | Select-Object -Skip 1); $r = & $t[0] @more -c "import sys,struct;print(sys.version_info[:2]==(3,12) and struct.calcsize('P')==8 and sys.executable or '')" 2>$null; if ($LASTEXITCODE -eq 0 -and $r) { return "$r".Trim() } } catch { }
  }
  $p = Join-Path $env:LOCALAPPDATA 'Programs\Python\Python312\python.exe'; if (Test-Path $p) { return $p }
}
$py = Find-Python
if (-not $py) {
  if ((Get-Command winget -ErrorAction SilentlyContinue) -and (Ask 'Python 3.12 is needed. Install it now?')) { winget install --id Python.Python.3.12 --exact --scope user; $py = Find-Python }
  if (-not $py) { Halt 'Python 3.12 is needed. Install it from python.org (version 3.12, 64-bit), then run Setup again.' }
}
Say 'Python 3.12: found' 'Green'

# 3. The files
if (-not $Trial -and (Get-Process ClaudeWidget -ErrorAction SilentlyContinue)) { Halt 'The widget is running. Right-click it, choose Close, then run Setup again.' }
Say "Copying to $app"
New-Item -ItemType Directory -Force $app | Out-Null
Get-ChildItem $from | Where-Object { $_.Name -ne 'setup.ps1' } | ForEach-Object { Copy-Item $_.FullName $app -Recurse -Force }
$venv = Join-Path $app '.venv\Scripts\python.exe'
if (-not (Test-Path $venv)) { & $py -m venv (Join-Path $app '.venv'); if ($LASTEXITCODE) { Halt 'Python could not make its folder.' } }
Say 'Getting the voice and listening parts (a few hundred MB, so this can take a few minutes)...'
& $venv -m pip install -q --disable-pip-version-check -r (Join-Path $app 'requirements.txt'); if ($LASTEXITCODE) { Halt 'The download did not finish. Check the internet connection and run Setup again.' }
& $venv (Join-Path $app 'fetch.py'); if ($LASTEXITCODE) { Halt 'The voice could not be downloaded. Check the internet connection and run Setup again.' }
Say 'Voice and listening: ready' 'Green'

# 4. Connect it to Claude Code
& $venv (Join-Path $app 'configure.py') $Settings; if ($LASTEXITCODE) { Halt 'Claude Code could not be connected.' }

# 5. Your choices
Write-Host ''
Say 'The widget can keep the microphone on, waiting for "Hey, Claude".'
Say 'That part happens only on this computer and nothing is saved. Tell the people you live with.'
$on = Join-Path $app 'wake\on.txt'
if (Ask 'Turn it on?') { Set-Content $on 'on' -Encoding ascii } elseif ((Test-Path $on) -and -not $Trial) { Remove-Item $on }
if (-not $Trial) {
  $w = New-Object -ComObject WScript.Shell; $exe = Join-Path $app 'widget\bin\Release\ClaudeWidget.exe'
  $s = $w.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Desktop')) 'Claude.lnk')); $wt = Get-Command wt.exe -ErrorAction SilentlyContinue
  if ($wt) { $s.TargetPath = $wt.Source; $s.Arguments = "-d `"$Target`" cmd /c `"$app\open.cmd`"" } else { $s.TargetPath = "$app\open.cmd" }
  $s.WorkingDirectory = $Target; $s.IconLocation = "$app\claude.ico"; $s.Save()
  if (Ask 'Start the widget whenever Windows starts?') { $s = $w.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Startup')) 'Claude widget.lnk')); $s.TargetPath = $exe; $s.Save() }
}
Write-Host ''; Say 'Done! Double-click the Claude icon on the desktop to begin.' 'Green'
Say 'The first time, Claude Code may ask you to sign in and to trust the folder.'
