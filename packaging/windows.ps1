# Makes the Windows installers in dist: one for every PC, and a smaller one for each processor.
# Run on Windows: powershell -File packaging\windows.ps1
param([string[]]$Builds = @('x64', 'arm64', 'x86'))
$ErrorActionPreference = 'Stop'; $root = Split-Path $PSScriptRoot; Set-Location $root
$version = ([xml](Get-Content Directory.Build.props)).Project.PropertyGroup.Version; $work = Join-Path $root 'dist\windows'; if (Test-Path $work) { Remove-Item $work -Recurse -Force }

foreach ($b in $Builds) {
    # Not squeezed and with its libraries beside it, so the installed app opens faster. The installer does the squeezing.
    dotnet publish src/Deskchin.App -c Release -r "win-$b" --self-contained -p:PublishSingleFile=true -p:DebugType=none -o "$work\$b" --nologo -v q
    if ($LASTEXITCODE) { throw "Deskchin for $b did not build" }
}
dotnet build src/Deskchin.Setup -c Release --nologo -v q; if ($LASTEXITCODE) { throw 'The installer did not build' }
$setup = Join-Path $root 'src\Deskchin.Setup\bin\Release\net472\DeskchinSetup.exe'
New-Item -ItemType Directory "$work\all" | Out-Null; Copy-Item $setup "$work\all\Uninstall.exe"; Copy-Item LICENSE "$work\all\LICENSE.txt"

function Join-Setup($name, $list) {
    $to = Join-Path $root "dist\Deskchin-$version-windows$name.exe"; $parts = ($list + 'all') | ForEach-Object { '"' + $_ + '=' + $work + '\' + $_ + '"' }
    $p = Start-Process $setup -ArgumentList (@('--pack', ('"' + $to + '"')) + $parts) -Wait -PassThru; if ($p.ExitCode) { throw "Could not make $to" }
    '{0}  {1:n0} MB' -f (Split-Path $to -Leaf), ((Get-Item $to).Length / 1MB)
}
if ($Builds.Count -gt 1) { Join-Setup '' $Builds }
foreach ($b in $Builds) { Join-Setup "-$b" @($b) }
