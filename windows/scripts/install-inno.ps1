$ErrorActionPreference = 'Stop'
# Fixed upstream release and checksum keep local builds and CI on the same toolchain.
$repoRoot = Split-Path -Parent $PSScriptRoot
$tools = Join-Path $repoRoot 'artifacts/tools'
$compiler = Join-Path $tools 'inno/ISCC.exe'
if (Test-Path -LiteralPath $compiler) { return }
New-Item -ItemType Directory -Force -Path $tools | Out-Null
$installer = Join-Path $tools 'innosetup-6.7.4.exe'
Invoke-WebRequest -Uri 'https://github.com/jrsoftware/issrc/releases/download/is-6_7_4/innosetup-6.7.4.exe' -OutFile $installer
$expected = 'A549929319F9120716677C685535CA4671E4B937B5FDC87E2585F32D8EB30E8C'
if ((Get-FileHash -LiteralPath $installer -Algorithm SHA256).Hash -ne $expected) { throw 'Inno Setup checksum mismatch.' }
if ((Get-AuthenticodeSignature -LiteralPath $installer).Status -ne 'Valid') { throw 'Inno Setup signature is invalid.' }
$destination = Join-Path $tools 'inno'
$setup = Start-Process -FilePath $installer -ArgumentList @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/CURRENTUSER', "/DIR=`"$destination`"") -WindowStyle Hidden -PassThru -Wait
if ($setup.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $compiler)) { throw 'Inno Setup installation failed.' }
