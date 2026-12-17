param([Parameter(Mandatory)][string]$Package)
$ErrorActionPreference = 'Stop'
# Run only on an isolated CI runner as administrator: this trusts a throwaway signing
# certificate on the machine and installs the Store package for the current user.
[xml]$manifest = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot '../package/AppxManifest.xml')
$identity = $manifest.Package.Identity
if (Get-AppxPackage -Name $identity.Name) { throw 'An existing Snowverlay package is present. Use a clean test environment.' }
$work = Join-Path ($env:RUNNER_TEMP ?? [IO.Path]::GetTempPath()) ('snowverlay-msix-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
$sdk = Get-ChildItem (Join-Path ${env:ProgramFiles(x86)} 'Windows Kits/10/bin/10.*/x64/signtool.exe') |
    Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1 -ExpandProperty FullName
$signed = Join-Path $work 'Snowverlay.msix'
Copy-Item -LiteralPath (Resolve-Path -LiteralPath $Package).Path -Destination $signed
# The Store re-signs the real package; this certificate only lets Windows install the test copy.
$certificate = New-SelfSignedCertificate -Type Custom -Subject $identity.Publisher -KeyUsage DigitalSignature `
    -CertStoreLocation Cert:\CurrentUser\My -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')
$trusted = $null
try {
    $cer = Join-Path $work 'test.cer'
    Export-Certificate -Cert $certificate -FilePath $cer | Out-Null
    $trusted = Import-Certificate -FilePath $cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople
    & $sdk sign /fd SHA256 /sha1 $certificate.Thumbprint $signed
    if ($LASTEXITCODE) { throw 'Test signing failed.' }
    Add-AppxPackage -Path $signed
    $alias = Join-Path $env:LOCALAPPDATA 'Microsoft/WindowsApps/snowverlay.exe'
    if (-not (Test-Path -LiteralPath $alias)) { throw 'The package did not register the snowverlay.exe alias.' }
    $report = & "$PSScriptRoot/smoke-test.ps1" -Executable $alias -WorkDirectory $work `
        -Screenshot (Join-Path $PSScriptRoot '../artifacts/test-results/settings-window-msix.png')
    if (-not ($report | ConvertFrom-Json).packaged) { throw 'The Store package did not run with package identity.' }
    Start-Process -FilePath $alias -ArgumentList '--background' -WindowStyle Hidden
    Start-Sleep -Milliseconds 1500
    if (-not (Get-Process -Name Snowverlay -ErrorAction SilentlyContinue)) { throw 'The packaged tray application exited during startup.' }
    foreach ($command in @('--preview', '--stop')) {
        $control = Start-Process -FilePath $alias -ArgumentList $command -WindowStyle Hidden -PassThru -Wait
        if ($control.ExitCode -ne 0) { throw "The packaged application rejected $command." }
    }
    Get-AppxPackage -Name $identity.Name | Remove-AppxPackage
    Start-Sleep -Milliseconds 1500
    if (Get-Process -Name Snowverlay -ErrorAction SilentlyContinue) { throw 'Removing the package did not stop Snowverlay.' }
    if (Get-AppxPackage -Name $identity.Name) { throw 'The package is still installed.' }
    Write-Output 'Store package, packaged application, and removal passed.'
}
finally {
    if ($trusted) { Remove-Item -LiteralPath "Cert:\LocalMachine\TrustedPeople\$($trusted.Thumbprint)" }
    Remove-Item -LiteralPath "Cert:\CurrentUser\My\$($certificate.Thumbprint)"
    Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
}
