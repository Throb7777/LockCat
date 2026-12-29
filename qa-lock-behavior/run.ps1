# Run on a Windows desktop with Ctrl+Alt+F19 through F24 available.
# The test build substitutes the keyboard hook and DDC service. It sends no power messages.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$artifacts = Join-Path $PSScriptRoot 'bin'
$targets = Join-Path $PSScriptRoot 'Test.targets'
dotnet build "$root\src\LockCat\LockCat.csproj" -c Release --artifacts-path $artifacts --disable-build-servers "-p:CustomAfterMicrosoftCommonTargets=$targets"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet "$artifacts\bin\LockCat\release\LockCat.dll"
exit $LASTEXITCODE
