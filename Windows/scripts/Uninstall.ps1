#Requires -RunAsAdministrator
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$appName = "Tim’s Royal Solitaire"
$programRoot = if ($env:ProgramW6432) { $env:ProgramW6432 } else { $env:ProgramFiles }
$target = Join-Path $programRoot 'Solitaire'
$resolved = [IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\')
$expected = [IO.Path]::GetFullPath($target).TrimEnd('\')
if ($resolved -ne $expected -or -not (Test-Path -LiteralPath (Join-Path $target "$appName.exe"))) { throw 'Uninstaller must run from the installed Solitaire directory.' }
$running = Get-Process -Name $appName -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq (Join-Path $target "$appName.exe") }
if ($running) { throw 'Close Solitaire before uninstalling.' }
$shortcut = Join-Path ([Environment]::GetFolderPath('CommonPrograms')) "$appName.lnk"
if (Test-Path -LiteralPath $shortcut) { Remove-Item -LiteralPath $shortcut -Force }
$registry = 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\SolitaireWindows'
if (Test-Path -LiteralPath $registry) { Remove-Item -LiteralPath $registry -Recurse -Force }
# Only the verified application directory is removed. LocalAppData saves are retained.
Remove-Item -LiteralPath $resolved -Recurse -Force
