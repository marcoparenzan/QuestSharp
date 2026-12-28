<#
.SYNOPSIS  Tests the engine and packs QuestSharp.Core and QuestSharp.Adventure into the local feed.
.EXAMPLE   .\ops\pack.ps1
.EXAMPLE   .\ops\pack.ps1 -Feed D:\Dev\NuGetLocalFeed -SkipTests
#>
param(
    [string]$Feed = 'D:\Dev\NuGetLocalFeed',
    [string]$Configuration = 'Release',
    [switch]$SkipTests
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    if (-not $SkipTests) { dotnet test tests/QuestSharp.Adventure.Tests -c $Configuration; if ($LASTEXITCODE) { throw 'tests failed' } }
    New-Item -ItemType Directory -Force $Feed | Out-Null
    # Adventure depends on Core: both go to the feed
    foreach ($project in 'QuestSharp.Core', 'QuestSharp.Adventure') {
        dotnet pack "src/$project" -c $Configuration -o $Feed
        if ($LASTEXITCODE) { throw 'pack failed' }
        Get-ChildItem $Feed -Filter "$project.*.nupkg" | Sort-Object LastWriteTime | Select-Object -Last 1 | ForEach-Object { "Packed: $($_.FullName)" }
    }
}
finally { Pop-Location }
