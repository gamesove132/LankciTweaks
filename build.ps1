# Requires the .NET 10 SDK on Windows.
$ErrorActionPreference = 'Stop'
function Run { dotnet @args; if ($LASTEXITCODE) { throw "dotnet $args failed" } }
Set-Location $PSScriptRoot
if (Get-Process LankciTweaks -ErrorAction SilentlyContinue) {
    throw 'LankciTweaks is running (check the tray icon). Exit it, then run the build again.'
}
Run test tests/LankciTweaks.Tests -c Release
Run publish src/LankciTweaks -c Release -r win-x64 --self-contained false -o publish
Write-Host "Done: publish\LankciTweaks.exe"
