param(
    [string]$Executable = "$PSScriptRoot/../artifacts/publish/Snowwin.exe",
    [string]$Screenshot
)
$ErrorActionPreference = 'Stop'
$Executable = (Resolve-Path -LiteralPath $Executable).Path
$result = Join-Path $env:TEMP ('snowwin-smoke-' + [guid]::NewGuid().ToString('N') + '.json')
try {
    $process = Start-Process -FilePath $Executable -ArgumentList @('--smoke-test', "`"$result`"") -WindowStyle Hidden -PassThru
    if (-not $process.WaitForExit(30000)) {
        $process.Kill()
        throw 'Snowwin smoke test timed out.'
    }
    if (-not (Test-Path -LiteralPath $result)) { throw "Snowwin exited with $($process.ExitCode) without a smoke-test report." }
    $report = Get-Content -LiteralPath $result -Raw
    Write-Output $report
    if ($Screenshot -and (Test-Path -LiteralPath ($result + '.png'))) {
        Copy-Item -LiteralPath ($result + '.png') -Destination $Screenshot
    }
    if ($process.ExitCode -ne 0 -or -not ($report | ConvertFrom-Json).passed) { throw 'Snowwin smoke test failed.' }
}
finally {
    if (Test-Path -LiteralPath $result) { Remove-Item -LiteralPath $result }
    if (Test-Path -LiteralPath ($result + '.png')) { Remove-Item -LiteralPath ($result + '.png') }
}
