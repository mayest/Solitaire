[CmdletBinding()]
param(
    [string]$Version,
    [string]$IsccPath = 'ISCC.exe'
)
$ErrorActionPreference = 'Stop'
$windows = Split-Path $PSScriptRoot -Parent
$solution = Join-Path $windows 'Solitaire.slnx'
$project = Join-Path $windows 'src\Solitaire.Wpf\Solitaire.Wpf.csproj'
if (-not $Version) {
    $Version = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version
}
if ($Version -notmatch '^\d+\.\d+(\.\d+)?$') { throw 'Expected a Windows version like 1.0 or 1.0.1' }
$publish = Join-Path $windows 'publish\win-x64'
$output = Join-Path $windows 'publish\installer'
$compiler = (Get-Command $IsccPath -ErrorAction Stop).Source
& dotnet build $solution -c Release
if ($LASTEXITCODE -ne 0) { throw 'Release build failed' }
& dotnet test $solution -c Release --no-build
if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
& dotnet publish $project -c Release -r win-x64 --self-contained true -p:Version=$Version -o $publish
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath (Join-Path $publish "Tim’s Royal Solitaire.exe"))) { throw 'Publish failed' }
$lessons = Get-ChildItem -LiteralPath (Join-Path $windows '..\Shared\Tutorials') -Filter '*.json' -File
if ($lessons.Count -ne 8) { throw 'Expected one tutorial per game.' }
foreach ($lesson in $lessons) {
    $copy = Join-Path $publish "Tutorials\$($lesson.Name)"
    if ((Get-FileHash -LiteralPath $copy).Hash -ne (Get-FileHash -LiteralPath $lesson.FullName).Hash) {
        throw "Published tutorial differs from source: $($lesson.Name)"
    }
}
$icons = (New-Item -ItemType Directory -Force -Path (Join-Path $publish 'Icons')).FullName
Copy-Item -LiteralPath (Join-Path $windows 'src\Solitaire.Wpf\Solitaire.ico') -Destination (Join-Path $icons 'Royal Siam.ico')
Copy-Item -LiteralPath (Join-Path $windows 'src\Solitaire.Wpf\Original.ico') -Destination (Join-Path $icons 'Original Solitaire.ico')
Copy-Item -LiteralPath (Join-Path $windows 'installer\Shortcut icons.txt') -Destination $icons
& dotnet run --project (Join-Path $windows 'tests\Solitaire.VisualChecks') -c Release --no-build -- --export-icons $icons
if ($LASTEXITCODE -ne 0) { throw 'Shortcut icon export failed' }
& $compiler /Q "/DAppVersion=$Version" "/DPublishDirectory=$publish" "/DInstallerOutput=$output" (Join-Path $windows 'installer\Solitaire.iss')
if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed' }
$installer = Join-Path $output "Tims-Royal-Solitaire-$Version-Windows-x64-Setup.exe"
$hash = (Get-FileHash -LiteralPath $installer -Algorithm SHA256).Hash.ToLowerInvariant()
$checksum = Join-Path $output 'SHA256SUMS.txt'
[IO.File]::WriteAllText($checksum, "$hash  $([IO.Path]::GetFileName($installer))`n", [Text.UTF8Encoding]::new($false))
Write-Output "Installer: $installer"
Write-Output "Checksum: $checksum"
