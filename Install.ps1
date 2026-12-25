#Requires -PSEdition Desktop
# Copies Biscuit to your user folder, adds it to the Start menu (and the desktop, if you want) and starts it.
# No admin rights needed.
param(
    [string]$InstallDir   = (Join-Path $env:LOCALAPPDATA 'Biscuit'),
    [string]$StartMenuDir = [Environment]::GetFolderPath('Programs'),
    [string]$DesktopDir   = [Environment]::GetFolderPath('Desktop'),
    [switch]$NoDesktopIcon,
    [switch]$Unattended   # no questions, and do not start the pet afterwards
)
$ErrorActionPreference = 'Stop'

function Finish([string]$Message, [int]$Code) {
    Write-Host "`n$Message`n"
    if (-not $Unattended) { [void](Read-Host 'Press Enter to close') }
    exit $Code
}
trap { Finish "Setup stopped: $_" 1 }

$files = 'Biscuit.ps1', 'Biscuit.cs', 'cat.xaml', 'Biscuit.ico'
foreach ($f in $files) {
    $path = Join-Path $PSScriptRoot $f
    if (-not (Test-Path -LiteralPath $path)) { Finish "$f is missing. Extract the whole ZIP first, then run Install.ps1 from the extracted folder." 1 }
    if (Get-Item -LiteralPath $path -Stream Zone.Identifier -ErrorAction SilentlyContinue) {
        Finish "Windows has marked these files as downloaded, so it would not let the pet start.`nIf you trust where they came from: right-click the ZIP, choose Properties, tick Unblock, click OK, then extract it again." 1
    }
}

if ($ExecutionContext.SessionState.LanguageMode -ne 'FullLanguage') {
    Finish 'This computer restricts PowerShell, so Biscuit cannot run here.' 1
}

# The setting that will apply when the shortcut is used (this window's own setting does not count).
$policy = 'Restricted'
foreach ($scope in 'MachinePolicy', 'UserPolicy', 'CurrentUser', 'LocalMachine') {
    $p = "$(Get-ExecutionPolicy -Scope $scope)"
    if ($p -ne 'Undefined') { $policy = $p; break }
}
if ($policy -in 'Restricted', 'AllSigned') {
    if ($p -ne 'Undefined' -and $scope -in 'MachinePolicy', 'UserPolicy') {
        Finish 'PowerShell scripts are turned off for this whole computer, so Biscuit cannot run here.' 1
    }
    if ($Unattended) { Finish "PowerShell scripts are turned off for this account ($policy)." 1 }
    Write-Host "Windows is set not to run PowerShell scripts, and Biscuit is one."
    Write-Host "Setup can change this for your account only, to 'RemoteSigned': scripts on this computer"
    Write-Host "can run, but downloaded ones stay blocked unless they are signed or you unblock them."
    if ((Read-Host 'Make this change? (y/n)') -notmatch '^\s*y') { Finish 'Nothing was changed, and Biscuit was not installed.' 1 }
    # Windows reports an error here when only this window's own setting differs, so check the result instead.
    try { Set-ExecutionPolicy -Scope CurrentUser RemoteSigned -Force } catch { }
    if ("$(Get-ExecutionPolicy -Scope CurrentUser)" -ne 'RemoteSigned') { Finish 'Windows did not allow that change, so Biscuit was not installed.' 1 }
}

$desktopIcon = -not $NoDesktopIcon
if ($desktopIcon -and -not $Unattended) {
    Write-Host 'Biscuit will be in your Start menu. It can have a desktop icon too.'
    do { $answer = Read-Host 'Add a desktop icon? (y/n)' } until ($answer -match '^\s*[yn]')
    $desktopIcon = $answer -match '^\s*y'
}

[void](New-Item -ItemType Directory -Force -Path $InstallDir)
if ((Resolve-Path -LiteralPath $InstallDir).Path.TrimEnd('\') -ne $PSScriptRoot.TrimEnd('\')) {
    foreach ($f in $files) { Copy-Item -LiteralPath (Join-Path $PSScriptRoot $f) -Destination $InstallDir -Force }
}

# The shortcut beside the pet is the one its "Start with Windows" option copies.
$desktopLink = Join-Path $DesktopDir 'Biscuit.lnk'
$folders = @($InstallDir, $StartMenuDir)
if ($desktopIcon) { $folders += $DesktopDir }
elseif (Test-Path -LiteralPath $desktopLink) { Remove-Item -LiteralPath $desktopLink }  # from an earlier setup
$shell = New-Object -ComObject WScript.Shell
foreach ($folder in $folders) {
    $link = $shell.CreateShortcut((Join-Path $folder 'Biscuit.lnk'))
    $link.TargetPath = Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'
    $link.Arguments = "-NoProfile -WindowStyle Hidden -File `"$(Join-Path $InstallDir 'Biscuit.ps1')`""
    $link.WorkingDirectory = $InstallDir
    $link.IconLocation = Join-Path $InstallDir 'Biscuit.ico'
    $link.WindowStyle = 7
    $link.Description = 'Biscuit the desktop pet'
    $link.Save()
}

$open = $null
if ([Threading.Mutex]::TryOpenExisting('BiscuitDesktopCat', [ref]$open)) {
    $open.Dispose()
    Finish 'Biscuit is updated. To see the changes, right-click your pet, choose Goodbye, then open Biscuit from the Start menu.' 0
}
if (-not $Unattended) { Start-Process (Join-Path $InstallDir 'Biscuit.lnk') }
Finish "Biscuit is installed. Look in the bottom-right corner of your screen!`nTo open it another time, click Start and type Biscuit." 0
