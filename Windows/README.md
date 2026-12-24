# Tim’s Royal Solitaire for Windows

The C# and WPF app implements all eight games. It uses the shared [tutorial scripts](TUTORIALS.md), [card artwork](CARD-DESIGNS.md), Help topics and reference deals.

Choose **About Tim’s Royal Solitaire** from the **Options** menu beside **New Deal**, or press **F1** and choose **About**. The dialog shows the installed version, copyright, source repository and full MIT license. About and the end of Getting started in Help invite Microsoft Store users to rate or review the game. No prompts appear during play.

## Game rules and strategies

Press **F1** or click **Help** for the game on the table. Choose a different game in the top menu to read its rules without switching your deal. The topic menu includes Getting started, Game Library and deals, strategy, Card designs, Statistics and history, frequently asked questions and **Keyboard Shortcuts**. The Windows application embeds [the shared topics](../Shared/Help/topics.json) for offline use.

Use **Ctrl+D** to enter a deal number from 1 to 999999. Repeat the game, number and Spider suit count for the same layout. Numbered examples count toward statistics just like other deals. Confirming a replacement after a move records a loss. Practice in **Show Me How to Play** instead to keep your record unchanged.

Solitaire saves after moves, when you switch games and when you close the main window. It reopens the last game automatically. On an unfinished deal with at least one move, the clock resumes as soon as the table is active, even if you paused before quitting. Time away from the app does not count. Use **Ctrl+P** to pause again.

## Moving cards and clearing results

Drag a run by its first card. Teal outlines show legal destinations. Release when the destination turns gold. Direct hits take priority, and a small near miss can snap to a visible card or empty slot.

Open **Statistics** with **Ctrl+I**, select a game and choose **Clear [game] History…**. Cancel is the default. **Clear All Spider History…** includes 1, 2 and 4 suits even when filtered. Confirming permanently removes only the selected game’s finished results. The app saves the updated session before refreshing statistics. A failed save leaves the history intact.

## Card Designs

Choose the palette beside Statistics, choose **Card Designs** from the **Options** menu beside **New Deal**, or press **Ctrl+Shift+Comma**. The modeless window leaves gameplay and the clock running. The **Faces** and **Backs** arrows wrap around. Use the dropdowns to jump to a design. [All 14 choices](../README.md#card-designs) can be mixed. Royal Siam offers Thai or Standard ranks, including the Golf prompt. Match Back to Faces leaves the numeral choice intact. Restore Defaults selects Classic on both sides and resets Thai digits.

Design preferences are stored in `card-designs.json` under `%LOCALAPPDATA%\Solitaire`. Playtest uses the PlaytestDesigns subfolder. Synthetic review uses its own profile. No design data is stored in game sessions. The twelve court sheets are linked from [Shared/Decks](../Shared/Decks) as WPF resources and cropped on demand. Classic and Modern are drawn in code. Windows uses its native image codecs, controls, and font metrics, including Leelawadee UI for Thai digits.

## Show Me How to Play

Press **Ctrl+Shift+T** to practice the current game, even on an empty table. In **Game Library** (Ctrl+L), choose **Show Me How to Play** and select any of the eight games. **Back to Games** restores the regular tiles. In Help (F1), choose **Show Me How to Play** for a guided, step-by-step walkthrough of the selected game.

Follow the gold outlines, double-click the source or use **Show Me**. **Auto Play** waits nine seconds on the opening and six on later steps. **Pause**, manual navigation and switching away stop playback. **Previous** rewinds one step, **Next** plays it, and **Start Over** resets the lesson. **Escape**, **Exit Tutorial** or **Return to Game** restores the parked game. Practice never updates real results, saves, settings or time.

Windows links the eight UTF-8 files in [Shared/Tutorials](../Shared/Tutorials/) into a Tutorials folder beside Tim’s Royal Solitaire.exe. All 92 moves are validated against the same rules as regular play. The lessons work offline.

## Build and run

Use Windows with the .NET 10 SDK and Windows Desktop runtime. No Swift or Mac tooling is required. Run from `Windows/`:

```powershell
dotnet restore Solitaire.slnx
dotnet build Solitaire.slnx -c Release
dotnet test Solitaire.slnx -c Release --no-build
dotnet run --project src/Solitaire.Wpf -c Release -- --playtest
dotnet publish src/Solitaire.Wpf -c Release --no-restore -o publish
& ".\publish\Tim’s Royal Solitaire.exe"
```

The published executable is `Windows/publish/Tim’s Royal Solitaire.exe`. Keep its companion files together. This is a framework-dependent publish, requiring the .NET 10 Windows Desktop runtime. An optional self-contained publish is `dotnet publish src/Solitaire.Wpf -c Release -r win-x64 --self-contained true -o publish/win-x64`.

## Projects

- `src/Solitaire.Core`: physical card IDs, deterministic deals, rules dispatch, legal suffixes, ranked suggestions, safe collection, finish simulation, snapshots, results, statistics, clock and atomic storage. It has no WPF reference.
- `src/Solitaire.Wpf`: live vector card table, shared rendering/hit geometry, pointer capture, drag overlays, commands, library miniatures, local Help, Statistics, reveals and cascade animation.
- `tests/Solitaire.Core.Tests`: xUnit parity and regression tests. Links the unchanged shared fixtures and checks the shipped Help document structure.

## Playing

Ctrl+Shift+Comma opens Card Designs. Ctrl+L opens the library; Ctrl+1 through Ctrl+8 switch games. Ctrl+N deals, Ctrl+D chooses a number, Ctrl+R restarts. Ctrl+Z undoes, Ctrl+Shift+Z or Ctrl+Y redoes. Ctrl+Shift+H cycles hints, Ctrl+P pauses, Ctrl+I opens Statistics and the Help button or F1 opens Help. Escape clears selection or cancels a dialog. Alt+F4 saves and exits.

Click to select and then choose a highlighted destination, drag a legal suffix, or double-click to try a foundation then another destination. Pyramid pairs to 13; TriPeaks and Golf use single-click play to waste. Stock clicks draw, recycle or deal a Spider row. Use New Deal's chevron for numbered/restart deals, automatic safe moves, Spider difficulty and End Game. Finish Game appears only when a simulation wins.

Tab to the table, use Left/Right to choose a pile, Up/Down to choose suffix length, Space to select/play and Enter to try an automatic destination. The table exposes virtual accessibility items with hidden identities suppressed. Screen-reader interoperability still needs assistive-technology testing.

## Saves

Saves live below `%LOCALAPPDATA%/Solitaire/<kind>/session.json`. They include schema, board, physical IDs, counters, undo/redo and results. Writes use a same-directory temporary file followed by replacement, synchronously on the dispatcher so stale writes cannot overtake a newer turn. Bad saves are retained and saving that kind is disabled. The last chosen kind is stored separately. Pause is per-game in memory only.

`--playtest` uses `playtest.json` and its own last-game preference. It does not open or overwrite normal saves. Fresh playtest FreeCell starts on #1 and Klondike on #157036. Existing playtest saves resume. Automated storage tests use temporary directories.

## Windows adaptations and validation limits

The app uses native Windows captions, dialogs, menus, ComboBoxes and DataGrid controls. The library is an owned dialog rather than a SwiftUI sheet. Georgia / Segoe UI replace Apple fonts; card pips, court symbols and backs are drawn locally. The header scales down at narrow widths; table geometry remains independent of the header. Font metrics, shadows and native control styling are approximations rather than pixel-identical Mac artwork.

Reveal animations use a positive horizontal cosine scale and switch surfaces edge-on; the cascade ports the Mac time/bounce equations and respects Windows client-area animation settings. FreeCell launches cards from the actual foundation centers. The moving pile covers destination outlines where they overlap.

To run the WPF checks from Windows on an interactive desktop, use `dotnet run --project tests/Solitaire.VisualChecks -c Release`. Append `-- <output-directory>` to save synthetic PNGs outside the repository. This renders all eight games at four DPIs and three sizes, then exercises the live FreeCell win panel with motion enabled and disabled in the test window. It uses temporary sessions and leaves Windows display settings alone.

Use `dotnet run --project tests/Solitaire.VisualChecks -c Release -- --designs` for the deck, numeral and preference migration checks. Supply an output directory after `--designs` to save the gallery and comparisons.

Use `--help-checks` to verify the offline guide, clock and restored game. Run `--keyboard` separately with the test window in the foreground. It sends actual Windows keystrokes to a synthetic game and ends with Alt+F4.

## Privacy and repeatable visual review

`--visual-review` opens a separate LocalAppData/Solitaire/SyntheticReview profile with synthetic openings and fixed sample histories. It never reads normal or ordinary playtest saves. Combine it with `--review-minimum` to start at minimum size. These switches are intended for reproducible inspection and screenshots; use normal launch for personal games.

## Install as a Windows application

To reproduce or update the installation, close the installed app, publish from `Windows/`, then run the installer in an administrator Windows PowerShell:

```powershell
dotnet publish src/Solitaire.Wpf -c Release -r win-x64 --self-contained true -o publish/win-x64
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Install.ps1
```

The installer copies only the release files into Program Files, adds an all-users Start menu shortcut and registers the uninstaller. It does not copy game state or developer build directories. The installed release includes the .NET runtime, so a separate runtime installation is unnecessary. Build products remain ignored in Git.

## Build a self-contained Windows installer

The installer targets x64-compatible Windows 10 and later. The script reads the version from Solitaire.Wpf.csproj and produces an unsigned installer.

To reproduce the package, install Inno Setup 6.7.4 (or provide its portable compiler path), then run from Windows/:

```powershell
.\scripts\Build-Installer.ps1 -IsccPath 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
```

This runs the Release build and tests, publishes the self-contained runtime and compiles `installer/Solitaire.iss`. Generated setup and checksum files go to ignored `publish/installer/`. Debug symbols, game data and developer tools are not included. The installer source and build script are committed so future releases can use the same packaging process.

New installations default to `C:\Program Files\Tim’s Royal Solitaire`. Inno Setup keeps an existing installation in its current folder during an upgrade. To switch from the old folder, uninstall the previous version through Windows Settings before installing again. Saved games and preferences remain in `%LOCALAPPDATA%\Solitaire`. Recreate any personal shortcuts or pins that still point to the old executable.

## Application icons

Royal Siam is the permanent application icon. The installer includes all 12 court designs and Original Solitaire in the Icons folder beside Tim’s Royal Solitaire.exe. To change a desktop shortcut, right-click it, select **Properties → Shortcut → Change Icon → Browse**, then choose a file from `C:\Program Files\Tim’s Royal Solitaire\Icons` and click **Open → OK → Apply**. See the [full instructions](installer/Shortcut%20icons.txt). Windows may retain Royal Siam for Start or taskbar pins.

Build-Installer.ps1 copies the Royal Siam and original ICO files, renders the other 11 courts from shared JPEGs using the visual checks project, and verifies the icon collection before compiling the installer. The app never edits shortcuts.

Run `powershell.exe -NoProfile -File scripts/Build-Icons.ps1` from Windows to regenerate the multi-resolution Solitaire.ico and the Store package logos under publish/StoreAssets from the approved 256-pixel PNG. Larger Store sizes are upscaled from this reference. The Store images are packaging inputs and are excluded from the standalone installer. See [Card Designs](CARD-DESIGNS.md#app-icon) for behavior and checks.
