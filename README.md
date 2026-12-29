# <img src="./Assets/icons/HiLandr.png" alt="HiLandr icon" width="28" /> HiLandr - *There can be only one*

[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Linux](https://img.shields.io/badge/OS-Linux-2E7D32?logo=linux)](https://www.kernel.org/)
[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE)
![GitHub Release](https://img.shields.io/github/v/release/rafaelrgi/HiLandr)
![Binary Size](https://img.shields.io/badge/binary-~2.4%20MB-blueviolet)

> A native Linux duplicate file finder with only 2.4MB that groups candidates by size, verifies them with SHA-256 and moves the unwanted copies to the system Trash, packaged as a small GTK 4 application compiled to native executable file with C#/.NET 10 and Native AOT.

<br>

<p align="center">

<a href="./Assets/screenshots/01.jpg">
    <img src="./Assets/screenshots/01.jpg" alt="HiLandr screenshot" width="400" />
</a>
<a href="./Assets/screenshots/03.jpg">
    <img src="./Assets/screenshots/03.jpg" alt="HiLandr screenshot" width="400" />
</a>

<br>

<a href="./Assets/screenshots/02.jpg">
    <img src="./Assets/screenshots/02.jpg" alt="HiLandr screenshot" width="400" />
</a>


<br>

<a href="./Assets/screenshots/04.jpg">
    <img src="./Assets/screenshots/04.jpg" alt="HiLandr screenshot" width="400" />
</a>
<a href="./Assets/screenshots/05.jpg">
    <img src="./Assets/screenshots/05.jpg" alt="HiLandr screenshot" width="400" />
</a>

</p>

<br>

## Why / Problem

Duplicate files waste disk space and make it easy to edit the wrong copy. HiLandr keeps the workflow predictable: it never deletes files outright - unwanted copies go to the desktop Trash - and it verifies candidates by content hash instead of trusting names or sizes alone.

## Highlights

- **Native AOT & Small Footprint:** Compiles directly to native machine code (`<PublishAot>true</PublishAot>`) with fast startup and minimal overhead.
- **Native GTK 4 UI via GirCore:** Uses **GirCore (`GirCore.Gtk-4.0`)** to render native GTK 4 widgets and system folder dialogs.
- **Single-Window Stack Flow:** Smoothly transitions across *Select Folder*, *Scanning*, and *Results* states inside a single window using `Gtk.Stack`.
- **Safe Cleanup via System Trash:** Moves unwanted duplicates to the desktop Trash via **GIO** rather than deleting files outright.
- **Per-Group or Bulk Cleanup:** Resolve one group at a time or use **Kill'em All** to trash duplicates across all groups (keeping one copy per group), with progress and cancellation.
- **Clean, Modular Layout:** Separates pure scanning/trash services (`Core/`) from GTK 4 windows, components, and dialogs (`Ui/`).

## How it works

1. **Enumerate** all files under the selected folder.
2. **Group by size** - files with different sizes cannot be duplicates. Progress is reported while sizes are read.
3. **Hash candidates** - SHA-256 is computed only for files that share a size with at least one other file. Cancellation is checked between files and while reading each block, so large files can be interrupted.
4. **Build groups** - `DuplicateGroup` copies and sorts each set of paths shallowest first; index 0 is the suggested copy to keep.
5. **Trash, don't delete** - selected duplicates are moved to the desktop Trash through GIO, so they can be restored. You can resolve a single group or use **Kill'em All** to process every group (keeping one copy per group).
6. **Stay responsive** - scanning and deletion run on background tasks with progress and cancellation; results are marshaled back to the GTK UI thread, with guards that discard callbacks from cancelled runs.

## Architecture

```text
Program.cs                      GTK app setup; reuses a single MainWindow
Core/
  Result<T>                     Success/failure value used across service boundaries
  DuplicateGroup                Validated group; paths sorted shallowest-first
  FileUtils                     SI byte-size formatting (invariant culture)
  Utils                         Conditional debug delay
  Services/
    DuplicateScannerService     Size grouping + SHA-256 comparison
    DuplicateResolutionService  Validate keep selection and move others to Trash
    TotalsService               Accumulates deleted files / bytes saved
    TrashService                GIO Trash wrapper
Ui/
  UiConstants.cs                Shared layout values
  UiUtils.cs                    Cancel/Escape helpers + scrollbar workaround
  Controllers/
    ScanController              Runs scan on background task; UI-thread callbacks
  Windows/
    MainWindow                  Select -> Scanning -> Results via Gtk.Stack
  Components/
    SelectFolderView            Folder picker and scan trigger
    ProgressBox                 Reusable progress view with cancel support
    DuplicateGroupRow           List row for one duplicate group
    ResultsView                 Results list, per-group resolve, and "Kill'em All"
  Dialogs/
    ProgressOperationDialog     Base modal dialog for cancellable progress operations
    KeepFileDialog              Choose the copy to keep; trash the rest
    KillAllDialog               Trash duplicates across all groups with progress
    MessageBox                  Modal alert/confirmation dialogs
```

`Result<T>` and `CancellationToken` flow through the boundaries: services never touch GTK widgets, and UI code never performs file I/O directly.

## Getting started

Download the latest Linux x64 AppImage from the [Releases](../../releases) page (no .NET SDK or build toolchain required), make it executable, and run it:

```bash
chmod +x ./HiLandr-x86_64.AppImage
./HiLandr-x86_64.AppImage
```

Replace `HiLandr` with the filename actually shipped in the repository. Then pick a folder, press **GO**, and click a result row to choose which copy to keep.


### System Requirements (AppImage)
To keep the AppImage lightweight (~2.3 MB), **GTK 4** is not bundled inside the package and must be installed on your system (`libgtk-4-1` on Debian/Ubuntu or `gtk4` on Fedora/Arch), along with `glibc` 2.34+.

### Prerequisites

Only needed to build from source:

- .NET 10 SDK ([download](https://dotnet.microsoft.com/download))
- GTK 4 and GIO development libraries
- Native AOT toolchain: `clang` and zlib development headers

On Debian/Ubuntu (adjust for your distribution):

```bash
sudo apt install libgtk-4-dev clang zlib1g-dev
dotnet --version   # should report 10.x
```

### Build & run

```bash
dotnet build
dotnet run
```

### Publish (Native AOT)

```bash
dotnet publish -c Release -r linux-x64
./bin/Release/net10.0/linux-x64/publish/HiLandr
```

## Technical decisions

- **Native AOT over a bundled UI runtime** - direct native binary, fast startup and a small footprint, without a reflection-heavy framework in the hot path.
- **GirCore + GTK 4** - native widgets and system folder dialogs instead of shipping a separate UI runtime.
- **GIO Trash instead of `File.Delete`** - cleanup is recoverable through the desktop's own Trash.
- **`Result<T>` for expected failures** - invalid folders, failed trash operations and validation errors travel back as values; exceptions are reserved for cancellation and unexpected errors.
- **Cancellation end-to-end** - one `CancellationTokenSource` per run, cancelled on user request or when a newer run starts. Stale callbacks are discarded before touching the UI.
- **Background work with progress** - scanning and deletion (single group or "Kill'em All") run off the UI thread, report progress, and can be cancelled.
- **UI-thread marshaling** - `Progress<T>` captures the GTK synchronization context; `GLib.Functions.IdleAdd` handles cross-thread updates and logs exceptions instead of letting them escape into the main loop.

## Limitations

- No automated test suite yet; validation is manual through the GTK interface.
- No special handling for symlinks or hard links; paths are treated as regular files.
- Linux only, since the UI is GTK 4 through GirCore.

## License

Copyright (C) 2026 Rgi

This program is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
[GNU General Public License](LICENSE) for more details.
