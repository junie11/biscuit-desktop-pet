# Starts Biscuit, the desktop pet. Everything it does is in Biscuit.cs and cat.xaml next to this file.
$ErrorActionPreference = 'Stop'
$Host.UI.RawUI.WindowTitle = 'Biscuit'
Write-Host "`n  This window runs Biscuit, your desktop pet."
Write-Host "  You can leave it minimized. If you close it, Biscuit closes too.`n"
try {
    $refs = 'PresentationFramework', 'PresentationCore', 'WindowsBase', 'System.Xaml', 'System.Xml'
    Add-Type -AssemblyName $refs
    Add-Type -Path (Join-Path $PSScriptRoot 'Biscuit.cs') -ReferencedAssemblies $refs
    [Pet]::Run($PSScriptRoot)
}
catch {
    # This window is minimized, so show the problem in a small box.
    $problem = "$_"
    if ($problem.Length -gt 600) { $problem = $problem.Substring(0, 600) + '...' }
    Add-Type -AssemblyName System.Windows.Forms
    [void][System.Windows.Forms.MessageBox]::Show("Sorry, Biscuit ran into a problem and can't stay open. Running setup again may fix it.`n`n$problem", 'Biscuit')
    exit 1
}
