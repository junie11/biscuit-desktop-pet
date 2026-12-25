# Starts Biscuit, the desktop spirit. Everything it does is in Biscuit.cs and cat.xaml next to this file.
$ErrorActionPreference = 'Stop'
$refs = 'PresentationFramework', 'PresentationCore', 'WindowsBase', 'System.Xaml', 'System.Xml'
Add-Type -AssemblyName $refs
Add-Type -Path (Join-Path $PSScriptRoot 'Biscuit.cs') -ReferencedAssemblies $refs
[Pet]::Run($PSScriptRoot)
