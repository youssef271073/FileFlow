# FileFlow

[![build](https://github.com/youssef271073/FileFlow/actions/workflows/build.yml/badge.svg)](https://github.com/youssef271073/FileFlow/actions/workflows/build.yml)
[![license: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4.svg)](https://dotnet.microsoft.com/)
[![platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011%20x64-lightgrey.svg)]()

FileFlow is a lightweight, offline Windows 10/11 x64 utility built with WPF. Files are dragged from Explorer onto independent floating action zones.

![FileFlow drop zones](docs/screenshots/fileflow-drop-zones.png)

## Highlights

- **7 floating drop zones** — PNG, JPG, WEBP, ZIP, Office & PDF, Video, Audio — movable, resizable, always-on-top, with persisted positions
- **Drag-and-drop validation** — instant visual feedback for unsupported file types
- **Native image conversion** — PNG / JPEG / BMP / TIFF, plus JPEG target-size optimization (binary-search quality + downscaling)
- **ZIP creation** for any file types
- **Office & PDF conversions** via desktop Microsoft Office or LibreOffice (headless fallback): Word/PowerPoint/Excel → PDF, DOCX → TXT/HTML, slides → PNG/JPG
- **Batch conversion UI** with progress, cancellation, and never-overwrite safe output naming
- **Three output modes** — ask every time, same folder, or custom folder
- **Dark / Light / System themes**, native Win32 tray, fully **portable mode** (no installation, settings stored beside the EXE)
- **Zero NuGet dependencies** — pure WPF + Win32 P/Invoke + Office COM

## Current status

Implemented: seven movable and resizable floating zones; Explorer drag-and-drop validation; a unified Office & PDF zone with a context-sensitive action picker; post-drop conversion settings; native PNG/JPEG/BMP/TIFF conversion; JPEG target-size optimization; ZIP creation; batch progress and cancellation; safe output naming; three output-location modes; redesigned settings; dark/light/system themes; a native Win32 tray; portable settings mode; and lazy, offline Microsoft Office/LibreOffice conversion discovery.

When desktop Microsoft Office is installed, FileFlow supports DOC/DOCX to PDF, PPT/PPTX to PDF, PowerPoint slides to PNG/JPG, XLS/XLSX to PDF, and DOCX to TXT/HTML. LibreOffice is detected as an optional headless fallback for document, presentation-to-PDF, and spreadsheet-to-PDF conversion. Neither suite is bundled. PDF to editable DOCX remains visible but is disabled unless a reliable unattended local engine is available; Microsoft Word PDF reflow is deliberately not automated because it can show an interactive confirmation and block a background conversion.

WEBP, general PDF tools, video, and audio actions remain visible but disabled at confirmation time because their required offline engines are not bundled. FileFlow never pretends that renaming a file is conversion or that an exact document target size is guaranteed.

## Build

```powershell
$env:DOTNET_CLI_HOME = "$PWD\.dotnet-home"
dotnet build FileFlow.slnx -c Release
dotnet run --project src/FileFlow/FileFlow.csproj
```

## Tests

```powershell
dotnet run --project tests/FileFlow.Tests -c Release
dotnet run --project tests/FileFlow.OfficeIntegrationTests -c Release   # requires desktop Office; skips gracefully otherwise
```

Both are self-contained console harnesses that print `PASS`/`FAIL` per assertion and exit non-zero on failure. CI runs the unit/integration suite on every push.

## Portable publish

```powershell
dotnet publish src/FileFlow/FileFlow.csproj -c Release -r win-x64 --self-contained true -p:PublishProfile=Portable -o dist/FileFlow-Portable
```

The portable folder contains the self-contained executable, icon, and `portable.mode` marker. Keep the whole folder together when moving it to a USB drive.

The app currently targets .NET 10 because this machine has the .NET 10 Windows Desktop reference packs available offline. The installed SDK is pinned by `global.json`. A self-contained release will not require a separate runtime installation.

Installed mode stores settings under `%LOCALAPPDATA%\FileFlow`. Portable mode stores settings in `Data` beside the executable when an empty `portable.mode` file is placed beside `FileFlow.exe`.

## Architecture

- `Models`: persisted settings and drop-zone definitions
- `ViewModels`: observable UI state and validation
- `Services`: settings, theme, tray, and window lifetime management
- `Views`: WPF zones and settings shell
- `Themes`: lightweight resource dictionaries

See [`docs/DEPENDENCIES.md`](docs/DEPENDENCIES.md) for exact engine availability and [`docs/INSTALLER.md`](docs/INSTALLER.md) for installer status.

Verified Phase 1 results and known gaps are recorded in [`docs/PERFORMANCE.md`](docs/PERFORMANCE.md) and [`docs/MANUAL-TESTS.md`](docs/MANUAL-TESTS.md).

## License

MIT — see [`LICENSE`](LICENSE).
