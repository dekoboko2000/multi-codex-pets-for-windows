# Multi Codex Pets for Windows

Windows implementation of `anthnykr/multi-codex-pets`.

This project is based on ideas from <https://github.com/anthnykr/multi-codex-pets>.

> Status: unfinished prototype.
>
> This repository is public for early sharing and reference. The app can show Codex-compatible pets on Windows, but it is not feature-complete, the sprite handling still needs more verification against Codex behavior, and packaging/install UX is not finished.

It is a small tray app that can show multiple Codex-compatible pets at the same time. It does not modify Codex, copy Codex application files, or bundle pet art.

## Features

- Shows multiple floating, draggable pets.
- Lets you choose visible pets from the notification-area menu.
- Supports animation state selection and scale control.
- Supports a roaming mode that bounces pets around the screen.
- Loads custom pet packages from `%CODEX_HOME%\pets` or `%USERPROFILE%\.codex\pets`.
- Attempts to discover local Codex app pet spritesheets from `%CODEX_APP_PATH%`, `%LOCALAPPDATA%`, `%PROGRAMFILES%`, and `%PROGRAMFILES(X86)%`.
- Supports the Codex atlas contract: `1536x1872`, `8 x 9`, `192x208` cells.

## Requirements

- Windows 10 or newer.
- .NET 8 SDK to build, or .NET 8 Desktop Runtime to run a published build.

## Quick Start

```powershell
dotnet build .\src\MultiCodexPets.Windows\MultiCodexPets.Windows.csproj
dotnet run --project .\src\MultiCodexPets.Windows\MultiCodexPets.Windows.csproj
```

Useful commands:

```powershell
dotnet run --project .\tests\MultiCodexPets.Tests\MultiCodexPets.Tests.csproj
dotnet publish .\src\MultiCodexPets.Windows\MultiCodexPets.Windows.csproj -c Release -r win-x64 --self-contained false -o .\dist\MultiCodexPets.Windows
```

## Custom Pets

Each pet package should live in its own folder:

```text
%USERPROFILE%\.codex\pets\my-pet\
  pet.json
  spritesheet.webp
```

Example manifest:

```json
{
  "id": "my-pet",
  "displayName": "My Pet",
  "description": "A tiny companion.",
  "spritesheetPath": "spritesheet.webp"
}
```

The spritesheet must be PNG or WebP and exactly `1536x1872`.

## Privacy

This app has no networking, telemetry, or bundled user data. It only reads local pet packages from your Codex home directory and, when available, local spritesheets from your installed Codex app.

## License

MIT. See `LICENSE`.
