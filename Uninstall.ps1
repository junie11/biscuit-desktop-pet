#Requires -PSEdition Desktop
# Removes Biscuit, its settings and its shortcuts.
param(
    [string]$InstallDir   = (Join-Path $env:LOCALAPPDATA 'Biscuit'),
    [string]$StartMenuDir = [Environment]::GetFolderPath('Programs'),
    [string]$DesktopDir   = [Environment]::GetFolderPath('Desktop'),
    [string]$StartupDir   = [Environment]::GetFolderPath('Startup'),
    [switch]$Unattended
)
$ErrorActionPreference = 'Stop'

function Finish([string]$Message, [int]$Code) {
    Write-Host "`n$Message`n"
    if (-not $Unattended) { [void](Read-Host 'Press Enter to close') }
    exit $Code
}
trap { Finish "Uninstall stopped: $_" 1 }

$open = $null
if ([Threading.Mutex]::TryOpenExisting('BiscuitDesktopCat', [ref]$open)) {
    $open.Dispose()
    Finish 'Biscuit is still open. Right-click your pet, choose Goodbye, then run this again.' 1
}

$targets = @('Biscuit.ps1', 'Biscuit.cs', 'cat.xaml', 'Biscuit.ico', 'Biscuit.lnk', 'settings.txt' | ForEach-Object { Join-Path $InstallDir $_ })
$targets += $StartMenuDir, $DesktopDir, $StartupDir | ForEach-Object { Join-Path $_ 'Biscuit.lnk' }
foreach ($t in $targets) { if (Test-Path -LiteralPath $t) { Remove-Item -LiteralPath $t } }
# Only remove the folder if nothing else was put in it.
if ((Test-Path -LiteralPath $InstallDir) -and -not (Get-ChildItem -LiteralPath $InstallDir -Force)) { Remove-Item -LiteralPath $InstallDir }
Finish 'Biscuit is uninstalled. Bye for now!' 0
