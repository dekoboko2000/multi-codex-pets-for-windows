$ErrorActionPreference = "Stop"
$env:DOTNET_CLI_HOME = Join-Path (Resolve-Path "$PSScriptRoot\..") ".dotnet"
dotnet run --project "$PSScriptRoot\..\src\MultiCodexPets.Windows\MultiCodexPets.Windows.csproj"
