param([string]$Dotnet = 'dotnet', [switch]$Check)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
& $Dotnet build "$PSScriptRoot/RiseOn.Achievement.Cloud.Generator.csproj" -c Release -p:RestoreLockedMode=true
if ($LASTEXITCODE -ne 0) { throw 'Analyzer build failed.' }
$built = "$PSScriptRoot/bin/Release/netstandard2.0/RiseOnAchievementCloudGenerator.dll"
$target = "$root/Analyzer/RiseOnAchievementCloudGenerator.dll"
if ($Check) { if ((Get-FileHash -LiteralPath $built).Hash -ne (Get-FileHash -LiteralPath $target).Hash) { throw 'Analyzer artifact differs from source.' } }
else { Copy-Item -LiteralPath $built -Destination $target }
