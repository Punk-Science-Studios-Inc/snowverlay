param(
    [string]$Executable = "$PSScriptRoot/../artifacts/publish/Snowverlay.exe",
    [string]$Screenshot,
    # Store builds write AppData files to a private package folder, so they need a path outside AppData.
    [string]$WorkDirectory = $env:TEMP
)
$ErrorActionPreference = 'Stop'
$Executable = (Resolve-Path -LiteralPath $Executable).Path
$result = Join-Path $WorkDirectory ('snowverlay-smoke-' + [guid]::NewGuid().ToString('N') + '.json')
try {
    $process = Start-Process -FilePath $Executable -ArgumentList @('--smoke-test', "`"$result`"") -WindowStyle Hidden -PassThru
    if (-not $process.WaitForExit(60000)) {
        $process.Kill()
        throw 'Snowverlay smoke test timed out.'
    }
    if (-not (Test-Path -LiteralPath $result)) { throw "Snowverlay exited with $($process.ExitCode) without a smoke-test report." }
    $report = Get-Content -LiteralPath $result -Raw
    Write-Output $report
    if ($Screenshot -and (Test-Path -LiteralPath ($result + '.png'))) {
        Copy-Item -LiteralPath ($result + '.png') -Destination $Screenshot
    }
    if ($process.ExitCode -ne 0 -or -not ($report | ConvertFrom-Json).passed) { throw 'Snowverlay smoke test failed.' }
}
finally {
    if (Test-Path -LiteralPath $result) { Remove-Item -LiteralPath $result }
    if (Test-Path -LiteralPath ($result + '.png')) { Remove-Item -LiteralPath ($result + '.png') }
}
