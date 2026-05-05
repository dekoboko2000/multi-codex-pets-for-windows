param(
    [switch]$Release,
    [switch]$Test
)

$ErrorActionPreference = "Stop"
$env:DOTNET_CLI_HOME = Join-Path (Resolve-Path "$PSScriptRoot\..") ".dotnet"
$configuration = if ($Release) { "Release" } else { "Debug" }

dotnet build "$PSScriptRoot\..\src\MultiCodexPets.Windows\MultiCodexPets.Windows.csproj" -c $configuration

if ($Test) {
    dotnet run --project "$PSScriptRoot\..\tests\MultiCodexPets.Tests\MultiCodexPets.Tests.csproj" -c $configuration
}
