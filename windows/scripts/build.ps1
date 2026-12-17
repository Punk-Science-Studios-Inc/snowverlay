param(
    [string]$Version = (Get-Content -Raw (Join-Path $PSScriptRoot '../../omarchy/manifest.json') | ConvertFrom-Json).version,
    [switch]$Installer,
    [switch]$Msix
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Version must have the form 1.2.3.' }
$repoRoot = Split-Path -Parent $PSScriptRoot
Push-Location $repoRoot
try {
    dotnet restore Snowverlay.slnx
    if ($LASTEXITCODE) { throw 'Restore failed.' }
    dotnet build Snowverlay.slnx -c Release --no-restore
    if ($LASTEXITCODE) { throw 'Build failed.' }
    dotnet test tests/Snowverlay.Core.Tests -c Release --no-build --logger trx --results-directory artifacts/test-results
    if ($LASTEXITCODE) { throw 'Tests failed.' }
    $publish = Join-Path $repoRoot 'artifacts/publish'
    dotnet publish src/Snowverlay -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true "-p:Version=$Version" -o $publish
    if ($LASTEXITCODE) { throw 'Publish failed.' }
    if ($Installer) {
        $compiler = Get-Command ISCC.exe -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -First 1
        if (-not $compiler) {
            $localCompiler = Join-Path $repoRoot 'artifacts/tools/inno/ISCC.exe'
            $compiler = if (Test-Path -LiteralPath $localCompiler) { $localCompiler }
                else { Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6/ISCC.exe' }
        }
        if (-not (Test-Path -LiteralPath $compiler)) { throw 'Install Inno Setup 6 or add ISCC.exe to PATH.' }
        $output = Join-Path $repoRoot 'artifacts/installer'
        & $compiler "/DAppVersion=$Version" "/DPublishDir=$publish" "/DInstallerDir=$output" installer/Snowverlay.iss
        if ($LASTEXITCODE) { throw 'Installer compilation failed.' }
        Get-ChildItem -LiteralPath $output -Filter '*.exe' | ForEach-Object {
            $hash = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            Set-Content -LiteralPath ($_.FullName + '.sha256') -Value "$hash  $($_.Name)" -Encoding ascii
        }
    }
    if ($Msix) {
        # Microsoft Store package. It is unsigned: the Store signs it after certification.
        $sdk = Get-ChildItem (Join-Path ${env:ProgramFiles(x86)} 'Windows Kits/10/bin/10.*/x64/makeappx.exe') -ErrorAction SilentlyContinue |
            Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1 -ExpandProperty DirectoryName
        if (-not $sdk) { throw 'Install the Windows 10 or 11 SDK for makeappx.exe and makepri.exe.' }
        $layout = Join-Path $repoRoot 'artifacts/msix-layout'
        if (Test-Path -LiteralPath $layout) { Remove-Item -LiteralPath $layout -Recurse -Force }
        dotnet publish src/Snowverlay -c Release -r win-x64 --self-contained true "-p:Version=$Version" -o $layout
        if ($LASTEXITCODE) { throw 'Store publish failed.' }
        $resources = Join-Path $repoRoot 'artifacts/msix-resources'
        if (Test-Path -LiteralPath $resources) { Remove-Item -LiteralPath $resources -Recurse -Force }
        New-Item -ItemType Directory -Path $resources | Out-Null
        Copy-Item -LiteralPath (Join-Path $repoRoot 'package/Assets') -Destination $resources -Recurse
        [xml]$manifest = Get-Content -Raw -LiteralPath (Join-Path $repoRoot 'package/AppxManifest.xml')
        $manifest.Package.Identity.Version = "$Version.0"
        $manifest.Save((Join-Path $resources 'AppxManifest.xml'))
        $priConfig = Join-Path $repoRoot 'artifacts/priconfig.xml'
        & (Join-Path $sdk 'makepri.exe') createconfig /cf $priConfig /dq en-US /pv 10.0.0 /o
        if ($LASTEXITCODE) { throw 'makepri createconfig failed.' }
        & (Join-Path $sdk 'makepri.exe') new /pr $resources /cf $priConfig /mn (Join-Path $resources 'AppxManifest.xml') /of (Join-Path $layout 'resources.pri') /o
        if ($LASTEXITCODE) { throw 'makepri new failed.' }
        Copy-Item -LiteralPath (Join-Path $resources 'Assets'), (Join-Path $resources 'AppxManifest.xml') -Destination $layout -Recurse
        $output = Join-Path $repoRoot 'artifacts/msix'
        New-Item -ItemType Directory -Force -Path $output | Out-Null
        $package = Join-Path $output "Snowverlay-$Version-windows-x64.msix"
        & (Join-Path $sdk 'makeappx.exe') pack /d $layout /p $package /o
        if ($LASTEXITCODE) { throw 'makeappx pack failed.' }
    }
}
finally { Pop-Location }
