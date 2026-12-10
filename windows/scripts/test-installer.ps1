param([Parameter(Mandatory)][string]$Installer)
$ErrorActionPreference = 'Stop'
# Run only on an isolated CI runner: this exercises the real per-user installation.
$installed = Join-Path $env:LOCALAPPDATA 'Programs/Snowverlay/Snowverlay.exe'
if (Test-Path -LiteralPath $installed) { throw 'An existing Snowverlay installation is present. Use a clean test environment.' }
$setup = Start-Process -FilePath (Resolve-Path -LiteralPath $Installer).Path -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-' -WindowStyle Hidden -PassThru -Wait
if ($setup.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $installed)) { throw 'Installer did not install Snowverlay.' }
& "$PSScriptRoot/smoke-test.ps1" -Executable $installed -Screenshot (Join-Path $PSScriptRoot '../artifacts/test-results/settings-window.png')
$running = Start-Process -FilePath $installed -ArgumentList '--background' -WindowStyle Hidden -PassThru
Start-Sleep -Milliseconds 1000
if ($running.HasExited) { throw 'The installed tray application exited during startup.' }
foreach ($command in @('--preview', '--stop')) {
    $control = Start-Process -FilePath $installed -ArgumentList $command -WindowStyle Hidden -PassThru -Wait
    if ($control.ExitCode -ne 0) { throw "The installed application rejected $command." }
}
$uninstaller = Join-Path (Split-Path -Parent $installed) 'unins000.exe'
$uninstall = Start-Process -FilePath $uninstaller -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -WindowStyle Hidden -PassThru -Wait
if ($uninstall.ExitCode -ne 0) { throw 'Uninstaller failed.' }
if (-not $running.WaitForExit(10000)) { throw 'Uninstaller did not stop the running tray application.' }
if (Test-Path -LiteralPath $installed) { throw 'Uninstaller left Snowverlay.exe behind.' }
Write-Output 'Installer, installed application, and uninstaller passed.'
