#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [string]$PublishDirectory = (Join-Path $PSScriptRoot '..\publish\win-x64')
)
$ErrorActionPreference = 'Stop'
$source = (Resolve-Path -LiteralPath $PublishDirectory).Path
$appName = "Tim’s Royal Solitaire"
$programRoot = if ($env:ProgramW6432) { $env:ProgramW6432 } else { $env:ProgramFiles }
$target = Join-Path $programRoot 'Solitaire'
$shortcut = Join-Path ([Environment]::GetFolderPath('CommonPrograms')) "$appName.lnk"
$registry = 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\SolitaireWindows'
if (-not (Test-Path -LiteralPath (Join-Path $source "$appName.exe"))) { throw 'Publish Solitaire.Wpf for win-x64 before installing.' }
$previous = Join-Path $target 'Solitaire.exe'
$legacy = Join-Path $target 'Solitaire.Wpf.exe'
if ((Test-Path -LiteralPath $target) -and -not (Test-Path -LiteralPath $previous) -and -not (Test-Path -LiteralPath $legacy) -and -not (Test-Path -LiteralPath (Join-Path $target "$appName.exe"))) { throw "Refusing to overwrite an unrelated directory: $target" }
$running = Get-Process -Name 'Solitaire.Wpf','Solitaire',$appName -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $previous -or $_.Path -eq $legacy -or $_.Path -eq (Join-Path $target "$appName.exe") }
if ($running) { throw 'Close Solitaire before installing an update.' }
New-Item -ItemType Directory -Path $target -Force | Out-Null
Get-ChildItem -LiteralPath $source -File | Where-Object { $_.Name -notlike 'Solitaire.Wpf.*' -and $_.Name -notmatch '^Solitaire\.(exe|dll|pdb|deps\.json|runtimeconfig\.json)$' } | Copy-Item -Destination $target -Force
Copy-Item -LiteralPath (Join-Path $source 'Tutorials') -Destination $target -Recurse -Force
foreach ($suffix in 'exe','dll','pdb','deps.json','runtimeconfig.json') {
    foreach ($base in 'Solitaire.Wpf','Solitaire') {
        $file = Join-Path $target "$base.$suffix"
        if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file }
    }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Uninstall.ps1') -Destination (Join-Path $target 'Uninstall.ps1') -Force
$shell = New-Object -ComObject WScript.Shell
$link = $shell.CreateShortcut($shortcut)
$link.TargetPath = Join-Path $target "$appName.exe"
$link.WorkingDirectory = $target
$link.IconLocation = "$target\$appName.exe,0"
$link.Description = 'Eight solitaire games for Windows'
$link.Save()
$oldShortcut = Join-Path ([Environment]::GetFolderPath('CommonPrograms')) 'Solitaire.lnk'
if ((Test-Path -LiteralPath $oldShortcut) -and $shell.CreateShortcut($oldShortcut).TargetPath -in $previous,$legacy) {
    Remove-Item -LiteralPath $oldShortcut
}
New-Item -Path $registry -Force | Out-Null
$uninstall = '"' + (Join-Path $PSHOME 'powershell.exe') + '" -NoProfile -ExecutionPolicy Bypass -File "' + (Join-Path $target 'Uninstall.ps1') + '"'
$properties = @{
 DisplayName = $appName
 DisplayVersion = (Get-Item -LiteralPath (Join-Path $target "$appName.exe")).VersionInfo.ProductVersion
 Publisher = 'mayest'
 InstallLocation = $target
 DisplayIcon = "$target\$appName.exe,0"
 UninstallString = $uninstall
 URLInfoAbout = 'https://github.com/mayest/Solitaire'
}
foreach ($entry in $properties.GetEnumerator()) { New-ItemProperty -Path $registry -Name $entry.Key -Value $entry.Value -PropertyType String -Force | Out-Null }
New-ItemProperty -Path $registry -Name NoModify -Value 1 -PropertyType DWord -Force | Out-Null
New-ItemProperty -Path $registry -Name NoRepair -Value 1 -PropertyType DWord -Force | Out-Null
$size = [int][Math]::Ceiling((Get-ChildItem -LiteralPath $target -File | Measure-Object -Property Length -Sum).Sum / 1024)
New-ItemProperty -Path $registry -Name EstimatedSize -Value $size -PropertyType DWord -Force | Out-Null
Write-Output "Installed $appName in $target. Start menu shortcut: $shortcut"
