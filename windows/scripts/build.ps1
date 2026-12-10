param(
    [string]$Version = (Get-Content -Raw (Join-Path $PSScriptRoot '../../omarchy/manifest.json') | ConvertFrom-Json).version,
    [switch]$Installer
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
}
finally { Pop-Location }
