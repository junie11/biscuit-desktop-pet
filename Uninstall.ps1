#Requires -PSEdition Desktop
# Removes Biscuit, its settings and its shortcuts.
param(
    [string]$InstallDir,      # these four are filled in below if left out
    [string]$StartMenuDir,
    [string]$DesktopDir,
    [string]$StartupDir,
    [switch]$Unattended
)
$ErrorActionPreference = 'Stop'

function Finish([string]$Message, [int]$Code) {
    Write-Host "`n$Message`n"
    if (-not $Unattended) { [void](Read-Host 'Press Enter to close') }
    exit $Code
}
$started = $false
trap {
    if ($started) { Finish "Uninstall stopped: $_`nPart of Biscuit is still here. You can run this again to finish." 1 }
    Finish "Uninstall stopped: $_`nNothing was removed." 1
}

if ($ExecutionContext.SessionState.LanguageMode -ne 'FullLanguage') {
    Finish 'This computer restricts PowerShell, so the uninstaller cannot run here.' 1
}
if (-not $InstallDir)   { $InstallDir   = Join-Path $env:LOCALAPPDATA 'Biscuit' }
if (-not $StartMenuDir) { $StartMenuDir = [Environment]::GetFolderPath('Programs') }
if (-not $DesktopDir)   { $DesktopDir   = [Environment]::GetFolderPath('Desktop') }
if (-not $StartupDir)   { $StartupDir   = [Environment]::GetFolderPath('Startup') }

$open = $null
if ([Threading.Mutex]::TryOpenExisting('BiscuitDesktopCat', [ref]$open)) {
    $open.Dispose()
    Finish 'Biscuit is still open. Right-click your pet, choose Goodbye, then run this again.' 1
}

if (-not $Unattended -and (Read-Host 'Remove Biscuit, its settings and its shortcuts? (y/n)') -notmatch '^\s*y') { Finish 'Nothing was removed.' 0 }

# Step out of the folder that is about to be removed.
Set-Location -LiteralPath $env:WINDIR
[Environment]::CurrentDirectory = $env:WINDIR

$shell = New-Object -ComObject WScript.Shell
# A shortcut goes only if it is Biscuit's own. Anything else with the same name is left alone.
function Remove-OwnLink([string]$Path) {
    if ((Test-Path -LiteralPath $Path) -and $shell.CreateShortcut($Path).Arguments -match '\\(Biscuit|Uninstall)\.ps1"') { Remove-Item -LiteralPath $Path }
}
$started = $true
foreach ($d in $StartMenuDir, $DesktopDir, $StartupDir) { if ($d) { Remove-OwnLink (Join-Path $d 'Biscuit.lnk') } }
# The uninstaller and its shortcut go last, so you can run it again if a file is in use.
foreach ($f in 'Biscuit.ps1', 'Biscuit.cs', 'cat.xaml', 'Biscuit.ico', 'Biscuit.lnk', 'settings.txt', 'Uninstall.ps1') {
    $path = Join-Path $InstallDir $f
    if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path }
}
# Only remove the folder if nothing else was put in it.
if ((Test-Path -LiteralPath $InstallDir) -and -not (Get-ChildItem -LiteralPath $InstallDir -Force)) { Remove-Item -LiteralPath $InstallDir }
Remove-OwnLink (Join-Path $StartMenuDir 'Uninstall Biscuit.lnk')

if ("$(Get-ExecutionPolicy -Scope CurrentUser)" -eq 'RemoteSigned') {
    Write-Host "`nYour account is still set to allow PowerShell scripts. If Biscuit's setup turned that on and"
    Write-Host 'nothing else needs it, you can undo it by opening PowerShell and running this line:'
    Write-Host '  Set-ExecutionPolicy -Scope CurrentUser Undefined'
}
Finish 'Biscuit is uninstalled. Bye for now!' 0
