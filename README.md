# Clip Shelf
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform: Windows x64](https://img.shields.io/badge/Platform-Windows%20x64-0078D6.svg?logo=windows&logoColor=white)](#try-it)
[![Runtime: .NET 10](https://img.shields.io/badge/Runtime-.NET%2010-512BD4.svg?logo=dotnet&logoColor=white)](#try-it)
[![Privacy: Zero Telemetry](https://img.shields.io/badge/Privacy-Zero%20Telemetry-success.svg)](#try-it)

A temporary Windows clipboard for collecting quotes, research notes and Markdown. Pin the window above your editor, copy a few passages, then choose what belongs together.

![Clip Shelf with two sample passages selected](docs/preview.png)

## Try it
On 64-bit Windows with the .NET 10 Desktop Runtime, extract the Windows ZIP and double-click ClipShelf.exe. This preview is unsigned. No installer, account or browser.

**Capture starts on launch, even when minimized.** Pause before copying secrets. The app ignores the initial clipboard, honors several Windows exclusion markers and stores entries in memory until closed. Not all apps mark private copies. No telemetry or network calls. Clearing does not erase Windows clipboard history or exported documents.

- Click a row to put its text back without adding another entry. Tick boxes to group, Shift-click for a range. Right-click for individual export, full text or clearing.
- Ctrl+S exports selected; Ctrl+Shift+S exports all. Newest shows first; exports follow original copy order, separated by Markdown rules. Existing files are never overwritten.
- Right-click the list → Load layout to try Amber.json. Reset layout restores the original. Pin keeps the window above ordinary windows.
- Plain text only. Blank copies and text buffers over 32 MiB are skipped. Rapid clipboard replacements may be missed. Export before exiting. Copied Markdown is not escaped.

## Build and verify
From the source root with the .NET 10 SDK on Windows:

```
dotnet publish src -c Release -o artifacts
dotnet run --project tests/Checks
dotnet run --project tests/Native
```

Checks renders synthetic examples with the listener disabled. Native requires a separate Windows station and fails if isolation cannot be verified. ClipboardFeed distinguishes repeated copies by sequence number; ExcerptShelf tracks selections by stable ID, independent of display order. WindowPin binds a checkbox to its own form; layout files provide appearance, not executable scripts.
