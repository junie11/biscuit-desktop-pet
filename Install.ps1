#Requires -PSEdition Desktop
# Copies Biscuit to your user folder, adds it to the Start menu (and the desktop, if you want) and starts it.
# No admin rights needed.
param(
    [string]$InstallDir,      # these four are filled in below if left out
    [string]$StartMenuDir,
    [string]$DesktopDir,
    [string]$StartupDir,
    [switch]$NoDesktopIcon,
    [switch]$Unattended       # no questions, and do not start the pet afterwards
)
$ErrorActionPreference = 'Stop'

function Finish([string]$Message, [int]$Code) {
    Write-Host "`n$Message`n"
    if (-not $Unattended) { [void](Read-Host 'Press Enter to close') }
    exit $Code
}
$changed = @()   # what setup has done so far, in case it has to stop
trap {
    if ($changed) { Finish "Setup stopped: $_`nBefore that, setup $($changed -join ' and ').`nYou can run setup again." 1 }
    Finish "Setup stopped: $_`nNothing was changed." 1
}

if ($ExecutionContext.SessionState.LanguageMode -ne 'FullLanguage') {
    Finish 'This computer restricts PowerShell, so Biscuit cannot run here.' 1
}
if (-not $InstallDir)   { $InstallDir   = Join-Path $env:LOCALAPPDATA 'Biscuit' }
if (-not $StartMenuDir) { $StartMenuDir = [Environment]::GetFolderPath('Programs') }
if (-not $DesktopDir)   { $DesktopDir   = [Environment]::GetFolderPath('Desktop') }
if (-not $StartupDir)   { $StartupDir   = [Environment]::GetFolderPath('Startup') }

$files = 'Biscuit.ps1', 'Biscuit.cs', 'cat.xaml', 'Biscuit.ico', 'Uninstall.ps1'
foreach ($f in $files) {
    $path = Join-Path $PSScriptRoot $f
    if (-not (Test-Path -LiteralPath $path)) { Finish "$f is missing. Extract the whole ZIP first, then run Install.ps1 from the extracted folder." 1 }
    if (Get-Item -LiteralPath $path -Stream Zone.Identifier -ErrorAction SilentlyContinue) {
        Finish "Windows has marked these files as downloaded, so it would not let the pet start.`nIf you trust where they came from: right-click the ZIP, choose Properties, tick Unblock, click OK, then extract it again." 1
    }
}

$version = [regex]::Match((Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Biscuit.cs') -Raw), 'Version = "([\d.]+)"').Groups[1].Value
$shell = New-Object -ComObject WScript.Shell   # makes the shortcuts; fetched first, so a problem shows up before anything changes

# The setting that will apply when the shortcut is used (this window's own setting does not count).
$policy = 'Restricted'
foreach ($scope in 'MachinePolicy', 'UserPolicy', 'CurrentUser', 'LocalMachine') {
    $p = "$(Get-ExecutionPolicy -Scope $scope)"
    if ($p -ne 'Undefined') { $policy = $p; break }
}
if ($policy -in 'Restricted', 'AllSigned') {
    # Windows' own starting point is no choice at all ("Undefined"). Anything else was chosen by someone, so leave it alone.
    if ($p -ne 'Undefined') {
        Finish "A stricter setting for PowerShell scripts ($policy) was chosen on this computer. Setup won't change it, so Biscuit cannot run here." 1
    }
    if ($Unattended) { Finish "PowerShell scripts are turned off for this account ($policy)." 1 }
    Write-Host "Windows is set not to run PowerShell scripts, and Biscuit is one."
    Write-Host "Setup can change this for your account only, to 'RemoteSigned': scripts on this computer"
    Write-Host "can run, but downloaded ones stay blocked unless they are signed or you unblock them."
    Write-Host "It stays that way until you change it back, even if you remove Biscuit. The uninstaller shows you how."
    if ((Read-Host 'Make this change? (y/n)') -notmatch '^\s*y') { Finish 'Nothing was changed, and Biscuit was not installed.' 1 }
    # Windows reports an error here when only this window's own setting differs, so check the result instead.
    try { Set-ExecutionPolicy -Scope CurrentUser RemoteSigned -Force } catch { }
    if ("$(Get-ExecutionPolicy -Scope CurrentUser)" -ne 'RemoteSigned') { Finish 'Windows did not allow that change, so Biscuit was not installed.' 1 }
    $changed += "allowed scripts for your account (to undo that, run this in PowerShell: Set-ExecutionPolicy -Scope CurrentUser Undefined)"
}

$desktopIcon = -not $NoDesktopIcon
if ($desktopIcon -and -not $Unattended) {
    Write-Host 'Biscuit will be in your Start menu. It can have a desktop icon too.'
    do { $answer = Read-Host 'Add a desktop icon? (y/n)' } until ($answer -match '^\s*[yn]')
    $desktopIcon = $answer -match '^\s*y'
}

[void](New-Item -ItemType Directory -Force -Path $InstallDir)
$changed += "started copying files to $InstallDir"
if ((Resolve-Path -LiteralPath $InstallDir).Path.TrimEnd('\') -ne $PSScriptRoot.TrimEnd('\')) {
    foreach ($f in $files) { Copy-Item -LiteralPath (Join-Path $PSScriptRoot $f) -Destination $InstallDir -Force }
}

$powershell = Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'
$notes = @()
# True if there is no such shortcut yet, or it is one of Biscuit's own. Anything else with that name is left alone.
function Test-Free([string]$Path) {
    (-not (Test-Path -LiteralPath $Path)) -or ($shell.CreateShortcut($Path).Arguments -match '\\(Biscuit|Uninstall)\.ps1"')
}

# The shortcut beside the pet is the one its "Start with Windows" option copies.
$desktopLink = Join-Path $DesktopDir 'Biscuit.lnk'
$folders = @($InstallDir, $StartMenuDir)
if ($desktopIcon) { $folders += $DesktopDir }
elseif ((Test-Path -LiteralPath $desktopLink) -and (Test-Free $desktopLink)) { Remove-Item -LiteralPath $desktopLink }  # from an earlier setup
# If "Start with Windows" is on, bring that shortcut up to date too.
$startupLink = if ($StartupDir) { Join-Path $StartupDir 'Biscuit.lnk' }
if ($startupLink -and (Test-Path -LiteralPath $startupLink) -and (Test-Free $startupLink)) { $folders += $StartupDir }
foreach ($folder in $folders) {
    $path = Join-Path $folder 'Biscuit.lnk'
    if (-not (Test-Free $path)) { $notes += "You already have a different shortcut called Biscuit, so setup left it alone:`n  $path"; continue }
    $link = $shell.CreateShortcut($path)
    $link.TargetPath = $powershell
    $link.Arguments = "-NoProfile -WindowStyle Minimized -File `"$(Join-Path $InstallDir 'Biscuit.ps1')`""
    $link.WorkingDirectory = $InstallDir
    $link.IconLocation = Join-Path $InstallDir 'Biscuit.ico'
    $link.WindowStyle = 7
    $link.Description = 'Biscuit the desktop pet'
    $link.Save()
}
$path = Join-Path $StartMenuDir 'Uninstall Biscuit.lnk'
if (Test-Free $path) {
    $link = $shell.CreateShortcut($path)
    $link.TargetPath = $powershell
    $link.Arguments = "-NoProfile -File `"$(Join-Path $InstallDir 'Uninstall.ps1')`""
    $link.WorkingDirectory = $env:WINDIR
    $link.IconLocation = Join-Path $InstallDir 'Biscuit.ico'
    $link.Description = 'Remove Biscuit the desktop pet'
    $link.Save()
}
foreach ($note in $notes) { Write-Host "`n$note" }

$open = $null
if ([Threading.Mutex]::TryOpenExisting('BiscuitDesktopCat', [ref]$open)) {
    $open.Dispose()
    Finish "Biscuit is updated to version $version. To see the changes, right-click your pet, choose Goodbye, then open Biscuit from the Start menu." 0
}
if (-not $Unattended) { Start-Process (Join-Path $InstallDir 'Biscuit.lnk') }
Finish "Biscuit $version is installed. Look in the bottom-right corner of your screen!`nTo open it another time, click Start and type Biscuit." 0
